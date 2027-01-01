using System;

namespace HotW.Shared
{
    /// <summary>
    /// Melee time, direction and contact shapes shared by prediction, presentation and server hits.
    /// </summary>
    public static class MeleeSim
    {
        // Presentation only. SweepHits always uses the full weapon range.
        // Harvest targets sit on the same horizontal plane as mouse aim.
        public const float MarkRadius = .165f;
        public static void Mark(int x, int z, int hp, out float mx, out float mz)
        {
            double angle = (x * 13 + z * 7 + hp * .145) % (Math.PI * 2);
            mx = x + .5f + .295f*(float)Math.Cos(angle);
            mz = z + .5f + .295f*(float)Math.Sin(angle);
        }

        public static bool OnMark(float x, float z, float aim, float distance, float mx, float mz)
        {
            float dx = mx-x, dz = mz-z;
            float c = (float)Math.Cos(aim), s = (float)Math.Sin(aim);
            if (distance == 0) distance = Math.Max(0,dx*c + dz*s);
            dx -= c*distance; dz -= s*distance;
            return dx*dx+dz*dz <= MarkRadius*MarkRadius;
        }

        // One trunk per stroke. Check the path to the trunk, including any intervening walls.
        public static int TreeTarget(TileMap map, float x, float z, float aim, float range)
        {
            float dx = (float)Math.Cos(aim), dz = (float)Math.Sin(aim);
            float best = float.MaxValue;
            int result = -1;
            int r = (int)Math.Ceiling(range+.2f);
            for (int a = (int)x-r; a <= (int)x+r; a++)
            for (int b = (int)z-r; b <= (int)z+r; b++)
            {
                if (map.BlockAt(a,b) != BlockType.Tree) continue;
                float u = a+.5f-x, v = b+.5f-z, d = (float)Math.Sqrt(u*u+v*v);
                float across = Math.Abs(u*dz-v*dx);
                if (d > range+.19f || d < .01f || u*dx+v*dz < d*.48f || across > .48f || across+d*.1f >= best) continue;
                int hx,hz,nx,nz; float t;
                if (ProjectileSim.Raycast(map,x,z,u/d,v/d,d,out t,out hx,out hz,out nx,out nz) && (hx != a || hz != b)) continue;
                result = map.Index(a,b);
                best = across+d*.1f;
            }
            return result;
        }

        public const float SwipeVisualFraction = .8f;

        // Preparation is separate from the swing. Keep a readable minimum even on fast weapons.
        public const float AdvanceWindup = .46f, AdvanceCooldown = 2.8f, AdvanceLimit = 1.65f;
        public static float NpcWindup(float cooldown)
        {
            return MathUtil.Clamp(cooldown * .35f, .32f, .45f);
        }

        public static float NpcInterval(float cooldown, float windup)
        {
            return Math.Max(cooldown, windup + SwingDuration(cooldown) + .18f);
        }

        // Times are fractions of SwingDuration. Bite contact is the first closed-jaw pose.
        public const float BiteContact = .59f;
        public const float RakeContact = .64f;
        public const float ScratchStart = .16f, ScratchEnd = .85f;
        public const float BiteRadius = .36f, RakeHalfWidth = .22f;

        public static float ScratchAngle(float aim, float t)
        {
            float u = MathUtil.Clamp01((t - ScratchStart) / (ScratchEnd - ScratchStart));
            return aim + (1f - 2f * u) * 48f * MathUtil.Deg2Rad;
        }

        /// <summary>Test the whole interval crossed this tick, even when a short contact falls between ticks.</summary>
        public static bool Active(MeleeStyle style, float previous, float current)
        {
            if (style == MeleeStyle.Scratch) return current >= ScratchStart && previous < ScratchEnd;
            if (style == MeleeStyle.Swing) return true;
            float at = style == MeleeStyle.Bite ? BiteContact : RakeContact;
            return previous < at && current >= at;
        }

        public static float AttackAngle(MeleeStyle style, float aim, float t, bool playerSwipe)
        {
            if (style == MeleeStyle.Swing) return BladeAngle(aim, t, playerSwipe);
            if (style == MeleeStyle.Scratch) return ScratchAngle(aim, t);
            return aim;
        }

        // Test the target circle against a disc at the muzzle or a narrow forward rectangle.
        // The furthest direct contact stays at the weapon's existing reach.
        public static bool Hits(MeleeStyle style, float cx, float cz, float range, float a0, float a1,
            float tx, float tz, float tr)
        {
            if (style == MeleeStyle.Swing || style == MeleeStyle.Scratch)
                return SweepHits(cx, cz, range, a0, a1, tx, tz, tr);

            float dx = tx - cx, dz = tz - cz;
            float c = (float)Math.Cos(a1), s = (float)Math.Sin(a1);
            float along = dx * c + dz * s, across = dz * c - dx * s;
            if (style == MeleeStyle.Bite)
            {
                float radius = range * BiteRadius;
                along -= range - radius;
                return along * along + across * across <= (tr + radius) * (tr + radius);
            }
            along -= MathUtil.Clamp(along, 0f, range);
            across = Math.Max(0f, Math.Abs(across) - range * RakeHalfWidth);
            return along * along + across * across <= tr * tr;
        }

