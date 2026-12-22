using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Textures the game makes for grounds that have no art yet, so every ground is drawn textured and blends with
    /// its neighbours instead of showing one flat colour per tile. Each is 128 pixels square (4 tiles at 32 pixels
    /// per tile) and repeats seamlessly: soft mottling in the ground's palette colour (TilePalette), stone
    /// flags for stone and roads, and planks for wooden floors. Art saved as ground_name.png replaces them.
    /// </summary>
    public static class GroundPlaceholders
    {
        public const int Size = 128;

        public static Texture2D Make(byte ground)
        {
            Color c = TilePalette.Ground(ground);
            Color32[] px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float v = Shade(ground, x, y);
                    px[y * Size + x] = new Color32(Byte(c.r * v), Byte(c.g * v), Byte(c.b * v), 255);
                }
            }
            Texture2D t = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            t.name = "ground_" + WorldArt.GroundKey(ground) + " (made by the game)";
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Repeat;
            t.SetPixels32(px);
            // Kept readable: the world atlas is packed from it.
            t.Apply(false, false);
            return t;
        }

        static byte Byte(float v)
        {
            return (byte)Mathf.Clamp(Mathf.Round(v * 255f), 0f, 255f);
        }

        /// <summary>How much brighter or darker than the palette colour a pixel is.</summary>
        static float Shade(byte ground, int x, int y)
        {
            switch (ground)
            {
                case GroundType.Stone: return Flags(x, y, 16, 0.12f, 401u);
                case GroundType.Road: return Flags(x, y, 8, 0.16f, 409u);
                case GroundType.WoodFloor: return Planks(x, y);
                case GroundType.Water: return Water(x, y);
                case GroundType.Dirt: return Mottle(x, y, 0.12f, 0.06f, -0.16f, 421u);
                case GroundType.Mud: return Mottle(x, y, 0.13f, 0.03f, -0.12f, 431u);
                case GroundType.Sand: return Mottle(x, y, 0.06f, 0.05f, 0.1f, 433u);
                case GroundType.Snow: return Mottle(x, y, 0.04f, 0.02f, -0.06f, 439u);
                case GroundType.Ash: return Mottle(x, y, 0.1f, 0.05f, -0.2f, 443u);
                case GroundType.Blight: return Mottle(x, y, 0.11f, 0.04f, -0.15f, 449u);
                default: return Mottle(x, y, 0.1f, 0.03f, -0.1f, 457u);
            }
        }

        /// <summary>Patches from a tile across down to a few pixels, plus scattered specks (pebbles, grains).</summary>
        static float Mottle(int x, int y, float amount, float specks, float speck, uint seed)
        {
            float n = 0.35f * Noise(x, y, 4, 4, seed) + 0.33f * Noise(x, y, 8, 8, seed + 1u) + 0.2f * Noise(x, y, 16, 16, seed + 2u) + 0.12f * Noise(x, y, 32, 32, seed + 3u);
            float v = 1f + (n - 0.5f) * 2f * amount;
            if (MathUtil.Hash01(seed + 4u, x, y) < specks) v += speck;
            return v;
        }

        /// <summary>Flagstones (stone floors, or cobbles for roads) in offset rows, with dark joints.</summary>
        static float Flags(int x, int y, int stone, float tones, uint seed)
        {
            int row = y / stone;
            int across = Size / stone;
            int xx = (x + ((row & 1) != 0 ? stone / 2 : 0)) % Size;
            int col = xx / stone;
            int lx = xx % stone, ly = y % stone;
            if (lx == 0 || ly == 0) return 0.74f;
            float tone = 1f + (MathUtil.Hash01(seed, col % across, row) - 0.5f) * 2f * tones;
            float grain = (Noise(x, y, 32, 32, seed + 1u) - 0.5f) * 0.08f;
            // Slightly darker rims round each stone off.
            if (lx == 1 || ly == 1 || lx == stone - 1 || ly == stone - 1) tone -= 0.04f;
            return tone + grain;
        }

        /// <summary>Wooden planks a quarter of a tile wide, of varying lengths, with grain along them.</summary>
        static float Planks(int x, int y)
        {
            const int wide = 8;
            int row = y / wide;
            int start = (row * 13) % 32;
            int xx = (x + start) % Size;
            int col = xx / 32;
            if (y % wide == 0 || xx % 32 == 0) return 0.72f;
            float tone = 1f + (MathUtil.Hash01(461u, col, row) - 0.5f) * 0.16f;
            float grain = (Noise(x, y, 4, 32, 463u) - 0.5f) * 0.1f;
            return tone + grain;
        }

        /// <summary>Calm water: long soft ripples running east-west and a few glints.</summary>
        static float Water(int x, int y)
        {
            float n = 0.6f * Noise(x, y, 4, 16, 467u) + 0.4f * Noise(x, y, 8, 32, 469u);
            float v = 1f + (n - 0.5f) * 0.24f;
            if (n > 0.62f && MathUtil.Hash01(471u, x, y) < 0.04f) v += 0.18f;
            return v;
        }

        /// <summary>Smooth value noise that repeats every Size pixels, with cellsX by cellsY cells.</summary>
        static float Noise(int x, int y, int cellsX, int cellsY, uint seed)
        {
            float fx = x * cellsX / (float)Size, fy = y * cellsY / (float)Size;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int x1 = (x0 + 1) % cellsX, y1 = (y0 + 1) % cellsY;
            x0 %= cellsX;
            y0 %= cellsY;
            float a = MathUtil.Hash01(seed, x0, y0);
            float b = MathUtil.Hash01(seed, x1, y0);
            float c = MathUtil.Hash01(seed, x0, y1);
            float d = MathUtil.Hash01(seed, x1, y1);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }
    }
}
