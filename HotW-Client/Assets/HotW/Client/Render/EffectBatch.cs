using System.Collections.Generic;
using UnityEngine;

namespace HotW.Client
{
    /// <summary>
    /// Collects every effect quad of a frame (shadows, slashes, projectiles, particles, aim lines...) into
    /// dynamic meshes: alpha blended, additive, and additive-unmasked (fire that replaces the blanked area
    /// around a burning interior). Drawn with Graphics.DrawMesh, so there are no per-effect GameObjects.
    /// </summary>
    public sealed class EffectBatch
    {
        public const int CellSolid = 0, CellGlow = 1, CellRing = 2, CellDot = 3;
        public const int Alpha = 0, Additive = 1, Unmasked = 2;
        /// <summary>Flame sprite sheets and the soft halo (see FireSprites); drawn with QuadUv.</summary>
        public const int FlameBrazier = 3, FlameCampfire = 4, Bloom = 5, Television = 6, Combat = 7, WildMelee = 8;
        public const int Surface = 9, Debris = 10, Sparks = 11, Inferno = 12, Orb = 13, Ooze = 14, MeleeTell = 15, LevelLight = 16, MawSoot = 17, MawFire = 18;
        // splatter.png reserves the last row for small marks where debris lands.
        public const int DeathPatterns = 12, LandingPatterns = 4;
        // particles.png retains its existing airborne sprite indices.
        public const int Blood = 3, Muscle = 4, Gut = 5, Flesh = 6, Mist = 7,
            Smoke = 8, Chip = 9, Spark = 10, Wisp = 11, Flash = 12, Energy = 13, Wake = 14, Fire = 15;
        const int MaxVertices = 60000;

        sealed class Layer
        {
            public readonly List<Vector3> V = new List<Vector3>(4096);
            public readonly List<Vector2> U = new List<Vector2>(4096);
            public readonly List<Color32> C = new List<Color32>(4096);
            public readonly List<int> T = new List<int>(6144);
            public Mesh Mesh;
            public Material Mat;
        }

        readonly Layer[] _layers = new Layer[MawFire + 1];
        Vector3 _right = Vector3.right, _up = Vector3.up, _forward = Vector3.forward;
        public int Quads;
        public Vector3 CameraRight { get { return _right; } }
        public Vector3 CameraUp { get { return _up; } }

        public EffectBatch()
        {
            Material[] mats = { HotWMaterials.Effect, HotWMaterials.EffectAdd, HotWMaterials.EffectFire, HotWMaterials.FlameBrazier, HotWMaterials.FlameCampfire, HotWMaterials.Bloom, StaticMaterial(),
                CombatMaterial("combat"), CombatMaterial("wild_melee"),
                CombatMaterial("splatter"), CombatMaterial("particles"),
                CombatMaterial("particles", HotWMaterials.EffectAdd), CombatMaterial("particles", HotWMaterials.EffectFire),
                CombatMaterial("orb", HotWMaterials.EffectAdd), CombatMaterial("ooze"), CombatMaterial("melee_tell"),
                CombatMaterial("level_light", HotWMaterials.EffectAdd), CombatMaterial("maw_soot"), MawFlameMaterial() };
            mats[Surface].renderQueue = 2999;
            mats[Surface].SetFloat("_Lit", .85f);
            for (int i = 0; i < _layers.Length; i++)
            {
                Layer l = new Layer();
                l.Mesh = new Mesh();
                l.Mesh.name = "HotW Effects " + i;
                l.Mesh.MarkDynamic();
                l.Mat = mats[i];
                _layers[i] = l;
            }
        }

        static Material MawFlameMaterial()
        {
            if (HotWMaterials.FlameCampfire == null) return null;
            Material flame = new Material(HotWMaterials.FlameCampfire);
            flame.EnableKeyword("HOTW_MAW");
            return flame;
        }

        static Material CombatMaterial(string name, Material basis = null)
        {
            Material m = new Material(basis ?? HotWMaterials.Effect);
            m.mainTexture = Resources.Load<Texture2D>("HotW/Effects/" + name);
            return m;
        }

