using System;
using System.Collections.Generic;

namespace HotW.Shared
{
    public enum EntityKind : byte { Player = 0, Npc = 1, Boss = 2, Pest = 3, LootBag = 4 }

    public enum NpcRole : byte { None = 0, Sawyer = 1, Carpenter = 2, Quartermaster = 3, Elder = 4 }

    public sealed class EntityTypeDef
    {
        public ushort Id;
        public string Name;
        public EntityKind Kind;
        /// <summary>Fixed faction, or 0 when the faction comes from the spawn point (faction guards, bosses...).</summary>
        public int Faction;
        public int MaxHp;
        public float Speed;
        public float Radius = 0.35f;
        public ushort Weapon;
        public float Sight = 9f;
        public float Leash = 18f;
        public int Xp;
        public byte LootTable;
        public bool NightOnly;
        public bool FullMoonOnly;
        /// <summary>Never moves (vendors).</summary>
        public bool Static;
        public bool Invulnerable;
        /// <summary>Key used to look up sprites. Faction variants append "_<faction>".</summary>
        public string SpriteKey;
        public bool FactionVariant;
        public float SpriteScale = 1f;
        public NpcRole Role;
        /// <summary>Lowest reputation a foreign faction needs before this NPC will talk to them.</summary>
        public RepLevel RequiredRep = RepLevel.Unsure;
        /// <summary>How often (0..1) an orb user prefers charging a big cast over firing bolts.</summary>
        public float CastPreference = 0.4f;
        public uint Color = 0xFFFFFF;
        /// <summary>Typical level. Enemies drop gear of tiers that match their level; wild pests gain levels far from the bases.</summary>
        public int Level = 1;
        /// <summary>The biome (faction id) a pest lives in; it drops that biome's kind of loot. 0 = any.</summary>
        public int Biome;
        /// <summary>Which slot of its biome's pest roster this is (see EntityTypes.PestSlot*).</summary>
        public int PestSlot = -1;
        /// <summary>Placeholder art: draw this other sprite key, tinted with Tint (biome pests reuse creature art).</summary>
        public string ArtTemplate = "";
        public uint Tint;
    }

    public static class EntityTypes
    {
        public const ushort Player = 1;
        public const ushort Rat = 10, Ghoul = 11, Wisp = 12, Bat = 13, Werewolf = 14, MoonWitch = 15;
        public const ushort Guard = 30, Rifleman = 31, Mystic = 32, Sawyer = 33, Carpenter = 34, Quartermaster = 35, Elder = 36;
        public const ushort BossWicked = 40, BossAshborn = 41, BossFrostbound = 42, BossMirefolk = 43, BossDunewalkers = 44, HollowKing = 45;
        public const ushort Husk = 50, HollowGunner = 51, HollowSeer = 52;
        public const ushort LootBag = 60;
        /// <summary>What an enemy leaves behind when it drops loot (players drop bags).</summary>
        public const ushort Corpse = 61;
        /// <summary>Biome pests: BiomePestBase + biome * 10 + slot.</summary>
        public const ushort BiomePestBase = 100;
        public const int PestSlotDayLow = 0, PestSlotDayMid = 1, PestSlotNightLow = 2, PestSlotNightMid = 3, PestSlotMoon = 4;
        public const int PestSlots = 5;

        public static ushort BiomePest(int biome, int slot) { return (ushort)(BiomePestBase + biome * 10 + slot); }

