using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        const float DiveStart=.75f, DiveDuration=5.6f;
        const int Span=84, Slab=10, Pitch=125, Decks=8;
        const int Ice=0x57fff3, Pink=0xff4c98, Void=0x06051a;
        int exitInk, depthInput;
        float diveX;
        bool ChangingSignal {get{return page==Page.Clear && (level+1==Invert || level+1==Hell);}}
        public bool InDepth {get{return (page==Page.Run || page==Page.Clear || page==Page.Over)
            && (level>=Depth || (level+1==Depth && page==Page.Clear));}}
        static float Ease(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}

        struct Gate
        {
            public int X,Z;
            public Row Reward;
        }
        readonly Gate[] gates=new Gate[Decks];
        int deck;
        float z,vz,roll,pitch,fall,blocked;
        bool through,aligned;
        const float FirstDeck=114;
        float DeckY {get{return FirstDeck+deck*Pitch-fall;}}
        bool LearningDepth {get{return level==Depth && deck<2;}}
        // Zones 101 and 102 teach depth. Then ramp up for twelve more zones.
        int Rank {get{return Mathf.Clamp(level-Depth-2,0,12);}}
        bool HardDescent {get{return level>=Depth+2;}}
        int Slot {get{return HardDescent?21-Rank/4:26;}}
        bool OnServiceDeck {get{return serviceSide>=0 && deck==serviceDeck;}}
        float Grace
        {
            get
            {
                float normal=HardDescent?.66f-.025f*Rank:LearningDepth?3.2f:1.75f-.05f*(level-Depth);
                return OnServiceDeck?3*normal:normal;
            }
        }
        float FallLimit {get{return HardDescent?212+3*Rank:LearningDepth?154:158+4*(level-Depth);}}

        bool Reachable(Gate a,Gate b)
        {
            float dx=Mathf.Abs(a.X-b.X),dz=Mathf.Abs(a.Z-b.Z);
            float longest=Mathf.Max(dx,dz);
            if(!HardDescent)return longest>=34 && longest<=68;
            // Limit total travel, including diagonals. A full-width move on one
            // axis leaves less time to steer on the other at terminal speed.
            return longest>=51 && dx*dx+dz*dz<=51*51*2;
        }

        void StartDescent()
        {
            if(level==Depth){music.volume=.36f;Track("depth");}
            deck=0;x=z=vx=vz=roll=pitch=fall=blocked=0;through=aligned=false;
            vy=HardDescent?125:39;
            for(int i=0;i<Decks;i++)
            {
                Gate g=new Gate();
                // Establish both axes before introducing diagonal changes.
                if(i==0 && level==Depth){g.X=0;g.Z=-49;}
                else if(i==1 && level==Depth){g.X=43;g.Z=-49;}
                else
                {
                    Gate last=i>0?gates[i-1]:new Gate();
                    do {
                        g.X=random.Next(-3,4)*17;
                        g.Z=random.Next(-3,4)*17;
                    } while(!Reachable(last,g));
                }
                if(--toCoin<=0){g.Reward.Coin=true;toCoin=4;}
                g.Reward.Marker=forecast<oldBest && forecast+level+2>=oldBest;
                forecast+=level+2;
                gates[i]=g;
            }
        }

        // Y increases down the shaft. X and Z live in the surface of each deck.
        // Use the projected half extents of the rolling cube for the square cutout.
        void Descend(float dt,int horizontal)
        {
            Gate g=gates[deck];
            if(OnServiceDeck && ServiceApproach(dt,horizontal))return;
            float drive=horizontal!=0 && depthInput!=0?92:130;
            vx=Mathf.Lerp(vx,horizontal*drive,dt*21);
            vz=Mathf.Lerp(vz,depthInput*drive,dt*21);
            float oldX=x,oldZ=z;
            x=Mathf.Clamp(x+vx*dt,-72,72);
            z=Mathf.Clamp(z+vz*dt,-72,72);
            if(through)
            {
                // Stay inside the lip until the trailing corners are clear.
                x=Mathf.Clamp(x,g.X-Slot+12,g.X+Slot-12);
                z=Mathf.Clamp(z,g.Z-Slot+12,g.Z+Slot-12);
            }
            roll=(roll+(x-oldX)*.112f)%6.283185f;
            pitch=(pitch+(z-oldZ)*.112f)%6.283185f;
            Basis(roll,pitch);
            float ex=Radius*(Mathf.Abs(axisA.X)+Mathf.Abs(axisB.X)+Mathf.Abs(axisC.X));
            float ey=Radius*(Mathf.Abs(axisA.Y)+Mathf.Abs(axisB.Y)+Mathf.Abs(axisC.Y));
            float ez=Radius*(Mathf.Abs(axisA.Z)+Mathf.Abs(axisB.Z)+Mathf.Abs(axisC.Z));
            vy=Mathf.Min(FallLimit,vy+dt*(HardDescent?320:164));
            fall+=vy*dt;
            aligned=Mathf.Abs(x-g.X)+ex<=Slot && Mathf.Abs(z-g.Z)+ez<=Slot;
            if(!through && (grounded || DeckY<=ey))
            {
                if(aligned)
                {
                    through=true;grounded=false;blocked=0;
                    vy=Mathf.Max(HardDescent?174:90,vy);
                    if(g.Reward.Coin)
                    {
                        if(!practice)coins++;
                        earned++;gates[deck].Reward.Coin=false;
                        Play(Sound.Coin);Burst(160,112,Gold,13);
                    }
                }
                else
                {
                    if(!grounded)
                    {
                        if(OnServiceDeck &&
                            x*ServiceMaze.DX[serviceSide]+z*ServiceMaze.DZ[serviceSide]>53)
                            Play(Sound.Footfall,.16f);
                        else Play(Sound.Land,.42f);
                        impact=.15f;
                    }
                    grounded=true;fall=FirstDeck+deck*Pitch-ey;vy=0;
                    blocked+=dt;
                    if(blocked>=Grace)
                    {
                        page=Page.Over;clock=0;Play(Sound.Over);Save();
                        Burst(160,112,Pink,32);
                    }
                }
            }
            if(through && DeckY<=-Slab-ey)
            {
                Pass(ref gates[deck].Reward);
                through=false;
                if(++deck==Decks)
                {
                    page=Page.Clear;clock=0;Play(Sound.Clear);
                }
            }
        }

        // Software perspective camera for the cartridge's native pixel buffer.
        // Keep projected vertices fractional until the shared scanline edges.
        struct V
        {
            public float X,Y,Z;
            public V(float x,float y,float z){X=x;Y=y;Z=z;}
            public static V operator +(V a,V b){return new V(a.X+b.X,a.Y+b.Y,a.Z+b.Z);}
            public static V operator *(V a,float b){return new V(a.X*b,a.Y*b,a.Z*b);}
            public float Dot(V b){return X*b.X+Y*b.Y+Z*b.Z;}
        }
        float tiltS,tiltC,bankS,bankC,range,followX,followZ;
        V axisA,axisB,axisC;
        void Basis(float a,float b)
        {
            float ca=Mathf.Cos(a),sa=Mathf.Sin(a),cb=Mathf.Cos(b),sb=Mathf.Sin(b);
            axisA=new V(ca,sa*cb,-sa*sb);
            axisB=new V(-sa,ca*cb,-ca*sb);
            axisC=new V(0,sb,cb);
        }
        void Camera3(float tilt,float bank,float distance,float tx,float tz)
        {
            tiltS=Mathf.Sin(tilt);tiltC=Mathf.Cos(tilt);
            bankS=Mathf.Sin(bank);bankC=Mathf.Cos(bank);
            range=distance;followX=tx;followZ=tz;
        }
        V Project(V v)
        {
            if(projectRoom)return RoomPoint(v);
            if(orthographicRoom)
            {
                // Use the same transform as the door, including the depth of
                // each rotated corner. Pans have their own screen coordinates.
                if(maze.Slide==0)return RoomPoint(new V(maze.X+v.X,
                    (maze.Drop-7+.59f*v.Y)/.74f,maze.Z+v.Z));
                return new V(roomCX+v.X,roomCY+.59f*v.Y+.8f*v.Z,200);
            }
            float u=v.X-followX,w=v.Z-followZ;
            float d=range+v.Y*tiltC-w*tiltS;
            float h=v.Y*tiltS+w*tiltC;
            float k=218/Mathf.Max(8,d);
            return new V(160+k*(u*bankC-h*bankS),112+k*(u*bankS+h*bankC),d);
        }
        static void Edge(V a,V b,float y,ref float left,ref float right)
        {
            if((a.Y>y)==(b.Y>y))return;
            float u=a.X+(y-a.Y)*(b.X-a.X)/(b.Y-a.Y);
            if(u<left)left=u;
            if(u>right)right=u;
        }
        void Face(V a,V b,V c,V d,int tint)
        {
            a=Project(a);b=Project(b);c=Project(c);d=Project(d);
            if(roomSolid || (orthographicRoom && maze.Slide==0))DepthPlane(a,b,c);
            int t=Mathf.Max(0,(int)Mathf.Min(Mathf.Min(a.Y,b.Y),Mathf.Min(c.Y,d.Y)));
            int end=Mathf.Min(223,(int)Mathf.Max(Mathf.Max(a.Y,b.Y),Mathf.Max(c.Y,d.Y)));
            for(int j=t;j<=end;j++)
            {
                float left=320,right=0,v=j+.5f;
                Edge(a,b,v,ref left,ref right);Edge(b,c,v,ref left,ref right);
                Edge(c,d,v,ref left,ref right);Edge(d,a,v,ref left,ref right);
                int l=(int)(left+.5f);
                if(right>left)p.Box(l,j,(int)(right+.5f)-l,1,tint);
            }
            if(roomSolid)p.EndDepth();
        }
        void Line(V a,V b,int tint)
        {
            a=Project(a);b=Project(b);
            float dx=b.X-a.X,dy=b.Y-a.Y;
            int n=1+(int)Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy));
            for(int i=0;i<=n;i++)
            {
                if(roomSolid)p.Surface(a.Z+(b.Z-a.Z)*i/n,0,0);
                else if(orthographicRoom && maze.Slide==0)p.Actor(a.Z+(b.Z-a.Z)*i/n);
                p.Dot((int)(a.X+dx*i/n),(int)(a.Y+dy*i/n),tint);
            }
            if(roomSolid)p.EndDepth();
        }
        void Tile(float l,float r,float t,float b,float h,int tint)
        {
            Face(new V(l,h,t),new V(r,h,t),new V(r,h,b),new V(l,h,b),tint);
        }
        void Frame(float u,float w,float h,float half,int tint)
        {
            V a=new V(u-half,h,w-half),b=new V(u+half,h,w-half);
            V c=new V(u+half,h,w+half),d=new V(u-half,h,w+half);
            Line(a,b,tint);Line(b,c,tint);Line(c,d,tint);Line(d,a,tint);
        }
        void CubeSide(V centre,V normal,V u,V v,float size,int col)
        {
            V eye=new V(followX,-range*tiltC,followZ+range*tiltS);
            V mid=centre+normal*size;
            if(normal.Dot(eye+mid*(-1))<=0)return;
            V a=mid+(u+v)*(-size),b=a+u*(2*size),c=b+v*(2*size),d=a+v*(2*size);
            int tint=PixelScreen.Blend(0x241659,col,.73f-.21f*normal.Y-.19f*normal.X);
            Face(a,b,c,d,tint);
            // Stamp the selected Cube Fall face on the visible sides of the solid.
            int start=skins[equipped]*144;
            bool stamp=!orthographicRoom || normal.Dot(eye)>=Mathf.Max(Mathf.Abs(axisA.Dot(eye)),
                Mathf.Max(Mathf.Abs(axisB.Dot(eye)),Mathf.Abs(axisC.Dot(eye))));
            for(int j=1;stamp && j<11;j++)
            for(int i=1;i<11;i++)
            {
                if(art[start+12*j+i]!=0)continue;
                V step=u*(size/6),down=v*(size/6),at=a+step*i+down*j;
                Face(at,at+step,at+step+down,at+down,Void);
            }
            Line(a,b,Void);Line(b,c,Void);Line(c,d,Void);Line(d,a,Void);
        }
        static V RoomTurn(V v)
        {
            return new V(.95106f*v.X+.30902f*v.Z,v.Y,.95106f*v.Z-.30902f*v.X);
        }
        void SolidCube(V at,float size,float a,float b)
        {
            Basis(a,b);
            if(orthographicRoom)
            {
                axisA=RoomTurn(axisA);axisB=RoomTurn(axisB);axisC=RoomTurn(axisC);
            }
            int col=orthographicRoom?0xf7f8df:CubeColour(equipped);
            for(int i=-1;i<=1;i+=2)
            {
                CubeSide(at,axisB*i,axisA,axisC,size,col);
                CubeSide(at,axisC*i,axisA,axisB,size,col);
                CubeSide(at,axisA*i,axisC,axisB,size,col);
            }
        }
        void Shaft(float travel,float reveal)
        {
            for(int i=0;i<90;i++)
            {
                int u=(i*47+3)%320,v=(i*149+13)%224;
                p.Dot(u,v,i%4==0?0x514379:0x282246);
            }
            // Ribs and racing lights share the same world-space speed as the decks.
            for(int i=13;i>=0;i--)
            {
                float h=i*44-82-travel%44;
                float w=Span+3;
                if(h>320 || h< -130)continue;
                // Alternating illuminated wall panels, cut by dark service channels.
                int panel=PixelScreen.Blend(0x060418,0x241651,reveal*Mathf.Clamp01(1-h/360));
                int dim=PixelScreen.Blend(0x040313,0x110f33,reveal);
                for(int s=-1;s<=1;s+=2)
                {
                    float a=w*s;
                    Face(new V(a,h,-w),new V(a,h+44,-w),new V(a,h+44,w),new V(a,h,w),panel);
                    Face(new V(-w,h,a),new V(w,h,a),new V(w,h+44,a),new V(-w,h+44,a),dim);
                    for(int k=-1;k<=1;k+=2)
                    {
                        float lo=k*w*.46f,hi=k*w*.81f;
                        Face(new V(a,h,lo),new V(a,h,hi),new V(a,h+44,hi),new V(a,h+44,lo),dim);
                        Face(new V(lo,h,a),new V(hi,h,a),new V(hi,h+44,a),new V(lo,h+44,a),panel);
                    }
                }
                int tint=PixelScreen.Blend(Void,0x5531a2,reveal*Mathf.Clamp01(1-h/530));
                Frame(0,0,h,w,tint);
                for(int j=0;j<4;j++)
                {
                    float a=j%2==0?-w:w,b=j<2?-w:w;
                    Line(new V(a,h,b),new V(a,h+44,b),tint);
                    Line(new V(a*.93f,h,b),new V(a*.93f,h+44,b),tint);
                    Line(new V(a,h,b*.93f),new V(a,h+44,b*.93f),tint);
                    int lamp=PixelScreen.Blend(Void,j<2?Ice:Pink,reveal*Mathf.Clamp01(1-h/290));
                    int glow=PixelScreen.Blend(panel,lamp,.3f);
                    Face(new V(a,h,b*.63f),new V(a,h,b*.75f),new V(a,h+22,b*.75f),new V(a,h+22,b*.63f),glow);
                    Face(new V(a,h+2,b*.67f),new V(a,h+2,b*.71f),new V(a,h+19,b*.71f),new V(a,h+19,b*.67f),lamp);
                    Line(new V(a,h,b*.73f),new V(a,h+19,b*.73f),lamp);
                    Line(new V(a*.73f,h,b),new V(a*.73f,h+19,b),lamp);
                }
            }
        }
        void Platform(float h,int gx,int gz,float half,float light,bool marker)
        {
            float l=gx-half,r=gx+half,t=gz-half,b=gz+half;
            int rim=PixelScreen.Blend(Void,marker?Gold:Ice,light);
            int side=PixelScreen.Blend(Void,0x176593,light);
            int face=PixelScreen.Blend(Void,0x252058,light);
            int grid=PixelScreen.Blend(Void,0x48368b,light);
            int edge=PixelScreen.Blend(Void,0xb578ff,light);
            // Underside of the cutout. Its walls have the same thickness as collision.
            Frame(gx,gz,h+Slab,half,side);
            for(int n=-1;n<=1;n+=2)
            {
                float a=gx+n*half,d=gz+n*half;
                if((followX-a)*n<0)
                    Face(new V(a,h,t),new V(a,h,b),new V(a,h+Slab,b),new V(a,h+Slab,t),side);
                if((followZ+range*tiltS-d)*n<0)
                    Face(new V(l,h,d),new V(r,h,d),new V(r,h+Slab,d),new V(l,h+Slab,d),0x122650);
            }
            Tile(-Span,l,-Span,Span,h,face);Tile(r,Span,-Span,Span,h,face);
            Tile(l,r,-Span,t,h,face);Tile(l,r,b,Span,h,face);
            for(int i=-70;i<=70;i+=14)
            {
                Line(new V(i,h,-Span),new V(i,h,i>l && i<r?t:Span),grid);
                if(i>l && i<r)Line(new V(i,h,b),new V(i,h,Span),grid);
                Line(new V(-Span,h,i),new V(i>t && i<b?l:Span,h,i),grid);
                if(i>t && i<b)Line(new V(r,h,i),new V(Span,h,i),grid);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float u=s*Span;
                for(int i=-72;i<72;i+=12)
                {
                    int hue=PixelScreen.Blend(Void,s<0?0x7779ff:0xef59c1,light*.77f);
                    Line(new V(u-s*2,h,i),new V(u-s*2,h,i+8),hue);
                    Line(new V(i,h,u-s*2),new V(i+8,h,u-s*2),hue);
                }
            }
            Frame(0,0,h,Span,edge);
            Frame(0,0,h,Span-3,grid);
            for(int k=6;k>=2;k--)
                Frame(gx,gz,h,half+k,PixelScreen.Blend(face,rim,.76f/k));
            Frame(gx,gz,h,half+4,side);
            Frame(gx,gz,h,half+1,rim);
            Frame(gx,gz,h,half,rim);
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
            {
                float a=gx+i*(half+4),d=gz+j*(half+4);
                Line(new V(a,h,d),new V(a-7*i,h,d),rim);
                Line(new V(a,h,d),new V(a,h,d-7*j),rim);
            }
        }
        void DrawDescent()
        {
            Camera3(.16f,0,180,x*.22f,z*.22f);
            Shaft(fall,1);
            for(int i=Mathf.Min(deck+3,Decks-1);i>=deck;i--)
            {
                float h=FirstDeck+i*Pitch-fall;
                Gate g=gates[i];
                float light=i==deck?1:1f/(2+i-deck);
                Platform(h,g.X,g.Z,Slot,light,g.Reward.Marker);
                if(serviceSide>=0 && i==serviceDeck && page==Page.Run)
                    DrawServiceDoor(h,light);
                if(i!=deck)continue;
                if(g.Reward.Coin)
                {
                    V centre=Project(new V(g.X,h-6,g.Z));
                    Coin((int)centre.X,(int)centre.Y,time,false,false,.69f);
                }
                if(!through && entry==0)
                {
                    // Parallax can lie about alignment. The shadow is exactly under the cube.
                    int tint=aligned?Ice:Pink;
                    Frame(x,z,h,8,Black);Frame(x,z,h,7,tint);
                    for(float d=10;d<h-5;d+=8)
                    {
                        V dot=Project(new V(x,d,z));
                        p.Box((int)dot.X,(int)dot.Y,2,2,tint);
                    }
                }
            }
            // Keep the hatch clear of the recovery bar and steering prompts.
            int promptX=serviceSide==2 && deck==serviceDeck?98:160;
            if(deck>0)
            {
                // Carry the previous rim past the lens instead of popping the whole floor.
                float h=FirstDeck+(deck-1)*Pitch-fall;
                float e=Ease((-h-16)/73);
                Gate prev=gates[deck-1];
                if(e<1)Frame(prev.X*(1-e),prev.Z*(1-e),h,Slot+65*e,PixelScreen.Blend(Ice,Void,e));
            }
            if(maze!=null)return; // The pan draws the travelling cube once over both rooms.
            if(page==Page.Run)
            {
                V at=new V(x,0,z);
                if(impact>0)Frame(x,z,DeckY,8+(.15f-impact)*96,White);
                SolidCube(at,Radius,roll,pitch);
                if(grounded && approach<=0 && entry==0)
                {
                    int w=(int)(62*(1-blocked/Grace));
                    p.Box(promptX-32,209,64,5,Void);p.Box(promptX-31,210,w,3,w<22?0xff345d:Gold);
                }
            }
            DrawDust();
            if(entry>0)return;
            if(clean || paused || page!=Page.Run)return;
            // Narrow instruments stay outside the steering area, even at the corners.
            if(practice)Caption(developerRun?"DEV TEST":"PRACTICE",serviceSide==0 && deck==serviceDeck?98:160,10,Gold);
            Caption("ZONE",22,11,Ice);Score(level+1,22,23,2,White,Void);
            Caption("SCORE",292,11,Ice);Score(score,292,23,score>=10000?1:2,White,Void);
            p.Box(6,169,32,36,Void);
            Coin(22,184,time);Caption((practice?earned:coins).ToString(),22,195,White);
            for(int i=0;i<Decks;i++)p.Box(305,83+i*8,4,5,i<deck?Ice:i==deck?White:0x45367f);
            if(approach>0 || waitingAtHatch)return;
            if(grounded)
            {
                string hint=LearningDepth?(deck==0?"W  MOVE AWAY":"D  MOVE RIGHT"):"FIND THE GAP";
                Caption(hint,promptX,196,blocked>Grace*.67f?Pink:White);
            }
            else if(LearningDepth && !through)
                Caption(deck==0?"W  MOVE AWAY":"D  MOVE RIGHT",promptX,206,White);
        }

        // The last red strip splits along its length. The camera follows the falling
        // square as the cut edges unfold into a square tunnel and a solid first deck.
        void DrawDive()
        {
            float t=clock-DiveStart;
            float open=Ease(t/1.52f),turn=Ease((t-.62f)/2.83f),settle=Ease((t-3.1f)/1.2f);
            float wave=Mathf.Sin(turn*3.14159f);
            Camera3(1.570796f-turn*1.410796f,.58f*wave,218-38*turn-100*wave,0,0);
            if(turn>.59f)Shaft(FirstDeck*4*(1-settle),Ease((turn-.59f)/.41f));
            for(int n=-1;n<=1;n+=2)
            {
                float u=80*n;
                int red=PixelScreen.Blend(0xb00000,0x301256,open);
                for(int j=0;j<14;j++)
                {
                    float f=Ease((t-.033f*(13-j))/1.19f);
                    float a=-112+j*16-142*open;
                    float l=u*f,r=u*(1+f);
                    float w=f*(j%3-1)*23;
                    if(f<1)
                    {
                        Face(new V(l,a,w),new V(r,a,0),new V(r,a+16,0),new V(l,a+16,w),red);
                        Line(new V(l,a,w),new V(l,a+16,w),PixelScreen.Blend(red,Pink,f));
                    }
                }
            }
            // Extrude the familiar side-on shelves into planes as the view pitches.
            for(int i=6;i>=0;i--)
            {
                float d=i*64+90-555*Ease((t-.18f)/3.42f);
                if(d< -66)continue;
                float w=2+80*turn;
                float l=24+12*Mathf.Sin(i*3.8f);
                int col=PixelScreen.Blend(0x9d0716,0x6226d5,turn);
                int edge=PixelScreen.Blend(0xff4840,Ice,open);
                for(int n=-1;n<=1;n+=2)
                {
                    float a=n*(l+(Span-l)*Ease(-d/66)),b=n*Span;
                    Face(new V(a,d,w),new V(b,d,w),new V(b,d+11,w),new V(a,d+11,w),col);
                    Face(new V(a,d,w),new V(b,d,w),new V(b,d,-w),new V(a,d,-w),0x291651);
                    for(int j=1;j<6;j++)
                    {
                        float u=a+(b-a)*j/6,v=w*(j/3f-1);
                        Line(new V(u,d,w),new V(u,d,-w),0x49307d);
                        Line(new V(a,d,v),new V(b,d,v),0x49307d);
                    }
                    Line(new V(a,d,w),new V(b,d,w),edge);
                    Line(new V(a,d,w),new V(a,d,-w),edge);
                }
            }
            if(turn>.78f)
            {
                float light=Ease((turn-.78f)/.22f);
                Platform(FirstDeck+Pitch+280*(1-settle),43,-49,Slot,light/3,false);
                Platform(FirstDeck+280*(1-settle),0,-49,Slot,light,false);
            }
            for(int i=0;i<64;i++)
            {
                float f=Ease((t-.34f-(i%8)*.085f)/2.6f);
                if(f<=0 || f>=1)continue;
                float u=Mathf.Cos(i*2.4f)*(20+f*200),w=Mathf.Sin(i*2.4f)*(15+f*135);
                V point=Project(new V(u,100-185*f,w));
                if(point.Z>12)p.Box((int)point.X,(int)point.Y,2+i%3,2+i%3,PixelScreen.Blend(Pink,Ice,f));
            }
            V pos=new V(diveX*(1-open),129*(1-Ease(t/1.22f)),0);
            SolidCube(pos,Radius+3*wave,6.283185f*turn,6.283185f*open);
            if(t>3.36f && !clean)
            {
                Caption("DIMENSION 3",160,30,Ice,2);
                Caption("W A S D   /   ARROWS",160,191,White);
            }
        }

        void DepthTrophy()
        {
            // An isometric cube, hidden entirely until the first 3D zone.
            for(int i=0;i<20;i++)
            {
                int h=i<10?i:19-i;
                p.Box(78+i,172-h/2,1,11,i<10?0x4670ec:0x9344df);
                p.Box(78+i,172-h/2,1,h+1,Ice);
                p.Box(78+i,173+h/2,1,10,i<10?0x4670ec:0x9344df);
            }
            Caption("DIMENSION 3",152,174,White);
            Caption("WON",223,174,Ice);
        }
    }
}
