using System;

namespace HotW.Shared
{
    /// <summary>
    /// Instance clock. Days are gloomy, nights are dark and full of pests. Whether a night has a full
    /// moon is derived from the seed so the client and server always agree.
    /// </summary>
    public sealed class DayNightCycle
    {
        public float DayLength = 720f;
        public float NightLength = 480f;
        public uint Seed;
        public float FullMoonChance = 0.2f;

        public double CycleLength { get { return DayLength + NightLength; } }

        public long CycleIndex(double t) { return (long)Math.Floor(t / CycleLength); }

        public double TimeInCycle(double t)
        {
            double c = CycleLength;
            return t - Math.Floor(t / c) * c;
        }

        public bool IsNight(double t) { return TimeInCycle(t) >= DayLength; }

        public int DayNumber(double t) { return (int)CycleIndex(t) + 1; }

        public bool IsFullMoonNight(long cycle)
        {
            uint h = MathUtil.Hash(Seed, (int)cycle, 7331);
            return (h % 10000u) < (uint)(FullMoonChance * 10000f);
        }

        public bool IsFullMoon(double t) { return IsNight(t) && IsFullMoonNight(CycleIndex(t)); }

        /// <summary>Progress (0..1) through the current day or the current night.</summary>
        public float PhaseProgress(double t)
        {
            double x = TimeInCycle(t);
            if (x < DayLength) return (float)(x / DayLength);
            return (float)((x - DayLength) / NightLength);
        }

        /// <summary>0 = daylight, 1 = deepest night, with smooth dusk and dawn.</summary>
        public float Darkness(double t)
        {
            double c = CycleLength;
            double x = TimeInCycle(t);
            double fade = Math.Min(60.0, Math.Min(DayLength, NightLength) * 0.15);
            if (fade <= 0.001) return IsNight(t) ? 1f : 0f;
            if (x < fade) return (float)(0.5 - 0.5 * (x / fade));
            if (x < DayLength - fade) return 0f;
            if (x < DayLength + fade) return (float)((x - (DayLength - fade)) / (2.0 * fade));
            if (x < c - fade) return 1f;
            return (float)(1.0 - 0.5 * ((x - (c - fade)) / fade));
        }

        /// <summary>Seconds until the next dusk (during the day) or dawn (at night).</summary>
        public double SecondsUntilChange(double t)
        {
            double x = TimeInCycle(t);
            return x < DayLength ? DayLength - x : CycleLength - x;
        }
    }
}
