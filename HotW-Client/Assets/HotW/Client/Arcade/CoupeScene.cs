using UnityEngine;
using System.IO;

namespace HotW.Client
{
    // Only this camera receives the cartridge draw calls. The CRT samples its
    // point-filtered colour buffer and the separate pixel type layer.
    sealed class CoupeScene
    {
        readonly Camera cam;
        readonly RenderTexture target;
        readonly Material tube,lit;
        readonly Mesh[] models;
        readonly Texture2D[] textures;
        readonly int[] skins,wheels;
        // Only the garage preview or the player can use a custom finish.
        // Keep one decoded overlay, even after browsing the entire garage.
        readonly byte[][] paintMasks;
        Texture2D paintMask;
        int maskCar=-1;
        readonly Mesh cube,quad,ball;
        readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        Vector4 fog;
        const int Layer=30;
        const int HouseA=21,HouseB=22,Birch=23,Pine=24,Cactus=25,Rock=26,Pyramid=27,
            Igloo=28,Fir=29,Snowman=30,Cabin=31,Palm=32,Lifeguard=33,Parasol=34,Ship=35,
            Lamp=36,Hydrant=37,Island=40,Peak=41;
        public const int Cone=38,Coin=39,Gate=42,Truck=43,Police=44,Ambulance=45,Mine=46,Bus=47,Van=48;
        static readonly int[] Skies={0x409deb,0x598add,0x6285ca,0x138ddd,0x24105d};
        static readonly int[] Haze={0xfff1ce,0xffdea4,0xe6f7ff,0xfff1d9,0xfc5189};
        static readonly int[] Grass={0x8fc853,0xf6bf6a,0xc1dfef,0xf7dc97,0x341953};
        static Color C(int v){return new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);}
        static Mesh Primitive(PrimitiveType t)
        {
            GameObject g=GameObject.CreatePrimitive(t);
            g.SetActive(false);
            Mesh m=g.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(g);
            return m;
        }
        public CoupeScene(Material display)
        {
            tube=display;
            target=new RenderTexture(320,224,24,RenderTextureFormat.ARGB32);
            target.filterMode=FilterMode.Point;
            target.wrapMode=TextureWrapMode.Clamp;
            target.Create();
            tube.SetTexture("_Scene",target);
            cam=new GameObject("Coupe camera").AddComponent<Camera>();
            cam.depth=-90;cam.cullingMask=1<<Layer;cam.targetTexture=target;
            cam.nearClipPlane=.1f;cam.farClipPlane=150;
            cam.aspect=320f/224;cam.clearFlags=CameraClearFlags.SolidColor;
            cam.useOcclusionCulling=false;
            cam.enabled=false;
            lit=new Material(Resources.Load<Shader>("HotW/Arcade/CoupeLit"));
            cube=Primitive(PrimitiveType.Cube);quad=Primitive(PrimitiveType.Quad);ball=Primitive(PrimitiveType.Sphere);
            using(BinaryReader b=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("HotW/Arcade/Coupe").bytes)))
            {
                textures=new Texture2D[b.ReadInt32()];
                models=new Mesh[b.ReadInt32()];
                skins=new int[models.Length];wheels=new int[models.Length];
                for(int j=0;j<textures.Length;j++)
                {
                    Texture2D t=textures[j]=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    t.LoadImage(b.ReadBytes(b.ReadInt32()));
                    t.filterMode=FilterMode.Point;t.Apply(false,true);
                }
                for(int j=0;j<models.Length;j++)
                {
                    skins[j]=b.ReadInt32();wheels[j]=b.ReadInt32();
                    int count=b.ReadInt32(),indices=b.ReadInt32();
                    Vector3[] v=new Vector3[count],n=new Vector3[count];
                    Vector2[] uv=new Vector2[count],hub=new Vector2[count];
                    for(int k=0;k<count;k++)
                    {
                        v[k]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                        n[k]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                        uv[k]=new Vector2(b.ReadSingle(),b.ReadSingle());
                        hub[k]=new Vector2(b.ReadSingle(),b.ReadSingle());
                    }
                    int[] ix=new int[indices];
                    for(int k=0;k<ix.Length;k++)ix[k]=b.ReadUInt16();
                    Mesh mesh=models[j]=new Mesh();
                    mesh.vertices=v;mesh.normals=n;mesh.uv=uv;mesh.uv2=hub;mesh.triangles=ix;
                    mesh.UploadMeshData(true);
                }
                paintMasks=new byte[b.ReadInt32()][];
                for(int i=0;i<paintMasks.Length;i++)paintMasks[i]=b.ReadBytes(b.ReadInt32());
            }
        }
        public void Dispose()
        {
            tube.SetTexture("_Scene",null);
            cam.targetTexture=null;
            Object.Destroy(cam.gameObject);target.Release();Object.Destroy(target);Object.Destroy(lit);
            foreach(Mesh m in models)Object.Destroy(m);
            foreach(Texture2D t in textures)Object.Destroy(t);
            if(paintMask!=null)Object.Destroy(paintMask);
        }
        public void Render(){cam.Render();}
        void Draw(int id,Vector3 pos,Quaternion rot,Vector3 size,int tint,float spin,float style)
        {
            bool plain=id<0;
            props.SetTexture("_MainTex",plain?Texture2D.whiteTexture:textures[skins[id]]);
            props.SetTexture("_Wheels",plain?Texture2D.whiteTexture:textures[wheels[id]]);
            props.SetFloat("_ArrowTrim",id==0?1f:0f);
            props.SetVector("_Tint",C(tint));
            props.SetVector("_RoadFog",fog);
            props.SetVector("_Details",new Vector4(plain?0:1,spin,style,id==-2?1:0));
            Graphics.DrawMesh(plain?(id==-2?quad:id==-3?ball:cube):models[id],Matrix4x4.TRS(pos,rot,size),lit,Layer,cam,0,props,false,false);
        }
        public void Box(float x,float y,float z,float w,float h,float d,int col)
        {
            Draw(-1,new Vector3(x,y,z),Quaternion.identity,new Vector3(w,h,d),col,0,1);
        }
        void Prop(int id,float x,float y,float z,float height,float yaw)
        {
            Draw(id,new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),Vector3.one*(height/models[id].bounds.size.y),0xffffff,0,0);
        }
        void Shadow(float x,float z,float w,float d,int tint)
        {
            Box(x,.011f,z,w,.012f,d,tint);
            Box(x,.012f,z,w*.88f,.012f,d*1.09f,tint);
        }
        public Vector3 LanePoint(int lane,float z)
        {
            return cam.WorldToViewportPoint(new Vector3(-3.2f*lane,.18f,z));
        }
        public void Obstacle(int id,float x,float y,float z,float time,float spin)
        {
            if(id==Coin){Prop(id,x,y-.43f,z,.93f,90+time*184);return;}
            if(id==Gate||id==Mine||id==Cone)
            {
                Shadow(x,z,id==Gate?2.8f:.74f,.62f,0x39374e);
                Prop(id,x,y,z,id==Gate?1.16f:id==Mine?.58f:.83f,0);return;
            }
            // The van overtakes from behind. Everything else drives into
            // the player's lane from up the road.
            Car(id,x,y,z,id==Van?0:180,0,0,spin,-1,false);
            if(id==Police || id==Ambulance)
                Box(x,y+(id==Police?1.62f:2.44f),z,.84f,.14f,.27f,(int)(time*9)%2==0?0xff3434:0x498dff);
        }
        public static float Length(int id)
        {
            if(id==Truck||id==Bus)return 7.5f;
            if(id==Van)return 6.1f;
            if(id==Ambulance)return 5.7f;
            return id==12?3.4f:id==1||id==2?3.85f:4.46f;
        }
        public void Car(int id,float x,float y,float z,float yaw,float tilt,float roll,float spin,int paint,bool garage)
        {
            float length=Length(id);
            if(!garage)Shadow(x,z,1.78f-y*.19f,length*.87f-y*.22f,0x302e45);
            float scale=length/models[id].bounds.size.z;
            Vector3 s=new Vector3(scale*1.11f,scale,scale);
            Quaternion q=Quaternion.Euler(tilt,yaw,roll);
            Vector3 pivot=Vector3.up*(models[id].bounds.size.y*scale*.48f);
            bool custom=paint>=0 && id<paintMasks.Length;
            if(custom && maskCar!=id)
            {
                if(paintMask==null)paintMask=new Texture2D(2,2,TextureFormat.RGBA32,false);
                paintMask.LoadImage(paintMasks[id]);
                paintMask.filterMode=FilterMode.Point;
                props.SetTexture("_BodyMask",paintMask);
                maskCar=id;
            }
            Draw(id,new Vector3(x,y,z)+pivot-q*pivot,q,s,custom?paint:0xffffff,-spin,custom?2:0);
        }
        void Puff(Vector3 pos,float width,float height,int colour)
        {
            if(width<.01f||height<.01f)return;
            Draw(-3,pos,Quaternion.identity,new Vector3(width,height,width),colour,0,-1);
        }
        // Two staggered blooms. Inner lobes burn out first, leaving smoke
        // above the expanding skirt of sparks at road level.
        void Fireball(Vector3 centre,float t,float size)
        {
            if(t<0||t>.92f)return;
            float progress=Mathf.Clamp01(t/.4f);
            float heat=Mathf.Clamp01(1-t/.38f);
            float radius=size*(.58f+Mathf.Sin(progress*Mathf.PI*.74f));
            // Break the shock front into outward-moving streaks. Keep the
            // roadway visible beneath them so the second mine stays readable.
            if(t<.32f)
            {
                float travel=Mathf.Clamp01(t/.32f);
                for(int j=0;j<13;j++)
                {
                    Quaternion q=Quaternion.Euler(0,j*137.5f,0);
                    float reach=size*(.55f+travel*(2.7f+j%4));
                    Vector3 point=centre+q*Vector3.forward*reach+Vector3.up*(.18f+travel*(j%3));
                    float w=(1-travel)*.20f;
                    Draw(-1,point,q,new Vector3(w,w,5*w),j%2==0?0xfff6c3:0xffae1a,0,1);
                }
            }
            for(int i=0;i<9;i++)
            {
                float theta=i*2.4f;
                float u=t-.016f*(i%4);
                if(u<0)continue;
                float spread=size*(.26f+2.16f*u)*(1+.29f*(i%3));
                Vector3 drift=new Vector3(Mathf.Cos(theta)*spread,(.42f+u*(3+i%4))*size,Mathf.Sin(theta)*spread);
                float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,.81f,u));
                int c=u<.065f?0xfff6bb:u<.13f?0xffca36:u<.21f?0xff6b1b:
                    u<.30f?0xb7321c:u<.38f?0x753434:i%2==0?0x40374a:0x5c5262;
                float diameter=radius*(1.26f-.17f*(i%3))*fade;
                Puff(centre+drift,diameter,diameter*1.08f,c);
            }
            Vector3 core=centre+new Vector3(-.66f,.56f+t*2,.2f)*size;
            Puff(core,radius*2.15f*heat,radius*2.80f*heat,
                t<.095f?0xfffbe1:t<.20f?0xffe555:0xff7825);
            if(t<.26f)
                Puff(core+new Vector3(-.48f,.10f,.19f)*size,radius*1.45f*heat,radius*1.93f*heat,
                    t<.14f?0xffffe6:0xffef75);
        }
        public void Detonate(int id,Vector3 body,Vector3 mine,float t)
        {
            if(t>2f)return;
            float scale=Length(id)/models[id].bounds.size.z;
            // Keep this car's tyres and hubs. The burst shader detaches each
            // wheel from the chassis and spins it along its own trajectory.
            props.SetVector("_Burst",new Vector4(t,1/scale,1,0));
            Draw(id,body,Quaternion.identity,new Vector3(scale*1.11f,scale,scale),0xffffff,-19*t,0);
            props.SetVector("_Burst",Vector4.zero);
            Fireball(mine,t,.78f);
            Fireball(body,t*.91f,1.16f);
        }
        void CameraAt(Vector3 pos,Quaternion rotation,float fov,int stage,bool interior)
        {
            cam.transform.position=pos;cam.transform.rotation=rotation;cam.fieldOfView=fov;
            cam.backgroundColor=C(Haze[stage]);fog=C(Haze[stage]);fog.w=interior?0:.022f;
            float h=2*80*Mathf.Tan(.5f*fov*Mathf.Deg2Rad);
            Draw(-2,pos+rotation*Vector3.forward*80,rotation,new Vector3(h*cam.aspect,h,1),Skies[stage],0,stage==4?1:0);
        }
        public void Garage(int car,float angle,int paint)
        {
            // The Runaway Rig's roof would otherwise intersect the nameplate.
            float lift=car==19?.73f:car==4||car==15?.19f:0;
            CameraAt(new Vector3(-7.9f,2.95f+lift,-5.45f),Quaternion.LookRotation(new Vector3(7.9f,-2.57f,5.45f)),car==19?42:34,0,true);
            // Inspection bay. The backdrop stays still as the turntable rotates.
            Box(0,-.14f,0,32,.2f,32,0x353149);
            Box(8,4,0,.32f,9,28,0x252139);Box(0,4,8,20,9,.32f,0x252139);
            for(int i=-6;i<9;i+=3)
            {
                Box(7.7f,3,i,.42f,7,.42f,0x58496d);Box(i,3,7.7f,.42f,7,.42f,0x58496d);
                Box(7.53f,1.8f,i-1.5f,.2f,.16f,2.5f,0x7cffff);
                Box(i-1.5f,1.8f,7.53f,2.5f,.16f,.2f,0xff6887);
                Box(0,-.032f,i,30,.01f,.023f,0x514c67);Box(i,-.032f,0,.023f,.01f,30,0x514c67);
            }
            for(int i=0;i<32;i++)
            {
                Quaternion q=Quaternion.Euler(0,11.25f*i,0);
                Draw(-1,q*Vector3.forward*2.98f,q,new Vector3(.55f,.06f,.09f),i%4==0?0xffcd48:0x58cbe7,0,1);
            }
            Draw(-1,new Vector3(0,-.018f,0),Quaternion.Euler(0,angle,0),new Vector3(2,.02f,Length(car)),0x141227,0,1);
            Car(car,0,0,0,angle,0,0,0,paint,true);
        }
        public void Select(int stage,float t)
        {
            CameraAt(new Vector3(-13,10,-12),Quaternion.LookRotation(new Vector3(13,-10.72f,12)),39,stage,true);
            float bob=.13f*Mathf.Sin(t*2.8f);
            Quaternion q=Quaternion.Euler(0,t*15,0);
            Draw(Island,new Vector3(0,-2.61f+bob,0),q,Vector3.one*.97f,Grass[stage],0,3);
            int id=stage==0?HouseA:stage==1?Pyramid:stage==2?Igloo:stage==3?Lifeguard:Peak;
            Prop(id,0,bob-.33f,0,stage==2?1.9f:2.9f,t*15-90);
            for(int i=0;i<3;i++)
            {
                Vector3 pos=q*Quaternion.Euler(0,i*117+43,0)*Vector3.forward*2.52f;
                Prop(stage==0?Pine:stage==1?Cactus:stage==2?Fir:Palm,pos.x,bob-.34f,pos.z,i==0?2.4f:1.7f,t*15+30);
            }
        }
        public void Track(int stage,float distance,float lane,float height,float lag,float pan,float shake,float velocity)
        {
            // Match the original MainMenuCam and GameplayCam. A half-strength
            // follow keeps both lanes and the landing patch in view.
            Vector3 race=new Vector3(-12.724f+lane*.5f,6.144f+height*.5f,lag);
            Vector3 title=new Vector3(-7.5f,3,-6.5f);
            CameraAt(Vector3.Lerp(title,race,pan)+Vector3.up*shake,
                Quaternion.Euler(10+5*pan,50+68*pan,0),35+(15+Mathf.Max(0,velocity-20)*.46f)*pan,stage,false);
            bool retro=stage==4;
            Box(-1.6f,-.27f,0,160,.4f,180,Grass[stage]);
            Box(-1.6f,-.052f,0,7.75f,.1f,165,retro?0x231e47:0x555765);
            for(int j=0;j<2;j++)
            {
                float edge=j==0?-5.24f:2.04f;
                Box(edge,.001f,0,.105f,.008f,162,retro?0x48ffff:0xfff6cc);
                Box(edge+(j==0?-.24f:.24f),.005f,0,.26f,.011f,162,retro?0xe54baa:0xc3bcb8);
            }
            // The menu sees behind us, the driving camera sees ahead. Keep
            // complete segments around both ends, even throughout the blend.
            for(int j=-17;j<=16;j++)
            {
                float z=j*5+distance%5;
                Box(-1.6f,.002f,z,.105f,.006f,2.45f,retro?0xff79e6:0xf7eee0);
                if(retro)Box(18,-.045f,z,31,.02f,.09f,0xff39c3);
            }
            if(retro)for(int i=3;i<34;i+=3)Box(i,-.045f,0,.06f,.02f,140,0xea48fa);
            if(stage==3)Box(23,-.05f,0,28,.016f,142,0x20acd4);
            if(stage==0||stage==2) Box(3.62f,-.04f,0,2,.08f,145,stage==0?0xd8cfc0:0xccddec);
            // The sky plane sits 80m away. Even at the widest race FOV,
            // its corners are within 108m of the camera. Allow another 18m
            // for the largest prop and camera offset before recycling.
            int strip=Mathf.FloorToInt(distance/14f);
            float phase=distance-strip*14f;
            for(int j=-10;j<=9;j++)
            {
                float z=j*14+phase;
                int n=((j-strip)%6+6)%6;
                if(stage==0)
                {
                    Box(11,-.058f,z+.45f,9,.012f,9.5f,0x6c9f46);
                    Box(6,-.055f,z+5.7f,2.5f,.012f,1.88f,0x659b45);
                    Prop(n%2==0?HouseA:HouseB,12,-.08f,z,5.5f+n*.18f,-90);
                    Prop(n%2==0?Pine:Birch,6,-.08f,z+5.5f,4.3f+n*.15f,60);
                    Prop(Lamp,4.9f,0,z-4,5.1f,90);
                    if(n%2==1)Prop(Hydrant,2.98f,0,z+1,.83f,0);
                    Prop(Pine,19,-.1f,z+5,11,0);
                }
                if(stage==1)
                {
                    Prop(Cactus,7,0,z,2.35f,90);
                    Prop(Rock,10,-.18f,z+6,2.2f,0);
                    Prop(Pyramid,29,-.12f,z,n%2==0?15:7,10);
                }
                if(stage==2)
                {
                    Prop(n%2==1?Igloo:Cabin,11,0,z,n%2==1?3.5f:5.4f,90);
                    Prop(Fir,7,-.12f,z+5,5.5f,12);Prop(Snowman,5,0,z-2,1.72f,80);
                    Prop(Fir,19,-.12f,z,10+n,20);
                }
                if(stage==3)
                {
                    Prop(Palm,7,0,z,5.4f,40);
                    Prop(n%2==0?Lifeguard:Parasol,6,0,z+6,n%2==0?4.7f:2.6f,80);
                    if(n%3==0)Prop(Ship,24,-.8f,z,5.6f,0);
                    Box(9,-.03f,z,1,.01f,9,0xf6ffff);
                }
                if(retro)
                {
                    Prop(Palm,6,0,z,5.7f,0);
                    Prop(Peak,21,0,z,6+n,30);
                    for(int k=0;k<5;k++)Box(5,k+1,z+5,.14f,.84f,.14f,k<2?0x31ffff:0xff3fd5);
                }
            }
        }
    }
}
