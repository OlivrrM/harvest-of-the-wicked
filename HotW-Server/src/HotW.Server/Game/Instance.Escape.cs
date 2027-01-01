using HotW.Shared;

namespace HotW.Server.Game;

public sealed class ArcadeSession
{
    public int Seed, Zone = -1, Steps;
    public double Start, Entered;
    public bool Practice;
    public ServiceMaze Maze;
    public LostCube Cube;
}

public sealed class LostCube : ServerEntity
{
    public PlayerEntity Owner;
    public double Born, LastInput;
    public float MoveX, MoveZ;
}

public sealed partial class Instance
{
    void EndArcade(PlayerEntity p)
    {
        if (p.Game?.Cube is LostCube cube) RemoveEntity(cube, DespawnReason.Removed);
        p.Game = null;
    }

    public void CartridgeInput(PlayerEntity p, CartridgeMsg m)
    {
        ArcadeSession g = p.Game;
        if (g == null || p.Dialog?.EntityId != Arcade.Target || !AtConsole(p) ||
            p.Character.ConsoleCartridge != Items.CubeFall) return;
        if (g.Cube != null)
        {
            if (m.Action != CartridgeMsg.Drive || m.Value < 0 || m.Value > 65535) return;
            float x = (m.Value & 255)-128, z = (m.Value >> 8)-128;
            float scale = 3.7f / MathF.Max(127, MathF.Sqrt(x*x+z*z));
            g.Cube.MoveX = x*scale; g.Cube.MoveZ = z*scale; g.Cube.LastInput = Time;
            return;
        }
        switch (m.Action)
        {
            case CartridgeMsg.Start:
                g.Seed=ServiceMaze.NextSeed(g.Seed);
                g.Start = Server.Now; g.Zone = 0; g.Practice = false; g.Maze = null;
                break;
            case CartridgeMsg.Practice:
                if (!p.Session.IsAdmin) return;
                if (m.Value != 1 && m.Value != 101 && m.Value != 121) return;
                g.Practice = true; g.Maze = null;
                if (m.Value == 1)
                {
                    g.Seed = ServiceMaze.NextSeed(g.Seed);
                    g.Zone = 0; // The developer run sends the same ordered zone events as a normal run.
                }
                else g.Zone = m.Value;
                break;
            case CartridgeMsg.Zone:
                // The original cartridge is local. Require an ordered run and enough
                // elapsed time for the transitions and the eight-deck 3D stages.
                if (g.Zone < 0 || m.Value != g.Zone + 1 || g.Maze != null) return;
                if (!g.Practice && Server.Now-g.Start+2 < Math.Max(0,m.Value-1)*1.06 + Math.Max(0,m.Value-101)*3.8)
                    return;
                g.Zone++;
                break;
            case CartridgeMsg.Enter:
                if (g.Maze != null || g.Zone <= (g.Practice ? CartridgeMsg.DeveloperDepthZone : 120) || (m.Value >> 2) != g.Zone ||
                    (!g.Practice && ServiceMaze.Door(g.Seed,g.Zone)<0))
                {
                    p.Session.Send(new EscapeMsg()); return;
                }
                g.Maze = new ServiceMaze(g.Seed ^ g.Zone, m.Value & 3); g.Steps = 0; g.Entered = Server.Now;
                break;
            case CartridgeMsg.Steps:
                // The only input to the shared maze simulation is a sequence of
                // directions. Never accept a room id, completion flag or loot claim.
                if (g.Maze == null) return;
                int count = m.Value >> 24;
                // Server ticks may fall behind during a long run. Use real elapsed
                // time so a hitch cannot silently throw the two mazes out of sync.
                if (count < 1 || count > 6 || g.Steps+count > (Server.Now-g.Entered+2)*30)
                {
                    g.Maze = null; g.Zone = -1;
                    p.Session.Send(new EscapeMsg());
                    return;
                }
                for (int i=0; i<count; i++)
                {
                    int key = (m.Value >> (i*4)) & 15;
                    if (key > 8) return;
                    g.Steps++;
                    g.Maze.Step(key%3-1,key/3-1);
                    if (g.Maze.Dead) { g.Maze = null; g.Zone = -1; return; }
                    if (g.Maze.Finished) { ReleaseCube(p); return; }
                }
                break;
            case CartridgeMsg.TestExit:
                if (g.Practice && p.Session.IsAdmin) ReleaseCube(p);
                break;
        }
    }

