using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// The moving parts of building models, drawn apart from the building (see the art's interaction notes):
    ///
    /// The sawmill's canopy. The low roof over The Wicked's open saw deck is its own mesh, which thins out (a
    /// screen-door dither down to 18% over a fifth of a second) while the local player stands on the deck under
    /// it, so they can see themselves at the saw bench; it fills back in when they step out (with a small margin,
    /// so it does not flicker at the edge).
    ///
    /// The medic's sign. It hangs from a hinge on its bracket and swings when the local player walks through it:
    /// a push of 8 radians a second the way they were going, then a damped pendulum (gravity 54, damping 3.4)
    /// that never swings past 60 degrees.
    /// </summary>
    public sealed class BuildingAttachments
    {
        const float CanopyFaded = 0.18f, FadeTime = 0.2f, ExitMargin = 0.12f;
        const float SignPush = 8f, SignGravity = 54f, SignDamping = 3.4f, SignLimit = 60f * Mathf.Deg2Rad;

        sealed class Canopy
        {
            public GameObject Go;
            public Mesh Mesh;
            public Material Mat;
            public WorldArt.BuildingPlacement P;
            public float Fade = 1f;
            public bool Under;
        }

        sealed class Sign
        {
            public GameObject Root, Pivot;
            public Mesh Mesh;
            public WorldArt.BuildingPlacement P;
            public Vector3 Hinge;
            public float Angle, Speed;
            public bool Touching;
            public Vector2 Last;
        }

        readonly ClientWorld _world;
        readonly BuildingModels _models;
        readonly GameObject _go;
        readonly GeometryBuffer _g = new GeometryBuffer();
        readonly Dictionary<int, Canopy> _canopies = new Dictionary<int, Canopy>();
        readonly Dictionary<int, Sign> _signs = new Dictionary<int, Sign>();
        readonly HashSet<int> _none = new HashSet<int>();

        public BuildingAttachments(ClientWorld world, BuildingModels models, Transform parent)
        {
            _world = world;
            _models = models;
            _go = new GameObject("Building attachments");
            _go.transform.SetParent(parent, false);
        }

        public void Update(float dt, float px, float pz, float focusX, float focusZ)
        {
            if (!WorldArt.Enabled) return;
            int cx = ChunkRenderer.ChunkOf(focusX), cz = ChunkRenderer.ChunkOf(focusZ);
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                BuildingInfo b = _world.Buildings[i];
                if (_none.Contains(b.Id)) continue;
                bool show = !b.Destroyed && _world.FootprintLoaded(b) && ChunkRenderer.FootprintInRange(b, cx, cz);
                Canopy c;
                Sign s;
                bool hasC = _canopies.TryGetValue(b.Id, out c), hasS = _signs.TryGetValue(b.Id, out s);
                if (!hasC && !hasS)
                {
                    if (!show) continue;
                    WorldArt.BuildingPlacement p = _models.For(b);
                    if (p == null || p.Scale != 1f)
                    {
                        _none.Add(b.Id);
                        continue;
                    }
                    c = MakeCanopy(b, p);
                    s = MakeSign(b, p);
                    if (c == null && s == null)
                    {
                        _none.Add(b.Id);
                        continue;
                    }
                    if (c != null) _canopies[b.Id] = c;
                    if (s != null) _signs[b.Id] = s;
                }
                if (c != null)
                {
                    if (c.Go.activeSelf != show) c.Go.SetActive(show);
                    if (show) UpdateCanopy(c, dt, px, pz);
                }
                if (s != null)
                {
                    if (s.Root.activeSelf != show) s.Root.SetActive(show);
                    if (show) UpdateSign(s, dt, px, pz);
                }
            }
        }

        // ------------------------------------------------------------------ canopy

        Canopy MakeCanopy(BuildingInfo b, WorldArt.BuildingPlacement p)
        {
            if (!BuildingKind.HasOpenDeck(b.Kind, b.Faction)) return null;
            WorldArt.Model m = WorldArt.Attachment(WorldArt.BuildingKey(b.Kind) + "_canopy" + (p.End ? "_end" : ""), b.Faction);
            if (m == null) return null;
            Canopy c = new Canopy();
            c.P = p;
            c.Mesh = Build(m, p.Origin, p.Turns, p.MirrorX, p.MirrorZ, b.Faction);
            c.Mat = new Material(HotWMaterials.WorldTextured);
            c.Mat.name = "Canopy " + b.Id;
            c.Go = Holder("Canopy " + b.Id, _go.transform, c.Mesh, c.Mat);
            return c;
        }

        void UpdateCanopy(Canopy c, float dt, float px, float pz)
        {
            Vector2 l = WorldArt.ToModel(c.P, px, pz);
            // Under the low roof and on the deck: the roof's and the deck's bounds overlap (the art notes).
            float x0, x1, z0, z1;
            if (c.P.End)
            {
                x0 = -2.5f; x1 = -0.72f; z0 = -2.911f; z1 = 3.52f;
            }
            else
            {
                x0 = -3.5f; x1 = -1.12f; z0 = -1.911f; z1 = 2.52f;
            }
            float m = c.Under ? ExitMargin : 0f;
            c.Under = l.x > x0 - m && l.x < x1 + m && l.y > z0 - m && l.y < z1 + m;
            float target = c.Under ? CanopyFaded : 1f;
            c.Fade = Mathf.MoveTowards(c.Fade, target, dt * (1f - CanopyFaded) / FadeTime);
            c.Mat.SetFloat("_HotWFade", c.Fade);
        }

        // ------------------------------------------------------------------ sign

        Sign MakeSign(BuildingInfo b, WorldArt.BuildingPlacement p)
        {
            if (b.Kind != BuildingKind.Medic) return null;
            WorldArt.Model m = WorldArt.Attachment("medic_sign", b.Faction);
            if (m == null) return null;
            Sign s = new Sign();
            s.P = p;
            s.Hinge = p.End ? new Vector3(-0.77f, 1.588f, -4.978f) : new Vector3(-0.77f, 1.588f, -3.978f);
            // Built about its hinge; the mirror is a parent scale (applied last, as Emit does), the turn and the
            // swing are the pivot's rotation.
            s.Mesh = Build(m, Vector3.zero, 0, false, false, b.Faction);
            s.Root = new GameObject("Sign " + b.Id);
            s.Root.transform.SetParent(_go.transform, false);
            s.Root.transform.localScale = new Vector3(p.MirrorX ? -1f : 1f, 1f, p.MirrorZ ? -1f : 1f);
            s.Pivot = Holder("Board", s.Root.transform, s.Mesh, HotWMaterials.WorldTextured);
            Vector3 o = new Vector3(p.MirrorX ? -p.Origin.x : p.Origin.x, p.Origin.y, p.MirrorZ ? -p.Origin.z : p.Origin.z);
            s.Pivot.transform.localPosition = WorldArt.TurnQuarter(s.Hinge, p.Turns) + o;
            s.Last = new Vector2(float.NaN, float.NaN);
            Pose(s);
            return s;
        }

        void UpdateSign(Sign s, float dt, float px, float pz)
        {
            Vector2 l = WorldArt.ToModel(s.P, px, pz);
            // The board is thin across local x and a tile wide along z; a body is about 0.3 across.
            bool touching = Mathf.Abs(l.x - s.Hinge.x) < 0.36f && Mathf.Abs(l.y - s.Hinge.z) < 0.62f;
            if (touching && !s.Touching && !float.IsNaN(s.Last.x))
            {
                float vx = l.x - s.Last.x;
                float dir = Mathf.Abs(vx) > 0.0005f ? Mathf.Sign(vx) : Mathf.Sign(s.Hinge.x - l.x);
                s.Speed += SignPush * dir;
            }
            s.Touching = touching;
            s.Last = l;
            if (Mathf.Abs(s.Angle) < 0.0005f && Mathf.Abs(s.Speed) < 0.0005f) return;
            float left = Mathf.Min(dt, 0.1f);
            while (left > 0f)
            {
                float h = Mathf.Min(left, 1f / 120f);
                left -= h;
                float acc = -SignGravity * Mathf.Sin(s.Angle) - SignDamping * s.Speed;
                s.Speed += acc * h;
                s.Angle += s.Speed * h;
                if (s.Angle > SignLimit) { s.Angle = SignLimit; if (s.Speed > 0f) s.Speed = 0f; }
                if (s.Angle < -SignLimit) { s.Angle = -SignLimit; if (s.Speed < 0f) s.Speed = 0f; }
            }
            if (Mathf.Abs(s.Angle) < 0.0005f && Mathf.Abs(s.Speed) < 0.01f)
            {
                s.Angle = 0f;
                s.Speed = 0f;
            }
            Pose(s);
        }

        static void Pose(Sign s)
        {
            s.Pivot.transform.localRotation = Quaternion.Euler(0f, 90f * s.P.Turns, 0f) * Quaternion.Euler(0f, 0f, s.Angle * Mathf.Rad2Deg);
        }

        // ------------------------------------------------------------------ meshes

        Mesh Build(WorldArt.Model m, Vector3 origin, int turns, bool mirrorX, bool mirrorZ, int faction)
        {
            _g.Clear();
            _g.Textured = true;
            Color tint = faction > 0 ? TilePalette.Faction(faction) : Color.white;
            WorldArt.Emit(_g, m, origin, turns, mirrorX, mirrorZ, tint, 1f);
            Mesh mesh = new Mesh();
            mesh.name = m.Key;
            if (_g.PartCount > 0) _g.ApplyTo(0, mesh);
            return mesh;
        }

        static GameObject Holder(string name, Transform parent, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        public void Dispose()
        {
            foreach (Canopy c in _canopies.Values)
            {
                Object.Destroy(c.Mesh);
                Object.Destroy(c.Mat);
            }
            foreach (Sign s in _signs.Values) Object.Destroy(s.Mesh);
            if (_go != null) Object.Destroy(_go);
        }
    }
}
