using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    // Cube Fall uses its portrait play area inside the tube, with records in the wings.
    sealed partial class CubeFall : ICartridge
    {
        internal static void ClearProgress()
        {
            foreach(string id in "coins best level trophies runs rows owned equip".Split(' ')) PlayerPrefs.DeleteKey(Key+id);
            for(int i=1;i<SkinCount;i++) PlayerPrefs.DeleteKey(Key+"skin"+i);
        }

        enum Page { Title, Cubes, Records, Run, Clear, Over }
        enum Sound { Start, Land, Clear, Over, Coin, Move, Record, Invert, Hell, Buy, Error, Dive, Unseal, Warning, Footfall, Passage, Flooded, Well, CutFeed, Distant }
        const string Root="HotW/Arcade/CubeFall/", Key="hotw.cf.";
        const int Width=160, Left=80, Right=Left+Width, Radius=7, Opening=19, Height=16;
        // The introductory white zone is level -1 and is displayed as zone 0.
        const int Rainbow=10-1, NormalInvert=20-1, NormalHell=60-1, SkinCount=27;
        // Move the boundaries for the developer run. Keep the same stage logic,
        // palette changes, dive and 3D difficulty relative to the first 3D zone.
        int Invert {get{return developerRun?1:NormalInvert;}}
        int Hell {get{return developerRun?2:NormalHell;}}
        int Depth {get{return developerRun?CartridgeMsg.DeveloperDepthZone-1:101-1;}}
        const int Prismatic=128; // High bit of the saved shape byte. Old saves leave it clear.
        const float Step=1f/120;
        readonly PixelScreen p;
        readonly byte[] art;
        readonly AudioSource music,fx;
        readonly AudioClip[] clips;
        readonly System.Random random=new System.Random();
        readonly int[] skins=new int[SkinCount];
        readonly int[] colours=new int[SkinCount];
        readonly bool[] rainbowCube=new bool[SkinCount];
        readonly Row[] rows=new Row[8];
        struct Row
        {
            public float Y,CoinStartTime;
            public int Gap;
            public bool Passed, Coin, Marker;
            public System.Collections.Generic.List<Hanging> Decor;
        }
        Page page;
        int menu, selected, equipped, owned, best, deepest, coins, runs, distance, trophies;
        int level, score, oldBest, earned, count, toCoin, forecast;
        float time, age, stepTime, speed, increment, clock, flash, notice, pulse;
        float x,y,vx,vy,angle,spin,impact;
        bool tipping,practice,developerRun;
        bool paused, muted, grounded, record, clean;
        string message="";
        public CubeFall(PixelScreen screen,GameObject audio)
        {
            p=screen;
            art=Resources.Load<TextAsset>(Root+"Pixels").bytes;
            string[] names={"start","thump1","transition","gameOver","Coin","switch","hsMarkerReach",
                "invertTransition","hellIntro","PurchaseSkin","NotEnoughFunds","dive","unseal","listen","stairwell",
                "passing","passingWet","well","cutFeed","distant"};
            clips=new AudioClip[names.Length];
            for(int i=0;i<names.Length;i++)clips[i]=Resources.Load<AudioClip>(Root+names[i]);
            music=audio.AddComponent<AudioSource>();
            music.loop=true; music.volume=.36f;
            fx=audio.AddComponent<AudioSource>();
            muted=PlayerPrefs.GetInt(Key+"mute")!=0;
            music.mute=fx.mute=muted;
            coins=PlayerPrefs.GetInt(Key+"coins");
            best=PlayerPrefs.GetInt(Key+"best");
            deepest=PlayerPrefs.GetInt(Key+"level",-1);
            // Honour trophies earned at the original Build 47 thresholds.
            trophies=PlayerPrefs.GetInt(Key+"trophies",deepest>=56?3:deepest>=12?2:deepest>=7?1:0);
            runs=PlayerPrefs.GetInt(Key+"runs");
            distance=PlayerPrefs.GetInt(Key+"rows");
            owned=Mathf.Clamp(PlayerPrefs.GetInt(Key+"owned",1),1,SkinCount);
            equipped=Mathf.Clamp(PlayerPrefs.GetInt(Key+"equip"),0,owned-1);
            colours[0]=White;
            for(int i=1;i<owned;i++)
            {
                int code=PlayerPrefs.GetInt(Key+"skin"+i);
                skins[i]=Mathf.Clamp(code&127,0,SkinCount-1);
                rainbowCube[i]=(code&Prismatic)!=0;
                colours[i]=(int)((uint)code>>8);
            }
            Title();
        }
        void Save()
        {
            PlayerPrefs.SetInt(Key+"mute",muted?1:0);
            PlayerPrefs.SetInt(Key+"best",best);
            PlayerPrefs.SetInt(Key+"level",deepest);
            PlayerPrefs.SetInt(Key+"trophies",trophies);
            PlayerPrefs.SetInt(Key+"runs",runs);
            PlayerPrefs.SetInt(Key+"rows",distance);
            PlayerPrefs.SetInt(Key+"coins",coins);
            PlayerPrefs.SetInt(Key+"owned",owned);
            PlayerPrefs.SetInt(Key+"equip",equipped);
            PlayerPrefs.Save();
        }
        void Track(string name)
        {
            AudioClip clip=Resources.Load<AudioClip>(Root+name);
            if(music.clip==clip && music.isPlaying)return;
            music.clip=clip;
            if(clip!=null)music.Play();
        }
        void Play(Sound sound,float volume=.55f)
        {
            AudioClip clip=clips[(int)sound];
            if(!muted && clip!=null)fx.PlayOneShot(clip,volume);
        }
        public void Dispose()
        {
            Save();
            music.Stop();fx.Stop();
            Object.Destroy(music); Object.Destroy(fx);
        }
        void Title()
        {
            ResetService();
            practice=developerRun=false;
            music.volume=.36f;
            page=Page.Title; paused=false; menu=0; clock=0; flash=0; notice=0;
            particleIndex=0; System.Array.Clear(dust,0,dust.Length);
            music.Stop();
        }
        int Cost {get{return Mathf.Min(20,owned*5);}}
        void ChooseSkin()
        {
            if(selected==equipped){Play(Sound.Move);Title();return;}
            if(selected==owned)
            {
                if(coins<Cost){Play(Sound.Error);Notify("NEED "+(Cost-coins)+" MORE");return;}
                coins-=Cost;
                // Draw without replacement. A purchased shape keeps its rolled colour.
                int pick=random.Next(SkinCount-owned);
                for(int id=1;id<SkinCount;id++)
                {
                    if(System.Array.IndexOf(skins,id,0,owned)>=0)continue;
                    if(pick--==0){skins[owned]=id;break;}
                }
                colours[owned]=PixelScreen.Blend(White,Palette[random.Next(Palette.Length)],.64f);
                // Original Cube Fall assigns the rainbow effect on a roll of 61 out of 50..99.
                rainbowCube[owned]=random.Next(50,100)==61;
                int code=(colours[owned]<<8)|skins[owned]|(rainbowCube[owned]?Prismatic:0);
                PlayerPrefs.SetInt(Key+"skin"+owned,code);
                owned++;Play(Sound.Buy);
                Burst(160,96,Gold,28);
            }
            else Play(Sound.Move);
            equipped=selected;
            if(rainbowCube[equipped])Notify("RAINBOW CUBE!");
            Save();
        }
        void Notify(string text){message=text;notice=1.35f;}
        void StartRun(bool afterDepth=false,bool developer=false)
        {
            ResetService();
            practice=developerRun=developer;
            serviceSeed=ServiceMaze.NextSeed(serviceSeed);
            if(developer)
            {
                Signal(CartridgeMsg.Practice,1);
                fx.Stop();paused=false;flash=0;
                particleIndex=0;System.Array.Clear(dust,0,dust.Length);
            }
            else
            {
                Signal(CartridgeMsg.Start,0);
                runs++;
            }
            bool skipTutorial=afterDepth || developer;
            notice=0;level=skipTutorial?0:-1;score=earned=0;oldBest=developer?0:best;record=false;
            speed=3.215f;increment=.25f;toCoin=5;
            // Zone 1 follows the white zone 0 tutorial. Match the speed of a normal zone 1 entry.
            if(skipTutorial)RaiseSpeed(-1);
            music.Stop();Play(Sound.Start);
            StartLevel();
        }
        void BeginPracticePreview()
        {
            ResetService();
            fx.Stop();
            paused=false;developerRun=false;practice=true;record=false;
            flash=notice=0;score=earned=oldBest=0;toCoin=3;
            speed=8;increment=.015f;
            particleIndex=0;System.Array.Clear(dust,0,dust.Length);
        }
        void PreviewDepth(bool showDive)
        {
            BeginPracticePreview();
            Signal(CartridgeMsg.Practice,101);
            level=showDive?Depth-1:Depth;
            if(!showDive){StartLevel();return;}
            clock=stepTime=0;
            count=0;diveX=0;hellStart=time;exitInk=Ink;
            page=Page.Clear;music.volume=.36f;
            Track("hellAmbience");Play(Sound.Dive,.7f);
        }
        void StartLevel()
        {
            page=Page.Run;age=clock=stepTime=impact=pulse=0;count=0;
            grounded=tipping=false;x=160;y=50;vx=vy=angle=spin=0;
            forecast=score;
            if(level>=0)Signal(CartridgeMsg.Zone,level+1);
            approach=0;
            serviceSide=developerRun && level>Depth ? random.Next(4) : ServiceMaze.Door(serviceSeed,level+1);
            if(level>=Depth)
            {
                StartDescent();
                if(serviceSide>=0)PlaceServiceDoor();
                if(practice)return;
                deepest=Mathf.Max(level,deepest);
                if(level==Depth)Save();
                return;
            }
            // The introductory shelf teaches steering. Later entries have two easy drops.
            int sign=random.Next(2)==0?-1:1;
            AddRow(102,level<0?160+sign*42:160+random.Next(-4,5));
            AddRow(158,level<0?160+sign*20:160+random.Next(-5,6));
            AddRow(214,160+(level<0?-sign*14:sign*random.Next(19,level>=Invert?30:50)));
            if(level==Invert){Track("invertedAmbience0");Play(Sound.Invert);}
            if(level==Hell){hellStart=time;Track("hellAmbience");Play(Sound.Hell);}
            if(practice)return;
            deepest=Mathf.Max(level,deepest);
            while(trophies<Goals.Length && level>=Goals[trophies])trophies++;
        }
        void AddRow(float top,int gap)
        {
            int next=forecast+level+2;
            Row row=new Row();
            row.Y=top;row.Gap=gap;
            row.Marker=oldBest>3 && forecast<oldBest && next>=oldBest;
            forecast=next;
            if(--toCoin<=0){row.Coin=true;row.CoinStartTime=time;toCoin=level>=Invert?4:random.Next(5,9);}
            if(level>=Hell && level<Depth)
            {
                Decorate(ref row,gap-Opening,-1);
                Decorate(ref row,gap+Opening,1);
            }
            rows[count++]=row;
        }
        void Pass(ref Row row)
        {
            row.Passed=true;score+=level+2;pulse=.12f;
            if(practice)return;
            distance++;
            if(score>best)
            {
                best=score;
                if(maze==null && !record && oldBest>3){Play(Sound.Record);Notify("NEW BEST");}
                record=true;
            }
        }
        void MoveRows(float dy)
        {
            for(int i=0;i<count;i++)rows[i].Y-=dy;
            while(count>0 && rows[0].Y < -Height-(rows[0].Decor==null?4:HangingHeight))
            {
                count--;
                System.Array.Copy(rows,1,rows,0,count);
            }
        }
        // Work in the shelf's frame, with local +X pointing into the opening.
        // The two sides of a gap are farther apart than the cube's diagonal,
        // so only the nearer lip can touch it.
        float MoveCube(float dt,int direction,float scroll)
        {
            y-=scroll;
            vx=Mathf.Lerp(vx,direction*96,dt*(tipping && direction==0?2:23));
            x+=vx*dt;
            if(x<Left)x+=Width;
            if(x>=Right)x-=Width;

            if(grounded)
            {
                // One quarter turn per side length. Let the nearest face settle
                // onto the floor when the player releases the controls.
                spin=vx*(90*Mathf.Deg2Rad/(2*Radius));
                if(direction==0)
                {
                    spin=0;
                    angle=Mathf.MoveTowards(angle,Mathf.Round(angle/90)*90,dt*420);
                }
            }
            else if(direction!=0)spin=Mathf.Lerp(spin,direction*240*Mathf.Deg2Rad,dt*10);
            else if(!tipping)spin*=1-1.6f*dt;
            angle=(angle+spin*dt/Mathf.Deg2Rad)%360;
            vy+=dt*157;
            y+=vy*dt;

            float radians=(angle-Mathf.Round(angle/90)*90)*Mathf.Deg2Rad;
            float c=Mathf.Cos(radians),s=Mathf.Sin(radians);
            float extent=Radius*(c+Mathf.Abs(s));
            bool wasSupported=grounded,wasTipping=tipping;
            grounded=tipping=false;
            for(int i=0;i<count;i++)
            {
                Row row=rows[i];
                float down=y-row.Y;
                if(down-extent>=Height || down+extent < (wasSupported?-.9f:0))continue;
                int side=x<row.Gap?1:-1;
                float inset=Opening-Mathf.Abs(x-row.Gap);
                if(inset<extent)
                {
                    // Separating axes are the top, the wall and the cube face
                    // looking towards the lip. Pick the shallowest contact.
                    float tilt=s*side;
                    float nx=tilt>=0?tilt:c, up=tilt>=0?c:-tilt;
                    float top=down+extent, wall=extent-inset;
                    float corner=Radius-inset*nx+down*up;
                    if(down>=0 || (wall<top && wall<=corner))
                    {
                        x+=side*wall;
                        if(vx*side<0)vx=0;
                    }
                    else if(corner>=0 || wasSupported)
                    {
                        if(!wasSupported && !wasTipping && vy>24 && down< -3)
                        {
                            impact=.13f;
                            Play(Sound.Land,Mathf.Clamp(vy/255,.14f,.48f));
                            Burst(x,row.Y,Ink,6);
                        }
                        if(inset<-.01f)
                        {
                            // A supported square rides up and over each corner.
                            y-=corner<top?corner/up:top;
                            grounded=true;vy=0;
                        }
                        else
                        {
                            // Gravity acting beyond the support produces torque
                            // about the contact. I/m = side length squared / 6.
                            float lever=inset*up+down*nx;
                            if(top<corner)
                            {
                                nx=0;up=1;
                                lever=Radius*(c+tilt);
                            }
                            float depth=Mathf.Max(0,Mathf.Min(top,corner));
                            x+=side*nx*depth;
                            y-=up*depth;
                            float invI=1.5f/(Radius*Radius);
                            lever=Mathf.Max(.35f,lever);
                            float closing=vy*up-side*(vx*nx+spin*lever);
                            if(closing>0)
                            {
                                float impulse=closing/(1+lever*lever*invI);
                                vy-=impulse*up;
                                vx+=side*impulse*nx;
                                spin+=side*impulse*lever*invI;
                            }
                            tipping=true;
                        }
                    }
                }
                if(row.Coin && y>=row.Y-3 && inset>0)
                {
                    rows[i].Coin=false;if(!practice)coins++;earned++;
                    Play(Sound.Coin);FloorCoin(row,true);
                }
                if(!row.Passed && y>=row.Y+Height*.5f)Pass(ref rows[i]);
            }
            return extent;
        }
        void RaiseSpeed(int cleared)
        {
            if(cleared>=Rainbow)increment=Mathf.Max(.015f,increment*.815f);
            speed=Mathf.Min(8,speed+increment);
        }
        void Advance(float dt,int direction)
        {
            if(maze!=null){ServiceStep(direction);return;}
            clock+=dt;
            if(page==Page.Clear)
            {
                MoveRows(dt*(160+clock*220));
                if(level+1==Depth)music.volume=.36f*(1-Ease(clock/1.35f));
                if(clock>=(level+1==Depth?DiveDuration:1.06f) && count==0)
                {
                    RaiseSpeed(level);level++;StartLevel();
                }
                return;
            }
            age+=dt;
            if(level>=Depth){Descend(dt,direction);return;}
            float scroll=speed*16*(level<0?.85f:1)*dt;
            MoveRows(scroll);
            float extent=MoveCube(dt,direction,scroll);

            // A shelf becomes solid only as it enters the picture. Check the lowest
            // rotated corner after motion, before rolling a gap or counting a coin.
            float spacing=Mathf.Clamp(speed*16,52,102);
            float nextTop=count==0?PixelScreen.H-1:rows[count-1].Y+spacing;
            // If spawning was blocked, resume at the edge, never halfway up the screen.
            nextTop=Mathf.Max(nextTop,PixelScreen.H-2);
            if(nextTop<=PixelScreen.H-1 && y+extent<nextTop)
            {
                int gap=random.Next(Left+24,Right-23);
                int previous=count==0?160:rows[count-1].Gap;
                // Break up long zigzags with a pair of connected openings. At high
                // speeds the cube needs a continuous fall to catch the camera.
                if(random.Next(4)==0)gap=Mathf.Clamp(previous+random.Next(-9,10),Left+24,Right-24);
                else gap=Mathf.Clamp(gap,previous-60,previous+60);
                AddRow(nextTop,gap);
            }

            if(y-extent>PixelScreen.H)
            {
                page=Page.Clear;clock=0;
                exitInk=Ink;
                flash=ChangingSignal?0:.2f;
                if(level+1==Depth){diveX=x-160;Play(Sound.Dive,.7f);}
                else Play(Sound.Clear);
                Burst(x,218,Ink,18);
            }
            else if(y+Radius<0 && age>3)
            {
                page=Page.Over;clock=0;flash=.32f;Play(Sound.Over);
                Burst(x,8,0xff3159,26);Save();
            }
        }
        void Navigate(Pad pad)
        {
            if(pad.Back||pad.Toggle){if(maze==null && !streetDeath)Play(Sound.Move);Title();return;}
            if(page==Page.Title)
            {
                if(pad.Side!=0){menu=(menu+pad.Side+3)%3;Play(Sound.Move);}
                if(!pad.Jump)return;
                if(menu==0)StartRun();
                else
                {
                    Play(Sound.Move);
                    if(menu==1){page=Page.Cubes;selected=equipped;}
                    else page=Page.Records;
                }
            }
            else if(page==Page.Cubes)
            {
                if(pad.Side!=0)
                {
                    int slots=Mathf.Min(owned+1,SkinCount);
                    selected=(selected+pad.Side+slots)%slots;
                    notice=0;Play(Sound.Move);
                }
                if(pad.Jump)ChooseSkin();
            }
            else if(page==Page.Records && pad.Jump){Play(Sound.Move);Title();}
            else if(page==Page.Over && clock>.46f && pad.Jump)
            {
                StartRun(level>=Depth,developerRun);
            }
        }
        public void Tick(float dt,Pad pad)
        {
            dt=Mathf.Min(dt,.1f);clean=pad.Clean;
            if(OutsideId>0 || awaitingStreet){StreetTick(dt,pad);return;}
            // Toggle on release so the existing F3 practice chords never
            // flash the map or change its state when skipping floors.
            if(pad.MapDown)mapPending=maze!=null && page==Page.Run;
            if(pad.LostFocus || pad.PreviewDepth || pad.PreviewDoor || pad.PreviewEnd || pad.PreviewHole || pad.PreviewFinal || pad.DeveloperRun)
                mapPending=false;
            if(pad.MapUp)
            {
                if(mapPending && maze!=null && page==Page.Run)mapOpen=!mapOpen;
                mapPending=false;
            }
            if(pad.DeveloperRun && !pad.LostFocus)
            {
                StartRun(false,true);Draw();p.Present();return;
            }
            if(!pad.LostFocus && (pad.PreviewFinal || (pad.PreviewHole && page==Page.Run &&
                maze!=null && !maze.Dead && !maze.Finished && maze.Drop==0)))
            {
                PreviewExitRoom(pad.PreviewFinal);Draw();p.Present();return;
            }
            if((pad.PreviewDoor || pad.PreviewEnd) && !pad.LostFocus)
            {
                TestService(pad.PreviewEnd);Draw();p.Present();return;
            }
            if(pad.PreviewDepth && !pad.LostFocus)
            {
                PreviewDepth(!practice || developerRun);
                Draw();p.Present();return;
            }
            if(pad.Mute){muted=!muted;music.mute=fx.mute=muted;Notify(muted?"SOUND OFF":"SOUND ON");}
            notice-=dt;
            if(page==Page.Run || page==Page.Clear)
            {
                bool diving=page==Page.Clear && level+1==Depth;
                bool wasPaused=paused;
                if(pad.LostFocus)paused=true;
                else if(pad.Pause || (paused && pad.Jump))paused=!paused;
                else if(pad.Back || pad.Toggle)
                {
                    if(paused){Save();Title();}
                    else paused=true;
                }
                if(diving && paused!=wasPaused)
                {
                    if(page==Page.Title)fx.Stop();
                    else if(paused)fx.Pause();
                    else fx.UnPause();
                }
                if(!paused && page!=Page.Title)
                {
                    depthInput=pad.DepthAxis;
                    stepTime+=dt;
                    while(stepTime>=Step && page!=Page.Over){stepTime-=Step;Advance(Step,pad.Axis);}
                }
            }
            else {clock+=dt;Navigate(pad);}
            if(!paused)
            {
                time+=dt;
                impact-=dt;flash-=dt;pulse-=dt;
                UpdateDust(dt);
            }
            Draw();
            p.Present();
        }
    }
}
