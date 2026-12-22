using System;

namespace HotW.Shared
{
    public static class FactionId
    {
        public const int None = 0;
        /// <summary>The Wicked, of West Wood.</summary>
        public const int Wicked = 1;
        public const int Ashborn = 2;
        public const int Frostbound = 3;
        public const int Mirefolk = 4;
        public const int Dunewalkers = 5;
        /// <summary>Wild creatures, hostile to everything.</summary>
        public const int Pests = 6;
        /// <summary>Non-playable faction hostile to all playable factions.</summary>
        public const int Hollow = 7;
        public const int Count = 8;
        public const int FirstPlayable = 1;
        public const int LastPlayable = 5;
        public const int PlayableCount = 5;
    }

    public sealed class FactionDef
    {
        public int Id;
        public string Name;
        public string Race;
        public string Biome;
        public string Description;
        public byte Ground;
        public uint Color;
        public bool Playable;
        public string BossName;
        public ushort BossType;
    }

    /// <summary>
    /// Faction content. Faction 1 (The Wicked, West Wood) follows the designer's documents; the others are
    /// placeholders whose names, races and colours are meant to be redesigned.
    /// </summary>
    public static class Factions
    {
        public static readonly FactionDef[] Defs = new FactionDef[FactionId.Count];

        static Factions()
        {
            Def(FactionId.None, "Unaligned", "-", "-", "", GroundType.Dirt, 0xA0A0A0, false, "", 0);
            // The designer's: cloaked thugs with glowing red eyes, at home in West Wood, a creepy forest of black
            // pines on deep red grass. Their colour is red.
            Def(FactionId.Wicked, "The Wicked", "Wicked", "West Wood",
                "Cloaked thugs with glowing red eyes, lurking deep in a forest of black pines and red grass.", GroundType.Grass, 0xC8191F, true, "The Thornmother", EntityTypes.BossWicked);
            Def(FactionId.Ashborn, "The Ashborn", "Cinderfolk", "Smouldering Wastes",
                "Soot-skinned folk who live among the embers.", GroundType.Ash, 0xD0582A, true, "The Cinder Tyrant", EntityTypes.BossAshborn);
            Def(FactionId.Frostbound, "The Frostbound", "Rimeborn", "Frozen Reach",
                "Stoic hunters of the frozen north.", GroundType.Snow, 0x7FB8E0, true, "The Rime Warden", EntityTypes.BossFrostbound);
            Def(FactionId.Mirefolk, "The Mirefolk", "Bogkin", "Drowned Marsh",
                "Secretive dwellers of the sunken marsh.", GroundType.Mud, 0x3FA898, true, "The Bog Matriarch", EntityTypes.BossMirefolk);
            Def(FactionId.Dunewalkers, "The Dunewalkers", "Sandborn", "Endless Dunes",
                "Nomads who cross the dunes by moonlight.", GroundType.Sand, 0xD8B048, true, "The Sand Sovereign", EntityTypes.BossDunewalkers);
            Def(FactionId.Pests, "Pests", "Beasts", "The Wild",
                "Wild creatures that grow bold at night.", GroundType.Dirt, 0x8A8A8A, false, "", 0);
            Def(FactionId.Hollow, "The Hollow", "Hollowed", "The Blight",
                "The wicked who harvest the living.", GroundType.Blight, 0x8A3ABA, false, "The Hollow King", EntityTypes.HollowKing);
        }

        static void Def(int id, string name, string race, string biome, string desc, byte ground, uint color, bool playable, string boss, ushort bossType)
        {
            FactionDef d = new FactionDef();
            d.Id = id;
            d.Name = name;
            d.Race = race;
            d.Biome = biome;
            d.Description = desc;
            d.Ground = ground;
            d.Color = color;
            d.Playable = playable;
            d.BossName = boss;
            d.BossType = bossType;
            Defs[id] = d;
        }

        public static FactionDef Get(int id)
        {
            if (id < 0 || id >= FactionId.Count) return Defs[0];
            return Defs[id];
        }