        public void Stamp(Vector3 p, Vector3 right, Vector3 up, int tile, Color32 tint, int layer)
        {
            float u = (tile % 4) * .25f, v = .75f - (tile / 4) * .25f;
            QuadUv(p-right-up, p-right+up, p+right+up, p+right-up, u, v, u+.25f, v+.25f, tint, layer);
        }

        public void Fleck(Vector3 p, float size, float angle, int tile, Color32 tint, int layer)
        {
            float x = Mathf.Cos(angle) * size * .5f, y = Mathf.Sin(angle) * size * .5f;
            Stamp(p, _right*x + _up*y, _up*x - _right*y, tile, tint, layer);
        }

        // Shared by straight orbs and lobbed ooze. Direction follows the recent
        // flight path, so the wake stays behind a shot as it starts descending.
        public void EnergyShot(Vector3 p, Vector3 direction, float size, float age, Color32 glow, Color32 core, bool charged)
        {
            Streak(p-direction*size*1.4f,p,size*.65f,CellGlow,new Color32(29,7,14,218),Alpha);
            OrbWake(p,direction,size,age,glow);
            Billboard(p,size*1.6f,CellGlow,glow,Additive);
            if (charged) ChargedCore(p,size*1.42f,Mathf.FloorToInt(age*15f),core);
            else Fleck(p,size*1.42f,Time.time*6,Energy,core,Sparks);
        }

        // The top four plates stay aligned with the screen. The lower four follow the burst.
        public void LevelFlare(Vector3 p, int plate, float width, float height, Color32 tint)
        {
            LevelPlate(p,plate,_right*(width*.5f),_up*(height*.5f),tint);
        }

        public void LevelPlate(Vector3 p,int plate,Vector3 x,Vector3 y,Color32 tint)
        {
            float u=(plate & 1)*.5f, v=.75f-(plate/2)*.25f;
            QuadUv(p-x-y,p-x+y,p+x+y,p+x-y,u,v,u+.5f,v+.25f,tint,LevelLight);
        }

        // The top half of orb.png holds the four phases of the charged core.
        // Keep the pixel grid upright while the energy inside it turns.
        public void ChargedCore(Vector3 p, float size, int frame, Color32 tint)
        {
            float u = (frame & 3)*.25f;
            Vector3 x = _right*(size*.5f), y = _up*(size*.5f);
            QuadUv(p-x-y,p-x+y,p+x+y,p+x-y,u,.5f,u+.25f,1f,tint,Orb);
        }

        // Project flight onto the camera plane so even a shot aimed straight up
        // the screen keeps a broad, readable wake. Both tips meet at the core.
        public void OrbWake(Vector3 p, Vector3 direction, float size, float age, Color32 tint)
        {
            Vector3 along = direction - _forward*Vector3.Dot(direction,_forward);
            Vector3 side = Vector3.Cross(_forward,along).normalized;
            float length = size*Mathf.Min(1.72f,age*15f);
            if (length <= 0) return;
            float mix = .5f+.5f*Mathf.Sin(age*16f);
            for (int k=0;k<2;k++)
            {
                float u = k*.5f, weight = k==0 ? mix : 1f-mix;
                Vector3 start = p - along*(length*(.94f+.06f*weight));
                Vector3 width = side*(size*.59f);
                Color32 c = tint;
                c.a = (byte)(tint.a*(.16f+.83f*weight));
                QuadUv(start-width,start+width,p+width,p-width,u,0f,u+.5f,.5f,c,Orb);
            }
        }

        // Travelling light in the lower left of the atlas. The bright end always points at the tip.
        public void Tracer(Vector3 tail, Vector3 tip, Vector3 side, Color32 color)
        {
            QuadUv(tail - side, tail + side, tip + side, tip - side,
                0, .125f, .25f, .25f, color, Combat);
        }

