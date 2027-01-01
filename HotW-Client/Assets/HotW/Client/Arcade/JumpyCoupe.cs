using System;
using System.Collections.Generic;
using UnityEngine;

namespace HotW.Client
{
    sealed partial class JumpyCoupe : ICartridge
    {
        internal static void ClearProgress()
        {
            foreach(string id in "best coins earned cars car stage".Split(' ')) PlayerPrefs.DeleteKey(SaveKey+id);
            for(int i=0;i<Cars.Length;i++) PlayerPrefs.DeleteKey(PaintKey(i));
        }

        enum Mode { Title, Garage, Buy, Locations, Race, Paused, Wreck }
        sealed class Thing
        {
            public int Id, Lane;
            public float Z,Y,Rate,WheelAngle;
            public bool Passed;
        }
        sealed class Spark
        {
            public Vector3 Pos,Vel;
            public float Life;
            public int Colour;
        }
        const string SaveKey="hotw.jc.";
        static readonly string[] Locations={"SUBURBIA","DESERT","ARCTIC","COAST","RETROWAVE"};
        static readonly int[] Requirements={0,1000,2000,3000,5000};
        static readonly string[] Themes={"Suburb","Desert","Arctic","Coast","Retrowave","Garage","Death"};
        static readonly string[] Cars={"THE COUPE","THE CUBOID","THE COLD HATCH","THE SHADE","THE TRADESMAN",
            "THE COUPE FROM HELL","THE STOCKHOLM SYNDROME","THE SWAN","THE LAND YACHT","THE PONY",
            "THE PIGGY BUS","THE EXTREME BOX","THE PIXIE","THE BUG EYE","THE LEADED GAS GUZZLER",
            "THE GERMAN EXCESS","THE RACEHORSE","THE HELLISH CAT","THE CRISIS","THE RUNAWAY RIG","STEAMING PILE OF"};
        static readonly int[] Prices={0,20,50,75,100,150,200,250,300,350,400,450,500,550,600,650,700,750,800,1000,1500};
        static readonly int[] Paints={0x39ff43,0xff405b,0x54dfff,0xffad34};
        static readonly int[] PaintPrices={0,10,30,60};
        readonly PixelScreen p;
        readonly CoupeScene scene;
        readonly System.Random rng=new System.Random();
        readonly List<Thing> road=new List<Thing>();
        readonly List<Spark> sparks=new List<Spark>();
        readonly AudioClip[] sounds=new AudioClip[9];
        readonly AudioSource music,fx;
        Mode mode;
        // -1 keeps the factory texture. The Coupe's original green is palette entry 0.
        readonly int[] finishes=new int[Cars.Length];
        static string PaintKey(int id){return id==0?SaveKey+"paint":SaveKey+"paint."+id;}
        static int Stock(int id){return id==0?0:-1;}
        int Paint(int id){return finishes[id]<0?-1:Paints[finishes[id]];}
        int best,bank,coins,lane,pattern,bonus,stage,car,owned,cursor,choice,theme=-1,oldBest,earned;
        float elapsed,age,distance,speed,score,xLane,alt,vy,next,shake,squash,bonusTime,buffer,turn,warning;
        bool muted,record,clean;
        Thing van,detonatedMine;
        float ResultsAt {get{return detonatedMine==null?.65f:.84f;}}
        float vanDue;
        bool vanHeard;
        bool Owns(int i){return (owned&(1<<i))!=0;}
        public JumpyCoupe(PixelScreen screen,GameObject audio,Material tube)
        {
            p=screen;scene=new CoupeScene(tube);
            best=PlayerPrefs.GetInt(SaveKey+"best");
            bank=PlayerPrefs.GetInt(SaveKey+"coins");
            earned=Math.Max(bank,PlayerPrefs.GetInt(SaveKey+"earned"));
            for(int i=0;i<finishes.Length;i++)
                finishes[i]=Mathf.Clamp(PlayerPrefs.GetInt(PaintKey(i),Stock(i)),Stock(i),Paints.Length-1);
            owned=PlayerPrefs.GetInt(SaveKey+"cars")|1;
            car=Mathf.Clamp(PlayerPrefs.GetInt(SaveKey+"car"),0,Cars.Length-1);
            if(!Owns(car))car=0;
            stage=Mathf.Clamp(PlayerPrefs.GetInt(SaveKey+"stage"),0,Locations.Length-1);
            if(best<Requirements[stage])stage=0;
            muted=PlayerPrefs.GetInt(SaveKey+"mute")!=0;
            string[] names={"CarJump","LaneSwitch","CoinCollect","ConeHit","CarHitGround","CarDestroy","Navigate","VanEngine","Explosion"};
            for(int i=0;i<names.Length;i++)sounds[i]=Resources.Load<AudioClip>("HotW/Arcade/"+names[i]);
            music=audio.AddComponent<AudioSource>();fx=audio.AddComponent<AudioSource>();
            music.loop=true;music.mute=fx.mute=muted;
            Music(stage);
        }
        void Music(int id)
        {
            if(theme==id)return;
            theme=id;music.Stop();
            music.clip=Resources.Load<AudioClip>("HotW/Arcade/"+Themes[id]);
            music.volume=.24f;
            if(music.clip!=null)music.Play();
        }
        void Sound(int i,float volume){if(sounds[i]!=null)fx.PlayOneShot(sounds[i],volume);}
        void Save()
        {
            PlayerPrefs.SetInt(SaveKey+"best",best);
            PlayerPrefs.SetInt(SaveKey+"coins",bank);
            PlayerPrefs.SetInt(SaveKey+"earned",earned);
            PlayerPrefs.SetInt(SaveKey+"cars",owned);
            PlayerPrefs.SetInt(SaveKey+"car",car);
            PlayerPrefs.SetInt(SaveKey+"stage",stage);
            PlayerPrefs.SetInt(SaveKey+"mute",muted?1:0);
            PlayerPrefs.Save();
        }
        void BankRun()
        {
            if(mode!=Mode.Race && mode!=Mode.Paused)return;
            oldBest=best;record=(int)score>best;
            best=Math.Max(best,(int)score);bank+=coins;earned+=coins;
            Save();
        }
        public void Dispose()
        {
            if(mode==Mode.Race||mode==Mode.Paused)BankRun();else Save();
            scene.Dispose();
            music.Stop();fx.Stop();
            UnityEngine.Object.Destroy(music);UnityEngine.Object.Destroy(fx);
        }
        void Home()
        {
            BankRun();
            mode=Mode.Title;detonatedMine=null;choice=0;warning=0;Music(stage);
            road.Clear();sparks.Clear();
        }
        void Start()
        {
            mode=Mode.Race;lane=choice=0;speed=20;next=0;
            age=distance=score=xLane=alt=vy=shake=bonusTime=buffer=squash=0;
            coins=pattern=0;record=false;road.Clear();sparks.Clear();
            van=null;detonatedMine=null;vanDue=rng.Next(18,33);
            Music(stage);Sound(6,.36f);
        }
        void Menu(Pad input)
        {
            if(mode==Mode.Wreck&&age<ResultsAt+.05f)return;
            if(input.Back)
            {
                if(mode==Mode.Buy)mode=Mode.Garage;
                else Home();
                return;
            }
            int dx=input.Toggle?1:input.Side;
            if(mode==Mode.Buy)
            {
                if(input.Jump && !Owns(cursor) && bank>=Prices[cursor])
                {
                    bank-=Prices[cursor];owned|=1<<cursor;car=cursor;
                    Sound(2,.65f);Save();mode=Mode.Garage;
                }
                return;
            }
            if(mode==Mode.Garage||mode==Mode.Locations)
            {
                bool garage=mode==Mode.Garage;
                if(dx!=0)
                {
                    int count=garage?Cars.Length:Locations.Length;
                    cursor=(cursor+dx+count)%count;turn=20;warning=0;Sound(6,.36f);
                    if(!garage)Music(cursor);
                }
                if(garage&&input.Paint)
                {
                    int nextPaint=finishes[cursor]+1;
                    if(nextPaint>=Paints.Length||PaintPrices[nextPaint]>earned)nextPaint=Stock(cursor);
                    if(nextPaint!=finishes[cursor])
                    {
                        finishes[cursor]=nextPaint;
                        PlayerPrefs.SetInt(PaintKey(cursor),nextPaint);
                        PlayerPrefs.Save();
                        Sound(6,.36f);
                    }
                }
                if(!input.Jump)return;
                if(garage&&!Owns(cursor))
                {
                    if(bank>=Prices[cursor])mode=Mode.Buy;
                    else {warning=.9f;Sound(3,.25f);}
                    return;
                }
                if(!garage&&best<Requirements[cursor]){warning=.9f;Sound(3,.25f);return;}
                if(garage)car=cursor;else stage=cursor;
                Sound(4,.37f);Save();Home();return;
            }
            if(dx!=0){choice=(choice+dx+3)%3;Sound(6,.36f);}
            if(!input.Jump)return;
            if(choice==0){Start();return;}
            mode=choice==1?Mode.Garage:Mode.Locations;
            cursor=choice==1?car:stage;turn=20;warning=0;
            Music(choice==1?5:stage);
        }
        public void Tick(float dt,Pad input)
        {
            clean=input.Clean;warning-=dt;
            if(input.Mute){muted=!muted;music.mute=fx.mute=muted;}
            if(mode==Mode.Race)
            {
                if(input.Pause||input.LostFocus)mode=Mode.Paused;
                else
                {
                    if(input.PreviewVan && van==null)SpawnVan(true);
                    int dest=input.Toggle?1-lane:input.Side<0?0:input.Side>0?1:lane;
                    if(dest!=lane){lane=dest;Sound(1,.45f);}
                    if(input.Jump)buffer=.12f;
                }
            }
            else if(mode==Mode.Paused)
            {
                if(input.Back)Home();
                else if((input.Pause||input.Jump)&&!input.LostFocus)mode=Mode.Race;
            }
            else Menu(input);
            music.volume=mode==Mode.Paused?.06f:.24f;
            if(mode!=Mode.Paused)
            {
                elapsed+=dt;turn+=dt*32;
                for(float left=Mathf.Min(.12f,dt);left>0;left-=1f/120f)
                    Step(Mathf.Min(1f/120f,left),input.Down);
            }
            Draw();
        }

