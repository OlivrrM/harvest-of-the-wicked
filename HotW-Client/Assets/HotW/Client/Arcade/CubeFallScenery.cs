using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        // A wall with two bays can only tell left from right. The independent
        // four-way details below also work when the route doubles back.
        static readonly RoomClue[][] WallClues={
            new[]{RoomClue.Shutter,RoomClue.Tube},
            new[]{RoomClue.Slat,RoomClue.Rail,RoomClue.Tube},
            new[]{RoomClue.Joint,RoomClue.Wire,RoomClue.Tube},
            new[]{RoomClue.Vent,RoomClue.Waterline,RoomClue.Tube},
            new[]{RoomClue.Wire,RoomClue.Seam}
        };

        RoomClue ChooseScenery()
        {
            int r=maze.Room,f=maze.Floor,side=maze.ClueDirection();
            int dx=ServiceMaze.DX[side],dz=ServiceMaze.DZ[side];
            int slot=(maze.SceneryOrder+maze.Style[maze.Hole])%6;
            if((slot==2 || slot==4) &&
                maze.Pillar(r,dx-dz,dz+dx) && maze.Pillar(r,dx+dz,dz-dx))
                return RoomClue.Pair;

            if(dx!=0 && slot<4 && (slot!=1 || (maze.Style[r]&64)!=0))
            {
                RoomClue[] options=WallClues[f];
                return options[maze.Style[r]/61%options.Length];
            }
            if(slot==5)return (maze.Style[r]&8)==0?RoomClue.Glass:RoomClue.Wear;
            if(f==0)return RoomClue.Mirror;
            if(f==1)return RoomClue.Wax;
            if(f==2)return (maze.Style[r]&128)==0?RoomClue.Drain:RoomClue.Drip;
            return (maze.Style[r]&128)==0?RoomClue.Current:RoomClue.Drip;
        }

        bool ClueHalf(int bay){return bay==(clueSide==3?0:1);}

        void ThresholdWear(int seed)
        {
            int dx=ServiceMaze.DX[clueSide],dz=ServiceMaze.DZ[clueSide];
            int along=dx==0?ServiceMaze.H-10:ServiceMaze.W-15;
            int across=-ServiceMaze.Hinge(clueSide)*5;
            int cy=FloorY(dz*along+dx*across);
            bool wax=clue==RoomClue.Wax;
            int ink=Shade(Bulb[maze.Floor],wax?157:120);
            // A broken double reflection on the wax, or short scuffs in
            // two parallel tracks across the last few inches of tile.
            for(int k=0;k<2;k++)
            for(int i=-8;i<=8;i++)
            {
                int n=Noise(i,k,seed);
                if(n<38)continue;
                int u=wax?i:k*6-3,v=wax?k*3-1:i;
                int y=cy+v*dz+u*dx;
                int x=FloorX(dx*along-dz*across,y)+v*dx-u*dz;
                if(maze.Floor>=3 && WaterEdge(x,y)>0)continue;
                p.MixDot(x,y,ink,.24f+n/960f);
                if(n>126)p.MixDot(x+1,y+1,ink,.18f);
            }
        }

        // The underside of the near door hides its pane. Leave a few
        // chips on the dry tile at the foot of every broken pane.
        void BrokenGlass(int seed)
        {
            int dx=ServiceMaze.DX[clueSide],dz=ServiceMaze.DZ[clueSide];
            int along=dx==0?ServiceMaze.H-10:ServiceMaze.W-13;
            for(int i=0;i<6;i++)
            {
                int n=Noise(i,23,seed);
                int cross=ServiceMaze.Hinge(clueSide)*(i*3-3);
                int v=along+n%7-3;
                int y=FloorY(v*dz+cross*dx),x=FloorX(v*dx-cross*dz,y);
                int light=Shade(Bulb[maze.Floor],83+n%67);
                p.MixDot(x,y,light,.82f);
                p.MixDot(x+1,y,light,.56f);
                if(i%2==0)p.MixDot(x+1,y-1,light,.62f);
            }
        }

        void DrainRust(int x)
        {
            // Rust follows one edge of the inspection grate.
            int dx=ServiceMaze.DX[clueSide],dz=ServiceMaze.DZ[clueSide];
            int span=dx==0?9:4;
            for(int i=-span;i<=span;i++)
            {
                int u=x+10+dx*11-i*dz,v=167+dz*5+i*dx;
                p.Box(u,v,1,2,0x833918);
                p.Dot(u+dx,v+dz,0x421b0c);
                if(i%3==0)p.Dot(u,v,0xa66a3d);
            }
        }

        void FailingTube(int seed)
        {
            int t=(maze.Age+seed)%126;
            if(t>=4 && (t<10 || t>=16))return;
            int x=clueSide==3?60+seed%44:220+seed%35;
            // Only the worn end of the tube browns out. Leave its halo alone.
            int u=clueSide==3?x-18:x+5;
            for(int i=0;i<13;i++)for(int j=11;j<=13;j++)
                p.MixDot(u+i,j,0x29261e,t<4?.58f:.74f);
        }

        void FrayedCable(int seed)
        {
            int x=clueSide==3?86:194;
            int sag=18+seed%6;
            for(int i=0;i<=39;i++)
            {
                int y=6+sag*4*i*(39-i)/(39*39);
                p.Box(x+i,y,1,2,0x080609);
                if(i>=17 && i<=22)p.Dot(x+i,y+1,0x90522e);
            }
            Limb(x+18,7+sag,x+16,13+sag,1,0x62351c);
            Limb(x+21,7+sag,x+23,11+sag,1,0x7f4123);
        }

        void CeilingLeak(int floor,int seed)
        {
            // The ordinary leak splashes in the middle, left of centre.
            // The directional one lands at the outside edge and drips twice.
            bool pair=clue==RoomClue.Drip;
            int t=(maze.Age+seed)%137;
            int x=119,y=152;
            if(pair)
            {
                x=160+ServiceMaze.DX[clueSide]*84;
                y=131+ServiceMaze.DZ[clueSide]*43;
                if(t>=46)t-=46;
            }
            if(t<30)p.Box(x,y-121+t*4,1,4,Shade(Bulb[floor],122));
            else if(t<43)
            {
                int a=t-29;
                p.Box(x-a,y-a/4,2*a,1,Shade(Bulb[floor],130-a*8));
                p.Box(x-a,y+a/4,2*a,1,Shade(Bulb[floor],130-a*8));
            }
        }
    }
}
