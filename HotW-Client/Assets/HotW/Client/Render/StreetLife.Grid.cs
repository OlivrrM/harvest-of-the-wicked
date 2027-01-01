using UnityEngine;
using HotW.Shared;
using System.Collections.Generic;

namespace HotW.Client
{
    sealed partial class StreetLife
    {
        struct Spark
        {
            public Vector3 Start,End;
            public float Time;
            public bool Shock, Lit;
            public float Power;
        }
        readonly List<Spark> _charges=new List<Spark>();
        float _nextBuzz,_nextFire,_buzzStart=-10;
        int _buzzPole;

        public void GridEffect(EntityActionMsg m,CombatAudio audio)
        {
            bool shock=m.Action==EntityActionType.Shock;
            _charges.Add(new Spark { Time=Time.time,Shock=shock,Power=Mathf.Clamp01(Mathf.Log(1+m.Param,2)/7f),
                Start=new Vector3(m.FromX,.54f,m.FromZ),End=new Vector3(m.ToX,shock?.08f:.48f,m.ToZ) });
            audio.Outside(shock?"fault":m.Angle==0?"scrap":"coal",m.FromX,m.FromZ,.74f);
        }
        static void Arc(EffectBatch b,Vector3 a,Vector3 z,float t)
        {
            Vector3 prev=a;
            for(int i=1;i<=6;i++)
            {
                float p=i*.166667f;
                Vector3 next=Vector3.Lerp(a,z,p);
                if(i<6)next+=new Vector3(Mathf.Cos(t+i*47),Mathf.Sin(t*2+i*16),Mathf.Sin(t-i*2))*.105f;
                b.Streak(prev,next,.055f,EffectBatch.CellSolid,new Color32(83,132,244,98),EffectBatch.Additive);
                b.Streak(prev,next,.022f,EffectBatch.CellSolid,new Color32(224,247,255,245),EffectBatch.Additive);
                prev=next;
            }
        }
        static Vector3 Tip(Support a)
        {
            return new Vector3(a.X+.39f,a.Broken?.16f:3.83f,a.Z+.5f);
        }
        static void Cable(EffectBatch b,Vector3 a,Vector3 end,float sag,int steps)
        {
            Vector3 last=a;
            for(int j=1;j<=steps;j++)
            {
                float t=j/(float)steps;
                Vector3 p=Vector3.Lerp(a,end,t)-Vector3.up*(sag*t*(1-t)*4);
                b.Streak(last,p,.029f,EffectBatch.CellSolid,new Color32(18,13,17,202),EffectBatch.Alpha);
                last=p;
            }
        }
        void Power(EffectBatch batch,float x,float z,float t,CombatAudio audio)
        {
            List<Support> grid=_world.Init.Grid;
            if(grid.Count==0)return;
            Vector3 eye=new Vector3(x,0,z);
            for(int i=1;i<grid.Count;i++)
            {
                Support a=grid[i],parent=grid[a.Parent];
                Vector3 p=Tip(a),q=Tip(parent);
                if(!a.Broken && Support.Meter(a.X,a.Z))
                {
                    Vector3 meter=new Vector3(a.X+.45f,1.43f,a.Z+.23f);
                    float dist=(meter-eye).sqrMagnitude-meter.y*meter.y;
                    if(dist<4.84f && t>_nextBuzz)
                    {
                        _buzzStart=t; _buzzPole=i;
                        _nextBuzz=t+4+Mathf.Repeat(t*7,5);
                        audio.Outside("wire",meter.x,meter.z,.56f*(1-dist/5));
                    }
                    if(i==_buzzPole && t-_buzzStart<1.38f)
                    {
                        float age=t-_buzzStart;
                        float hot=(1-age/1.38f)*(.7f+.28f*Mathf.Cos(age*41));
                        batch.Billboard(meter,.38f,EffectBatch.CellGlow,new Color32(125,173,243,(byte)(215*hot)),EffectBatch.Additive);
                        for(int j=0;j<3;j++)
                        {
                            float f=Mathf.Repeat(age*5+j*.314f,1);
                            Vector3 tip=meter+new Vector3((j-1)*f*.17f,.11f*f-.26f*f*f,-.09f*f);
                            batch.Billboard(tip,.038f,EffectBatch.CellSolid,new Color32(163,201,253,(byte)(255*hot*(1-f))),EffectBatch.Additive);
                        }
                    }
                }
                if((p-eye).sqrMagnitude>900 && (q-eye).sqrMagnitude>900 && ((p+q)*.5f-eye).sqrMagnitude>1600)continue;
                if(a.Broken)
                {
                    Vector3 end=p+Vector3.right*(1.18f*Mathf.Sin(t*4));
                    if(Mathf.Sin(t*19)>.23f)Arc(batch,end,end+Vector3.up*.36f,t*71);
                    batch.Billboard(end,.7f,EffectBatch.CellGlow,new Color32(102,158,255,154),EffectBatch.Additive);
                }
                float sag=a.Broken?.57f:Mathf.Clamp((p-q).magnitude*.051f,.25f,1.54f);
                if(a.Parent==0)q=new Vector3(parent.X-.16f,1.87f,parent.Z+.58f);
                Cable(batch,p,q,sag,11);
            }
            // Only one service drop. Keep the rest of the street free of low spans.
            BuildingInfo shop=HousePlan.PawnHouse(_world.Buildings);
            if(shop!=null && !shop.Destroyed && grid.Count>2)
            {
                Vector3 roof=new Vector3(shop.DoorX+.5f,2.07f,shop.DoorZ+.5f)+WorldArt.TurnQuarter(new Vector3(.99f,0,.77f),HouseStyle.Turns(shop));
                Vector3 hub=Tip(grid[2]);
                if((roof-eye).sqrMagnitude<1100 && (hub-roof).sqrMagnitude<400)Cable(batch,hub,roof,.43f,8);
            }
            Vector3 fire=Tip(grid[0]);fire.y=.5f;fire.x+=.11f;
            if((fire-eye).sqrMagnitude<625)
            {
                if(t>_nextFire){audio.Outside("embers",fire.x,fire.z,.38f);_nextFire=t+2.15f;}
                float flare=0;
                for(int i=0;i<_charges.Count;i++)
                {
                    Spark a=_charges[i];
                    float age=t-a.Time-.48f;
                    if(a.Shock || age<0)continue;
                    if(!a.Lit){
                        audio.Outside(a.Power>.46f?"maw-roar":"maw-draft",fire.x,fire.z,.3f+a.Power*.59f);
                        a.Lit=true;_charges[i]=a;
                    }
                    flare=Mathf.Max(flare,(.29f+.71f*a.Power)*Mathf.Clamp01(1-age/(.59f+.72f*a.Power)));
                }
                for(int k=0;k<4;k++)
                {
                    Vector3 mouth=fire+new Vector3(Mathf.Sin(k*1.570796f),0,Mathf.Cos(k*1.570796f))*.54f;
                    batch.Billboard(mouth,1.04f+.81f*flare+.09f*Mathf.Sin(14*t),EffectBatch.CellGlow,new Color32(255,85,17,(byte)(96+142*flare)),EffectBatch.Additive);
                    Vector3 across=new Vector3(Mathf.Cos(k*1.570796f),0,-Mathf.Sin(k*1.570796f));
                    for(int i=-1;i<=1;i++)
                    {
                        Vector3 bed=mouth+across*(i*.248f)-Vector3.up*.18f;
                        FireSprites.Furnace(batch,bed,t,3*k+5*(i+1),(i==0?.76f:.53f)+.55f*flare);
                        float f=Mathf.Repeat(t*.91f+i*.21f+k*.19f,1);
                        batch.Billboard(bed+Vector3.up*f*(.75f+flare*.3f)+across*(.088f*Mathf.Sin(t*6+i)),.046f,EffectBatch.CellDot,
                            new Color32(253,144,47,(byte)(198*(1-f))),EffectBatch.Additive);
                    }
                }
                // Contact shadows under the piers and a fine-edged column of ash.
                for(int dx=-1;dx<=1;dx+=2)
                    for(int dz=-1;dz<=1;dz+=2)
                        batch.Ground(fire.x+dx*.86f,fire.z+dz*.86f,.018f,.88f,.88f,0,
                            EffectBatch.CellGlow,new Color32(14,8,10,155),EffectBatch.Alpha);
                const int wisps=24;
                for(int i=0;i<wisps;i++)
                {
                    float f=Mathf.Repeat(t*.254f+i/(float)wisps,1);
                    float drift=f*f*1.94f+(.06f+.22f*f)*Mathf.Sin(i+f*7);
                    Vector3 p=fire+new Vector3(drift,3.23f+3.51f*f,.17f*Mathf.Sin(i+f*2));
                    float opacity=Mathf.Clamp01(f*18)*(1-f)*(1-f*.54f);
                    byte tone=(byte)(51+(i*7)%19);
                    batch.Fleck(p,.87f+f*1.44f+.09f*Mathf.Sin(i),i*2.39f+f*(i%2==0?1.27f:-1.09f),
                        i%16,new Color32(tone,(byte)(tone-6),(byte)(tone-5),(byte)(opacity*171)),EffectBatch.MawSoot);
                }
            }
            for(int i=_charges.Count-1;i>=0;i--)
            {
                Spark a=_charges[i];float age=t-a.Time;
                if(age>(a.Shock?.89f:1.82f)){_charges.RemoveAt(i);continue;}
                if(a.Shock)
                {
                    for(int k=0;k<6;k++)
                        Arc(batch,a.End,a.Start+new Vector3(Mathf.Sin(k*4)*.4f,k*.22f-.34f,Mathf.Cos(k*4)*.34f),t*63+k);
                    batch.Billboard(a.Start,3.4f,EffectBatch.CellGlow,new Color32(168,215,255,(byte)(240*(1-age))),EffectBatch.Additive);
                    continue;
                }
                float f=Mathf.Min(1,age/.48f);
                Vector3 d=(a.Start-a.End).normalized; d.y=0;
                Vector3 hit=a.End+d*.54f;
                Vector3 at=Vector3.Lerp(a.Start,hit,f)+Vector3.up*(f*(1-f)*3);
                if(f<1)batch.Fleck(at,.28f,t*6,EffectBatch.CellSolid,new Color32(79,58,44,255),EffectBatch.Alpha);
                else if(age<.89f)for(int k=0;k<10+30*a.Power;k++)
                {
                    float r=age-.48f;
                    Vector3 hot=hit+new Vector3(Mathf.Cos(k)*r,r*(k%3)*(1+.5f*a.Power),Mathf.Sin(k)*r);
                    batch.Billboard(hot,.26f-r*.49f,EffectBatch.CellGlow,new Color32(255,155,57,215),EffectBatch.Additive);
                }
            }
        }
    }
}
