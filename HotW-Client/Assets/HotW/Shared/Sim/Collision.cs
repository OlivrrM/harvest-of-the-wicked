using System;

namespace HotW.Shared
{
    /// <summary>
    /// Axis separated box-vs-tile collision. Entities only ever collide with tiles (never with each other),
    /// which keeps movement cheap, deterministic and easy to predict on the client.
    /// </summary>
    public static class Collision
    {
        const float Eps = 0.001f;
        const float MaxStep = 0.45f;

        /// <summary>Moves an entity by (dx, dz) and slides along walls. Returns true when something blocked it.</summary>
        public static bool Move(TileMap map, ref float x, ref float z, float dx, float dz, float radius, int faction)
        {
            bool blocked = false;
            float maxd = Math.Max(Math.Abs(dx), Math.Abs(dz));
            int steps = (int)Math.Ceiling(maxd / MaxStep);
            if (steps < 1) steps = 1;
            float sx = dx / steps, sz = dz / steps;
            for (int s = 0; s < steps; s++)
            {
                if (sx != 0f)
                {
                    float nx = x + sx;
                    if (ResolveX(map, ref nx, z, sx, radius, faction)) blocked = true;
                    x = nx;
                }
                if (sz != 0f)
                {
                    float nz = z + sz;
                    if (ResolveZ(map, x, ref nz, sz, radius, faction)) blocked = true;
                    z = nz;
                }
            }
            return blocked;
        }

        static bool ResolveX(TileMap map, ref float nx, float z, float dir, float r, int faction)
        {
            int z0 = MathUtil.FloorToInt(z - r + Eps);
            int z1 = MathUtil.FloorToInt(z + r - Eps);
            if (dir > 0f)
            {
                int tx = MathUtil.FloorToInt(nx + r);
                for (int tz = z0; tz <= z1; tz++)
                {
                    if (map.BlocksMovement(tx, tz, faction))
                    {
                        nx = tx - r - Eps;
                        return true;
                    }
                }
            }
            else
            {
                int tx = MathUtil.FloorToInt(nx - r);
                for (int tz = z0; tz <= z1; tz++)
                {
                    if (map.BlocksMovement(tx, tz, faction))
                    {
                        nx = tx + 1 + r + Eps;
                        return true;
                    }
                }
            }
            return false;
        }

        static bool ResolveZ(TileMap map, float x, ref float nz, float dir, float r, int faction)
        {
            int x0 = MathUtil.FloorToInt(x - r + Eps);
            int x1 = MathUtil.FloorToInt(x + r - Eps);
            if (dir > 0f)
            {
                int tz = MathUtil.FloorToInt(nz + r);
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (map.BlocksMovement(tx, tz, faction))
                    {
                        nz = tz - r - Eps;
                        return true;
                    }
                }
            }
            else
            {
                int tz = MathUtil.FloorToInt(nz - r);
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (map.BlocksMovement(tx, tz, faction))
                    {
                        nz = tz + 1 + r + Eps;
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>Whether an entity box at (x, z) overlaps any tile that blocks it.</summary>
        public static bool Overlaps(TileMap map, float x, float z, float r, int faction)
        {
            int x0 = MathUtil.FloorToInt(x - r + Eps), x1 = MathUtil.FloorToInt(x + r - Eps);
            int z0 = MathUtil.FloorToInt(z - r + Eps), z1 = MathUtil.FloorToInt(z + r - Eps);
            for (int tz = z0; tz <= z1; tz++)
                for (int tx = x0; tx <= x1; tx++)
                    if (map.BlocksMovement(tx, tz, faction)) return true;
            return false;
        }

        /// <summary>Whether a box entity at (x, z) touches tile (tx, tz).</summary>
        public static bool TouchesTile(float x, float z, float r, int tx, int tz)
        {
            return x + r > tx && x - r < tx + 1 && z + r > tz && z - r < tz + 1;
        }
    }
}
