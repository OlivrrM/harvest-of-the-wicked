using HotW.Shared;
using UnityEngine;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        ServiceMaze maze;
        bool mapOpen,mapPending,mapLeft,localMaze;
        int serviceSeed,serviceSide=-1,substep,packet,packed;
        int serviceDeck;
        float approach,entry,sendIn,wait;
        bool awaitingStreet,streetDeath,waitingAtHatch;
        public int OutsideId {get;private set;}
        CameraRig rig;
        System.Action<Message> send;
        public void Connect(int seed,System.Action<Message> output,CameraRig camera)
        {
            serviceSeed=seed;send=output;rig=camera;
        }
        void Signal(byte action,int value)
        {
            if(send!=null)send(new CartridgeMsg{Action=action,Value=value});
        }
        void ResetService()
        {
            if(maze!=null || streetDeath || entry>0)fx.Stop();
            if(music!=null)music.volume=.36f;
            mapOpen=mapPending=mapLeft=localMaze=false;
            maze=null;serviceSide=-1;approach=entry=wait=sendIn=0;cachedRoom=-1;
            waitingAtHatch=streetDeath=awaitingStreet=false;OutsideId=0;packet=packed=substep=0;
        }
        void PreviewExitRoom(bool final)
        {
            if(final && (page!=Page.Run || maze==null || maze.Dead || maze.Finished))
            {
                BeginPracticePreview();
                page=Page.Run;level=120;
                stepTime=clock=impact=pulse=0;
                maze=new ServiceMaze(serviceSeed^(level+1));
            }
            // End the server replay before moving locally. The existing admin
            // practice session permits the street preview but cannot earn loot.
            if(!localMaze)Signal(CartridgeMsg.Practice,121);
            practice=localMaze=true;
            packet=packed=substep=0;
            maze.PreviewExitRoom(final);
            if(final){fx.Stop();ServiceSound();}
            cachedRoom=-1;roll=pitch=0;
            paused=false;record=false;
            Notify("PRACTICE");
        }
        void TestService(bool end)
        {
            if(end && practice && page==Page.Run && maze!=null && maze.Floor<ServiceMaze.Floors-1)
            {
                paused=false;maze.Drop=53;return;
            }
            if(end && developerRun)
            {
                page=Page.Run;paused=false;awaitingStreet=true;
                music.Stop();Signal(CartridgeMsg.TestExit,0);return;
            }
            PreviewDepth(false);
            level=120;
            Signal(CartridgeMsg.Practice,121);
            serviceSide=random.Next(4);
            serviceDeck=0;
            // The shortcut always puts the model on the first practice slab.
            // Mirror its route if the introductory opening is under that wall.
            if(serviceSide==0)
                for(int i=0;i<Decks;i++)gates[i].Z=-gates[i].Z;
            waitingAtHatch=!end;
            if(end)
            {
                Signal(CartridgeMsg.TestExit,0);awaitingStreet=true;music.Stop();
            }
        }

        void PlaceServiceDoor()
        {
            // Find a slab with solid footing between its gap and the threshold.
            // Do not consume the random stream used to place later platforms.
            int first=(int)((uint)ServiceMaze.NextSeed(serviceSeed^level)%Decks);
            for(int i=0;i<Decks;i++)
            {
                serviceDeck=(first+i)%Decks;
                Gate g=gates[serviceDeck];
                if(g.X*ServiceMaze.DX[serviceSide]+g.Z*ServiceMaze.DZ[serviceSide]<=0)return;
            }
            serviceSide=(serviceSide+2)%4;
        }
        bool ServiceApproach(float dt,int horizontal)
        {
            if(waitingAtHatch && horizontal==0 && depthInput==0)return true;
            waitingAtHatch=false;
            int dx=ServiceMaze.DX[serviceSide],dz=ServiceMaze.DZ[serviceSide];
            float along=x*dx+z*dz,across=x*dz-z*dx;
            int toward=horizontal*dx+depthInput*dz,side=horizontal*dz-depthInput*dx;
            if(through || !grounded)return false;
            if(entry>0 || (along>=69 && Mathf.Abs(across)<=ServiceMaze.Passage && toward>0))
            {
                // Give the shutter time to open even on a direct landing.
                if(entry==0){fx.Stop();Play(Sound.Unseal,.49f);}
                entry=Mathf.Min(1,entry+dt/.38f);
                float travel=70+13*Ease(entry);
                x=Mathf.Lerp(x,dx*travel,entry);z=Mathf.Lerp(z,dz*travel,entry);
                roll+=dx*dt*4;pitch+=dz*dt*4;
                music.volume=.36f*(1-entry);
                if(entry<1)return true;
                Signal(CartridgeMsg.Enter,CartridgeMsg.Entrance(level+1,serviceSide));
                maze=new ServiceMaze(serviceSeed^(level+1),serviceSide);
                notice=0;
                ServiceSound();return true;
            }
            if(approach==0)
            {
                if(toward<=0 || blocked+dt<Grace)return false;
                approach=1.65f;
            }
            approach-=dt;
            if(approach<=0 || toward<0)
            {
                approach=0;blocked=Grace;
                ServiceDeath();return true;
            }
            float d=dt*(side==0?130:92);
            x=Mathf.Clamp(x+horizontal*d,-72,72);z=Mathf.Clamp(z+depthInput*d,-72,72);
            roll+=horizontal*d*.112f;pitch+=depthInput*d*.112f;
            return true;
        }
        static readonly string[] ServiceMusic={"ambience0","shutters","vacant","undertow","terminal"};
        void ServiceSound()
        {
            Track(ServiceMusic[maze.Floor]);
            music.volume=maze.Floor==0?.72f:.45f;
        }
        void ServiceDeath()
        {
            page=Page.Over;clock=0;paused=false;
            if(maze!=null || streetDeath){fx.Stop();Play(Sound.CutFeed,.54f);}
            else Play(Sound.Over);
            Save();
        }
        void ServiceStep(int direction)
        {
            if(awaitingStreet || ++substep<4)return;
            substep=0;
            int floor=maze.Floor,room=maze.Room,step=maze.Footstep,ox=maze.X,oz=maze.Z;
            int alert=maze.Alert;
            maze.Step(direction,depthInput);
            if(!localMaze)
            {
                packet|=(direction+1+(depthInput+1)*3)<<(4*packed++);
                if(packed==6 || maze.Dead || maze.Finished)
                {
                    Signal(CartridgeMsg.Steps,packet|(packed<<24));packet=packed=0;
                }
            }
            if(maze.Dead){music.Stop();ServiceDeath();return;}
            if(maze.Finished){awaitingStreet=true;if(practice)Signal(CartridgeMsg.TestExit,0);music.Stop();return;}
            if(floor!=maze.Floor){cachedRoom=-1;roll=pitch=0;ServiceSound();}
            else if(room!=maze.Room)
            {
                // Let the space go quiet between visits. A sound from beyond the
                // door should not behave like a confirmation beep on every move.
                int style=maze.Style[maze.Room];
                if(maze.Hunter<0 && style%9==0)Play(Sound.Distant,.26f);
                else if(style%4!=0)Play(floor>=3?Sound.Flooded:Sound.Passage,.26f);
            }
            else {roll+=(maze.X-ox)*.112f;pitch+=(maze.Z-oz)*.112f;}
            if(maze.Floor>=2)LeaveRipple(maze.X!=ox || maze.Z!=oz);
            if(maze.Alert>0 && alert==0)Play(Sound.Warning,.38f);
            if(step!=maze.Footstep)Play(Sound.Footfall,maze.Hunter==maze.Room?.29f:.16f);
            if(maze.Drop==1)
            {
                Play(Sound.Well,.52f);
                Row exit=new Row(); Pass(ref exit);
                notice=0;
            }
        }
        public void Escape(int id)
        {
            if(page!=Page.Run || (!awaitingStreet && maze==null && OutsideId==0))return;
            if(id==0)
            {
                streetDeath=OutsideId>0;
                OutsideId=0;awaitingStreet=false;maze=null;
                music.Stop();ServiceDeath();return;
            }
            OutsideId=id;awaitingStreet=false;paused=false;
            maze=null;Play(Sound.Passage,.33f);sendIn=0;
        }
        void StreetTick(float dt,Pad pad)
        {
            if(pad.Mute){muted=!muted;music.mute=fx.mute=muted;}
            p.Clear();
            if(awaitingStreet)
            {
                p.Box(0,0,320,224,Black);
                wait+=dt;
                if(wait>12)Escape(0);
            }
            else
            {
                sendIn-=dt;
                if(sendIn<=0)
                {
                    sendIn=.05f;
                    float a=rig.Yaw*Mathf.Deg2Rad,cs=Mathf.Cos(a),sn=Mathf.Sin(a);
                    int xIn=pad.LostFocus?0:pad.Axis,zIn=pad.LostFocus?0:-pad.DepthAxis;
                    float scale=(xIn!=0 && zIn!=0)?89:127;
                    int mx=128+Mathf.RoundToInt((xIn*cs+zIn*sn)*scale);
                    int mz=128+Mathf.RoundToInt((zIn*cs-xIn*sn)*scale);
                    Signal(CartridgeMsg.Drive,mx+(mz<<8));
                }
                if(!clean)
                {
                    Caption("ZONE",22,11,Ice);Score(level+1,22,23,2,White,Void);
                    Caption("SCORE",292,11,Ice);Score(score,292,23,score>=10000?1:2,White,Void);
                    if(practice)Caption(developerRun?"DEV TEST":"PRACTICE",160,201,Gold);
                }
            }
            p.Present();
        }
    }
}
