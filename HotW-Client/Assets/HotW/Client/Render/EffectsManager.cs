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
            public float Gravity, Drag;
        }

        sealed class Arc
        {
            public float X, Z, Aim, Range, Start, Duration;
            public Color32 Color;
            public bool Dash;
        }

        sealed class Ring
        {
            public float X, Z, Y, Start, Duration, R0, R1;
            public Color32 Color;
            public int Layer;
        }

        const int MaxParticles = 3000;

        readonly ClientWorld _world;
        readonly Particle[] _p = new Particle[MaxParticles];
        int _count;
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
            _p[_count++] = q;
        }

        static Vector3 RandomDir(float spread)
        {
            return new Vector3(Random.Range(-spread, spread), Random.Range(-spread, spread), Random.Range(-spread, spread));
        }

        // ------------------------------------------------------------------ spawners

        public void MeleeSwing(float x, float z, float aim, float range, float cooldown, Color color, bool dash)
        {
            Arc a = new Arc();
            a.X = x;
            a.Z = z;
            a.Aim = aim;
            a.Range = Mathf.Max(0.6f, range);
            a.Start = _time;
            a.Duration = MeleeSim.SwingDuration(cooldown);
            a.Color = C32(Color.Lerp(color, Color.white, 0.55f), 0.85f);
            a.Dash = dash;
            _arcs.Add(a);
        }

        public void DashTrail(float x, float z, Color color)
        {
            Emit(new Vector3(x, 0.5f, z), Vector3.zero, 0.22f, 0.9f, 0.5f, C32(Color.Lerp(color, Color.white, 0.5f), 0.45f),
                C32(color, 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
        }

        public void MuzzleFlash(float x, float z, float angle, Color color)
        {
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 p = new Vector3(x, 0.55f, z) + dir * 0.45f;
            Emit(p, Vector3.zero, 0.07f, 0.9f, 0.5f, C32(new Color(1f, 0.9f, 0.55f), 1f), C32(new Color(1f, 0.6f, 0.2f), 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
            for (int i = 0; i < 4; i++)
                Emit(p, dir * Random.Range(3f, 6f) + RandomDir(1.5f), Random.Range(0.06f, 0.14f), 0.12f, 0.05f,
                    C32(new Color(1f, 0.85f, 0.4f), 1f), C32(color, 0f), EffectBatch.CellDot, EffectBatch.Additive, 0f, 2f);
        }

        public void OrbFlash(float x, float z, float angle, Color color, bool big)
        {
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 p = new Vector3(x, 0.55f, z) + dir * 0.4f;
            float s = big ? 1.8f : 0.8f;
            Emit(p, Vector3.zero, big ? 0.25f : 0.12f, s, s * 0.4f, C32(Color.Lerp(color, Color.white, 0.4f), 0.9f), C32(color, 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
            int n = big ? 14 : 5;
            for (int i = 0; i < n; i++)
                Emit(p, dir * Random.Range(1f, 3f) + RandomDir(big ? 2.5f : 1.2f), Random.Range(0.2f, 0.45f), 0.18f, 0.04f,
                    C32(Color.Lerp(color, Color.white, 0.3f), 1f), C32(color, 0f), EffectBatch.CellDot, EffectBatch.Additive, 0f, 1.5f);
        }

        public void CastCharge(float x, float z, float progress, Color color)
        {
            if (Random.value > 0.35f + progress * 0.6f) return;
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = 1.3f - progress * 0.5f;
            Vector3 p = new Vector3(x + Mathf.Cos(a) * r, 0.35f + Random.Range(0f, 0.6f), z + Mathf.Sin(a) * r);
            Vector3 v = (new Vector3(x, 0.6f, z) - p) * 2.2f;
            Emit(p, v, 0.45f, 0.16f, 0.06f, C32(Color.Lerp(color, Color.white, 0.4f), 0.9f), C32(color, 0f), EffectBatch.CellDot, EffectBatch.Additive, 0f, 0f);
        }

        public void WallImpact(float x, float z, bool bounced, Color color)
        {
            Vector3 p = new Vector3(x, 0.5f, z);
            int n = bounced ? 6 : 4;
            for (int i = 0; i < n; i++)
                Emit(p, RandomDir(3f) + Vector3.up * 1.5f, Random.Range(0.12f, 0.3f), 0.12f, 0.03f,
                    C32(new Color(1f, 0.85f, 0.5f), 1f), C32(color, 0f), EffectBatch.CellDot, EffectBatch.Additive, -9f, 1f);
            Emit(p, Vector3.zero, 0.1f, bounced ? 0.7f : 0.5f, 0.2f, C32(Color.Lerp(color, Color.white, 0.5f), 0.8f), C32(color, 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
            if (!bounced)
                Emit(p, Vector3.up * 0.4f, 0.5f, 0.3f, 0.8f, C32(new Color(0.55f, 0.52f, 0.5f), 0.45f), C32(new Color(0.5f, 0.5f, 0.5f), 0f), EffectBatch.CellGlow, EffectBatch.Alpha, 0f, 0f);
        }

        public void EntityHit(float x, float z, Color color, bool heavy)
        {
            Vector3 p = new Vector3(x, 0.55f, z);
            int n = heavy ? 10 : 5;
            for (int i = 0; i < n; i++)
                Emit(p, RandomDir(2.5f) + Vector3.up * 1.2f, Random.Range(0.2f, 0.4f), 0.16f, 0.05f,
                    C32(color, 0.95f), C32(color, 0f), EffectBatch.CellDot, EffectBatch.Alpha, -8f, 0.5f);
        }

        public void Death(float x, float z, Color color)
        {
            Vector3 p = new Vector3(x, 0.45f, z);
            for (int i = 0; i < 16; i++)
                Emit(p, RandomDir(2.2f) + Vector3.up * 1.6f, Random.Range(0.35f, 0.7f), 0.25f, 0.06f,
                    C32(color, 0.95f), C32(color, 0f), EffectBatch.CellDot, EffectBatch.Alpha, -6f, 0.8f);
            for (int i = 0; i < 4; i++)
                Emit(p + RandomDir(0.3f), Vector3.up * 0.5f + RandomDir(0.3f), Random.Range(0.6f, 1f), 0.5f, 1.2f,
                    C32(new Color(0.3f, 0.28f, 0.28f), 0.5f), C32(new Color(0.3f, 0.3f, 0.3f), 0f), EffectBatch.CellGlow, EffectBatch.Alpha, 0f, 0f);
        }

        public void LevelUp(float x, float z)
        {
            Color gold = new Color(1f, 0.85f, 0.35f);
            AddRing(x, z, 0.05f, 0.9f, 0.3f, 2.6f, C32(gold, 0.9f), EffectBatch.Additive);
            AddRing(x, z, 0.05f, 1.2f, 0.2f, 1.6f, C32(gold, 0.6f), EffectBatch.Additive);
            for (int i = 0; i < 26; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(0.2f, 0.7f);
                Emit(new Vector3(x + Mathf.Cos(a) * r, Random.Range(0.1f, 0.4f), z + Mathf.Sin(a) * r), Vector3.up * Random.Range(1.2f, 2.6f),
                    Random.Range(0.6f, 1.2f), 0.18f, 0.06f, C32(gold, 1f), C32(gold, 0f), EffectBatch.CellDot, EffectBatch.Additive, 0f, 0.5f);
            }
        }

        public void Puff(float x, float z, Color color)
        {
            for (int i = 0; i < 6; i++)
                Emit(new Vector3(x, 0.3f, z) + RandomDir(0.3f), Vector3.up * 0.6f + RandomDir(0.5f), Random.Range(0.4f, 0.8f), 0.35f, 0.8f,
                    C32(color, 0.5f), C32(color, 0f), EffectBatch.CellGlow, EffectBatch.Alpha, 0f, 0f);
        }

        /// <summary>Chain ability: a wave of healing rolling out from the caster.</summary>
        public void HealBurst(float x, float z, float radius)
        {
            Color green = new Color(0.45f, 1f, 0.55f);
            AddRing(x, z, 0.05f, 0.7f, 0.3f, radius, C32(green, 0.85f), EffectBatch.Additive);
            AddRing(x, z, 0.05f, 1.0f, 0.2f, radius * 0.6f, C32(green, 0.5f), EffectBatch.Additive);
            for (int i = 0; i < 30; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(0.3f, radius);
                Emit(new Vector3(x + Mathf.Cos(a) * r, Random.Range(0.05f, 0.3f), z + Mathf.Sin(a) * r), Vector3.up * Random.Range(0.8f, 1.8f),
                    Random.Range(0.5f, 1f), 0.16f, 0.05f, C32(green, 1f), C32(green, 0f), EffectBatch.CellDot, EffectBatch.Additive, 0f, 0.5f);
            }
        }

        /// <summary>Chain ability: an explosion at the target point.</summary>
        public void Blast(float x, float z, float radius)
        {
            Color hot = new Color(1f, 0.55f, 0.25f), core = new Color(1f, 0.9f, 0.6f);
            AddRing(x, z, 0.05f, 0.35f, 0.2f, radius, C32(hot, 1f), EffectBatch.Additive);
            Vector3 p = new Vector3(x, 0.5f, z);
            Emit(p, Vector3.zero, 0.25f, radius * 1.6f, radius * 0.6f, C32(core, 1f), C32(hot, 0f), EffectBatch.CellGlow, EffectBatch.Additive, 0f, 0f);
            for (int i = 0; i < 34; i++)
                Emit(p, RandomDir(5f) + Vector3.up * 2f, Random.Range(0.25f, 0.6f), 0.22f, 0.05f,
                    C32(core, 1f), C32(hot, 0f), EffectBatch.CellDot, EffectBatch.Additive, -6f, 1.2f);
            for (int i = 0; i < 6; i++)
                Emit(p + RandomDir(radius * 0.4f), Vector3.up * 0.6f, Random.Range(0.6f, 1.1f), 0.6f, 1.6f,
                    C32(new Color(0.3f, 0.27f, 0.25f), 0.55f), C32(new Color(0.3f, 0.3f, 0.3f), 0f), EffectBatch.CellGlow, EffectBatch.Alpha, 0f, 0f);
        }

        /// <summary>Chain ability: haste for everyone friendly nearby.</summary>
        public void Haste(float x, float z, float radius)
        {
            Color cyan = new Color(0.5f, 0.9f, 1f);
            AddRing(x, z, 0.05f, 0.5f, 0.3f, radius, C32(cyan, 0.9f), EffectBatch.Additive);
            for (int i = 0; i < 20; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(new Vector3(x, 0.4f, z) + dir * 0.4f, dir * Random.Range(5f, 9f), Random.Range(0.2f, 0.4f), 0.14f, 0.04f,
                    C32(cyan, 1f), C32(cyan, 0f), EffectBatch.CellDot, EffectBatch.Additive, 0f, 3f);
            }
        }

        /// <summary>Little stars circling above a stunned head (call every frame while stunned).</summary>
        public void StunStars(float x, float z, float y)
        {
            if (Random.value > 0.35f) return;
            float a = _time * 7f + Random.Range(0f, 0.4f);
            for (int k = 0; k < 2; k++)
            {
                float b = a + k * Mathf.PI;
                Vector3 p = new Vector3(x + Mathf.Cos(b) * 0.3f, y, z + Mathf.Sin(b) * 0.3f);
                Emit(p, Vector3.zero, 0.25f, 0.16f, 0.08f, C32(new Color(1f, 0.95f, 0.5f), 1f), C32(new Color(1f, 0.8f, 0.3f), 0f),
                    EffectBatch.CellDot, EffectBatch.Additive, 0f, 0f);
            }
        }

        void AddRing(float x, float z, float y, float duration, float r0, float r1, Color32 color, int layer)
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
            r.Layer = layer;
            _rings.Add(r);
        }

        // ------------------------------------------------------------------ simulation

        public void Update(float dt, float focusX, float focusZ, BuildingInfo interior)
        {
            _time += dt;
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
                    Flame(new Vector3(x, y, z), 1f + severity * 0.6f, EffectBatch.Additive);
                    if (Random.value < 0.35f)
                        Emit(new Vector3(x, y + 0.4f, z), new Vector3(0.35f, Random.Range(0.6f, 1.1f), 0.15f), Random.Range(1.6f, 2.8f), 0.6f, 1.9f,
                            C32(new Color(0.16f, 0.14f, 0.13f), 0.5f), C32(new Color(0.2f, 0.2f, 0.2f), 0f), EffectBatch.CellGlow, EffectBatch.Alpha, 0f, 0f);
                }
                _fireAcc[b.Id] = acc;
            }
        }

        void Flame(Vector3 p, float scale, int layer)
        {
            Emit(p, new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.9f, 1.6f), Random.Range(-0.2f, 0.2f)), Random.Range(0.45f, 0.9f),
                0.55f * scale, 0.15f * scale, C32(new Color(1f, 0.62f, 0.2f), 0.9f), C32(new Color(0.8f, 0.12f, 0.04f), 0f), EffectBatch.CellGlow, layer, 0f, 0f);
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
                Flame(new Vector3(x, 0.1f, z), 1.1f, EffectBatch.Additive);
            }
        }

        // ------------------------------------------------------------------ drawing

        public void Draw(EffectBatch batch)
        {
            for (int i = 0; i < _count; i++)
            {
                Particle q = _p[i];
                float t = q.Age / q.Life;
                float size = q.Size0 + (q.Size1 - q.Size0) * t;
                Color32 c = Color32.Lerp(q.C0, q.C1, t);
                batch.Billboard(q.P, size, q.Cell, c, q.Layer);
            }

            for (int i = 0; i < _arcs.Count; i++) DrawArc(batch, _arcs[i]);

            for (int i = 0; i < _rings.Count; i++)
            {
                Ring r = _rings[i];
                float t = (_time - r.Start) / r.Duration;
                float rad = r.R0 + (r.R1 - r.R0) * t;
                batch.Ground(r.X, r.Z, r.Y, rad, rad, 0f, EffectBatch.CellRing, Fade(r.Color, 1f - t), r.Layer);
            }
        }

        void DrawArc(EffectBatch batch, Arc a)
        {
            float t = (_time - a.Start) / a.Duration;
            float sweep = Mathf.Clamp01(t);
            float fade = t <= 1f ? 1f : Mathf.Clamp01(1f - (t - 1f) / 0.8f);
            if (fade <= 0f) return;
            float half = MeleeSim.HalfArc;
            float a0 = a.Aim + half;
            float a1 = MeleeSim.BladeAngle(a.Aim, sweep);
            const int Segments = 12;
            float y = 0.32f;
            float inner = 0.25f;
            Vector3 c = new Vector3(a.X, y, a.Z);
            for (int s = 0; s < Segments; s++)
            {
                float k0 = s / (float)Segments, k1 = (s + 1) / (float)Segments;
                float ang0 = a0 + (a1 - a0) * k0, ang1 = a0 + (a1 - a0) * k1;
                // Brighter towards the blade's leading edge.
                Color32 col0 = Fade(a.Color, fade * (0.15f + 0.85f * k0 * k0));
                Color32 col1 = Fade(a.Color, fade * (0.15f + 0.85f * k1 * k1));
                Vector3 i0 = c + new Vector3(Mathf.Cos(ang0), 0f, Mathf.Sin(ang0)) * inner;
                Vector3 i1 = c + new Vector3(Mathf.Cos(ang1), 0f, Mathf.Sin(ang1)) * inner;
                Vector3 o0 = c + new Vector3(Mathf.Cos(ang0), 0f, Mathf.Sin(ang0)) * a.Range;
                Vector3 o1 = c + new Vector3(Mathf.Cos(ang1), 0f, Mathf.Sin(ang1)) * a.Range;
                Color32 inner0 = Fade(col0, 0.2f), inner1 = Fade(col1, 0.2f);
                batch.Triangle(i0, o0, o1, inner0, col0, col1, EffectBatch.Additive);
                batch.Triangle(i0, o1, i1, inner0, col1, inner1, EffectBatch.Additive);
            }
            if (t <= 1f)
            {
                Vector3 tip = c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * a.Range;
                batch.Billboard(tip, 0.35f, EffectBatch.CellGlow, Fade(a.Color, 0.9f), EffectBatch.Additive);
            }
        }

        public void Shadow(EffectBatch batch, float x, float z, float radius)
        {
            float s = Mathf.Max(0.2f, radius * 1.35f);
            batch.Ground(x, z, 0.02f, s, s * 0.8f, 0f, EffectBatch.CellGlow, new Color32(0, 0, 0, 110), EffectBatch.Alpha);
        }

        /// <summary>The ring of ripples round a walker wading in water (in place of its shadow), slowly breathing.</summary>
        public void Ripple(EffectBatch batch, float x, float z, float radius, float time)
        {
            float r = Mathf.Max(0.22f, radius * 1.15f) * (1f + 0.06f * Mathf.Sin(time * 3.1f));
            batch.Ground(x, z, 0.03f, r, r * 0.8f, 0f, EffectBatch.CellRing, new Color32(200, 215, 230, 70), EffectBatch.Alpha);
        }

        public void GroundRing(EffectBatch batch, float x, float z, float radius, Color color, float alpha, int layer)
        {
            batch.Ground(x, z, 0.04f, radius, radius, 0f, EffectBatch.CellRing, C32(color, alpha), layer);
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
                    batch.Billboard(new Vector3(x + 0.5f, 0.2f + rise, z + 0.5f), s * (1f - phase * 0.5f), EffectBatch.CellGlow, C32(col, alpha), EffectBatch.Unmasked);
                    if (((x + z) & 1) == 0)
                        batch.Ground(x + 0.5f, z + 0.5f, 0f, 0.8f, 0.8f, 0f, EffectBatch.CellGlow, C32(new Color(0.7f, 0.12f, 0.03f), 0.35f), EffectBatch.Unmasked);
                }
            }
        }

        public void Clear()
        {
            _count = 0;
            _arcs.Clear();
            _rings.Clear();
        }
    }
}
