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
    /// call. Anything without art keeps its generated placeholder: blocks their coloured shapes, grounds a texture
    /// made by GroundPlaceholders. Grounds therefore always have textures, so the world always uses the WorldArt
    /// shader; the plain World shader is only a fallback if the atlas cannot be made.
    ///
    /// Walls the game shapes itself (rock, and any ruin wall or hedge with no model) can have a surface texture:
    /// stonewall.png and so on, which their faces repeat across (see ChunkMeshBuilder.Walls.cs).
    /// </summary>
    public static class WorldArt
    {
        public const string ModelFolder = "HotW/WorldArt/Models";
        public const string GroundFolder = "HotW/WorldArt/Ground";
        public const string SurfaceFolder = "HotW/WorldArt/Surfaces";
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
        public static Texture2D DitherTexture;
        public static int ModelCount;
        /// <summary>Grounds with a texture: from art, or made by the game (GroundPlaceholders) when there is none.</summary>
        public static int GroundCount;
        /// <summary>How many of those textures the game made itself.</summary>
        public static int MadeGroundCount;

        static bool _ready;

        /// <summary>
        /// The water's animation: a sheet of frames (westwood_water.png in Resources/HotW/Effects, laid out as
        /// westwood_water.txt says) that every water tile steps through together. Null when there is none, and the
        /// water keeps its still ground texture (which is also the sheet's first frame).
        /// </summary>
        public static Texture2D WaterSheet;
        static int _waterColumns = 4, _waterRows = 4, _waterFrameSize = 256, _waterFrames = 16;
        static float _waterFps = 5f;
        static int _waterFrame = -1;

        /// <summary>True when water tiles draw from the animated sheet (ChunkMeshBuilder flags them).</summary>
        public static bool WaterAnimated { get { return WaterSheet != null; } }

        /// <summary>Along a shore, how far past the land's edge a band of mud reaches into the water (tiles).</summary>
        public const float ShoreBand = 0.13f;
        /// <summary>How dark the shore's mud is: the dirt texture times this.</summary>
        public const float ShoreDarkness = 0.6f;

        /// <summary>How far above a model's lowest point still counts as its foot (tiles): see Model.Foot.</summary>
        public const float FootSlice = 0.3f;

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
            Vector4 _foot, _base;
            bool _footKnown;

            /// <summary>
            /// The box the model stands on, in its placed space: the middle (x, and z in y) and half sizes (z, w) of
            /// its points within FootSlice of its lowest one. Props' contact shadows are drawn round it.
            /// </summary>
            public Vector4 Foot
            {
                get
                {
                    FindFoot();
                    return _foot;
                }
            }

            /// <summary>
            /// As Foot, but only the points within a quarter of the model's height of its lowest one (FootSlice at
            /// most): the dense base of a low, see-through model such as a bush, without the twigs splayed out
            /// just above it.
            /// </summary>
            public Vector4 Base
            {
                get
                {
                    FindFoot();
                    return _base;
                }
            }

            void FindFoot()
            {
                if (_footKnown) return;
                _footKnown = true;
                if (P == null || P.Length == 0) return;
                float low = float.MaxValue, high = float.MinValue;
                for (int i = 0; i < P.Length; i++)
                {
                    low = Mathf.Min(low, P[i].y);
                    high = Mathf.Max(high, P[i].y);
                }
                _foot = Box(low + FootSlice);
                _base = Box(low + Mathf.Min(FootSlice, (high - low) * 0.25f));
            }

            Vector4 Box(float top)
            {
                float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
                for (int i = 0; i < P.Length; i++)
                {
                    Vector3 p = P[i];
                    if (p.y > top) continue;
                    x0 = Mathf.Min(x0, p.x);
                    x1 = Mathf.Max(x1, p.x);
                    z0 = Mathf.Min(z0, p.z);
                    z1 = Mathf.Max(z1, p.z);
                }
                return new Vector4((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, (x1 - x0) * 0.5f, (z1 - z0) * 0.5f);
            }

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
            /// <summary>1 for a building's own model; a stand-in model is scaled to fill the footprint.</summary>
            public float Scale = 1f;
            /// <summary>True when the model is the "_end" one (door on a short side), whose art notes use their own frame.</summary>
            public bool End;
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
        static readonly WorldGround[] _surface = new WorldGround[BlockType.Count];
        static readonly Vector4[] _surfaceRect = new Vector4[BlockType.Count];

        /// <summary>
        /// How far (in cover, 0..1, so in tiles) a ground that spills onto another fades either side of its edge,
        /// thinning out in clumps and speckles until it is gone, so it blends into the other ground instead of
        /// cutting off (on ground you cannot walk on, such as water, 40% of this, so shores stay crisp).
        /// </summary>
        public const float BlendSoftness = 0.45f;

        /// <summary>
        /// How much a spilling ground's own detail decides which of its pixels reach furthest: its bright parts
        /// (blades, pebbles, stones) outlast its dark gaps, so the fade follows the texture (0: random clumps only).
        /// </summary>
        public const float BlendRelief = 0.8f;

        /// <summary>
        /// Lit windows: how many pixels past a building's lit mask the glow painted round it is looked for (through
        /// dark grille bars too), so the whole window goes dark by day, not only its brightest pixels.
        /// </summary>
        public const int WindowReach = 8;

        /// <summary>
        /// Lit windows: patches of window light at most this many pixels apart (in a 512 mask) are one window and
        /// switch on together: the panes either side of a pale rail or frame, and windows side by side.
        /// </summary>
        public const int WindowJoin = 6;

        /// <summary>One window of a building's texture (mask pixels) and when in the dusk it switches on.</summary>
        struct WindowBox
        {
            public int X0, Y0, X1, Y1;
            public float At;
        }

        sealed class WindowMap
        {
            public int W, H;
            public readonly List<WindowBox> Boxes = new List<WindowBox>();
        }

        static readonly Dictionary<Texture2D, WindowMap> _windows = new Dictionary<Texture2D, WindowMap>();

        // ------------------------------------------------------------------ names

        static readonly string[] BlockKeys = BuildBlockKeys();
        static readonly string[] GroundKeys = { "void", "grass", "dirt", "sand", "snow", "ash", "mud", "blight", "stone", "woodfloor", "water", "road", "lawn" };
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
            k[BlockType.RuinWall] = "ruinwall";
            k[BlockType.Well] = "well";
            k[BlockType.Campfire] = "campfire";
            k[BlockType.Fence] = "fence";
            k[BlockType.Barn] = "barn";
            k[BlockType.Shack] = "shack";
            k[BlockType.Sedge] = "sedge";
            k[BlockType.BinBag] = "binbag";
            k[BlockType.Mailbox] = "mailbox";
            k[BlockType.WheelieBin] = "wheeliebin";
            k[BlockType.Drum] = "drum";
            k[BlockType.FireDrum] = "firedrum";
            k[BlockType.Chair] = "chair";
            k[BlockType.CurbBag] = "curbbag";
            k[BlockType.Car] = "car";
            k[BlockType.ChainLink] = "chainlink";
            k[BlockType.ChainLinkEnd] = "chainlinkend";
            return k;
        }

        /// <summary>
        /// Models that go by names of their own (the Wicked's kerbside kit, cars and chain-link, named as the art
        /// agent made them): every model of every name listed is one of the block's variants, picked per tile, and
        /// they are tried before the block's own name. Null for most blocks.
        /// </summary>
        static readonly string[][] Aliases = BuildAliases();

        static string[][] BuildAliases()
        {
            string[][] a = new string[BlockType.Count][];
            a[BlockType.Mailbox] = new[] { "wicked_curb_post", "wicked_curb_flag", "wicked_curb_sandbrick", "wicked_curb_redbrick" };
            a[BlockType.WheelieBin] = new[] { "wicked_curb_bin", "wicked_curb_bin_ajar" };
            a[BlockType.Drum] = new[] { "wicked_curb_drum", "wicked_curb_drum_open" };
            a[BlockType.FireDrum] = new[] { "wicked_curb_drum_fire" };
            a[BlockType.Chair] = new[] { "wicked_curb_chair" };
            a[BlockType.CurbBag] = new[] { "wicked_curb_bag", "wicked_curb_bag_squat" };
            // Each pair is a truck or SUV followed by a passenger car (Scenery.SecondModel).
            a[BlockType.Car] = new[] { "wicked_c1500_1995", "wicked_camry_1999", "wicked_cherokee_1996",
                "wicked_mustang_1992", "wicked_dodge_1980", "wicked_montecarlo_1977",
                "wreck_ram", "wreck_monte" };
            a[BlockType.ChainLink] = new[] { "wicked_chainlink", "wicked_chainlink_sag", "wicked_chainlink_torn" };
            a[BlockType.ChainLinkEnd] = new[] { "wicked_chainlink_return" };
            return a;
        }

        /// <summary>The post a chain-link section stands at its free end (each section brings its own start post).</summary>
        public const string ChainLinkPost = "wicked_chainlink_post";

        /// <summary>Every model of a block's other names (Aliases), or null.</summary>
        static List<Model> AliasModels(byte block)
        {
            string[] names = block < Aliases.Length ? Aliases[block] : null;
            if (names == null) return null;
            List<Model> all = null;
            for (int i = 0; i < names.Length; i++)
            {
                List<Model> v;
                if (!_models.TryGetValue(names[i], out v)) continue;
                if (all == null) all = new List<Model>();
                all.AddRange(v);
            }
            return all;
        }

        /// <summary>
        /// Another name a block's models go by, tried before its own: a wild hedge is a single bush, so bush.obj
        /// (bush_1 for West Wood) draws it. Null for most blocks.
        /// </summary>
        public static string AltKey(byte block)
        {
            return block == BlockType.Hedge ? "bush" : null;
        }

        /// <summary>The walls the game can shape itself, whose surface texture is name.png (e.g. stonewall.png).</summary>
        public static bool ShapedWall(byte block)
        {
            return block == BlockType.StoneWall || block == BlockType.CrackedWall || block == BlockType.MetalWall ||
                   block == BlockType.RuinWall || block == BlockType.Hedge;
        }

        /// <summary>The block a name such as "stonewall" means, or -1.</summary>
        public static int BlockOf(string key)
        {
            for (int i = 0; i < BlockKeys.Length; i++)
                if (BlockKeys[i] != null && BlockKeys[i] == key) return i;
            return -1;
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
                case GroundType.Lawn: return 55;
                case GroundType.Snow: return 60;
                case GroundType.Blight: return 70;
                case GroundType.Road: return 80;
                case GroundType.Stone: return 90;
                case GroundType.WoodFloor: return 100;
                default: return 0;
            }
        }

        /// <summary>
        /// Natural grounds, stone paving and roads (gravel) spill over their neighbours with ragged edges; wooden
        /// floors keep straight edges (nothing spills over them either).
        /// </summary>
        public static bool DefaultBlend(int ground)
        {
            switch (ground)
            {
                case GroundType.Road:
                case GroundType.Stone:
                case GroundType.Grass:
                case GroundType.Lawn:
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
            WorldGround[] surfaces = Resources.LoadAll<WorldGround>(SurfaceFolder);

            WorldGround blend = null;
            List<Texture2D> textures = new List<Texture2D>();
            Dictionary<Texture2D, Texture2D> masks = new Dictionary<Texture2D, Texture2D>();
            HashSet<Texture2D> windowLit = new HashSet<Texture2D>();
            for (int i = 0; i < models.Length; i++)
            {
                WorldModel m = models[i];
                if (m == null || m.Texture == null) continue;
                if (!textures.Contains(m.Texture)) textures.Add(m.Texture);
                if (m.Mask != null && !masks.ContainsKey(m.Texture)) masks[m.Texture] = m.Mask;
                if (WindowLit(m.Key)) windowLit.Add(m.Texture);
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
            // Every other ground gets a texture made here, so all grounds are drawn the same way and blend.
            for (int type = GroundType.Void + 1; type < GroundType.Count; type++)
            {
                if (_ground[type] != null) continue;
                WorldGround made = ScriptableObject.CreateInstance<WorldGround>();
                made.hideFlags = HideFlags.HideAndDontSave;
                made.Key = GroundKey((byte)type);
                made.Texture = GroundPlaceholders.Make((byte)type);
                made.Priority = DefaultPriority(type);
                made.BlendEdges = DefaultBlend(type);
                _ground[type] = made;
                textures.Add(made.Texture);
                GroundCount++;
                MadeGroundCount++;
            }

            for (int i = 0; i < surfaces.Length; i++)
            {
                WorldGround w = surfaces[i];
                if (w == null || w.Texture == null) continue;
                int block = BlockOf(w.Key);
                if (block <= BlockType.None || !ShapedWall((byte)block)) continue;
                _surface[block] = w;
                if (!textures.Contains(w.Texture)) textures.Add(w.Texture);
            }

            HashSet<Texture2D> groundTextures = new HashSet<Texture2D>();
            for (int i = 0; i < _ground.Length; i++)
                if (_ground[i] != null && _ground[i].Texture != null) groundTextures.Add(_ground[i].Texture);
            Dictionary<Texture2D, Vector4> rects = BuildAtlas(textures, masks, groundTextures, windowLit);
            for (int i = 0; i < _surface.Length; i++)
            {
                Vector4 r;
                if (_surface[i] != null && rects.TryGetValue(_surface[i].Texture, out r)) _surfaceRect[i] = r;
                else _surface[i] = null;
            }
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
            {
                for (int b = 0; b < BlockKeys.Length; b++)
                {
                    string alt = AltKey((byte)b);
                    if (BlockKeys[b] != null && (key == BlockKeys[b] || key.StartsWith(BlockKeys[b] + "_"))) _blockHasArt[b] = true;
                    if (alt != null && (key == alt || key.StartsWith(alt + "_"))) _blockHasArt[b] = true;
                    if (Aliases[b] != null && System.Array.IndexOf(Aliases[b], key) >= 0) _blockHasArt[b] = true;
                }
            }

            LoadWater();
            Shader.SetGlobalTexture("_HotWWaterTex", WaterSheet != null ? WaterSheet : Texture2D.blackTexture);
            Shader.SetGlobalVector("_HotWWaterCell", Vector4.zero);
            _waterFrame = -1;
            // The shore's mud band is drawn with the dirt texture (art or made by the game).
            Shader.SetGlobalVector("_HotWShoreRect", _ground[GroundType.Dirt] != null ? _groundRect[GroundType.Dirt] : WhiteRect);
            Shader.SetGlobalVector("_HotWShore", new Vector4(ShoreBand, ShoreDarkness, 1f / Mathf.Max(0.25f, GroundTiles(GroundType.Dirt)), 0f));

            BlendTexture = blend != null ? blend.Texture : BuildBlendNoise();
            BlendTexture.wrapMode = TextureWrapMode.Repeat;
            BlendTexture.filterMode = FilterMode.Point;
            float blendTiles = blend != null ? blend.Tiles : 4f;

            DitherTexture = BuildDither();

            Enabled = ModelCount > 0 || GroundCount > 0;
            Shader.SetGlobalTexture("_HotWAtlas", Atlas);
            Shader.SetGlobalTexture("_HotWMaskAtlas", MaskAtlas);
            Shader.SetGlobalTexture("_HotWBlendTex", BlendTexture);
            Shader.SetGlobalFloat("_HotWBlendScale", 1f / Mathf.Max(0.25f, blendTiles));
            Shader.SetGlobalTexture("_HotWDitherTex", DitherTexture);
            Shader.SetGlobalFloat("_HotWBlendSoft", BlendSoftness);
            Shader.SetGlobalFloat("_HotWBlendRelief", BlendRelief);
            if (Enabled)
                Debug.Log("HotW: world art: " + ModelCount + " model(s), " + (GroundCount - MadeGroundCount) + " ground texture(s) and " + MadeGroundCount +
                          " made by the game, atlas " + Atlas.width + "x" + Atlas.height);
        }

        static void LoadWater()
        {
            WaterSheet = Resources.Load<Texture2D>("HotW/Effects/westwood_water");
            if (WaterSheet == null) return;
            TextAsset info = Resources.Load<TextAsset>("HotW/Effects/westwood_water");
            if (info != null)
            {
                _waterColumns = Mathf.Max(1, (int)JsonNumber(info.text, "columns", _waterColumns));
                _waterRows = Mathf.Max(1, (int)JsonNumber(info.text, "rows", _waterRows));
                _waterFrameSize = Mathf.Max(1, (int)JsonNumber(info.text, "frameWidth", _waterFrameSize));
                _waterFps = Mathf.Max(0.1f, JsonNumber(info.text, "fps", _waterFps));
            }
            _waterFrames = _waterColumns * _waterRows;
            if (WaterSheet.width != _waterColumns * _waterFrameSize || WaterSheet.height != _waterRows * _waterFrameSize)
            {
                Debug.LogWarning("HotW: westwood_water.png is " + WaterSheet.width + "x" + WaterSheet.height + ", not " + _waterColumns + " x " + _waterRows +
                                 " frames of " + _waterFrameSize + "; the water stays still.");
                WaterSheet = null;
                return;
            }
            if (_waterColumns != _waterRows)
            {
                // The shader steps the sheet by one texel size both ways.
                Debug.LogWarning("HotW: westwood_water.png has " + _waterColumns + " columns but " + _waterRows + " rows; it must be square. The water stays still.");
                WaterSheet = null;
                return;
            }
            WaterSheet.filterMode = FilterMode.Point;
            WaterSheet.wrapMode = TextureWrapMode.Clamp;
        }

        /// <summary>A number from a flat JSON object ("key": 5), or the fallback.</summary>
        static float JsonNumber(string json, string key, float fallback)
        {
            int at = json.IndexOf("\"" + key + "\"");
            if (at < 0) return fallback;
            at = json.IndexOf(':', at);
            if (at < 0) return fallback;
            int end = at + 1;
            while (end < json.Length && " \t\r\n".IndexOf(json[end]) >= 0) end++;
            int start = end;
            while (end < json.Length && "+-.0123456789eE".IndexOf(json[end]) >= 0) end++;
            float v;
            return float.TryParse(json.Substring(start, end - start), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        /// <summary>
        /// Steps every water tile to the frame for this time (one shared frame: floor(seconds x fps), read across
        /// each row of the sheet from the top left).
        /// </summary>
        public static void AnimateWater(float seconds)
        {
            if (WaterSheet == null) return;
            int frame = (int)Mathf.Repeat(Mathf.Floor(seconds * _waterFps), _waterFrames);
            if (frame == _waterFrame) return;
            _waterFrame = frame;
            int col = frame % _waterColumns, row = _waterRows - 1 - frame / _waterColumns;
            Shader.SetGlobalVector("_HotWWaterCell", new Vector4(col / (float)_waterColumns, row / (float)_waterRows, _waterFrameSize,
                1f / (_waterColumns * _waterFrameSize)));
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

        static Dictionary<Texture2D, Vector4> BuildAtlas(List<Texture2D> textures, Dictionary<Texture2D, Texture2D> masks, HashSet<Texture2D> grounds, HashSet<Texture2D> windowLit)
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

            MaskAtlas = BuildMaskAtlas(pack, packed, masks, grounds, windowLit);
            if (Atlas != white) Atlas.Apply(false, true);
            return rects;
        }

        /// <summary>
        /// The masks, packed like the atlas: red = faction colour, green = glows in the dark, and for ground textures
        /// blue = their relief (see Relief). On a building's texture alpha = how far a pixel is window light (it goes
        /// dark by day) and, where it is, blue = when in the dusk that window switches on (see MarkWindows).
        /// </summary>
        static Texture2D BuildMaskAtlas(List<Texture2D> pack, Rect[] packed, Dictionary<Texture2D, Texture2D> masks, HashSet<Texture2D> grounds, HashSet<Texture2D> windowLit)
        {
            int aw = Atlas.width, ah = Atlas.height;
            bool any = false;
            for (int i = 1; i < pack.Count; i++) any |= masks.ContainsKey(pack[i]) || grounds.Contains(pack[i]);
            Texture2D t = new Texture2D(any ? aw : 4, any ? ah : 4, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[t.width * t.height];
            Color32 black = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = black;
            _windows.Clear();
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
                    if (windowLit.Contains(pack[i])) MarkWindows(pack[i], src, mask.width, mask.height);
                    else
                        for (int k = 0; k < src.Length; k++) src[k].a = 0;
                    Place(px, aw, ah, packed[i], src, mask.width, mask.height, false);
                }
                for (int i = 1; i < pack.Count; i++)
                    if (grounds.Contains(pack[i])) Place(px, aw, ah, packed[i], Relief(pack[i]), pack[i].width, pack[i].height, true);
            }
            t.SetPixels32(px);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.Apply(false, true);
            return t;
        }

        /// <summary>
        /// Copies src (sw x sh pixels) into its packed rectangle of an aw x ah atlas, pixel for pixel (scaled to fit if
        /// the atlas shrank it). blueOnly: only the blue channel, keeping what is already there.
        /// </summary>
        static void Place(Color32[] px, int aw, int ah, Rect r, Color32[] src, int sw, int sh, bool blueOnly)
        {
            int x0 = Mathf.RoundToInt(r.x * aw), y0 = Mathf.RoundToInt(r.y * ah);
            int w = Mathf.RoundToInt(r.width * aw), h = Mathf.RoundToInt(r.height * ah);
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
                    Color32 c = src[sy * sw + sx];
                    if (blueOnly)
                    {
                        Color32 had = px[ty * aw + tx];
                        had.b = c.b;
                        c = had;
                    }
                    px[ty * aw + tx] = c;
                }
            }
        }

        /// <summary>
        /// A ground texture's relief (in blue): how much brighter each pixel is than the pixels around it, 128 for
        /// the same, spread so every ground has about the same contrast (a quarter of the range per standard
        /// deviation). Where one ground spills onto another, its bright details reach furthest (see BlendRelief).
        /// Ground textures repeat, so the neighbourhood wraps round.
        /// </summary>
        static Color32[] Relief(Texture2D t)
        {
            Color32[] src = t.GetPixels32();
            int w = t.width, h = t.height, n = w * h;
            float[] lum = new float[n];
            for (int i = 0; i < n; i++) lum[i] = 0.299f * src[i].r + 0.587f * src[i].g + 0.114f * src[i].b;
            // The neighbourhood: a 7 x 7 box around each pixel, as two passes.
            const int r = 3;
            float[] rows = new float[n], box = new float[n];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float s = 0f;
                    for (int d = -r; d <= r; d++) s += lum[y * w + ((x + d) % w + w) % w];
                    rows[y * w + x] = s;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float s = 0f;
                    for (int d = -r; d <= r; d++) s += rows[(((y + d) % h + h) % h) * w + x];
                    box[y * w + x] = s / ((2 * r + 1) * (2 * r + 1));
                }
            double sq = 0.0;
            for (int i = 0; i < n; i++)
            {
                float d = lum[i] - box[i];
                sq += d * d;
            }
            float sd = (float)System.Math.Sqrt(sq / Mathf.Max(1, n));
            // A flat texture (no detail to speak of) has no relief.
            float gain = sd > 0.5f ? 0.25f * 255f / sd : 0f;
            Color32[] relief = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(128f + (lum[i] - box[i]) * gain), 0, 255);
                relief[i] = new Color32(0, 0, b, 255);
            }
            return relief;
        }

        // ------------------------------------------------------------------ lit windows

        /// <summary>True for a model whose lit mask is window light (buildings and homes): it goes out by day.</summary>
        static bool WindowLit(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (key.StartsWith("building_") || key.StartsWith(HideoutModel)) return true;
            for (byte s = 1; s < HouseStyle.Count; s++)
            {
                string k = HouseStyle.ModelKey(s);
                if (k != null && (key == k || key.StartsWith(k + "_"))) return true;
            }
            return false;
        }

        /// <summary>
        /// Finds a building's windows in its mask (w x h pixels) and its texture: the lit pixels (green, read as
        /// FireSprites reads them) and the glow painted round them, any warm orange reached from them within
        /// WindowReach steps (passing through near-black grille bars and frames, which are left as they are). Each
        /// gets alpha = how far it is window light, so it goes out by day (the WorldArt shader drains it into dark
        /// glass); every other pixel gets alpha 0. All one growth reaches is a patch of window, patches within
        /// WindowJoin pixels of each other are one window, and a window's pixels share a blue: when in the dusk it
        /// switches on (0.1 to 0.9 of LightField.WindowLights), so the lights come on one by one. The patches are kept
        /// (WindowSwitch, WindowsOf) so FireSprites can put a halo on each window that comes on with it.
        /// </summary>
        static void MarkWindows(Texture2D tex, Color32[] mask, int w, int h)
        {
            Color32[] tp = tex.GetPixels32();
            int tw = tex.width, th = tex.height, n = w * h;
            float[] weight = new float[n];
            bool[] reached = new bool[n];
            List<int> front = new List<int>(), next = new List<int>();
            for (int i = 0; i < n; i++)
            {
                Color32 m = mask[i];
                if (m.g > 140 && m.g > m.r + 40)
                {
                    weight[i] = 1f;
                    reached[i] = true;
                    front.Add(i);
                }
            }
            for (int step = 0; step < WindowReach && front.Count > 0; step++)
            {
                next.Clear();
                for (int f = 0; f < front.Count; f++)
                {
                    int x = front[f] % w, y = front[f] / w;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int j = ny * w + nx;
                        if (reached[j]) continue;
                        Color32 c = tp[Mathf.Min(th - 1, ny * th / h) * tw + Mathf.Min(tw - 1, nx * tw / w)];
                        bool dark = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) < 34;
                        float warm = dark ? 0f : WindowGlow(c);
                        if (!dark && warm <= 0.25f) continue;
                        reached[j] = true;
                        weight[j] = Mathf.Min(1f, warm * 2f);
                        next.Add(j);
                    }
                }
                List<int> swap = front;
                front = next;
                next = swap;
            }

            // The patches: all one growth reached, each with its box.
            WindowMap map = new WindowMap();
            map.W = w;
            map.H = h;
            int[] patch = new int[n];
            for (int i = 0; i < n; i++) patch[i] = -1;
            int[] stack = new int[n];
            for (int s = 0; s < n; s++)
            {
                if (!reached[s] || patch[s] >= 0) continue;
                int id = map.Boxes.Count;
                WindowBox box = new WindowBox();
                box.X0 = box.X1 = s % w;
                box.Y0 = box.Y1 = s / w;
                int top = 0;
                stack[top++] = s;
                patch[s] = id;
                while (top > 0)
                {
                    int i = stack[--top], x = i % w, y = i / w;
                    if (x < box.X0) box.X0 = x;
                    if (x > box.X1) box.X1 = x;
                    if (y < box.Y0) box.Y0 = y;
                    if (y > box.Y1) box.Y1 = y;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int j = ny * w + nx;
                        if (!reached[j] || patch[j] >= 0) continue;
                        patch[j] = id;
                        stack[top++] = j;
                    }
                }
                map.Boxes.Add(box);
            }

            // Patches close together are one window (the panes either side of a pale rail): they share the moment
            // it switches on, its own and the same every time the texture loads.
            int count = map.Boxes.Count, join = Mathf.Max(2, Mathf.RoundToInt(WindowJoin * w / 512f));
            int[] window = new int[count];
            for (int i = 0; i < count; i++) window[i] = i;
            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    WindowBox a = map.Boxes[i], b = map.Boxes[j];
                    if (a.X0 - b.X1 - 1 > join || b.X0 - a.X1 - 1 > join || a.Y0 - b.Y1 - 1 > join || b.Y0 - a.Y1 - 1 > join) continue;
                    int ra = Root(window, i), rb = Root(window, j);
                    if (ra != rb) window[Mathf.Max(ra, rb)] = Mathf.Min(ra, rb);
                }
            }
            for (int i = 0; i < count; i++)
            {
                WindowBox first = map.Boxes[Root(window, i)], box = map.Boxes[i];
                box.At = 0.1f + 0.8f * MathUtil.Hash01(907u, first.X0, first.Y0);
                map.Boxes[i] = box;
            }
            for (int i = 0; i < n; i++)
            {
                if (weight[i] > 0f) mask[i].b = (byte)Mathf.RoundToInt(map.Boxes[patch[i]].At * 255f);
                mask[i].a = (byte)Mathf.RoundToInt(weight[i] * 255f);
            }
            _windows[tex] = map;
        }

        static int Root(int[] parent, int i)
        {
            while (parent[i] != i) i = parent[i] = parent[parent[i]];
            return i;
        }

        /// <summary>
        /// How much a colour looks like the glow painted round a lit window (0..1): orange, green about half the red
        /// and little blue. Brick, boards and shutters fall outside it.
        /// </summary>
        static float WindowGlow(Color32 c)
        {
            float r = c.r + 0.001f, gr = c.g / r, br = c.b / r;
            return Mathf.Clamp01((0.42f - br) / 0.06f) * Mathf.Clamp01((0.2f - Mathf.Abs(gr - 0.49f)) / 0.06f) * Mathf.Clamp01((c.r - 30f) / 20f);
        }

        /// <summary>
        /// When in the dusk the window at uv on a building's texture switches on (0.1 to 0.9 of
        /// LightField.WindowLights), or -1 when no window is there.
        /// </summary>
        public static float WindowSwitch(Texture2D tex, Vector2 uv)
        {
            WindowMap map;
            if (tex == null || !_windows.TryGetValue(tex, out map)) return -1f;
            int x = Mathf.Clamp((int)((uv.x - Mathf.Floor(uv.x)) * map.W), 0, map.W - 1);
            int y = Mathf.Clamp((int)((uv.y - Mathf.Floor(uv.y)) * map.H), 0, map.H - 1);
            for (int i = 0; i < map.Boxes.Count; i++)
            {
                WindowBox b = map.Boxes[i];
                if (x >= b.X0 - 1 && x <= b.X1 + 1 && y >= b.Y0 - 1 && y <= b.Y1 + 1) return b.At;
            }
            return -1f;
        }

        /// <summary>
        /// The patches of window light found on a building's texture, in uv (each patch's box), and when in the dusk
        /// each switches on. Nothing for a texture with no window light.
        /// </summary>
        public static void WindowsOf(Texture2D tex, List<Rect> boxes, List<float> switches)
        {
            boxes.Clear();
            switches.Clear();
            WindowMap map;
            if (tex == null || !_windows.TryGetValue(tex, out map)) return;
            for (int i = 0; i < map.Boxes.Count; i++)
            {
                WindowBox b = map.Boxes[i];
                boxes.Add(Rect.MinMaxRect(b.X0 / (float)map.W, b.Y0 / (float)map.H, (b.X1 + 1) / (float)map.W, (b.Y1 + 1) / (float)map.H));
                switches.Add(b.At);
            }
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

        /// <summary>
        /// 64 x 64 random values, one per 2 x 2 block of ground pixels (the shader repeats it every 4 tiles): where
        /// one ground fades into another, each block shows one or the other depending on its value. Half speckle,
        /// half smooth blobs a quarter of a tile across, so the fade breaks into clumps; then evened out (ranked),
        /// so every value from 0 to 1 is as common as any other and the fade keeps its full width.
        /// </summary>
        static Texture2D BuildDither()
        {
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float[] v = new float[n * n];
            int[] order = new int[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    v[y * n + x] = 0.5f * MathUtil.Hash01(139u, x, y) + 0.5f * Noise(x, y, 16, 149u);
                    order[y * n + x] = y * n + x;
                }
            }
            System.Array.Sort(order, delegate (int a, int b) { return v[a] != v[b] ? v[a].CompareTo(v[b]) : a.CompareTo(b); });
            Color32[] px = new Color32[n * n];
            for (int rank = 0; rank < order.Length; rank++)
            {
                byte b = (byte)(rank * 256 / order.Length);
                px[order[rank]] = new Color32(b, b, b, 255);
            }
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Point;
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

        /// <summary>How far gravel spills onto lower ground, as a share of the usual reach (see GroundReach).</summary>
        public const float RoadReach = 0.35f;

        /// <summary>How far a lawn spills onto lower ground, as a share of the usual reach (see GroundReach).</summary>
        public const float LawnReach = 0.35f;

        /// <summary>
        /// How far a ground's edge spreads onto the lower grounds around it, as a share of the usual reach (1, up to
        /// about two thirds of a tile). Gravel and lawn keep close to their own tiles, so a one-tile walk or street
        /// looks one tile wide and a front garden's lawn stays inside its fence.
        /// </summary>
        public static float GroundReach(byte g)
        {
            return g == GroundType.Road ? RoadReach : g == GroundType.Lawn ? LawnReach : 1f;
        }

        /// <summary>How dark gravel gets at its very edge, where it spills onto other ground (see GroundRim).</summary>
        public const float RoadRim = 0.83f;

        /// <summary>
        /// The shade along a ground's edge where it spills onto lower grounds: how dark it is at the edge itself (1:
        /// none). Gravel darkens over the last stretch before its edge, as the art's street preview draws its paths, so
        /// a path has a rim that gives it depth. The WorldArt shader reads it from the overlay's extra.r.
        /// </summary>
        public static float GroundRim(byte g)
        {
            return g == GroundType.Road ? RoadRim : 1f;
        }

        /// <summary>True when this ground has a texture and spills over lower-priority neighbours.</summary>
        public static bool GroundSpills(byte g)
        {
            return g < _ground.Length && _ground[g] != null && _ground[g].BlendEdges && g != GroundType.Water && g != GroundType.Void;
        }

        /// <summary>
        /// True when neighbours may spill over this ground. A ground with straight edges (a road, a wooden floor)
        /// keeps them on every side; water takes the ragged edges of its banks.
        /// </summary>
        public static bool GroundTakesSpills(byte g)
        {
            return g == GroundType.Water || GroundSpills(g);
        }

        // ------------------------------------------------------------------ blocks

        // ------------------------------------------------------------------ wall surfaces

        /// <summary>True when a wall the game shapes has a surface texture (e.g. stonewall.png).</summary>
        public static bool HasSurface(byte block)
        {
            return block < _surface.Length && _surface[block] != null;
        }

        public static Vector4 SurfaceRect(byte block)
        {
            return _surfaceRect[block];
        }

        /// <summary>How many tiles one copy of a wall's surface texture covers (32 pixels a tile unless set).</summary>
        public static float SurfaceTiles(byte block)
        {
            return _surface[block] != null ? _surface[block].Tiles : 1f;
        }

        /// <summary>True when any model exists for this block (plain, piece, faction, ground or variant).</summary>
        public static bool BlockHasArt(byte block)
        {
            return block < _blockHasArt.Length && _blockHasArt[block];
        }

        /// <summary>
        /// The model variants for a block, most specific name first: its other name if it has one (AltKey, never in
        /// pieces), then the wall piece if one is asked for (falling back to the plain block), each tried as
        /// name_faction, name_ground and name. Null if none.
        /// </summary>
        public static List<Model> BlockModels(byte block, int piece, int faction, byte ground, out bool usedPiece)
        {
            int key = block | (piece << 8) | ((faction & 15) << 12) | ((ground & 31) << 16);
            Choice c;
            if (!_blockChoices.TryGetValue(key, out c))
            {
                c = new Choice();
                string stem = BlockKey(block);
                string alt = AltKey(block);
                c.Variants = AliasModels(block);
                if (alt != null && c.Variants == null) c.Variants = Candidates(alt, faction, ground);
                if (stem != null && c.Variants == null)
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

        /// <summary>
        /// The generator alternates vehicle groups. The anchor selects a pair consistently across chunk
        /// reloads. One in four spaces uses the wreck pair, independent of the generator and its saved tiles.
        /// </summary>
        public static Model PickScenery(List<Model> variants, byte block, byte data, int x, int z)
        {
            if (block == BlockType.Car)
            {
                string[] names = Aliases[block];
                int which = Scenery.SecondModel(data) ? 1 : 0;
                List<Model> named;
                if (names != null && which + 6 < names.Length && MathUtil.Hash01(1531u, x, z) < .25f &&
                    _models.TryGetValue(names[which + 6], out named) && named.Count > 0)
                    return Pick(named, x, z);
                if (names != null && which + 4 < names.Length && MathUtil.Hash01(827u, x, z) < 1f / 3f &&
                    _models.TryGetValue(names[which + 4], out named) && named.Count > 0)
                    return Pick(named, x, z);
                if (names != null && which + 2 < names.Length && MathUtil.Hash01(613u, x, z) < 0.5f &&
                    _models.TryGetValue(names[which + 2], out named) && named.Count > 0)
                    return Pick(named, x, z);
                if (names != null && which < names.Length && _models.TryGetValue(names[which], out named) && named.Count > 0)
                    return Pick(named, x, z);
            }
            return Pick(variants, x, z);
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
            if (HouseStyle.Valid(b.Style))
            {
                // A modelled home: its own model, turned (never mirrored) to face the way its door does, its pivot
                // the middle of its bounds (HouseStyle).
                List<Model> sv = ByName(HouseStyle.ModelKey(b.Style));
                if (sv == null) return null;
                BuildingPlacement sp = new BuildingPlacement();
                sp.Origin = new Vector3(b.X + b.W * 0.5f, 0f, b.Z + b.H * 0.5f);
                sp.Turns = HouseStyle.Turns(b);
                sp.Model = Pick(sv, b.Id, 7);
                return sp;
            }
            BuildingPlacement hideout = Hideout(b);
            if (hideout != null) return hideout;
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
            p.End = dx != 0 && Named(kind + (dx > 0 ? "_east" : "_west"), f) == null;
            if (v == null) return StandIn(b, p);
            p.Model = Pick(v, b.Id, 7);
            return p;
        }

        /// <summary>West Wood's hillbilly hideout, which stands in for every abandoned (factionless) house.</summary>
        public const string HideoutModel = "westwood_hideout";

        /// <summary>
        /// The Hillbilly Hut model for a wild house (no faction, no HouseStyle), or null when it is not one or its art is
        /// missing (it then falls back to the generic house). The art agent made it for the 5 x 4 footprint with its
        /// pivot in the middle on the ground: the south model faces south, turned half round for a north door; the
        /// door on a short side has its own model per side, turned a quarter (never mirrored).
        /// </summary>
        static BuildingPlacement Hideout(BuildingInfo b)
        {
            if (b.Faction != FactionId.None || b.Kind != BuildingKind.House) return null;
            int dx = b.OutX - b.DoorX, dz = b.OutZ - b.DoorZ;
            string name = HideoutModel;
            int turns = 0;
            if (dx > 0)
            {
                name += "_east";
                turns = 3;
            }
            else if (dx < 0)
            {
                name += "_west";
                turns = 1;
            }
            else if (dz > 0)
            {
                turns = 2;
            }
            List<Model> v = ByName(name);
            if (v == null || v.Count == 0) return null;
            BuildingPlacement p = new BuildingPlacement();
            p.Origin = new Vector3(b.X + b.W * 0.5f, 0f, b.Z + b.H * 0.5f);
            p.Turns = turns;
            p.Model = Pick(v, b.Id, 7);
            return p;
        }

        /// <summary>
        /// A building with no model of its own in a faction whose houses have one (The Wicked's workshop and
        /// quartermaster) borrows the house, scaled up to fill its footprint, rather than standing out as a
        /// generated block among modelled buildings.
        /// </summary>
        static BuildingPlacement StandIn(BuildingInfo b, BuildingPlacement p)
        {
            if (b.Kind == BuildingKind.House || b.Kind == BuildingKind.Keep) return null;
            int f = b.Faction;
            if (f <= 0) return null;
            string house = BuildingKey(BuildingKind.House);
            int dx = b.OutX - b.DoorX;
            List<Model> v = Named(house + (dx != 0 ? "_end" : ""), f);
            if (v == null || Named(house, f) == null) return null;
            List<Model> own;
            if (!_models.TryGetValue(house + "_" + f, out own)) return null;
            int hw, hh, w, h;
            BuildingKind.Footprint(BuildingKind.House, out hw, out hh);
            BuildingKind.Footprint(b.Kind, out w, out h);
            p.Scale = Mathf.Min(w / (float)hw, h / (float)hh);
            p.Model = Pick(v, b.Id, 7);
            p.End = dx != 0;
            return p;
        }

        /// <summary>A point in a building model's own frame (tiles from its middle) in the world.</summary>
        public static Vector3 PlacePoint(BuildingPlacement p, Vector3 local)
        {
            Vector3 v = TurnQuarter(local * p.Scale, p.Turns);
            if (p.MirrorX) v.x = -v.x;
            if (p.MirrorZ) v.z = -v.z;
            return p.Origin + v;
        }

        /// <summary>A direction in a building model's own frame in the world.</summary>
        public static Vector3 PlaceDirection(BuildingPlacement p, Vector3 local)
        {
            Vector3 v = TurnQuarter(local, p.Turns);
            if (p.MirrorX) v.x = -v.x;
            if (p.MirrorZ) v.z = -v.z;
            return v;
        }

        /// <summary>A world point in a building model's own frame (the inverse of PlacePoint, on the ground plane).</summary>
        public static Vector2 ToModel(BuildingPlacement p, float x, float z)
        {
            Vector3 v = new Vector3(x - p.Origin.x, 0f, z - p.Origin.z);
            if (p.MirrorX) v.x = -v.x;
            if (p.MirrorZ) v.z = -v.z;
            v = TurnQuarter(v, (4 - p.Turns) & 3) / p.Scale;
            return new Vector2(v.x, v.z);
        }

        /// <summary>Models by their full stem (e.g. "sawbench_1"), or null.</summary>
        public static List<Model> ByName(string stem)
        {
            List<Model> v;
            return _models.TryGetValue(stem, out v) ? v : null;
        }

        /// <summary>
        /// An attachment of a building drawn apart from its model (the saw bench, the sawmill's canopy, the medic's
        /// sign): name_faction, or name, or null.
        /// </summary>
        public static Model Attachment(string name, int faction)
        {
            List<Model> v = Named(name, faction);
            return v != null ? v[0] : null;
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
            Vector2 v = ToModel(p, x, z);
            return p.Model.HeightAt(v.x, v.y) * p.Scale;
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
        public static float SunShade(Vector3 n)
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
            Emit(g, m, origin, turns, mirrorX, mirrorZ, tint, shade, 1f, Vector3.zero);
        }

        /// <summary>As Emit, the model first scaled and moved by local (in its own frame) before it is turned.</summary>
        public static void Emit(GeometryBuffer g, Model m, Vector3 origin, int turns, bool mirrorX, bool mirrorZ, Color tint, float shade, float scale, Vector3 local)
        {
            Emit(g, m, origin, turns, mirrorX, mirrorZ, tint, shade, scale, local, 0f);
        }

        /// <summary>
        /// As Emit, the model also swung by yaw radians about its pivot (clockwise seen from above) after it is
        /// turned: props left about a yard sit a little askew.
        /// </summary>
        public static void Emit(GeometryBuffer g, Model m, Vector3 origin, int turns, bool mirrorX, bool mirrorZ, Color tint, float shade, float scale, Vector3 local, float yaw)
        {
            float cy = Mathf.Cos(yaw), sy = Mathf.Sin(yaw);
            bool swing = yaw != 0f;
            int n = m.P.Length;
            g.Reserve(n);
            Vector4 extra = new Vector4(tint.r, tint.g, tint.b, 1f);
            int first = -1;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = TurnQuarter(m.P[i] * scale + local, turns);
                Vector3 nr = TurnQuarter(m.N[i], turns);
                if (swing)
                {
                    // Clockwise seen from above, as a quarter turn is: +z towards +x.
                    p = new Vector3(p.x * cy + p.z * sy, p.y, p.z * cy - p.x * sy);
                    nr = new Vector3(nr.x * cy + nr.z * sy, nr.y, nr.z * cy - nr.x * sy);
                }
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
        readonly BuildingInfo _shop;
        public BuildingModels(BuildingInfo shop=null) { _shop=shop; }

        readonly Dictionary<int, WorldArt.BuildingPlacement> _cache = new Dictionary<int, WorldArt.BuildingPlacement>();

        /// <summary>The building's model placement, or null when it is drawn from its tiles and a generated roof.</summary>
        public WorldArt.BuildingPlacement For(BuildingInfo b)
        {
            if (b == null || WorldArt.ModelCount == 0) return null;
            WorldArt.BuildingPlacement p;
            if (!_cache.TryGetValue(b.Id, out p))
            {
                p = WorldArt.ResolveBuilding(b);
                if (p!=null && b==_shop)
                {
                    string name=b.Style==HouseStyle.Tee?"pawn_tee":b.Style==HouseStyle.Box?"pawn_box":"pawn_ell";
                    WorldArt.Model shop=WorldArt.Attachment(name,0);
                    if(shop!=null)p.Model=shop;
                }
                _cache[b.Id] = p;
            }
            return p;
        }
    }
}