        // Sixteen fields of point-sampled CRT snow. One quad covers just the glass.
        static Material StaticMaterial()
        {
            Texture2D tex = new Texture2D(96, 64, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color32[] pixels = new Color32[96 * 64];
            System.Random rng = new System.Random(37);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 96; x++)
                {
                    int frame = y / 16 * 4 + x / 24;
                    int v = rng.Next(22, 160) + (y % 2) * 16 + (y % 16 == frame ? 42 : 0);
                    pixels[y * 96 + x] = new Color32((byte)(v * .77f), (byte)(v * .93f), (byte)v, 180);
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            Material mat = new Material(HotWMaterials.Effect);
            mat.mainTexture = tex;
            return mat;
        }

        public void Begin(Camera cam)
        {
            _right = cam.transform.right;
            _up = cam.transform.up;
            _forward = cam.transform.forward;
            Quads = 0;
            for (int i = 0; i < _layers.Length; i++)
            {
                Layer l = _layers[i];
                l.V.Clear();
                l.U.Clear();
                l.C.Clear();
                l.T.Clear();
            }
        }

        static void CellUv(int cell, out float u0, out float u1)
        {
            if (cell == CellSolid)
            {
                u0 = 0.25f / 4f;
                u1 = 0.75f / 4f;
            }
            else
            {
                u0 = cell / 4f;
                u1 = (cell + 1) / 4f;
            }
        }

        /// <summary>A quad from four corners (any winding: effects are drawn double sided).</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int cell, Color32 col, int layer)
        {
            Layer l = _layers[layer];
            if (l.V.Count + 4 > MaxVertices) return;
            float u0, u1;
            CellUv(cell, out u0, out u1);
            float v0 = cell == CellSolid ? 0.25f : 0f, v1 = cell == CellSolid ? 0.75f : 1f;
            int i = l.V.Count;
            l.V.Add(a);
            l.V.Add(b);
            l.V.Add(c);
            l.V.Add(d);
            l.U.Add(new Vector2(u0, v0));
            l.U.Add(new Vector2(u0, v1));
            l.U.Add(new Vector2(u1, v1));
            l.U.Add(new Vector2(u1, v0));
            l.C.Add(col);
            l.C.Add(col);
            l.C.Add(col);
            l.C.Add(col);
            l.T.Add(i);
            l.T.Add(i + 1);
            l.T.Add(i + 2);
            l.T.Add(i);
            l.T.Add(i + 2);
            l.T.Add(i + 3);
            Quads++;
        }

        /// <summary>True when a layer can be drawn (the flame layers need their sheets).</summary>
        public bool HasLayer(int layer)
        {
            return _layers[layer].Mat != null;
        }

        /// <summary>A quad from four corners (a, b, c, d: bottom left, top left, top right, bottom right) with its own UV rectangle.</summary>
        public void QuadUv(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float v0, float u1, float v1, Color32 col, int layer)
        {
            Layer l = _layers[layer];
            if (l.Mat == null || l.V.Count + 4 > MaxVertices) return;
            int i = l.V.Count;
            l.V.Add(a);
            l.V.Add(b);
            l.V.Add(c);
            l.V.Add(d);
            l.U.Add(new Vector2(u0, v0));
            l.U.Add(new Vector2(u0, v1));
            l.U.Add(new Vector2(u1, v1));
            l.U.Add(new Vector2(u1, v0));
            l.C.Add(col);
            l.C.Add(col);
            l.C.Add(col);
            l.C.Add(col);
            l.T.Add(i);
            l.T.Add(i + 1);
            l.T.Add(i + 2);
            l.T.Add(i);
            l.T.Add(i + 2);
            l.T.Add(i + 3);
            Quads++;
        }

        /// <summary>A camera facing square with UVs 0..1 (the halo works its falloff out from them).</summary>
        public void Halo(Vector3 p, float size, Color32 col)
        {
            Vector3 r = _right * (size * 0.5f), u = _up * (size * 0.5f);
            QuadUv(p - r - u, p - r + u, p + r + u, p + r - u, 0f, 0f, 1f, 1f, col, Bloom);
        }

        public Vector3 CameraForward { get { return _forward; } }

        /// <summary>A triangle (solid cell only), for fans such as melee arcs.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 ca, Color32 cb, Color32 cc, int layer)
        {
            Layer l = _layers[layer];
            if (l.V.Count + 3 > MaxVertices) return;
            Vector2 uv = new Vector2(0.5f / 4f, 0.5f);
            int i = l.V.Count;
            l.V.Add(a);
            l.V.Add(b);
            l.V.Add(c);
            l.U.Add(uv);
            l.U.Add(uv);
            l.U.Add(uv);
            l.C.Add(ca);
            l.C.Add(cb);
            l.C.Add(cc);
            l.T.Add(i);
            l.T.Add(i + 1);
            l.T.Add(i + 2);
        }

        /// <summary>A camera facing square.</summary>
        public void Billboard(Vector3 p, float size, int cell, Color32 col, int layer)
        {
            Vector3 r = _right * (size * 0.5f), u = _up * (size * 0.5f);
            Quad(p - r - u, p - r + u, p + r + u, p + r - u, cell, col, layer);
        }

        /// <summary>A camera facing quad stretched along a world direction (bullets, streaks).</summary>
        public void Streak(Vector3 from, Vector3 to, float width, int cell, Color32 col, int layer)
        {
            Vector3 dir = to - from;
            Vector3 side = Vector3.Cross(dir, _forward);
            if (side.sqrMagnitude < 1e-8f) side = _right;
            side = side.normalized * (width * 0.5f);
            Quad(from - side, to - side, to + side, from + side, cell, col, layer);
        }

        /// <summary>A rectangle lying on the ground at height y, rotated by 'angle' (radians, gameplay convention).</summary>
        public void Ground(float x, float z, float y, float halfW, float halfH, float angle, int cell, Color32 col, int layer)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            Vector3 ax = new Vector3(c * halfW, 0f, s * halfW);
            Vector3 az = new Vector3(-s * halfH, 0f, c * halfH);
            Vector3 p = new Vector3(x, y, z);
            Quad(p - ax - az, p - ax + az, p + ax + az, p + ax - az, cell, col, layer);
        }

