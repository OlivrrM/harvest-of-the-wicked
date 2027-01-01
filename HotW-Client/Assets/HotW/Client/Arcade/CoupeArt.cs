using UnityEngine;

namespace HotW.Client
{
    sealed partial class JumpyCoupe
    {
        const int Ink=0x17132e,Cream=0xfff7df,Gold=0xffcf47,Pink=0xff4c76,Ice=0x70f4f8;
        void Label(string s,int x,int y,int c,int size=1)
        {
            p.Text(s,x+1,y+size,Ink,size,true);p.Text(s,x,y,c,size,true);
        }
        void Logo(string s,int x,int y,int c)
        {
            for(int i=4;i>=0;i--)p.Text(s,x+i/2,y+i,i>2?Ink:i>0?0xcd3358:c,4,true,true);
        }
        void Header(string title)
        {
            p.Box(0,0,320,27,Ink);p.Box(0,26,320,1,Ice);
            p.Text(title,19,8,Cream,2);
            p.Disc(246,13,5,Gold);p.Box(245,10,2,7,0xd98214);
            p.Text(bank.ToString("000000"),256,10,Gold);
        }
        void Options(bool retry)
        {
            string[] options=retry?RetryOptions:StartOptions;
            for(int i=0;i<3;i++)
            {
                int x=19+i*95;
                bool on=choice==i;
                p.Box(x,177,92,21,Ink);
                p.Box(x+1,178,90,on?18:1,on?Gold:Ice);
                p.Text(options[i],x+46,184,on?Ink:Cream,1,true);
            }
            p.Box(54,200,212,15,Ink);
            Label("A D  BROWSE     SPACE  SELECT",160,204,Cream);
        }
        static readonly string[] StartOptions={"DRIVE","GARAGE","LOCATIONS"};
        static readonly string[] RetryOptions={"RETRY","GARAGE","LOCATIONS"};
        static readonly string[] PaintNames={"GREEN","RED","BLUE","GOLD"};
        void Browse()
        {
            bool garage=mode!=Mode.Locations;
            Header(garage?"GARAGE":"LOCATIONS");
            string title=garage?Cars[cursor]:Locations[cursor];
            Label(title,160,36,Cream,2);
            Label("<",23,100,Gold,2);Label(">",297,100,Gold,2);
            p.Box(0,164,320,60,Ink);p.Box(0,164,320,1,Pink);
            string action,hint;
            if(garage)
            {
                action=mode==Mode.Buy?"CONFIRM  "+Prices[cursor]+"  COINS":Owns(cursor)?
                    (cursor==car?"SELECTED":"SELECT CAR"):(warning>0?"NEED "+(Prices[cursor]-bank)+" MORE":"BUY  "+Prices[cursor]+"  COINS");
                hint=(cursor+1).ToString("00")+" / "+Cars.Length;
                int finish=finishes[cursor];
                string colour=finish<0?"FACTORY":PaintNames[finish];
                if(mode==Mode.Buy)hint+="    "+colour;
                else if(cursor==0 && earned<PaintPrices[1])hint+="   PAINT AT "+PaintPrices[1]+" COINS";
                else hint+="    C  PAINT    "+colour;
            }
            else
            {
                action=best>=Requirements[cursor]?(cursor==stage?"SELECTED":"SELECT LOCATION"):"UNLOCK AT "+Requirements[cursor];
                hint="BEST "+best.ToString("00000")+"   "+(cursor+1)+" / 5";
            }
            Label(action,160,171,warning>0?Pink:Gold,2);
            Label(hint,160,190,Ice);
            Label(mode==Mode.Buy?"SPACE  BUY    BACKSPACE  CANCEL":"A D  BROWSE    SPACE  OK    BACKSPACE  BACK",160,204,Cream);
        }
        // Project the real lane onto the curved tube's input texture. The
        // blinking chevrons point in the approaching vehicle's direction.
        void Approach(Thing t)
        {
            bool rear=t.Id==CoupeScene.Van;
            if(rear?(t.Z<4 || t.Z>13):(t.Rate<=1 || t.Z> -12 || t.Z< -speed*t.Rate*1.3f))return;
            Vector3 point=scene.LanePoint(t.Lane,rear?2.6f:-8.5f);
            int x=Mathf.Clamp((int)(point.x*PixelScreen.W),23,297);
            int y=Mathf.Clamp((int)((1-point.y)*PixelScreen.H),54,198);
            int color=(int)(elapsed*6)%2==0?Gold:Pink;
            p.Disc(x,y,10,Ink);p.Disc(x,y,8,color);p.Text("!",x-2,y-3,Ink);
            int sign=rear?1:-1;
            for(int i=-4;i<=4;i++)
                p.Box(x+sign*(17-Mathf.Abs(i))-1,y+i,3,1,color);
        }
        void Draw()
        {
            p.Clear();
            if(mode==Mode.Garage||mode==Mode.Buy||mode==Mode.Locations)
            {
                if(mode==Mode.Locations)scene.Select(cursor,elapsed);
                else scene.Garage(cursor,turn,Paint(cursor));
                Browse();
            }
            else
            {
                bool title=mode==Mode.Title,wreck=mode==Mode.Wreck;
                float pan=title?0:wreck?1:Mathf.SmoothStep(0,1,age/.72f);
                float y=title?0:alt,x=title?0:-3.2f*xLane;
                float jolt=Mathf.Max(0,shake)*Mathf.Sin(age*93)*.48f;
                scene.Track(stage,distance,x,y,Mathf.Min(1.85f,1+age*.25f),pan,jolt,speed);
                float tumble=wreck?Mathf.Min(1,age*1.7f):0;
                float turnCar=title?0:(lane-xLane)*18;
                float pitch=title?0:Mathf.Clamp(vy*1.35f,-19,15)+Mathf.Max(0,squash)*-37;
                // The original driving.anim steers 2.5 degrees either way,
                // drifts 25cm over four seconds and bobs 5cm at 2.4Hz.
                // Apply this only to the model. Lane checks and camera stay steady.
                float cycle=elapsed% (25f/6f);
                float blend=title?1f:wreck?0f:(1-Mathf.Clamp01(alt*3))*(1-Mathf.Abs(lane-xLane));
                float weave=Mathf.Sin(Mathf.Min(cycle,4)*Mathf.PI*.5f)*blend;
                float bob=(.025f-.025f*Mathf.Cos(elapsed*Mathf.PI*4.8f))*blend;
                float surge=.1f*Mathf.Sin(Mathf.Min(cycle,4)*Mathf.PI)*blend;
                if(wreck && detonatedMine!=null)
                {
                    scene.Detonate(car,new Vector3(x,y,0),
                        new Vector3(-3.2f*detonatedMine.Lane,0,detonatedMine.Z),age);
                }
                else
                    scene.Car(car,x+.25f*weave,y+bob+Mathf.Sin(tumble*Mathf.PI)*1.35f+tumble*.22f,surge,turnCar-2.5f*weave+tumble*134,
                        pitch+tumble*360,turnCar*.45f+tumble*92,distance*2.8f,Paint(car),false);
                foreach(Thing a in road)
                    scene.Obstacle(a.Id,-3.2f*a.Lane,a.Y,a.Z,elapsed,a.WheelAngle);
                foreach(Spark s in sparks)
                {
                    float w=Mathf.Min(.21f,s.Life*.56f);
                    scene.Box(s.Pos.x,s.Pos.y,s.Pos.z,w,w,w,s.Colour);
                }
                if(!clean || mode!=Mode.Race)
                {
                    if(title)
                    {
                        Logo("JUMPY",98,24,Cream);Logo("COUPE",225,24,Gold);
                        Label(Locations[stage]+"   /   BEST "+best,160,62,Cream);
                        Options(false);
                    }
                    else if(wreck&&age>ResultsAt)
                    {
                        p.Box(26,38,268,109,Ink);p.Box(26,38,268,2,Pink);
                        Label(record?"NEW BEST!":detonatedMine!=null?"BLOWN UP!":"WRECKED!",160,50,Gold,2);
                        Label(((int)score).ToString("00000"),160,75,Cream,3);
                        Label("COINS +"+coins+"    BEST "+best,160,108,Gold);
                        string note=Locations[stage];
                        for(int j=1;j<Requirements.Length;j++)
                            if(oldBest<Requirements[j]&&best>=Requirements[j])note=Locations[j]+" UNLOCKED!";
                        Label(note,160,126,Ice);Options(true);
                    }
                    else if(mode==Mode.Paused)
                    {
                        p.Box(42,77,236,68,Ink);Label("PAUSED",160,87,Gold,2);
                        Label("SPACE  RESUME",160,112,Cream);Label("BACKSPACE  END RUN",160,128,Ice);
                    }
                    else if(!wreck)
                    {
                        Label(((int)score).ToString("00000"),160,17,Cream,3);
                        Label(coins.ToString("000"),49,22,Gold,2);p.Disc(23,28,5,Gold);
                        Label((int)(speed*2.237f)+" MPH",268,23,Cream);
                        if(bonusTime>0)Label("+"+bonus,160,44+(int)(bonusTime*7),Gold);
                        foreach(Thing t in road)Approach(t);
                    }
                }
            }
            p.Present();scene.Render();
        }
    }
}
