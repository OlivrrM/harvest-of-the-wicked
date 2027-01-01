using System;
using System.Collections.Generic;

namespace HotW.Shared
{
    public struct ProjectileState
    {
        public float X, Z;
        public float DirX, DirZ;
        public float Speed;
        public float RangeLeft;
        /// <summary>Remaining ricochet budget. A bounce costs the surface's ricochet decay.</summary>
        public float RicochetLeft;
        public float Traveled;
        /// <summary>Distance flown since the last bounce (firearm damage grows with it and resets on a ricochet).</summary>
        public float SinceBounce;
        public int Bounces;
        public bool Dead;

        public static ProjectileState Create(float x, float z, float angle, float speed, float range, float ricochet)
        {
            ProjectileState p = new ProjectileState();
            p.X = x;
            p.Z = z;
            p.DirX = (float)Math.Cos(angle);
            p.DirZ = (float)Math.Sin(angle);
            p.Speed = speed;
            p.RangeLeft = range;
            p.RicochetLeft = ricochet;
            return p;
        }
    }

    /// <summary>A straight piece of a projectile's path during one step (used for entity hit tests).</summary>
    public struct PathSegment
    {
        public float X0, Z0, X1, Z1;
        public int Bounces;
        /// <summary>Distance flown since the last bounce at the start of the segment.</summary>
        public float Dist0;

        /// <summary>Distance flown since the last bounce at parameter t (0..1) along the segment.</summary>
        public float DistAt(float t)
        {
            float dx = X1 - X0, dz = Z1 - Z0;
            return Dist0 + (float)Math.Sqrt(dx * dx + dz * dz) * t;
        }
    }

    public struct WallImpact
    {
        public int TileX, TileZ;
        public float X, Z;
        public bool Bounced;
    }

    /// <summary>
    /// Projectile motion through the tile grid with ricochet. Projectiles only bounce off tiles, never off
    /// entities, which is what makes ricochet cheap enough to compute for a real-time online game.
    /// </summary>
    public static class ProjectileSim
    {
        public const int MaxBounces = 32;
        const float Nudge = 0.002f;

        public static void Step(TileMap map, ref ProjectileState p, float dt, List<PathSegment> segments, List<WallImpact> impacts)
        {
            if (p.Dead) return;
            float dist = p.Speed * dt;
            if (dist > p.RangeLeft) dist = p.RangeLeft;
            float remaining = dist;
            int guard = 0;
            while (remaining > 1e-5f && !p.Dead && guard++ < 16)
            {
                float t;
                int tx, tz, nx, nz;
                if (!Raycast(map, p.X, p.Z, p.DirX, p.DirZ, remaining, out t, out tx, out tz, out nx, out nz))
                {
                    float ex = p.X + p.DirX * remaining, ez = p.Z + p.DirZ * remaining;
                    AddSegment(segments, p.X, p.Z, ex, ez, p.Bounces, p.SinceBounce);
                    p.X = ex;
                    p.Z = ez;
                    p.SinceBounce += remaining;
                    remaining = 0f;
                    break;
                }
                float hx = p.X + p.DirX * t, hz = p.Z + p.DirZ * t;
                AddSegment(segments, p.X, p.Z, hx, hz, p.Bounces, p.SinceBounce);
                p.SinceBounce += t;
                remaining -= t;
                float decay = map.RicochetDecay(tx, tz);
                bool bounce = t > 0f && p.RicochetLeft + 1e-4f >= decay && p.Bounces < MaxBounces;
                if (impacts != null)
                {
                    WallImpact w = new WallImpact();
                    w.TileX = tx;
                    w.TileZ = tz;
                    w.X = hx;
                    w.Z = hz;
                    w.Bounced = bounce;
                    impacts.Add(w);
                }
                if (bounce)
                {
                    p.RicochetLeft -= decay;
                    p.Bounces++;
                    p.SinceBounce = 0f;
                    if (nx != 0) p.DirX = -p.DirX;
                    if (nz != 0) p.DirZ = -p.DirZ;
                    p.X = hx + nx * Nudge;
                    p.Z = hz + nz * Nudge;
                }
                else
                {
                    p.X = hx;
                    p.Z = hz;
                    p.Dead = true;
                }
            }
            p.RangeLeft -= dist;
            p.Traveled += dist;
            if (p.RangeLeft <= 1e-4f) p.Dead = true;
        }

