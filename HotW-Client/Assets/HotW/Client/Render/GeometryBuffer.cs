using System.Collections.Generic;
using UnityEngine;

namespace HotW.Client
{
    /// <summary>
    /// Vertices and triangles for the world meshes (terrain chunks, roofs and building models), split into parts
    /// so no mesh passes Unity's 65,535 vertex limit.
    ///
    /// Without world art only positions and colours are written (the plain vertex-coloured World shader). With
    /// world art (Textured) every vertex also carries, for the WorldArt shader:
    ///   uv0: texture coordinates, which may run past 0..1 to repeat the texture;
    ///   uv1: the texture's rectangle in the world atlas (x, y, width, height);
    ///   uv2: rgb = faction colour for the red parts of the texture's mask; a = 2 for untextured placeholder
    ///        geometry (adds the detail grain), otherwise 0..1 = how much of an overlay ground tile shows.
    /// Placeholder geometry written with Quad/Tri uses the "pen" (Uv, Rect, Extra), which defaults to plain white.
    /// </summary>
    public sealed class GeometryBuffer
    {
        /// <summary>A new part starts once a part would pass this many vertices.</summary>
        public const int MaxPartVertices = 60000;

        sealed class Part
        {
            public readonly List<Vector3> V = new List<Vector3>(4096);
            public readonly List<Color32> C = new List<Color32>(4096);
            public readonly List<Vector2> Uv = new List<Vector2>(4096);
            public readonly List<Vector4> Rect = new List<Vector4>(4096);
            public readonly List<Vector4> Extra = new List<Vector4>(4096);
            public readonly List<int> T = new List<int>(6144);

            public void Clear()
            {
                V.Clear();
                C.Clear();
                Uv.Clear();
                Rect.Clear();
                Extra.Clear();
                T.Clear();
            }
        }

        readonly List<Part> _parts = new List<Part>();
        int _used;
        Part _cur;

        /// <summary>Write the texture channels (world art is in use).</summary>
        public bool Textured;
        /// <summary>Editor template export: colours are written without face shading or variation.</summary>
        public bool Unshaded;

        // The pen for placeholder quads and triangles.
        public Vector2 PenUv;
        public Vector4 PenRect;
        public Vector4 PenExtra;

        public GeometryBuffer()
        {
            Clear();
        }

        public int PartCount { get { return _used; } }

        public int VertexCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _used; i++) n += _parts[i].V.Count;
                return n;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _parts.Count; i++) _parts[i].Clear();
            if (_parts.Count == 0) _parts.Add(new Part());
            _used = 1;
            _cur = _parts[0];
            PenPlaceholder();
        }

        /// <summary>Plain white placeholder: vertex colours alone give the look, with the detail grain.</summary>
        public void PenPlaceholder()
        {
            PenUv = new Vector2(0.5f, 0.5f);
            PenRect = WorldArt.WhiteRect;
            PenExtra = new Vector4(1f, 1f, 1f, 2f);
        }

        /// <summary>Starts a new part first if the next n vertices would not fit in the current one.</summary>
        public void Reserve(int n)
        {
            if (_cur.V.Count == 0 || _cur.V.Count + n <= MaxPartVertices) return;
            if (_used == _parts.Count) _parts.Add(new Part());
            _cur = _parts[_used++];
            _cur.Clear();
        }

        /// <summary>Adds a vertex with the pen's texture channels and returns its index within the current part.</summary>
        public int Vertex(Vector3 p, Color32 c)
        {
            return Vertex(p, c, PenUv, PenRect, PenExtra);
        }

        public int Vertex(Vector3 p, Color32 c, Vector2 uv, Vector4 rect, Vector4 extra)
        {
            int i = _cur.V.Count;
            _cur.V.Add(p);
            _cur.C.Add(c);
            if (Textured)
            {
                _cur.Uv.Add(uv);
                _cur.Rect.Add(rect);
                _cur.Extra.Add(extra);
            }
            return i;
        }

        public void Triangle(int a, int b, int c)
        {
            _cur.T.Add(a);
            _cur.T.Add(b);
            _cur.T.Add(c);
        }

        /// <summary>A quad listed clockwise as seen from its front, drawn with the pen.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
        {
            int i = Vertex(a, ca);
            Vertex(b, cb);
            Vertex(c, cc);
            Vertex(d, cd);
            Triangle(i, i + 1, i + 2);
            Triangle(i, i + 2, i + 3);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 col)
        {
            Quad(a, b, c, d, col, col, col, col);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 col)
        {
            int i = Vertex(a, col);
            Vertex(b, col);
            Vertex(c, col);
            Triangle(i, i + 1, i + 2);
        }

        /// <summary>Copies one part into a mesh (replacing what it held).</summary>
        public void ApplyTo(int part, Mesh mesh)
        {
            Part p = _parts[part];
            mesh.Clear();
            mesh.SetVertices(p.V);
            mesh.SetColors(p.C);
            if (Textured)
            {
                mesh.SetUVs(0, p.Uv);
                mesh.SetUVs(1, p.Rect);
                mesh.SetUVs(2, p.Extra);
            }
            mesh.SetTriangles(p.T, 0);
            mesh.RecalculateBounds();
        }

        // ------------------------------------------------------------------ editor template export

        public int PartVertexCount(int part) { return _parts[part].V.Count; }
        public Vector3 PartVertex(int part, int i) { return _parts[part].V[i]; }
        public Color32 PartColor(int part, int i) { return _parts[part].C[i]; }
        public List<int> PartTriangles(int part) { return _parts[part].T; }
    }
}
