using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        // Only the two rooms in the pan are retained. Surfaces use world-aligned
        // joints and seeded stains so returning through a door gives the same room.
        Color32[] currentRoom,oldRoom;
        int cachedRoom=-1,roomCX,roomCY,entryX,entryY,clueSide;
        bool orthographicRoom;
        enum RoomClue
        {
            None, Seep, Clock, Gauge, Ripples, Blood, Window,
            Wear, Glass, Pair, Mirror, Wax, Drain, Drip, Current,
            Tube, Shutter, Slat, Rail, Joint, Vent, Waterline, Seam, Wire
        }
        RoomClue clue;

        // Interleave the local tell with older ones. The order comes from
        // the floor layout, so revisiting a room never changes its detail.
        RoomClue ChooseClue()
        {
            int i=maze.ClueOrder;
            if(i<0)return RoomClue.None;
            if(maze.SceneryOrder>=0)return ChooseScenery();
            if(maze.WindowClue)return RoomClue.Window;
            if(maze.Floor==4)
                return i%4==3?RoomClue.Seep:i%4==2?RoomClue.Ripples:RoomClue.Blood;
            if(i%3==2)return RoomClue.Seep;
            if(maze.Floor==1)return RoomClue.Clock;
            if(maze.Floor==2)return RoomClue.Gauge;
            if(maze.Floor==3)return RoomClue.Ripples;
            return RoomClue.Seep;
        }

        // Signed distance to the water in the same coordinates as the floor
        // texture. The inset around the exit is solid even in flooded rooms.
        static int PoolEdge(int u,int y)
        {
            return Mathf.Min(101-Mathf.Abs(u),Mathf.Min(y-74,188-y));
        }
        int WaterEdge(int x,int y)
        {
            int edge=PoolEdge((x-160)*1000/(830+y),y);
            if(maze.Room==maze.Hole)
                edge=Mathf.Min(edge,Mathf.Max(Mathf.Abs(x-160)-21,Mathf.Abs(y-131)-17));
            return edge;
        }
        void WaterMark(int x,int y,int ink,float strength)
        {
            int edge=WaterEdge(x,y);
            if(edge>0)p.MixDot(x,y,ink,strength*Ease(edge/5f));
        }
        void WaterReflection(int x,int y,int f,int seed)
        {
            // The wet part of the cube grows across its footprint. Separately
            // mask each reflected row so a long silhouette never spills onto tile.
            float wet=Ease((WaterEdge(x,y)+7)/19f);
            if(wet<=0)return;
            int length=f==4?22:7;
            for(int i=0;i<length;i++)
            {
                int v=y+i*2+4;
                if(v>=188)break;
                int u=x+(int)(Mathf.Sin(maze.Age*.16f+i)*2);
                int width=f<4?6:(i<8?3:i<15?6:i<18?9:4);
                int col=f==4?Shade(0x160609,105+i*4):Shade(0xe6dbbb,133-i*17);
                int rows=i%3==0?1:2;
                for(int j=0;j<rows;j++)for(int k=-width;k<width;k++)
                    WaterMark(u+k,v+j,col,wet);
                if(f==4 && i==20 && (maze.Age+seed)%193<29)
                {
                    WaterMark(u-2,v,0xe9baba,wet);
                    WaterMark(u+2,v,0xe9baba,wet);
                }
            }
        }
        struct Ripple { public int X,Y,Tick; public float Wet; }
        readonly Ripple[] wake=new Ripple[6];
        void LeaveRipple(bool moving)
        {
            if(maze.Slide>0 || maze.Drop>0 || maze.Age%(moving?8:24)!=0)return;
            int y=FloorY(maze.Z),x=FloorX(maze.X,y);
            float wet=Ease((WaterEdge(x,y)+7)/19f);
            if(wet<=0)return;
            wake[maze.Age/8%wake.Length]=new Ripple{X=x,Y=y,Tick=maze.Age,Wet=wet};
        }
        static readonly int[] Concrete={0x879657,0x699798,0x805b3e,0x797371,0x963532};
        static readonly int[] Pool={0x555e54,0x313f3e,0x301f11,0x222332,0x60080f};
        static readonly int[] Bulb={0xf1ffbb,0xbbe7ee,0xffb26e,0xd5a6ae,0xff3428};
        static int Noise(int x,int y,int seed)
        {
            unchecked
            {
                uint a=(uint)(x*11771+y*64489+seed*991);
                a=(a^(a>>13))*1597334677u;
                return (int)((a^(a>>16))&255);
            }
        }
        static int Shade(int c,int l)
        {
            l=Mathf.Max(0,l);
            return (Mathf.Min(255,((c>>16)*l)>>8)<<16) |
                (Mathf.Min(255,(((c>>8)&255)*l)>>8)<<8) | Mathf.Min(255,((c&255)*l)>>8);
        }
        static int FloorY(int z){return 131+z*82/100;}
        static int FloorX(int x,int y){return 160+x*(890+y-60)/1000;}
        static int Falloff(int x,int y,int power){return power*1800/(1800+x*x+y*y);}
        void BakeRoom()
        {
            int f=maze.Floor,r=maze.Room,s=maze.Style[r];
            int left=60+s%44,right=220+s%35,lit=Bulb[f],tile=Concrete[f];
            int size=f==0?12:f==1?33:f==2?20:9;
            int lamp=s%2==0?left:right;
            bool twin=(f<2 && s%5==0) || clue==RoomClue.Window || clue==RoomClue.Tube;
            int ambient=93-f*13;
            bool pool=f>=3 || (f==2 && s%2==0);
            p.Box(0,0,320,224,0x040405);
            for(int j=4;j<216;j++)
            {
                int edge=FloorX(-137,j);
                for(int i=3;i<317;i++)
                {
                    int u=(i-160)*1000/(890+j-60);
                    int v=(j-58)*100/82;
                    bool side=i<edge || i>=320-edge;
                    bool wall=j<58 || side;
                    int light=ambient+Falloff(i-left,j-32,200)+Falloff(i-right,j-45,155);
                    light+=Falloff(i-160,j-161,50);
                    if(f<3)
                    {
                        int cast=i-lamp-(j-36)*(lamp-160)/330;
                        int spread=Falloff(cast,(j-31)/2,259-f*25);
                        light=23-f*6+spread+Falloff(i-160,j-121,33);
                        if(twin)light+=Falloff(i-(s%2==0?right:left),(j-27)/2,148);
                        if(!wall)
                        {
                            // Dim mirrored light on old wax. Long dark bands continue
                            // the closed bays and the tiled columns into the floor.
                            int line=i-lamp+(Noise(i/4,j/2,s)%7)-3;
                            light+=Falloff(line*4,(j-140)/2,120-f*17);
                            if(f==1 && Mathf.Abs(line)<12 && Mathf.Abs(j-154)<4)light+=80;
                            if(f==0 && (i+4)%61<6)light=light*3/4;
                        }
                    }
                    int grain=Noise(i,j,s),stain=Noise((u+210)/7,(v+72)/8,s);
                    int wet=Noise((i+j/13)/19,j/21,s);
                    int paint=tile;
                    if(wall)
                    {
                        int deep=side?Mathf.Min(i,319-i)*54/edge:j;
                        if(side)light=light*deep/70;
                        int tx=side?v+120:u+210;
                        int grout=f>=3?8:f==1?12:24;
                        if(deep%grout==0 || tx%grout==0)light=light*6/10;
                        if(deep>49 || deep<9)light/=2;
                        if(deep>38 && f<3)paint=f==0?0x485033:f==1?0x314949:0x483122;
                        if(deep==39 && f<3)light+=32;
                        if(Noise(tx/3,1,s)<32+15*f && deep<Noise(tx/2,1,s)%52)light-=23+5*f;
                    }
                    else
                    {
                        if(v<12)light=light*(v+6)/18;
                        if(Mathf.Abs(u)>112)light=light*(154-Mathf.Abs(u))/43;
                        bool water=pool && PoolEdge(u,j)>0;
                        if(water)
                        {
                            paint=Pool[f];
                            // Break the reflection of the surviving tube into horizontal ripples.
                            int swell=Noise(i/12,j/3,s),crest=Noise((i+swell/40)/5,j,s);
                            int offset=(swell-128)/11+(crest-128)/16;
                            int dx=i-(s%2==0?left:right)+offset;
                            int stripe=Falloff(dx*2,(j-112)/2,184);
                            light=40+grain/8+crest/5+stripe;
                            if(crest>186 && stripe>49)paint=Shade(lit,126+(crest-186)*2);
                            if(Mathf.Abs(Mathf.Abs(u+offset/2)-64)<14 && j>94)
                            {
                                light=light*2/5;
                                if((j+offset/4)%7==0)light+=36;
                            }
                            if(j==75 || j==187 || Mathf.Abs(u)==100)light+=40;
                        }
                        else
                        {
                            int a=(u+240)%size,b=v%size;
                            if(a==0 || b==0)light=light*6/10;
                            else if(a==1 || b==1)light+=9;
                            light+=Noise((u+240)/size,v/size,s)/12-12;
                            if(f>=2 && wet<48 && grain<stain)light/=2;
                            if(f==2)
                            {
                                // A steel inspection walkway, corroded through to the dark below.
                                if(a>1 && b>1 && (a%4)==0)light/=3;
                                if((Mathf.Abs(u)==103 || Mathf.Abs(u)==106) && grain>62)paint=0xc18946;
                            }
                            if(f==1 && (a==1 || b==1))light+=7;
                            if(f==0 && Mathf.Abs(u)>103 && Mathf.Abs(u)<106 && grain>139)
                                paint=0x867c40;
                        }
                        for(int k=-1;k<=1;k+=2)
                        {
                            int d=u-k*ServiceMaze.AnchorX;
                            if(Mathf.Abs(d)>33)continue;
                            for(int m=-1;m<=1;m+=2)
                            {
                                if(!maze.Pillar(r,k,m))continue;
                                int e=j-FloorY(ServiceMaze.AnchorZ*m);
                                if(e>=0 && e<32 && Mathf.Abs(d-e*k/3)<(f==1?22:15))light=light*(36+e)/73;
                                if(e*e*3+d*d<310)light/=2;
                            }
                        }
                    }
                    if(stain<30+f*14 && wet<80+f*17)light=light*(f<2?5:4)/6;
                    light+=(grain-128)/(f<3?17:10-f)+(wet-128)/14+(stain-128)/18;
                    if(f<3)
                    {
                        int edgeLight=Mathf.Min(244,Mathf.Min(i,320-i)*6+22);
                        light=light*edgeLight/244;
                        if(j>161)light=light*(245-j)/84;
                    }
                    if(j>200)light=light*(216-j)/16;
                    p.Dot(i,j,Shade(paint,Mathf.Max(9,light)));
                }
            }
            DressWall(f,s,r,left,right,lamp,twin);
            WallDetail(f,s);
            if(clue==RoomClue.Wire)FrayedCable(s);
            for(int i=0;i<(f<2?3:f==2?19:32);i++)
            {
                int u=39+Noise(i,s,5)%239,v=59+Noise(i,s,6)%138;
                if(pool && Mathf.Abs(u-160)<96 && v>74 && v<184)continue;
                int w=2+Noise(i,s,14)%6;
                p.Box(u,v,w,2,Shade(tile,39));
                p.Box(u+1,v-1,w-1,2,Shade(tile,105));
                if(i%3==0)Limb(u,v,u-w,v+w,1,Shade(tile,53));
            }
            if(clue==RoomClue.Blood)Bloodstain(clueSide,s);
            if(clue==RoomClue.Wear || clue==RoomClue.Wax)ThresholdWear(s);
            if(clue==RoomClue.Glass)BrokenGlass(s);
            p.ResetDepth();
            projectRoom=true;
            for(int d=0;d<4;d++)
                if(maze.Open(r,d))DrawPassage(d,tile,lit,maze.Seen[maze.Next(r,d)]);
            projectRoom=false;
            if(r==maze.Hole)
            {
                for(int k=0;k<6;k++)p.Box(139+k,114+k,42-2*k,35-2*k,Shade(tile,k==0?168:72-k*14));
                p.Box(145,119,30,25,0x010101);
                for(int k=0;k<5;k++)p.Box(146+k*7,145,3,3,Shade(lit,97));
            }
            else if(f==2)
            {
                int x=s%2==1?120:197;
                p.Box(x-2,162,24,11,Shade(tile,36));
                for(int i=0;i<7;i++)p.Box(x+i*3,163,1,9,Shade(tile,118));
                if(clue==RoomClue.Drain)DrainRust(x);
            }
            projectRoom=roomSolid=true;
            for(int n=0;n<4;n++)
            {
                int sx=n%2==0?-1:1,sz=n<2?-1:1;
                if(maze.Pillar(r,sx,sz))DrawObstacle(maze.Obstacle(r,sx,sz));
            }
            roomSolid=projectRoom=false;
        }
        void DressWall(int f,int s,int room,int left,int right,int lamp,bool twin)
        {
            int tile=Concrete[f],lit=Bulb[f];
            int dark=Shade(tile,31);
            // Low ceiling, repeating closed storefronts, then a disused transfer hall.
            p.Box(15,4,290,8,Shade(tile,26));
            for(int i=18;i<305;i+=32)p.Box(i,5,1,7,Shade(tile,57));
            for(int n=0;n<2;n++)
            {
                int x=n==0?left:right;
                bool on=x==lamp || twin;
                int a=n==0?40:191;
                if(f==0)
                {
                    for(int bay=0;bay<2;bay++)
                    {
                        int u=a+bay*46,brightness=on?162:64;
                        bool raised=clue==RoomClue.Shutter && n==bay && ClueHalf(n);
                        int gap=raised?12:Noise(n,bay,s)%7;
                        p.Box(u-2,19,46,40,dark);
                        p.Box(u-1,21,44,36,0x040603);
                        for(int y=25;y<57-gap;y+=3)
                        {
                            int l=brightness-y*2/3;
                            p.Box(u,y,42,2,Shade(tile,l));
                            p.Box(u,y,42,1,Shade(tile,l+27));
                        }
                        if(raised)
                        {
                            p.Box(u+1,45,39,1,Shade(tile,105));
                            p.Box(u+3,54,23,1,Shade(lit,53));
                            p.Box(u+28,54,9,1,Shade(lit,36));
                        }
                        p.Box(u-1,20,44,5,Shade(tile,brightness));
                        p.Box(u+10,19,22,4,Shade(tile,49));
                        for(int k=0;k<6;k++)
                            p.Box(u+13+k*3,20,2,1+Noise(k,n,s)%2,Shade(lit,74));
                        p.Box(u-4,15,4,44,Shade(tile,brightness-51));
                        p.Box(u-4,16,1,42,Shade(tile,brightness+16));
                    }
                }
                if(f==1)
                {
                    p.Box(a+8,21,54,27,0x070e0b);
                    for(int j=0;j<8;j++)
                    {
                        int v=23+j*3;
                        p.Box(a+10,v,50,2,Shade(tile,(on?156:85)-j*6));
                        if(j==6)p.Box(a+29,v,19,2,dark);
                    }
                    if(clue==RoomClue.Slat && ClueHalf(n))
                    {
                        p.Box(a+10,32,50,2,0x070e0b);
                        Limb(a+10,32,a+58,38,2,Shade(tile,on?147:97));
                    }
                    p.Box(a+8,48,55,2,Shade(tile,on?145:70));
                    p.Box(a+33,22,2,26,Shade(tile,48));
                    p.Box(a+63,22,1,31,Shade(tile,50));
                }
                if(f==2)
                {
                    int u=a+(n==0?21:71);
                    p.Box(u-7,7,12,51,dark);
                    for(int i=0;i<9;i++)p.Box(u-6+i,7,1,50,Shade(tile,41+(4-Mathf.Abs(i-4))*22));
                    p.Box(u-8,44,14,4,Shade(tile,53));
                    p.Box(u-8,44,14,1,Shade(tile,128));
                }
                // A broken ballast casts almost no light on its side of the room.
                p.Box(x-23,9,46,7,0x0a0e0a);
                p.Box(x-22,10,44,5,Shade(tile,on?175:45));
                if(!on || f==4)continue;
                // Diffuse halo on the stained soffit, retaining the hard tube edge.
                for(int j=-7;j<=7;j++)
                for(int i=-34;i<=34;i++)
                {
                    int dx=Mathf.Max(0,Mathf.Abs(i)-14);
                    int power=260-10*j*j-dx*dx+Noise(i,j,room)/9;
                    if(power>65)p.Dot(x+i,12+j,Shade(tile,power));
                }
                p.Box(x-18,11,36,3,lit);
                p.Box(x-16,12,32,1,0xfcfff5);
            }
            if(f==2 || f==4 || (f==0 && s%3==0))
            {
                for(int k=0;k<=f;k++)
                {
                    int a=23+Noise(k,41,s)%70;
                    if((k+s)%2==0)a=226;
                    int length=38+Noise(k,61,s)%45;
                    int sag=6+Noise(k,53,s)%18;
                    for(int j=0;j<length;j++)
                    {
                        int u=a+j;
                        if(u>=130 && u<=190)continue;
                        p.Dot(u,7+sag*4*j*(length-j)/(length*length),0x080908);
                    }
                }
            }
        }
        void Limb(int x,int y,int a,int b,int thick,int ink)
        {
            int n=Mathf.Max(Mathf.Abs(a-x),Mathf.Abs(b-y))+1;
            for(int i=0;i<=n;i++)
                p.Box(x+(a-x)*i/n-thick/2,y+(b-y)*i/n,thick,thick,ink);
        }
        // At a few junctions the damp seam occasionally draws a bead back
        // up from the floor. Nothing points, flashes or appears on the HUD.
        void Seep(int side,int seed)
        {
            int dx=ServiceMaze.DX[side],dz=ServiceMaze.DZ[side];
            int cross=-ServiceMaze.Hinge(side)*10;
            int y=FloorY(dz*(ServiceMaze.H-10)+dx*cross);
            int x=FloorX(dx*(ServiceMaze.W-10)-dz*cross,y);
            int wet=Concrete[maze.Floor],phase=(maze.Age+seed)%156;
            for(int i=-4;i<=4;i++)
            {
                int l=Noise(i,side,seed);
                p.Box(x+i,y+l%2,1,1+l%3,Shade(wet,50+l/5));
            }
            if(phase<42)
            {
                int lift=phase*phase/163;
                int brightness=78+Mathf.Min(phase,42-phase)*3;
                p.Box(x,y-lift,1,2,Shade(Bulb[maze.Floor],brightness));
                if(phase<17)p.Box(x-2,y+1,4,1,Shade(wet,145-phase*4));
            }
        }
        // The surface closes in on a dry patch beside the passage.
        // Use the same broken highlights and water mask as the cube's wake.
        void InwardRing(int side,int seed)
        {
            int t=(maze.Age+seed)%117;
            if(t>=54)return;
            int dx=ServiceMaze.DX[side],dz=ServiceMaze.DZ[side];
            int y=131+dz*42+dx*6,x=FloorX(dx*83-dz*7,y);
            int w=2+(53-t)/4;
            float wet=.66f*Ease(Mathf.Min(t,54-t)/10f);
            for(int i=-w;i<=w;i++)
            {
                int h=(int)Mathf.Sqrt(w*w-i*i)/2;
                int glint=Shade(Bulb[maze.Floor],105+Noise(i,t/5,seed)%60);
                if((i+t/5)%5!=0)WaterMark(x+i,y+h,glint,wet);
                if(i%3!=0)WaterMark(x+i,y-h,glint,wet);
            }
        }
        // Stain the last dry tiles before the jambs are drawn. Thin blood
        // catches the light around a dark clot with a few wet flecks.
        static readonly string[] BloodPatch={
            "   .      ..     .   ",
            "      .. .rr.        ",
            " .   .rrrroor..   .  ",
            "   .rr*roooorr...    ",
            "  .rroooooorroorr.   ",
            "    .roooor*roorr... ",
            " . ..rrooorrrr..     ",
            "     .r*rr..  .   .  ",
            "   . .rr.   .        ",
            "       .        .    ",
            "  .        .         "
        };
        void Bloodstain(int side,int seed)
        {
            int dx=ServiceMaze.DX[side],dz=ServiceMaze.DZ[side];
            int along=dx==0?ServiceMaze.H-9:ServiceMaze.W-14;
            int across=-ServiceMaze.Hinge(side)*6,flip=seed%2==0?1:-1;
            int cy=FloorY(dz*along+dx*across);
            for(int j=0;j<BloodPatch.Length;j++)
            for(int i=0;i<BloodPatch[j].Length;i++)
            {
                char mark=BloodPatch[j][i];
                if(mark==' ')continue;
                int grain=Noise(i,j,seed);
                if(mark=='.' && grain<76)continue;
                int u=(i-10)*flip,v=5-j;
                int y=cy+v*dz+u*dx;
                int x=FloorX(dx*along-dz*across,y)+v*dx-u*dz;
                if(WaterEdge(x,y)>0)continue;
                int ink=mark=='o'?0x200104:mark=='*'?0x892e25:0x60090b;
                p.MixDot(x,y,Shade(ink,178+grain/3),mark=='.'?.49f:.86f);
            }
        }
        void DrawHunter()
        {
            // Use the existing non-lethal pause at the threshold. The leading
            // hand plants first, then the head and shoulders come through.
            int hx=maze.HX,hz=maze.HZ;
            int gapX=ServiceMaze.W-Mathf.Abs(hx),gapZ=ServiceMaze.H-Mathf.Abs(hz);
            int side=gapX<gapZ?(hx>0?1:3):(hz>0?2:0);
            int dx=ServiceMaze.DX[side],dz=ServiceMaze.DZ[side];
            int gap=Mathf.Min(gapX,gapZ);
            float fold=maze.Open(maze.Hunter,side)?Ease((32-gap)/32f)*Ease((44-Mathf.Abs(dx*hz-dz*hx))/26f):0;
            float progress=1-maze.ArrivalLeft/(float)ServiceMaze.ArrivalTicks;
            bool entering=maze.ArrivalLeft>0 && gap==0;
            int plant=0;
            int y=FloorY(hz),x=FloorX(hx,y);
            if(entering && dx!=0)
            {
                // Side passages are open in section all the way to the edge.
                // Start the longest limb just off screen. Slow the reach as
                // it catches on the sill, then pull the torso through.
                int outside=dx<0?-20:PixelScreen.W+20;
                int sill=x;
                float travel=progress*.65f+Ease(progress)*.35f;
                x=Mathf.RoundToInt(Mathf.Lerp(outside,sill,travel));
                int toSill=Mathf.Abs(sill-x);
                plant=Mathf.Min(toSill,Mathf.RoundToInt(14*Ease(progress*2)));
            }
            else if(entering)
            {
                hz+=dz*Mathf.RoundToInt((dz>0?49:30)*(1-Ease(progress)));
                y=FloorY(hz);
                plant=Mathf.RoundToInt(12*Mathf.Sin(progress*3.14159f));
            }
            // Only the end walls have a lintel to cut away. The side
            // jambs and open leaves already participate in the depth test.
            if(dz!=0 && fold>0)
            {
                int lift=Mathf.RoundToInt(72*(1-fold));
                p.Clip(0,dz<0?30-lift:0,320,dz>0?201+lift:224);
            }
            p.Actor(hz+4);
            LungePose pose=ReadLunge(fold);
            if(maze.Floor<2)Visitor(x,y,fold,dx*plant,dz*plant,pose);
            else if(maze.Floor<4)Dredger(x,y,fold,dx*plant,dz*plant,pose);
            else Witness(x,y,fold,dx*plant,dz*plant,pose);
            p.EndDepth();
            if(dz!=0 && fold>0)p.Clip();
        }
        void Visitor(int x,int y,float fold,int pullX,int pullY,LungePose pose)
        {
            const int bone=0x060506,glint=0x686451;
            float t=maze.Age*.52f;
            int a=x+(int)(Mathf.Sin(t)*4)-pullX/2,b=y-26+(int)(Mathf.Cos(2*t)*3+fold*11)-pullY/2;
            a+=pose.Lean;b+=pose.Drop;
            int brace=Mathf.RoundToInt(pose.Load*10);
            for(int s=-1;s<=1;s+=2)
            {
                int knee=x+s*(9+(int)(6*Mathf.Sin(t*s)));
                int toe=x+s*6+(int)(Mathf.Sin(t)*6);
                Limb(a,b+9,knee,y-11,4,bone);
                Limb(knee,y-11,toe,y,2,bone);
                int elbow=a+s*(19-(int)(fold*10)),hand=x+s*(int)Mathf.Lerp(21+(int)(9*Mathf.Cos(t)),10,fold)-pullX;
                int high=b-9+(int)(s*Mathf.Sin(t)*8+fold*10);
                int palm=y-pullY;
                if(pullX*s>0)
                {
                    // The trailing arm stays back until the chest clears the frame.
                    hand+=pullX;elbow+=pullX/2;palm-=Mathf.Abs(pullX)/3;
                }
                high-=brace;
                hand+=pose.Lean-s*brace;
                palm-=brace*2-Mathf.RoundToInt(pose.Strike*pose.Z*9);
                Limb(a,b,elbow,high,3,bone);
                Limb(elbow,high,hand,palm-6,3,bone);
                Limb(elbow+s,high+1,hand+s,palm-8,1,glint);
                for(int k=0;k<4;k++)Limb(hand,palm-7,hand+s*(k-2)*2,palm+k,1,bone);
            }
            Limb(a,b-1,x,y-13,7,bone);
            for(int j=0;j<6;j++)Limb(a-7+j/2,b+j*2,a+7-j/2,b+j*2-3,2,bone);
            int face=a+Mathf.RoundToInt((5+Mathf.Cos(t*.44f)*4-fold*4)*(1-pose.Strike-pose.Load))+pose.Lean/3;
            b+=(int)(fold*5);
            Limb(a,b,face,b-13,4,bone);
            p.Disc(face,b-15,6,bone);
            Limb(face-4,b-18,face-1,b-11,1,glint);
            p.Box(face-2,b-16,2,1,0xcbbdaa);p.Dot(face+2,b-18,0xe1d3ae);
            if(brace>=5)p.Box(face-3,b-17,7,2,0xf5ddaa);
        }
        // Clip against each end of the tunnel in its own moving room.
        // The middle of the pan is completely behind the intervening wall.
        bool PassageCube(ref int x,ref int y,int dx,int dz,int u,int v)
        {
            int elapsed=ServiceMaze.Pan-maze.Slide;
            bool leaving=elapsed<maze.Slide;
            int tick=Mathf.Min(elapsed,maze.Slide);
            if(tick>=5)return false;
            if(leaving)
            {
                x=maze.Previous<0?entryX:FloorX(dx*(ServiceMaze.W+ServiceMaze.Threshold),131);
                y=maze.Previous<0?entryY:FloorY(dz*(ServiceMaze.H+ServiceMaze.Threshold));
            }
            else
            {
                x+=dx*320;y+=dz*224;
                dx=-dx;dz=-dz;
            }
            x-=u;y-=v;
            int rimX=x+dx*12,rimY=y-7+dz*12;
            p.Clip(dx<0?rimX:0,dz<0?rimY:0,dx>0?rimX:320,dz>0?rimY:224);
            int travel=tick*6;
            x+=dx*travel;y+=dz*travel;
            return true;
        }
        bool occupiedPan;
        void DrawService()
        {
            if(maze.Finished || awaitingStreet)return;
            if(currentRoom==null)
            {
                currentRoom=new Color32[320*224];oldRoom=new Color32[currentRoom.Length];
            }
            if(cachedRoom!=maze.Room)
            {
                System.Array.Clear(wake,0,wake.Length);
                Color32[] swap=oldRoom;oldRoom=currentRoom;currentRoom=swap;
                if(maze.Previous<0 && maze.Slide>0)
                {
                    // Freeze the actual departing platform behind the moving cube.
                    DrawDescent();
                    V exit=Project(new V(this.x,0,z));
                    entryX=Mathf.RoundToInt(exit.X);entryY=Mathf.RoundToInt(exit.Y)+7;
                    p.Capture(oldRoom);
                }
                else if(maze.Slide>0 && maze.Hunter==maze.Previous)
                {
                    // The pursuer stays in the room the player just left.
                    p.Slide(oldRoom,0,0);DrawHunter();p.Capture(oldRoom);
                }
                serviceSide=-1;entry=0;
                clueSide=maze.ClueDirection();clue=ChooseClue();
                BakeRoom();
                occupiedPan=maze.Slide>0 && maze.Hunter==maze.Room;
                if(occupiedPan)DrawHunter();
                p.Capture(currentRoom);cachedRoom=maze.Room;
            }
            else if(occupiedPan && maze.Slide==0)
            {
                // Release the frozen pose before the chase resumes.
                occupiedPan=false;BakeRoom();p.Capture(currentRoom);
            }
            int f=maze.Floor,s=maze.Style[maze.Room];
            bool water=f>=3 || (f==2 && s%2==0);
            bool visible=maze.Drop<19;
            int y=FloorY(maze.Z),x=FloorX(maze.X,y);
            if(maze.Slide>0)
            {
                int dx=ServiceMaze.DX[maze.Direction],dz=ServiceMaze.DZ[maze.Direction];
                float pan=Ease(1-maze.Slide/(float)ServiceMaze.Pan);
                int u=(int)(dx*320*pan),v=(int)(dz*224*pan);
                p.Slide(oldRoom,-u,-v);p.Slide(currentRoom,dx*320-u,dz*224-v);
                visible=PassageCube(ref x,ref y,dx,dz,u,v);
            }
            else
            {
                p.Slide(currentRoom,0,0);
                if(maze.Drop==0 && maze.Room!=maze.Hole)
                    p.Spill(x,y,maze.Z<0?30:36);
                Unoccupied(f,s);
                p.Actor(-200);
                if(water)
                {
                    int bulb=s%2==0?60+s%44:220+s%35;
                    bool current=clue==RoomClue.Current;
                    int flowX=current?ServiceMaze.DX[clueSide]*(maze.Age/3%167):0;
                    int flowY=current?ServiceMaze.DZ[clueSide]*(maze.Age/3%109):0;
                    for(int i=0;i<156;i++)
                    {
                        // The reflected flecks drift together. The cube's wake stays put.
                        int j=77+(i*47+s+flowY+109)%109;
                        int u=160+(i*131+s+flowX+167)%167-83;
                        float phase=Mathf.Sin(i*6.18f+maze.Age*(current?.048f:.09f));
                        if(!current)u+=(int)(5*Mathf.Sin(i+maze.Age*.12f));
                        if(phase<.1f || (maze.Room==maze.Hole && Mathf.Abs(u-160)<26 && Mathf.Abs(j-131)<19))continue;
                        p.Box(u,j,2+i%7,1,Shade(Bulb[f],(int)(phase*Falloff(u-bulb,0,200))));
                    }
                    if(maze.Drop==0)
                    {
                        // Ripples stay where the cube disturbed the surface.
                        foreach(Ripple ring in wake)
                        {
                            int a=maze.Age-ring.Tick;
                            if(ring.Tick==0 || a>=48)continue;
                            int w=7+a/3;
                            for(int i=-w;i<=w;i++)
                            {
                                int h=(int)Mathf.Sqrt(w*w-i*i)/2;
                                int glint=Shade(Bulb[f],(48-a)*(2+Noise(i,a/4,s)%3));
                                int u=ring.X+i;
                                if((i+a/4)%5!=0)WaterMark(u,ring.Y+h,glint,ring.Wet);
                                if(i%3==0)WaterMark(u,ring.Y-h,glint,ring.Wet);
                            }
                        }
                    }
                }
                if(f>=2)CeilingLeak(f,s);
                if(clue==RoomClue.Seep)Seep(clueSide,s);
                if(clue==RoomClue.Ripples)InwardRing(clueSide,s);
                p.EndDepth();
                if(maze.Hunter==maze.Room && maze.HZ<=maze.Z)DrawHunter();
                if(maze.Hunter>=0 && maze.Hunter!=maze.Room && maze.Alert<27)
                {
                    for(int d=0;d<4;d++)if(maze.Open(maze.Room,d) && maze.Next(maze.Room,d)==maze.Hunter)
                    {
                        // A glint at the far end of a side passage recedes
                        // into shadow just before the reaching hand appears.
                        int a=160+ServiceMaze.DX[d]*153,b=d==0?40:d==2?195:112;
                        int light=256;
                        if(ServiceMaze.DX[d]!=0)
                        {
                            int remaining=ServiceMaze.W+maze.HX*ServiceMaze.DX[d];
                            light=Mathf.Clamp(remaining*9,0,256);
                        }
                        if(f==4)p.Box(a,b-3,1,5,Shade(0xae4830,light));
                        else
                        {
                            p.Dot(a-3,b,Shade(0xd6c7a9,light));
                            p.Dot(a+2,b+(f<2?-2:3),Shade(0xc7b797,light));
                        }
                    }
                }
            }
            if(visible)
            {
                if(maze.Slide==0)p.Actor(maze.Z+ServiceMaze.HalfCube);
                if(maze.Drop==0)
                {
                    p.Box(x-9,y-2,18,5,0x171316);
                    if(water && maze.Slide==0)
                    {
                        p.Actor(-200);
                        WaterReflection(x,y,f,s);
                        p.Actor(maze.Z+ServiceMaze.HalfCube);
                    }
                }
                roomCX=x;roomCY=y-7+maze.Drop;
                orthographicRoom=true;Camera3(.63f,0,4000,0,0);
                SolidCube(new V(0,0,0),7*(1-maze.Drop/19f),roll,pitch);
                orthographicRoom=false;
                if(maze.Slide>0)p.Clip();
                p.EndDepth();
            }
            if(maze.Slide==0 && maze.Hunter==maze.Room && maze.HZ>maze.Z)DrawHunter();
            // Voltage dips travel across the raster before the thing reaches the doorway.
            int blink=(maze.Age+s)%403;
            if((blink==3 || blink==6 || maze.Alert>44) && !paused)
                for(int j=maze.Age%3;j<224;j+=3)p.Box(0,j,320,1,0x0a0809);
            if(maze.Dead)
            {
                p.Box(0,0,320,224,0x060505);
                for(int j=0;j<200;j++)
                {
                    int w=29+Noise(j/6,2,s)%8+(j<80?j/3:(180-j)/5);
                    p.Box(160-w,8+j,2*w,1,Shade(Concrete[f],Noise(j,3,s)/5));
                }
                if(maze.Floor<2)
                {
                    p.Box(127,71,8,5,0xd1c5ab);p.Box(173,54,8,4,0xccc0a9);
                }
                else if(maze.Floor<4)Mask(160,73,5);
                else Maw(160,65,4);
            }
            if(maze.Drop>15 || (maze.Floor>0 && maze.Age<19))
            {
                int c=maze.Drop>15?Mathf.Min(112,(maze.Drop-15)*5):112-maze.Age*6;
                p.Box(0,0,320,c,Black);p.Box(0,224-c,320,c,Black);
                if(maze.Drop>24 && !clean)
                {
                    Caption("+"+(level+2),160,89,Gold,2);
                    Score(score,160,116,2,White,Black);
                }
            }
        }
    }
}
