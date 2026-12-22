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
        public const int FlameBrazier = 3, FlameCampfire = 4, Bloom = 5;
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

        readonly Layer[] _layers = new Layer[6];
        Vector3 _right = Vector3.right, _up = Vector3.up, _forward = Vector3.forward;
        public int Quads;
        public Vector3 CameraRight { get { return _right; } }
        public Vector3 CameraUp { get { return _up; } }

        public EffectBatch()
        {
            Material[] mats = { HotWMaterials.Effect, HotWMaterials.EffectAdd, HotWMaterials.EffectFire, HotWMaterials.FlameBrazier, HotWMaterials.FlameCampfire, HotWMaterials.Bloom };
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
            for (int i = 0; i < _layers.Length; i++)
                if (_layers[i].Mesh != null) Object.Destroy(_layers[i].Mesh);
        }
    }
}
