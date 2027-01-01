using HotW.Shared;
using HotW.Server.World;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    readonly List<Support> _power=new();
    readonly List<Support> _faults=new();

    // Install on top of loaded terrain. Skip player structures, doorways and the water.
    void BuildGrid()
    {
        _power.Clear();_faults.Clear();
        int cx=(int)Layout.PlayerSpawnX[FactionId.Wicked],cz=(int)Layout.PlayerSpawnZ[FactionId.Wicked];
        if(cx==0 || !Layout.Buildings.Any(b=>b.Faction==FactionId.Wicked && b.Kind==BuildingKind.House))return;
        bool Free(int x,int z,bool natural)
        {
            if(x<1||z<1||x>=Layout.MainWidth-1||z>=Map.Height-1||
                Map.GroundAt(x,z)==GroundType.Void || Map.Wading(x+.5f,z+.5f))return false;
            var b=Map.BlockAt(x,z);
            return (b==BlockType.None||natural&&(b==BlockType.Tree||b==BlockType.Boulder||b==BlockType.Sedge)) &&
                !Layout.Buildings.Any(h=>Math.Abs(h.OutX-x)+Math.Abs(h.OutZ-z)<2);
        }
        bool PathTile(int x,int z) => _baseGround[Map.Index(x,z)] is GroundType.Dirt or GroundType.Road ||
            Map.GroundAt(x,z)==GroundType.Road;
        // Trace back to a road on the block. Prefer existing clear ground to cutting a new corridor.
        var dirs=new (int x,int z)[]{(1,0),(0,1),(-1,0),(0,-1)};
        var roads=new List<(int x,int z)>();
        var routes=new Dictionary<(int x,int z),(int cost,(int x,int z) prev)>();
        var queue=new PriorityQueue<(int x,int z),int>();
        for(int x=cx-15;x<=cx+15;x++)
        for(int z=cz-15;z<=cz+15;z++)
        {
            if(!Free(x,z,false)||Map.GroundAt(x,z)!=GroundType.Road)continue;
            roads.Add((x,z));
            routes[(x,z)]=(0,(x,z));
            queue.Enqueue((x,z),0);
        }
        if(roads.Count==0){routes[(cx,cz)]=(0,(cx,cz));queue.Enqueue((cx,cz),0);}
        while(queue.TryDequeue(out var at,out int cost))
        {
            if(cost!=routes[at].cost)continue;
            foreach(var dir in dirs)
            {
                int x=at.x+dir.x,z=at.z+dir.z;
                if(Math.Abs(x-cx)>48||Math.Abs(z-cz)>48||!Free(x,z,true)||TileMap.IsPlayerPlaced(Map.DataAt(x,z)))continue;
                int step=PathTile(x,z)?3:10+(int)(MathUtil.Hash01(State.Seed,x,z)*6);
                if(_baseBlock[Map.Index(x,z)]!=BlockType.None)step+=12;
                if(routes.TryGetValue((x,z),out var old)&&old.cost<=cost+step)continue;
                routes[(x,z)]=(cost+step,at);
                queue.Enqueue((x,z),cost+step);
            }
        }
        int fx=0,fz=0;
        double best=double.MaxValue;
        for(int x=cx-48;x<=cx+48;x++)
        for(int z=cz-48;z<=cz+48;z++)
        {
            double distance=Dist(cx,cz,x,z);
            if(distance<21 || distance>44 || !routes.TryGetValue((x,z),out var route))continue;
            double score=Math.Abs(distance-25)*2+route.cost*.055;
            if(score>=best)continue;
            bool clear=true;
            for(int dx=-4;dx<=4 && clear;dx++)
            for(int dz=-4;dz<=4;dz++)
            {
                int a=x+dx,b=z+dz;
                if(!Free(a,b,true)||PathTile(a,b)||Map.GroundAt(a,b)==GroundType.Lawn||
                    TileMap.IsPlayerPlaced(Map.DataAt(a,b))){clear=false;break;}
            }
            if(clear && score<best){best=score;fx=x;fz=z;}
        }
        if(fx==0)return;
        _power.Add(new Support{X=fx,Z=fz});
        var trail=new HashSet<(int x,int z)>();
        void Clear(int x,int z)
        {
            if(!Free(x,z,true)||TileMap.IsPlayerPlaced(Map.DataAt(x,z)))return;
            _regrow.Remove(Map.Index(x,z));
            Map.SetBlock(x,z,BlockType.None,0);
        }
        for(var p=(x:fx,z:fz);routes[p].cost>0;p=routes[p].prev)
        {
            trail.Add(p);
            Clear(p.x,p.z);
            if(!PathTile(p.x,p.z)) Map.SetGround(p.x,p.z,GroundType.Dirt);
            foreach(var d in dirs)
                if(Map.BlockAt(p.x+d.x,p.z+d.z)==BlockType.Tree) Clear(p.x+d.x,p.z+d.z);

            // West Wood grass blends across both edges of a one-tile strip.
            // Wear a second tread into one shoulder, leaving gaps and ragged bends.
            var next=routes[p].prev;
            if(MathUtil.Hash01(State.Seed,p.z,p.x)<.78f)
            {
                int x=p.x+next.z-p.z, z=p.z+p.x-next.x;
                if(Free(x,z,false) && !PathTile(x,z) && Map.GroundAt(x,z)!=GroundType.Lawn &&
                    !TileMap.IsPlayerPlaced(Map.DataAt(x,z)))
                    Map.SetGround(x,z,GroundType.Dirt);
            }
        }
        for(int dx=-4;dx<=4;dx++)
        for(int dz=-4;dz<=4;dz++)
        {
            int x=fx+dx,z=fz+dz;
            double radius=Math.Sqrt(dx*dx+dz*dz)-MathUtil.Hash01(State.Seed,x,z);
            if(radius>4.45 && Math.Abs(dx)+Math.Abs(dz)>6)continue;
            bool baseTile=Math.Abs(dx)<=1&&Math.Abs(dz)<=1;
            int model=dx==0&&dz==0?1:dx==-3&&dz==-2?2:dx==3&&dz==1?3:0;
            _regrow.Remove(Map.Index(x,z));
            Map.Set(x,z,radius<3.3?GroundType.Dirt:Map.GroundAt(x,z),
                baseTile||model>0?BlockType.Furnace:BlockType.None,(byte)model);
        }
        if(_gp.WestWoodResidents)
            Layout.Spawns.Add(new SpawnPoint{Index=Layout.Spawns.Count,Type=EntityTypes.Stoker,Faction=FactionId.Wicked,
                Category=SpawnCategory.Resident,X=fx+.5f,Z=fz-1.5f});

        int Add(int x,int z,int parent,bool broken,int radius)
        {
            for(int r=0;r<=radius;r++)
            for(int dx=-r;dx<=r;dx++)
            for(int dz=-r;dz<=r;dz++)
            {
                if(Math.Max(Math.Abs(dx),Math.Abs(dz))!=r)continue;
                int px=x+dx,pz=z+dz;
                if(!Free(px,pz,false)||trail.Contains((px,pz))||Map.GroundAt(px,pz)==GroundType.Dirt||PathTile(px,pz)||_power.Any(a=>Dist(a.X,a.Z,px,pz)<5))continue;
                if(broken && (!Free(px+1,pz,false)||!Free(px-1,pz,false)))continue;
                // The crossarm must be visible above the verge, even after tree regrowth.
                int trim=_power.Count<=2?3:1;
                for(int ax=px-trim;ax<=px+trim;ax++)
                for(int az=pz-trim;az<=pz+trim;az++)
                    if(Map.BlockAt(ax,az)==BlockType.Tree)Clear(ax,az);
                Support a=new(){X=px,Z=pz,Parent=parent,Broken=broken};
                _power.Add(a);
                Map.SetBlock(px,pz,broken?BlockType.Snapped:BlockType.Pole,0);
                if(broken)_faults.Add(a);
                return _power.Count-1;
            }
            return parent;
        }
        // Two street poles only, favouring grass beside the road and a visible meter.
        int Verge(int parent,int targetX,int targetZ,bool meter)
        {
            double bestScore=double.MaxValue;
            int bx=0,bz=0;
            foreach(var road in roads)
            foreach(var d in dirs)
            {
                int x=road.x+d.x,z=road.z+d.z;
                if(!Free(x,z,false)||PathTile(x,z)||trail.Contains((x,z))||Map.GroundAt(x,z)==GroundType.Dirt||
                    _power.Any(p=>Dist(p.X,p.Z,x,z)<7)||Layout.Buildings.Any(b=>Dist(b.OutX,b.OutZ,x,z)<2.5f))continue;
                double score=Dist(targetX,targetZ,x,z)+(meter&&!Support.Meter(x,z)?10:0);
                if(score<bestScore){bx=x;bz=z;bestScore=score;}
            }
            return bx==0?Add(targetX,targetZ,parent,false,5):Add(bx,bz,parent,false,0);
        }
        int mid=Verge(0,cx+Math.Sign(fx-cx)*6,cz+Math.Sign(fz-cz)*4,true);
        int hub=Verge(mid,cx-Math.Sign(fx-cx)*4,cz-Math.Sign(fz-cz)*3,false);
        foreach(int sign in new[]{-1,1})
        {
            int left=sign*(fx-cx)>0?0:hub;
            for(int x=cx+sign*48;x>15 && x<Layout.MainWidth-16;x+=sign*38)
                left=Add(x,cz,left,false,9);
            Add(sign<0?3:Layout.MainWidth-4,cz,left,true,22);
            int north=sign*(fz-cz)>0?mid:hub;
            for(int z=cz+sign*42;z>15 && z<Map.Height-16;z+=sign*38)
                north=Add(cx+3,z,north,false,9);
            Add(cx+3,sign<0?3:Map.Height-4,north,true,22);
        }
    }

    void Feed(ServerEntity e,ushort id,float power=0)
    {
        var fire=_power[0];
        SendNear(new EntityActionMsg{Id=e.Id,Action=EntityActionType.Feed,Param=power,Angle=id,FromX=e.X,FromZ=e.Z,
            ToX=fire.X+.5f,ToZ=fire.Z+.5f,Started=Time},-1,e.X,e.Z,ViewRadius+4);
    }
    void CheckWire(PlayerEntity p,float oldX,float oldZ)
    {
        if(!p.Alive||p.Removed||p.Space>=0||p.Invulnerable)return;
        foreach(var a in _faults)
        {
            // Sweep the player's path against the fallen crossarm. A dash can cross
            // the entire width between two inputs, even with a normal tick rate.
            float x=a.X+.5f,z=a.Z+.5f;
            if(Math.Min(oldX,p.X)>x+1.61f || Math.Max(oldX,p.X)<x-1.61f ||
                Math.Min(oldZ,p.Z)>z+.39f || Math.Max(oldZ,p.Z)<z-.39f)continue;
            float vx=p.X-oldX,vz=p.Z-oldZ,len=vx*vx+vz*vz;
            bool EndHit(float end)
            {
                float t=len==0 ? 0 : Math.Clamp(((end-oldX)*vx+(z-oldZ)*vz)/len,0,1);
                float dx=oldX+t*vx-end,dz=oldZ+t*vz-z;
                return dx*dx+dz*dz<=.15f;
            }
            float cross=vz==0 ? 0 : Math.Clamp((z-oldZ)/vz,0,1);
            bool middle=Math.Abs(oldX+vx*cross-x)<=1.22f && Math.Abs(oldZ+vz*cross-z)<=.3873f;
            if(!middle && !EndHit(x-1.22f) && !EndHit(x+1.22f))continue;
            SendNear(new EntityActionMsg{Id=p.Id,Action=EntityActionType.Shock,FromX=p.X,FromZ=p.Z,
                ToX=a.X+.5f,ToZ=a.Z+.5f,Started=Time},p.Space,p.X,p.Z,ViewRadius+4);
            Damage(p,null,1000000,DamageFlags.Environment | DamageFlags.Electric,WeaponType.None);
            return;
        }
    }
}
