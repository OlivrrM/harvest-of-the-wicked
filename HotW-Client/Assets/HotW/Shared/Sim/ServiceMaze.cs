using System;

namespace HotW.Shared
{
    // Fixed point at 30 Hz. Both ends walk the same passages, including the pursuer.
    public sealed class ServiceMaze
    {
        public const int Floors=5, W=126,H=84, Pan=14;
        const int FirstSize=5, MaxSize=FirstSize+2*(Floors-1), Capacity=MaxSize*MaxSize;
        static readonly int[] RouteTargets={7,12,19,28,40};
        const int WindowCount=3;
        static readonly int[] ClueCounts={2,7,13,24,40};
        static readonly int[] SceneryCounts={6,10,24,40,60};
        public int Size {get;private set;}
        public int Count {get{return Size*Size;}}
        public const int HalfDoor=21, HalfCube=8, Passage=HalfDoor-HalfCube, Threshold=10;
        public static readonly int[] DX={0,1,0,-1}, DZ={-1,0,1,0};
        public readonly int[] Doors=new int[Capacity], Style=new int[Capacity];
        public readonly bool[] Seen=new bool[Capacity];
        readonly int[] queue=new int[Capacity], distance=new int[Capacity];
        readonly int[] clueSide=new int[Capacity], clueOrder=new int[Capacity];
        public int Floor, Room, Hole, X,Z, Previous, Direction, Slide, Drop, Age;
        public int Hunter=-1, HX,HZ, Alert, Footstep, Visits;
        public bool Dead, Finished;
        public int Seed;
        int cooldown,trail, pursuit,stall;
        public const int ArrivalTicks=12, LungeTicks=11, LungeCycle=14;
        // After Step, phase zero is the last pose before the next aim.
        public int LungePhase { get { return pursuit%LungeCycle; } }
        public int StrideX { get { return strideX; } }
        public int StrideZ { get { return strideZ; } }
        public int ArrivalLeft { get { return stall; } }
        uint bits;

        public static int NextSeed(int seed){return unchecked(seed*1664525+1013904223);}
        public static int Door(int seed,int zone)
        {
            if(zone<=120)return -1;
            uint u=unchecked((uint)(seed+zone*7919));
            u^=u<<13;u^=u>>17;u^=u<<5;
            return u%100 < Math.Min(65,4+(zone-121)*3)?(int)(u>>24)&3:-1;
        }
        int Pick(int n)
        {
            bits^=bits<<13;bits^=bits>>17;bits^=bits<<5;
            return (int)(bits%(uint)n);
        }
        public ServiceMaze(int seed,int entrance=-1)
        {
            Seed=seed;
            bits=unchecked((uint)seed)|1;
            Build(entrance);
            if(entrance>=0)
            {
                Previous=-1;
                Enter(entrance);
            }
        }
        public int Next(int room,int d)
        {
            if(room%Size+DX[d]<0 || room%Size+DX[d]>=Size)return -1;
            int n=room+DX[d]+DZ[d]*Size;
            return n<0 || n>=Count?-1:n;
        }
        public bool Open(int room,int d){return (Doors[room]&(1<<d))!=0;}
        void Join(int r,int d)
        {
            Doors[r]|=1<<d;
            Doors[Next(r,d)]|=1<<((d+2)%4);
        }
        int Flood(int start)
        {
            for(int i=0;i<Count;i++)distance[i]=-1;
            queue[0]=start;distance[start]=0;
            int tail=1;
            for(int i=0;i<tail;i++)
            for(int d=0;d<4;d++)
            {
                int r=queue[i];
                if(!Open(r,d))continue;
                int n=Next(r,d);
                if(distance[n]>=0)continue;
                distance[n]=distance[r]+1;queue[tail++]=n;
            }
            return queue[tail-1];
        }
        int Exits(int r)
        {
            int n=0;
            for(int d=0;d<4;d++)if(Open(r,d))n++;
            return n;
        }
        public int ClueDirection(){return clueSide[Room];}
        public int ClueOrder {get{return clueOrder[Room];}}
        int FirstScenery {get{return ClueCounts[Floor]+(Floor==1?WindowCount:0);}}
        public int SceneryOrder {get{return ClueOrder-FirstScenery;}}
        public bool WindowClue {get{return Floor==1 && ClueOrder>=ClueCounts[Floor] && SceneryOrder<0;}}

