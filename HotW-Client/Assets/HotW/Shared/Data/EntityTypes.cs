using System;
using System.Collections.Generic;

namespace HotW.Shared
{
    public enum EntityKind : byte { Player = 0, Npc = 1, Boss = 2, Pest = 3, LootBag = 4 }

    public enum NpcRole : byte { None = 0, Sawyer = 1, Carpenter = 2, Quartermaster = 3, Elder = 4, Collector = 5, Banker = 6, Broker = 7, Stoker = 8 }

    public enum CombatMovement : byte { Direct, Slither, Weave, Flank, HitAndRun, Orbit, KeepDistance, Skitter }
    public enum EnemySpecial : byte { Automatic, None, Lunge, Shove, Throw, Volley, Pulse, ToxicSpit }

    // Each row is an independent percentage roll. A success awards one stack.
    public struct LootEntry
    {
        public ushort Item;
        public double Chance;
        public int Min, Max;

        public LootEntry(ushort item, double chance, int min, int max)
        {
            Item = item; Chance = chance; Min = min; Max = max;
        }
    }

    public sealed class LootTableDef
    {
        public ushort Id;
        public string Name;
        public bool WorldCaches;
        public LootEntry[] Drops = new LootEntry[0];
    }

    public static partial class LootTables
    {
        static readonly Dictionary<ushort, LootTableDef> Defs = new Dictionary<ushort, LootTableDef>();
        static partial void RegisterDesigns();
        public static readonly LootTableDef Cache;
        static LootTables()
        {
            RegisterDesigns();
            foreach (LootTableDef table in Defs.Values)
                if (table.WorldCaches) Cache = table;
        }
        public static LootTableDef Get(ushort id)
        {
            LootTableDef table;
            return Defs.TryGetValue(id, out table) ? table : null;
        }
    }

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
        public ushort LootTable;
        public LootEntry[] Drops = new LootEntry[0];
        public bool RetaliateOnly;
        public EnemySpecial Special;
        public CombatMovement MovementPattern;
        // Per-hit base damage. Zero inherits the weapon rule, a missing upper end means fixed.
        // Independent of RollSpawn so automatic attacks can each use their own range.
        public int LungeDamage, LungeDamageTo, ShoveDamage, ShoveDamageTo;
        public int ThrowDamage, ThrowDamageTo, VolleyDamage, VolleyDamageTo;
        public int PulseDamage, PulseDamageTo, ToxicSpitDamage, ToxicSpitDamageTo;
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
        /// <summary>Original West Wood resident ID for animation and behaviour. Zero for other NPCs.</summary>
        public ushort ResidentVariant;
        /// <summary>Lowest reputation a foreign faction needs before this NPC will talk to them.</summary>
        public RepLevel RequiredRep = RepLevel.Unsure;
        /// <summary>How often (0..1) an orb user prefers charging a big cast over firing bolts.</summary>
        public float CastPreference = 0.4f;
        public uint Color = 0xFFFFFF;
        /// <summary>Typical level. Wild pests gain levels far from the bases.</summary>
        public int Level = 1;
        /// <summary>The biome (faction id) a pest lives in. 0 = any.</summary>
        public int Biome;
        /// <summary>Which slot of its biome's pest roster this is (see EntityTypes.PestSlot*).</summary>
        public int PestSlot = -1;
        /// <summary>Placeholder art: draw this other sprite key, tinted with Tint (biome pests reuse creature art).</summary>
        public string ArtTemplate = "";
        public uint Tint;

        // Optional inclusive upper ends. Zero keeps the original fixed field and consumes no random draw.
        public int LevelTo, MaxHpTo, XpTo;
        public float SpeedTo, SightTo, LeashTo, CastPreferenceTo, RadiusTo, SpriteScaleTo;

        public bool VariesInSize { get { return RadiusTo > Radius || SpriteScaleTo > SpriteScale; } }

        public EntityTypeDef WithSize(float radius, float scale)
        {
            EntityTypeDef copy = (EntityTypeDef)MemberwiseClone();
            copy.Radius = radius;
            copy.SpriteScale = scale;
            return copy;
        }

