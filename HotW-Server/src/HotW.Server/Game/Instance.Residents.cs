using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    // Applied after saved tiles, before spawning and chunk streaming. Never occupy
    // the approach to the door. The offsets rotate exactly like the meshes.
    void ReserveMillStock()
    {
        var b = HousePlan.Workshop(Layout.Buildings);
        if (b == null || b.Destroyed) return;
        void Reserve(int u, int v)
        {
            HousePlan.Offset(b,u,v,out int dx,out int dz);
            int x=b.DoorX+dx, z=b.DoorZ+dz;
            if (Map.InBounds(x,z) && Map.BlockAt(x,z) is BlockType.None or BlockType.Chair or BlockType.BinBag
                or BlockType.CurbBag or BlockType.WheelieBin or BlockType.Drum or BlockType.Sedge)
                Map.Block[Map.Index(x,z)] = BlockType.MillStock;
        }
        Reserve(-1,-1);
        Reserve(-2,-1);
        if (b.Style == HouseStyle.Ell)
        {
            Reserve(1,1);
            Reserve(2,1);
            // A folding chair one row forward can lean into the stock.
            for (int i=1;i<=2;i++)
            {
                HousePlan.Offset(b,i,0,out int dx,out int dz);
                int k=Map.Index(b.DoorX+dx,b.DoorZ+dz);
                if (Map.Block[k]==BlockType.Chair) Map.Block[k]=BlockType.None;
            }
        }
    }

    // Like mill stock, populate after loading saved terrain so established realms get the shop.
    void FurnishHoard(BuildingInfo b)
    {
        for (int x=b.InX; x<b.InX+b.InW; x++)
        for (int z=b.InZ; z<b.InZ+b.InH; z++)
        {
            if (!HousePlan.Floor(b,x,z) || Map.BlockAt(x,z)==BlockType.InteriorExit) continue;
            HousePlan.Local(b,x,z,out int u,out int v);
            string pile=HousePlan.HoardPile(b,u,v);
            Map.SetBlock(x,z,pile==null ? BlockType.None :
                pile is "tower" or "cartons" or "wreck" or "tumble" or "fridge" ? BlockType.Crate : BlockType.Table, (byte)b.Faction);
        }
        if (b.Destroyed) return;
        void Yard(int side,int row,int pile)
        {
            HousePlan.Offset(b,side,row,out int dx,out int dz);
            int x=b.DoorX+dx,z=b.DoorZ+dz;
            if (!Map.InBounds(x,z) || Map.Wading(x+.5f,z+.5f) || Layout.Buildings.Any(h=>h.OutX==x && h.OutZ==z)) return;
            if (Map.BlockAt(x,z) is BlockType.None or BlockType.Chair or BlockType.BinBag or BlockType.CurbBag
                or BlockType.WheelieBin or BlockType.Drum or BlockType.Sedge)
                Map.SetBlock(x,z,BlockType.Hoard,(byte)(16*pile+HouseStyle.Turns(b)));
        }
        Yard(-2,-1,0); Yard(-1,-1,1); Yard(-2,-2,2);
        Yard(1,-1,3); Yard(2,-1,4);
    }

    // Runtime points only. Existing terrain, saves and generator RNG stay intact.
    void AddResidents()
    {
        const int faction = FactionId.Wicked;
        float cx = Layout.PlayerSpawnX[faction], cz = Layout.PlayerSpawnZ[faction];
        var homes = Layout.Buildings.Where(b => b.Kind == BuildingKind.House && b.Faction == faction &&
            HouseStyle.Valid(b.Style)).OrderBy(b => Dist(cx, cz, b.OutX, b.OutZ)).ToList();
        if (homes.Count == 0) return;
        var mill = HousePlan.Workshop(Layout.Buildings);
        if (mill != null)
            Layout.Spawns.Add(new SpawnPoint { Index=Layout.Spawns.Count, Type=EntityTypes.MillHand,
                Faction=faction, Category=SpawnCategory.Resident, X=mill.OutX+.5f, Z=mill.OutZ+.5f });
        var home = HousePlan.CollectionHouse(Layout.Buildings);
        if (home != null)
        {
            int u = HousePlan.ShelfColumn(home);
            HouseStyle.CellTile(home.Style,HouseStyle.Turns(home),home.InX+1,home.InZ+1,u,1,out int x,out int z);
            Layout.Spawns.Add(new SpawnPoint { Index=Layout.Spawns.Count, Type=EntityTypes.JawCollector,
                Faction=faction, Category=SpawnCategory.Resident, BuildingId=home.Id, X=x+.5f, Z=z+.5f });
        }
        var shop=HousePlan.PawnHouse(Layout.Buildings);
        if(shop!=null)
        {
            var approach=ShopYard(shop);
            // Place the weathered A-board on the grass beside the walk, never across the threshold.
            bool placed=false;
            foreach(int step in new[]{1,0,2})
            foreach(int offset in new[]{2,-2,1,-1,3,-3})
            {
                if(placed) break;
                int dx=shop.OutX-shop.DoorX,dz=shop.OutZ-shop.DoorZ;
                int sx0=shop.OutX+step*dx+offset*dz,sz0=shop.OutZ+step*dz-offset*dx;
                if(!Map.InBounds(sx0,sz0) || approach.Contains(Map.Index(sx0,sz0))||Map.BlockAt(sx0,sz0)!=BlockType.None ||
                   Map.GroundAt(sx0,sz0) is GroundType.Void or GroundType.Road or GroundType.Dirt ||
                   Map.Wading(sx0+.5f,sz0+.5f)) continue;
                Map.SetBlock(sx0,sz0,BlockType.PawnBoard,(byte)HouseStyle.Turns(shop));
                placed=true;
            }
            for(int x=shop.InX;x<shop.InX+shop.InW;x++)
            for(int z=shop.InZ;z<shop.InZ+shop.InH;z++)
            {
                if(!HousePlan.Floor(shop,x,z)||Map.BlockAt(x,z)==BlockType.InteriorExit)continue;
                HousePlan.Local(shop,x,z,out int u,out int v);
                Map.SetBlock(x,z,HousePlan.Display(shop,u,v)==null?BlockType.None:BlockType.Table,(byte)faction);
            }
            HouseStyle.CellTile(shop.Style,HouseStyle.Turns(shop),shop.InX+1,shop.InZ+1,HousePlan.Width(shop)/2,1,out int sx,out int sz);
            Layout.Spawns.Add(new SpawnPoint{Index=Layout.Spawns.Count,Type=EntityTypes.Broker,Faction=faction,Category=SpawnCategory.Resident,BuildingId=shop.Id,X=sx+.5f,Z=sz+.5f});
            HouseStyle.CellTile(shop.Style,HouseStyle.Turns(shop),shop.InX+1,shop.InZ+1,HousePlan.Width(shop)/2-1,1,out int px,out int pz);
            Layout.Spawns.Add(new SpawnPoint{Index=Layout.Spawns.Count,Type=EntityTypes.PeonRunner,Faction=faction,
                Category=SpawnCategory.Resident,BuildingId=shop.Id,X=px+.5f,Z=pz+.5f});
        }
        var store = HousePlan.HoardHouse(Layout.Buildings);
        if (store != null)
        {
            FurnishHoard(store);
            HouseStyle.CellTile(store.Style,HouseStyle.Turns(store),store.InX+1,store.InZ+1,
                HousePlan.Width(store)/2,1,out int x,out int z);
            Layout.Spawns.Add(new SpawnPoint { Index=Layout.Spawns.Count, Type=EntityTypes.Hoarder,
                Faction=faction, Category=SpawnCategory.Resident, BuildingId=store.Id, X=x+.5f, Z=z+.5f });
        }
        for (int i = 0; i < 5; i++)
        {
            var b = homes[i % homes.Count];
            float x = b.OutX + .5f, z = b.OutZ + .5f;
            if (i >= 3) { x = cx + (i == 3 ? -4 : 5); z = cz; }
            Layout.Spawns.Add(new SpawnPoint
            {
                Index = Layout.Spawns.Count, Type = (ushort)(EntityTypes.Resident + i), Faction = faction,
                Category = SpawnCategory.Resident, X = x, Z = z
            });
        }
    }

    bool ResidentStop(float x, float z)
    {
        if (x < 1 || z < 1 || x >= Layout.MainWidth - 1 || z >= Map.Height - 1) return false;
        return Map.BlockAt((int)x, (int)z) == BlockType.None && !Map.Wading(x, z)
            && !Collision.Overlaps(Map, x, z, .31f, FactionId.Wicked);
    }

    // Keep front steps clear, including after a player builds across an old route.
    bool FindStop(float x, float z, int side, out float gx, out float gz)
    {
        gx = x; gz = z;
        float best = float.MaxValue;
        for (int dz = -3; dz <= 3; dz++)
        for (int dx = -3; dx <= 3; dx++)
        {
            float tx = x + dx, tz = z + dz;
            if (!ResidentStop(tx, tz)) continue;
            byte ground = Map.GroundAt((int)tx, (int)tz);
            float cost = (dx - side) * (dx - side) + dz * dz;
            if (ground != GroundType.Road && ground != GroundType.Lawn) cost += 4;
            if (cost >= best) continue;
            if (Layout.Buildings.Any(h => h.OutX == (int)tx && h.OutZ == (int)tz)) continue;
            best = cost; gx = tx; gz = tz;
        }
        return best < float.MaxValue;
    }

    // The indoor runner works from a free tile beside the merchandise. His errand
    // has no effect on stock. The sound and gesture belong to the same arrival.
    void TendDisplays(NpcEntity n, BuildingInfo shop)
    {
        if (n.HasWander || Time < n.ErrandUntil) return;
        if (n.DisplayX != 0)
        {
            float x=n.DisplayX+.5f, z=n.DisplayZ+.5f;
            n.DisplayX=0;
            if (Dist(n.X,n.Z,n.WanderX,n.WanderZ)<.32f && Dist(n.X,n.Z,x,z)<1.29f)
            {
                n.Sim.Facing=MathF.Atan2(z-n.Z,x-n.X);
                HousePlan.Local(shop,(int)x,(int)z,out int col,out int row);
                string fixture=HousePlan.Display(shop,col,row);
                // Dust a radio, straighten papers, check the clock, or rescue a jar.
                int gesture=fixture switch {
                    "radios" or "speaker"=>4, "clock"=>5, "rifles"=>2,
                    "counter_till"=>1, "shelves" or "cabinet"=>3,
                    _=>_rng.Next(4)
                };
                if(gesture==n.LastGesture)gesture=gesture==0?2:0;
                n.LastGesture=gesture;
                SendNear(new EntityActionMsg{Id=n.Id,Action=EntityActionType.Arrange,FromX=n.X,FromZ=n.Z,
                    ToX=x,ToZ=z,Angle=(ushort)gesture,Started=Time},
                    n.Space,n.X,n.Z,ViewRadius);
                n.ErrandUntil=Time+1.54+_rng.NextDouble()*.94;
                return;
            }
        }
        // Reservoir sample the possible working positions, skipping the broker's spot.
        int count=0, gx=0, gz=0;
        HouseStyle.CellTile(shop.Style,HouseStyle.Turns(shop),shop.InX+1,shop.InZ+1,
            HousePlan.Width(shop)/2,1,out int bx,out int bz);
        for(int x=shop.InX;x<shop.InX+shop.InW;x++)
        for(int z=shop.InZ;z<shop.InZ+shop.InH;z++)
        {
            if (Map.BlockAt(x,z)!=BlockType.Table || !HousePlan.Floor(shop,x,z)) continue;
            HousePlan.Local(shop,x,z,out int col,out int row);
            var fixture=HousePlan.Display(shop,col,row);
            if(fixture==null)continue;
            for(int side=0;side<4;side++)
            {
                int tx=x+(side==0?1:side==1?-1:0), tz=z+(side==2?1:side==3?-1:0);
                HousePlan.Local(shop,tx,tz,out int su,out int sv);
                if(row==HousePlan.Depth(shop)-1 && sv!=row-1)continue;
                if(row==0 && sv<row)continue;
                if ((tx==bx && tz==bz) || !HousePlan.Floor(shop,tx,tz) || Map.BlockAt(tx,tz)!=BlockType.None ||
                    Dist(n.X,n.Z,tx+.5f,tz+.5f)<1.25f ||
                    !_pathfinder.Find((int)n.X,(int)n.Z,tx,tz,n.Faction,false,256,_scratchPath) || _rng.Next(++count)!=0) continue;
                gx=tx; gz=tz; n.DisplayX=x; n.DisplayZ=z;
            }
        }
        if(count>0)
        {
            WalkTo(n,gx,gz);
            // Step up to the front lip after following the aisle to the chosen cell.
            n.WanderX+=(n.DisplayX-gx)*.16f;
            n.WanderZ+=(n.DisplayZ-gz)*.16f;
        }
        else n.ErrandUntil=Time+1;
    }

    void ResidentRoutine(NpcEntity n)
    {
        if(n.TypeId==EntityTypes.PeonRunner && n.Spawn?.BuildingId>=0 &&
            Layout.BuildingById(n.Space) is BuildingInfo shop && shop==HousePlan.PawnHouse(Layout.Buildings))
        {
            TendDisplays(n,shop);
            return;
        }
        if(n.TypeId==EntityTypes.Stoker)
        {
            if(_power.Count==0 || Players.Any(p=>p.Dialog?.EntityId==n.Id))return;
            var fire=_power[0];
            if(Time>=n.ErrandUntil)
            {
                int stopX=fire.X+(n.CarryingScrap?0:-3),stopZ=fire.Z-(n.CarryingScrap?2:3);
                if(Dist(n.X,n.Z,stopX+.5f,stopZ+.5f)>.55f)
                {
                    if(!n.HasWander || n.Path.Count==0) WalkTo(n,stopX,stopZ);
                    return;
                }
                n.HasWander=false;
                n.Path.Clear();
                n.Sim.Facing=MathF.Atan2(fire.Z+(n.CarryingScrap?.5f:-1.5f)-n.Z,stopX+.5f-n.X);
                if(n.CarryingScrap)Feed(n,0);
                n.ErrandUntil=Time+(n.CarryingScrap?3+_rng.Next(3):1.6);
                n.CarryingScrap=!n.CarryingScrap;
            }
            return;
        }
        if (n.TypeId == EntityTypes.Broker || n.TypeId == EntityTypes.JawCollector || n.TypeId == EntityTypes.Hoarder)
        {
            if (Dist(n.X,n.Z,n.HomeX,n.HomeZ) > .55f) WalkTo(n,(int)n.HomeX,(int)n.HomeZ);
            else if(n.TypeId==EntityTypes.Broker && Layout.BuildingById(n.Space) is BuildingInfo store)
                n.Sim.Facing=MathF.Atan2(store.SpawnZ+.5f-n.Z,store.SpawnX+.5f-n.X);
            return;
        }
        if (n.TypeId == EntityTypes.MillHand && Players.Any(p=>p.Dialog?.EntityId==n.Id && Dist(p,n)<DialogRange))
        {
            n.HasWander=false; n.ApproachingDoor=false;
            n.Path.Clear();
            return;
        }
        if (n.Space >= 0)
        {
            IndoorRoutine(n);
            return;
        }
        if (n.TypeId == EntityTypes.MillHand)
        {
            if (n.HasWander && Time < n.ErrandUntil) { PlanPath(n,n.WanderX,n.WanderZ); return; }
            if (n.HasWander) EndErrand(n);
            if (n.Space >= 0 || Time < n.NextVisit) return;
            BuildingInfo mill = HousePlan.Workshop(Layout.Buildings);
            if (mill != null && !ApproachHouse(n,mill)) n.NextVisit=Time+2;
            return;
        }
        if (VisitMachine(n)) return;
        bool runner = EntityTypes.IsPeon(n.TypeId);
        if (n.HasWander && Time < n.ErrandUntil && ResidentStop(n.WanderX, n.WanderZ))
        {
            PlanPath(n, n.WanderX, n.WanderZ);
            return;
        }
        if (n.HasWander) EndErrand(n);
        if (n.Space >= 0) return;
        if (Time < n.NextWander) return;
        n.NextWander = Time + 2;
        int side = _rng.Next(2) == 0 ? -1 : 1;
        float x = n.HomeX, z = n.HomeZ;
        n.ApproachingDoor = false;
        // Peons carry supplies between different porches and the main street.
        // Other neighbours take shorter walks and linger outside their own house.
        if (runner && (n.LastPorch < 0 || _rng.Next(3) != 0))
        {
            int start = _rng.Next(Layout.Buildings.Count);
            for (int i = 0; i < Layout.Buildings.Count; i++)
            {
                BuildingInfo b = Layout.Buildings[(i + start) % Layout.Buildings.Count];
                if (b.Id == n.LastPorch || b.Faction != n.Faction || b.Kind != BuildingKind.House ||
                    b.Destroyed || b.OnFire || Dist(n.HomeX, n.HomeZ, b.OutX, b.OutZ) > n.Def.Leash - 4) continue;
                x = b.OutX + .5f; z = b.OutZ + .5f;
                n.LastPorch = b.Id;
                if (Time >= n.NextVisit && ApproachHouse(n, b)) return;
                break;
            }
        }
        else
        {
            if (!runner && Time >= n.NextVisit && _rng.Next(3) == 0)
            {
                BuildingInfo home = Layout.Buildings.FirstOrDefault(b =>
                    b.Faction == n.Faction && b.Kind == BuildingKind.House &&
                    b.OutX == (int)n.Spawn.X && b.OutZ == (int)n.Spawn.Z);
                if (home != null && ApproachHouse(n, home)) return;
            }
            x += _rng.Next(-5, 6);
            z += _rng.Next(-4, 5);
            n.LastPorch = -1;
        }
        if (!FindStop(x, z, side, out float gx, out float gz) || Dist(n.X, n.Z, gx, gz) < 1.4f) return;
        n.WanderX = gx; n.WanderZ = gz; n.HasWander = true;
        n.ErrandUntil = Time + 5 + Dist(n.X, n.Z, gx, gz) * (runner ? .75 : 1.2);
        n.Path.Clear();
        n.NextPathAt = Time;
        PlanPath(n, gx, gz);
    }

    bool ApproachHouse(NpcEntity n, BuildingInfo b)
    {
        if (b.Destroyed || b.OnFire || !HouseStyle.Valid(b.Style) ||
            !ResidentStop(b.OutX + .5f, b.OutZ + .5f)) return false;
        foreach (var other in _npcs)
            if (other != n && (other.Space == b.Id || other.ApproachingDoor && other.LastPorch == b.Id)) return false;
        n.LastPorch = b.Id;
        n.ApproachingDoor = true;
        n.ErrandUntil = Time + 6 + Dist(n.X, n.Z, b.OutX, b.OutZ);
        WalkTo(n, b.OutX, b.OutZ);
        return true;
    }

    void WalkTo(NpcEntity n, int x, int z)
    {
        n.Path.Clear();
        n.NextPathAt = Time;
        n.HasWander = true;
        n.WanderX = x + .5f;
        n.WanderZ = z + .5f;
        PlanPath(n, n.WanderX, n.WanderZ);
    }

    bool EnterHouse(NpcEntity n)
    {
        BuildingInfo b = Layout.BuildingById(n.LastPorch);
        if (b == null || b.Destroyed || b.OnFire || Time < n.FleeUntil ||
            Dist(n.X, n.Z, b.OutX + .5f, b.OutZ + .5f) > .5f ||
            Collision.Overlaps(Map, b.SpawnX + .5f, b.SpawnZ + .5f, n.Radius, n.Faction)) return false;
        // Only choose a clear floor tile we can reach from the threshold.
        int start = _rng.Next(b.InW * b.InH);
        for (int i = 0; i < b.InW * b.InH; i++)
        {
            int k = (i + start) % (b.InW * b.InH);
            int x = b.InX + k % b.InW, z = b.InZ + k / b.InW;
            if (Map.BlockAt(x, z) != BlockType.None || Dist(x, z, b.SpawnX, b.SpawnZ) < 2 ||
                !_pathfinder.Find(b.SpawnX, b.SpawnZ, x, z, n.Faction, false, 256, _scratchPath)) continue;
            Teleport(n, b.SpawnX + .5f, b.SpawnZ + .5f);
            n.LeaveAt = Time + (EntityTypes.IsPeon(n.TypeId) ? 5 : 9) + _rng.NextDouble() * 4;
            WalkTo(n, x, z);
            return true;
        }
        return false;
    }

    void IndoorRoutine(NpcEntity n)
    {
        BuildingInfo b = Layout.BuildingById(n.Space);
        if (b == null) return;
        if (Time < n.LeaveAt && !b.OnFire)
        {
            if (n.HasWander) PlanPath(n, n.WanderX, n.WanderZ);
            return;
        }
        if (Dist(n.X, n.Z, b.SpawnX + .5f, b.SpawnZ + .5f) > .5f)
        {
            if (!n.HasWander || (int)n.WanderX != b.SpawnX || (int)n.WanderZ != b.SpawnZ)
                WalkTo(n, b.SpawnX, b.SpawnZ);
            else PlanPath(n, n.WanderX, n.WanderZ);
            return;
        }
        float x = b.OutX + .5f, z = b.OutZ + .5f;
        if (!ResidentStop(x, z) && !FindStop(x, z, 1, out x, out z)) return;
        Teleport(n, x, z);
        n.Sim.Facing = MathF.Atan2(b.OutZ - b.DoorZ, b.OutX - b.DoorX);
        n.Path.Clear();
        n.HasWander = false;
        n.NextVisit = Time + (EntityTypes.IsPeon(n.TypeId) ? 12 : 30) + _rng.NextDouble() * 12;
        n.NextWander = Time;
        if (FindStop(x, z, 1, out float gx, out float gz)) WalkTo(n, (int)gx, (int)gz);
        n.ErrandUntil = Time + 3;
    }

    void EndErrand(NpcEntity n)
    {
        n.HasWander = false;
        n.Path.Clear();
        if (n.Space >= 0) return;
        if (n.ApproachingDoor)
        {
            n.ApproachingDoor = false;
            if (EnterHouse(n)) return;
        }
        n.NextWander = Time + (EntityTypes.IsPeon(n.TypeId) ? 1.8 + _rng.NextDouble() * 2 : 3 + _rng.NextDouble() * 6);
        if (n.LastPorch >= 0 && Layout.BuildingById(n.LastPorch) is BuildingInfo porch)
            n.Sim.Facing = MathF.Atan2(porch.DoorZ + .5f - n.Z, porch.DoorX + .5f - n.X);
    }

    void RunFrom(NpcEntity n, ServerEntity threat)
    {
        n.ApproachingDoor = false;
        if (n.Space >= 0)
        {
            n.TargetId = 0;
            n.State = AiState.Idle;
            n.LeaveAt = 0;
            n.FleeUntil = Time + 2;
            IndoorRoutine(n);
            return;
        }
        // Choose a clear escape lane. Try shorter runs when boxed in by fences.
        n.TargetId = 0;
        n.State = AiState.Idle;
        n.WantsCast = false;
        n.Path.Clear();
        n.HasWander = false;
        float away = MathF.Atan2(n.Z - threat.Z, n.X - threat.X);
        float best = float.NegativeInfinity;
        float danger = Dist(n, threat);
        for (int i = -6; i <= 6; i++)
        for (int d = 6; d >= 1; d--)
        {
            float angle = away + i * (MathF.PI / 8);
            float x = n.X + MathF.Cos(angle) * d, z = n.Z + MathF.Sin(angle) * d;
            // Allow short steps along a wall or round a corner, without running through the attacker.
            float gain = Dist(x, z, threat.X, threat.Z) - danger;
            if (gain <= 0 || (Math.Abs(i) > 4 && danger < 1f)) continue;
            float score = gain + .35f * d - Math.Abs(i) * .45f - .08f * Dist(x, z, n.HomeX, n.HomeZ);
            if (score <= best || !ResidentStop(x, z) || !WalkLineClear(n, x, z)) continue;
            best = score;
            n.WanderX = x; n.WanderZ = z;
            n.HasWander = true;
        }
        n.FleeUntil = n.ErrandUntil = Time + 1.8;
        n.NextWander = Time + 3;
    }
}