        public static float HalfArc { get { return Balance.MeleeArcDegrees * 0.5f * MathUtil.Deg2Rad; } }

        public static float SwingDuration(float cooldown)
        {
            return MathUtil.Clamp(cooldown * 0.45f, 0.12f, 0.28f);
        }

        /// <summary>Player openers run right to left. Backhands, NPC attacks and pistol whips run the other way.</summary>
        public static float BladeAngle(float aim, float t, bool playerSwipe = true)
        {
            float offset = (2f * MathUtil.Clamp01(t) - 1f) * HalfArc;
            return playerSwipe ? aim + offset : aim - offset;
        }

        /// <summary>
        /// Whether a circle (tx, tz, tr) is touched by a blade of length 'range' pivoting at (cx, cz) while it
        /// sweeps between two unwrapped blade angles in either direction.
        /// </summary>
        public static bool SweepHits(float cx, float cz, float range, float a0, float a1, float tx, float tz, float tr)
        {
            float dx = tx - cx, dz = tz - cz;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d - tr > range) return false;
            if (d <= tr) return true;
            float ang = (float)Math.Atan2(dz, dx);
            float half = (float)Math.Asin(Math.Min(1f, tr / d));
            float mid = (a0 + a1) * 0.5f;
            return Math.Abs(MathUtil.WrapAngle(ang - mid)) <= Math.Abs(a1 - a0) * 0.5f + half;
        }

        // Thin timber sections must be struck on the actual board. A swept
        // sector first meets a rectangle on a boundary ray, corner or closest face.
        public static bool HitsBoards(TileMap.Shape shape,MeleeStyle style,float x,float z,float range,float a0,float a1)
        {
            float c=(float)Math.Cos(a1), s=(float)Math.Sin(a1);
            for(int i=0;i<shape.Count;i++)
            {
                TileMap.Box b=shape[i];
                if(style==MeleeStyle.Swing || style==MeleeStyle.Scratch)
                {
                    float t; int nx,nz;
                    if(ProjectileSim.RayBox(x,z,c,s,b.Left,b.Right,b.Bottom,b.Top,range,out t,out nx,out nz) ||
                       ProjectileSim.RayBox(x,z,(float)Math.Cos(a0),(float)Math.Sin(a0),b.Left,b.Right,b.Bottom,b.Top,range,out t,out nx,out nz) ||
                       SweepHits(x,z,range,a0,a1,MathUtil.Clamp(x,b.Left,b.Right),MathUtil.Clamp(z,b.Bottom,b.Top),0)) return true;
                    for(int j=0;j<4;j++)
                        if(SweepHits(x,z,range,a0,a1,(j&1)==0?b.Left:b.Right,j<2?b.Bottom:b.Top,0)) return true;
                }
                else if(style==MeleeStyle.Bite)
                {
                    float r=range*BiteRadius, cx=x+(range-r)*c, cz=z+(range-r)*s;
                    float dx=cx-MathUtil.Clamp(cx,b.Left,b.Right), dz=cz-MathUtil.Clamp(cz,b.Bottom,b.Top);
                    if(dx*dx+dz*dz<=r*r) return true;
                }
                else
                {
                    // A rake is a directed rectangle. Check both pairs of axes.
                    float a=range*.5f, w=range*RakeHalfWidth, hx=(b.Right-b.Left)*.5f, hz=(b.Top-b.Bottom)*.5f;
                    float dx=b.Left+hx-x-a*c, dz=b.Bottom+hz-z-a*s;
                    float ac=Math.Abs(c), absSin=Math.Abs(s);
                    if(Math.Abs(dx)<=hx+a*ac+w*absSin && Math.Abs(dz)<=hz+a*absSin+w*ac &&
                       Math.Abs(dx*c+dz*s)<=a+hx*ac+hz*absSin && Math.Abs(dz*c-dx*s)<=w+hx*absSin+hz*ac) return true;
                }
            }
            return false;
        }

        /// <summary>Whether tile (x, z) is touched by the sweep (tested against its centre with a half-tile radius).</summary>
        public static bool SweepHitsTile(float cx, float cz, float range, float a0, float a1, int x, int z)
        {
            return SweepHits(cx, cz, range, a0, a1, x + 0.5f, z + 0.5f, 0.5f);
        }
    }
}
