using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Colours for tiles, blocks and factions. The world is drawn as vertex-coloured low-poly geometry so
    /// it works without any art; tweak these values to restyle it.
    /// </summary>
    public static class TilePalette
    {
        static readonly Color[] Grounds =
        {
            new Color(0f, 0f, 0f),          // Void
            new Color(0.44f, 0.035f, 0.03f), // Grass: West Wood's deep red
            new Color(0.40f, 0.33f, 0.24f), // Dirt
            new Color(0.70f, 0.61f, 0.42f), // Sand
            new Color(0.80f, 0.84f, 0.88f), // Snow
            new Color(0.31f, 0.29f, 0.29f), // Ash
            new Color(0.29f, 0.28f, 0.20f), // Mud
            new Color(0.30f, 0.21f, 0.32f), // Blight
            new Color(0.47f, 0.47f, 0.49f), // Stone
            new Color(0.48f, 0.35f, 0.24f), // Wood floor
            new Color(0.15f, 0.27f, 0.40f), // Water
            new Color(0.45f, 0.41f, 0.35f), // Road
            new Color(0.34f, 0.055f, 0.06f), // Lawn: mown, duller than the wild grass
        };

        public static Color FromHex(uint c)
        {
            return new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, 1f);
        }

        public static Color Faction(int faction)
        {
            return FromHex(Factions.Get(faction).Color);
        }

        public static Color Ground(byte g)
        {
            return g < Grounds.Length ? Grounds[g] : Grounds[0];
        }

        /// <summary>Ground colour with a little per-tile variation so large areas do not look flat.</summary>
        public static Color GroundAt(byte g, int x, int z)
        {
            Color c = Ground(g);
            float n = MathUtil.Hash01(91u, x, z);
            float v = 0.93f + n * 0.12f;
            if (g == GroundType.WoodFloor)
            {
                // Planks: alternate rows.
                v = (z & 1) == 0 ? 0.95f : 1.05f;
                v += (MathUtil.Hash01(5u, x / 3, z) - 0.5f) * 0.08f;
            }
            else if (g == GroundType.Road)
            {
                v = 0.92f + n * 0.16f;
            }
            else if (g == GroundType.Water)
            {
                v = 0.95f + n * 0.08f;
            }
            return new Color(c.r * v, c.g * v, c.b * v, 1f);
        }

        /// <summary>Tree canopy colour by the ground it grows on (each biome has its own trees).</summary>
        public static Color Canopy(byte ground, int x, int z)
        {
            Color c;
            switch (ground)
            {
                case GroundType.Snow: c = new Color(0.26f, 0.40f, 0.36f); break;
                case GroundType.Ash: c = new Color(0.24f, 0.19f, 0.17f); break;
                case GroundType.Mud: c = new Color(0.25f, 0.33f, 0.17f); break;
                case GroundType.Sand: c = new Color(0.44f, 0.47f, 0.22f); break;
                case GroundType.Blight: c = new Color(0.30f, 0.17f, 0.30f); break;
                case GroundType.Dirt: c = new Color(0.24f, 0.33f, 0.16f); break;
                case GroundType.Grass: c = new Color(0.1f, 0.06f, 0.06f); break; // West Wood's black pines
                default: c = new Color(0.17f, 0.34f, 0.15f); break;
            }
            float v = 0.9f + MathUtil.Hash01(17u, x, z) * 0.2f;
            return new Color(c.r * v, c.g * v, c.b * v, 1f);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1f);
        }

        public static Color Scale(Color c, float v)
        {
            return new Color(c.r * v, c.g * v, c.b * v, c.a);
        }
    }
}