        static void AddSegment(List<PathSegment> segments, float x0, float z0, float x1, float z1, int bounces, float dist0)
        {
            if (segments == null) return;
            PathSegment s = new PathSegment();
            s.X0 = x0;
            s.Z0 = z0;
            s.X1 = x1;
            s.Z1 = z1;
            s.Bounces = bounces;
            s.Dist0 = dist0;
            segments.Add(s);
        }

        /// <summary>
        /// Grid traversal (Amanatides and Woo). Returns true when a projectile-blocking tile is hit within
        /// maxDist. (nx, nz) is the surface normal of the face that was hit.
        /// </summary>
        public static bool Raycast(TileMap map, float x, float z, float dx, float dz, float maxDist,
            out float t, out int hitX, out int hitZ, out int nx, out int nz)
        {
            t = 0f;
            nx = 0;
            nz = 0;
            int tx = MathUtil.FloorToInt(x), tz = MathUtil.FloorToInt(z);
            hitX = tx;
            hitZ = tz;
            if (HitTile(map, tx, tz, x, z, dx, dz, 0f, 0, 0, maxDist, out t, out nx, out nz)) return true;

            int stepX = dx > 0f ? 1 : (dx < 0f ? -1 : 0);
            int stepZ = dz > 0f ? 1 : (dz < 0f ? -1 : 0);
            float adx = Math.Abs(dx), adz = Math.Abs(dz);
            float tMaxX = stepX != 0 ? ((stepX > 0 ? (tx + 1 - x) : (x - tx)) / adx) : float.MaxValue;
            float tMaxZ = stepZ != 0 ? ((stepZ > 0 ? (tz + 1 - z) : (z - tz)) / adz) : float.MaxValue;
            float tDeltaX = stepX != 0 ? 1f / adx : float.MaxValue;
            float tDeltaZ = stepZ != 0 ? 1f / adz : float.MaxValue;

            for (int iter = 0; iter < 1024; iter++)
            {
                if (tMaxX < tMaxZ - 1e-6f)
                {
                    if (tMaxX > maxDist) return false;
                    tx += stepX;
                    if (HitTile(map, tx, tz, x, z, dx, dz, tMaxX, -stepX, 0, maxDist, out t, out nx, out nz))
                    {
                        hitX = tx; hitZ = tz;
                        return true;
                    }
                    tMaxX += tDeltaX;
                }
                else if (tMaxZ < tMaxX - 1e-6f)
                {
                    if (tMaxZ > maxDist) return false;
                    tz += stepZ;
                    if (HitTile(map, tx, tz, x, z, dx, dz, tMaxZ, 0, -stepZ, maxDist, out t, out nx, out nz))
                    {
                        hitX = tx; hitZ = tz;
                        return true;
                    }
                    tMaxZ += tDeltaZ;
                }
                else
                {
                    // Passing exactly through a tile corner. Only whole-tile hitboxes reach the corner; a smaller
                    // box in the diagonal tile is tested once the ray is inside it.
                    float tc = tMaxX;
                    if (tc > maxDist || tc == float.MaxValue) return false;
                    bool bx = FullShot(map, tx + stepX, tz);
                    bool bz = FullShot(map, tx, tz + stepZ);
                    bool bd = FullShot(map, tx + stepX, tz + stepZ);
                    if (bx && bz) { t = tc; hitX = tx + stepX; hitZ = tz; nx = -stepX; nz = -stepZ; return true; }
                    if (bx) { t = tc; hitX = tx + stepX; hitZ = tz; nx = -stepX; nz = 0; return true; }
                    if (bz) { t = tc; hitX = tx; hitZ = tz + stepZ; nx = 0; nz = -stepZ; return true; }
                    if (bd) { t = tc; hitX = tx + stepX; hitZ = tz + stepZ; nx = -stepX; nz = -stepZ; return true; }
                    tx += stepX;
                    tz += stepZ;
                    if (HitTile(map, tx, tz, x, z, dx, dz, tc, -stepX, -stepZ, maxDist, out t, out nx, out nz))
                    {
                        hitX = tx; hitZ = tz;
                        return true;
                    }
                    tMaxX += tDeltaX;
                    tMaxZ += tDeltaZ;
                }
            }
            return false;
        }