        // Spread clues across distances from the hole. Prefer junctions,
        // then bends if an unusually winding floor has too few branches.
        // The flood queue is already in distance order. Consume no RNG here.
        void PlaceClues()
        {
            Flood(Hole);
            for(int r=0;r<Count;r++)clueSide[r]=clueOrder[r]=-1;
            PlaceSet(0,ClueCounts[Floor],false);
            // A figure can only indicate left or right. Give it separate
            // rooms so it never covers a clock or contradicts another clue.
            if(Floor==1)PlaceSet(ClueCounts[Floor],WindowCount,true);

            // Spread quieter details through the remaining rooms, including
            // unremarkable corridors. A room never gets two different answers.
            int available=Count-1-FirstScenery;
            int cursor=Style[Hole]%available,order=FirstScenery;
            for(int j=1;j<Count;j++)
            {
                int r=queue[j];
                if(clueSide[r]>=0)continue;
                cursor+=SceneryCounts[Floor];
                if(cursor<available)continue;
                cursor-=available;
                clueSide[r]=RouteDoor(r,false);
                clueOrder[r]=order++;
            }
        }
        int RouteDoor(int r,bool window)
        {
            for(int i=0;i<4;i++)
            {
                int d=(Style[r]/256+i)%4;
                if(window && DX[d]==0)continue;
                if(Open(r,d) && distance[Next(r,d)]==distance[r]-1)return d;
            }
            return -1;
        }
        void PlaceSet(int first,int count,bool window)
        {
            int placed=0;
            for(int group=0;group<3 && placed<count;group++)
            {
                int available=0;
                for(int r=0;r<Count;r++)
                    if(clueSide[r]<0 && ClueGroup(r)==group && RouteDoor(r,window)>=0)available++;
                if(available==0)continue;
                int take=Math.Min(available,count-placed);
                int cursor=Style[Hole]%available;
                for(int j=1;j<Count;j++)
                {
                    int r=queue[j];
                    if(clueSide[r]>=0 || ClueGroup(r)!=group)continue;
                    int d=RouteDoor(r,window);
                    if(d<0)continue;
                    cursor+=take;
                    if(cursor<available)continue;
                    cursor-=available;
                    clueSide[r]=d;clueOrder[r]=first+placed++;
                }
            }
        }
        int ClueGroup(int room)
        {
            if(Exits(room)>=3)return 0;
            return Doors[room]==5 || Doors[room]==10 ? 2 : 1;
        }
        void Branch(int r)
        {
            int choice=-1,n=0;
            for(int d=0;d<4;d++)
                if(Next(r,d)>=0 && !Open(r,d) && Pick(++n)==0)choice=d;
            if(choice>=0)Join(r,choice);
        }
        void Enter(int direction)
        {
            Direction=direction;Slide=Pan;
            X=-DX[direction]*(W-5);Z=-DZ[direction]*(H-5);
        }
        void Build(int entrance=-1)
        {
            Size=FirstSize+2*Floor;
            Room=Count/2;
            // Braid every dead end back into the maze. Keep the longest route
            // if none of the candidates reach this floor's target distance.
            int[] best=new int[Count];
            int longest=0;
            for(int attempt=0;attempt<16;attempt++)
            {
                Array.Clear(Doors,0,Count);
                int k=0;queue[k]=Room;
                while(k>=0)
                {
                    int r=queue[k],chosen=-1,n=0;
                    for(int d=0;d<4;d++)
                    {
                        int q=Next(r,d);
                        if(q>=0 && Doors[q]==0 && Pick(++n)==0)chosen=d;
                    }
                    if(chosen<0){k--;continue;}
                    Join(r,chosen);queue[++k]=Next(r,chosen);
                }
                for(int i=0;i<Count;i++)if(Exits(i)==1)Branch(i);
                if(entrance>=0)Join(Room,(entrance+2)%4);
                while(Exits(Room)<3)Branch(Room);
                for(int i=0;i<Count/15;i++)Branch(Pick(Count));
                int far=Flood(Room);
                if(distance[far]>longest)
                {
                    longest=distance[far];Hole=far;
                    Array.Copy(Doors,best,Count);
                }
                if(longest>=RouteTargets[Floor])break;
            }
            Array.Copy(best,Doors,Count);
            for(int i=0;i<Count;i++){Style[i]=Pick(1000000);Seen[i]=false;}
            PlaceClues();
            Seen[Room]=true;Visits=1;
            X=Z=Slide=Age=Alert=Drop=trail=pursuit=stall=0;
            Hunter=-1;cooldown=30*(36-Floor*4+Pick(10));
        }
        // All fixtures share the same four anchors. The renderer uses these
        // exact half-extents. Both centre lines stay clear for door crossings.
        public const int AnchorX=64,AnchorZ=42;
        public enum Fixture { Pier, Seats, Vessel, Column, Slab }
        public struct Footprint
        {
            public int X,Z,HalfX,HalfZ;
            public Fixture Kind;
            public bool Round {get{return Kind==Fixture.Column || Kind==Fixture.Vessel;}}
        }
        public Footprint Obstacle(int room,int sx,int sz)
        {
            int seed=Style[room];
            Fixture kind=Fixture.Pier;
            if(Floor==1)kind=Fixture.Seats;
            if(Floor==2)kind=Fixture.Vessel;
            if(Floor==3 || Floor==4)kind=Fixture.Column;
            if(Floor==4 && sx*sz==((seed&32)==0?1:-1))kind=Fixture.Slab;
            int w=kind==Fixture.Seats?22:kind==Fixture.Pier?11:kind==Fixture.Slab?10:14;
            int d=kind==Fixture.Seats?9:kind==Fixture.Slab?16:w;
            return new Footprint{X=sx*AnchorX,Z=sz*AnchorZ,HalfX=w,HalfZ=d,Kind=kind};
        }
        public bool Pillar(int room,int sx,int sz)
        {
            int bit=(sx>0?1:0)+(sz>0?2:0);
            if(Floor==4)return true;
            int mask=Style[room]&15;
            if(Floor==1 || Floor==2)mask|=(Style[room]&16)==0?6:9;
            return (mask&(1<<bit))!=0;
        }
        public const int Reach=28, Swing=15;
        public static int Hinge(int side){return side==3?1:-1;}
        bool Solid(int u,int v)
        {
            return Blocked(Room,u,v,HalfCube);
        }
        bool Blocked(int room,int u,int v,int pad)
        {
            for(int d=0;d<4;d++)
            {
                if(!Open(room,d))continue;
                int along=(DX[d]==0?H:W)-(u*DX[d]+v*DZ[d]);
                if(along>Reach+pad)continue;
                int across=(v*DX[d]-u*DZ[d])*Hinge(d)-HalfDoor;
                // Intersect the entire footprint with the angled door segment.
                // The free end projects farther into the room than its hinge.
                if(across<=-pad)continue;
                int near=Math.Max(0,along-pad),far=Math.Min(Reach,along+pad);
                if(near<=far && (across+pad+1)*Reach>Swing*near &&
                    (across-pad-1)*Reach<Swing*far)return true;
                if(along<7+pad && across+pad>0 && across<7+pad)return true;
            }
            if(!Pillar(room,u,v))return false;
            Footprint prop=Obstacle(room,u>0?1:-1,v>0?1:-1);
            int dx=Math.Abs(u-prop.X),dz=Math.Abs(v-prop.Z);
            if(!prop.Round)return dx<prop.HalfX+pad && dz<prop.HalfZ+pad;
            // A rolling cube has corners even when the column does not.
            dx=Math.Max(0,dx-pad);dz=Math.Max(0,dz-pad);
            return dx*dx+dz*dz<prop.HalfX*prop.HalfX;
        }
        static int Clamp(int v,int limit){return Math.Min(limit,Math.Max(-limit,v));}
        // Local practice only. No teleport is accepted by the server replay.
        public void PreviewExitRoom(bool final=false)
        {
            if(final)
            {
                if(Floor!=Floors-1){Floor=Floors-1;Build();}
                Drop=0;
                Age=Math.Max(Age,19); // Open the view immediately, even mid-descent.
            }
            Room=Hole;Previous=-1;Slide=0;
            X=0;Z=40;
            if(!Seen[Room]){Seen[Room]=true;Visits++;}
            if(Hunter>=0)Hide();
        }
        public void Step(int dx,int dz)
        {
            if(Dead || Finished)return;
            Age++;
            if(Drop>0)
            {
                if(++Drop>=54)
                {
                    if(++Floor==Floors){Finished=true;return;}
                    Build();
                }
                return;
            }
            if(Slide>0){Slide--;return;}
            int speed=dx!=0 && dz!=0?2:3;
            // The jambs bound a short, walkable recess beyond each wall.
            int nx=Clamp(X+dx*speed,W),nz=Clamp(Z+dz*speed,H);
            if((Math.Abs(X)>W || Math.Abs(nx)==W) && Open(Room,X>0?1:3) && Math.Abs(Z)<=Passage)
            {
                nx=Clamp(X+dx*speed,W+Threshold);
                nz=Clamp(nz,Passage);
            }
            if((Math.Abs(Z)>H || Math.Abs(nz)==H) && Open(Room,Z>0?2:0) && Math.Abs(X)<=Passage)
            {
                nz=Clamp(Z+dz*speed,H+Threshold);
                nx=Clamp(nx,Passage);
            }
            if(!Solid(nx,Z))X=nx;
            if(!Solid(X,nz))Z=nz;
            for(int d=0;d<4;d++)
            {
                if(!Open(Room,d))continue;
                if(DX[d]!=0?(X*DX[d]!=W+Threshold || Math.Abs(Z)>Passage || dx!=DX[d]):
                            (Z*DZ[d]!=H+Threshold || Math.Abs(X)>Passage || dz!=DZ[d]))continue;
                Previous=Room;Room=Next(Room,d);Enter(d);
                if(!Seen[Room]){Seen[Room]=true;Visits++;}
                if(Hunter>=0)
                {
                    Flood(Room);
                    if(distance[Hunter]>2 || ++trail>=4)Hide();
                }
                return;
            }
            if(Room==Hole && X*X+Z*Z<14*14){Drop=1;Hunter=-1;return;}
            Hunt();
        }
        void Hide(){Hunter=-1;cooldown=30*(22+Pick(17)-Floor*2);Alert=trail=pursuit=stall=0;}
        void Hunt()
        {
            if(Hunter<0)
            {
                if(--cooldown>0 || Visits<5)return;
                // Enter from a real adjacent room. Knocks precede the silhouette.
                for(int i=0;i<4;i++)
                {
                    int d=(Direction+2+i)%4;
                    if(!Open(Room,d))continue;
                    Hunter=Next(Room,d);HX=HZ=0;Alert=55;break;
                }
            }
            if(Alert>0){Alert--;return;}
            if(Hunter!=Room)
            {
                Flood(Room);
                for(int d=0;d<4;d++)
                {
                    if(!Open(Hunter,d) || distance[Next(Hunter,d)]>=distance[Hunter])continue;
                    int tx=DX[d]*W,tz=DZ[d]*H;
                    HX+=Clamp(tx-HX,6);HZ+=Clamp(tz-HZ,6);
                    if(HX==tx && HZ==tz)
                    {
                        Hunter=Next(Hunter,d);HX=-tx;HZ=-tz;stall=ArrivalTicks;Footstep++;
                    }
                    return;
                }
                Hide();return;
            }
            if(stall>0){stall--;return;}
            int ax=X-HX,az=Z-HZ;
            // Allow closer dodges during the longer, more frequent final-floor chases.
            int catchRadius=Floor==4?11:13;
            if(ax*ax+az*az<catchRadius*catchRadius){Dead=true;return;}
            // A lunge commits to a line. A sharp turn buys time.
            if(LungePhase==0)
            {
                int len=Math.Max(1,(int)Math.Sqrt(ax*ax+az*az));
                int pace=4+(Floor>=3?1:0);
                strideX=(int)Math.Round((double)ax*pace/len);
                strideZ=(int)Math.Round((double)az*pace/len);
                Footstep++;
            }
            if(LungePhase<LungeTicks)
            {
                int nx=Clamp(HX+strideX,W),nz=Clamp(HZ+strideZ,H);
                if(!Blocked(Hunter,nx,HZ,4))HX=nx;
                if(!Blocked(Hunter,HX,nz,4))HZ=nz;
            }
            pursuit++;
            if(pursuit>30*12)Hide();
        }
        int strideX,strideZ;
    }
}
