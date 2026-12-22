using System.Globalization;
using UnityEngine;

namespace HotW.Client
{
    /// <summary>
    /// Black fog outdoors: the world darkens with distance from the player, from Start tiles out to full Strength
    /// at End tiles, so the woods feel deep. Height counts as nearness (a tile of height as a tile nearer), so tree
    /// tops and walls stand out of the fog a little. Characters and creatures take only part of it (SpriteShare),
    /// so they stay readable; bullets and other effects take none. Buildings' interiors have no fog.
    ///
    /// Settings are this computer's own (saved in PlayerPrefs) and change with the /fog chat command, which never
    /// reaches the server: /fog, /fog on, /fog off, /fog start end [strength], /fog reset.
    /// </summary>
    public static class Fog
    {
        public const float DefaultStart = 7f, DefaultEnd = 17f, DefaultStrength = 0.85f;
        /// <summary>How much nearer a point counts per tile of height.</summary>
        public const float HeightLift = 1f;
        /// <summary>How much of the fog characters and creatures take.</summary>
        public const float SpriteShare = 0.65f;

        public static bool Enabled = true;
        public static float Start = DefaultStart, End = DefaultEnd, Strength = DefaultStrength;
        static bool _loaded;

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            Enabled = PlayerPrefs.GetInt("hotw.fog", 1) == 1;
            Start = PlayerPrefs.GetFloat("hotw.fog.start", DefaultStart);
            End = PlayerPrefs.GetFloat("hotw.fog.end", DefaultEnd);
            Strength = PlayerPrefs.GetFloat("hotw.fog.strength", DefaultStrength);
            Clamp();
        }

        static void Save()
        {
            PlayerPrefs.SetInt("hotw.fog", Enabled ? 1 : 0);
            PlayerPrefs.SetFloat("hotw.fog.start", Start);
            PlayerPrefs.SetFloat("hotw.fog.end", End);
            PlayerPrefs.SetFloat("hotw.fog.strength", Strength);
            PlayerPrefs.Save();
        }

        static void Clamp()
        {
            Start = Mathf.Clamp(Start, 0f, 200f);
            End = Mathf.Clamp(End, Start + 0.5f, 250f);
            Strength = Mathf.Clamp01(Strength);
        }

        /// <summary>Sets the shader globals for this frame: fog round (x, z), or none when 'outdoors' is false.</summary>
        public static void Apply(float x, float z, bool outdoors)
        {
            Load();
            float strength = Enabled && outdoors ? Strength : 0f;
            Shader.SetGlobalVector("_HotWFog", new Vector4(Start, 1f / Mathf.Max(0.5f, End - Start), strength, HeightLift));
            Shader.SetGlobalVector("_HotWFogCentre", new Vector4(x, z, SpriteShare, 0f));
        }

        /// <summary>No fog (menus, or once the world view closes).</summary>
        public static void Off()
        {
            Shader.SetGlobalVector("_HotWFog", new Vector4(0f, 1f, 0f, 0f));
        }

        /// <summary>True for "/fog ..." chat text, which the client handles itself.</summary>
        public static bool IsCommand(string text)
        {
            if (text == null) return false;
            string t = text.Trim().ToLowerInvariant();
            return t == "/fog" || t.StartsWith("/fog ");
        }

        /// <summary>Runs a /fog command and returns what to show in the chat.</summary>
        public static string Command(string text)
        {
            Load();
            string[] parts = text.Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                string arg = parts[1].ToLowerInvariant();
                if (arg == "on" || arg == "off")
                {
                    Enabled = arg == "on";
                    Save();
                }
                else if (arg == "reset")
                {
                    Enabled = true;
                    Start = DefaultStart;
                    End = DefaultEnd;
                    Strength = DefaultStrength;
                    Save();
                }
                else
                {
                    float start, end, strength = Strength;
                    if (!Parse(parts[1], out start) || parts.Length < 3 || !Parse(parts[2], out end) ||
                        (parts.Length >= 4 && !Parse(parts[3], out strength)))
                        return Usage();
                    Start = start;
                    End = end;
                    Strength = strength;
                    Enabled = true;
                    Clamp();
                    Save();
                }
            }
            return Describe() + "  " + Usage();
        }

        static string Describe()
        {
            if (!Enabled) return "Fog is off.";
            return "Fog: from " + Start.ToString("0.#", CultureInfo.InvariantCulture) + " to " + End.ToString("0.#", CultureInfo.InvariantCulture) +
                   " tiles, strength " + Strength.ToString("0.##", CultureInfo.InvariantCulture) + ".";
        }

        static string Usage()
        {
            return "Use /fog on, /fog off, /fog reset, or /fog <start> <end> [strength 0-1] (start and end in tiles from you).";
        }

        static bool Parse(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
