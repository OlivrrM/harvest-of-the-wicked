using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        // The feet stay at the simulated position. The torso finishes one
        // stride, draws back, then snaps along the actual locked attack vector.
        struct LungePose
        {
            public float Load,Strike;
            public int Lean,Drop;
            public float X,Z;
        }
        LungePose ReadLunge(float fold)
        {
            LungePose pose=new LungePose();
            if(maze.Hunter!=maze.Room || maze.Dead || maze.Slide>0)return pose;
            int phase=maze.LungePhase;
            int wait=Mathf.Max(maze.ArrivalLeft,maze.Alert);
            if(wait>0 && (phase!=0 || wait>6))return pose;

            // The pause alone is only 100 ms. Start gathering the limbs
            // during the last four moving ticks so the cue is readable.
            float free=1-fold*.68f;
            if(phase==0 || phase>ServiceMaze.LungeTicks)
                pose.Load=free*Ease(1-wait/6f);
            else if(phase>ServiceMaze.LungeTicks-4)
                pose.Load=free*Ease((phase-ServiceMaze.LungeTicks+4)/4f);
            if(phase>0 && phase<=ServiceMaze.LungeTicks)
                pose.Strike=free*(1-Ease((phase-3)/7f));

            bool locked=phase>0 && phase<=ServiceMaze.LungeTicks;
            int dx=locked?maze.StrideX:maze.X-maze.HX;
            int dz=locked?maze.StrideZ:maze.Z-maze.HZ;
            float length=Mathf.Max(1f,Mathf.Sqrt(dx*dx+dz*dz));
            pose.X=dx/length;pose.Z=dz/length;
            pose.Lean=Mathf.RoundToInt(pose.X*(12*pose.Strike-6*pose.Load));
            pose.Drop=Mathf.RoundToInt(9*pose.Load+(3+pose.Z*8)*pose.Strike);
            return pose;
        }

        // Use the same cracked enamel face in the room and at contact.
        static readonly string[] Enamel={
            "    oooo.  ",
            "  o###+ooo ",
            " o####+##o.",
            " o###++##o.",
            "o##oo#+ooo.",
            "o#   o+  . ",
            "o#  .o+  . ",
            "o#oo##ooo. ",
            ".o###.oo.  ",
            " o#o  .o.  ",
            " .oo  .o   ",
            " .oo  .o   ",
            "  .o  .    ",
            "  .o  .    "
        };
        void Mask(int x,int y,int scale)
        {
            for(int j=0;j<Enamel.Length;j++)for(int i=0;i<Enamel[j].Length;i++)
            {
                char c=Enamel[j][i];
                if(c==' ' && (j<5 || i<2 || i>8))continue;
                int ink=c=='#'?0xbcb9a0:c=='o'?0x81816d:c=='+'?0x514c3f:c=='.'?0x37332e:0x050507;
                p.Box(x+(i-5-j/5)*scale,y+j*scale,scale,scale,ink);
            }
        }

        // A low, asymmetrical crawl. Each pair of struts folds out of phase.
        void Dredger(int x,int y,float fold,int pullX,int pullY,LungePose pose)
        {
            const int soot=0x040507,iron=0x383632;
            float t=maze.Age*.39f;
            int a=x+(int)(Mathf.Sin(t)*3)-pullX/2,b=y-16+(int)(Mathf.Cos(2*t)*2+fold*3)-pullY/2;
            a+=pose.Lean*2/3;b+=pose.Drop*2/3;
            for(int k=0;k<3;k++)for(int s=-1;s<=1;s+=2)
            {
                float phase=t*s+k*2.1f;
                int knee=a+s*(12+5*k+(int)(Mathf.Sin(phase)*4));
                int high=b-16+6*k+(int)(Mathf.Cos(phase)*5);
                int toe=x+s*(19+4*k+(int)(Mathf.Sin(phase)*7));
                int low=y-7+5*k-(int)Mathf.Max(0,Mathf.Cos(phase)*8);
                if(fold>0)
                {
                    int weight=pullX*s>0?k:3-k;
                    knee=(int)Mathf.Lerp(knee,a+s*(8+k*2),fold);
                    high+=(int)(fold*(9-k*3));
                    toe=(int)Mathf.Lerp(toe,x+s*(12-k),fold)-pullX*weight/2;
                    low-=pullY*weight/2;
                }
                knee+=s*Mathf.RoundToInt(6*pose.Load);
                high-=Mathf.RoundToInt(11*pose.Load);
                toe+=Mathf.RoundToInt(pose.X*pose.Strike*(14-6*k)-s*8*pose.Load);
                low+=Mathf.RoundToInt(pose.Z*pose.Strike*(11-5*k));
                Limb(a,b-7+4*k,knee,high,4,soot);
                Limb(knee,high,toe,low-3,3,soot);
                Limb(knee,high,knee+s*3,high-4,2,soot);
                Limb(knee-s,high+2,toe-s,low-7,1,iron);
                Limb(toe,low-2,toe-s*5,low,2,soot);
                if(maze.Floor==3)p.Box(toe-3,low+2,7,1,0x4f5b56);
            }
            p.Disc(a-2,b-4,10,soot);
            for(int j=0;j<5;j++)
            {
                Limb(a-10,b-10+j*2,a+1,b-8+j*3,1,iron);
                int u=a-5+j*3;
                Limb(u,b,u+(int)(Mathf.Sin(t+j)*3),y-2+j%3,1,soot);
            }
            int head=a+4+pose.Lean/2-pullX/2;
            p.Disc(head,b-3,8,soot);
            Mask(head,b-10,1);
            if(pose.Load>.48f)
            {
                p.Box(head-4,b-4,3,2,0xffdfaa);
                p.Box(head+1,b-4,2,2,0xffdfaa);
            }
        }

        void Maw(int x,int y,int scale,int spread=0)
        {
            for(int j=0;j<21;j++)
            {
                int w=1+(10-Mathf.Abs(10-j))/2,offset=j/6-1;
                if(spread!=0)w=Mathf.Max(2,w+spread*(10-Mathf.Abs(10-j))/10);
                int a=x+offset*scale,b=y+j*scale;
                p.Box(a-w*scale,b,(2*w+1)*scale,scale,spread>1?0xa8271c:0x540e10);
                p.Box(a-(w-1)*scale,b,(2*w-1)*scale,scale,0x060102);
                if(j%2==0 || w<3)continue;
                int s=j%4==1?1:-1,len=1+j%3+Mathf.Max(0,spread/2);
                p.Box(a+(s<0?1-w:w-len)*scale,b,len*scale,scale,0xd19a75);
                if(spread>=2)
                {
                    // The second row of teeth is only exposed on the snap.
                    int tooth=1+(j+1)%3;
                    p.Box(a+(s>0?1-w:w-tooth),b+1,tooth,1,0x9d5841);
                }
            }
            p.Box(x,y+8*scale,scale,4*scale,0xffc490);
        }

        // The crown folds in, the wrists rise and the mouth pinches shut
        // before the shroud stretches out behind the lunging body.
        void Witness(int x,int y,float fold,int pullX,int pullY,LungePose pose)
        {
            const int black=0x070104,edge=0x65141a;
            float t=maze.Age*.18f;
            int a=x+(int)(Mathf.Sin(t)*3)-pullX/2,b=y-45+(int)(Mathf.Sin(t*.6f)*3+fold*25)-pullY/2;
            a+=pose.Lean;b+=pose.Drop;
            int gather=Mathf.RoundToInt(12*pose.Load);
            int reach=Mathf.RoundToInt(6*pose.Strike);
            int edgeInk=pose.Load>.55f?0xb13825:edge;
            for(int s=-1;s<=1;s+=2)
            {
                int tip=a+s*(int)Mathf.Lerp(13+reach/2,8,fold),top=b-25+s*3+(int)(fold*15);
                tip-=s*gather/2;top+=gather-reach/2;
                Limb(a,b-4,tip,top+7,3,black);
                Limb(tip,top+7,tip-s*2,top-3,2,black);
                Limb(tip,top+7,tip+s*6,top+1,1,black);
                Limb(a+s*7,b-11,a+s*6,top+1,2,black);
                Limb(a+s*8,b-11,a+s*7,top+6,1,edgeInk);
                int elbow=a+s*(int)Mathf.Lerp(20+reach,12,fold);
                int hand=x+s*(int)Mathf.Lerp(16+reach,10,fold)-pullX;
                int palm=y-pullY;
                if(pullX*s>0){hand+=pullX;elbow+=pullX/2;palm-=Mathf.Abs(pullX)/2;}
                int bend=b+10-gather;
                elbow-=s*gather/3;
                hand+=Mathf.RoundToInt(7*pose.X*pose.Strike)-s*gather/2;
                palm+=Mathf.RoundToInt(10*pose.Z*pose.Strike)-gather*2;
                Limb(a,b+3,elbow,bend,4,black);
                Limb(elbow,bend,hand,palm-9-reach,3,black);
                Limb(elbow-s,bend+2,hand-s,palm-10-reach,1,edgeInk);
                if(gather>5)Limb(hand-2,palm-10,hand+2,palm-10,1,0xc76947);
                for(int j=0;j<4;j++)Limb(hand,palm-10-reach,hand+s*(j-2)*2,palm-j-reach,1,black);
                int joint=b+23-(int)(fold*12);
                Limb(a,b+6,a+s*14,joint,3,black);
                Limb(a+s*14,joint,a+s*4,b+13-reach,2,black);
            }
            for(int j=-9;j<=9;j++)
            {
                int end=x+j/2+(int)(Mathf.Sin(t+j*.4f)*3)-pose.Lean/2;
                int low=y-(j*j%9)-3;
                Limb(a+j,b-13+j*j/8,end,low,2,black);
                if(j%3==0)
                {
                    Limb(a+j,b+13,end,low,1,0x32070d);
                    p.Box(end,y+1+j*j%6,3,1,edge);
                }
            }
            Maw(a,b-10,1,Mathf.RoundToInt(5*pose.Strike-4*pose.Load));
            if(gather>4)
            {
                // The teeth meet in a thin, hot seam as the head pulls back.
                for(int j=-8;j<=8;j++)
                {
                    int half=(8-Mathf.Abs(j))*gather/30;
                    int u=a+j/5;
                    p.Box(u-half-1,b+j,3+2*half,1,0x912416);
                    p.Box(u-half,b+j,1+2*half,1,0xdf692e);
                    if(half==0)continue;
                    int tooth=(j&1)==0?-1:1;
                    p.Box(u+(tooth<0?-half:0),b+j,half+1,1,0xffe3aa);
                    if(half>1)p.Dot(u+tooth*(half+2),b+j,0xc16b47);
                }
            }
        }
    }
}