        // A uniformly rolled level selects one equal slice of the stat's percentile range.
        // Mixing this with full-range rolls keeps the overall distribution and permits outliers.
        public const double LevelBandChance = 0.75;

        static double Percentile(Random rng, int band, int count)
        {
            if (count > 1 && rng.NextDouble() < LevelBandChance)
                return (band + rng.NextDouble()) / count;
            return rng.NextDouble();
        }

        static int Sample(Random rng, int low, int high, int band, int count)
        {
            if (high <= low) return low;
            if (count == 1) return rng.Next(low, high + 1);
            return low + (int)(Percentile(rng, band, count) * (high - low + 1));
        }

        static float Sample(Random rng, float low, float high, int band, int count)
        {
            return high > low ? (float)(low + Percentile(rng, band, count) * ((double)high - low)) : low;
        }

        // Never mutate the shared template. Drops and other referenced data remain read-only.
        public EntityTypeDef RollSpawn(Random rng)
        {
            if (LevelTo <= Level && MaxHpTo <= MaxHp && XpTo <= Xp && SpeedTo <= Speed &&
                SightTo <= Sight && LeashTo <= Leash && CastPreferenceTo <= CastPreference && !VariesInSize)
                return this;
            int count = Math.Max(1, LevelTo - Level + 1);
            int band = count > 1 ? rng.Next(count) : 0;
            EntityTypeDef copy = WithSize(Sample(rng, Radius, RadiusTo, band, count),
                                         Sample(rng, SpriteScale, SpriteScaleTo, band, count));
            copy.Level = Level + band;
            copy.MaxHp = Sample(rng, MaxHp, MaxHpTo, band, count);
            copy.Xp = Sample(rng, Xp, XpTo, band, count);
            copy.Speed = Sample(rng, Speed, SpeedTo, band, count);
            copy.Sight = Sample(rng, Sight, SightTo, band, count);
            copy.Leash = Sample(rng, Leash, LeashTo, band, count);
            copy.CastPreference = Sample(rng, CastPreference, CastPreferenceTo, band, count);
            return copy;
        }
    }

    public static partial class EntityTypes
    {
        static partial void RegisterDesigns();
        public const ushort FirstDesign = 1000;
        public const ushort Player = 1;
        public const ushort Rat = 10, Ghoul = 11, Wisp = 12, Bat = 13, Werewolf = 14, MoonWitch = 15, StrayDog = 16;
        // Sprite rows and patrol jobs use this order.
        public const ushort Resident = 17, Watcher = 18, Neighbour = 19, Peon = 20, PeonRunner = 21;
        public const ushort Maggot = 22, DitchHeron = 23;
        public const ushort MillHand = 24, JawCollector = 25, Hoarder = 26, WashedLarvae = 27, Broker = 28, Stoker = 29;
        public static bool IsResident(ushort type)
        {
            EntityTypeDef def = Get(type);
            return def != null && def.ResidentVariant != 0;
        }
        public static bool IsPeon(ushort type)
        {
            EntityTypeDef def = Get(type);
            return def != null && (def.ResidentVariant == Peon || def.ResidentVariant == PeonRunner);
        }
        public const ushort Guard = 30, Rifleman = 31, Mystic = 32, Sawyer = 33, Carpenter = 34, Quartermaster = 35, Elder = 36;
        public const ushort BossWicked = 40, BossAshborn = 41, BossFrostbound = 42, BossMirefolk = 43, BossDunewalkers = 44, HollowKing = 45;
        public const ushort Husk = 50, HollowGunner = 51, HollowSeer = 52;
        public const ushort LootBag = 60;
        /// <summary>What an enemy leaves behind when it drops loot (players drop bags).</summary>
        public const ushort Corpse = 61, LostCube = 62, Timber = 63;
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
            if (n == "westwoodcivilian") return Get(Resident); // Older spawn commands and allow-lists.
            if (n == "ditchheron") return Get(DitchHeron); // Earlier server allow-lists.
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
            EntityTypeDef p = Def(Player, "Player", EntityKind.Player, 0, Balance.BaseHp, Balance.PlayerSpeed, 0, 0, "player");
            p.Radius = Balance.PlayerRadius;
            p.FactionVariant = true;

            // Pests (wild, hostile to everything, more numerous at night)
            // A resident NPC so that pests' day/night rules and distance bonuses never apply.
            EntityTypeDef dog = Def(StrayDog, "Stray Dog", EntityKind.Npc, FactionId.Pests, 16, 2.6f, Items.StrayBite, 5, "stray_dog");
            dog.RetaliateOnly = true;
            dog.Radius = 0.28f; dog.Sight = 8f; dog.Leash = 10f; dog.Level = 1; dog.Biome = FactionId.Wicked;
            EntityTypeDef maggot = Def(Maggot, "Maggot", EntityKind.Pest, FactionId.Pests, 26, 1.55f, Items.MaggotBite, 8, "maggot");
            maggot.MovementPattern = CombatMovement.Slither;
            maggot.Level = 2; maggot.LevelTo = 3; maggot.MaxHpTo = 35; maggot.XpTo = 12;
            maggot.Biome = FactionId.Wicked; maggot.Special = EnemySpecial.ToxicSpit;
            maggot.ToxicSpitDamage = 36; maggot.ToxicSpitDamageTo = 40;
            maggot.Radius = .38f;
            EntityTypeDef larva = Def(WashedLarvae, "Washed Larvae", EntityKind.Pest, FactionId.Pests, 174, 2.65f, Items.PincerBite, 42, "washed_larvae");
            larva.Level = 4; larva.LevelTo = 5; larva.MaxHpTo = 198; larva.XpTo = 54;
            larva.Radius = .34f; larva.Sight = 10f; larva.Biome = FactionId.Wicked;
            larva.FullMoonOnly = larva.NightOnly = true;
            larva.MovementPattern = CombatMovement.Slither;
            larva.Special = EnemySpecial.ToxicSpit;
            larva.ToxicSpitDamage = 32; larva.ToxicSpitDamageTo = 37;
            EntityTypeDef rat = Def(Rat, "Rat", EntityKind.Pest, FactionId.Pests, 21, 4.4f, Items.RatSwipe, 5, "rat");
            rat.Level = 2; rat.LevelTo = 3; rat.MaxHpTo = 30; rat.XpTo = 9;
            rat.Radius = .25f; rat.Sight = 8f; rat.Biome = FactionId.Wicked;
            rat.Special = EnemySpecial.None; rat.MovementPattern = CombatMovement.Skitter;
            EntityTypeDef heron = Def(DitchHeron, "Carrion Crow", EntityKind.Pest, FactionId.Pests, 24, 3.85f, Items.HeronBill, 6, "ditch_heron");
            heron.Level = 2; heron.LevelTo = 3; heron.MaxHpTo = 32; heron.XpTo = 10;
            heron.Radius = .29f; heron.Sight = 8f; heron.Biome = FactionId.Wicked;
            heron.Special = EnemySpecial.None;
            EntityTypeDef ghoul = Def(Ghoul, "Ghoul", EntityKind.Pest, FactionId.Pests, 50, 3.4f, Items.GhoulClaws, 22, "ghoul");
            ghoul.MovementPattern = CombatMovement.Flank;
            ghoul.NightOnly = true; ghoul.Sight = 10f; ghoul.Level = 4;
            EntityTypeDef wisp = Def(Wisp, "Wisp", EntityKind.Pest, FactionId.Pests, 32, 3.0f, Items.WispSpark, 20, "wisp");
            wisp.MovementPattern = CombatMovement.Orbit;
            wisp.NightOnly = true; wisp.Sight = 11f; wisp.CastPreference = 0.7f; wisp.Level = 5;
            EntityTypeDef bat = Def(Bat, "Bat", EntityKind.Pest, FactionId.Pests, 16, 5.2f, Items.BatFang, 7, "bat");
            bat.MovementPattern = CombatMovement.HitAndRun;
            bat.NightOnly = true; bat.Radius = 0.25f; bat.SpriteScale = 0.8f; bat.Level = 2;
            EntityTypeDef wolf = Def(Werewolf, "Werewolf", EntityKind.Pest, FactionId.Pests, 260, 4.6f, Items.WerewolfMaul, 140, "werewolf");
            wolf.MovementPattern = CombatMovement.Flank;
            wolf.NightOnly = true; wolf.FullMoonOnly = true; wolf.Radius = 0.45f; wolf.SpriteScale = 1.4f; wolf.Sight = 13f; wolf.Level = 14;
            EntityTypeDef witch = Def(MoonWitch, "Moon Witch", EntityKind.Pest, FactionId.Pests, 170, 3.2f, Items.WitchOrb, 110, "moonwitch");
            witch.MovementPattern = CombatMovement.KeepDistance;
            witch.NightOnly = true; witch.FullMoonOnly = true; witch.SpriteScale = 1.2f; witch.Sight = 12f; witch.CastPreference = 0.6f; witch.Level = 12;

            // Faction members (faction comes from the spawn point)
            // Each resident has its own animation set. Their fallback is the Wicked.
            for (ushort id = Resident; id <= PeonRunner; id++)
            {
                bool green = id == Peon || id == PeonRunner;
                EntityTypeDef local = Def(id, green ? "Peon" : "Civilian", EntityKind.Npc,
                    FactionId.Wicked, green ? 28 : 68, green ? 3.65f : 3.1f,
                    green ? Items.VendorFists : id == Resident ? Items.ResidentPistol :
                    id == Watcher ? Items.ResidentAK : Items.ResidentUzi, green ? 3 : 10, "player_1");
                local.ResidentVariant = id;
                local.MovementPattern = id == Watcher || green ? CombatMovement.KeepDistance :
                    id == Neighbour ? CombatMovement.Orbit : CombatMovement.Direct;
                local.Sight = green ? 7 : 9;
                local.Leash = green ? 24 : 15;
                local.Level = green ? 1 : 3;
                local.Radius = green ? .23f : .29f;
                local.SpriteScale = green ? .82f : 1f;
            }

            for (ushort id = MillHand; id <= Hoarder; id++)
            {
                bool mill = id == MillHand, bank = id == Hoarder;
                EntityTypeDef local = Def(id, bank ? "The Hoarder" : mill ? "Sawyer" : "Jaw Collector", EntityKind.Npc,
                    FactionId.Wicked, mill ? 78 : 62, 2.4f, Items.ResidentPistol, 10, "player_1");
                local.ResidentVariant = bank ? Resident : mill ? Watcher : Neighbour;
                local.Role = bank ? NpcRole.Banker : mill ? NpcRole.Sawyer : NpcRole.Collector;
                local.RequiredRep = RepLevel.Tolerated;
                local.Level = 3;
                local.Radius = .29f;
                local.SpriteScale = bank ? 1.09f : mill ? 1.06f : .94f;
                local.Sight = 6; local.Leash = 7;
            }

            for (ushort id=Broker;id<=Stoker;id++)
            {
                bool shop=id==Broker;
                EntityTypeDef local=Def(id,shop?"Pawnbroker":"Ash Tender",EntityKind.Npc,FactionId.Wicked,
                    shop?74:88,2.25f,Items.ResidentPistol,10,"player_1");
                local.ResidentVariant=shop?Resident:Watcher;
                local.Role=shop?NpcRole.Broker:NpcRole.Stoker;
                local.RequiredRep=RepLevel.Tolerated;
                local.Level=3; local.Radius=.29f; local.SpriteScale=shop?1.04f:1.11f;
                local.Sight=6; local.Leash=7;
            }
            EntityTypeDef guard = Def(Guard, "Guard", EntityKind.Npc, 0, 140, 3.8f, Items.GuardSpear, 45, "guard");
            guard.FactionVariant = true; guard.Sight = 10f; guard.Leash = 14f; guard.Level = 8;
            EntityTypeDef rifle = Def(Rifleman, "Rifleman", EntityKind.Npc, 0, 110, 3.4f, Items.RiflemanMusket, 45, "rifleman");
            rifle.MovementPattern = CombatMovement.KeepDistance;
            rifle.FactionVariant = true; rifle.Sight = 13f; rifle.Leash = 14f; rifle.Level = 8;
            EntityTypeDef mystic = Def(Mystic, "Mystic", EntityKind.Npc, 0, 110, 3.2f, Items.MysticOrb, 45, "mystic");
            mystic.MovementPattern = CombatMovement.Orbit;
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
            king.SpriteScale = 2.2f;
            king.Level = 32;

            // The Hollow (non-playable faction)
            EntityTypeDef husk = Def(Husk, "Hollow Husk", EntityKind.Npc, FactionId.Hollow, 75, 3.4f, Items.HuskClaws, 28, "husk");
            husk.MovementPattern = CombatMovement.Weave;
            husk.Sight = 10f; husk.Level = 10;
            EntityTypeDef gunner = Def(HollowGunner, "Hollow Gunner", EntityKind.Npc, FactionId.Hollow, 65, 3.2f, Items.HollowRifle, 32, "hollowgunner");
            gunner.MovementPattern = CombatMovement.KeepDistance;
            gunner.Sight = 12f; gunner.Level = 12;
            EntityTypeDef seer = Def(HollowSeer, "Hollow Seer", EntityKind.Npc, FactionId.Hollow, 65, 3.0f, Items.SeerOrb, 32, "hollowseer");
            seer.MovementPattern = CombatMovement.Orbit;
            seer.Sight = 12f; seer.Level = 12;

            Def(LostCube, "Cube", EntityKind.Npc, FactionId.None, 250, 3f, 0, 0, "lostcube");
            EntityTypeDef bag = Def(LootBag, "Loot Bag", EntityKind.LootBag, FactionId.None, 1, 0f, 0, 0, "lootbag");
            bag.Invulnerable = true;
            bag.Static = true;
            bag.Radius = 0.3f;

            EntityTypeDef timber = Def(Timber, "Felled wood", EntityKind.LootBag, FactionId.None, 1, 0f, 0, 0, "timber");
            timber.Invulnerable = timber.Static = true;
            timber.Radius = .3f;

            EntityTypeDef corpse = Def(Corpse, "Remains", EntityKind.LootBag, FactionId.None, 1, 0f, 0, 0, "corpse");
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
            RegisterDesigns();
        }

        static void BiomePestDef(int biome, int slot, EntityTypeDef template, int level, bool night, bool moon)
        {
            EntityTypeDef d = Def(BiomePest(biome, slot), BiomePestNames[biome][slot], EntityKind.Pest, FactionId.Pests,
                (int)Math.Round(template.MaxHp * BiomeHp[biome]), template.Speed * BiomeSpeed[biome], template.Weapon,
                template.Xp, template.SpriteKey + "_b" + biome);
            d.MovementPattern = template.MovementPattern;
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

        static EntityTypeDef Def(ushort id, string name, EntityKind kind, int faction, int hp, float speed, ushort weapon, int xp, string sprite)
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
            d.SpriteKey = sprite;
            Defs[id] = d;
            AllList.Add(d);
            return d;
        }

        static void Vendor(ushort id, string name, NpcRole role, RepLevel required, string sprite)
        {
            EntityTypeDef d = Def(id, name, EntityKind.Npc, 0, 120, 0f, Items.VendorFists, 30, sprite);
            d.Static = true;
            d.Role = role;
            d.RequiredRep = required;
            d.FactionVariant = true;
            d.Sight = 4f;
            d.Level = 6;
        }

        static EntityTypeDef Boss(ushort id, string name, int faction, ushort weapon, int hp, float speed)
        {
            EntityTypeDef d = Def(id, name, EntityKind.Boss, faction, hp, speed, weapon, 1500, "boss");
            d.FactionVariant = true;
            d.MovementPattern = id == BossWicked || id == BossMirefolk ? CombatMovement.Orbit :
                id == BossAshborn || id == BossDunewalkers ? CombatMovement.KeepDistance : CombatMovement.Flank;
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
