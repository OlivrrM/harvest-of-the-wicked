using System;

namespace HotW.Shared
{
    /// <summary>
    /// Melee swipes sweep a blade from the attacker's left to right across the aim direction. Anything the
    /// blade touches during the sweep is hit once.
    /// </summary>
    public static class MeleeSim
    {
        public static float HalfArc { get { return Balance.MeleeArcDegrees * 0.5f * MathUtil.Deg2Rad; } }

        public static float SwingDuration(float cooldown)
        {
            return MathUtil.Clamp(cooldown * 0.45f, 0.12f, 0.28f);
        }

        /// <summary>Blade angle at normalized time t: starts at aim + half arc (left) and ends at aim - half arc (right).</summary>
        public static float BladeAngle(float aim, float t)
        {
            return aim + HalfArc - 2f * HalfArc * MathUtil.Clamp01(t);
        }

        /// <summary>
        /// Whether a circle (tx, tz, tr) is touched by a blade of length 'range' pivoting at (cx, cz) while it
        /// sweeps clockwise from angle a0 down to a1.
        /// </summary>
        public static bool SweepHits(float cx, float cz, float range, float a0, float a1, float tx, float tz, float tr)
        {
            float dx = tx - cx, dz = tz - cz;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d - tr > range) return false;
            if (d <= tr) return true;
            float ang = (float)Math.Atan2(dz, dx);
            float half = (float)Math.Asin(Math.Min(1f, tr / d));
            float span = a0 - a1;
            if (span < 0f) span = 0f;
            float rel = MathUtil.WrapAngle(ang - a1);
            return rel >= -half && rel <= span + half;
        }

        /// <summary>Whether tile (x, z) is touched by the sweep (tested against its centre with a half-tile radius).</summary>
        public static bool SweepHitsTile(float cx, float cz, float range, float a0, float a1, int x, int z)
        {
            return SweepHits(cx, cz, range, a0, a1, x + 0.5f, z + 0.5f, 0.5f);
        }
    }
}