        // Names, tints and levels of every biome's pests (placeholders to be redesigned with real art).
        static readonly string[][] BiomePestNames =
        {
            null,
            new[] { "Thicket Rat", "Bramble Ghoul", "Moss Bat", "Gloom Wisp", "Thornwolf" },
            new[] { "Cinder Rat", "Ash Ghoul", "Ember Bat", "Smoke Wisp", "Cinder Witch" },
            new[] { "Frost Rat", "Rime Ghoul", "Ice Bat", "Snow Wisp", "Rimewolf" },
            new[] { "Bog Rat", "Mire Ghoul", "Marsh Bat", "Marsh Wisp", "Bog Witch" },
            new[] { "Sand Rat", "Dune Ghoul", "Dust Bat", "Mirage Wisp", "Sandwolf" }
        };
        // Biome 1 is West Wood, whose colour is red (the designer's); the others are placeholders.
        static readonly uint[] BiomeTint = { 0xFFFFFF, 0xDC3C3C, 0xE07040, 0x9FD0F0, 0x60B0A0, 0xE0C070 };
        static readonly float[] BiomeHp = { 1f, 1f, 0.95f, 1.15f, 1.05f, 0.9f };
        static readonly float[] BiomeSpeed = { 1f, 1f, 1.05f, 0.92f, 0.97f, 1.08f };

        static readonly Dictionary<ushort, EntityTypeDef> Defs = new Dictionary<ushort, EntityTypeDef>();
        static readonly List<EntityTypeDef> AllList = new List<EntityTypeDef>();

        public static List<EntityTypeDef> All { get { return AllList; } }

        public static EntityTypeDef Get(ushort id)
        {
            EntityTypeDef d;
            return Defs.TryGetValue(id, out d) ? d : null;
        }

        public static EntityTypeDef FindByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string n = name.Replace(" ", "").ToLowerInvariant();
            if (n.StartsWith("the")) n = n.Substring(3);
            // Exact name (ignoring spaces and a leading "The"), then the sprite key, then a unique partial match.
            EntityTypeDef partial = null;
            int partialCount = 0;
            for (int i = 0; i < AllList.Count; i++)
            {
                string full = AllList[i].Name.Replace(" ", "").ToLowerInvariant();
                if (full.StartsWith("the")) full = full.Substring(3);
                if (full == n || AllList[i].SpriteKey == n) return AllList[i];
                if (full.Contains(n))
                {
                    partial = AllList[i];
                    partialCount++;
                }
            }
            return partialCount == 1 ? partial : null;
        }

