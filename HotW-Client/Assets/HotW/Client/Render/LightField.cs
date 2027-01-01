using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    public struct LightSource
    {
        public float X, Z;
        public float Radius;
        public Color Color;
        public float Intensity;
        /// <summary>0 = steady, otherwise the light flickers like a flame.</summary>
        public float Flicker;
        /// <summary>True when the light's own flame sprites and soft halo stand in for the plain glow (FireSprites).</summary>
        public bool NoGlow;
        public float Seed;
        /// <summary>Height of the flame/bulb (for glow sprites).</summary>
        public float Height;
    }

    /// <summary>
    /// The lighting and visibility texture shared by every HotW shader: one texel per tile in a window around
    /// the player. RGB is light (0.5 = neutral), alpha is visibility. Alpha 0 blanks a tile, which is how
    /// enclosed rooms and building interiors hide everything outside them.
    /// </summary>
    public sealed class LightField
    {
        public const int Size = 96;
        const int EnclosureLimit = 1500;

        /// <summary>
        /// Daylight: neutral for now, so by day art shows exactly as it was drawn (the art's previews are unlit).
        /// The day grade below is off (saturation 1, haze 0); to make day gloomier, lower DaySaturation (0.55 drained
        /// the colours to an overcast look), raise DayHaze (0.1 sank them into HazeColor) and dim DayAmbient
        /// (0.86, 0.86, 0.9). The grade fades out as night falls and never touches flames, lamps or glows.
        /// </summary>
        static readonly Color DayAmbient = new Color(1f, 1f, 1f);
        public const float DaySaturation = 1f, DayHaze = 0f;
        static readonly Color HazeColor = new Color(0.2f, 0.21f, 0.23f);
        static readonly Color NightAmbient = new Color(.285f,.34f,.465f);
        static readonly Color FullMoonAmbient = new Color(.36f,.43f,.57f);
        static readonly Color InteriorAmbient = new Color(0.64f, 0.56f, 0.47f);
        static readonly Color TorchColor = new Color(1f, 0.64f, 0.32f);
        static readonly Color LampColor = new Color(1f, 0.82f, 0.52f);
        static readonly Color FireColor = new Color(1f, 0.45f, 0.16f);
        /// <summary>Open braziers and ritual fires: a deep, smoky orange.</summary>
        static readonly Color BrazierColor = new Color(1f, 0.56f, 0.26f);
        static readonly Color CampfireColor = new Color(1f, 0.5f, 0.2f);

        readonly ClientWorld _world;
        readonly Texture2D _tex;
        readonly Color32[] _px = new Color32[Size * Size];
        readonly float[] _r = new float[Size * Size];
        readonly float[] _g = new float[Size * Size];
        readonly float[] _b = new float[Size * Size];
        readonly byte[] _vis = new byte[Size * Size];
        readonly EnclosureSolver _solver = new EnclosureSolver();
        readonly List<LightSource> _static = new List<LightSource>();
        readonly List<LightSource> _dynamic = new List<LightSource>();

        int _ox, _oz;
        int _scanVersion = -1, _scanOx = int.MinValue, _scanOz = int.MinValue, _scanBuildings = -1;
        int _encX = int.MinValue, _encZ = int.MinValue, _encVersion = -1;
        bool _enclosed;
        readonly List<int> _inside = new List<int>();

        public bool Enclosed { get { return _enclosed; } }
        public bool Indoors { get; private set; }
        /// <summary>The building whose interior the player stands in (null outdoors).</summary>
        public BuildingInfo Interior { get; private set; }
        public Color Ambient { get; private set; }
        public float Darkness { get; private set; }
        public List<LightSource> StaticLights { get { return _static; } }

        public static Vector3 RoomCentre(BuildingInfo b)
        {
            return new Vector3(b.InX + b.InW * .5f, 0f, b.InZ + b.InH * .5f);
        }

        public float Bulb { get; private set; }

        // Exterior windows turn on at individual thresholds during dusk.
        public static float WindowLights(float darkness)
        {
            return Mathf.Clamp01((darkness - 0.2f) * 2f);
        }

        public LightField(ClientWorld world)
        {
            _world = world;
            _tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            _tex.wrapMode = TextureWrapMode.Clamp;
            _tex.filterMode = FilterMode.Bilinear;
            _tex.name = "HotW Light";
        }

        public void AddLight(float x, float z, float radius, Color color, float intensity)
        {
            LightSource l = new LightSource();
            l.X = x;
            l.Z = z;
            l.Radius = radius;
            l.Color = color;
            l.Intensity = intensity;
            _dynamic.Add(l);
        }

        /// <summary>Whether a world position is currently visible (not blanked out).</summary>
        public bool IsVisible(float x, float z)
        {
            int tx = Mathf.FloorToInt(x) - _ox, tz = Mathf.FloorToInt(z) - _oz;
            if (tx < 0 || tz < 0 || tx >= Size || tz >= Size) return !_enclosed && (x < _world.MainWidth) != Indoors;
            return _vis[tz * Size + tx] > 127;
        }

        public void Update(float fx, float fz, double time, float personalLight)
        {
            int ftx = Mathf.FloorToInt(fx), ftz = Mathf.FloorToInt(fz);
            _ox = ftx - Size / 2;
            _oz = ftz - Size / 2;
            Indoors = ftx >= _world.MainWidth;
            Interior = Indoors ? _world.InteriorAt(ftx, ftz) : null;

            if (_world.TileVersion != _scanVersion || _ox != _scanOx || _oz != _scanOz || _world.BuildingVersion != _scanBuildings)
                ScanStaticLights();
            UpdateEnclosure(ftx, ftz);

            // ---- ambient
            float dark = _world.Cycle.Darkness(time);
            // Night starts at Darkness == .5. Finish closing the blinds before then.
            Bulb = Indoors ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .5f, dark)) : 0;
            if (Interior != null && Interior.Kind == BuildingKind.House && !Interior.OnFire)
            {
                if(Interior==HousePlan.PawnHouse(_world.Buildings)) Bulb=1;
                Vector3 window = StreetLife.Window(Interior,Interior==HousePlan.CollectionHouse(_world.Buildings)), bulb = RoomCentre(Interior);
                AddLight(window.x, window.z, 3.7f, new Color(1f, .63f, .31f), .73f * (1 - Bulb));
                float reach = Mathf.Max(Interior.InW, Interior.InH) * .5f + 1.4f;
                AddLight(bulb.x, bulb.z, reach, new Color(1f, .76f, .5f), .85f * Bulb);
            }
            Darkness = Indoors ? 0f : dark;
            Color amb;
            if (Indoors)
            {
                amb = Interior != null && Interior.Kind == BuildingKind.House
                    ? Color.Lerp(new Color(.54f, .52f, .57f), new Color(.36f, .34f, .42f), Bulb) : InteriorAmbient;
                if (Interior != null && Interior.OnFire)
                {
                    float f = 0.75f + 0.25f * Mathf.Sin((float)time * 9.1f) * Mathf.Sin((float)time * 5.3f + 1f);
                    amb = Color.Lerp(amb, FireColor, 0.45f) * (0.9f + 0.3f * f);
                }
            }
            else
            {
                Color night = _world.IsFullMoon ? FullMoonAmbient : NightAmbient;
                amb = Color.Lerp(DayAmbient, night, dark);
            }
            Ambient = amb;
            float day = Indoors ? 0f : 1f - dark;
            Shader.SetGlobalVector("_HotWGrade", new Vector4(Mathf.Lerp(Indoors ? 1f : .72f, DaySaturation, day), DayHaze * day, WindowLights(Darkness), Bulb));
            Shader.SetGlobalColor("_HotWHaze", HazeColor);
            for (int i = 0; i < _r.Length; i++)
            {
                _r[i] = amb.r;
                _g[i] = amb.g;
                _b[i] = amb.b;
            }

            // ---- lights (they matter mostly at night, but torches warm the gloom by day too)
            float lightScale = Indoors ? 0.55f : 0.35f + 0.65f * dark;
            for (int i = 0; i < _static.Count; i++) Splat(_static[i], time, lightScale);
            for (int i = 0; i < _dynamic.Count; i++) Splat(_dynamic[i], time, 1f);
            _dynamic.Clear();
            if (personalLight > 0f && !Indoors && dark > 0.01f)
            {
                LightSource me = new LightSource();
                me.X = fx;
                me.Z = fz;
                me.Radius = 5.6f;
                me.Color = new Color(0.55f, 0.6f, 0.75f);
                me.Intensity = personalLight * dark;
                Splat(me, time, 1f);
            }

            if (!Indoors && _world.IsNight)
            {
                BuildingInfo shop=HousePlan.PawnHouse(_world.Buildings);
                if(shop!=null && !shop.Destroyed)
                {
                    Vector3 bulb=BuildingRenderer.PawnLamp(shop);
                    Splat(new LightSource{X=bulb.x,Z=bulb.z,Radius=3.65f,Height=bulb.y,
                        Intensity=.81f,Color=new Color(1,.62f,.3f)},time,dark);
                }
            }

            // ---- visibility
            BuildVisibility();

            for (int i = 0; i < _px.Length; i++)
            {
                _px[i] = new Color32(
                    (byte)Mathf.Clamp(_r[i] * 127.5f, 0f, 255f),
                    (byte)Mathf.Clamp(_g[i] * 127.5f, 0f, 255f),
                    (byte)Mathf.Clamp(_b[i] * 127.5f, 0f, 255f),
                    _vis[i]);
            }
            _tex.SetPixels32(_px);
            _tex.Apply(false);
            Shader.SetGlobalTexture("_HotWLightTex", _tex);
            Shader.SetGlobalVector("_HotWLightRect", new Vector4(_ox, _oz, 1f / Size, 1f / Size));
            Fog.Apply(fx, fz, !Indoors);
            Moonlight(dark);
            Shader.SetGlobalColor("_HotWMoonBase",amb);
        }

        void Splat(LightSource l, double time, float scale)
        {
            float intensity = l.Intensity * scale;
            if (l.Flicker > 0f)
            {
                float t = (float)time;
                float f = Mathf.Sin(t * 11.3f + l.Seed) * 0.5f + Mathf.Sin(t * 7.1f + l.Seed * 2.3f) * 0.5f;
                intensity *= 1f + f * l.Flicker;
            }
            if (intensity <= 0.001f || l.Radius <= 0.01f) return;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(l.X - l.Radius) - _ox);
            int x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(l.X + l.Radius) - _ox);
            int z0 = Mathf.Max(0, Mathf.FloorToInt(l.Z - l.Radius) - _oz);
            int z1 = Mathf.Min(Size - 1, Mathf.CeilToInt(l.Z + l.Radius) - _oz);
            float inv = 1f / l.Radius;
            for (int z = z0; z <= z1; z++)
            {
                float dz = (z + _oz + 0.5f) - l.Z;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + _ox + 0.5f) - l.X;
                    float d = Mathf.Sqrt(dx * dx + dz * dz) * inv;
                    if (d >= 1f) continue;
                    float k = (1f - d);
                    k = k * k * intensity;
                    int i = z * Size + x;
                    _r[i] += l.Color.r * k;
                    _g[i] += l.Color.g * k;
                    _b[i] += l.Color.b * k;
                }
            }
        }

        void ScanStaticLights()
        {
            _scanVersion = _world.TileVersion;
            _scanOx = _ox;
            _scanOz = _oz;
            _scanBuildings = _world.BuildingVersion;
            _static.Clear();
            TileMap map = _world.Map;
            const int margin = 8;
            int x0 = Mathf.Max(0, _ox - margin), x1 = Mathf.Min(map.Width - 1, _ox + Size + margin);
            int z0 = Mathf.Max(0, _oz - margin), z1 = Mathf.Min(map.Height - 1, _oz + Size + margin);
            for (int z = z0; z <= z1; z++)
            {
                int row = z * map.Width;
                for (int x = x0; x <= x1; x++)
                {
                    byte b = map.Block[row + x];
                    bool furnace = b==BlockType.Furnace && map.DataAt(x,z)==1;
                    if (!furnace && b != BlockType.Torch && b != BlockType.Lamppost && b != BlockType.Campfire && b != BlockType.FireDrum) continue;
                    BlockDef d = TileDefs.Block(b);
                    LightSource l = new LightSource();
                    l.X = x + 0.5f;
                    l.Z = z + 0.5f;
                    l.Radius = d.LightRadius;
                    l.Seed = MathUtil.Hash01(3u, x, z) * 10f;
                    if (furnace)
                    {
                        l.Color = new Color(1f,.39f,.12f);
                        l.Intensity = 1.27f;
                        l.Flicker = .14f;
                        l.Height = .7f;
                        l.NoGlow = true;
                    }
                    else if (b == BlockType.Campfire)
                    {
                        // A ritual fire: one warm, low, restless light for the whole circle (the art notes).
                        l.Color = CampfireColor;
                        l.Intensity = 1.15f;
                        l.Flicker = 0.1f;
                        l.Height = 0.5f;
                        l.NoGlow = FireSprites.HasFlames(map, x, z);
                    }
                    else if (b == BlockType.FireDrum)
                    {
                        // A burn barrel at the kerb: a low, smoky, restless orange.
                        l.Color = BrazierColor;
                        l.Intensity = 1.05f;
                        l.Flicker = 0.12f;
                        l.Height = 0.62f;
                        l.NoGlow = FireSprites.HasFlames(map, x, z);
                    }
                    else if (b == BlockType.Torch)
                    {
                        l.Color = TorchColor;
                        l.Intensity = 1.1f;
                        l.Flicker = 0.12f;
                        l.Height = 0.82f;
                    }
                    else
                    {
                        // A lamppost; drawn as an open brazier it flickers like the fire it is.
                        l.NoGlow = FireSprites.HasFlames(map, x, z);
                        l.Color = l.NoGlow ? BrazierColor : LampColor;
                        l.Intensity = 1.0f;
                        l.Flicker = l.NoGlow ? 0.1f : 0.03f;
                        l.Height = 1.64f;
                    }
                    _static.Add(l);
                }
            }
            // Burning buildings light up the night.
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                BuildingInfo bi = _world.Buildings[i];
                if (!bi.OnFire) continue;
                float cx = bi.X + bi.W * 0.5f, cz = bi.Z + bi.H * 0.5f;
                if (cx < x0 - 10 || cx > x1 + 10 || cz < z0 - 10 || cz > z1 + 10) continue;
                LightSource l = new LightSource();
                l.X = cx;
                l.Z = cz;
                l.Radius = Mathf.Max(bi.W, bi.H) * 0.6f + 5f;
                l.Color = FireColor;
                l.Intensity = 1.3f;
                l.Flicker = 0.25f;
                l.Seed = bi.Id;
                l.Height = 0f;
                _static.Add(l);
            }
        }

        void UpdateEnclosure(int tx, int tz)
        {
            if (tx == _encX && tz == _encZ && _world.TileVersion == _encVersion) return;
            _encX = tx;
            _encZ = tz;
            _encVersion = _world.TileVersion;
            _enclosed = _solver.Solve(_world.Map, tx, tz, EnclosureLimit);
            _inside.Clear();
            if (_enclosed) _inside.AddRange(_solver.Inside);
        }

        void BuildVisibility()
        {
            TileMap map = _world.Map;
            if (Interior != null && Interior.Kind == BuildingKind.House)
            {
                for (int z = 0; z < Size; z++)
                    for (int x = 0; x < Size; x++)
                        _vis[z * Size + x] = Interior.InteriorContains(_ox + x, _oz + z) ? (byte)255 : (byte)0;
                return;
            }
            if (_enclosed)
            {
                for (int i = 0; i < _vis.Length; i++) _vis[i] = 0;
                int w = map.Width;
                for (int k = 0; k < _inside.Count; k++)
                {
                    int idx = _inside[k];
                    int x = idx % w - _ox, z = idx / w - _oz;
                    // The room and the walls around it stay visible.
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        int zz = z + dz;
                        if (zz < 0 || zz >= Size) continue;
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx;
                            if (xx < 0 || xx >= Size) continue;
                            _vis[zz * Size + xx] = 255;
                        }
                    }
                }
                return;
            }
            // Not enclosed: the main world and the interior zone never show at the same time.
            int split = _world.MainWidth - _ox;
            for (int z = 0; z < Size; z++)
            {
                for (int x = 0; x < Size; x++)
                {
                    bool interiorTile = x >= split;
                    _vis[z * Size + x] = interiorTile == Indoors ? (byte)255 : (byte)0;
                }
            }
        }

        Texture2D _mist;
        void Moonlight(float dark)
        {
            if (_mist == null)
            {
                TextAsset tex = Resources.Load<TextAsset>("HotW/Mist");
                if (tex == null) return;
                _mist = new Texture2D(2,2,TextureFormat.RGBA32,false);
                _mist.LoadImage(tex.bytes);
                _mist.wrapMode = TextureWrapMode.Repeat;
                _mist.filterMode = FilterMode.Bilinear;
                _mist.Apply(false,true);
            }
            Shader.SetGlobalTexture("_HotWMistMap",_mist);
            // Night weather is independent of the optional black distance fade.
            Shader.SetGlobalFloat("_HotWMist",Indoors ? 0f : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,1f,dark)));
        }

        public void Dispose()
        {
            Shader.SetGlobalFloat("_HotWMist",0f);
            if (_mist != null) Object.Destroy(_mist);
            if (_tex != null) Object.Destroy(_tex);
            HotWMaterials.ResetLight();
        }
    }
}
