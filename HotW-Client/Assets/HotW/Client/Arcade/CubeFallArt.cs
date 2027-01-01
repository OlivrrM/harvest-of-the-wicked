using UnityEngine;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        const int White=0xfffdf9, Gold=0xffcf49, Black=0x010107, Aqua=0x19fff1;
        const int TileStart=SkinCount*144, TrophyStart=TileStart+16*256, HellStart=TrophyStart+3*64;
        static readonly int[] Palette={Aqua,0x49ff22,0xfff819,0x3456ff,0xff8111,0xff14e8,0x9c21ff};
        static readonly string[] Choices={"PLAY","CUBES","RECORDS"};
        static readonly int[] Goals={Rainbow,NormalInvert,NormalHell};
        static readonly int[] TrophyMask={0,2,1}; // Packed order is Rainbow, Hell, Inverted.
        static readonly int[] Spectrum={0xff0000,0xffff00,0x00ff00,0x00ffff,0x0000ff,0xff00ff};
        int CubeColour(int slot)
        {
            if(!rainbowCube[slot])return colours[slot];
            float t=time*.3f%6;
            int i=(int)t;
            int colour=PixelScreen.Blend(Spectrum[i],Spectrum[(i+1)%6],t-i);
            return PixelScreen.Blend(colour,White,.16f);
        }
        static readonly string[] Names={"RAINBOW","INVERTED","HELL"};
        static readonly int[] TrophyInk={0x50ffe6,0xefe9ff,0xff384a};
        int Ink
        {
            get
            {
                if(level>=Invert)return Black;
                if(level<0)return White;
                if(level<Palette.Length)return Palette[level];
                if(level<Rainbow)return level==7?0x5bbaff:0xff4664;
                float phase=(time*1.4f)%Palette.Length;
                int i=(int)phase;
                return PixelScreen.Blend(Palette[i],Palette[(i+1)%Palette.Length],phase-i);
            }
        }
        int Paper {get{return level>=Hell?0xb00000:level>=Invert?0xf5f2ee:Black;}}
        struct Speck {public float X,Y,Vx,Vy,Life,Drag;public int Ink;}
        readonly Speck[] dust=new Speck[128];
        readonly System.Random sparks=new System.Random(13);
        int particleIndex;
        void Burst(float px,float py,int ink,int n)
        {
            for(int i=0;i<n;i++)
            {
                Speck bit=new Speck();
                bit.X=px;bit.Y=py;bit.Vx=sparks.Next(-90,91);bit.Vy=sparks.Next(-104,-23);
                bit.Life=sparks.Next(14,50)*.01f;bit.Ink=ink;
                dust[particleIndex++%dust.Length]=bit;
            }
        }
        void UpdateDust(float dt)
        {
            for(int i=0;i<dust.Length;i++)
            {
                if(dust[i].Life<=0)continue;
                dust[i].Life-=dt;
                if(dust[i].Drag>0)
                {
                    float damping=1/(1+dt*dust[i].Drag);
                    dust[i].Vx*=damping;
                    dust[i].Vy=(dust[i].Vy+dt*157)*damping;
                }
                else dust[i].Vy+=dt*340;
                dust[i].X+=dust[i].Vx*dt;dust[i].Y+=dust[i].Vy*dt;
            }
        }
        void DrawDust()
        {
            for(int i=0;i<dust.Length;i++)
            {
                Speck bit=dust[i];if(bit.Life<=0)continue;
                int size=bit.Life>.16f?2:1;
                p.Box((int)bit.X,(int)bit.Y,size,size,bit.Ink);
            }
        }
        void Caption(string value,int cx,int top,int ink,int size=1)
        {
            p.Text(value,cx,top+size,Black,size,true);
            p.Text(value,cx,top,ink,size,true);
        }
        // Wide block numerals, with a tiny stepped corner like the title lettering.
        static readonly string[] Digits={
            "0F1B1B1B1E","0E06060606","1F031F181F","1F030F031F","1B1B1F0303",
            "1F181F031F","0F181F1B1F","1F03060C0C","1F1B1F1B1F","1F1B1F031E"};
        static readonly int[,] Numbers=MakeNumbers();
        static int[,] MakeNumbers()
        {
            int[,] result=new int[10,5];
            for(int n=0;n<10;n++)for(int j=0;j<5;j++)
                result[n,j]=System.Convert.ToInt32(Digits[n].Substring(j*2,2),16);
            return result;
        }
        void Score(int number,int cx,int top,int zoom,int ink,int shadow)
        {
            int digits=1;for(int n=number;n>9;n/=10)digits++;
            int right=cx+(6*digits-1)*zoom/2;
            for(int i=0;i<digits;i++)
            {
                for(int pass=0;pass<2;pass++)
                for(int j=0;j<5;j++)for(int k=0;k<5;k++)
                {
                    if((Numbers[number%10,j]&(1<<k))==0)continue;
                    int px=right-(k+1)*zoom,py=top+j*zoom;
                    if(pass==0)p.Box(px-1,py-1,zoom+2,zoom+3,shadow);
                    else p.Box(px,py,zoom,zoom,ink);
                }
                number/=10;right-=6*zoom;
            }
        }
        const int CoinStart=HellStart+8*32*32;
        // CoinIdle1.anim turns the model 180 degrees in two seconds. Its three
        // vertical keys have tangents +5, 0, -5, giving this symmetric bob.
        void Coin(int cx,int cy,float elapsed,bool inverted=false,bool collect=false,float scale=1f)
        {
            float phase=elapsed%2;
            float u=1-Mathf.Abs(phase-1);
            cy-=Mathf.RoundToInt(8*u*(1+u-u*u));
            float yaw=phase*90;
            if(collect)yaw=yaw<=90?45:135;
            float c=scale*Mathf.Cos(yaw*Mathf.Deg2Rad),s=scale*Mathf.Sin(yaw*Mathf.Deg2Rad);
            float faceZ=c>=0?-1:1;
            // Centre odd diameters on a pixel so both outer edges round consistently.
            float offset=(Mathf.RoundToInt(16*scale)&1)*0.5f;

            // Orthographic projection of the prefab's 8 x 8 x 1 voxel grid.
            // Yaw leaves each face vertical. Draw columns far to near so that
            // the nearer cubes cover interior faces, including at the edge-on pose.
            for(int i=0;i<8;i++)
            {
                float x0=(2*i-8)*c,x1=x0+2*c;
                int a=cx+Mathf.RoundToInt(offset+x0+faceZ*s);
                int b=cx+Mathf.RoundToInt(offset+x1+faceZ*s);
                int l=cx+Mathf.RoundToInt(offset+x1-s),r=cx+Mathf.RoundToInt(offset+x1+s);
                for(int j=0;j<8;j++)
                {
                    int material=art[CoinStart+8*j+i];
                    if(material==0)continue;
                    bool light=(material==2)!=inverted;
                    int ink=light?White:Black;
                    if(collect)
                    {
                        ScatterVoxel(cx,cy,(2*i-7)*c,(2*j-7)*scale,ink);
                        continue;
                    }
                    // Round shared edges so adjacent voxels meet at fractional scales.
                    int top=cy+Mathf.RoundToInt(offset+(2*j-8)*scale);
                    int height=cy+Mathf.RoundToInt(offset+(2*j-6)*scale)-top;
                    p.Box(Mathf.Min(a,b),top,Mathf.Max(a,b)-Mathf.Min(a,b),height,ink);
                    if(r>l)p.Box(l,top,r-l,height,light?0xc7cedb:0x20202b);
                }
            }
        }
        void FloorCoin(Row row,bool collect)
        {
            Coin(row.Gap,Mathf.RoundToInt(row.Y)+11,time-row.CoinStartTime,level>=Invert && level<Hell,collect,13f/16f);
        }
        void ScatterVoxel(int cx,int cy,float dx,float dy,int ink)
        {
            // CoinPixel.cs releases each cube with a radial impulse and random drag.
            float force=sparks.Next(40,57)/Mathf.Sqrt(dx*dx+dy*dy);
            Speck bit=new Speck();
            bit.X=cx+dx;bit.Y=cy+dy;
            bit.Vx=dx*force;bit.Vy=dy*force;
            bit.Drag=sparks.Next(1,51)*.1f;
            bit.Life=.46f;bit.Ink=ink;
            dust[particleIndex++%dust.Length]=bit;
        }
        void Cube(int cx,int cy,int size,float degrees,int slot,int ink,int clipL,int clipR)
        {
            float r=degrees*Mathf.Deg2Rad,cs=Mathf.Cos(r)*12/size,sn=Mathf.Sin(r)*12/size;
            int start=skins[slot]*144;
            for(int j=-size*3/4;j<=size*3/4;j++)
            for(int i=-size*3/4;i<=size*3/4;i++)
            {
                if(cx+i<clipL || cx+i>=clipR)continue;
                int u=Mathf.FloorToInt(6+(i+.5f)*cs+(j+.5f)*sn);
                int v=Mathf.FloorToInt(6+(j+.5f)*cs-(i+.5f)*sn);
                if(u>=0 && v>=0 && u<12 && v<12 && art[start+u+12*v]!=0)p.Dot(cx+i,cy+j,ink);
            }
        }
        // Original hell0..hell6 alpha masks. hell5 occupies two tiles side by side.
        const int HangingHeight=32;
        struct Hanging
        {
            public int X,Id;
            public bool Flip;
        }
        static int HangingWidth(int id){return id==5?64:32;}
        readonly System.Random scenery=new System.Random();
        readonly int[] hellOrder={0,1,2,3,4,5,6};
        int remaining;
        float hellStart;

        void Decorate(ref Row row,int lip,int side)
        {
            int span=side<0?lip-Left:Right-lip;
            for(int offset=0;offset+24<=span;)
            {
                // FoliageSpawn keeps rolls 0..20. Deal all seven before repeating.
                if(scenery.Next(100)>20){offset+=24;continue;}
                if(remaining==0)
                {
                    remaining=hellOrder.Length;
                    for(int i=remaining-1;i>0;i--)
                    {
                        int j=scenery.Next(i+1);
                        int swap=hellOrder[i];hellOrder[i]=hellOrder[j];hellOrder[j]=swap;
                    }
                }
                int id=hellOrder[remaining-1],width=HangingWidth(id);
                if(offset+width>span+8)break;
                remaining--;
                Hanging sprite=new Hanging();
                sprite.X=side<0?lip-offset-width:lip+offset;
                sprite.Id=id;
                sprite.Flip=scenery.Next(2)==1;
                if(row.Decor==null)row.Decor=new System.Collections.Generic.List<Hanging>(2);
                row.Decor.Add(sprite);
                offset+=width;
            }
        }
        void DrawHangings(Row row,int top)
        {
            if(row.Decor==null || top>=PixelScreen.H)return;
            foreach(Hanging sprite in row.Decor)
            {
                int width=HangingWidth(sprite.Id);
                int start=HellStart+(sprite.Id==6?7:sprite.Id)*32*32;
                for(int j=0;j<HangingHeight;j++)
                for(int i=0;i<width;i++)
                    if(art[start+j*width+i]!=0)
                        p.Dot(sprite.X+(sprite.Flip?width-1-i:i),top+j,0x4b0000);
            }
        }
        void HellParticles(float elapsed,int paper)
        {
            // One rising speck every 40 ms. Evaluate from the cartridge clock so
            // pause freezes the pattern and particle motion never consumes game RNG.
            int newest=(int)(elapsed*25);
            for(int i=Mathf.Max(0,newest-40);i<=newest;i++)
            {
                float age=elapsed-i*.04f;
                float drift=Mathf.Sin(i*17.17f);
                float rise=age*(200+drift*38);
                if(rise>PixelScreen.H+8)continue;
                int px=Left+(i*73%Width)+(int)(Mathf.Sin(i*4.3f+age*3)*7);
                int size=Mathf.Max(1,(int)((2+i%3)*(1-age*.25f)));
                float life=age/(3+i%4);
                int tint=PixelScreen.Blend(0xe20000,Black,life);
                p.Box(px,PixelScreen.H+3-(int)rise,size,size,PixelScreen.Blend(paper,tint,1-life*.5f));
            }
        }

        void Shelf(int l,int r,int top,int ink,int paper,int phase,bool hell)
        {
            if(l>=r)return;
            int tick=(int)(time*10);
            // The two meshes on Floor0Hell play the same strip in opposite directions.
            int index=hell?(l==Left?tick&15:15-(tick&15)):(tick+phase)&15;
            int frame=TileStart+index*256;
            for(int i=0;i<10;i++)
            {
                int halo=PixelScreen.Blend(paper,ink,.17f/(1+i*.8f));
                p.Box(l,top-i-1,r-l,1,halo);
                p.Box(l,top+Height+i,r-l,1,halo);
            }
            p.Box(l,top,r-l,Height,hell?0x190001:PixelScreen.Blend(paper,ink,.09f));
            for(int j=0;j<16;j++)
            for(int i=l;i<r;i++)
                if(art[frame+j*16+((i+phase)&15)]!=0)p.Dot(i,top+j,ink);
            p.Box(l,top,1,Height,ink);p.Box(r-1,top,1,Height,ink);
        }
        void PlayerCube(int cx,int cy,int size)
        {
            bool inverted=level>=Invert;
            if(inverted && rainbowCube[equipped])
            {
                // Keep the bright phases legible against the white and red fields.
                Cube(cx-1,cy,size,angle,equipped,Black,Left,Right);
                Cube(cx+1,cy,size,angle,equipped,Black,Left,Right);
                Cube(cx,cy-1,size,angle,equipped,Black,Left,Right);
                Cube(cx,cy+1,size,angle,equipped,Black,Left,Right);
            }
            int tint=inverted && !rainbowCube[equipped]?Black:CubeColour(equipped);
            Cube(cx,cy,size,angle,equipped,tint,Left,Right);
        }
        void Stage()
        {
            int paper=Paper,ink=Ink;
            bool hell=level>=Hell;
            int neon=hell?0xff2a40:level>=Invert?White:ink;
            if(ChangingSignal)
            {
                float mix=Ease(clock/1.06f);
                paper=PixelScreen.Blend(paper,level+1==Invert?0xf5f2ee:0xb00000,mix);
                ink=PixelScreen.Blend(exitInk,Black,mix);
                neon=PixelScreen.Blend(level+1==Invert?exitInk:White,level+1==Invert?White:0xff2a40,mix);
            }
            if(page==Page.Over)ink=PixelScreen.Blend(ink,0xfd2453,Mathf.Clamp01(clock*2));
            if(flash>0)paper=PixelScreen.Blend(paper,page==Page.Over?0xff1439:ink,flash);
            p.Box(Left,0,Width,224,paper);
            int floorInk=ink;
            if(ChangingSignal && level+1==Hell)floorInk=PixelScreen.Blend(ink,0xe00000,Ease(clock/1.06f));
            if(hell)
            {
                float elapsed=time-hellStart;
                HellParticles(elapsed,paper);
                float wave=1-Mathf.Abs((elapsed*.5f)%2-1);
                floorInk=PixelScreen.Blend(0xe00000,0x890000,wave);
                if(page==Page.Over)floorInk=ink;
            }
            int cx=Mathf.RoundToInt(x),cy=Mathf.RoundToInt(y);
            if(page==Page.Run)
            {
                for(int i=8;i>0;i--)p.Disc(cx,cy,8+i*2,PixelScreen.Blend(paper,ink,.17f/i));
                int tail=Mathf.Clamp((int)((vy-48)*.53f),0,56);
                for(int j=tail;j>0;j--)
                {
                    int w=(tail-j)*7/tail;
                    p.Box(cx-w-(int)(j*vx/240),cy-j,w*2+1,1,PixelScreen.Blend(paper,ink,.5f*(tail-j)/tail));
                }
            }
            for(int i=0;i<count;i++)
            {
                Row row=rows[i];
                int top=Mathf.RoundToInt(row.Y);
                int paint=row.Marker?Gold:floorInk;
                Shelf(Left,row.Gap-Opening,top,paint,paper,row.Gap,hell);
                Shelf(row.Gap+Opening,Right,top,paint,paper,row.Gap,hell);
                DrawHangings(row,top+Height);
                if(row.Marker && !row.Coin && !clean)p.Text("BEST",row.Gap,top+5,level>=Invert?Black:Gold,1,true);
                if(row.Coin)FloorCoin(row,false);
            }
            DrawDust();
            if(page==Page.Run)
            {
                int size=impact>0?13:14;
                PlayerCube(cx,cy,size);
                if(cx<Left+11 || cx>Right-11)
                    PlayerCube(cx+(cx<160?Width:-Width),cy,size);
            }
            p.Box(0,0,Left,224,Black);p.Box(Right,0,Left,224,Black);
            for(int i=0;i<6;i++)
            {
                int c=PixelScreen.Blend(Black,neon,i==0?.38f:.1f/i);
                p.Box(Left-1-i,0,1,224,c);p.Box(Right+i,0,1,224,c);
            }
            if(clean || page!=Page.Run || paused)return;
            Caption("BEST",43,72,neon);Score(best,43,86,best>=10000?1:2,White,Black);
            Caption("ZONE",277,72,neon);Score(level+1,277,86,2,White,Black);
            Coin(43,124,time);Caption((practice?earned:coins).ToString(),43,136,White);
            if(developerRun)Caption("DEV TEST",277,57,Gold);
            for(int i=0;i<3;i++)Trophy(262+i*15,123,i,1);
            int zoom=score>=100000?3:score>=1000?4:5;
            // Hide the centre digits near the ceiling. Keep the top few shelves visible.
            if(cy>54)Score(score,160,pulse>0?13:16,zoom,level>=Invert?Black:White,paper);
            else
            {
                Caption("SCORE",43,156,neon);
                Score(score,43,169,score>=10000?1:2,White,Black);
            }
        }
        void Trophy(int cx,int cy,int id,int size)
        {
            int c=trophies>id?TrophyInk[id]:0x343344;
            for(int j=0;j<8;j++)for(int i=0;i<8;i++)
                if(art[TrophyStart+TrophyMask[id]*64+i+j*8]!=0)p.Box(cx+(i-4)*size,cy+(j-4)*size,size,size,c);
        }
        static readonly int[] Letters={
            63,96,96,96,96,96,63, 99,99,99,99,99,99,62, 126,99,99,126,99,99,126, 127,96,96,126,96,96,127,
            127,96,96,126,96,96,96, 62,99,99,127,99,99,99, 96,96,96,96,96,96,127, 96,96,96,96,96,96,127};
        void Logo()
        {
            for(int i=0;i<8;i++)
            {
                int x0=83+i%4*40,y0=24+i/4*42;
                int tint=i<4?Aqua:0xff43ce;
                for(int layer=2;layer>=0;layer--)
                for(int j=0;j<7;j++)for(int k=0;k<7;k++)
                {
                    if((Letters[i*7+j]&(64>>k))==0)continue;
                    int c=layer==2?0x251947:layer==1?tint:PixelScreen.Blend(White,tint,j*.045f);
                    p.Box(x0+k*5,y0+j*5+layer*2,5,5,c);
                }
            }
        }
        void Front()
        {
            for(int i=0;i<44;i++)
            {
                int u=(i*73+7)%320,v=223-((int)(time*(7+i%4*4))+43*i)%224;
                if(u>66 && u<254)continue;
                p.Box(u,v,1+i%2,1+i%2,i%3==0?0x15505c:0x4c174e);
            }
            int offset=(int)(time*20)%138;
            for(int i=0;i<2;i++)
            {
                int top=125-offset+138*i;
                int left=Mathf.RoundToInt(50*Mathf.Clamp01(Mathf.Min(top-50,168-top)/42f));
                int right=Mathf.RoundToInt(50*Mathf.Clamp01(Mathf.Min(top-107,225-top)/42f));
                Shelf(0,left,top,Aqua,Black,0,false);
                Shelf(320-right,320,top-57,0xfd36c3,Black,8,false);
            }
            if(page==Page.Title)
            {
                Logo();
                float bounce=Mathf.Abs(Mathf.Sin(time*2.65f));
                int cy=134-(int)(bounce*9);
                for(int j=5;j>0;j--)p.Disc(160,cy,12+j*2,PixelScreen.Blend(Black,Aqua,.18f/j));
                Shelf(103,217,146,Aqua,Black,0,false);
                Cube(160,cy,24,Mathf.Sin(time*2.65f)*15,equipped,CubeColour(equipped),0,320);
                Caption("BEST",46,26,Aqua);Score(best,46,39,best>=10000?1:2,White,Black);
                Coin(274,34,time);Caption(coins.ToString(),274,46,White);
                for(int i=0;i<3;i++)
                {
                    int mx=65+i*88+(i==2?6:0);
                    if(menu==i)
                    {
                        int width=Choices[i].Length*6+12;
                        p.Box(mx-width,177,width*2,24,0x104b5b);
                        p.Box(mx-width,174,width*2,24,Aqua);
                    }
                    p.Text(Choices[i],mx,179,menu==i?Black:White,2,true);
                }
            }
            else if(page==Page.Cubes)
            {
                Caption("CUBES",160,25,Aqua,3);
                Coin(241,39,time);Caption(coins.ToString(),267,32,White);
                Caption("<",75,89,Aqua,2);Caption(">",245,89,Aqua,2);
                int slots=Mathf.Min(owned+1,SkinCount);
                for(int i=-1;i<=1;i++)
                {
                    int slot=selected+i;
                    if(slot<0 || slot>=slots)continue;
                    int mx=160+i*46;
                    if(slot==owned)Caption("?",mx,i==0?78:89,Gold,i==0?5:2);
                    else Cube(mx,96,i==0?36:18,Mathf.Sin(time*3)*10,slot,CubeColour(slot),0,320);
                }
                Shelf(95,225,121,Aqua,Black,1,false);
                Caption(selected==owned?"UNLOCK FOR "+Cost:selected==equipped?"EQUIPPED":"EQUIP",160,150,selected==owned?Gold:White,2);
                Caption(owned+" / "+SkinCount+" COLLECTED",160,178,Aqua);
                if(selected==equipped && notice<=0)Caption("ENTER / SPACE  RETURN",160,195,White);
                DrawDust();
            }
            else
            {
                Caption("RECORDS",160,20,Aqua,3);
                Caption("BEST "+best,160,53,White,2);
                Caption(runs+(runs==1?" RUN   ":" RUNS   ")+distance+(distance==1?" FLOOR":" FLOORS"),160,76,Aqua);
                for(int i=0;i<3;i++)
                {
                    int ty=deepest>=Depth?100+i*26:107+i*29;
                    Trophy(88,ty,i,3);
                    Caption(Names[i],152,ty-4,White);
                    Caption(trophies>i?"WON":"ZONE "+(Goals[i]+1),223,ty-4,TrophyInk[i]);
                }
                if(deepest>=Depth)DepthTrophy();
                Caption("ENTER / SPACE  RETURN",160,deepest>=Depth?201:192,Aqua);
            }
        }
        void Panel(string title,int tint)
        {
            p.Box(49,54,222,117,tint);p.Box(49,56,222,113,Black);
            Caption(title,160,68,tint,3);
        }
        void Draw()
        {
            p.Box(0,0,320,224,Black);
            if(page==Page.Title || page==Page.Cubes || page==Page.Records)Front();
            else if(streetDeath)p.Box(0,0,320,224,Black);
            else if(maze!=null)DrawService();
            else if(level>=Depth)DrawDescent();
            else if(page==Page.Clear && level+1==Depth && clock>=DiveStart)DrawDive();
            else Stage();
            if(paused)
            {
                Panel("PAUSED",Aqua);
                Caption("SPACE  RESUME",160,107,White,2);
                Caption("BACKSPACE  TITLE",160,144,Aqua);
            }
            else if(page==Page.Clear && level>=Depth)
                Caption("ZONE "+(level+2),160,96,Aqua,3);
            else if(page==Page.Clear && level+1!=Depth)
            {
                int next=level+1;
                string zone=next==Rainbow?"RAINBOW":next==Invert?"INVERTED":next==Hell?"HELL":"ZONE "+(next+1);
                if(ChangingSignal)
                {
                    int tint=PixelScreen.Blend(Aqua,next==Invert?White:0xff3545,Ease(clock/1.06f));
                    p.Box(82,82,156,54,Black);
                    Caption(zone,160,88,tint,2);
                }
                else Panel(zone,level>=Hell?0xff3545:Aqua);
                Caption("+"+(level+3)+" PER FLOOR",160,112,White,2);
            }
            else if(page==Page.Over && clock>.22f)
            {
                Panel("GAME OVER",0xff3a69);
                Caption((record?"NEW BEST ":"SCORE ")+score,160,100,White,2);
                if(!streetDeath)Caption("ZONE "+(level+1)+"    +"+earned+(earned==1?" COIN":" COINS"),160,126,Gold);
                else if(practice)Caption("PRACTICE",160,126,Gold);
                Caption(level>=Depth?"SPACE  ZONE 1    BACKSPACE  TITLE":"SPACE  RETRY    BACKSPACE  TITLE",160,150,Aqua);
            }
            if(mapOpen && !clean && maze!=null && !maze.Finished && page==Page.Run && !awaitingStreet)
                DrawServiceMap();
            if(notice>0 && !clean && !paused && page!=Page.Over)
            {
                p.Box(97,191,126,16,Black);
                Caption(message,160,195,Gold);
            }
        }
    }
}