        static EntityTypes()
        {
            EntityTypeDef p = Def(Player, "Player", EntityKind.Player, 0, Balance.BaseHp, Balance.PlayerSpeed, 0, 0, 0, "player");
            p.Radius = Balance.PlayerRadius;
            p.FactionVariant = true;

            // Pests (wild, hostile to everything, more numerous at night)
            EntityTypeDef rat = Def(Rat, "Rat", EntityKind.Pest, FactionId.Pests, 22, 3.6f, Items.RatBite, 8, 1, "rat");
            rat.Radius = 0.28f; rat.SpriteScale = 0.8f; rat.Sight = 8f; rat.Level = 1;
            EntityTypeDef ghoul = Def(Ghoul, "Ghoul", EntityKind.Pest, FactionId.Pests, 50, 3.4f, Items.GhoulClaws, 22, 2, "ghoul");
            ghoul.NightOnly = true; ghoul.Sight = 10f; ghoul.Level = 4;
            EntityTypeDef wisp = Def(Wisp, "Wisp", EntityKind.Pest, FactionId.Pests, 32, 3.0f, Items.WispSpark, 20, 2, "wisp");
            wisp.NightOnly = true; wisp.Sight = 11f; wisp.CastPreference = 0.7f; wisp.Level = 5;
            EntityTypeDef bat = Def(Bat, "Bat", EntityKind.Pest, FactionId.Pests, 16, 5.2f, Items.BatFang, 7, 1, "bat");
            bat.NightOnly = true; bat.Radius = 0.25f; bat.SpriteScale = 0.8f; bat.Level = 2;
            EntityTypeDef wolf = Def(Werewolf, "Werewolf", EntityKind.Pest, FactionId.Pests, 260, 4.6f, Items.WerewolfMaul, 140, 3, "werewolf");
            wolf.NightOnly = true; wolf.FullMoonOnly = true; wolf.Radius = 0.45f; wolf.SpriteScale = 1.4f; wolf.Sight = 13f; wolf.Level = 14;
            EntityTypeDef witch = Def(MoonWitch, "Moon Witch", EntityKind.Pest, FactionId.Pests, 170, 3.2f, Items.WitchOrb, 110, 3, "moonwitch");
            witch.NightOnly = true; witch.FullMoonOnly = true; witch.SpriteScale = 1.2f; witch.Sight = 12f; witch.CastPreference = 0.6f; witch.Level = 12;

            // Faction members (faction comes from the spawn point)
            EntityTypeDef guard = Def(Guard, "Guard", EntityKind.Npc, 0, 140, 3.8f, Items.GuardSpear, 45, 4, "guard");
            guard.FactionVariant = true; guard.Sight = 10f; guard.Leash = 14f; guard.Level = 8;
            EntityTypeDef rifle = Def(Rifleman, "Rifleman", EntityKind.Npc, 0, 110, 3.4f, Items.RiflemanMusket, 45, 4, "rifleman");
            rifle.FactionVariant = true; rifle.Sight = 13f; rifle.Leash = 14f; rifle.Level = 8;
            EntityTypeDef mystic = Def(Mystic, "Mystic", EntityKind.Npc, 0, 110, 3.2f, Items.MysticOrb, 45, 4, "mystic");
            mystic.FactionVariant = true; mystic.Sight = 12f; mystic.Leash = 14f; mystic.Level = 8;
            Vendor(Sawyer, "Sawyer", NpcRole.Sawyer, RepLevel.Tolerated, "sawyer");
            Vendor(Carpenter, "Carpenter", NpcRole.Carpenter, RepLevel.Tolerated, "carpenter");
            Vendor(Quartermaster, "Quartermaster", NpcRole.Quartermaster, RepLevel.Friendly, "quartermaster");
            Vendor(Elder, "Elder", NpcRole.Elder, RepLevel.Unsure, "elder");

            // Faction bosses
            Boss(BossWicked, "The Thornmother", FactionId.Wicked, Items.ThornmotherStaff, 2500, 3.0f);
            Boss(BossAshborn, "The Cinder Tyrant", FactionId.Ashborn, Items.CinderTyrantGun, 2500, 3.0f);
            Boss(BossFrostbound, "The Rime Warden", FactionId.Frostbound, Items.RimeWardenBlade, 2800, 3.4f);
            Boss(BossMirefolk, "The Bog Matriarch", FactionId.Mirefolk, Items.BogMatriarchOrb, 2500, 2.8f);
            Boss(BossDunewalkers, "The Sand Sovereign", FactionId.Dunewalkers, Items.SovereignRifle, 2400, 3.2f);
            EntityTypeDef king = Boss(HollowKing, "The Hollow King", FactionId.Hollow, Items.HollowKingBlade, 5000, 3.6f);
            king.SpriteKey = "hollowking";
            king.FactionVariant = false;
            king.Xp = 4000;
            king.LootTable = 7;
            king.SpriteScale = 2.2f;
            king.Level = 32;

            // The Hollow (non-playable faction)
            EntityTypeDef husk = Def(Husk, "Hollow Husk", EntityKind.Npc, FactionId.Hollow, 75, 3.4f, Items.HuskClaws, 28, 6, "husk");
            husk.Sight = 10f; husk.Level = 10;
            EntityTypeDef gunner = Def(HollowGunner, "Hollow Gunner", EntityKind.Npc, FactionId.Hollow, 65, 3.2f, Items.HollowRifle, 32, 6, "hollowgunner");
            gunner.Sight = 12f; gunner.Level = 12;
            EntityTypeDef seer = Def(HollowSeer, "Hollow Seer", EntityKind.Npc, FactionId.Hollow, 65, 3.0f, Items.SeerOrb, 32, 6, "hollowseer");
            seer.Sight = 12f; seer.Level = 12;

            EntityTypeDef bag = Def(LootBag, "Loot Bag", EntityKind.LootBag, FactionId.None, 1, 0f, 0, 0, 0, "lootbag");
            bag.Invulnerable = true;
            bag.Static = true;
            bag.Radius = 0.3f;

            EntityTypeDef corpse = Def(Corpse, "Remains", EntityKind.LootBag, FactionId.None, 1, 0f, 0, 0, 0, "corpse");
            corpse.Invulnerable = true;
            corpse.Static = true;
            corpse.Radius = 0.35f;

            // Every faction's biome has its own pests: two by day, two by night and one under the full moon.
            for (int b = FactionId.FirstPlayable; b <= FactionId.LastPlayable; b++)
            {
                BiomePestDef(b, PestSlotDayLow, rat, 1, false, false);
                BiomePestDef(b, PestSlotDayMid, ghoul, 4, false, false);
                BiomePestDef(b, PestSlotNightLow, bat, 3, true, false);
                BiomePestDef(b, PestSlotNightMid, wisp, 6, true, false);
                BiomePestDef(b, PestSlotMoon, b % 2 == 1 ? wolf : witch, 13, true, true);
            }
        }