        static bool FullShot(TileMap map, int tx, int tz)
        {
            if (!map.BlocksProjectiles(tx, tz)) return false;
            TileMap.Box box=map.HitShape(tx,tz,true).First;
            return box.Left<=tx && box.Right>=tx+1 && box.Bottom<=tz && box.Top>=tz+1;
        }

        /// <summary>
        /// Whether the ray, having entered tile (tx, tz) at tEnter through the face with normal (enx, enz), hits
        /// the tile's hitbox: the whole tile, or all parts of a thin prop.
        /// </summary>
        static bool HitTile(TileMap map, int tx, int tz, float x, float z, float dx, float dz, float tEnter,
            int enx, int enz, float maxDist, out float t, out int nx, out int nz)
        {
            t = 0f;
            nx = 0;
            nz = 0;
            if (!map.BlocksProjectiles(tx, tz)) return false;
            TileMap.Shape shape=map.HitShape(tx,tz,true);
            bool hit=false;
            for(int i=0;i<shape.Count;i++)
            {
                TileMap.Box b=shape[i];
                if(b.Left<=tx && b.Right>=tx+1 && b.Bottom<=tz && b.Top>=tz+1)
                {
                    t=tEnter; nx=enx; nz=enz;
                    return true;
                }
                float at; int fx,fz;
                if(RayBox(x,z,dx,dz,b.Left,b.Right,b.Bottom,b.Top,maxDist,out at,out fx,out fz) && (!hit || at<t))
                {
                    hit=true; t=at; nx=fx; nz=fz;
                }
            }
            return hit;
        }

        /// <summary>Slab test: the first t in [0, maxDist] where the ray meets the box, and the normal of that face.</summary>
        internal static bool RayBox(float x, float z, float dx, float dz, float x0, float x1, float z0, float z1,
            float maxDist, out float t, out int nx, out int nz)
        {
            t = 0f;
            nx = 0;
            nz = 0;
            float tmin = 0f, tmax = maxDist;
            int ax = 0, az = 0;
            if (dx != 0f)
            {
                float a = (x0 - x) / dx, b = (x1 - x) / dx;
                if (a > b) { float tmp = a; a = b; b = tmp; }
                if (a > tmin) { tmin = a; ax = dx > 0f ? -1 : 1; az = 0; }
                if (b < tmax) tmax = b;
            }
            else if (x <= x0 || x >= x1) return false;
            if (dz != 0f)
            {
                float a = (z0 - z) / dz, b = (z1 - z) / dz;
                if (a > b) { float tmp = a; a = b; b = tmp; }
                if (a > tmin) { tmin = a; az = dz > 0f ? -1 : 1; ax = 0; }
                if (b < tmax) tmax = b;
            }
            else if (z <= z0 || z >= z1) return false;
            if (tmin > tmax) return false;
            t = tmin; nx = ax; nz = az;
            return true;
        }

        /// <summary>
        /// Traces the full path a projectile would take (used to draw the firearm aim line, including bounces).
        /// Points are appended to xs/zs; the first point is the origin.
        /// </summary>
        public static void TracePath(TileMap map, float x, float z, float angle, float range, float ricochet,
            List<float> xs, List<float> zs)
        {
            ProjectileState p = ProjectileState.Create(x, z, angle, 1f, range, ricochet);
            xs.Add(x);
            zs.Add(z);
            int guard = 0;
            float remaining = range;
            while (remaining > 1e-4f && guard++ < MaxBounces + 2)
            {
                float t;
                int tx, tz, nx, nz;
                if (!Raycast(map, p.X, p.Z, p.DirX, p.DirZ, remaining, out t, out tx, out tz, out nx, out nz))
                {
                    xs.Add(p.X + p.DirX * remaining);
                    zs.Add(p.Z + p.DirZ * remaining);
                    return;
                }
                float hx = p.X + p.DirX * t, hz = p.Z + p.DirZ * t;
                xs.Add(hx);
                zs.Add(hz);
                remaining -= t;
                float decay = map.RicochetDecay(tx, tz);
                if (t <= 0f || p.RicochetLeft + 1e-4f < decay || p.Bounces >= MaxBounces) return;
                p.RicochetLeft -= decay;
                p.Bounces++;
                if (nx != 0) p.DirX = -p.DirX;
                if (nz != 0) p.DirZ = -p.DirZ;
                p.X = hx + nx * Nudge;
                p.Z = hz + nz * Nudge;
            }
        }
    }
}