        // Metres along the road. Negative z runs to screen right.
        void Add(int id,int track,float offset,float height=0)
        {
            // Leave the van a clear run off the right edge after it passes.
            if(van!=null && van.Z<=-6f && van.Z> -32f && track==van.Lane && id!=CoupeScene.Coin)return;
            // Relative speeds from the PC prefabs. Schedule by arrival time so
            // the gap and the associated coin line stay playable at every speed.
            float rate=id==CoupeScene.Police||id==CoupeScene.Ambulance?2f:
                id==CoupeScene.Truck?1.75f*.975f:id==CoupeScene.Bus?1.6f*.975f:id==1?1.8f:1f;
            road.Add(new Thing{Id=id,Lane=track,Z=-speed*rate*1.62f-offset,Y=height,Rate=rate});
        }
        void SpawnVan(bool preview=false)
        {
            van=new Thing{Id=CoupeScene.Van,Lane=preview?1-lane:rng.Next(2),Z=preview?16f:34.58f,Rate=-.15f};
            road.Add(van);vanHeard=false;vanDue=age+rng.Next(18,33);
        }
        void Wave()
        {
            if(van!=null && van.Z> -6f)
            {
                // Keep an escape lane open throughout the overtake. Account for
                // the time between spawning this wave and it reaching the player.
                float gap=van.Z-.15f*speed*1.62f;
                if(gap<11f)
                {
                    for(int j=0;j<5;j++)Add(CoupeScene.Coin,1-van.Lane,j*2.5f,.94f);
                    next=1.55f;
                    return;
                }
            }
            int side=rng.Next(2),wave=pattern<4?pattern:rng.Next(9);
            pattern++;
            if(wave==0)
            {
                for(int j=0;j<5;j++)Add(CoupeScene.Coin,0,j*2.3f,.91f);
                Add(CoupeScene.Cone,0,12);
            }
            else if(wave==1||wave==5)
            {
                int id=wave==1?CoupeScene.Gate:CoupeScene.Mine;
                Add(id,0,0);Add(id,1,0);
                for(int j=-2;j<=2;j++)Add(CoupeScene.Coin,side,j*speed*.16f,3.26f-j*j*.26f);
            }
            else if(wave==2||wave==6)
            {
                Add(wave==2?CoupeScene.Truck:CoupeScene.Bus,side,0);
                for(int j=-2;j<=2;j++)Add(CoupeScene.Coin,1-side,j*2.65f,.98f);
            }
            else if(wave==3)
            {
                Add(1,side,0);Add(CoupeScene.Cone,1-side,1);
                Add(CoupeScene.Coin,side,0,3.25f);
            }
            else if(wave>=7)
            {
                Add(wave==7?CoupeScene.Police:CoupeScene.Ambulance,side,0);
                for(int j=0;j<4;j++)Add(CoupeScene.Coin,1-side,j*2,.94f);
            }
            else
            {
                Add(CoupeScene.Truck,side,0);Add(CoupeScene.Gate,1-side,0);
                for(int j=-1;j<=1;j++)Add(CoupeScene.Coin,1-side,j*speed*.17f,3.28f-j*j*.35f);
            }
            next=Mathf.Max(1.48f,2.02f-age*.006f)+rng.Next(20)*.01f;
        }
        void Burst(int count,int colour,float force)
        {
            BurstAt(new Vector3(-3.2f*xLane,alt+.38f,0),count,colour,force);
        }
        void BurstAt(Vector3 origin,int count,int colour,float force)
        {
            for(int i=0;i<count;i++)sparks.Add(new Spark{
                Pos=origin,
                Vel=new Vector3(rng.Next(-6,7)*.54f,rng.Next(1,11)*.7f,rng.Next(-4,13)) * force,
                Life=.22f+rng.Next(39)*.01f,Colour=colour});
        }
        void Points(int n){score+=n;bonus=n;bonusTime=.53f;}
        void Crash(Thing mine=null)
        {
            BankRun();mode=Mode.Wreck;age=0;Music(6);
            detonatedMine=mine;
            if(mine!=null)
            {
                road.Remove(mine);
                shake=.74f;
                Sound(8,.65f);
                BurstAt(new Vector3(-3.2f*mine.Lane,.22f,mine.Z),31,0xffca36,1.52f);
                Burst(38,0xff6431,1.72f);Burst(18,0xfff2ac,1.35f);
                return;
            }
            shake=.46f;Sound(5,.5f);
            Burst(30,0xff6934,1.28f);Burst(27,0xffe25f,1.08f);
        }
        void Step(float dt,bool drop)
        {
            if(mode==Mode.Title){distance+=dt*7;return;}
            if(mode!=Mode.Race&&mode!=Mode.Wreck)return;
            age+=dt;shake-=dt;squash-=dt;bonusTime-=dt;
            for(int i=sparks.Count-1;i>=0;i--)
            {
                Spark v=sparks[i];v.Life-=dt;v.Pos+=v.Vel*dt;v.Vel.y-=dt*15;
                if(v.Life<=0)sparks.RemoveAt(i);
            }
            if(mode==Mode.Wreck)return;
            speed=Mathf.Min(36,speed+Mathf.Max(.08f,.25f-.0225f*Mathf.Floor(score/50))*dt);
            score+=dt*(speed/20)*1.1f;distance+=speed*dt;
            if(van==null && score>=800 && age>=vanDue)SpawnVan();
            next-=dt;if(next<=0)Wave();
            xLane=Mathf.Lerp(xLane,lane,dt*7.5f);
            if(buffer>0&&alt==0){vy=10;Sound(0,.53f);buffer=0;Burst(6,0xfff2c6,.5f);}
            buffer-=dt;
            if(vy>0||alt>0)
            {
                vy-=(drop?120:20)*dt;alt+=vy*dt;
                if(alt<=0){alt=vy=0;Sound(4,.42f);squash=.14f;Burst(9,0xf1d291,.58f);}
            }
            for(int i=road.Count-1;i>=0;i--)
            {
                Thing t=road[i];
                t.Z+=speed*t.Rate*dt;
                t.WheelAngle+=Mathf.Abs(t.Rate-1)*speed*dt*2.6f;
                if(t==van && t.Z<10 && !vanHeard){vanHeard=true;Sound(7,.55f);}
                if(t.Z>38f || (t==van && t.Z< -52f))
                {
                    if(t==van)van=null;
                    road.RemoveAt(i);continue;
                }
                float d=Mathf.Abs(t.Z);
                bool near=Mathf.Abs(t.Lane-xLane)<.52f;
                int id=t.Id;
                if(id==CoupeScene.Coin||id==CoupeScene.Cone)
                {
                    bool coin=id==CoupeScene.Coin;
                    if(near&&d<1.67f&&(coin?Mathf.Abs(t.Y-alt-.84f)<1.05f:alt<.85f))
                    {
                        if(coin)coins++;Points(coin?2:5);Sound(coin?2:3,.36f);
                        Burst(7,coin?0xffdc37:0xff7638,.62f);road.RemoveAt(i);
                    }
                    continue;
                }
                bool small=id==CoupeScene.Gate||id==CoupeScene.Mine;
                float reach=CoupeScene.Length(car)*.4f+(small?.28f:CoupeScene.Length(id)*.41f);
                float h=small?(id==CoupeScene.Mine?.5f:1.12f):id==CoupeScene.Bus||id==CoupeScene.Truck||id==CoupeScene.Van?3.3f:id==CoupeScene.Ambulance?2.27f:1.62f;
                if(near&&d<reach&&alt<h){Crash(id==CoupeScene.Mine?t:null);return;}
                if(!t.Passed && (t.Rate>0?t.Z>=0:t.Z<=0))
                {
                    t.Passed=true;
                    if(near)Points(small?10:id==CoupeScene.Police?35:id==CoupeScene.Ambulance?40:50);
                }
            }
        }
    }
}