        static void BiomePestDef(int biome, int slot, EntityTypeDef template, int level, bool night, bool moon)
        {
            EntityTypeDef d = Def(BiomePest(biome, slot), BiomePestNames[biome][slot], EntityKind.Pest, FactionId.Pests,
                (int)Math.Round(template.MaxHp * BiomeHp[biome]), template.Speed * BiomeSpeed[biome], template.Weapon,
                template.Xp, template.LootTable, template.SpriteKey + "_b" + biome);
            d.Radius = template.Radius;
            d.SpriteScale = template.SpriteScale;
            d.Sight = template.Sight;
            d.CastPreference = template.CastPreference;
            d.NightOnly = night;
            d.FullMoonOnly = moon;
            d.Level = level;
            d.Biome = biome;
            d.PestSlot = slot;
            d.ArtTemplate = template.SpriteKey;
            d.Tint = BiomeTint[biome];
        }

        static EntityTypeDef Def(ushort id, string name, EntityKind kind, int faction, int hp, float speed, ushort weapon, int xp, byte loot, string sprite)
        {
            EntityTypeDef d = new EntityTypeDef();
            d.Id = id;
            d.Name = name;
            d.Kind = kind;
            d.Faction = faction;
            d.MaxHp = hp;
            d.Speed = speed;
            d.Weapon = weapon;
            d.Xp = xp;
            d.LootTable = loot;
            d.SpriteKey = sprite;
            Defs[id] = d;
            AllList.Add(d);
            return d;
        }

        static void Vendor(ushort id, string name, NpcRole role, RepLevel required, string sprite)
        {
            EntityTypeDef d = Def(id, name, EntityKind.Npc, 0, 120, 0f, Items.VendorFists, 30, 0, sprite);
            d.Static = true;
            d.Role = role;
            d.RequiredRep = required;
            d.FactionVariant = true;
            d.Sight = 4f;
            d.Level = 6;
        }

        static EntityTypeDef Boss(ushort id, string name, int faction, ushort weapon, int hp, float speed)
        {
            EntityTypeDef d = Def(id, name, EntityKind.Boss, faction, hp, speed, weapon, 1500, 5, "boss");
            d.FactionVariant = true;
            d.Radius = 0.7f;
            d.SpriteScale = 2f;
            d.Sight = 14f;
            d.Leash = 12f;
            d.CastPreference = 0.6f;
            d.Level = 22;
            return d;
        }

        public static bool IsInteractable(EntityTypeDef d)
        {
            return d != null && (d.Role != NpcRole.None || d.Kind == EntityKind.LootBag);
        }
    }
}
