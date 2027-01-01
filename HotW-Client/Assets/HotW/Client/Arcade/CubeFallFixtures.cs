using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        // Coordinates use the same X/Z plane as ServiceMaze. Height goes up
        // from the floor. Faces write their depth into the cached room.
        static V At(int x,int z,int height){return new V(x,-height,z);}
        void Plinth(int x,int z,int w,int d,int low,int high,int color)
        {
            V a=At(x-w,z+d,high),b=At(x+w,z+d,high);
            V c=At(x+w,z-d,high),e=At(x-w,z-d,high);
            Face(a,b,At(x+w,z+d,low),At(x-w,z+d,low),Shade(color,175));
            Face(e,a,At(x-w,z+d,low),At(x-w,z-d,low),Shade(color,136));
            Face(b,c,At(x+w,z-d,low),At(x+w,z+d,low),Shade(color,119));
            Face(a,b,c,e,color);
        }
        void DrawObstacle(ServiceMaze.Footprint prop)
        {
            int x=prop.X,z=prop.Z,w=prop.HalfX,d=prop.HalfZ;
            bool marked=clue==RoomClue.Pair && (x*ServiceMaze.DX[clueSide]+z*ServiceMaze.DZ[clueSide]>0);
            int tile=Concrete[maze.Floor];
            int lit=(maze.Style[maze.Room]%2==0)==(x<0)?1:0;
            if(prop.Kind==ServiceMaze.Fixture.Seats)
            {
                // Three linked vinyl seats. A continuous kickboard closes the
                // gap below them. Their left/right aisles remain unobstructed.
                int vinyl=lit==1?0x486260:0x283d41;
                Plinth(x,z,w,d,0,6,0x162327);
                Plinth(x,z,w,d,6,8,0x455251);
                for(int i=-1;i<=1;i++)
                {
                    int u=x+i*14;
                    Plinth(u,z,6,d-1,8,11,vinyl);
                    Plinth(u,z-d+2,6,2,9,24,Shade(vinyl,178));
                    Line(At(u-5,z-d+5,22),At(u+5,z-d+5,22),Shade(tile,131));
                    if(marked && i==0)
                    {
                        // The vinyl has split all the way through to the stuffing.
                        Line(At(u-4,z+4,12),At(u+3,z-3,12),0x142427);
                        Line(At(u-3,z+4,12),At(u+2,z,12),0x9a9777);
                        Line(At(u-1,z+3,12),At(u+3,z-2,12),0x706c55);
                    }
                    else if((maze.Style[maze.Room]+i)%3==0)
                        Line(At(u-4,z+3,12),At(u+1,z,12),0x132125);
                }
                return;
            }
            if(prop.Round)
            {
                bool tank=prop.Kind==ServiceMaze.Fixture.Vessel;
                int height=tank?49:69;
                for(int i=0;i<16;i++)
                {
                    float t=i*.3926991f;
                    int x0=x+Mathf.RoundToInt(w*Mathf.Sin(t)),z0=z+Mathf.RoundToInt(d*Mathf.Cos(t));
                    int x1=x+Mathf.RoundToInt(w*Mathf.Sin(t+.3926991f)),z1=z+Mathf.RoundToInt(d*Mathf.Cos(t+.3926991f));
                    int brightness=67+lit*47+(int)(46*Mathf.Cos(t+(x>0?.82f:-.82f)));
                    int face=tank?0x886343:tile;
                    for(int j=0;j<height;j+=8)
                    {
                        int top=Mathf.Min(height,j+8);
                        int light=brightness+Noise(i,j,maze.Room)/12;
                        if(j==0 || j>=height-10)light=light*2/5;
                        if(tank && (j==8 || j==32))light/=2;
                        Face(At(x0,z0,j),At(x1,z1,j),At(x1,z1,top),At(x0,z0,top),Shade(face,light));
                        Line(At(x0,z0,j),At(x1,z1,j),Shade(face,light/2));
                        if(!tank)Line(At(x0,z0,j),At(x0,z0,top),Shade(face,light*2/3));
                    }
                    Face(At(x0,z0,height),At(x1,z1,height),At(x,z,height),At(x,z,height),Shade(face,37+lit*30));
                }
                if(marked && !tank)
                {
                    // Mineral deposits left by two earlier flood levels.
                    int chalk=maze.Floor==4?0x97312e:0x968391;
                    for(int i=-3;i<3;i++)
                    {
                        float t=i*.3926991f;
                        int a=x+Mathf.RoundToInt(w*Mathf.Sin(t)),b=z+Mathf.RoundToInt(d*Mathf.Cos(t));
                        int c=x+Mathf.RoundToInt(w*Mathf.Sin(t+.3926991f)),e=z+Mathf.RoundToInt(d*Mathf.Cos(t+.3926991f));
                        Line(At(a,b,15),At(c,e,15),Shade(chalk,181));
                        if(i!=1)Line(At(a,b,19),At(c,e,19),Shade(chalk,131));
                    }
                }
                if(tank)
                {
                    Plinth(x,z,5,5,height,height+4,0x3c2619);
                    Plinth(x,z,3,3,height+4,height+17,0x503420);
                    Plinth(x,z+d-2,4,2,21,29,0x1a1714);
                    Line(At(x-2,z+d,26),At(x+2,z+d,26),0xb59a6a);
                    if(marked)
                    {
                        Line(At(x-1,z+d,20),At(x-1,z+d,6),0x36150c);
                        Line(At(x,z+d,20),At(x,z+d,9),0x934520);
                        Line(At(x+2,z+d,20),At(x+2,z+d,15),0x713318);
                    }
                }
                return;
            }
            if(prop.Kind==ServiceMaze.Fixture.Slab)
            {
                // Smooth black masonry breaking through the last tiled basin.
                Plinth(x,z,w,d,0,78,0x18090d);
                Plinth(x,z,w,d,0,4,0x4b0b0e);
                for(int i=-7;i<9;i+=2)
                {
                    int n=Noise(x,i,z);
                    Line(At(x+i,z+d,4),At(x+i,z+d,7+n%54),Shade(0x64101c,34+n/4));
                }
                Line(At(x-w,z+d,3),At(x-w,z+d,77),0x611116);
                if(marked)
                {
                    Line(At(x-w,z+d,15),At(x+w,z+d,15),0x641d20);
                    Line(At(x-w+2,z+d,19),At(x+w-3,z+d,19),0x511519);
                    Line(At(x+3,z+d,19),At(x+3,z+d,7),0x560e13);
                }
                return;
            }
            Plinth(x,z,w,d,0,6,0x222313);
            Plinth(x,z,w-1,d-1,6,54,Shade(tile,125+lit*70));
            Plinth(x,z,w,d,54,58,Shade(tile,55+lit*38));
            for(int j=14;j<53;j+=10)
                Line(At(x-w+1,z+d-1,j),At(x+w-1,z+d-1,j),Shade(tile,65+lit*32));
            Line(At(x-w+2,z+d-1,8),At(x-w+2,z+d-1,53),Shade(tile,125+lit*52));
            if(marked)
            {
                Line(At(x-5,z+d-1,52),At(x+2,z+d-1,35),0x202012);
                Line(At(x+2,z+d-1,35),At(x-1,z+d-1,23),0x202012);
                Line(At(x+1,z+d-1,38),At(x+6,z+d-1,43),0x30301b);
            }
            for(int i=-8;i<10;i++)
            {
                int stain=Noise(i,17,maze.Room);
                Line(At(x+i,z+d-1,6),At(x+i,z+d-1,7+stain%10),Shade(tile,45+stain/6));
            }
        }

        void Unoccupied(int floor,int seed)
        {
            // An occasional change is tied to where the cube is, not to a HUD cue.
            // Keep the apparition confined to the glass behind the closed blinds.
            if(clue==RoomClue.Window && maze.Hunter<0)
            {
                int side=ServiceMaze.DX[clueSide];
                if(maze.X*side>29 && maze.Z<14)return;
                int x=side<0?70:227;
                int y=26+(int)Mathf.Sin(maze.Age*.028f);
                for(int j=0;j<20;j++)
                {
                    if((y+j-23)%3==2)continue;
                    int w=j<2?2:j<9?4:j<12?3:8;
                    p.Box(x-w,y+j,2*w,1,0x121e20);
                }
            }
            if(clue==RoomClue.Tube)FailingTube(seed);
            if(floor==0 && (seed%3!=1 || clue==RoomClue.Mirror))
            {
                int x=seed%2==0?240:76;
                if(clue==RoomClue.Mirror)
                {
                    // The highlight has stopped following the cube.
                    int dx=ServiceMaze.DX[clueSide],dz=ServiceMaze.DZ[clueSide];
                    p.Dot(x+4*dx,26+4*dz,0xbac386);
                    p.Dot(x+5*dx,26+5*dz,0x878c5c);
                }
                else p.Dot(x+maze.X/33,26+maze.Z/40,0xbac386);
            }
            if(clue==RoomClue.Gauge)
            {
                int x=seed%2==0?240:76;
                int dx=ServiceMaze.DX[clueSide],dz=ServiceMaze.DZ[clueSide];
                int lift=(maze.Age+seed)%137<8?1:0;
                Limb(x,34,x+5*dx-lift*dz,34+5*dz+lift*dx,1,0xc49765);
                p.Dot(x,34,0x704728);
            }
        }
        void WallDetail(int f,int style)
        {
            int x=style%2==0?240:76;
            if(f==0)
            {
                // A small security mirror, dead or reflecting the same empty bay.
                if(style%3==1 && clue!=RoomClue.Mirror)return;
                p.Box(x-2,9,4,14,0x11120c);
                p.Disc(x,26,8,0x0b0e09);
                p.Disc(x,26,6,0x414329);
                p.Box(x-5,26,11,3,0x181c10);
                if(clue!=RoomClue.Mirror)p.Box(x-3,22,5,1,0xb6b982);
            }
            else if(f==1)
            {
                if(clue==RoomClue.Clock)
                {
                    // The long hand ignores walls. Sample the bearing in map space
                    // before rounding to pixels, including near-cardinal bearings.
                    p.Disc(x,32,10,0x10191b);p.Disc(x,32,8,0x879892);
                    for(int d=0;d<4;d++)
                        p.Dot(x+7*ServiceMaze.DX[d],32+7*ServiceMaze.DZ[d],0x394644);
                    int east=maze.Hole%maze.Size-maze.Room%maze.Size;
                    int south=maze.Hole/maze.Size-maze.Room/maze.Size;
                    float distance=Mathf.Sqrt(east*east+south*south);
                    for(int i=1;i<=7;i++)
                        p.Dot(x+Mathf.RoundToInt(i*east/distance),32+Mathf.RoundToInt(i*south/distance),0x344343);

                    // Leave the tip visible when both hands point the same way.
                    int dx=ServiceMaze.DX[clueSide],dz=ServiceMaze.DZ[clueSide];
                    Limb(x,32,x+4*dx,32+4*dz,2,0x111b1c);
                }
                for(int n=0;n<2;n++)
                {
                    int a=n==0?37:190;
                    p.Box(a,51,93,2,0x17252a);p.Box(a,51,93,1,0x465856);
                    if(clue==RoomClue.Rail && ClueHalf(n))
                    {
                        p.Box(a+30,51,24,2,0x17252a);
                        Limb(a+30,51,a+50,55,1,0x536459);
                        p.Box(a+51,54,2,2,0x876c50);
                    }
                }
            }
            else if(f==2)
            {
                for(int n=0;n<2;n++)
                {
                    int u=n==0?31:190;
                    for(int k=0;k<2;k++)
                    {
                        int y=26+k*15;
                        p.Box(u,y,99,10,0x1c120e);
                        p.Box(u,y+1,99,5,0x563623);p.Box(u,y+2,99,1,0x865634);
                        for(int j=6;j<90;j+=29)p.Box(u+j,y-1,4,12,0x241913);
                    }
                }
                if(clue==RoomClue.Joint)
                {
                    int u=clueSide==3?38:284;
                    p.Box(u-1,40,5,12,0x5e2b12);
                    p.Box(u,41,1,17,0x95532a);
                    p.Box(u+2,45,1,10,0x411508);
                }
                p.Disc(x,34,9,0x180f09);p.Disc(x,34,7,0x663523);
                p.Disc(x,34,6,0x211510);
                if(clue==RoomClue.Gauge)
                {
                    for(int d=0;d<4;d++)
                        p.Dot(x+6*ServiceMaze.DX[d],34+6*ServiceMaze.DZ[d],0x957650);
                }
                else
                {
                    p.Box(x-1,28,2,12,0x6d3822);
                    p.Box(x-6,33,12,2,0x6d3822);
                }
            }
            else if(f==3)
            {
                // A high water line, much higher than the surface the cube crosses.
                p.Box(33,33,254,3,0x19161d);
                for(int i=35;i<285;i++)
                {
                    int n=Noise(i/2,12,style);
                    if(n<84)p.Box(i,36,1,n%21,0x221c21);
                }
                if(clue==RoomClue.Waterline)
                {
                    int start=clueSide==3?35:198;
                    for(int i=0;i<87;i++)
                    {
                        int n=Noise(i/3,19,style);
                        if(n>31)p.Box(start+i,26,1,2+n%5,0x2c252e);
                        if(n>128)p.Dot(start+i,25,0x625761);
                    }
                }
                for(int i=42;i<285;i+=29)
                {
                    p.Box(i,45,14,9,0x100e15);
                    for(int k=1;k<8;k+=2)p.Box(i+1,45+k,12,1,0x36303b);
                    if(clue==RoomClue.Vent && i==(clueSide==3?71:245))
                    {
                        p.Box(i+1,47,12,4,0x07070b);
                        Limb(i+1,48,i+12,53,1,0x625665);
                    }
                }
            }
            else
            {
                // The lights have stopped. Only the lower seams catch the red reflection.
                for(int j=0;j<52;j++)
                {
                    int y=6+j;
                    int ink=Shade(0x7f1920,j*j/24);
                    for(int i=29;i<292;i++)
                        if(Noise(i/2,j/8,style)>j*3)p.Dot(i,y,ink);
                }
                for(int n=0;n<10;n++)
                {
                    int u=32+Noise(n,1,style);
                    p.Box(u,4,2,12+Noise(n,8,style)%39,0x090407);
                }
                if(clue==RoomClue.Seam)
                {
                    int u=clueSide==3?50:269;
                    p.Box(u,24,2,34,0x130406);
                    p.Box(u+2,32,1,26,0x6f1415);
                    p.Box(u+4,45,1,13,0x501011);
                    p.Box(u-3,56,11,2,0x5c1015);
                }
            }
        }
    }
}
