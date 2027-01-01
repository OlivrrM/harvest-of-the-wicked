using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    // Six overlapping pre-rendered sections, all owned by the same world entity.
    sealed class LarvaView
    {
        const int Width=128, Height=96, Columns=15, Directions=9;
        static Sprite[] frames;
        readonly SpriteRenderer[] pieces=new SpriteRenderer[LarvaPose.Links+1];
        readonly Vector3[] offsets=new Vector3[LarvaPose.Links+1];
        readonly Vector3[] scraps=new Vector3[LarvaPose.Links+1];
        readonly float[] cutTime=new float[LarvaPose.Links+1];
        readonly SpriteRenderer wound;
        int last=-1;

        public LarvaView(SpriteRenderer head)
        {
            if (frames==null)
            {
                TextAsset data=Resources.Load<TextAsset>("HotW/Motion/washed_larvae");
                Texture2D tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
                tex.LoadImage(data.bytes);
                tex.filterMode=FilterMode.Point;
                tex.wrapMode=TextureWrapMode.Clamp;
                Color32[] pixels=tex.GetPixels32();
                frames=new Sprite[30*Directions];
                for(int i=0;i<frames.Length;i++)
                {
                    Rect rect=new Rect(i%Columns*Width,tex.height-(1+i/Columns)*Height,Width,Height);
                    Sprite s=Sprite.Create(tex,rect,new Vector2(.5f,40f/Height),64,0,SpriteMeshType.FullRect);
                    CreatureMotion.Remember(s,pixels,tex.width);
                    frames[i]=s;
                }
                tex.Apply(false,true);
            }
            wound=new GameObject("Severed end").AddComponent<SpriteRenderer>();
            wound.transform.SetParent(head.transform,false);
            wound.enabled=false;
            pieces[0]=head;
            for(int k=1;k<pieces.Length;k++)
            {
                Transform t=new GameObject("Cuticle").transform;
                t.SetParent(head.transform,false);
                pieces[k]=t.gameObject.AddComponent<SpriteRenderer>();
            }
        }

        public bool Hover(Camera cam,Vector2 mouse,out float score)
        {
            score=float.MaxValue;
            for(int k=0;k<=last;k++)
            {
                float d;
                if(EntityViews.OnSprite(pieces[k],cam,mouse,out d))score=Mathf.Min(score,d);
            }
            return score<float.MaxValue;
        }

        // Match the rendered bend, including between snapshots. The two soft layers
        // join under the belly and narrow towards the tip, even on a tight turn.
        public void GroundContact(EffectBatch batch,ClientEntity e,TileMap map,float opacity)
        {
            for(int k=0;k<=last;k++)
            {
                float x=e.X+offsets[k].x, z=e.Z+offsets[k].z;
                if(map.Wading(x,z))continue;
                Vector3 d=k==0 ? new Vector3(Mathf.Cos(e.Facing),0,Mathf.Sin(e.Facing)) :
                    offsets[k-1]-offsets[k];
                float a=Mathf.Atan2(d.z,d.x);
                float width=k==5?.42f:k==4?.64f:k==0?.82f:.89f;
                if(k==0){x+=d.x*.14f;z+=d.z*.14f;}
                float length=k==0?.93f:.72f;
                batch.Ground(x,z,.022f,length,width,a,EffectBatch.CellGlow,
                    new Color32(9,2,4,(byte)(175*opacity)),EffectBatch.Alpha);
                batch.Ground(x,z,.024f,length*.82f,width*.67f,a,EffectBatch.CellGlow,
                    new Color32(3,1,2,(byte)(222*opacity)),EffectBatch.Alpha);
            }
        }

        static int Pose(ClientEntity e,float now,int step)
        {
            if(e.Warning!=null)
            {
                float elapsed=now-e.WarningStart;
                if(e.Warning.Action==EntityActionType.Spit)
                {
                    float t=elapsed-Balance.SpitWindup;
                    if(t<0)return 12+CreatureMotion.SpitFrame(elapsed);
                    return t<.10f?16:t<.26f?17:0;
                }
                if(e.Warning.Action==EntityActionType.MeleeWindup)
                    return 6+Mathf.Clamp((int)(3*elapsed/e.Warning.Param),0,2);
            }
            float f=(float)(now-e.SwingAt)/MeleeSim.SwingDuration(e.Cooldown);
            if(f>=0 && f<1)return f<.20f?8:f<.54f?9:f<.81f?10:11;
            return step;
        }

        public void Draw(ClientEntity e,CameraRig rig,float now,float y,float opacity,Color tint)
        {
            var body=e.Body;
            int count=body==null ? 0 : (int)body.Count;
            Vector3 pos=new Vector3(e.X,y,e.Z);
            if(body!=null && last>count)
            {
                for(int k=count+1;k<=last;k++)
                {
                    scraps[k]=pos+offsets[k];
                    cutTime[k]=now;
                }
            }
            bool moving=EntityAnim.Has(e.Anim,EntityAnim.Moving);
            int step=moving ? (int)(now*13)%6 : 0;
            int head=Pose(e,now,step);
            for(int k=1;k<=count;k++)
            {
                Vector3 target=new Vector3(body.X[k-1],0,body.Z[k-1]);
                offsets[k]=last<k?target:Vector3.Lerp(offsets[k],target,1-Mathf.Exp(-Time.deltaTime*22));
            }
            if(body!=null)last=count;
            wound.enabled=last>=0 && last<LarvaPose.Links;
            Quaternion rot=rig.BillboardRotation;
            float facing=e.Warning!=null ? MathUtil.DequantizeAngle(e.Warning.Angle) : head>=6 && head<12 ? e.ActionAngle : e.Facing;
            for(int k=0;k<pieces.Length;k++)
            {
                SpriteRenderer sr=pieces[k];
                float age=now-cutTime[k];
                bool lost=k>count;
                sr.enabled=!lost || (cutTime[k]>0 && age<.64f);
                if(!sr.enabled)continue;
                Vector3 tangent=k==0 ? new Vector3(Mathf.Cos(facing),0,Mathf.Sin(facing)) :
                    offsets[k-1]-offsets[k];
                Vector3 dir=Quaternion.Inverse(rot)*tangent;
                int angle=4+Mathf.RoundToInt(Mathf.Atan2(-dir.z,Mathf.Abs(dir.x))*8/Mathf.PI);
                int row=k==0?head:k==3?18+step:23+k;
                sr.sprite=frames[row*Directions+Mathf.Clamp(angle,0,8)];
                Vector3 p=pos+offsets[k];
                float s=e.Def.SpriteScale;
                if(lost)
                {
                    p=scraps[k]-tangent.normalized*(.28f*Mathf.Min(1,age*5));
                    p.y+=.13f*Mathf.Max(0,Mathf.Sin(age*12));
                    s*=1-Mathf.SmoothStep(0,1,(age-.23f)/.41f);
                }
                else if(!moving)p.y+=.012f*Mathf.Sin(Mathf.Floor(now*7)*.61f-k*.9f);
                // Offset along the sightline to clear the ground under the near feet.
                sr.transform.position=p+(Vector3.up-rot*Vector3.forward)*(.46f*s);
                sr.transform.rotation=rot;
                sr.transform.localScale=k==0 ? new Vector3(dir.x<0?-s:s,CameraRig.BillboardStretch*s,s) :
                    new Vector3((dir.x<0?-s:s)/pieces[0].transform.localScale.x,s/e.Def.SpriteScale,s/e.Def.SpriteScale);
                sr.sharedMaterial=opacity<1?HotWMaterials.FadingSprite:HotWMaterials.Sprite;
                sr.color=lost ? new Color(.61f,.27f,.25f,opacity):tint;
                if(wound.enabled && k==last)
                {
                    // Place the open end in world depth so the near side can conceal it.
                    Vector3 rear=-tangent.normalized;
                    wound.sprite=frames[29*Directions+Mathf.Clamp(angle,0,8)];
                    wound.transform.position=sr.transform.position+rear*(k==4?.21f:.27f);
                    wound.transform.rotation=rot;
                    wound.transform.localScale=k==0 ? Vector3.one : sr.transform.localScale;
                    wound.sharedMaterial=sr.sharedMaterial;
                    wound.color=tint;
                }
            }
        }
    }
}
