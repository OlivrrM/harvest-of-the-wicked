using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// The living fire of The Wicked's village, and the light it throws:
    ///
    /// Flames. Braziers (lamppost models) and ritual fires (campfire models) carry animated flame sprites, placed
    /// where Resources/HotW/Effects/wicked_fire.txt (the art's wicked_fire.json) puts them for the model a tile
    /// is drawn with. Each is a camera-facing quad from a 4 x 4 sheet at 12 frames a second, its foot on the coals
    /// and a stable phase per tile so neighbouring fires never pulse together. The day/night light never dims them.
    ///
    /// Halos. A soft, plain bloom (the Bloom shader) sits round each flame and round every lit window of a
    /// building model: the windows are found once per model from its emissive mask (green) and from the windows
    /// WorldArt finds painted on its texture, clustered into glow points and tinted with the texture's own colour
    /// there. Flames' halos are faint by day and stronger at night; windows' are out by day and come on with their
    /// windows at dusk (LightField.WindowLights, WorldArt.WindowSwitch), and a window seen edge-on has none. Never
    /// blinding: just enough depth to make the place feel feverish.
    /// </summary>
    public sealed class FireSprites
    {
        public const int ScanRadius = 26;
        const float GlowRange = 40f;

        public sealed class Anchor
        {
            public Vector3 P;
            public float W, H;
            public int Offset;
            public bool Campfire;
        }

        struct Flame
        {
            public Vector3 P;
            public float W, H;
            public int Phase;
            public int Layer;
            public float Seed;
        }

        struct Glow
        {
            public Vector3 P;
            public Vector3 N;
            public float Size;
            public Color Col;
            public float Seed;
            /// <summary>When in the dusk its window switches on (WorldArt.WindowSwitch).</summary>
            public float Switch;
        }

        sealed class GlowPoint
        {
            public Vector3 P, N;
            public float Weight, Reach;
            public Vector3 Col;
            public float Switch = -1f;
        }

        static Dictionary<string, List<Anchor>> _anchors;
        static float _pivot = 0.0729f, _fps = 12f;
        static int _frames = 16, _cols = 4, _rows = 4;
        static readonly Dictionary<WorldArt.Model, List<GlowPoint>> _modelGlows = new Dictionary<WorldArt.Model, List<GlowPoint>>();
        static readonly Dictionary<Texture2D, Color32[]> _pixels = new Dictionary<Texture2D, Color32[]>();
        static readonly List<Rect> _windowBoxes = new List<Rect>();
        static readonly List<float> _windowSwitches = new List<float>();

        readonly ClientWorld _world;
        readonly BuildingModels _models;
        readonly List<Flame> _flames = new List<Flame>();
        readonly List<Glow> _glows = new List<Glow>();
        int _scanVersion = -1, _scanX = int.MinValue, _scanZ = int.MinValue;
        int _glowBuildings = -1, _glowChunks = -1, _glowCount = -1;
        float _glowX = float.MinValue, _glowZ = float.MinValue;

        public FireSprites(ClientWorld world, BuildingModels models)
        {
            _world = world;
            _models = models;
            LoadAnchors();
        }

        // ------------------------------------------------------------------ anchors

        /// <summary>The flames on a model (by its key, e.g. "lamppost_1_v3"), or null.</summary>
        public static List<Anchor> For(WorldArt.Model m)
        {
            LoadAnchors();
            if (m == null) return null;
            List<Anchor> list;
            return _anchors.TryGetValue(m.Key, out list) ? list : null;
        }

        /// <summary>
        /// True when a lamppost, campfire or burning drum is drawn with sprite flames (its plain glow is then left
        /// out).
        /// </summary>
        public static bool HasFlames(TileMap map, int x, int z)
        {
            int turns;
            Vector3 at;
            float yaw;
            return For(ChunkMeshBuilder.FireModel(map, x, z, out turns, out at, out yaw)) != null && HotWMaterials.FlameBrazier != null;
        }

        static void LoadAnchors()
        {
            if (_anchors != null) return;
            _anchors = new Dictionary<string, List<Anchor>>();
            TextAsset ta = Resources.Load<TextAsset>("HotW/Effects/wicked_fire");
            if (ta == null) return;
            Dictionary<string, object> root;
            try
            {
                root = new MiniJson(ta.text).Parse() as Dictionary<string, object>;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("HotW: wicked_fire.txt could not be read: " + e.Message);
                return;
            }
            if (root == null) return;
            _cols = Mathf.Max(1, Int(root, "columns", 4));
            _rows = Mathf.Max(1, Int(root, "rows", 4));
            _frames = Mathf.Max(1, Int(root, "frames", _cols * _rows));
            _fps = (float)Num(root, "fps", 12.0);
            List<object> pivot = Get(root, "pivot") as List<object>;
            if (pivot != null && pivot.Count > 1) _pivot = (float)(double)pivot[1];
            Dictionary<string, object> models = Get(root, "models") as Dictionary<string, object>;
            if (models == null) return;
            foreach (KeyValuePair<string, object> kv in models)
            {
                List<object> entries = kv.Value as List<object>;
                if (entries == null) continue;
                List<Anchor> list = new List<Anchor>();
                for (int i = 0; i < entries.Count; i++)
                {
                    Dictionary<string, object> e = entries[i] as Dictionary<string, object>;
                    if (e == null) continue;
                    List<object> pos = Get(e, "position") as List<object>;
                    if (pos == null || pos.Count < 3) continue;
                    Anchor a = new Anchor();
                    a.P = new Vector3((float)(double)pos[0], (float)(double)pos[1], (float)(double)pos[2]);
                    a.W = (float)Num(e, "width", 0.5);
                    a.H = (float)Num(e, "height", 0.75);
                    a.Offset = Int(e, "frameOffset", 0);
                    string sheet = Get(e, "sheet") as string;
                    a.Campfire = sheet != null && sheet.Contains("campfire");
                    list.Add(a);
                }
                _anchors[kv.Key.ToLowerInvariant()] = list;
            }
        }

        static object Get(Dictionary<string, object> d, string k)
        {
            object o;
            return d.TryGetValue(k, out o) ? o : null;
        }

        static double Num(Dictionary<string, object> d, string k, double fallback)
        {
            object o = Get(d, k);
            return o is double ? (double)o : fallback;
        }

        static int Int(Dictionary<string, object> d, string k, int fallback)
        {
            return (int)System.Math.Round(Num(d, k, fallback));
        }

        // ------------------------------------------------------------------ per frame

        public void Draw(EffectBatch batch, float fx, float fz, float darkness, bool indoors)
        {
            if (indoors || !WorldArt.Enabled) return;
            ScanFlames(fx, fz);
            ScanGlows(fx, fz);
            float t = Time.time;
            int tick = Mathf.FloorToInt(t * _fps);
            Vector3 right = batch.CameraRight, up = batch.CameraUp, fwd = batch.CameraForward;
            float flameHalo = 0.14f + 0.4f * darkness;
            for (int i = 0; i < _flames.Count; i++)
            {
                Flame f = _flames[i];
                if (Mathf.Abs(f.P.x - fx) > ScanRadius || Mathf.Abs(f.P.z - fz) > ScanRadius) continue;
                int frame = ((tick + f.Phase) % _frames + _frames) % _frames;
                int col = frame % _cols, row = frame / _cols;
                float u0 = col / (float)_cols, v0 = (_rows - 1 - row) / (float)_rows;
                float u1 = u0 + 1f / _cols, v1 = v0 + 1f / _rows;
                Vector3 r = right * (f.W * 0.5f);
                Vector3 bottom = f.P - up * (_pivot * f.H);
                Vector3 top = bottom + up * f.H;
                batch.QuadUv(bottom - r, top - r, top + r, bottom + r, u0, v0, u1, v1, new Color32(255, 255, 255, 255), f.Layer);
                if (f.H < 0.25f) continue;
                // The halo breathes with the flame, a little out of step.
                float k = flameHalo * (1f + 0.12f * Mathf.Sin(t * 7.3f + f.Seed) * Mathf.Sin(t * 2.9f + f.Seed * 1.7f));
                bool camp = f.Layer == EffectBatch.FlameCampfire;
                Color32 c = new Color32(255, camp ? (byte)118 : (byte)132, camp ? (byte)46 : (byte)58, (byte)Mathf.Clamp(k * 255f, 0f, 255f));
                batch.Halo(f.P + up * (f.H * 0.32f) - fwd * 0.2f, Mathf.Max(f.W, f.H) * (camp ? 2.3f : 2.6f), c);
            }
            // House lights are out by day; at dusk each window's halo comes on with its window (as the WorldArt
            // shader switches it), and goes out with it at dawn.
            float windowHalo = 0.05f + 0.42f * darkness;
            float lights = LightField.WindowLights(darkness);
            for (int i = 0; i < _glows.Count; i++)
            {
                Glow g = _glows[i];
                if (Mathf.Abs(g.P.x - fx) > GlowRange || Mathf.Abs(g.P.z - fz) > GlowRange) continue;
                // A window seen edge-on (a side wall) or facing away is out of sight, so it has no halo: the halo
                // fades as its wall turns from the camera.
                float facing = Mathf.Clamp01((-Vector3.Dot(g.N, fwd) - 0.15f) / 0.3f);
                if (facing <= 0f) continue;
                float on = Mathf.Clamp01((lights - g.Switch) * 16f + 0.5f);
                if (on <= 0f) continue;
                float k = on * facing * windowHalo * (1f + 0.07f * Mathf.Sin(t * 3.1f + g.Seed) + 0.05f * Mathf.Sin(t * 11.7f + g.Seed * 2.3f));
                Color32 c = new Color32((byte)(g.Col.r * 255f), (byte)(g.Col.g * 255f), (byte)(g.Col.b * 255f), (byte)Mathf.Clamp(k * 255f, 0f, 255f));
                batch.Halo(g.P - fwd * 0.3f, g.Size, c);
            }
        }

        public static void Furnace(EffectBatch batch,Vector3 bed,float t,int phase,float size)
        {
            int frame=(Mathf.FloorToInt(t*_fps)+phase)%_frames;
            float u=(frame%_cols)/(float)_cols,v=(_rows-1-frame/_cols)/(float)_rows;
            Vector3 r=batch.CameraRight*(.44f*size);
            Vector3 bottom=bed-batch.CameraUp*(_pivot*size),top=bottom+batch.CameraUp*size;
            // The Maw material uses R/G as per-quad pixel counts.
            // Keep the 96px source frame and sample at the ironwork's world density.
            byte width=(byte)Mathf.Clamp(Mathf.RoundToInt(.88f*size*56f),1,96);
            byte height=(byte)Mathf.Clamp(Mathf.RoundToInt(size*56f),1,96);
            batch.QuadUv(bottom-r,top-r,top+r,bottom+r,u,v,u+1f/_cols,v+1f/_rows,
                new Color32(width,height,0,255),EffectBatch.MawFire);
        }

        void ScanFlames(float fx, float fz)
        {
            int tx = Mathf.FloorToInt(fx), tz = Mathf.FloorToInt(fz);
            if (_world.TileVersion == _scanVersion && Mathf.Abs(tx - _scanX) < 4 && Mathf.Abs(tz - _scanZ) < 4) return;
            _scanVersion = _world.TileVersion;
            _scanX = tx;
            _scanZ = tz;
            _flames.Clear();
            TileMap map = _world.Map;
            int r = ScanRadius + 4;
            int x0 = Mathf.Max(0, tx - r), x1 = Mathf.Min(map.Width - 1, tx + r);
            int z0 = Mathf.Max(0, tz - r), z1 = Mathf.Min(map.Height - 1, tz + r);
            for (int z = z0; z <= z1; z++)
            {
                int row = z * map.Width;
                for (int x = x0; x <= x1; x++)
                {
                    byte b = map.Block[row + x];
                    if (!ChunkMeshBuilder.Burns(b)) continue;
                    int turns;
                    Vector3 at;
                    float yaw;
                    WorldArt.Model m = ChunkMeshBuilder.FireModel(map, x, z, out turns, out at, out yaw);
                    List<Anchor> anchors = For(m);
                    if (anchors == null) continue;
                    int phase = (int)(MathUtil.Hash01(211u, x, z) * 16f);
                    float cy = Mathf.Cos(yaw), sy = Mathf.Sin(yaw);
                    for (int i = 0; i < anchors.Count; i++)
                    {
                        Anchor a = anchors[i];
                        Flame f = new Flame();
                        // Turned and swung as the model is (WorldArt.Emit).
                        Vector3 p = WorldArt.TurnQuarter(a.P, turns);
                        f.P = at + new Vector3(p.x * cy + p.z * sy, p.y, p.z * cy - p.x * sy);
                        f.W = a.W;
                        f.H = a.H;
                        f.Phase = phase + a.Offset;
                        f.Layer = a.Campfire ? EffectBatch.FlameCampfire : EffectBatch.FlameBrazier;
                        f.Seed = MathUtil.Hash01(223u, x, z) * 10f + i;
                        _flames.Add(f);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ lit windows

        void ScanGlows(float fx, float fz)
        {
            bool moved = Mathf.Abs(fx - _glowX) > 8f || Mathf.Abs(fz - _glowZ) > 8f;
            if (!moved && _glowBuildings == _world.BuildingVersion && _glowChunks == _world.ChunksLoaded && _glowCount == _world.Buildings.Count) return;
            _glowBuildings = _world.BuildingVersion;
            _glowChunks = _world.ChunksLoaded;
            _glowCount = _world.Buildings.Count;
            _glowX = fx;
            _glowZ = fz;
            _glows.Clear();
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                BuildingInfo b = _world.Buildings[i];
                if (b.Destroyed || !_world.FootprintLoaded(b)) continue;
                float cx = b.X + b.W * 0.5f, cz = b.Z + b.H * 0.5f;
                if (Mathf.Abs(cx - fx) > GlowRange + 10f || Mathf.Abs(cz - fz) > GlowRange + 10f) continue;
                WorldArt.BuildingPlacement p = _models.For(b);
                if (p == null) continue;
                List<GlowPoint> points = GlowsOf(p.Model);
                for (int k = 0; k < points.Count; k++)
                {
                    GlowPoint gp = points[k];
                    Glow g = new Glow();
                    g.N = WorldArt.PlaceDirection(p, gp.N);
                    g.P = WorldArt.PlacePoint(p, gp.P + gp.N * 0.08f);
                    // The workshop stock obscures the front windows. Never draw
                    // their camera-facing bloom through the boards.
                    if (b == HousePlan.Workshop(_world.Buildings))
                    {
                        Vector3 local = WorldArt.TurnQuarter(g.P - new Vector3(b.DoorX+.5f,0,b.DoorZ+.5f),
                            4-HouseStyle.Turns(b));
                        if ((local.x < -.42f && local.z < .25f) ||
                            (b.Style==HouseStyle.Ell && local.x>.45f && local.z<2f)) continue;
                    }
                    g.Size = Mathf.Clamp(0.75f + gp.Reach * 2.4f, 0.85f, 2.6f) * p.Scale;
                    // Window light leans warm whatever the glass is painted.
                    g.Col = new Color(Mathf.Lerp(gp.Col.x, 1f, 0.35f), Mathf.Lerp(gp.Col.y, 0.62f, 0.35f), Mathf.Lerp(gp.Col.z, 0.3f, 0.35f));
                    g.Seed = b.Id * 1.37f + k;
                    g.Switch = gp.Switch >= 0f ? gp.Switch : 0.5f;
                    _glows.Add(g);
                }
            }
        }

        /// <summary>
        /// A model's lit spots (worked out once a model): its triangles whose mask is green, and the windows WorldArt
        /// found painted on its texture, each placed where the middle of its box falls on the model, clustered.
        /// </summary>
        static List<GlowPoint> GlowsOf(WorldArt.Model m)
        {
            List<GlowPoint> list;
            if (_modelGlows.TryGetValue(m, out list)) return list;
            list = new List<GlowPoint>();
            _modelGlows[m] = list;
            Texture2D mask = m.Asset.Mask, tex = m.Asset.Texture;
            Color32[] mp = Pixels(mask), tp = Pixels(tex);
            if (mp == null) return list;
            int mw = mask.width, mh = mask.height;
            int tw = tp != null ? tex.width : 0, th = tp != null ? tex.height : 0;
            int[] t = m.T;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int ia = t[i], ib = t[i + 1], ic = t[i + 2];
                Vector2 ua = m.Uv[ia], ub = m.Uv[ib], uc = m.Uv[ic];
                Vector2 cu = (ua + ub + uc) / 3f;
                int hits = 0;
                if (Green(mp, mw, mh, cu)) hits++;
                if (Green(mp, mw, mh, Vector2.Lerp(cu, ua, 0.6f))) hits++;
                if (Green(mp, mw, mh, Vector2.Lerp(cu, ub, 0.6f))) hits++;
                if (Green(mp, mw, mh, Vector2.Lerp(cu, uc, 0.6f))) hits++;
                if (hits < 2) continue;
                Vector3 pa = m.P[ia], pb = m.P[ib], pc = m.P[ic];
                Vector3 cross = Vector3.Cross(pb - pa, pc - pa);
                float area = cross.magnitude * 0.5f;
                if (area < 1e-5f) continue;
                Vector3 n = (m.N[ia] + m.N[ib] + m.N[ic]).normalized;
                Vector3 centre = (pa + pb + pc) / 3f;
                Vector3 col = new Vector3(1f, 0.6f, 0.3f);
                if (tp != null)
                {
                    Color32 c = tp[Mathf.Clamp((int)(cu.y * th), 0, th - 1) * tw + Mathf.Clamp((int)(cu.x * tw), 0, tw - 1)];
                    col = new Vector3(c.r / 255f, c.g / 255f, c.b / 255f);
                }
                AddGlow(list, centre, n, col, area, Mathf.Sqrt(area) * 0.5f, WorldArt.WindowSwitch(tex, cu));
            }
            // Windows painted on big wall triangles (the homes) miss that test: each patch of window light is placed
            // where its middle falls on the model, on every face that shows it, as big as its box there.
            WorldArt.WindowsOf(tex, _windowBoxes, _windowSwitches);
            for (int w = 0; w < _windowBoxes.Count; w++)
            {
                Rect box = _windowBoxes[w];
                Vector2 mid = box.center;
                Vector3 col = LitColour(mp, mw, mh, tp, tw, th, box);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int ia = t[i], ib = t[i + 1], ic = t[i + 2];
                    Vector2 ua = m.Uv[ia], ub = m.Uv[ib], uc = m.Uv[ic];
                    float u, v;
                    if (!Inside(mid, ua, ub, uc, out u, out v)) continue;
                    Vector3 pa = m.P[ia], pb = m.P[ib], pc = m.P[ic];
                    float area = Vector3.Cross(pb - pa, pc - pa).magnitude * 0.5f;
                    float uvArea = Mathf.Abs((ub.x - ua.x) * (uc.y - ua.y) - (uc.x - ua.x) * (ub.y - ua.y)) * 0.5f;
                    if (area < 1e-5f || uvArea < 1e-9f) continue;
                    // Model units to a unit of uv, on this face.
                    float s = Mathf.Sqrt(area / uvArea);
                    float hw = box.width * 0.5f * s, hh = box.height * 0.5f * s;
                    Vector3 centre = pa + (pb - pa) * u + (pc - pa) * v;
                    Vector3 n = (m.N[ia] + m.N[ib] + m.N[ic]).normalized;
                    AddGlow(list, centre, n, col, 4f * hw * hh, Mathf.Sqrt(hw * hw + hh * hh), _windowSwitches[w]);
                }
            }
            // Specks (a glint of coals on a sill) are not worth a halo.
            list.RemoveAll(delegate (GlowPoint g) { return g.Weight < 0.004f; });
            return list;
        }

        /// <summary>
        /// Adds a lit spot (its middle, facing, colour, area, how far it reaches from its middle, and when it switches
        /// on) to the glow point it is part of (facing the same way, within half a tile), or as a new one.
        /// </summary>
        static void AddGlow(List<GlowPoint> list, Vector3 centre, Vector3 n, Vector3 col, float area, float extent, float switchAt)
        {
            GlowPoint near = null;
            for (int k = 0; k < list.Count; k++)
            {
                if (Vector3.Dot(list[k].N, n) > 0.5f && (list[k].P - centre).sqrMagnitude < 0.5f * 0.5f)
                {
                    near = list[k];
                    break;
                }
            }
            if (near == null)
            {
                if (list.Count >= 32) return;
                near = new GlowPoint();
                list.Add(near);
            }
            if (near.Switch < 0f) near.Switch = switchAt;
            float w0 = near.Weight, w1 = w0 + area;
            near.P = (near.P * w0 + centre * area) / w1;
            near.N = (near.N * w0 + n * area).normalized;
            near.Col = (near.Col * w0 + col * area) / w1;
            near.Weight = w1;
            near.Reach = Mathf.Max(near.Reach, (centre - near.P).magnitude + extent);
        }

        /// <summary>True when uv p lies in the triangle of uvs (a, b, c); u and v are how far it is towards b and c.</summary>
        static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c, out float u, out float v)
        {
            Vector2 e0 = b - a, e1 = c - a, e2 = p - a;
            float d = e0.x * e1.y - e1.x * e0.y;
            u = v = 0f;
            if (Mathf.Abs(d) < 1e-12f) return false;
            u = (e2.x * e1.y - e1.x * e2.y) / d;
            v = (e0.x * e2.y - e2.x * e0.y) / d;
            return u >= -1e-5f && v >= -1e-5f && u + v <= 1f + 1e-5f;
        }

        /// <summary>The texture's colour over the lit (green) mask pixels in a box of uv, or a warm orange.</summary>
        static Vector3 LitColour(Color32[] mp, int mw, int mh, Color32[] tp, int tw, int th, Rect box)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            if (tp != null)
            {
                int x0 = Mathf.Clamp((int)(box.xMin * mw), 0, mw - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(box.xMax * mw), x0 + 1, mw);
                int y0 = Mathf.Clamp((int)(box.yMin * mh), 0, mh - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(box.yMax * mh), y0 + 1, mh);
                for (int y = y0; y < y1; y++)
                {
                    for (int x = x0; x < x1; x++)
                    {
                        Color32 g = mp[y * mw + x];
                        if (g.g <= 140 || g.g <= g.r + 40) continue;
                        Color32 c = tp[Mathf.Min(th - 1, y * th / mh) * tw + Mathf.Min(tw - 1, x * tw / mw)];
                        sum += new Vector3(c.r, c.g, c.b);
                        count++;
                    }
                }
            }
            return count > 0 ? sum / (255f * count) : new Vector3(1f, 0.6f, 0.3f);
        }

        static bool Green(Color32[] px, int w, int h, Vector2 uv)
        {
            Color32 c = px[Mathf.Clamp((int)(uv.y * h), 0, h - 1) * w + Mathf.Clamp((int)(uv.x * w), 0, w - 1)];
            return c.g > 140 && c.g > c.r + 40;
        }

        static Color32[] Pixels(Texture2D t)
        {
            if (t == null) return null;
            Color32[] px;
            if (_pixels.TryGetValue(t, out px)) return px;
            try
            {
                px = t.GetPixels32();
            }
            catch (UnityException)
            {
                px = null;
            }
            _pixels[t] = px;
            return px;
        }

        /// <summary>Forgets the pixel copies read for finding windows (they are only needed once per model).</summary>
        public static void ReleasePixels()
        {
            _pixels.Clear();
        }

        // ------------------------------------------------------------------ a small JSON reader

        /// <summary>Just enough JSON for the fire anchors: objects, arrays, numbers, strings, true, false, null.</summary>
        sealed class MiniJson
        {
            readonly string _s;
            int _i;

            public MiniJson(string s)
            {
                _s = s;
            }

            public object Parse()
            {
                object v = Value();
                Skip();
                return v;
            }

            void Skip()
            {
                while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
            }

            object Value()
            {
                Skip();
                if (_i >= _s.Length) throw new System.FormatException("unexpected end");
                char c = _s[_i];
                if (c == '{') return Obj();
                if (c == '[') return Arr();
                if (c == '"') return Str();
                if (_s.Substring(_i).StartsWith("true")) { _i += 4; return true; }
                if (_s.Substring(_i).StartsWith("false")) { _i += 5; return false; }
                if (_s.Substring(_i).StartsWith("null")) { _i += 4; return null; }
                int start = _i;
                while (_i < _s.Length && "+-0123456789.eE".IndexOf(_s[_i]) >= 0) _i++;
                if (_i == start) throw new System.FormatException("unexpected '" + c + "'");
                return double.Parse(_s.Substring(start, _i - start), CultureInfo.InvariantCulture);
            }

            Dictionary<string, object> Obj()
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                _i++;
                Skip();
                if (_s[_i] == '}') { _i++; return d; }
                while (true)
                {
                    Skip();
                    string k = Str();
                    Skip();
                    if (_s[_i] != ':') throw new System.FormatException("expected ':'");
                    _i++;
                    d[k] = Value();
                    Skip();
                    if (_s[_i] == ',') { _i++; continue; }
                    if (_s[_i] == '}') { _i++; return d; }
                    throw new System.FormatException("expected ',' or '}'");
                }
            }

            List<object> Arr()
            {
                List<object> l = new List<object>();
                _i++;
                Skip();
                if (_s[_i] == ']') { _i++; return l; }
                while (true)
                {
                    l.Add(Value());
                    Skip();
                    if (_s[_i] == ',') { _i++; continue; }
                    if (_s[_i] == ']') { _i++; return l; }
                    throw new System.FormatException("expected ',' or ']'");
                }
            }

            string Str()
            {
                if (_s[_i] != '"') throw new System.FormatException("expected a string");
                _i++;
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                while (_s[_i] != '"')
                {
                    char c = _s[_i++];
                    if (c == '\\')
                    {
                        char e = _s[_i++];
                        switch (e)
                        {
                            case 'n': sb.Append('\n'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u': sb.Append((char)int.Parse(_s.Substring(_i, 4), NumberStyles.HexNumber)); _i += 4; break;
                            default: sb.Append(e); break;
                        }
                    }
                    else sb.Append(c);
                }
                _i++;
                return sb.ToString();
            }
        }
    }
}