        public static string NameOf(int id) { return Get(id).Name; }

        public static bool IsPlayable(int id) { return id >= FactionId.FirstPlayable && id <= FactionId.LastPlayable; }

        public static int NextPlayable(int id) { return id >= FactionId.LastPlayable || id < FactionId.FirstPlayable ? FactionId.FirstPlayable : id + 1; }

        /// <summary>You can never hurt your own faction.</summary>
        public static bool CanDamage(int attackerFaction, int targetFaction)
        {
            return attackerFaction != targetFaction;
        }

        /// <summary>Whether members of 'observer' attack members of 'subject' on sight.</summary>
        public static bool IsHostile(int observer, int subject, ReputationTable rep)
        {
            if (observer == subject) return false;
            if (observer == FactionId.None || subject == FactionId.None) return false;
            if (observer == FactionId.Pests || subject == FactionId.Pests) return true;
            if (observer == FactionId.Hollow || subject == FactionId.Hollow) return true;
            if (rep == null) return false;
            return ReputationTable.AttacksOnSight(rep.Level(observer, subject));
        }

        public static byte AliveMaskAll()
        {
            byte m = 0;
            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++) m |= (byte)(1 << f);
            return m;
        }
    }

    public enum RepLevel : byte { Hated = 0, Hostile = 1, Unsure = 2, Tolerated = 3, Friendly = 4 }

    /// <summary>
    /// How each faction regards each other faction, from -1000 (hated) to 1000 (friendly). Asymmetric:
    /// Get(observer, subject) is how 'observer' feels about 'subject'.
    /// </summary>
    public sealed class ReputationTable
    {
        public const int Min = -1000;
        public const int Max = 1000;

        readonly short[] _values = new short[FactionId.Count * FactionId.Count];

        public short[] Raw { get { return _values; } }

        public int Get(int observer, int subject)
        {
            if (observer == subject) return Max;
            if (observer < 0 || subject < 0 || observer >= FactionId.Count || subject >= FactionId.Count) return 0;
            return _values[observer * FactionId.Count + subject];
        }

        public void Set(int observer, int subject, int value)
        {
            if (observer < 0 || subject < 0 || observer >= FactionId.Count || subject >= FactionId.Count) return;
            _values[observer * FactionId.Count + subject] = (short)MathUtil.Clamp(value, Min, Max);
        }

        public int Add(int observer, int subject, int delta)
        {
            int v = MathUtil.Clamp(Get(observer, subject) + delta, Min, Max);
            Set(observer, subject, v);
            return v;
        }

        public void Clear()
        {
            for (int i = 0; i < _values.Length; i++) _values[i] = 0;
        }

        public RepLevel Level(int observer, int subject) { return LevelOf(Get(observer, subject)); }

        public static RepLevel LevelOf(int v)
        {
            if (v <= -800) return RepLevel.Hated;
            if (v <= -200) return RepLevel.Hostile;
            if (v < 200) return RepLevel.Unsure;
            if (v < 800) return RepLevel.Tolerated;
            return RepLevel.Friendly;
        }

        public static bool AttacksOnSight(RepLevel l) { return l <= RepLevel.Hostile; }

        public static string LevelName(RepLevel l)
        {
            switch (l)
            {
                case RepLevel.Hated: return "Hated";
                case RepLevel.Hostile: return "Hostile";
                case RepLevel.Unsure: return "Unsure";
                case RepLevel.Tolerated: return "Tolerated";
                default: return "Friendly";
            }
        }

        public void Write(PacketWriter w)
        {
            w.WriteByte((byte)FactionId.Count);
            for (int i = 0; i < _values.Length; i++) w.WriteShort(_values[i]);
        }

        public void Read(PacketReader r)
        {
            int n = r.ReadByte();
            if (n != FactionId.Count) throw new ProtocolException("Reputation table size mismatch");
            for (int i = 0; i < _values.Length; i++) _values[i] = r.ReadShort();
        }
    }
}
