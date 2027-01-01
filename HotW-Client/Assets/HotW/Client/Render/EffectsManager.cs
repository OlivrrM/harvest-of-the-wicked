using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Short lived visual effects: particles, melee arcs, rings, flashes, shadows, building fires, aim lines
    /// and placement previews. Everything is emitted into an EffectBatch each frame.
    /// </summary>
    public sealed class EffectsManager
    {
        struct Particle
        {
            public Vector3 P, V;
            public float Age, Life;
            public float Size0, Size1;
            public Color32 C0, C1;
            public byte Cell, Layer;
            public float Gravity, Drag, Angle, Spin;
        }

        struct Stain
        {
            public Vector3 P, Across, Along;
            public float Start, Life;
            public int Cell;
        }

        sealed class Arc
        {
            public ClientEntity Owner;
            public float Aim, Range, Start, Duration;
            public EntityActionMsg Mark;
            public float X { get { return Mark == null ? Owner.X : Mark.ToX; } }
            public float Z { get { return Mark == null ? Owner.Z : Mark.ToZ; } }
            public Color32 Color;
            public bool PlayerSwipe, Chop, Backhand;
            public MeleeStyle Style;
        }

        sealed class Ring
        {
            public float X, Z, Y, Start, Duration, R0, R1;
            public Color32 Color;
        }

        const int MaxParticles = 3000;

        readonly ClientWorld _world;
        readonly Particle[] _p = new Particle[MaxParticles];
        int _count;
        // Landing marks expire independently of the main death splatter.
        readonly int[] _patterns = new int[EffectBatch.DeathPatterns];
        int _remaining, _lastPattern = -1;
        readonly Stain[] _deathStains = new Stain[48], _spots = new Stain[160];
        int _deathIndex, _spotIndex;
        readonly List<Arc> _arcs = new List<Arc>();
        readonly List<Ring> _rings = new List<Ring>();
        float _time;
        readonly Dictionary<int, float> _fireAcc = new Dictionary<int, float>();
        float _interiorFireAcc;
        readonly BuildingModels _buildingModels;

        public int ParticleCount { get { return _count; } }
        public float Time { get { return _time; } }

        public EffectsManager(ClientWorld world, BuildingModels buildingModels)
        {
            _world = world;
            _buildingModels = buildingModels;
        }

        static Color32 C32(Color c, float alpha)
        {
            return new Color32((byte)Mathf.Clamp(c.r * 255f, 0f, 255f), (byte)Mathf.Clamp(c.g * 255f, 0f, 255f),
                (byte)Mathf.Clamp(c.b * 255f, 0f, 255f), (byte)Mathf.Clamp(alpha * 255f, 0f, 255f));
        }

        static Color32 Fade(Color32 c, float k)
        {
            return new Color32(c.r, c.g, c.b, (byte)Mathf.Clamp(c.a * k, 0f, 255f));
        }

        void Emit(Vector3 p, Vector3 v, float life, float size0, float size1, Color32 c0, Color32 c1, int cell, int layer, float gravity, float drag)
        {
            if (_count >= MaxParticles) return;
            Particle q = new Particle();
            q.P = p;
            q.V = v;
            q.Life = Mathf.Max(0.01f, life);
            q.Size0 = size0;
            q.Size1 = size1;
            q.C0 = c0;
            q.C1 = c1;
            q.Cell = (byte)cell;
            q.Layer = (byte)layer;
            q.Gravity = gravity;
            q.Drag = drag;
            if (layer == EffectBatch.Debris || layer == EffectBatch.Sparks)
            {
                q.Angle = cell == EffectBatch.Fire ? Random.Range(-.2f,.2f) : Random.Range(-Mathf.PI,Mathf.PI);
                q.Spin = Random.Range(-1f,1f) * (cell == EffectBatch.Smoke || cell == EffectBatch.Fire ? .6f : 13f);
            }
            _p[_count++] = q;
        }

        static Vector3 RandomDir(float spread)
        {
            return new Vector3(Random.Range(-spread, spread), Random.Range(-spread, spread), Random.Range(-spread, spread));
        }

        // ------------------------------------------------------------------ spawners

        public void MeleeSwing(ClientEntity owner, float aim, float range, float cooldown, bool playerSwipe,
            MeleeStyle style = MeleeStyle.Swing, bool chop = false)
        {
            Arc a = new Arc();
            a.Owner = owner;
            a.Mark = owner.MeleeMark;
            a.Aim = aim;
            a.Range = style == MeleeStyle.Swing && !chop ? range : Mathf.Max(0.6f, range);
            a.Start = _time;
            a.Duration = MeleeSim.SwingDuration(cooldown);
            a.Color = playerSwipe ? new Color32(225,206,177,210) : new Color32(216,118,74,210);
            a.PlayerSwipe = playerSwipe;
            a.Backhand = playerSwipe && owner.Backhand;
            a.Style = style;
            a.Chop = chop;
            _arcs.Add(a);
        }

        public void DashCut(ClientEntity owner, float aim)
        {
            // A short blade trail follows the existing dash. Damage still uses the swept body.
            for (int i = _arcs.Count - 1; i >= 0; i--)
                if (_arcs[i].Owner == owner) _arcs.RemoveAt(i);
            _arcs.Add(new Arc { Owner = owner, Aim = aim, Start = _time, Range = 1.12f,
                Duration = Balance.DashDuration, PlayerSwipe = true, Color = new Color32(236,207,165,211) });
        }

        public void DashTrail(float x, float z, Color color)
        {
            Emit(new Vector3(x,.23f,z),Vector3.up*.27f,.24f,.64f,.88f,Soot,new Color32(53,39,28,0),EffectBatch.Smoke, EffectBatch.Debris,0,0);
            Emit(new Vector3(x, 0.5f, z), Vector3.zero, 0.22f, 0.68f, 0.34f, C32(new Color(.88f,.61f,.37f), 0.38f),
                C32(color, 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
        }

        public void MuzzleFlash(float x, float z, float angle, Color color)
        {
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 p = new Vector3(x, 0.55f, z) + dir * 0.45f;
            Emit(p,dir*.78f,.095f,.85f,.24f,FullTint,new Color32(255,133,67,0),EffectBatch.Flash,EffectBatch.Sparks,0,0);
            Emit(p,dir*.48f+Vector3.up*.34f,.36f,.28f,.68f,new Color32(92,79,65,159),new Color32(32,20,22,0),EffectBatch.Smoke, EffectBatch.Debris,0,1);
            Emit(p, Vector3.zero, 0.07f, 0.72f, 0.5f, C32(new Color(1f, 0.9f, 0.55f), 1f), C32(new Color(1f, 0.6f, 0.2f), 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
            for (int i = 0; i < 4; i++)
                Emit(p, dir * Random.Range(3f, 6f) + RandomDir(1.5f), Random.Range(0.06f, 0.14f), 0.37f, 0.09f,
                    C32(new Color(1f, 0.85f, 0.4f), 1f), C32(color, 0f), EffectBatch.Spark, EffectBatch.Sparks, 0f, 2f);
        }

        public void OrbFlash(float x, float z, float angle, Color color, bool big)
        {
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 p = new Vector3(x, 0.55f, z) + dir * 0.4f;
            float s = big ? 1.8f : 0.8f;
            Emit(p, Vector3.zero, big ? 0.25f : 0.12f, s, s * 0.4f, C32(Color.Lerp(color, Color.white, 0.4f), 0.9f), C32(color, 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
            Emit(p,dir*.7f,big?.29f:.16f,s*.45f,s*1.2f,C32(color,.88f),C32(color,0),EffectBatch.Energy,EffectBatch.Sparks,0,0);
            int n = big ? 14 : 5;
            for (int i = 0; i < n; i++)
                Emit(p, dir * Random.Range(1f, 3f) + RandomDir(big ? 2.5f : 1.2f), Random.Range(0.2f, 0.45f), 0.41f, 0.09f,
                    C32(Color.Lerp(color, Color.white, 0.3f), 1f), C32(color, 0f), EffectBatch.Wisp, EffectBatch.Sparks, 0f, 1.5f);
        }

        public void CastCharge(float x, float z, float progress, Color color)
        {
            if (Random.value > 0.35f + progress * 0.6f) return;
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = 1.3f - progress * 0.5f;
            Vector3 p = new Vector3(x + Mathf.Cos(a) * r, 0.35f + Random.Range(0f, 0.6f), z + Mathf.Sin(a) * r);
            Vector3 v = (new Vector3(x, 0.6f, z) - p) * 2.2f;
            Emit(p, v, 0.45f, 0.39f, 0.09f, C32(Color.Lerp(color, Color.white, 0.4f), 0.9f), C32(color, 0f), EffectBatch.Wisp, EffectBatch.Sparks, 0f, 0f);
        }

        public void WallImpact(float x, float z, bool bounced, Color color)
        {
            Vector3 p = new Vector3(x, 0.5f, z);
            int n = bounced ? 6 : 4;
            for (int i = 0; i < n; i++)
                Emit(p, RandomDir(3f) + Vector3.up * 1.5f, Random.Range(0.12f, 0.3f), 0.32f, 0.06f,
                    C32(new Color(1f, 0.85f, 0.5f), 1f), C32(color, 0f), EffectBatch.Spark, EffectBatch.Sparks, -9f, 1f);
            Emit(p, Vector3.zero, 0.1f, bounced ? 0.7f : 0.5f, 0.2f, C32(Color.Lerp(color, Color.white, 0.5f), 0.8f), C32(color, 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
            if (!bounced)
                Emit(p, Vector3.up * 0.4f, 0.5f, 0.3f, 0.8f, C32(new Color(0.55f, 0.52f, 0.5f), 0.45f), C32(new Color(0.5f, 0.5f, 0.5f), 0f), EffectBatch.Smoke, EffectBatch.Debris, 0f, 0f);
        }

        // Sample without replacement. Also avoid a repeat across two cycles.
        int NextSplatter()
        {
            if (_remaining == 0)
            {
                _remaining = _patterns.Length;
                for (int i=0;i<_remaining;i++) _patterns[i] = i;
                if (_lastPattern >= 0)
                {
                    _patterns[_lastPattern] = _remaining-1;
                    _patterns[_remaining-1] = _lastPattern;
                }
            }
            bool firstAfterRefill = _remaining == _patterns.Length && _lastPattern >= 0;
            int pick = Random.Range(0,firstAfterRefill ? _remaining-1 : _remaining);
            _lastPattern = _patterns[pick];
            _patterns[pick] = _patterns[--_remaining];
            return _lastPattern;
        }

        void StainFloor(Vector3 p, float width, bool death)
        {
            Stain s = new Stain();
            float a = Random.Range(0f, Mathf.PI*2);
            s.P = new Vector3(p.x,.028f,p.z);
            s.Across = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)) * (width*.5f);
            s.Along = new Vector3(-s.Across.z,0,s.Across.x) * Random.Range(.75f,1.04f);
            s.Start = _time;
            s.Life = death ? 36f : Random.Range(4f,7f);
            if (_world.Map.Wading(p.x,p.z)) s.Life = death ? 2f : .65f;
            s.Cell = death ? NextSplatter() : EffectBatch.DeathPatterns + Random.Range(0,EffectBatch.LandingPatterns);
            if (death)
            {
                _deathStains[_deathIndex] = s;
                _deathIndex = (_deathIndex+1)%_deathStains.Length;
            }
            else
            {
                _spots[_spotIndex] = s;
                _spotIndex = (_spotIndex+1)%_spots.Length;
            }
        }

        void DrawStains(EffectBatch batch, Stain[] stains)
        {
            for (int i=0; i<stains.Length; i++)
            {
                Stain s = stains[i];
                float age = _time-s.Start;
                if (age >= s.Life) continue;
                byte shade = (byte)Mathf.Lerp(255,185,age/9);
                byte alpha = (byte)(244*Mathf.Clamp01((1-age/s.Life)*3.2f));
                batch.Stamp(s.P,s.Across,s.Along,s.Cell,new Color32(shade,shade,shade,alpha),EffectBatch.Surface);
            }
        }

        static float BodySize(ClientEntity e)
        {
            if (e.TypeId == EntityTypes.StrayDog) return .78f;
            if (e.Def == null) return 1f;
            float burst = e.Def.SpriteKey == "maggot" ? .91f : 1f;
            return Mathf.Clamp(burst*e.Def.SpriteScale,.7f,1.5f);
        }

        bool Shatter(ClientEntity e, bool death)
        {
            bool cube = e.TypeId == EntityTypes.LostCube;
            if (!cube && e.TypeId != EntityTypes.Wisp && (e.Def == null || e.Def.ArtTemplate != "wisp")) return false;
            Vector3 p = new Vector3(e.X,.48f,e.Z);
            for (int i=0;i<(death?16:4);i++)
                Emit(p,RandomDir(2.1f)+Vector3.up*1.45f,death?.68f:.29f,.32f,.07f,
                    new Color32(220,241,255,255),new Color32(79,111,165,0),cube?EffectBatch.Chip:EffectBatch.Wisp,
                    cube?EffectBatch.Debris:EffectBatch.Sparks,cube?-10:0,.8f);
            return true;
        }

        static readonly Color32 FullTint = new Color32(255,255,255,255), Dark = new Color32(169,141,146,224);

        void Spray(Vector3 p, Vector3 v, float scale)
        {
            Emit(p,v,.96f,.35f*scale,.13f*scale,FullTint,Dark,EffectBatch.Blood,EffectBatch.Debris,-12,.74f);
            // Short-lived satellites break up the jet without laying more ground marks.
            Emit(p,v*1.12f+RandomDir(.94f),.27f,.19f*scale,.06f*scale,FullTint,new Color32(160,86,82,0),
                EffectBatch.Blood,EffectBatch.Debris,-8,.34f);
        }

        public void BreakBody(ClientEntity e,int keep)
        {
            for(int i=keep;i<e.Body.Count;i++)
            {
                Vector3 p=new Vector3(e.X+e.Body.X[i],.24f,e.Z+e.Body.Z[i]);
                StainFloor(p,.56f,false);
                for(int j=0;j<4;j++)
                    Spray(p,RandomDir(1.8f)+Vector3.up*1.6f,.78f);
            }
        }

        public void LarvaTrail(ClientEntity e)
        {
            int n=e.Body.Count;
            if(n==LarvaPose.Links || _time<=e.NextDrip)return;
            Vector3 p=new Vector3(e.X,.24f,e.Z);
            Vector3 dir=-new Vector3(Mathf.Cos(e.Facing),0,Mathf.Sin(e.Facing));
            if(n>0)
            {
                Vector3 tail=new Vector3(e.Body.X[n-1],0,e.Body.Z[n-1]);
                Vector3 prev=n==1 ? Vector3.zero : new Vector3(e.Body.X[n-2],0,e.Body.Z[n-2]);
                p+=tail;
                dir=(tail-prev).normalized;
            }
            e.NextDrip=_time+Random.Range(.28f,.56f);
            Spray(p+dir*.28f,dir*.74f+Vector3.up*.42f,.66f);
        }

        public void EntityHit(ClientEntity e, ClientEntity source, bool heavy, int part=0)
        {
            if (Shatter(e,false)) return;
            float scale = BodySize(e)*(heavy?1.15f:.88f);
            Vector3 p = new Vector3(e.X,.46f*scale,e.Z);
            if(part>0 && e.Body!=null && part<=e.Body.Count) p+=new Vector3(e.Body.X[part-1],-.14f,e.Body.Z[part-1]);
            Vector3 dir = source == null ? Vector3.zero : new Vector3(e.X-source.X,0,e.Z-source.Z).normalized;
            Emit(p,dir*1.5f,.21f,.39f*scale,1.08f*scale,FullTint,new Color32(129,75,68,0),EffectBatch.Mist,EffectBatch.Debris,0,1);
            for (int i=0;i<(heavy?8:5);i++)
                Spray(p,dir*Random.Range(.9f,2.1f)+RandomDir(1.2f)+Vector3.up*1.35f,scale*Random.Range(.68f,1.2f));
        }

        public void Death(ClientEntity e)
        {
            if (Shatter(e,true)) return;
            float scale = BodySize(e);
            Vector3 p = new Vector3(e.X,.46f*scale,e.Z);
            StainFloor(p,Random.Range(2.02f,2.32f)*scale,true);
            float phase = Random.Range(0f,Mathf.PI*2);
            for (int i=0;i<18;i++)
            {
                float angle = phase+i*2.4f;
                Vector3 dir = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Spray(p,dir*Random.Range(1.06f,3.04f)+Vector3.up*Random.Range(.2f,3.6f),scale*Random.Range(.54f,1.3f));
                if (i<3)
                    Emit(p,dir*1.6f+Vector3.up*.5f,.32f,.82f*scale,1.68f*scale,FullTint,new Color32(107,53,55,0),
                        EffectBatch.Mist,EffectBatch.Debris,0,1);
                if (i<6)
                {
                    float size = Random.Range(.24f,.42f)*scale;
                    Emit(p,dir*Random.Range(.65f,2.2f)+Vector3.up*Random.Range(1.5f,3.5f),1f,size,size*.78f,
                        FullTint,Dark,EffectBatch.Muscle+i%3,EffectBatch.Debris,-13,.6f);
                }
            }
        }

        public void LevelUp(float x, float z)
        {
            // Sharp rays break away from the chest at different speeds, leaving gaps between them.
            Color32 gold=new Color32(255,197,111,255), ember=new Color32(170,42,19,0);
            float phase=Random.Range(0f,Mathf.PI*2);
            for(int i=0;i<11;i++)
            {
                float a=phase+i*2.4f+Random.Range(-.15f,.15f);
                Vector3 dir=new Vector3(Mathf.Cos(a),Random.Range(-.12f,.12f),Mathf.Sin(a));
                bool longRay=i%3==0;
                float life=longRay?.38f:Random.Range(.23f,.34f);
                float speed=longRay?14f:Random.Range(8f,13f);
                Emit(new Vector3(x,.57f,z),dir*speed,life,longRay?2.4f:1.54f,.42f,
                    FullTint,ember,4+i%4,EffectBatch.LevelLight,0,2.5f);
            }
            for(int i=0;i<38;i++)
            {
                float a=i*2.4f,r=Random.Range(.09f,.39f);
                Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                bool spray=i%3==0;
                Vector3 at=new Vector3(x,Random.Range(.18f,.77f),z)+dir*r;
                Emit(at,dir*(spray?Random.Range(3.4f,6.4f):r*1.8f)+Vector3.up*Random.Range(1.6f,3.8f),
                    Random.Range(.4f,1.03f),spray?.27f:.18f,.035f,i%2==0?gold:Bone,ember,
                    EffectBatch.Spark,EffectBatch.Sparks,spray?6f:1.8f,1.1f);
            }
        }

        public void DrawPulse(EffectBatch b,ClientEntity owner,float age)
        {
            Vector3 heart=new Vector3(owner.X,.62f,owner.Z)-b.CameraForward*.23f;
            float k=Mathf.Clamp01(age*34)*(1-Mathf.SmoothStep(0,1,age/.64f));
            float flash=Mathf.Clamp01(1-age/.29f);
            b.Halo(heart,3.2f,Fade(new Color32(255,132,44,200),k));
            // Let the outer rays spread as the centre contracts.
            float size=1.22f+.47f*k;
            b.LevelFlare(heart,0,size,size,Fade(FullTint,k));
            float spread=1.65f+age*2.6f;
            b.LevelFlare(heart,1,spread,spread,Fade(FullTint,k*k));
            if(flash<=0) return;
            b.LevelFlare(heart,2,.62f+.45f*flash,1.95f+age*4.9f,Fade(FullTint,flash));
            b.LevelFlare(heart,3,2.56f,.31f,Fade(FullTint,flash));
        }

        public void Splinters(float x, float z, bool felled, bool precise)
        {
            int n = felled ? 23 : precise ? 11 : 6;
            for (int i=0;i<n;i++)
            {
                Vector3 v = RandomDir(felled ? 2.3f : 1.45f) + Vector3.up*Random.Range(.55f,2.4f);
                float size = Random.Range(.065f,.18f);
                Emit(new Vector3(x,.55f,z),v,Random.Range(.33f,.7f),size,size*.42f,
                    new Color32(241,185,115,255),new Color32(116,64,37,32),EffectBatch.Chip,EffectBatch.Debris,-10,.48f);
            }
        }

        public void Puff(float x, float z, Color color)
        {
            for (int i = 0; i < 6; i++)
                Emit(new Vector3(x, 0.3f, z) + RandomDir(0.3f), Vector3.up * 0.6f + RandomDir(0.5f), Random.Range(0.4f, 0.8f), 0.35f, 0.8f,
                    C32(color, 0.5f), C32(color, 0f), EffectBatch.Smoke, EffectBatch.Debris, 0f, 0f);
        }

        // Keep these on the same point-sampled atlas as impact smoke, sparks and debris.
        static readonly Color32 Ash = new Color32(97,81,112,213), Rust = new Color32(226,85,68,241);
        readonly List<EntityActionMsg> _blindFlights = new List<EntityActionMsg>();

        public void Vanish(float x, float z)
        {
            Vector3 p = new Vector3(x,.52f,z);
            for (int i=0; i<19; i++)
            {
                Vector3 offset = RandomDir(.59f);
                offset.y = Random.Range(-.36f,.57f);
                Emit(p+offset, -offset*1.7f+Vector3.up*.57f, Random.Range(.3f,.58f), .62f,.12f,
                    i%3 == 0 ? Ash : Soot, Fade(Soot,0), EffectBatch.Smoke, EffectBatch.Debris,0,.6f);
                if (i%2 == 0) Emit(p,offset*1.9f,.34f,.19f,.04f,new Color32(196,169,213,168),
                    Fade(Ash,0),EffectBatch.Wisp,EffectBatch.Sparks,0,2);
            }
        }

        public void FearWave(float x, float z, float radius)
        {
            Vector3 p = new Vector3(x,.09f,z);
            AddRing(x,z,.039f,.43f,.28f,radius,new Color32(245,165,141,246));
            // A dark scalloped leading edge keeps the outgoing wave legible on rust-red soil.
            for (int j=0; j<36; j++)
            {
                float a=j*(Mathf.PI/18f);
                Vector3 d = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Emit(p+d*.36f,d*radius*2.5f,.46f,.83f,.96f,new Color32(26,14,30,249),
                    Fade(Soot,0),EffectBatch.Smoke,EffectBatch.Debris,0,.83f);
                Emit(p+d*.47f,d*radius*2.45f,.4f,.6f,.27f,new Color32(255,172,137,254),
                    Fade(Rust,0),EffectBatch.Wisp,EffectBatch.Sparks,0,.82f);
            }
            for (int i=0; i<54; i++)
            {
                float angle = (i+Random.value)*Mathf.PI*2/54;
                Vector3 dir = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 v = dir*radius*Random.Range(2.25f,3.15f);
                Emit(p+dir*.25f,v,.33f,.29f,.57f,Soot,Fade(Soot,0),EffectBatch.Smoke,EffectBatch.Debris,0,.6f);
                Emit(p+dir*.42f,v+Vector3.up*Random.value,.32f,.4f,.11f,i%3==0?Bone:Rust,
                    Fade(Rust,0),EffectBatch.Wisp,EffectBatch.Sparks,0,.8f);
            }
        }

        public void BlindVolley(EntityActionMsg m)
        {
            _blindFlights.Add(m);
        }

        // Three grains of burning powder spread in flight and converge on one splash.
        static Vector3 Grain(EntityActionMsg shot, int lane, float t)
        {
            Vector3 p = new Vector3(Mathf.Lerp(shot.FromX,shot.ToX,t), .77f*(1-t)+.1f,
                Mathf.Lerp(shot.FromZ,shot.ToZ,t));
            Vector3 side = new Vector3(shot.ToZ-shot.FromZ,0,shot.FromX-shot.ToX).normalized;
            return p + (side*lane*.49f + Vector3.up*(lane==0 ? .82f : .53f))*(4*t*(1-t));
        }

        void DrawVolleys(EffectBatch b)
        {
            foreach (EntityActionMsg m in _blindFlights)
            {
                float t = Mathf.Clamp01((float)(_world.Now-m.Started)/Balance.BlindFlight);
                HaloRing(b,new Vector3(m.ToX,.044f,m.ToZ),m.Param,Fade(Bone,.6f));
                for (int lane=-1; lane<=1; lane++)
                {
                    Vector3 p = Grain(m,lane,t);
                    for (int i=1; i<6; i++)
                    {
                        float k = 1-i/6f;
                        Vector3 trail = Grain(m,lane,Mathf.Max(0,t-i*.029f));
                        b.Fleck(trail,.24f*k,.71f*i,EffectBatch.Smoke,Fade(Soot,k),EffectBatch.Debris);
                        b.Fleck(trail,.13f*k,.92f*i,EffectBatch.Spark,Fade(Bone,k),EffectBatch.Sparks);
                    }
                    b.Fleck(p,.33f,t*6,EffectBatch.Energy,Bone,EffectBatch.Sparks);
                }
            }
        }

        void BlindImpact(EntityActionMsg m)
        {
            Vector3 p = new Vector3(m.ToX,.18f,m.ToZ);
            AddRing(p.x,p.z,.042f,.22f,.12f,m.Param,Fade(Bone,.72f));
            Emit(p,Vector3.up*.38f,.22f,1.65f,.42f,Bone,Fade(Bone,0),EffectBatch.Flash,EffectBatch.Sparks,0,0);
            for (int i=0; i<35; i++)
            {
                float a = Random.value*2*Mathf.PI;
                Vector3 dir = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 v = dir * m.Param * Random.Range(1.8f,3.65f) + Vector3.up*Random.Range(.3f,2.6f);
                Emit(p,v,.38f,.31f,.05f,Bone,new Color32(160,86,35,0),EffectBatch.Spark,EffectBatch.Sparks,-6,2);
                if (i%3==0) Emit(p+dir*m.Param*.36f,v*.27f,.53f,.36f,.86f,
                    new Color32(138,125,98,167),Fade(Soot,0),EffectBatch.Smoke,EffectBatch.Debris,0,1);
            }
        }

        public void DrawControl(EffectBatch b, ClientEntity e, float now)
        {
            float beat = Mathf.Floor(now*12)/12f + e.Id;
            Vector3 foot = new Vector3(e.X,.1f,e.Z);
            if (e.VanishedUntil > now)
            {
                for (int i=0;i<3;i++)
                {
                    float a = beat*3+i*2.09f;
                    b.Fleck(foot+new Vector3(Mathf.Cos(a)*.28f,.1f,Mathf.Sin(a)*.28f),.25f,a,
                        EffectBatch.Smoke,Fade(Ash,.6f),EffectBatch.Debris);
                }
            }
            float height = e.Def == null ? 1 : e.Def.SpriteScale;
            if (e.Def != null && (e.Def.SpriteKey=="rat" || e.Def.SpriteKey=="maggot")) height *= .59f;
            Vector3 top = foot+Vector3.up*(height*CameraRig.BillboardStretch)-b.CameraForward*.28f;
            if (e.FearedUntil > now)
            {
                for (int i=-1; i<=1; i++)
                {
                    float k = Mathf.Repeat(beat*2+i*.23f,1);
                    Vector3 p = top + b.CameraRight*i*.14f + b.CameraUp*(k*.29f-.12f);
                    b.Fleck(p,.31f,i*.26f,EffectBatch.Smoke,Fade(Soot,1-k),EffectBatch.Debris);
                    b.Fleck(p,.43f,1.57f-i*.3f,EffectBatch.Wisp,Fade(Rust,1-k*k),EffectBatch.Sparks);
                    b.Fleck(p,.19f,1.57f-i*.3f,EffectBatch.Spark,Fade(Bone,1-k),EffectBatch.Sparks);
                }
            }
            if (e.BlindedUntil > now)
            {
                for (int i=-2; i<=2; i++)
                {
                    Vector3 p=top+b.CameraRight*(i*.115f)+b.CameraUp*(.04f*Mathf.Sin(beat*6+i));
                    b.Fleck(p,.26f,beat+i,EffectBatch.Smoke,Soot,EffectBatch.Debris);
                    b.Fleck(p,.23f,beat+i,EffectBatch.Spark,Fade(Bone,.68f+.3f*Mathf.Sin(beat*9+i)),EffectBatch.Sparks);
                }
            }
        }

        /// <summary>Broken halo above a stunned head.</summary>
        public void StunStars(float x, float z, float y)
        {
            if (Random.value > .45f) return;
            float a = _time * 8f;
            for (int k = 0; k < 2; k++)
            {
                float b = a + k * Mathf.PI;
                Vector3 p = new Vector3(x + Mathf.Cos(b) * 0.3f, y, z + Mathf.Sin(b) * 0.3f);
                Emit(p, Vector3.zero, 0.23f, .15f, .046f, Bone, new Color32(155,68,36,0),
                    EffectBatch.Chip, EffectBatch.Debris, 0f, 0f);
            }
        }

        void AddRing(float x, float z, float y, float duration, float r0, float r1, Color32 color)
        {
            Ring r = new Ring();
            r.X = x;
            r.Z = z;
            r.Y = y;
            r.Start = _time;
            r.Duration = duration;
            r.R0 = r0;
            r.R1 = r1;
            r.Color = color;
            _rings.Add(r);
        }

        // ------------------------------------------------------------------ simulation

        public void Update(float dt, float focusX, float focusZ, BuildingInfo interior)
        {
            _time += dt;
            for (int i=_blindFlights.Count-1; i>=0; i--)
            {
                EntityActionMsg m = _blindFlights[i];
                if (_world.Now-m.Started < Balance.BlindFlight) continue;
                _blindFlights.RemoveAt(i);
                BlindImpact(m);
            }
            for (int i = 0; i < _count; i++)
            {
                _p[i].Age += dt;
                if (_p[i].Age >= _p[i].Life)
                {
                    _p[i] = _p[--_count];
                    i--;
                    continue;
                }
                _p[i].V.y += _p[i].Gravity * dt;
                if (_p[i].Drag > 0f) _p[i].V *= Mathf.Max(0f, 1f - _p[i].Drag * dt);
                _p[i].P += _p[i].V * dt;
                if (_p[i].P.y < 0.02f && _p[i].Gravity < 0f)
                {
                    Particle q = _p[i];
                    if (q.Layer == EffectBatch.Debris && q.Cell >= EffectBatch.Blood && q.Cell <= EffectBatch.Flesh)
                    {
                        if (q.Cell != EffectBatch.Blood || (q.Life > .3f && Random.value < .42f))
                            StainFloor(q.P, q.Size0*(q.Cell == EffectBatch.Blood ? 1.24f : 2.14f), false);
                        _p[i--] = _p[--_count];
                        continue;
                    }
                    _p[i].P.y = 0.02f;
                    _p[i].V = new Vector3(_p[i].V.x * 0.4f, 0f, _p[i].V.z * 0.4f);
                }
            }
            for (int i = _arcs.Count - 1; i >= 0; i--)
                if (_time - _arcs[i].Start > _arcs[i].Duration * 1.8f) _arcs.RemoveAt(i);
            for (int i = _rings.Count - 1; i >= 0; i--)
                if (_time - _rings[i].Start > _rings[i].Duration) _rings.RemoveAt(i);

            BuildingFires(dt, focusX, focusZ);
            if (interior != null && interior.OnFire) InteriorFire(dt, interior);
        }

        void BuildingFires(float dt, float fx, float fz)
        {
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                BuildingInfo b = _world.Buildings[i];
                if (!b.OnFire || !_world.FootprintLoaded(b)) continue;
                float cx = b.X + b.W * 0.5f, cz = b.Z + b.H * 0.5f;
                if (Mathf.Abs(cx - fx) > 36f || Mathf.Abs(cz - fz) > 36f) continue;
                float severity = 1f - Mathf.Clamp01(b.Hp / (b.MaxHp * 0.5f));
                float rate = (8f + 40f * severity) * Mathf.Sqrt(b.W * b.H / 30f);
                float acc;
                _fireAcc.TryGetValue(b.Id, out acc);
                acc += rate * dt;
                while (acc >= 1f)
                {
                    acc -= 1f;
                    float x = 0f, z = 0f;
                    for (int tries = 0; tries < 4; tries++)
                    {
                        // A house shaped as an L or a T leaves corners of its rectangle as yard: no flames there.
                        x = b.X + Random.Range(0.2f, b.W - 0.2f);
                        z = b.Z + Random.Range(0.2f, b.H - 0.2f);
                        if (b.FootprintContains(Mathf.FloorToInt(x), Mathf.FloorToInt(z))) break;
                    }
                    float y = BuildingRenderer.RoofHeightAt(_buildingModels, b, x, z);
                    Flame(new Vector3(x, y, z), 1f + severity * 0.6f);
                    if (Random.value < 0.35f)
                        Emit(new Vector3(x, y + 0.4f, z), new Vector3(0.35f, Random.Range(0.6f, 1.1f), 0.15f), Random.Range(1.6f, 2.8f), 0.6f, 1.9f,
                            C32(new Color(0.16f, 0.14f, 0.13f), 0.5f), C32(new Color(0.2f, 0.2f, 0.2f), 0f), EffectBatch.Smoke, EffectBatch.Debris, 0f, 0f);
                }
                _fireAcc[b.Id] = acc;
            }
        }

        void Flame(Vector3 p, float scale)
        {
            Emit(p, new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.9f, 1.6f), Random.Range(-0.2f, 0.2f)), Random.Range(0.45f, 0.9f),
                1.03f * scale, 0.38f * scale, C32(new Color(1f, 0.91f, 0.8f), 0.9f), C32(new Color(0.8f, 0.12f, 0.04f), 0f), EffectBatch.Fire, EffectBatch.Sparks, 0f, 0f);
        }

        void InteriorFire(float dt, BuildingInfo b)
        {
            _interiorFireAcc += 45f * dt;
            while (_interiorFireAcc >= 1f)
            {
                _interiorFireAcc -= 1f;
                // Flames lick along the walls and spring up across the floor.
                float x, z;
                if (Random.value < 0.6f)
                {
                    int side = Random.Range(0, 4);
                    float t = Random.value;
                    x = side < 2 ? b.InX + 1 + t * (b.InW - 2) : (side == 2 ? b.InX + 1.2f : b.InX + b.InW - 1.2f);
                    z = side >= 2 ? b.InZ + 1 + t * (b.InH - 2) : (side == 0 ? b.InZ + 1.2f : b.InZ + b.InH - 1.2f);
                }
                else
                {
                    x = b.InX + 1 + Random.value * (b.InW - 2);
                    z = b.InZ + 1 + Random.value * (b.InH - 2);
                }
                Flame(new Vector3(x, 0.1f, z), 1.1f);
            }
        }

        // ------------------------------------------------------------------ drawing

        public void Draw(EffectBatch batch)
        {
            DrawVolleys(batch);
            DrawStains(batch,_deathStains);
            DrawStains(batch,_spots);
            for (int i = 0; i < _count; i++)
            {
                Particle q = _p[i];
                float t = q.Age / q.Life;
                float size = q.Size0 + (q.Size1 - q.Size0) * t;
                Color32 c = Color32.Lerp(q.C0, q.C1, t);
                if (q.Layer == EffectBatch.LevelLight)
                {
                    // The tip moves with the particle. Never let its tail pass back
                    // through the player while the streak is still growing.
                    Vector3 dir=q.V.normalized;
                    float length=Mathf.Min(size,q.V.magnitude*q.Age*(1+1.25f*q.Age));
                    Vector3 reach=dir*(length*.5f);
                    float halfWidth=Mathf.Min(size*.19f,length*.27f);
                    Vector3 side=Vector3.Cross(batch.CameraForward,dir).normalized*halfWidth;
                    batch.LevelPlate(q.P-reach,q.Cell,reach,side,c);
                    continue;
                }
                if (q.Layer == EffectBatch.Ooze && q.Cell >= 12)
                {
                    batch.Stamp(q.P,Vector3.right*size,Vector3.forward*size,q.Cell,c,EffectBatch.Ooze);
                }
                else if (q.Layer == EffectBatch.Debris || q.Layer == EffectBatch.Sparks || q.Layer == EffectBatch.Ooze)
                {
                    float angle = q.Angle + q.Spin*q.Age;
                    if (q.Cell == EffectBatch.Blood || q.Cell == EffectBatch.Spark || q.Cell == EffectBatch.Wisp)
                        angle = Mathf.Atan2(Vector3.Dot(q.V,batch.CameraUp),Vector3.Dot(q.V,batch.CameraRight));
                    batch.Fleck(q.P,size,angle,q.Cell,c,q.Layer);
                }
                else batch.Billboard(q.P, size, q.Cell, c, q.Layer);
            }

            for (int i = 0; i < _arcs.Count; i++) DrawArc(batch, _arcs[i]);

            for (int i = 0; i < _rings.Count; i++)
            {
                Ring r = _rings[i];
                float t = (_time - r.Start) / r.Duration;
                float rad = r.R0 + (r.R1 - r.R0) * t;
                Vector3 centre = new Vector3(r.X, r.Y, r.Z);
                HaloRing(batch, centre, rad, Fade(r.Color, (1-t)*.87f));
            }
        }

        void DrawArc(EffectBatch batch, Arc a)
        {
            if (a.Owner == null || a.Owner.Dying || a.Owner.Stunned) return;
            float t = (_time - a.Start) / a.Duration;
            float sweep = Mathf.Clamp01(t);
            float fade = t <= 1f ? 1f : Mathf.Clamp01(1f - (t - 1f) / 0.8f);
            if (fade <= 0f) return;
            if (a.Style == MeleeStyle.Bite) { DrawBite(batch, a, t); return; }
            if (a.Style == MeleeStyle.Scratch || a.Style == MeleeStyle.Rake)
            {
                DrawClaws(batch, a, t);
                return;
            }
            if (a.Chop)
            {
                // Keep the horizontal swipe, stop it at contact and lose the trail rapidly.
                sweep = Mathf.Min(.49f,sweep);
                fade = Mathf.Clamp01((.78f-t)*4);
                if (fade <= 0) return;
            }
            // Grow the blade from the hand, keeping the bright rim fine even on a long swing.
            float reach = a.Range * MeleeSim.SwipeVisualFraction;
            float rootRadius = Mathf.Min(.18f, reach * .32f);
            float stretch = Mathf.InverseLerp(.6f, 2.4f, reach);
            float trail = Mathf.Lerp(.61f, .48f, stretch) * Mathf.Sqrt(fade);
            float a0 = MeleeSim.BladeAngle(a.Aim, Mathf.Max(0f, sweep - trail), a.PlayerSwipe && !a.Backhand);
            float a1 = MeleeSim.BladeAngle(a.Aim, sweep, a.PlayerSwipe && !a.Backhand);
            int segments = Mathf.Clamp(Mathf.CeilToInt(reach * 11f), 16, 36);
            Vector3 pivot = new Vector3(a.X, a.PlayerSwipe ? .48f : .32f, a.Z);
            Vector3 inner = pivot, rim = pivot, tip = pivot;
            Color32 tint = Fade(a.Color, fade);
            // The swipe occupies the lower left 256 x 64 pixels of the combat atlas.
            // Stretch the soft part; reserve the outer 16 texels for the cutting edge.
            const float edgeV = .09375f;
            float rootV = Mathf.Lerp(.012f, .034f, stretch);
            // A longer trail carries a little more of the translucent texture back to the hand.
            float fullness = Mathf.Lerp(.18f, .72f, stretch);
            for (int s = 0; s <= segments; s++)
            {
                float k = s / (float)segments;
                float angle = a0 + (a1 - a0) * k;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float radius = reach * (1f - .12f * (1f-k) * (1f-k));
                float width = (radius - rootRadius) * k * Mathf.Lerp(k, 1f, fullness);
                float edge = Mathf.Min(.25f * width, .16f * k);
                Vector3 nextTip = pivot + dir * radius;
                Vector3 nextRim = nextTip - dir * edge;
                Vector3 nextInner = nextTip - dir * width;
                if (s > 0)
                {
                    float u0 = (s-1) * .25f / segments, u1 = k * .25f;
                    batch.Streak(tip,nextTip,.052f,EffectBatch.CellSolid,Fade(Soot,.53f*fade*k),EffectBatch.Alpha);
                    batch.QuadUv(inner,rim,nextRim,nextInner,u0,rootV,u1,edgeV,tint,EffectBatch.Combat);
                    batch.QuadUv(rim,tip,nextTip,nextRim,u0,edgeV,u1,.125f,tint,EffectBatch.Combat);
                }
                inner = nextInner;
                rim = nextRim;
                tip = nextTip;
            }
            if (t <= 1f)
                batch.Billboard(tip, Mathf.Min(.23f, reach * .42f), EffectBatch.CellGlow, Fade(a.Color, .9f), EffectBatch.Additive);
        }

        static void DrawBite(EffectBatch batch, Arc a, float t)
        {
            // The dog opens its mouth on pose 2 and clamps on pose 3. The two
            // halves track the attacker, with the flash centred on the hit disc.
            const float snap = MeleeSim.BiteContact;
            if (t < .24f || t >= 1.12f) return;
            float open = Mathf.Clamp01((t-.24f)/.16f);
            float close = Mathf.Clamp01((t-.40f)/(snap-.40f));
            float gap = open * (1f-close*close);
            float fade = open * Mathf.Clamp01((1.12f-t)/.4f);
            float radius = a.Range * MeleeSim.BiteRadius;
            Vector3 forward = new Vector3(Mathf.Cos(a.Aim),0,Mathf.Sin(a.Aim));
            Vector3 pivot = new Vector3(a.X,.30f,a.Z) + forward * (a.Range-radius);
            Vector3 x = batch.CameraRight * (radius*.9f);
            Vector3 y = batch.CameraUp * radius;
            Color32 color = Fade(new Color32(255,231,200,242),fade);
            for (int sign=-1; sign<=1; sign+=2)
            {
                Vector3 baseLine = pivot + y*(sign*(.14f+.65f*gap));
                Vector3 edge = baseLine + y*(sign*.24f);
                Vector3 tip = baseLine - y*(sign*.30f);
                batch.QuadUv(tip-x,edge-x,edge+x,tip+x,0,0,1,.5f,color,EffectBatch.WildMelee);
            }
            float flash = Mathf.Clamp01(1-Mathf.Abs(t-snap)/.21f);
            batch.Billboard(pivot,radius*1.35f,EffectBatch.CellGlow,Fade(Bone,flash),EffectBatch.Additive);
        }

        static void DrawClaws(EffectBatch batch, Arc a, float t)
        {
            bool down = a.Style == MeleeStyle.Rake;
            bool stab = down && a.Owner.Def != null && a.Owner.Def.Weapon == Items.HeronBill;
            float start = MeleeSim.ScratchStart, end = down ? MeleeSim.RakeContact : MeleeSim.ScratchEnd;
            float progress = Mathf.Clamp01((t-start)/(end-start));
            float fade = Mathf.Clamp01(1-(t-end)/.56f);
            if (progress <= 0 || fade <= 0) return;
            Vector3 pivot = new Vector3(a.X,0,a.Z);
            Vector3 forward = new Vector3(Mathf.Cos(a.Aim),0,Mathf.Sin(a.Aim));
            // Strike over the forward strip. Project claw spacing across the view so
            // the three vertical paths remain separate when seen in profile.
            Vector3 across = batch.CameraRight*(a.Range*MeleeSim.RakeHalfWidth*.79f);
            Color32 tint = Fade(new Color32(255,221,190,250),fade);
            const int segments = 12;
            int spread = stab ? 0 : 1;
            for (int claw=-spread;claw<=spread;claw++)
            {
                Vector3 prev = Vector3.zero, prevSide = Vector3.zero;
                for (int i=0;i<=segments;i++)
                {
                    float u = i/(float)segments;
                    float k = Mathf.Lerp(down ? 0f : Mathf.Max(0,progress-.77f),progress,u);
                    Vector3 pos;
                    if (stab)
                    {
                        float fall = k*k;
                        pos = pivot + forward * (a.Range * (.30f + .47f*k))
                            + Vector3.up * (.83f - .79f*fall);
                    }
                    else if (down)
                    {
                        // Start above the raised paw, hook out slightly and accelerate
                        // down to ground level at the shared contact frame.
                        float fall = k*(.58f+.42f*k);
                        float reach = .61f + .14f*Mathf.Sin(k*Mathf.PI*.8f);
                        pos = pivot + forward*(a.Range*reach) + across*(claw*(.88f+.12f*k))
                            + Vector3.up*(1.53f-1.45f*fall+.04f*(1-Mathf.Abs(claw)));
                    }
                    else
                    {
                        float angle = MeleeSim.ScratchAngle(a.Aim, Mathf.Lerp(start,end,k));
                        Vector3 radial = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        pos = pivot + radial*(a.Range*(.69f+.086f*claw))
                            + Vector3.up*(.58f-.22f*k-.05f*claw);
                    }
                    if (i>0)
                    {
                        Vector3 side = Vector3.Cross(pos-prev,batch.CameraForward).normalized * (stab ? .064f : claw==0?.097f:.079f);
                        if (i==1) prevSide=side;
                        batch.QuadUv(prev-prevSide,prev+prevSide,pos+side,pos-side,
                            (i-1)/(float)segments,.5f,u,1,tint,EffectBatch.WildMelee);
                        prevSide=side;
                    }
                    prev=pos;
                }
                batch.Billboard(prev,.11f,EffectBatch.CellGlow,Fade(Bone,.79f*fade),EffectBatch.Additive);
            }
        }

        static readonly Color32 Soot = new Color32(19, 10, 15, 203);
        static readonly Color32 Bone = new Color32(255, 225, 176, 232);

        // combat.cjs leaves 12% for the outer falloff. The hot seam sits on the server radius.
        static void Stamp(EffectBatch b, Vector3 centre, float radius, float u, float v, Color32 tint)
        {
            Vector3 x = Vector3.right * (radius * 1.12f), z = Vector3.forward * (radius * 1.12f);
            b.QuadUv(centre-x-z, centre-x+z, centre+x+z, centre+x-z, u,v,u+.25f,v+.5f,tint,EffectBatch.Combat);
        }

        static void HaloRing(EffectBatch b, Vector3 centre, float radius, Color32 tint)
        {
            if (radius > .01f) Stamp(b, centre, radius, .25f, 0, tint);
        }

        static void Brand(EffectBatch b, Vector3 centre, byte action, float outer, float progress)
        {
            float inner = action == EntityActionType.Pulse ? EntityActionMsg.SafeRadius : 0;
            // Each cell has its own rim detail. Throw uses the first cell.
            float u = action == EntityActionType.Spit ? .75f :
                action == EntityActionType.Volley || action == EntityActionType.Shove ? .5f :
                action == EntityActionType.Pulse ? .25f : 0;
            Stamp(b, centre, outer, u, action == EntityActionType.Shove ? 0 : .5f,
                new Color32(255,255,255,(byte)(236+19*progress)));
            // The moving light meets the fixed rim at impact. Keep the safe island clear.
            HaloRing(b,centre,Mathf.Lerp(inner,outer,progress),
                new Color32(255,66,71,(byte)(173+82*progress*progress)));
        }

        void SpitImpact(float x, float z)
        {
            float radius = Balance.SpitRadius;
            Vector3 p = new Vector3(x, .035f, z);
            Emit(p, Vector3.zero, .80f, radius, radius, FullTint, new Color32(84,98,55,0),
                Random.Range(12,16), EffectBatch.Ooze, 0, 0);
            // Aim each fleck at a point inside the damage circle. Low arcs
            // reach the outer rim, with heavier globs landing near the centre.
            float start = Random.Range(0f,Mathf.PI*2);
            for (int i = 0; i < 10; i++)
            {
                float angle = start + i * 2.4f + Random.Range(-.45f,.45f);
                float flight = Random.Range(.19f,.32f);
                float reach = radius * Random.Range(.48f,1f);
                Vector3 velocity = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(reach/flight);
                velocity.y = 6f*flight;
                Emit(p,velocity,flight,Random.Range(.085f,.155f),.048f,FullTint,new Color32(114,130,55,96),4+i%4,EffectBatch.Ooze,-12,0);
            }
        }

        static Vector3 SpitPoint(Vector3 mouth, Vector3 target, float f, float lift)
        {
            Vector3 p = Vector3.Lerp(mouth,target,f);
            p.y += lift*f*(1-f);
            return p;
        }

        // The charged mouth and the airborne shot share one wet core and halo.
        // Keep the outer light and wake while letting the shaded centre show.
        static void Bile(EffectBatch b, LightField light, Vector3 p, Vector3 dir, float size, float age, int phase)
        {
            Color32 glow = new Color32(83,142,32,184);
            b.Fleck(p,size*.94f,0,phase,new Color32(208,222,165,230),EffectBatch.Ooze);
            b.EnergyShot(p,dir,size,age,glow,new Color32(124,178,72,110),false);
            light.AddLight(p.x,p.z,1.8f,glow,.26f*Mathf.Clamp01(size/.34f));
        }

        // Same fixed target and impact time as the server volley. The only
        // in-flight motion is this arc, so passing under it never causes a hit.
        static void SpitArc(EffectBatch b, LightField light, ClientEntity e, Vector3 from, Vector3 to, float elapsed, int mark)
        {
            float f = Mathf.Clamp01((elapsed - Balance.SpitWindup) / Balance.SpitFlight);
            Vector3 mouth = from + Vector3.up*.7f;
            if(e.TypeId==EntityTypes.WashedLarvae)
            {
                float angle=MathUtil.DequantizeAngle(e.Warning.Angle);
                mouth=from+new Vector3(Mathf.Cos(angle)*.52f,.35f,Mathf.Sin(angle)*.52f)*e.Def.SpriteScale;
                if(elapsed<Balance.SpitWindup && mark==0)
                    Bile(b,light,mouth-b.CameraForward*.24f,Vector3.zero,.24f*Mathf.Clamp01(elapsed/Balance.SpitWindup),0,2);
            }
            else if (e.Def != null && e.Def.SpriteKey == "maggot")
            {
                float side = Vector3.Dot((to-from).normalized,b.CameraRight) < -.05f ? -1 : 1;
                if (elapsed < Balance.SpitWindup)
                {
                    int frame = CreatureMotion.SpitFrame(elapsed);
                    if (frame==0) return;
                    // Recessed mouth centres in native pixels, measured from the bottom pivot.
                    float x = frame==1 ? 21.3f : frame==2 ? 19.9f : 20.5f;
                    float y = frame==1 ? 16.3f : frame==2 ? 16.8f : 18.6f;
                    Vector3 lip = new Vector3(e.X,0,e.Z) + (b.CameraRight*(side*x) +
                        Vector3.up*(CameraRig.BillboardStretch*y))*(e.Def.SpriteScale/64f);
                    Bile(b,light,lip-b.CameraForward*.16f,Vector3.zero,frame*.072f*e.Def.SpriteScale,0,frame);
                    return;
                }
                mouth = from + (b.CameraRight*(side*.455f) + Vector3.up*.364f)*e.Def.SpriteScale;
            }
            if (elapsed < Balance.SpitWindup) return;
            // Low toss. The peak rises 0.48–0.80 tiles above the direct line.
            float lift = Mathf.Lerp(1.92f,3.2f,Mathf.InverseLerp(1.65f,Balance.SpitRange,(to-from).magnitude));
            Vector3 p = SpitPoint(mouth,to,f,lift);
            b.Ground(p.x,p.z,.036f,.32f,.25f,0,EffectBatch.CellGlow,new Color32(8,5,3,180),EffectBatch.Alpha);

            // Keep the thread short at long range. Detached drops retain
            // some momentum and fall away from the flight path under gravity.
            int phase = (int)(f*12)%4;
            float lag = Mathf.Min(.18f,.82f/(to-mouth).magnitude);
            Vector3 tail = SpitPoint(mouth,to,Mathf.Max(0,f-lag),lift);
            Vector3 along = p-tail;
            Vector3 across = Vector3.Cross(along,b.CameraForward);
            if (across.sqrMagnitude > .001f)
                b.Stamp((tail+p)*.5f,along*.5f,across.normalized*.155f,8+phase,FullTint,EffectBatch.Ooze);
            // Sample a deterministic emission schedule so FPS never changes density.
            for (int i=1;i<13;i++)
            {
                float birth = i*.075f;
                float age = (f-birth)*Balance.SpitFlight;
                if (age<=0 || age>.23f) continue;
                Vector3 velocity = (to-mouth+Vector3.up*(lift*(1-2*birth)))/Balance.SpitFlight;
                Vector3 drop = SpitPoint(mouth,to,birth,lift) + velocity*(age*.36f);
                drop += b.CameraRight*(Mathf.Sin(i*7.2f)*age) - Vector3.up*(age*(.65f+age*10f));
                float life = 1-age/.23f;
                b.Fleck(drop,(i%3==0 ? .19f : .13f)*Mathf.Sqrt(life),i,4+i%4,Fade(FullTint,Mathf.Sqrt(life)),EffectBatch.Ooze);
            }
            float ageSeconds = f*Balance.SpitFlight;
            float size = .34f*(1+.08f*Mathf.Sin(ageSeconds*30));
            // The release sprite is an upright cutout. Bias only the first
            // instant toward the camera until the shot clears the lip.
            Vector3 visible = p-b.CameraForward*(.23f*Mathf.Clamp01(1f-f*6f));
            Bile(b,light,visible,along.normalized,size,ageSeconds,phase);
        }

        // One rectangle for a rake, or a fan with exact angles from the sweep test.
        // Each tile has 12 percent bleed outside the authored edges.
        static void MeleeField(EffectBatch b, Vector3 p, float aim, MeleeStyle style, float range, float progress, bool moving, Color32 tint)
        {
            bool strip = style == MeleeStyle.Rake;
            float u = moving || strip ? .5f : 0, v = moving ? 0 : .5f;
            float far = range * 1.12f * (moving ? progress : 1);
            float near = strip ? -far * (.12f/1.12f) : 0;
            if (strip)
            {
                Vector3 dir = new Vector3(Mathf.Cos(aim),0,Mathf.Sin(aim));
                Vector3 edge = new Vector3(-dir.z,0,dir.x)*(range*MeleeSim.RakeHalfWidth*1.12f);
                b.QuadUv(p+dir*near-edge,p+dir*far-edge,p+dir*far+edge,p+dir*near+edge,
                    u,v,u+.5f,v+.5f,tint,EffectBatch.MeleeTell);
                return;
            }
            float arc = style == MeleeStyle.Bite ? 1.21f :
                (MeleeSim.AttackAngle(style,aim,0,false)-aim)*1.12f;
            const int slices=24;
            Vector3 last = Vector3.zero;
            for(int i=0;i<=slices;i++)
            {
                float angle = aim-arc+2*arc*i/slices;
                Vector3 next = p + new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*far;
                if(i>0)b.QuadUv(p,last,next,p,u+.5f*(i-1)/slices,v+.5f*.12f/1.24f,u+.5f*i/slices,v+.5f,tint,EffectBatch.MeleeTell);
                last=next;
            }
        }

        void DrawMeleeWarning(EffectBatch b, ClientEntity e, EntityActionMsg m, float now, bool danger)
        {
            ItemDef w = e.Def == null ? null : Items.Get(e.Def.Weapon);
            if (w == null || e.Stunned || now-e.WarningStart > m.Param+.6f)
            {
                e.Warning = e.MeleeMark = null;
                return;
            }
            float contact = w.Style == MeleeStyle.Bite ? MeleeSim.BiteContact :
                w.Style == MeleeStyle.Rake ? MeleeSim.RakeContact :
                w.Style == MeleeStyle.Scratch ? MeleeSim.ScratchStart : 0;
            float extra = MeleeSim.SwingDuration(e.Cooldown)*contact;
            float elapsed = now-e.WarningStart;
            if (e.MeleeMark != null)
            {
                if (now-e.SwingAt >= extra) { e.MeleeMark=null; return; }
                elapsed = m.Param+(float)(now-e.SwingAt);
            }
            if (!danger) return;
            float progress = Mathf.Clamp01(elapsed/(m.Param+extra));
            float aim = MathUtil.DequantizeAngle(m.Angle);
            Vector3 p = new Vector3(m.ToX,.061f,m.ToZ);
            Vector3 dir = new Vector3(Mathf.Cos(aim),0,Mathf.Sin(aim));
            Color32 tint=new Color32(255,255,255,(byte)(222+33*progress));
            float closing=1f-.90f*progress*progress;
            Color32 gleam=new Color32(255,255,255,(byte)(133+112*progress));
            if (w.Style == MeleeStyle.Bite)
            {
                float radius = w.Range * MeleeSim.BiteRadius;
                Vector3 jaw=p+dir*(w.Range-radius), along=dir*(radius*1.12f);
                Vector3 side=new Vector3(-along.z,0,along.x);
                b.QuadUv(jaw-along-side,jaw-along+side,jaw+along+side,jaw+along-side,
                    0,0,.5f,.5f,tint,EffectBatch.MeleeTell);
                MeleeField(b,jaw,aim+Mathf.PI*.5f,w.Style,radius,closing,true,gleam);
                MeleeField(b,jaw,aim-Mathf.PI*.5f,w.Style,radius,closing,true,gleam);
            }
            else
            {
                MeleeField(b,p,aim,w.Style,w.Range,1,false,tint);
                MeleeField(b,p,aim,w.Style,w.Range,closing,true,gleam);
            }
            // Foot contact matters at the edge, especially for a small bite disc.
            ClientEntity me = _world.Find(_world.MyId);
            if (me!=null && MeleeSim.Hits(w.Style,p.x,p.z,w.Range,
                MeleeSim.AttackAngle(w.Style,aim,0,false),MeleeSim.AttackAngle(w.Style,aim,1,false),me.X,me.Z,Balance.PlayerRadius))
                HaloRing(b,new Vector3(me.X,.065f,me.Z),Balance.PlayerRadius,new Color32(255,155,100,(byte)(170+85*progress)));
        }

        public void DrawWarning(EffectBatch b, LightField light, ClientEntity e, float now)
        {
            EntityActionMsg m=e.Warning ?? e.MeleeMark;
            if (m.Action==EntityActionType.MeleeWindup)
            {
                DrawMeleeWarning(b,e,m,now,Factions.CanDamage(e.Faction,_world.MyFaction));
                return;
            }
            float t=Mathf.Clamp01((now-e.WarningStart)/m.Param);
            bool danger = Factions.CanDamage(e.Faction, _world.MyFaction);
            Vector3 from=new Vector3(m.FromX,.058f,m.FromZ), to=new Vector3(m.ToX,.058f,m.ToZ);
            if (t>=1)
            {
                e.Warning=null;
                if (m.Action==EntityActionType.Spit)
                {
                    for(int mark=0;mark<m.Marks;mark++)
                    {
                        float px,pz; m.Centre(mark,out px,out pz);
                        SpitImpact(px,pz);
                    }
                    return;
                }
                if (m.Action==EntityActionType.Lunge) { e.SwingAt=now; return; }
                for(int i=0;i<m.Marks;i++)
                {
                    float x,z; m.Centre(i,out x,out z);
                    WallImpact(x,z,false,new Color(.91f,.39f,.16f));
                    AddRing(x,z,.08f,.23f,m.Action==EntityActionType.Pulse?EntityActionMsg.SafeRadius:.08f,m.Radius,Bone);
                    for(int k=0;k<9;k++)
                        Emit(new Vector3(x,.1f,z),RandomDir(3)+Vector3.up*1.7f,.38f,.23f,.05f,Soot,new Color32(64,28,20,0),EffectBatch.Chip, EffectBatch.Debris,-10,1);
                }
                return;
            }
            if (m.Action==EntityActionType.Lunge)
            {
                if (!danger) return;
                Vector3 path=to-from, dir=path.normalized;
                Vector3 side=new Vector3(-dir.z,0,dir.x)*(e.Radius*1.12f);
                // Keep the swept lane at full width up to the final centre. The tip sits
                // inside the last body radius and has the same length for short and long charges.
                Vector3 rear=from-path*(.02f/.855f), point=dir*(e.Radius*.93f);
                Vector3 end=to+point*(.125f/.105f);
                Color32 tint=new Color32(255,255,255,(byte)(236+19*t));
                const float seam=.21875f;
                b.QuadUv(rear-side,rear+side,to+side,to-side,0,.25f,seam,.5f,tint,EffectBatch.Combat);
                b.QuadUv(to-side,to+side,end+side,end-side,seam,.25f,.25f,.5f,tint,EffectBatch.Combat);
                Vector3 head=from+path*t;
                Vector3 tip=head+point*Mathf.Clamp01(t*5);
                Color32 lead = new Color32(255,118,134,255);
                b.Tracer(head-side/1.12f,tip,(side-dir*e.Radius)*.12f,lead);
                b.Tracer(head+side/1.12f,tip,(side+dir*e.Radius)*.12f,lead);
                for(int i=-1;i<=1;i+=2)
                {
                    Vector3 offset=side*(i/1.12f);
                    b.Tracer(Vector3.Lerp(from,head,.36f)+offset,head+offset,side*.21f,lead);
                }
                return;
            }
            for(int i=0;i<m.Marks;i++)
            {
                float x,z; m.Centre(i,out x,out z);
                Vector3 aim=new Vector3(x,.058f,z);
                if (danger) Brand(b,aim,m.Action,m.Radius,t);
                if (m.Action==EntityActionType.Spit)
                {
                    SpitArc(b,light,e,from,aim,now-e.WarningStart,i);
                    continue;
                }
                if (m.Action!=EntityActionType.Throw && m.Action!=EntityActionType.Volley) continue;
                float f=Mathf.Clamp01((t-.43f)/.57f);
                Vector3 p=Vector3.Lerp(from,aim,f);
                b.Ground(p.x,p.z,.05f,.15f,.15f,0,EffectBatch.CellGlow,Soot,EffectBatch.Alpha);
                p.y+=.78f*(1-f)+5.4f*f*(1-f);
                // Tumbling scrap, wrapped iron band, ember and a short trail of ash.
                float a = f*8f+i*2;
                Vector3 axis = new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*.095f;
                b.Streak(p-axis,p+axis,.145f,EffectBatch.CellSolid,Soot,EffectBatch.Alpha);
                b.Streak(p-axis*.75f,p+axis*.72f,.09f,EffectBatch.CellSolid,new Color32(132,71,41,255),EffectBatch.Alpha);
                b.Streak(p-axis*.15f,p+axis*.15f,.128f,EffectBatch.CellSolid,new Color32(198,166,120,255),EffectBatch.Alpha);
                Vector3 spark = p+axis*1.18f;
                b.Billboard(spark,.25f,EffectBatch.CellGlow,new Color32(255,97,21,210),EffectBatch.Additive);
                b.Fleck(spark,.18f,a,EffectBatch.Flash,Bone,EffectBatch.Sparks);
                if (f>0) for(int k=1;k<=4;k++)
                {
                    float trail = Mathf.Max(0,f-k*.035f);
                    Vector3 ash=Vector3.Lerp(from,aim,trail);
                    ash.y+=.78f*(1-trail)+5.4f*trail*(1-trail)+.018f*k;
                    b.Fleck(ash,.19f+.04f*k,k,EffectBatch.Smoke,Fade(Soot,1-k*.17f),EffectBatch.Debris);
                }
            }
        }

        // The grub is a long mirrored billboard. Keep the broad contact patch
        // parallel to its belly as the camera turns, with a soft penumbra.
        public void CreatureShadow(EffectBatch batch, ClientEntity e, float opacity)
        {
            float s = e.Def.SpriteScale * (e.Def.SpriteKey == "rat" ? .79f : 1f);
            float angle = Mathf.Atan2(batch.CameraRight.z,batch.CameraRight.x);
            batch.Ground(e.X,e.Z,.022f,s*1.11f,s*.59f,angle,EffectBatch.CellGlow,
                new Color32(7,3,5,(byte)(178*opacity)),EffectBatch.Alpha);
            batch.Ground(e.X,e.Z,.024f,s*.80f,s*.33f,angle,EffectBatch.CellGlow,
                new Color32(4,1,3,(byte)(220*opacity)),EffectBatch.Alpha);
        }

        public void Shadow(EffectBatch batch, float x, float z, float radius, float opacity=1f)
        {
            float s = Mathf.Max(0.2f, radius * 1.35f);
            batch.Ground(x, z, 0.02f, s, s * 0.8f, 0f, EffectBatch.CellGlow, new Color32(0, 0, 0, (byte)(110 * opacity)), EffectBatch.Alpha);
        }

        /// <summary>The ring of ripples round a walker wading in water (in place of its shadow), slowly breathing.</summary>
        public void Ripple(EffectBatch batch, float x, float z, float radius, float time)
        {
            float r = Mathf.Max(0.22f, radius * 1.15f) * (1f + 0.06f * Mathf.Sin(time * 3.1f));
            batch.Stamp(new Vector3(x,.03f,z), Vector3.right*r*1.26f, Vector3.forward*r, EffectBatch.Wake,
                new Color32(213,231,240,155),EffectBatch.Debris);
        }

        public void GroundRing(EffectBatch batch, float x, float z, float radius, Color color, float alpha)
        {
            HaloRing(batch, new Vector3(x,.04f,z), radius, C32(color,alpha));
        }

        public void LightGlows(EffectBatch batch, List<LightSource> lights, float darkness, float fx, float fz)
        {
            float strength = 0.2f + 0.6f * darkness;
            for (int i = 0; i < lights.Count; i++)
            {
                LightSource l = lights[i];
                if (l.Height <= 0f || l.NoGlow) continue;
                if (Mathf.Abs(l.X - fx) > 30f || Mathf.Abs(l.Z - fz) > 30f) continue;
                float f = 1f + Mathf.Sin(_time * 12f + l.Seed) * l.Flicker * 1.5f;
                Color32 c = C32(l.Color, strength * 0.55f * f);
                batch.Billboard(new Vector3(l.X, l.Height, l.Z), l.Height > 1f ? 1.3f : 1f, EffectBatch.CellGlow, c, EffectBatch.Additive);
            }
        }

        /// <summary>
        /// Inside a burning building the blank area around the room is replaced with fire (the design calls
        /// for this explicitly). Drawn unmasked so it shows where the world is otherwise blanked.
        /// </summary>
        public void BurningSurroundings(EffectBatch batch, BuildingInfo b, float fx, float fz)
        {
            const int Radius = 24;
            int x0 = Mathf.FloorToInt(fx) - Radius, x1 = Mathf.FloorToInt(fx) + Radius;
            int z0 = Mathf.FloorToInt(fz) - Radius, z1 = Mathf.FloorToInt(fz) + Radius;
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (x >= b.InX && x < b.InX + b.InW && z >= b.InZ && z < b.InZ + b.InH) continue;
                    float h = MathUtil.Hash01(13u, x, z);
                    float phase = Mathf.Repeat(_time * (0.7f + h * 0.6f) + h * 7f, 1f);
                    float rise = phase * 1.6f;
                    float alpha = Mathf.Sin(phase * Mathf.PI) * 0.55f;
                    Color col = Color.Lerp(new Color(1f, 0.7f, 0.25f), new Color(0.9f, 0.18f, 0.05f), phase);
                    float s = 1.4f + h * 0.8f;
                    batch.Fleck(new Vector3(x + 0.5f, 0.2f + rise, z + 0.5f), s * (1.48f - phase * .7f), .16f*Mathf.Sin(phase*6), EffectBatch.Fire, C32(col, alpha), EffectBatch.Inferno);
                    if (((x + z) & 1) == 0)
                        batch.Ground(x + 0.5f, z + 0.5f, 0f, 0.8f, 0.8f, 0f, EffectBatch.CellGlow, C32(new Color(0.7f, 0.12f, 0.03f), 0.35f), EffectBatch.Unmasked);
                }
            }
        }

        public void Clear()
        {
            _count = 0;
            System.Array.Clear(_deathStains,0,_deathStains.Length);
            System.Array.Clear(_spots,0,_spots.Length);
            _arcs.Clear();
            _blindFlights.Clear();
            _rings.Clear();
        }
    }
}
