using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// The world art the game was built with: models for blocks and buildings and textures for the ground,
    /// made by the importer from files in Assets/HotW/Art/World (see the README).
    ///
    /// At start-up every world texture is packed into one atlas, so each terrain chunk still draws in a single
    /// call. Anything without art keeps its generated placeholder; with no world art at all the world is drawn
    /// exactly as before (Enabled is false and the plain World shader is used).
    /// </summary>
    public static class WorldArt
    {
        public const string ModelFolder = "HotW/WorldArt/Models";
        public const string GroundFolder = "HotW/WorldArt/Ground";
        public const int MaxAtlasSize = 4096;
        /// <summary>Models with more vertices than this are skipped (a mesh holds at most 65,535).</summary>
        public const int MaxModelVertices = 30000;

        /// <summary>True when there is any world art: the world then uses the WorldArt shader.</summary>
        public static bool Enabled;
        /// <summary>The white block in the atlas that untextured geometry samples.</summary>
        public static Vector4 WhiteRect = new Vector4(0f, 0f, 1f, 1f);
        public static Texture2D Atlas;
        public static Texture2D MaskAtlas;
        public static Texture2D BlendTexture;
        public static int ModelCount;
        public static int GroundCount;

        static bool _ready;

        /// <summary>A model ready to place: the asset's Scale, Offset and QuarterTurns are already applied.</summary>
        public sealed class Model
        {
            public string Key;
            public WorldModel Asset;
            public Vector3[] P;
            public Vector3[] N;
            public Vector2[] Uv;
            public Color32[] Col;
            public int[] T;
            public Vector4 Rect;
            public bool Sun;
            public WorldModel.TurnMode Turn;
            public float Scale;
            public Vector3 Offset;
            public int Quarter;

            /// <summary>Top surface height at a point in this model's placed space (tiles from its origin).</summary>
            public float HeightAt(float x, float z)
            {
                Vector3 q = TurnQuarter(new Vector3(x, 0f, z), (4 - Quarter) & 3);
                return Asset.HeightAt((q.x - Offset.x) / Scale, (q.z - Offset.z) / Scale) * Scale + Offset.y;
            }
        }

        /// <summary>Where a building's model goes: turned and mirrored so its door lands on the building's door tile.</summary>
        public sealed class BuildingPlacement
        {
            public Model Model;
            public Vector3 Origin;
            public int Turns;
            public bool MirrorX, MirrorZ;
        }

        sealed class Choice
        {
            public List<Model> Variants;
            public bool Piece;
        }

        static readonly Dictionary<string, List<Model>> _models = new Dictionary<string, List<Model>>();
        static readonly Dictionary<int, Choice> _blockChoices = new Dictionary<int, Choice>();
        static readonly bool[] _blockHasArt = new bool[BlockType.Count];
        static readonly WorldGround[] _ground = new WorldGround[GroundType.Count];
        static readonly Vector4[] _groundRect = new Vector4[GroundType.Count];

        // ------------------------------------------------------------------ names

        static readonly string[] BlockKeys = BuildBlockKeys();
        static readonly string[] GroundKeys = { "void", "grass", "dirt", "sand", "snow", "ash", "mud", "blight", "stone", "woodfloor", "water", "road" };
        public const int PieceNone = 0, PiecePost = 1, PieceEnd = 2, PieceStraight = 3, PieceCorner = 4, PieceTee = 5, PieceCross = 6;
        public static readonly string[] PieceNames = { null, "post", "end", "straight", "corner", "tee", "cross" };

        static string[] BuildBlockKeys()
        {
            string[] k = new string[BlockType.Count];
            k[BlockType.StoneWall] = "stonewall";
            k[BlockType.Boulder] = "boulder";
            k[BlockType.Tree] = "tree";
            k[BlockType.Stump] = "stump";
            k[BlockType.LumberWall] = "lumberwall";
            k[BlockType.Door] = "door";
            k[BlockType.Torch] = "torch";
            k[BlockType.BaseWall] = "basewall";
            k[BlockType.BuildingWall] = "buildingwall";
            k[BlockType.BuildingDoor] = "buildingdoor";
            k[BlockType.InteriorWall] = "interiorwall";
            k[BlockType.InteriorExit] = "interiorexit";
            k[BlockType.CrackedWall] = "crackedwall";
            k[BlockType.MetalWall] = "metalwall";
            k[BlockType.Hedge] = "hedge";
            k[BlockType.Lamppost] = "lamppost";
            k[BlockType.Crate] = "crate";
            k[BlockType.Table] = "table";
            k[BlockType.SawBench] = "sawbench";
            k[BlockType.Pillar] = "pillar";
            k[BlockType.Rubble] = "rubble";
            k[BlockType.Bed] = "bed";
            return k;
        }

        /// <summary>The file name stem for a block's models, e.g. "basewall"; null for empty tiles.</summary>
        public static string BlockKey(byte block)
        {
            return block < BlockKeys.Length ? BlockKeys[block] : null;
        }

        public static string GroundKey(byte ground)
        {
            return ground < GroundKeys.Length ? GroundKeys[ground] : null;
        }

        /// <summary>The ground type a name such as "grass" means, or -1.</summary>
        public static int GroundOf(string key)
        {
            for (int i = 0; i < GroundKeys.Length; i++)
                if (GroundKeys[i] == key) return i;
            return -1;
        }

        /// <summary>The file name stem for a kind of building's model, e.g. "building_medic".</summary>
        public static string BuildingKey(byte kind)
        {
            return "building_" + BuildingKind.Name(kind).ToLowerInvariant();
        }

        /// <summary>Where grounds meet, the higher priority spills over the lower (settable on each ground asset).</summary>
        public static int DefaultPriority(int ground)
        {
            switch (ground)
            {
                case GroundType.Dirt: return 10;
                case GroundType.Mud: return 20;
                case GroundType.Sand: return 30;
                case GroundType.Ash: return 40;
                case GroundType.Grass: return 50;
                case GroundType.Snow: return 60;
                case GroundType.Blight: return 70;
                case GroundType.Road: return 80;
                case GroundType.Stone: return 90;
                case GroundType.WoodFloor: return 100;
                default: return 0;
            }
        }

        /// <summary>Natural grounds spill over their neighbours with ragged edges; roads, paving and floors keep straight edges.</summary>
        public static bool DefaultBlend(int ground)
        {
            switch (ground)
            {
                case GroundType.Grass:
                case GroundType.Dirt:
                case GroundType.Sand:
                case GroundType.Snow:
                case GroundType.Ash:
                case GroundType.Mud:
                case GroundType.Blight:
                    return true;
                default:
                    return false;
            }
        }

        // ------------------------------------------------------------------ loading

        public static void Init()
        {
            if (_ready) return;
            _ready = true;
            WorldModel[] models = Resources.LoadAll<WorldModel>(ModelFolder);
            WorldGround[] grounds = Resources.LoadAll<WorldGround>(GroundFolder);

            WorldGround blend = null;
            List<Texture2D> textures = new List<Texture2D>();
            Dictionary<Texture2D, Texture2D> masks = new Dictionary<Texture2D, Texture2D>();
            for (int i = 0; i < models.Length; i++)
            {
                WorldModel m = models[i];
                if (m == null || m.Texture == null) continue;
                if (!textures.Contains(m.Texture)) textures.Add(m.Texture);
                if (m.Mask != null && !masks.ContainsKey(m.Texture)) masks[m.Texture] = m.Mask;
            }
            for (int i = 0; i < grounds.Length; i++)
            {
                WorldGround g = grounds[i];
                if (g == null || g.Texture == null) continue;
                if (g.Key == "blend")
                {
                    blend = g;
                    continue;
                }
                int type = GroundOf(g.Key);
                if (type <= GroundType.Void) continue;
                _ground[type] = g;
                if (!textures.Contains(g.Texture)) textures.Add(g.Texture);
                GroundCount++;
            }

            Dictionary<Texture2D, Vector4> rects = BuildAtlas(textures, masks);
            for (int i = 0; i < _ground.Length; i++)
            {
                Vector4 r;
                if (_ground[i] != null && rects.TryGetValue(_ground[i].Texture, out r)) _groundRect[i] = r;
                else if (_ground[i] != null)
                {
                    _ground[i] = null;
                    GroundCount--;
                }
            }
            for (int i = 0; i < models.Length; i++) AddModel(models[i], rects);
            foreach (List<Model> list in _models.Values) list.Sort(CompareVariant);
            foreach (string key in _models.Keys)
                for (int b = 0; b < BlockKeys.Length; b++)
                    if (BlockKeys[b] != null && (key == BlockKeys[b] || key.StartsWith(BlockKeys[b] + "_"))) _blockHasArt[b] = true;

            BlendTexture = blend != null ? blend.Texture : BuildBlendNoise();
            BlendTexture.wrapMode = TextureWrapMode.Repeat;
            BlendTexture.filterMode = FilterMode.Point;
            float blendTiles = blend != null ? blend.Tiles : 4f;

            Enabled = ModelCount > 0 || GroundCount > 0;
            Shader.SetGlobalTexture("_HotWAtlas", Atlas);
            Shader.SetGlobalTexture("_HotWMaskAtlas", MaskAtlas);
            Shader.SetGlobalTexture("_HotWBlendTex", BlendTexture);
            Shader.SetGlobalFloat("_HotWBlendScale", 1f / Mathf.Max(0.25f, blendTiles));
            if (Enabled)
                Debug.Log("HotW: world art: " + ModelCount + " model(s), " + GroundCount + " ground texture(s), atlas " + Atlas.width + "x" + Atlas.height);
        }

        static void AddModel(WorldModel w, Dictionary<Texture2D, Vector4> rects)
        {
            if (w == null || w.Positions == null || w.Positions.Length == 0 || w.Triangles == null || w.Triangles.Length < 3) return;
            string key = (string.IsNullOrEmpty(w.Key) ? w.name : w.Key).ToLowerInvariant();
            int n = w.Positions.Length;
            if (n > MaxModelVertices)
            {
                Debug.LogWarning("HotW: world model '" + key + "' has " + n + " vertices; the most a world model may have is " + MaxModelVertices + ". It is skipped.");
                return;
            }
            Model m = new Model();
            m.Key = key;
            m.Asset = w;
            m.Scale = w.Scale > 0f ? w.Scale : 1f;
            m.Offset = w.Offset;
            m.Quarter = w.QuarterTurns & 3;
            m.Sun = w.SunShading;
            m.Turn = w.Turn;
            m.P = new Vector3[n];
            m.N = new Vector3[n];
            m.Uv = new Vector2[n];
            bool normals = w.Normals != null && w.Normals.Length == n;
            bool uvs = w.Uvs != null && w.Uvs.Length == n;
            bool inside = true;
            for (int i = 0; i < n && uvs; i++)
            {
                Vector2 u = w.Uvs[i];
                if (u.x < -0.001f || u.y < -0.001f || u.x > 1.001f || u.y > 1.001f) inside = false;
            }
            Vector3 mirror = new Vector3(w.MirrorX ? -1f : 1f, 1f, 1f);
            for (int i = 0; i < n; i++)
            {
                m.P[i] = TurnQuarter(Vector3.Scale(w.Positions[i], mirror) * m.Scale + m.Offset, m.Quarter);
                m.N[i] = normals ? TurnQuarter(Vector3.Scale(w.Normals[i], mirror), m.Quarter).normalized : Vector3.up;
                Vector2 uv = uvs ? w.Uvs[i] : new Vector2(0.5f, 0.5f);
                // UVs inside 0..1 never wrap: keep an edge at 1 on the texture's last pixel instead of its first.
                if (inside) uv = new Vector2(Mathf.Clamp(uv.x, 0f, 0.99998f), Mathf.Clamp(uv.y, 0f, 0.99998f));
                m.Uv[i] = uv;
            }
            m.Col = w.Colors != null && w.Colors.Length == n ? w.Colors : null;
            m.T = w.Triangles;
            if (w.MirrorX != w.FlipFaces)
            {
                // Mirroring turns faces inside out, as does Flip Faces; doing one of them reverses every triangle.
                m.T = new int[w.Triangles.Length];
                for (int i = 0; i + 2 < m.T.Length; i += 3)
                {
                    m.T[i] = w.Triangles[i];
                    m.T[i + 1] = w.Triangles[i + 2];
                    m.T[i + 2] = w.Triangles[i + 1];
                }
            }
            Vector4 r;
            m.Rect = w.Texture != null && rects.TryGetValue(w.Texture, out r) ? r : WhiteRect;

            string stem;
            VariantNumber(key, out stem);
            List<Model> list;
            if (!_models.TryGetValue(stem, out list))
            {
                list = new List<Model>();
                _models[stem] = list;
            }
            list.Add(m);
            ModelCount++;
        }

        /// <summary>"tree_v2" is variant 2 of "tree"; "tree" itself is variant 1.</summary>
        static int VariantNumber(string key, out string stem)
        {
            stem = key;
            int at = key.LastIndexOf("_v");
            if (at <= 0 || at + 2 >= key.Length) return 1;
            int n = 0;
            for (int i = at + 2; i < key.Length; i++)
            {
                char c = key[i];
                if (c < '0' || c > '9') return 1;
                n = n * 10 + (c - '0');
            }
            stem = key.Substring(0, at);
            return n;
        }

        static int CompareVariant(Model a, Model b)
        {
            string s;
            return VariantNumber(a.Key, out s).CompareTo(VariantNumber(b.Key, out s));
        }

        // ------------------------------------------------------------------ atlas

        static Dictionary<Texture2D, Vector4> BuildAtlas(List<Texture2D> textures, Dictionary<Texture2D, Texture2D> masks)
        {
            Dictionary<Texture2D, Vector4> rects = new Dictionary<Texture2D, Vector4>();
            Texture2D white = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color32[] wpx = new Color32[16];
            for (int i = 0; i < wpx.Length; i++) wpx[i] = new Color32(255, 255, 255, 255);
            white.SetPixels32(wpx);
            white.Apply(false, false);

            List<Texture2D> pack = new List<Texture2D>();
            pack.Add(white);
            for (int i = 0; i < textures.Count; i++)
            {
                if (Readable(textures[i])) pack.Add(textures[i]);
                else Debug.LogError("HotW: world texture '" + textures[i].name + "' is not readable. Re-import it with HotW > Art > Reimport World Art.");
            }

            Atlas = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            Rect[] packed = pack.Count > 1 ? Atlas.PackTextures(pack.ToArray(), 2, MaxAtlasSize, false) : null;
            if (packed == null)
            {
                Object.Destroy(Atlas);
                Atlas = white;
                packed = new Rect[] { new Rect(0f, 0f, 1f, 1f) };
            }
            Atlas.filterMode = FilterMode.Point;
            Atlas.wrapMode = TextureWrapMode.Clamp;
            Atlas.anisoLevel = 0;
            WhiteRect = ToVector(packed[0]);
            bool shrunk = false;
            for (int i = 1; i < pack.Count; i++)
            {
                rects[pack[i]] = ToVector(packed[i]);
                if (Mathf.RoundToInt(packed[i].width * Atlas.width) < pack[i].width) shrunk = true;
            }
            if (shrunk)
                Debug.LogWarning("HotW: the world textures do not fit in a " + MaxAtlasSize + "x" + MaxAtlasSize + " atlas, so they were shrunk. Use smaller or fewer textures.");

            MaskAtlas = BuildMaskAtlas(pack, packed, masks);
            if (Atlas != white) Atlas.Apply(false, true);
            return rects;
        }

        static Texture2D BuildMaskAtlas(List<Texture2D> pack, Rect[] packed, Dictionary<Texture2D, Texture2D> masks)
        {
            int aw = Atlas.width, ah = Atlas.height;
            bool any = false;
            for (int i = 1; i < pack.Count; i++) any |= masks.ContainsKey(pack[i]);
            Texture2D t = new Texture2D(any ? aw : 4, any ? ah : 4, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[t.width * t.height];
            Color32 black = new Color32(0, 0, 0, 255);
            for (int i = 0; i < px.Length; i++) px[i] = black;
            if (any)
            {
                for (int i = 1; i < pack.Count; i++)
                {
                    Texture2D mask;
                    if (!masks.TryGetValue(pack[i], out mask) || mask == null) continue;
                    if (!Readable(mask))
                    {
                        Debug.LogError("HotW: world mask '" + mask.name + "' is not readable. Re-import it with HotW > Art > Reimport World Art.");
                        continue;
                    }
                    Color32[] src = mask.GetPixels32();
                    int sw = mask.width, sh = mask.height;
                    int x0 = Mathf.RoundToInt(packed[i].x * aw), y0 = Mathf.RoundToInt(packed[i].y * ah);
                    int w = Mathf.RoundToInt(packed[i].width * aw), h = Mathf.RoundToInt(packed[i].height * ah);
                    for (int y = 0; y < h; y++)
                    {
                        int ty = y0 + y;
                        if (ty < 0 || ty >= ah) continue;
                        int sy = Mathf.Min(sh - 1, y * sh / Mathf.Max(1, h));
                        for (int x = 0; x < w; x++)
                        {
                            int tx = x0 + x;
                            if (tx < 0 || tx >= aw) continue;
                            int sx = Mathf.Min(sw - 1, x * sw / Mathf.Max(1, w));
                            px[ty * aw + tx] = src[sy * sw + sx];
                        }
                    }
                }
            }
            t.SetPixels32(px);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.Apply(false, true);
            return t;
        }

        static bool Readable(Texture2D t)
        {
            try
            {
                t.GetPixel(0, 0);
                return true;
            }
            catch (UnityException)
            {
                return false;
            }
        }

        static Vector4 ToVector(Rect r)
        {
            return new Vector4(r.x, r.y, r.width, r.height);
        }

        /// <summary>Smooth tileable noise for ragged ground edges (64 pixels over 4 tiles) when there is no ground_blend.png.</summary>
        static Texture2D BuildBlendNoise()
        {
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float v = 0.65f * Noise(x, y, 8, 131u) + 0.35f * Noise(x, y, 16, 137u);
                    byte b = (byte)(Mathf.Clamp01(v) * 255f);
                    px[y * n + x] = new Color32(b, b, b, 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static float Noise(int x, int y, int cells, uint seed)
        {
            const int n = 64;
            float fx = x * cells / (float)n, fy = y * cells / (float)n;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float a = MathUtil.Hash01(seed, x0 % cells, y0 % cells);
            float b = MathUtil.Hash01(seed, (x0 + 1) % cells, y0 % cells);
            float c = MathUtil.Hash01(seed, x0 % cells, (y0 + 1) % cells);
            float d = MathUtil.Hash01(seed, (x0 + 1) % cells, (y0 + 1) % cells);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        // ------------------------------------------------------------------ ground

        public static bool GroundTextured(byte g)
        {
            return g < _ground.Length && _ground[g] != null;
        }

        public static Vector4 GroundRect(byte g)
        {
            return _groundRect[g];
        }

        public static float GroundTiles(byte g)
        {
            return _ground[g] != null ? _ground[g].Tiles : 1f;
        }

        public static int GroundPriority(byte g)
        {
            if (g >= _ground.Length) return 0;
            return _ground[g] != null ? _ground[g].Priority : DefaultPriority(g);
        }

        /// <summary>True when this ground has a texture and spills over lower-priority neighbours.</summary>
        public static bool GroundSpills(byte g)
        {
            return g < _ground.Length && _ground[g] != null && _ground[g].BlendEdges && g != GroundType.Water && g != GroundType.Void;
        }

        // ------------------------------------------------------------------ blocks

        /// <summary>True when any model exists for this block (plain, piece, faction, ground or variant).</summary>
        public static bool BlockHasArt(byte block)
        {
            return block < _blockHasArt.Length && _blockHasArt[block];
        }

        /// <summary>
        /// The model variants for a block, most specific name first: the wall piece if one is asked for
        /// (falling back to the plain block), each tried as name_faction, name_ground and name. Null if none.
        /// </summary>
        public static List<Model> BlockModels(byte block, int piece, int faction, byte ground, out bool usedPiece)
        {
            int key = block | (piece << 8) | ((faction & 15) << 12) | ((ground & 31) << 16);
            Choice c;
            if (!_blockChoices.TryGetValue(key, out c))
            {
                c = new Choice();
                string stem = BlockKey(block);
                if (stem != null)
                {
                    if (piece > PieceNone)
                    {
                        c.Variants = Candidates(stem + "_" + PieceNames[piece], faction, ground);
                        c.Piece = c.Variants != null;
                    }
                    if (c.Variants == null) c.Variants = Candidates(stem, faction, ground);
                }
                _blockChoices[key] = c;
            }
            usedPiece = c.Piece;
            return c.Variants;
        }

        static List<Model> Candidates(string name, int faction, byte ground)
        {
            List<Model> v;
            if (faction > 0 && _models.TryGetValue(name + "_" + faction, out v)) return v;
            string g = GroundKey(ground);
            if (g != null && _models.TryGetValue(name + "_" + g, out v)) return v;
            return _models.TryGetValue(name, out v) ? v : null;
        }

        /// <summary>One variant, the same one every time for the same tile.</summary>
        public static Model Pick(List<Model> variants, int x, int z)
        {
            if (variants.Count == 1) return variants[0];
            int i = (int)(MathUtil.Hash01(149u, x, z) * variants.Count);
            return variants[Mathf.Clamp(i, 0, variants.Count - 1)];
        }

        // ------------------------------------------------------------------ buildings

        /// <summary>
        /// The model for a building, or null. Models are made with the door facing south. A north door uses the
        /// same model mirrored front to back; an east or west door uses the "_end" model (door on a short side)
        /// turned, and mirrored for west, unless a model made for that side ("_north", "_east", "_west") exists.
        /// </summary>
        public static BuildingPlacement ResolveBuilding(BuildingInfo b)
        {
            if (ModelCount == 0) return null;
            string kind = BuildingKey(b.Kind);
            int f = b.Faction;
            int dx = b.OutX - b.DoorX, dz = b.OutZ - b.DoorZ;
            BuildingPlacement p = new BuildingPlacement();
            p.Origin = new Vector3(b.X + b.W * 0.5f, 0f, b.Z + b.H * 0.5f);
            List<Model> v;
            if (dz > 0)
            {
                v = Named(kind + "_north", f);
                if (v == null)
                {
                    v = Named(kind, f);
                    p.MirrorZ = true;
                }
            }
            else if (dx > 0)
            {
                v = Named(kind + "_east", f);
                if (v == null)
                {
                    v = Named(kind + "_end", f);
                    p.Turns = 3;
                }
            }
            else if (dx < 0)
            {
                v = Named(kind + "_west", f);
                if (v == null)
                {
                    v = Named(kind + "_end", f);
                    p.Turns = 3;
                    p.MirrorX = true;
                }
            }
            else
            {
                v = Named(kind, f);
            }
            if (v == null) return null;
            p.Model = Pick(v, b.Id, 7);
            return p;
        }

        static List<Model> Named(string name, int faction)
        {
            List<Model> v;
            if (faction > 0 && _models.TryGetValue(name + "_" + faction, out v)) return v;
            return _models.TryGetValue(name, out v) ? v : null;
        }

        /// <summary>The top of a building's model above a point on its footprint (flames sit on it).</summary>
        public static float RoofHeight(BuildingPlacement p, float x, float z)
        {
            Vector3 v = new Vector3(x - p.Origin.x, 0f, z - p.Origin.z);
            if (p.MirrorX) v.x = -v.x;
            if (p.MirrorZ) v.z = -v.z;
            v = TurnQuarter(v, (4 - p.Turns) & 3);
            return p.Model.HeightAt(v.x, v.z);
        }

        // ------------------------------------------------------------------ placing models

        /// <summary>Quarter turns clockwise seen from above: one turn takes north (+z) to east (+x).</summary>
        public static Vector3 TurnQuarter(Vector3 v, int turns)
        {
            switch (turns & 3)
            {
                case 1: return new Vector3(v.z, v.y, -v.x);
                case 2: return new Vector3(-v.x, v.y, -v.z);
                case 3: return new Vector3(-v.z, v.y, v.x);
                default: return v;
            }
        }

        const float ShadeTop = 1f, ShadeBottom = 0.5f, ShadeSouth = 0.84f, ShadeEast = 0.74f, ShadeWest = 0.68f, ShadeNorth = 0.6f;

        /// <summary>The fixed sun the placeholder blocks are shaded with, for any surface direction.</summary>
        static float SunShade(Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            float sum = ax + ay + az;
            if (sum < 0.0001f) return 1f;
            float s = ay * (n.y >= 0f ? ShadeTop : ShadeBottom) + ax * (n.x >= 0f ? ShadeEast : ShadeWest) + az * (n.z >= 0f ? ShadeNorth : ShadeSouth);
            return s / sum;
        }

        /// <summary>Sides darken towards the ground, as the placeholder blocks do.</summary>
        static float Contact(Vector3 n, float y)
        {
            float side = 1f - Mathf.Max(n.y, 0f);
            return Mathf.Lerp(1f, Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(y / 0.6f)), side);
        }

        /// <summary>
        /// Writes a model into a buffer at origin, turned by quarter turns and then mirrored. tint is the faction
        /// colour for the red parts of its mask; shade darkens it all (a burning building chars).
        /// </summary>
        public static void Emit(GeometryBuffer g, Model m, Vector3 origin, int turns, bool mirrorX, bool mirrorZ, Color tint, float shade)
        {
            int n = m.P.Length;
            g.Reserve(n);
            Vector4 extra = new Vector4(tint.r, tint.g, tint.b, 1f);
            int first = -1;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = TurnQuarter(m.P[i], turns);
                Vector3 nr = TurnQuarter(m.N[i], turns);
                if (mirrorX)
                {
                    p.x = -p.x;
                    nr.x = -nr.x;
                }
                if (mirrorZ)
                {
                    p.z = -p.z;
                    nr.z = -nr.z;
                }
                float k = shade;
                if (m.Sun) k *= SunShade(nr) * Contact(nr, p.y);
                Color32 c = m.Col != null ? m.Col[i] : new Color32(255, 255, 255, 255);
                Color32 vc = new Color32((byte)Mathf.Min(255f, c.r * k), (byte)Mathf.Min(255f, c.g * k), (byte)Mathf.Min(255f, c.b * k), 255);
                int index = g.Vertex(origin + p, vc, m.Uv[i], m.Rect, extra);
                if (i == 0) first = index;
            }
            bool flip = mirrorX != mirrorZ;
            int[] t = m.T;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                if (flip) g.Triangle(first + t[i], first + t[i + 2], first + t[i + 1]);
                else g.Triangle(first + t[i], first + t[i + 1], first + t[i + 2]);
            }
        }
    }

    /// <summary>Which of one world's buildings have models, and where those go (worked out once per building).</summary>
    public sealed class BuildingModels
    {
        readonly Dictionary<int, WorldArt.BuildingPlacement> _cache = new Dictionary<int, WorldArt.BuildingPlacement>();

        /// <summary>The building's model placement, or null when it is drawn from its tiles and a generated roof.</summary>
        public WorldArt.BuildingPlacement For(BuildingInfo b)
        {
            if (b == null || WorldArt.ModelCount == 0) return null;
            WorldArt.BuildingPlacement p;
            if (!_cache.TryGetValue(b.Id, out p))
            {
                p = WorldArt.ResolveBuilding(b);
                _cache[b.Id] = p;
            }
            return p;
        }
    }
}
