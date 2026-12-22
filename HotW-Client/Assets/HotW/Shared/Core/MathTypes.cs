// Shared between the Unity client (C# 4 / .NET 3.5 profile) and the server.
// Keep this code free of UnityEngine references and of C# 6+ syntax.
using System;
using System.Globalization;

namespace HotW.Shared
{
    /// <summary>A 2D vector on the gameplay plane. X maps to Unity X, Z maps to Unity Z.</summary>
    public struct Vec2
    {
        public float X;
        public float Z;

        public Vec2(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float LengthSq { get { return X * X + Z * Z; } }
        public float Length { get { return (float)Math.Sqrt(X * X + Z * Z); } }
        public float Angle { get { return (float)Math.Atan2(Z, X); } }

        public Vec2 Normalized
        {
            get
            {
                float l = Length;
                if (l < 1e-6f) return new Vec2(0f, 0f);
                return new Vec2(X / l, Z / l);
            }
        }

        public static Vec2 FromAngle(float radians)
        {
            return new Vec2((float)Math.Cos(radians), (float)Math.Sin(radians));
        }

        public static float Dot(Vec2 a, Vec2 b) { return a.X * b.X + a.Z * b.Z; }
        public static float Distance(Vec2 a, Vec2 b) { return (a - b).Length; }
        public static float DistanceSq(Vec2 a, Vec2 b) { return (a - b).LengthSq; }

        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.X + b.X, a.Z + b.Z); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.X - b.X, a.Z - b.Z); }
        public static Vec2 operator -(Vec2 a) { return new Vec2(-a.X, -a.Z); }
        public static Vec2 operator *(Vec2 a, float s) { return new Vec2(a.X * s, a.Z * s); }
        public static Vec2 operator *(float s, Vec2 a) { return new Vec2(a.X * s, a.Z * s); }
        public static Vec2 operator /(Vec2 a, float s) { return new Vec2(a.X / s, a.Z / s); }

        public override string ToString()
        {
            return "(" + X.ToString("0.00", CultureInfo.InvariantCulture) + ", " +
                   Z.ToString("0.00", CultureInfo.InvariantCulture) + ")";
        }
    }

    public static class MathUtil
    {
        public const float Pi = 3.14159265358979f;
        public const float TwoPi = 6.28318530717959f;
        public const float Deg2Rad = Pi / 180f;
        public const float Rad2Deg = 180f / Pi;

        public static float Clamp(float v, float min, float max) { return v < min ? min : (v > max ? max : v); }
        public static int Clamp(int v, int min, int max) { return v < min ? min : (v > max ? max : v); }
        public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static int FloorToInt(float v) { return (int)Math.Floor(v); }
        public static float Sqrt(float v) { return (float)Math.Sqrt(v); }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        /// <summary>Wraps an angle in radians to the range (-Pi, Pi].</summary>
        public static float WrapAngle(float a)
        {
            a = a % TwoPi;
            if (a > Pi) a -= TwoPi;
            else if (a <= -Pi) a += TwoPi;
            return a;
        }

        public static float AngleDiff(float from, float to) { return WrapAngle(to - from); }

        /// <summary>Maps an angle in radians to 0..65535. Both client and server simulate with the dequantized value.</summary>
        public static ushort QuantizeAngle(float radians)
        {
            double a = radians % (Math.PI * 2.0);
            if (a < 0) a += Math.PI * 2.0;
            int q = (int)Math.Round(a / (Math.PI * 2.0) * 65536.0);
            return (ushort)(q & 0xFFFF);
        }

        public static float DequantizeAngle(ushort q)
        {
            return (float)(q * (Math.PI * 2.0 / 65536.0));
        }

        public static sbyte QuantizeAxis(float v)
        {
            v = Clamp(v, -1f, 1f);
            return (sbyte)Math.Round(v * 127f);
        }

        public static float DequantizeAxis(sbyte q) { return q / 127f; }

        /// <summary>Platform independent integer hash (used for deterministic visual/biome variation).</summary>
        public static uint Hash(uint seed, int x, int z)
        {
            unchecked
            {
                uint h = seed * 0x9E3779B1u + 0x7F4A7C15u;
                h ^= (uint)x * 0x85EBCA77u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)z * 0xC2B2AE3Du;
                h *= 0x27D4EB2Fu;
                h ^= h >> 15;
                h *= 0x165667B1u;
                h ^= h >> 13;
                return h;
            }
        }

        public static float Hash01(uint seed, int x, int z)
        {
            return (Hash(seed, x, z) & 0xFFFFFF) / 16777216f;
        }

        /// <summary>
        /// Returns the parameter t (0..1) at which the segment first touches the circle, or -1 when it misses.
        /// </summary>
        public static float SegmentCircle(float x0, float z0, float x1, float z1, float cx, float cz, float r)
        {
            float dx = x1 - x0, dz = z1 - z0;
            float fx = x0 - cx, fz = z0 - cz;
            float c = fx * fx + fz * fz - r * r;
            if (c <= 0f) return 0f;
            float a = dx * dx + dz * dz;
            if (a < 1e-12f) return -1f;
            float b = 2f * (fx * dx + fz * dz);
            float disc = b * b - 4f * a * c;
            if (disc < 0f) return -1f;
            float sq = (float)Math.Sqrt(disc);
            float t = (-b - sq) / (2f * a);
            if (t < 0f || t > 1f) return -1f;
            return t;
        }

        public static float DistancePointSegmentSq(float px, float pz, float x0, float z0, float x1, float z1)
        {
            float dx = x1 - x0, dz = z1 - z0;
            float len = dx * dx + dz * dz;
            float t = 0f;
            if (len > 1e-12f) t = Clamp01(((px - x0) * dx + (pz - z0) * dz) / len);
            float qx = x0 + dx * t - px, qz = z0 + dz * t - pz;
            return qx * qx + qz * qz;
        }

        /// <summary>The hue of a 0xRRGGBB colour in degrees (0 = red, 120 = green, 240 = blue); 0 for greys.</summary>
        public static float HueOf(uint rgb)
        {
            float r = ((rgb >> 16) & 255) / 255f, g = ((rgb >> 8) & 255) / 255f, b = (rgb & 255) / 255f;
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            float d = max - min;
            if (d < 1e-6f) return 0f;
            float h;
            if (max == r) h = (g - b) / d;
            else if (max == g) h = 2f + (b - r) / d;
            else h = 4f + (r - g) / d;
            h *= 60f;
            return h < 0f ? h + 360f : h;
        }

        /// <summary>A colour from hue (degrees, any range), saturation and value (0..1), as 0xRRGGBB.</summary>
        public static uint FromHsv(float hue, float saturation, float value)
        {
            float h = hue % 360f;
            if (h < 0f) h += 360f;
            float s = Clamp01(saturation), v = Clamp01(value);
            float c = v * s;
            float x = c * (1f - Math.Abs(h / 60f % 2f - 1f));
            float m = v - c;
            float r, g, b;
            if (h < 60f) { r = c; g = x; b = 0f; }
            else if (h < 120f) { r = x; g = c; b = 0f; }
            else if (h < 180f) { r = 0f; g = c; b = x; }
            else if (h < 240f) { r = 0f; g = x; b = c; }
            else if (h < 300f) { r = x; g = 0f; b = c; }
            else { r = c; g = 0f; b = x; }
            uint ri = (uint)Math.Round((r + m) * 255f), gi = (uint)Math.Round((g + m) * 255f), bi = (uint)Math.Round((b + m) * 255f);
            return (ri << 16) | (gi << 8) | bi;
        }
    }

    /// <summary>Deterministic xorshift64* random generator; identical results on every platform.</summary>
    public sealed class Rng
    {
        ulong _state;

        public Rng(ulong seed)
        {
            _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
            NextUInt();
        }

        public uint NextUInt()
        {
            unchecked
            {
                _state ^= _state >> 12;
                _state ^= _state << 25;
                _state ^= _state >> 27;
                return (uint)((_state * 2685821657736338717UL) >> 32);
            }
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) return 0;
            return (int)(NextUInt() % (uint)maxExclusive);
        }

        public int Range(int minInclusive, int maxInclusive)
        {
            if (maxInclusive <= minInclusive) return minInclusive;
            return minInclusive + Next(maxInclusive - minInclusive + 1);
        }

        public float NextFloat() { return (NextUInt() >> 8) / 16777216f; }
        public float Range(float min, float max) { return min + (max - min) * NextFloat(); }
        public bool Chance(float probability) { return NextFloat() < probability; }
    }
}