    void ReleaseCube(PlayerEntity p)
    {
        var house = Arcade.House(Layout.Buildings);
        ArcadeSession g = p.Game;
        g.Zone = -1; g.Maze = null;
        float x = house.OutX+.5f, z = house.OutZ+.5f;
        // Keep the cube in front of the eaves, on a walkable path from the door.
        int dx = house.OutX - house.DoorX, dz = house.OutZ - house.DoorZ;
        for (int i = 0; i < 3 && ResidentStop(x+dx,z+dz); i++)
        {
            x += dx;
            z += dz;
        }
        var def = EntityTypes.Get(EntityTypes.LostCube).RollSpawn(_rng);
        LostCube cube = new()
        {
            Owner=p, TypeId=EntityTypes.LostCube, Def=def,
            Kind=EntityKind.Npc, Name="Cube", Radius=.32f, Hp=def.MaxHp, MaxHp=def.MaxHp,
            X=x, Z=z, Born=Time, GodMode=true
        };
        AddEntity(cube);
        g.Cube=cube;
        foreach (var n in _npcs)
            if (n.Space < 0 && Dist(n,cube)<ViewRadius) n.NextThink=Time;
        p.Session.Send(new EscapeMsg { Entity=cube.Id });
    }

    LostCube CubeInSight(NpcEntity n)
    {
        if (n.Space>=0 || n.Ctx.Weapon==null) return null;
        LostCube result=null;
        float range=ViewRadius;
        foreach (var p in Players)
        {
            if (p.Game?.Cube is not LostCube cube || !cube.Targetable) continue;
            float d=Dist(n,cube);
            if (d<range) { result=cube;range=d; }
        }
        return result;
    }

    void TickCubes(float dt)
    {
        foreach (PlayerEntity p in Players)
        {
            if (p.Game?.Cube is not LostCube cube) continue;
            if (p.Dialog?.EntityId!=Arcade.Target || !AtConsole(p)) {EndArcade(p);continue;}
            double age=Time-cube.Born;
            if (age<1.4) continue;
            cube.GodMode=false;
            if (Time-cube.LastInput>.4) continue;
            float x=cube.X,z=cube.Z;
            Collision.Move(Map,ref x,ref z,cube.MoveX*dt,cube.MoveZ*dt,cube.Radius,FactionId.None);
            if (SpaceAt(x,z)!=-1 || Map.Wading(x,z))continue;
            cube.X=x;cube.Z=z;
            _grid.Update(cube);
        }
    }

    void FinishCube(LostCube cube)
    {
        PlayerEntity p=cube.Owner;
        ArcadeSession g=p.Game;
        if (g?.Cube==cube)
        {
            g.Cube=null;
            // Negative One is the provisional cube drop. Keep the real
            // completion bonus separate from the admin test item.
            var loot=new List<ItemStack> { ItemStack.Of(Items.NegativeOne,1) };
            if (!g.Practice) loot.Add(ItemStack.Of(Items.HeavyAmmo,12));
            var bag=DropBag(cube.X,cube.Z,-1,loot,0,fresh:true);
            bag.Reward=true;
            bag.ReservedFor=p.Session.Name;
            bag.ExpireAt=Math.Max(bag.ExpireAt,Time+900);
            p.Session.Send(new EscapeMsg());
        }
        RemoveEntity(cube,DespawnReason.Died);
    }
}
