using UnityEngine;

namespace HotW.Client
{
    /// <summary>Shared materials and procedurally generated textures used by every renderer.</summary>
    public static class HotWMaterials
    {
        public static Material World;
        /// <summary>The world with textures and models (used instead of World once there is any world art).</summary>
        public static Material WorldTextured;
        public static Material Sprite, FadingSprite;
        public static Material Effect;
        public static Material EffectAdd;
        public static Material EffectFire;
        /// <summary>Flame sprite sheets (see FireSprites): the brazier's and the campfire's; null without the sheets.</summary>
        public static Material FlameBrazier, FlameCampfire;
        /// <summary>The soft halo round flames and lit windows.</summary>
        public static Material Bloom;
        /// <summary>The contact shadows under props (ChunkMeshBuilder.ContactShadows); null, and none drawn, without the shader.</summary>
        public static Material ContactShadow;
        /// <summary>4 cells of 32x32: solid, soft glow, ring, hard dot. See EffectBatch.Cell*.</summary>
        public static Texture2D EffectAtlas;
        public static Texture2D Detail;
        static Texture2D _neutralLight;
        static bool _ready;

        public static void Init()
        {
            if (_ready) return;
            _ready = true;
            World = Make("HotW/World", "Unlit/Color");
            WorldTextured = Make("HotW/WorldArt", "HotW/World");
            Sprite = Make("HotW/Sprite", "Sprites/Default");
            Effect = Make("HotW/Effect", "Sprites/Default");
            EffectAdd = Make("HotW/EffectAdd", "Sprites/Default");
            EffectFire = Make("HotW/EffectFire", "Sprites/Default");
            Sprite.SetFloat("_Cutoff", 0.5f);
            FadingSprite = new Material(Sprite);
            FadingSprite.SetFloat("_DepthWrite", 0);
            FadingSprite.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            FadingSprite.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Bloom = Make("HotW/Bloom", "Sprites/Default");
            Shader contact = Shader.Find("HotW/ContactShadow");
            if (contact != null)
            {
                ContactShadow = new Material(contact);
                ContactShadow.name = "HotW/ContactShadow";
            }
            else Debug.LogError("HotW: shader 'HotW/ContactShadow' not found; props have no contact shadows.");
            FlameBrazier = Sheet("HotW/Effects/wicked_brazier_flame");
            FlameCampfire = Sheet("HotW/Effects/wicked_campfire_flame");

            EffectAtlas = BuildEffectAtlas();
            Effect.mainTexture = EffectAtlas;
            EffectAdd.mainTexture = EffectAtlas;
            EffectFire.mainTexture = EffectAtlas;

            Detail = BuildDetail();
            Shader.SetGlobalTexture("_HotWDetailTex", Detail);
            Shader.SetGlobalFloat("_HotWDetailStrength", 0.22f);
            WorldArt.Init();
            ResetLight();
        }

        /// <summary>The material for terrain, roofs and building models.</summary>
        public static Material ForWorld { get { return WorldArt.Enabled ? WorldTextured : World; } }

        /// <summary>Neutral lighting and no fog (used in menus before a LightField exists).</summary>
        public static void ResetLight()
        {
            Fog.Off();
            if (_neutralLight == null)
            {
                _neutralLight = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                Color32 c = new Color32(128, 128, 128, 255);
                _neutralLight.SetPixels32(new Color32[] { c, c, c, c });
                _neutralLight.Apply(false, true);
            }
            Shader.SetGlobalTexture("_HotWLightTex", _neutralLight);
            Shader.SetGlobalVector("_HotWLightRect", new Vector4(0f, 0f, 0.001f, 0.001f));
            Shader.SetGlobalVector("_HotWGrade", new Vector4(1f, 0f, 0f, 0f));
        }

        static Material Sheet(string path)
        {
            Texture2D t = Resources.Load<Texture2D>(path);
            if (t == null) return null;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            Material m = Make("HotW/FlameSprite", "Sprites/Default");
            m.mainTexture = t;
            return m;
        }

        static Material Make(string shaderName, string fallback)
        {
            Shader s = Shader.Find(shaderName);
            if (s == null)
            {
                Debug.LogError("HotW: shader '" + shaderName + "' not found; using '" + fallback + "'.");
                s = Shader.Find(fallback);
            }
            Material m = new Material(s);
            m.name = shaderName;
            return m;
        }

        static Texture2D BuildEffectAtlas()
        {
            const int cell = 32;
            Texture2D t = new Texture2D(cell * 4, cell, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[cell * 4 * cell];
            for (int y = 0; y < cell; y++)
            {
                for (int x = 0; x < cell; x++)
                {
                    float dx = (x + 0.5f) / cell * 2f - 1f, dy = (y + 0.5f) / cell * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // 0: solid (inset by one pixel so bilinear filtering never bleeds into the glow cell)
                    byte solid = (byte)(x > 0 && x < cell - 1 && y > 0 && y < cell - 1 ? 255 : 0);
                    px[y * cell * 4 + x] = new Color32(255, 255, 255, solid);
                    // 1: soft glow
                    float g = Mathf.Clamp01(1f - r);
                    px[y * cell * 4 + cell + x] = new Color32(255, 255, 255, (byte)(g * g * 255f));
                    // 2: ring
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) * 8f);
                    px[y * cell * 4 + cell * 2 + x] = new Color32(255, 255, 255, (byte)(ring * 255f));
                    // 3: hard dot with a soft edge
                    float dot = Mathf.Clamp01((1f - r) * 6f);
                    px[y * cell * 4 + cell * 3 + x] = new Color32(255, 255, 255, (byte)(dot * 255f));
                }
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static Texture2D BuildDetail()
        {
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    // Tileable value noise at two octaves plus fine grain.
                    float v = 0.55f * Noise(x, y, 8, 11u) + 0.3f * Noise(x, y, 16, 23u) + 0.15f * HotW.Shared.MathUtil.Hash01(77u, x, y);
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
            float a = HotW.Shared.MathUtil.Hash01(seed, x0 % cells, y0 % cells);
            float b = HotW.Shared.MathUtil.Hash01(seed, (x0 + 1) % cells, y0 % cells);
            float c = HotW.Shared.MathUtil.Hash01(seed, x0 % cells, (y0 + 1) % cells);
            float d = HotW.Shared.MathUtil.Hash01(seed, (x0 + 1) % cells, (y0 + 1) % cells);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }
    }
}