        /// <summary>A flat strip on the ground between two points.</summary>
        public void GroundLine(float x0, float z0, float x1, float z1, float y, float width, Color32 col, int layer)
        {
            float dx = x1 - x0, dz = z1 - z0;
            float len = Mathf.Sqrt(dx * dx + dz * dz);
            if (len < 1e-4f) return;
            float nx = -dz / len * width * 0.5f, nz = dx / len * width * 0.5f;
            Quad(new Vector3(x0 - nx, y, z0 - nz), new Vector3(x0 + nx, y, z0 + nz), new Vector3(x1 + nx, y, z1 + nz), new Vector3(x1 - nx, y, z1 - nz), CellSolid, col, layer);
        }

        public void End()
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                Layer l = _layers[i];
                l.Mesh.Clear();
                if (l.V.Count == 0 || l.Mat == null) continue;
                l.Mesh.SetVertices(l.V);
                l.Mesh.SetUVs(0, l.U);
                l.Mesh.SetColors(l.C);
                l.Mesh.SetTriangles(l.T, 0);
                l.Mesh.bounds = new Bounds(Vector3.zero, new Vector3(100000f, 1000f, 100000f));
                Graphics.DrawMesh(l.Mesh, Matrix4x4.identity, l.Mat, 0);
            }
        }

        public void Dispose()
        {
            Object.Destroy(_layers[Television].Mat.mainTexture);
            Object.Destroy(_layers[Television].Mat);
            for (int i = Combat; i < _layers.Length; i++) Object.Destroy(_layers[i].Mat);
            for (int i = 0; i < _layers.Length; i++)
                if (_layers[i].Mesh != null) Object.Destroy(_layers[i].Mesh);
        }
    }
}
