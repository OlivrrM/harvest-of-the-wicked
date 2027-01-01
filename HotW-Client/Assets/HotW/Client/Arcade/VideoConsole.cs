using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    struct Pad
    {
        public bool Jump,Down,Toggle,Pause,Mute,LostFocus,Back,Paint,Clean,MapDown,MapUp,PreviewVan,PreviewDepth,PreviewDoor,PreviewEnd,PreviewHole,PreviewFinal,DeveloperRun;
        public int Side, Axis, DepthAxis;
        public static Pad Read()
        {
            Pad p=new Pad();
            p.MapDown=Input.GetKeyDown(KeyCode.F3);
            p.MapUp=Input.GetKeyUp(KeyCode.F3);
            p.Jump=Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.W)
                ||Input.GetKeyDown(KeyCode.UpArrow)||Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.JoystickButton0);
            p.Down=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)||Input.GetKey(KeyCode.LeftControl)
                ||Input.GetKey(KeyCode.JoystickButton3);
            p.Toggle=Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.JoystickButton2);
            if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.JoystickButton4))p.Side=-1;
            if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.JoystickButton5))p.Side=1;
            if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.JoystickButton4))p.Axis--;
            if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.JoystickButton5))p.Axis++;
            if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.JoystickButton0))p.DepthAxis--;
            if(p.Down)p.DepthAxis++;
            p.Back=Input.GetKeyDown(KeyCode.Backspace)||Input.GetKeyDown(KeyCode.JoystickButton6);
            p.Paint=Input.GetKeyDown(KeyCode.C)||Input.GetKeyDown(KeyCode.JoystickButton3);
            p.Pause=Input.GetKeyDown(KeyCode.P)||Input.GetKeyDown(KeyCode.JoystickButton7);
            p.Mute=Input.GetKeyDown(KeyCode.M);
            return p;
        }
    }
    interface ICartridge : System.IDisposable
    {
        void Tick(float dt,Pad input);
    }

    sealed class VideoConsole
    {
        public readonly BuildingInfo House;
        readonly CameraRig rig;
        readonly int tx,tz;
        readonly Transform unit;
        readonly GameObject cart,glass;
        readonly Mesh shell,insert;
        readonly Material tube;
        readonly Quaternion front;
        readonly Vector3 screen;
        Texture2D bezel;
        const int GlassLayer=29;
        Camera displayCamera;
        RenderTexture street;
        int worldMask,glassLayer;
        PixelScreen pixels;
        ICartridge game;
        float travel;
        bool playing;
        public bool Active {get{return playing||travel>0;}}
        public bool Running {get{return playing && game!=null;}}
        public bool PlayingDepth {get{return game is CubeFall && ((CubeFall)game).InDepth;}}
        public bool PlayingCubeFall {get{return game is CubeFall;}}
        public bool OnScreen {get{return travel>=1 && Running;}}
        public float ActorOpacity {get{return Outside!=null?1:1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.06f,.44f,travel));}}
        readonly ClientWorld world;
        readonly NetClient net;
        public ClientEntity Outside
        {
            get
            {
                CubeFall cf=game as CubeFall;
                return playing && cf!=null && cf.OutsideId>0?world.Find(cf.OutsideId):null;
            }
        }
        public void Escape(int id)
        {
            CubeFall cf=game as CubeFall;
            if(cf!=null && playing)cf.Escape(id);
        }
        // Keep the real world camera on the cube for billboards, particles
        // and culling. Only the CRT glass reaches the window during the escape.
        void ShowStreet(bool active)
        {
            Camera cam=rig.Cam;
            if(active && street==null)
            {
                street=new RenderTexture(PixelScreen.W,PixelScreen.H,24,RenderTextureFormat.ARGB32);
                street.filterMode=FilterMode.Point;
                street.wrapMode=TextureWrapMode.Clamp;
                street.Create();
                worldMask=cam.cullingMask;glassLayer=glass.layer;
                glass.layer=GlassLayer;
                cam.cullingMask=worldMask & ~(1<<GlassLayer);
                cam.targetTexture=street;
                cam.aspect=PixelScreen.W/(float)PixelScreen.H;
                tube.SetTexture("_Scene",street);

                displayCamera=new GameObject("Cube Fall CRT").AddComponent<Camera>();
                displayCamera.depth=cam.depth+1;
                displayCamera.orthographic=true;
                displayCamera.cullingMask=1<<GlassLayer;
                displayCamera.clearFlags=CameraClearFlags.SolidColor;
                displayCamera.backgroundColor=Color.black;
                displayCamera.useOcclusionCulling=false;
                displayCamera.nearClipPlane=.08f;
                displayCamera.farClipPlane=2;
                displayCamera.transform.rotation=front;
                displayCamera.transform.position=ScreenAim-front*Vector3.forward*.69f;
            }
            else if(!active && street!=null)
            {
                displayCamera.enabled=false;
                Object.Destroy(displayCamera.gameObject);
                displayCamera=null;
                cam.targetTexture=null;
                cam.ResetAspect();
                cam.cullingMask=worldMask;
                glass.layer=glassLayer;
                tube.SetTexture("_Scene",null);
                street.Release();Object.Destroy(street);street=null;
            }
            if(active)displayCamera.orthographicSize=ScreenZoom(displayCamera);
        }
        Vector3 ScreenAim {get{return screen+front*new Vector3(.036f,-.007f,0);}}
        static float ScreenZoom(Camera cam){return Mathf.Max(.217f,.285f/Mathf.Max(.1f,cam.aspect));}
        public bool CloseUp {get{return Outside==null && travel>=.44f;}}
        public bool Feeding {get{return game!=null;}}
        public VideoConsole(ClientWorld world,Transform parent,CameraRig camera,NetClient link)
        {
            rig=camera;this.world=world;net=link;
            House=Arcade.House(world.Buildings);
            if(House==null)return;
            Arcade.Television(House,out tx,out tz);
            front=Quaternion.Euler(0,HouseStyle.Turns(House)*90+180,0);
            Vector3 centre=new Vector3(tx+.5f,0,tz+.5f);
            screen=centre+front*new Vector3(-.05f,.75f,-.238f);
            unit=new GameObject("West Wood video console").transform;
            unit.SetParent(parent,false);
            unit.position=centre+front*new Vector3(-.04f,.008f,-.43f);
            unit.rotation=front;
            shell=WorldProp.Bake("deck_system");
            insert=WorldProp.Bake("deck_cart");
            if(shell!=null)WorldProp.Attach(unit,shell);
            if(insert!=null){cart=WorldProp.Attach(unit,insert).gameObject;cart.SetActive(false);}
            glass=GameObject.CreatePrimitive(PrimitiveType.Quad);
            glass.name="CRT glass";
            Object.Destroy(glass.GetComponent<Collider>());
            glass.transform.SetParent(parent,false);
            glass.transform.position=screen+front*Vector3.right*.05f;glass.transform.rotation=front;
            glass.transform.localScale=new Vector3(.71f,.48f,1);
            tube=new Material(Resources.Load<Shader>("HotW/Arcade/Tube"));
            bezel=new Texture2D(2,2,TextureFormat.RGBA32,false);
            bezel.LoadImage(Resources.Load<TextAsset>("HotW/Arcade/Bezel").bytes);
            bezel.wrapMode=TextureWrapMode.Clamp;
            bezel.filterMode=FilterMode.Point;
            tube.SetTexture("_Bezel",bezel);
            glass.GetComponent<Renderer>().sharedMaterial=tube;
            glass.SetActive(false); unit.gameObject.SetActive(false);
        }

        public void SetSlot(int id) { if(cart!=null)cart.SetActive(id!=0); }

        public void Dialog(DialogMsg msg)
        {
            ShowStreet(false);
            playing=false;
            if(House==null||msg==null||msg.NpcId!=Arcade.Target)return;
            if(msg.Title.Length>0)SetSlot(msg.Cartridge);
            if(!msg.Playing)return;
            // Reopening Play during the camera pullback starts a fresh server session.
            if(game!=null){game.Dispose();game=null;}
            glass.SetActive(true);
            if(pixels==null){pixels=new PixelScreen();tube.mainTexture=pixels.Texture;}
            switch(msg.Cartridge)
            {
                case Items.CubeFall:
                    CubeFall cf=new CubeFall(pixels,glass);
                    cf.Connect(msg.ArcadeSeed,net.Send,rig);
                    game=cf;break;
                case Items.JumpyCoupe: game=new JumpyCoupe(pixels,glass,tube);break;
            }
            playing=game!=null;
        }

        public void Update(float dt,BuildingInfo room,Pad input)
        {
            if(House==null)return;
            bool here=room==House&&!House.Destroyed;
            if(unit.gameObject.activeSelf!=here)unit.gameObject.SetActive(here);
            if(!here||House.OnFire)playing=false;
            if(!Active&&game==null)return;
            // Loading the cartridge can stall a frame. Don't skip the actor fade.
            float cameraStep=Mathf.Min(dt,.05f)/(playing?1.32f:.74f);
            travel=here?Mathf.MoveTowards(travel,playing?1:0,cameraStep):0;
            Camera cam=rig.Cam;
            ShowStreet(Outside!=null);
            if(!Active)
            {
                cam.nearClipPlane=1f;
                if(game!=null){game.Dispose();game=null;}
                glass.SetActive(false);
                return;
            }
            // Play starts the cartridge. Travel only controls camera framing and the help strip.
            if(Running)game.Tick(dt,input);
            if(Outside!=null)
            {
                // The normal HUD reserves a bottom panel each frame. The
                // cartridge owns every pixel of the street render target.
                cam.rect=new Rect(0,0,1,1);
                cam.nearClipPlane=1;cam.orthographicSize=5;
                return;
            }
            float f=travel*travel*(3-2*travel);
            // Keep the old viewport framing while expanding to the full window.
            float panel=cam.rect.y*(1-f);
            cam.rect=new Rect(0,0,1,1);
            float zoom=ScreenZoom(cam);
            cam.orthographicSize=rig.Zoom*Mathf.Pow(zoom/rig.Zoom,f)/(1-panel);
            Quaternion q=Quaternion.Slerp(cam.transform.rotation,front,f);
            Vector3 aim=Vector3.Lerp(rig.Focus,ScreenAim,
                Mathf.SmoothStep(0,1,Mathf.Min(1,travel*1.22f)));
            aim-=q*Vector3.up*(panel*cam.orthographicSize);
            float distance=Mathf.Lerp(60,.69f,Mathf.SmoothStep(0,1,Mathf.Min(1,travel*1.7f)));
            cam.nearClipPlane=Mathf.Min(1,distance*.12f);
            cam.transform.rotation=q;
            cam.transform.position=aim-q*Vector3.forward*distance;
        }

        public void Dispose()
        {
            ShowStreet(false);
            if(game!=null)game.Dispose();
            if(shell!=null)Object.Destroy(shell);
            if(insert!=null)Object.Destroy(insert);
            if(tube!=null)Object.Destroy(tube);
            if(bezel!=null)Object.Destroy(bezel);
            if(pixels!=null)Object.Destroy(pixels.Texture);
            rig.Cam.nearClipPlane=1;
        }
    }
}
