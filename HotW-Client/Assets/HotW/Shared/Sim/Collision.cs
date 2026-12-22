using System;

namespace HotW.Shared
{
    /// <summary>
    /// Axis separated box-vs-tile collision, against each tile's hitbox (the whole tile, or a smaller centred
    /// square for thin props). Entities only ever collide with tiles (never with each other),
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
                    if (ResolveX(map, x, ref nx, z, sx, radius, faction)) blocked = true;
                    x = nx;
                }
                if (sz != 0f)
                {
                    float nz = z + sz;
                    if (ResolveZ(map, x, z, ref nz, sz, radius, faction)) blocked = true;
                    z = nz;
                }
            }
            return blocked;
        }

        // Each blocking tile blocks with a box inside it (TileMap.MoveBox: 0.5 is the whole tile, less for thin
        // props like trees; chain-link's box lies along the tile's edge). A box only stops the mover when its leading edge crosses the box's face
        // during this step, so a mover that somehow starts inside a box can still walk out of it.

        static bool ResolveX(TileMap map, float ox, ref float nx, float z, float dir, float r, int faction)
        {
            int z0 = MathUtil.FloorToInt(z - r + Eps);
            int z1 = MathUtil.FloorToInt(z + r - Eps);
            bool hit = false;
            if (dir > 0f)
            {
                float best = nx;
                int tx1 = MathUtil.FloorToInt(nx + r);
                for (int tx = MathUtil.FloorToInt(ox + r); tx <= tx1; tx++)
                    for (int tz = z0; tz <= z1; tz++)
                    {
                        if (!map.BlocksMovement(tx, tz, faction)) continue;
                        float bx, bz, h, hz;
                        map.MoveBox(tx, tz, out bx, out bz, out h, out hz);
                        float cz = tz + 0.5f + bz;
                        if (z + r <= cz - hz + Eps || z - r >= cz + hz - Eps) continue;
                        float face = tx + 0.5f + bx - h;
                        if (ox + r > face + Eps || nx + r <= face) continue;
                        if (face - r - Eps < best) best = face - r - Eps;
                        hit = true;
                    }
                nx = best;
            }
            else
            {
                float best = nx;
                int tx0 = MathUtil.FloorToInt(nx - r);
                for (int tx = MathUtil.FloorToInt(ox - r); tx >= tx0; tx--)
                    for (int tz = z0; tz <= z1; tz++)
                    {
                        if (!map.BlocksMovement(tx, tz, faction)) continue;
                        float bx, bz, h, hz;
                        map.MoveBox(tx, tz, out bx, out bz, out h, out hz);
                        float cz = tz + 0.5f + bz;
                        if (z + r <= cz - hz + Eps || z - r >= cz + hz - Eps) continue;
                        float face = tx + 0.5f + bx + h;
                        if (ox - r < face - Eps || nx - r >= face) continue;
                        if (face + r + Eps > best) best = face + r + Eps;
                        hit = true;
                    }
                nx = best;
            }
            return hit;
        }

        static bool ResolveZ(TileMap map, float x, float oz, ref float nz, float dir, float r, int faction)
        {
            int x0 = MathUtil.FloorToInt(x - r + Eps);
            int x1 = MathUtil.FloorToInt(x + r - Eps);
            bool hit = false;
            if (dir > 0f)
            {
                float best = nz;
                int tz1 = MathUtil.FloorToInt(nz + r);
                for (int tz = MathUtil.FloorToInt(oz + r); tz <= tz1; tz++)
                    for (int tx = x0; tx <= x1; tx++)
                    {
                        if (!map.BlocksMovement(tx, tz, faction)) continue;
                        float bx, bz, hx, h;
                        map.MoveBox(tx, tz, out bx, out bz, out hx, out h);
                        float cx = tx + 0.5f + bx;
                        if (x + r <= cx - hx + Eps || x - r >= cx + hx - Eps) continue;
                        float face = tz + 0.5f + bz - h;
                        if (oz + r > face + Eps || nz + r <= face) continue;
                        if (face - r - Eps < best) best = face - r - Eps;
                        hit = true;
                    }
                nz = best;
            }
            else
            {
                float best = nz;
                int tz0 = MathUtil.FloorToInt(nz - r);
                for (int tz = MathUtil.FloorToInt(oz - r); tz >= tz0; tz--)
                    for (int tx = x0; tx <= x1; tx++)
                    {
                        if (!map.BlocksMovement(tx, tz, faction)) continue;
                        float bx, bz, hx, h;
                        map.MoveBox(tx, tz, out bx, out bz, out hx, out h);
                        float cx = tx + 0.5f + bx;
                        if (x + r <= cx - hx + Eps || x - r >= cx + hx - Eps) continue;
                        float face = tz + 0.5f + bz + h;
                        if (oz - r < face - Eps || nz - r >= face) continue;
                        if (face + r + Eps > best) best = face + r + Eps;
                        hit = true;
                    }
                nz = best;
            }
            return hit;
        }

        /// <summary>Whether an entity box at (x, z) overlaps any tile hitbox that blocks it.</summary>
        public static bool Overlaps(TileMap map, float x, float z, float r, int faction)
        {
            int x0 = MathUtil.FloorToInt(x - r + Eps), x1 = MathUtil.FloorToInt(x + r - Eps);
            int z0 = MathUtil.FloorToInt(z - r + Eps), z1 = MathUtil.FloorToInt(z + r - Eps);
            for (int tz = z0; tz <= z1; tz++)
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (!map.BlocksMovement(tx, tz, faction)) continue;
                    float bx, bz, hx, hz;
                    map.MoveBox(tx, tz, out bx, out bz, out hx, out hz);
                    float cx = tx + 0.5f + bx, cz = tz + 0.5f + bz;
                    if (x + r > cx - hx + Eps && x - r < cx + hx - Eps && z + r > cz - hz + Eps && z - r < cz + hz - Eps)
                        return true;
                }
            return false;
        }

        /// <summary>Whether a box entity at (x, z) touches tile (tx, tz).</summary>
        public static bool TouchesTile(float x, float z, float r, int tx, int tz)
        {
            return x + r > tx && x - r < tx + 1 && z + r > tz && z - r < tz + 1;
        }
    }
}
