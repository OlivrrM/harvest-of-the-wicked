using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    // Match the real outline, including both setbacks on the T and L houses.
    HashSet<int> ShopYard(BuildingInfo shop)
    {
        var approach=new HashSet<int>();
        _atmX=_atmZ=_queueX=_queueZ=0;
        _nextCustomer=Time+12;
        int front=HouseStyle.Turns(shop);
        bool Free(int x,int z,bool natural)
        {
            if (!Map.InBounds(x,z) || Map.Wading(x+.5f,z+.5f) ||
                Map.GroundAt(x,z) is GroundType.Void or GroundType.Road or GroundType.Dirt ||
                TileMap.IsPlayerPlaced(Map.DataAt(x,z)) ||
                Layout.Buildings.Any(b=>b.OutX==x && b.OutZ==z)) return false;
            var b=Map.BlockAt(x,z);
            return b==BlockType.None || natural && (b is BlockType.Boulder or BlockType.Tree or BlockType.Sedge);
        }
        var spots=new List<(int x,int z,int facing,int dx,int dz,float score)>();
        for(int turn=0;turn<4;turn++)
        {
            int facing=(front+turn)%4;
            Scenery.TurnOffset(0,-1,facing,out float nx,out float nz);
            int dx=(int)nx,dz=(int)nz;
            for(int a=shop.X;a<shop.X+shop.W;a++)
            for(int b=shop.Z;b<shop.Z+shop.H;b++)
            {
                int x=a+dx,z=b+dz;
                if(!shop.FootprintContains(a,b)||shop.FootprintContains(x,z)||!Free(x,z,true))continue;
                spots.Add((x,z,facing,dx,dz,Dist(x,z,shop.OutX,shop.OutZ)+(turn==0?0:turn==2?18:8)));
            }
        }
        foreach(var t in spots.OrderBy(t=>t.score))
        {
            int x=t.x+t.dx,z=t.z+t.dz;
            // Keep the machine and the customer clear of every doorstep.
            if(Layout.Buildings.Any(b=>Dist(t.x,t.z,b.OutX,b.OutZ)<2 ||
                Dist(t.x,t.z,b.DoorX,b.DoorZ)<2.2f || Dist(x,z,b.OutX,b.OutZ)<1.9f))continue;
            if(!Map.InBounds(x,z))continue;
            byte obstacle=Map.BlockAt(x,z), original=Map.DataAt(x,z);
            if(obstacle!=BlockType.None && !Free(x,z,true))continue;
            Map.SetBlock(x,z,BlockType.None,0);
            int index=Map.Index(t.x,t.z);
            byte block=Map.Block[index],data=Map.Data[index];
            Map.SetBlock(t.x,t.z,BlockType.Atm,(byte)t.facing);
            if(!ResidentStop(x+.5f,z+.5f) || !_pathfinder.Find(shop.OutX,shop.OutZ,x,z,FactionId.Wicked,false,512,_scratchPath))
            {
                Map.SetBlock(t.x,t.z,block,data);
                Map.SetBlock(x,z,obstacle,original);
                continue;
            }
            _regrow.Remove(index);
            _regrow.Remove(Map.Index(x,z));
            approach.UnionWith(_scratchPath);
            _atmX=t.x; _atmZ=t.z; _queueX=x; _queueZ=z;
            break;
        }
        bool Safe(int x,int z) => Free(x,z,true) && !approach.Contains(Map.Index(x,z));
        foreach(var t in spots.OrderBy(t=>t.score))
        {
            if(!Safe(t.x,t.z) || t.score>16 || Dist(t.x,t.z,_atmX,_atmZ)<1.9f)continue;
            Map.SetBlock(t.x,t.z,BlockType.Effigy,(byte)t.facing);
            _regrow.Remove(Map.Index(t.x,t.z));
            break;
        }
        int rejects=0;
        foreach(var t in spots.OrderByDescending(t=>t.score))
        {
            if(!Safe(t.x,t.z) || t.score<12)continue;
            Map.SetBlock(t.x,t.z,BlockType.Rejects,(byte)(t.facing+4*rejects));
            _regrow.Remove(Map.Index(t.x,t.z));
            if(++rejects==3)break;
        }
        return approach;
    }

    bool VisitMachine(NpcEntity n)
    {
        if(n.UsingMachine)
        {
            if(n.HasWander && Time<n.ErrandUntil) { PlanPath(n,n.WanderX,n.WanderZ); return true; }
            n.UsingMachine=false;
            n.HasWander=false;
            n.Path.Clear();
            if(Dist(n.X,n.Z,n.WanderX,n.WanderZ)<.16f && Dist(n.X,n.Z,_atmX+.5f,_atmZ+.5f)<.84f)
            {
                n.Sim.Facing=MathF.Atan2(_atmZ+.5f-n.Z,_atmX+.5f-n.X);
                n.AtMachineUntil=n.NextWander=Time+3+_rng.NextDouble()*2;
                SendNear(new EntityActionMsg{Id=n.Id,Action=EntityActionType.Cashpoint,
                    FromX=n.X,FromZ=n.Z,ToX=_atmX+.5f,ToZ=_atmZ+.5f,Started=Time},-1,n.X,n.Z,ViewRadius);
            }
            else _nextCustomer=Time+3;
        }
        if(_atmX==0 || Time<_nextCustomer || Time<n.NextWander || n.HasWander ||
           Players.Any(p=>p.Space<0 && Dist(p.X,p.Z,_atmX+.5f,_atmZ+.5f)<2) ||
           Dist(n.X,n.Z,_queueX,_queueZ)>40 ||
           !_pathfinder.Find((int)n.X,(int)n.Z,_queueX,_queueZ,n.Faction,false,850,_scratchPath))return false;
        n.ApproachingDoor=false;
        n.UsingMachine=true;
        n.ErrandUntil=Time+28;
        _nextCustomer=Time+37+_rng.Next(42);
        WalkTo(n,_queueX,_queueZ);
        n.WanderX+=(_atmX-_queueX)*.32f;
        n.WanderZ+=(_atmZ-_queueZ)*.32f;
        return true;
    }
}
