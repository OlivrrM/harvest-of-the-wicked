using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HotW.Shared
{
    public enum WeaponType : byte { None = 0, Melee = 1, Firearm = 2, Orb = 3 }

    public enum AmmoType : byte { None = 0, Light = 1, Medium = 2, Heavy = 3 }

    public enum ItemCategory : byte
    {
        None = 0, Weapon = 1, Ammo = 2, Material = 3, Placeable = 4, Trophy = 5,
        Armour = 6, Hat = 7, Chain = 8, Container = 9
    }

    /// <summary>
    /// Abilities of chains above tier 4, used with Space. These are simple placeholders until the abilities
    /// are designed properly.
    /// </summary>
    public static class ChainAbility
    {
        public const byte None = 0;
        /// <summary>Heals you and every nearby entity that is friendly to you by reputation.</summary>
        public const byte HealBurst = 1;
        /// <summary>A burst of damage where the cursor is.</summary>
        public const byte Blast = 2;
        /// <summary>A short burst of speed for you and nearby friendly players.</summary>
        public const byte Haste = 3;

        public static string Name(byte a)
        {
            switch (a)
            {
                case HealBurst: return "Healing Burst";
                case Blast: return "Blast";
                case Haste: return "Haste";
                default: return "";
            }
        }
    }

    public static class ProjectileKind
    {
        public const byte BulletLight = 1;
        public const byte BulletMedium = 2;
        public const byte BulletHeavy = 3;
        public const byte OrbBolt = 4;
        public const byte OrbBig = 5;
        public const byte EnemyBolt = 6;
        public const byte EnemyBig = 7;
        public const byte EnemyBullet = 8;
    }

    public sealed class ItemDef
    {
        public ushort Id;
        public string Name;
        public string Description = "";
        public ItemCategory Category;
        public WeaponType Weapon;
        public int Tier = 1;
        public int DamageMin;
        public int DamageMax;
        /// <summary>Seconds to fill the cast bar (orbs, right click).</summary>
        public float CastTime;
        /// <summary>Tiles. Melee: swing radius. Ranged: projectile travel distance.</summary>
        public float Range;
        /// <summary>Ricochet budget. Only firearm bullets ricochet; melee and orbs never do.</summary>
        public float Ricochet;
        /// <summary>Seconds between primary attacks.</summary>
        public float Cooldown;
        public float ProjectileSpeed;
        public float ProjectileRadius = 0.15f;
        public float BigProjectileSpeed;
        public float BigProjectileRadius;
        public AmmoType Ammo;
        public int AmmoCapacity;
        public bool IsTool;
        public int MaxStack = 1;
        public byte PlacesBlock;
        public bool NpcOnly;
        /// <summary>Faction whose boss drops this unique item (0 when not unique).</summary>
        public byte UniqueFrom;
        public uint Color = 0xC0C0C0;
        public byte ProjectileKind;
        public byte BigProjectileKind;

        /// <summary>Stat bonuses while equipped (armour, hats and chains).</summary>
        public StatBlock Stats;
        /// <summary>Hats: the weapon type the hat is made for.</summary>
        public WeaponType HatType;
        /// <summary>Hats: extra damage dealt with HatType weapons, in percent.</summary>
        public int DamageBonusPercent;
        /// <summary>Chains above tier 4: the ability used with Space (see ChainAbility).</summary>
        public byte Ability;
        /// <summary>Bags and pouch belts: inventory slots they add.</summary>
        public int ContainerSlots;
        /// <summary>Containers: a pouch belt (belt slots) rather than a bag (bag slots).</summary>
        public bool IsBelt;
        /// <summary>Sprite key of the hat graphic ("hat_melee_3"); see the art pipeline in the README.</summary>
        public string ArtKey = "";

        public bool IsWeapon { get { return Category == ItemCategory.Weapon; } }
        public bool IsContainer { get { return Category == ItemCategory.Container; } }
        /// <summary>Armour, hats and chains.</summary>
        public bool IsGear { get { return Category == ItemCategory.Armour || Category == ItemCategory.Hat || Category == ItemCategory.Chain; } }
        public bool Stackable { get { return MaxStack > 1; } }
        /// <summary>Firearm class for accuracy and range damage (NPC guns behave like medium guns).</summary>
        public AmmoType GunClass { get { return Ammo == AmmoType.None ? AmmoType.Medium : Ammo; } }
    }

    public struct ItemStack
    {
        public ushort Id;
        public ushort Count;
        /// <summary>Rounds loaded into a firearm.</summary>
        public ushort Ammo;

        public ItemStack(ushort id, ushort count, ushort ammo)
        {
            Id = id;
            Count = count;
            Ammo = ammo;
        }

        public static ItemStack Of(ushort id, int count)
        {
            return new ItemStack(id, (ushort)Math.Max(0, Math.Min(65535, count)), 0);
        }

        public bool IsEmpty { get { return Id == 0 || Count == 0; } }
        public ItemDef Def { get { return Items.Get(Id); } }

        public void Write(PacketWriter w)
        {
            w.WriteUShort(Id);
            w.WriteUShort(Count);
            w.WriteUShort(Ammo);
        }

        public static ItemStack Read(PacketReader r)
        {
            ItemStack s = new ItemStack();
            s.Id = r.ReadUShort();
            s.Count = r.ReadUShort();
            s.Ammo = r.ReadUShort();
            return s;
        }
    }

    public static class Items
    {
        // Player melee
        public const ushort RustedBlade = 1, LumberjackAxe = 2, IronLongsword = 3, BoneCleaver = 4, ReaverScythe = 5, WickedEdge = 6;
        // Player firearms
        public const ushort OldRevolver = 10, ScrapSmg = 11, HuntingRifle = 12, ServicePistol = 13, GraveCarbine = 14, RicochetRepeater = 15;
        // Player orbs
        public const ushort CrackedOrb = 20, GlimmerOrb = 21, HexedOrb = 22, WickedOrb = 23;
        // Ammunition
        public const ushort LightAmmo = 30, MediumAmmo = 31, HeavyAmmo = 32;
        // Building materials
        public const ushort Log = 40, Lumber = 41, Door = 42, Torch = 43;
        // Boss uniques
        public const ushort ThornLash = 50, CinderCannon = 51, RimefangBlade = 52, BogEye = 53, SovereignLongshot = 54, HollowCrownBlade = 55;
        public const ushort VictorsBanner = 60;
        // Containers
        public const ushort Bag = 70, PouchBelt = 71;
        // NPC only weapons
        public const ushort RatBite = 100, GhoulClaws = 101, WispSpark = 102, BatFang = 103, WerewolfMaul = 104, WitchOrb = 105,
            GuardSpear = 106, RiflemanMusket = 107, MysticOrb = 108, HuskClaws = 109, HollowRifle = 110, SeerOrb = 111, VendorFists = 112;
        public const ushort ThornmotherStaff = 120, CinderTyrantGun = 121, RimeWardenBlade = 122, BogMatriarchOrb = 123,
            SovereignRifle = 124, HollowKingBlade = 125;

        /// <summary>Armour, hats and chains come in tiers 1 to MaxGearTier.</summary>
        public const int MaxGearTier = 10;
        const ushort ArmourBase = 200, HatBase = 300, ChainBase = 400;

        static readonly Dictionary<ushort, ItemDef> Defs = new Dictionary<ushort, ItemDef>();
        static readonly List<ItemDef> AllList = new List<ItemDef>();

        public static ItemDef Get(ushort id)
        {
            ItemDef d;
            return Defs.TryGetValue(id, out d) ? d : null;
        }

        public static List<ItemDef> All { get { return AllList; } }

        public static ItemDef FindByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string n = name.Replace(" ", "").Replace("'", "").ToLowerInvariant();
            for (int i = 0; i < AllList.Count; i++)
            {
                string k = AllList[i].Name.Replace(" ", "").Replace("'", "").ToLowerInvariant();
                if (k == n) return AllList[i];
            }
            return null;
        }

        public static ushort ArmourId(int tier) { return (ushort)(ArmourBase + Clamp(tier)); }

        public static ushort HatId(WeaponType type, int tier)
        {
            int t = type == WeaponType.Firearm ? 1 : type == WeaponType.Orb ? 2 : 0;
            return (ushort)(HatBase + t * 10 + Clamp(tier));
        }

        /// <summary>Chain variant (see ChainVariants) of a tier.</summary>
        public static ushort ChainId(int variant, int tier) { return (ushort)(ChainBase + variant * 10 + Clamp(tier)); }

        static int Clamp(int tier) { return Math.Max(1, Math.Min(MaxGearTier, tier)); }

        // ------------------------------------------------------------------ gear tables (placeholder values)

        static readonly string[] TierWord = { "", "Frayed", "Plain", "Sturdy", "Fine", "Ornate", "Masterwork", "Gilded", "Runed", "Moonlit", "Wicked" };

        static readonly string[] ArmourNames =
        {
            "", "Patched Tunic", "Woven Tunic", "Quilted Jerkin", "Waxed Coat", "Lined Greatcoat",
            "Embroidered Robes", "Silk Mantle", "Warden's Vestments", "Moonwoven Garb", "Shroud of the Harvest"
        };

        static readonly string[] ChainMaterial = { "", "Twine", "Copper", "Bronze", "Iron", "Silver", "Gold", "Moonsilver", "Bloodgold", "Starsteel", "Wicked" };

        /// <summary>Stats each chain variant raises. Variants 0-5 raise one stat, 6-9 two.</summary>
        public static readonly int[][] ChainVariants =
        {
            new[] { StatId.Lifeblood }, new[] { StatId.Invocation }, new[] { StatId.Finesse }, new[] { StatId.Deadeye },
            new[] { StatId.Quickness }, new[] { StatId.Hardiness },
            new[] { StatId.Lifeblood, StatId.Hardiness }, new[] { StatId.Finesse, StatId.Quickness },
            new[] { StatId.Deadeye, StatId.Quickness }, new[] { StatId.Invocation, StatId.Lifeblood }
        };

        static readonly string[] ChainVariantNames = { "", "", "", "", "", "", "Warden's", "Duelist's", "Hunter's", "Sage's" };
        static readonly byte[] ChainVariantAbility =
        {
            ChainAbility.HealBurst, ChainAbility.Blast, ChainAbility.Blast, ChainAbility.Blast, ChainAbility.Haste, ChainAbility.HealBurst,
            ChainAbility.HealBurst, ChainAbility.Blast, ChainAbility.Blast, ChainAbility.HealBurst
        };
        static readonly uint[] StatColors = { 0xD04848, 0x9A64E6, 0xE0962E, 0x4A94E0, 0x5CC466, 0xA8A8B8 };

        static Items()
        {
            // ---- Melee: left click swipes, right click dashes (tier 2+; costs Finesse).
            Melee(RustedBlade, "Rusted Blade", 1, 6, 10, 1.6f, 0.45f, 0xA08F7A, "A notched blade. Better than nothing.");
            ItemDef axe = Melee(LumberjackAxe, "Lumberjack Axe", 1, 5, 8, 1.4f, 0.6f, 0x9C6B3C, "Chops trees into logs. Too clumsy to dash with.");
            axe.IsTool = true;
            Melee(IronLongsword, "Iron Longsword", 2, 11, 17, 1.8f, 0.5f, 0xB8C0C8, "Balanced steel. Long enough to dash through a crowd.");
            Melee(BoneCleaver, "Bone Cleaver", 2, 15, 23, 1.5f, 0.7f, 0xE0D8C0, "Heavy, slow and very final.");
            Melee(ReaverScythe, "Reaver Scythe", 3, 19, 29, 2.2f, 0.55f, 0x7A8A9A, "Harvests in wide arcs.");
            Melee(WickedEdge, "Wicked Edge", 4, 27, 39, 2.0f, 0.45f, 0x9A3A6A, "It hungers.");

            // ---- Firearms: left click fires, right click aims (narrows the shot arc). Need ammunition.
            Gun(OldRevolver, "Old Revolver", 1, AmmoType.Medium, 11, 16, 18f, 1f, 0.55f, 24f, 36, 0x8A7A6A, "Six chambers and a prayer.");
            Gun(ScrapSmg, "Scrap SMG", 1, AmmoType.Light, 4, 6, 14f, 1f, 0.12f, 22f, 150, 0x6A6A6A, "Sprays light rounds. Eats ammunition.");
            Gun(HuntingRifle, "Hunting Rifle", 2, AmmoType.Heavy, 30, 44, 26f, 2f, 1.2f, 32f, 20, 0x7A5A3A, "One shot, one harvest.");
            Gun(ServicePistol, "Service Pistol", 2, AmmoType.Medium, 15, 22, 20f, 2f, 0.45f, 26f, 48, 0x5A6A7A, "Reliable sidearm with a springy barrel.");
            Gun(GraveCarbine, "Grave Carbine", 3, AmmoType.Medium, 21, 30, 22f, 2f, 0.35f, 28f, 60, 0x4A5A4A, "Dug up, cleaned, still deadly.");
            Gun(RicochetRepeater, "Ricochet Repeater", 3, AmmoType.Light, 7, 11, 16f, 4f, 0.1f, 24f, 200, 0xB0A040, "Bullets that refuse to stop bouncing.");

            // ---- Orbs: left click slowing bolts (5% damage), right click charged cast (100% damage). Cost Invocation.
            Orb(CrackedOrb, "Cracked Orb", 1, 30, 40, 1.4f, 9f, 0.35f, 0x8A6ACA, "Leaks a little power with every spell.");
            Orb(GlimmerOrb, "Glimmer Orb", 2, 45, 60, 1.3f, 10f, 0.32f, 0x6AAAEA, "Hums softly at night.");
            Orb(HexedOrb, "Hexed Orb", 3, 65, 85, 1.2f, 11f, 0.3f, 0x9A4ACA, "Whispers the names of the slain.");
            Orb(WickedOrb, "Orb of the Wicked", 4, 90, 120, 1.1f, 12f, 0.28f, 0xCA3A7A, "A harvest of souls, made glass.");

            // ---- Ammunition (scarce: firearms hit very hard)
            Stack(LightAmmo, "Light Ammo", ItemCategory.Ammo, 300, 0xD8C860, "Small rounds for SMGs and repeaters. Drag onto your gun to load it.");
            Stack(MediumAmmo, "Medium Ammo", ItemCategory.Ammo, 200, 0xD89040, "Rounds for pistols and carbines. Drag onto your gun to load it.");
            Stack(HeavyAmmo, "Heavy Ammo", ItemCategory.Ammo, 60, 0xD85040, "Rare rifle rounds. Drag onto your gun to load it.");
            Get(LightAmmo).Ammo = AmmoType.Light;
            Get(MediumAmmo).Ammo = AmmoType.Medium;
            Get(HeavyAmmo).Ammo = AmmoType.Heavy;

            // ---- Building
            Stack(Log, "Log", ItemCategory.Material, 50, 0x8A5A2A, "Take logs to a sawmill to turn them into lumber.");
            Stack(Lumber, "Lumber", ItemCategory.Placeable, 100, 0xC09060, "Place it in the wild to build walls.").PlacesBlock = BlockType.LumberWall;
            Stack(Door, "Door", ItemCategory.Placeable, 10, 0x7A4A2A, "Only your faction can walk through it.").PlacesBlock = BlockType.Door;
            Stack(Torch, "Torch", ItemCategory.Placeable, 20, 0xF0A040, "Light against the night.").PlacesBlock = BlockType.Torch;

            // ---- Boss uniques (only other factions can earn these)
            Unique(Orb(ThornLash, "Thornmother's Lash", 3, 70, 90, 1.0f, 11f, 0.28f, 0x5FC040, "Unique: taken from the Thornmother."), FactionId.Verdant);
            Unique(Gun(CinderCannon, "Cinder Hand-Cannon", 3, AmmoType.Heavy, 45, 60, 21f, 3f, 0.9f, 26f, 24, 0xE0602A, "Unique: pried from the Cinder Tyrant."), FactionId.Ashborn);
            Unique(Melee(RimefangBlade, "Rimefang Greatsword", 3, 24, 34, 2.0f, 0.5f, 0x9FD8F0, "Unique: shattered from the Rime Warden."), FactionId.Frostbound);
            Unique(Orb(BogEye, "Bog Matriarch's Eye", 3, 60, 80, 1.3f, 10f, 0.22f, 0x4AAA8A, "Unique: plucked from the Bog Matriarch."), FactionId.Mirefolk);
            Unique(Gun(SovereignLongshot, "Sovereign's Longshot", 3, AmmoType.Heavy, 55, 75, 30f, 2f, 1.4f, 40f, 16, 0xE8C050, "Unique: claimed from the Sand Sovereign."), FactionId.Dunewalkers);
            Unique(Melee(HollowCrownBlade, "Hollow Crown Blade", 4, 30, 44, 2.2f, 0.45f, 0x8A3ABA, "Unique: cut from the Hollow King."), FactionId.Hollow);
            Stack(VictorsBanner, "Victor's Banner", ItemCategory.Trophy, 1, 0xF0D060, "Awarded to the faction that conquered an instance.");

            // ---- Containers
            Container(Bag, "Bag", false, 0xA07A4A, "A sturdy cloth bag with room for 4 more items. Equip it in a bag slot.");
            Container(PouchBelt, "Pouch Belt", true, 0x7A5A8A, "A belt of pouches with room for 4 more items. Only the most dangerous creatures carry one.");

            // ---- Armour, hats and chains, tiers 1-10 (placeholder names and numbers until the item rundown)
            for (int t = 1; t <= MaxGearTier; t++)
            {
                ItemDef a = Gear(ArmourId(t), ArmourNames[t], ItemCategory.Armour, t, MixColor(0x8A7A62, 0x5A3A7A, (t - 1) / 9f),
                    "Cloth armour. Tints your clothes with its own hue.");
                a.Stats.With(StatId.Hardiness, 2 + 3 * t);
                if (t >= 3) a.Stats.With(StatId.Lifeblood, t - 2);

                MakeHat(WeaponType.Melee, t, "Duelist's Cap", 0xB87A3A);
                MakeHat(WeaponType.Firearm, t, "Marksman's Hat", 0x6A5038);
                MakeHat(WeaponType.Orb, t, "Seer's Hat", 0x6A4AA8);

                for (int v = 0; v < ChainVariants.Length; v++)
                {
                    int[] stats = ChainVariants[v];
                    string name = stats.Length == 1
                        ? ChainMaterial[t] + " Chain of " + StatId.Name(stats[0])
                        : ChainMaterial[t] + " " + ChainVariantNames[v] + " Chain";
                    uint color = stats.Length == 1 ? StatColors[stats[0]] : MixColor(StatColors[stats[0]], StatColors[stats[1]], 0.5f);
                    ItemDef c = Gear(ChainId(v, t), name, ItemCategory.Chain, t, color, "");
                    for (int k = 0; k < stats.Length; k++) c.Stats.With(stats[k], stats.Length == 1 ? 2 * t + 1 : t + 1);
                    if (t >= Balance.AbilityMinTier) c.Ability = ChainVariantAbility[v];
                }
            }

            // ---- NPC weapons (never dropped)
            Npc(Melee(RatBite, "Rat Bite", 1, 3, 5, 1.0f, 0.8f, 0x808080, ""));
            Npc(Melee(GhoulClaws, "Ghoul Claws", 1, 6, 10, 1.2f, 0.9f, 0x80A080, ""));
            Npc(Orb(WispSpark, "Wisp Spark", 1, 22, 30, 1.8f, 8f, 0.9f, 0x60E0E0, ""));
            Npc(Melee(BatFang, "Bat Fang", 1, 2, 4, 0.9f, 0.6f, 0x605060, ""));
            Npc(Melee(WerewolfMaul, "Werewolf Maul", 2, 14, 22, 1.6f, 0.75f, 0x7A5A3A, ""));
            Npc(Orb(WitchOrb, "Moon Witch Orb", 2, 35, 50, 1.5f, 9f, 0.6f, 0xB070F0, ""));
            Npc(Melee(GuardSpear, "Guard Spear", 2, 8, 12, 1.8f, 0.8f, 0xA0A0A0, ""));
            Npc(Gun(RiflemanMusket, "Musket", 1, AmmoType.None, 12, 18, 12f, 1f, 1.4f, 22f, 0, 0x806040, ""));
            Npc(Orb(MysticOrb, "Mystic Orb", 1, 28, 38, 1.6f, 9f, 0.7f, 0x80A0F0, ""));
            Npc(Melee(HuskClaws, "Husk Claws", 1, 7, 11, 1.2f, 0.85f, 0x705070, ""));
            Npc(Gun(HollowRifle, "Hollow Rifle", 1, AmmoType.None, 10, 15, 11f, 2f, 1.2f, 20f, 0, 0x503050, ""));
            Npc(Orb(SeerOrb, "Seer Orb", 1, 30, 42, 1.6f, 9f, 0.7f, 0xA040C0, ""));
            Npc(Melee(VendorFists, "Fists", 1, 4, 6, 1.0f, 1.0f, 0xC0A080, ""));
            Npc(Orb(ThornmotherStaff, "Thornmother's Staff", 3, 60, 80, 1.4f, 11f, 0.4f, 0x5FC040, ""));
            Npc(Gun(CinderTyrantGun, "Cinder Gatling", 3, AmmoType.None, 14, 20, 13f, 3f, 0.18f, 24f, 0, 0xE0602A, ""));
            Npc(Melee(RimeWardenBlade, "Rime Warden's Blade", 3, 22, 32, 2.2f, 0.7f, 0x9FD8F0, ""));
            Npc(Orb(BogMatriarchOrb, "Matriarch's Orb", 3, 55, 75, 1.6f, 10f, 0.35f, 0x4AAA8A, ""));
            Npc(Gun(SovereignRifle, "Sovereign's Rifle", 3, AmmoType.None, 40, 55, 20f, 2f, 1.6f, 34f, 0, 0xE8C050, ""));
            Npc(Melee(HollowKingBlade, "Hollow King's Blade", 4, 30, 45, 2.4f, 0.65f, 0x8A3ABA, ""));
        }

        static ItemDef Add(ItemDef d)
        {
            Defs[d.Id] = d;
            AllList.Add(d);
            return d;
        }

        /// <summary>Weapon damage is scaled up across the board so mistakes in combat are punished.</summary>
        static void SetDamage(ItemDef d, int min, int max)
        {
            d.DamageMin = Math.Max(1, (int)Math.Round(min * Balance.DamageScale));
            d.DamageMax = Math.Max(d.DamageMin, (int)Math.Round(max * Balance.DamageScale));
        }

        static ItemDef Melee(ushort id, string name, int tier, int min, int max, float range, float cooldown, uint color, string desc)
        {
            ItemDef d = new ItemDef();
            d.Id = id;
            d.Name = name;
            d.Category = ItemCategory.Weapon;
            d.Weapon = WeaponType.Melee;
            d.Tier = tier;
            SetDamage(d, min, max);
            d.Range = range;
            d.Cooldown = cooldown;
            d.Color = color;
            d.Description = desc;
            return Add(d);
        }

        static ItemDef Gun(ushort id, string name, int tier, AmmoType ammo, int min, int max, float range, float ricochet,
            float cooldown, float speed, int capacity, uint color, string desc)
        {
            ItemDef d = new ItemDef();
            d.Id = id;
            d.Name = name;
            d.Category = ItemCategory.Weapon;
            d.Weapon = WeaponType.Firearm;
            d.Tier = tier;
            d.Ammo = ammo;
            SetDamage(d, min, max);
            d.Range = range;
            d.Ricochet = ricochet;
            d.Cooldown = cooldown;
            d.ProjectileSpeed = speed;
            d.ProjectileRadius = ammo == AmmoType.Heavy ? 0.16f : 0.12f;
            d.AmmoCapacity = capacity;
            d.Color = color;
            d.Description = desc;
            switch (ammo)
            {
                case AmmoType.Light: d.ProjectileKind = ProjectileKind.BulletLight; break;
                case AmmoType.Heavy: d.ProjectileKind = ProjectileKind.BulletHeavy; break;
                case AmmoType.Medium: d.ProjectileKind = ProjectileKind.BulletMedium; break;
                default: d.ProjectileKind = ProjectileKind.EnemyBullet; break;
            }
            return Add(d);
        }

        /// <summary>Orb bolts and casts never ricochet: ricochet belongs to firearms alone.</summary>
        static ItemDef Orb(ushort id, string name, int tier, int min, int max, float castTime, float range,
            float cooldown, uint color, string desc)
        {
            ItemDef d = new ItemDef();
            d.Id = id;
            d.Name = name;
            d.Category = ItemCategory.Weapon;
            d.Weapon = WeaponType.Orb;
            d.Tier = tier;
            SetDamage(d, min, max);
            d.CastTime = castTime;
            d.Range = range;
            d.Ricochet = 0f;
            d.Cooldown = cooldown;
            d.ProjectileSpeed = 12f;
            d.ProjectileRadius = 0.15f;
            d.BigProjectileSpeed = 9f;
            d.BigProjectileRadius = 0.4f;
            d.Color = color;
            d.Description = desc;
            d.ProjectileKind = ProjectileKind.OrbBolt;
            d.BigProjectileKind = ProjectileKind.OrbBig;
            return Add(d);
        }

        static ItemDef Stack(ushort id, string name, ItemCategory category, int maxStack, uint color, string desc)
        {
            ItemDef d = new ItemDef();
            d.Id = id;
            d.Name = name;
            d.Category = category;
            d.MaxStack = maxStack;
            d.Color = color;
            d.Description = desc;
            d.Tier = 0;
            return Add(d);
        }

        static ItemDef Container(ushort id, string name, bool belt, uint color, string desc)
        {
            ItemDef d = Stack(id, name, ItemCategory.Container, 1, color, desc);
            d.ContainerSlots = InventoryLayout.SlotsPerContainer;
            d.IsBelt = belt;
            return d;
        }

        static ItemDef Gear(ushort id, string name, ItemCategory category, int tier, uint color, string desc)
        {
            ItemDef d = new ItemDef();
            d.Id = id;
            d.Name = name;
            d.Category = category;
            d.Tier = tier;
            d.Color = color;
            d.Description = desc;
            d.Stats = new StatBlock();
            return Add(d);
        }

        static void MakeHat(WeaponType type, int tier, string baseName, uint color)
        {
            ItemDef h = Gear(HatId(type, tier), TierWord[tier] + " " + baseName, ItemCategory.Hat, tier,
                MixColor(color, 0xF0D070, (tier - 1) / 12f), "");
            h.HatType = type;
            h.Stats.With(StatId.ForWeapon(type), 2 * tier + 1);
            h.DamageBonusPercent = 2 * tier;
            h.ArtKey = "hat_" + WeaponTypeName(type).ToLowerInvariant() + "_" + tier;
        }

        static uint MixColor(uint a, uint b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            uint r = (uint)(((a >> 16) & 255) * (1f - t) + ((b >> 16) & 255) * t);
            uint g = (uint)(((a >> 8) & 255) * (1f - t) + ((b >> 8) & 255) * t);
            uint bl = (uint)((a & 255) * (1f - t) + (b & 255) * t);
            return (r << 16) | (g << 8) | bl;
        }

        static void Unique(ItemDef d, int faction)
        {
            d.UniqueFrom = (byte)faction;
        }

        static void Npc(ItemDef d)
        {
            d.NpcOnly = true;
            if (d.ProjectileKind == ProjectileKind.OrbBolt) d.ProjectileKind = ProjectileKind.EnemyBolt;
            if (d.BigProjectileKind == ProjectileKind.OrbBig) d.BigProjectileKind = ProjectileKind.EnemyBig;
            if (d.Weapon == WeaponType.Firearm) d.ProjectileKind = ProjectileKind.EnemyBullet;
        }

        public static ushort AmmoItemFor(AmmoType t)
        {
            switch (t)
            {
                case AmmoType.Light: return LightAmmo;
                case AmmoType.Medium: return MediumAmmo;
                case AmmoType.Heavy: return HeavyAmmo;
                default: return 0;
            }
        }

        public static string WeaponTypeName(WeaponType t)
        {
            switch (t)
            {
                case WeaponType.Melee: return "Melee";
                case WeaponType.Firearm: return "Firearm";
                case WeaponType.Orb: return "Orb";
                default: return "None";
            }
        }

        public static string AmmoName(AmmoType t)
        {
            switch (t)
            {
                case AmmoType.Light: return "Light";
                case AmmoType.Medium: return "Medium";
                case AmmoType.Heavy: return "Heavy";
                default: return "None";
            }
        }

        public static string CategoryName(ItemDef d)
        {
            switch (d.Category)
            {
                case ItemCategory.Weapon: return WeaponTypeName(d.Weapon);
                case ItemCategory.Armour: return "Armour";
                case ItemCategory.Hat: return WeaponTypeName(d.HatType) + " hat";
                case ItemCategory.Chain: return "Chain";
                case ItemCategory.Container: return d.IsBelt ? "Pouch belt" : "Bag";
                case ItemCategory.Ammo: return "Ammunition";
                default: return "";
            }
        }

        static string F(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        /// <summary>Tooltip text. Stats that do not apply to the item are not shown.</summary>
        public static string Describe(ItemStack s)
        {
            ItemDef d = s.Def;
            if (d == null) return "";
            StringBuilder sb = new StringBuilder();
            sb.Append(d.Name);
            if (d.IsWeapon)
            {
                sb.Append("\n").Append(WeaponTypeName(d.Weapon)).Append(" - Tier ").Append(d.Tier);
                sb.Append("\nRequires ").Append(Balance.StatName(d.Weapon)).Append(" ").Append(Balance.StatRequiredForTier(d.Tier));
                sb.Append("\nDamage ").Append(d.DamageMin).Append(" to ").Append(d.DamageMax);
                if (d.Weapon == WeaponType.Orb) sb.Append("\nCast Time ").Append(F(d.CastTime)).Append("s");
                sb.Append("\nRange ").Append(F(d.Range));
                if (d.Weapon == WeaponType.Firearm) sb.Append("\nRicochet ").Append(F(d.Ricochet));
                sb.Append("\nCooldown ").Append(F(d.Cooldown)).Append("s");
                switch (d.Weapon)
                {
                    case WeaponType.Firearm:
                        if (d.Ammo != AmmoType.None)
                            sb.Append("\nAmmo ").Append(AmmoName(d.Ammo)).Append(" (").Append(s.Ammo).Append("/").Append(d.AmmoCapacity).Append(")");
                        sb.Append("\nShot arc ").Append(F(Balance.GunMaxArc(d.GunClass))).Append(" deg, aimed ")
                          .Append(F(Balance.GunMinArc(d.GunClass, 0))).Append(" deg");
                        sb.Append("\nDamage grows with distance flown");
                        sb.Append("\nPistol whip (V): stuns");
                        break;
                    case WeaponType.Orb:
                        sb.Append("\nInvocation per bolt ").Append(F(Balance.OrbBoltCost(d.Tier))).Append(", per cast ").Append(F(Balance.OrbCastCost(d.Tier)));
                        break;
                    case WeaponType.Melee:
                        if (d.Tier > 1)
                            sb.Append("\nDash cooldown ").Append(F(Balance.DashCooldownFor(d.Cooldown))).Append("s, costs ")
                              .Append(F(Balance.DashCost(d.Tier))).Append(" Finesse");
                        else sb.Append("\nNo dash (tier 1)");
                        break;
                }
                if (d.IsTool) sb.Append("\nTool: chops trees");
            }
            else if (d.IsGear)
            {
                sb.Append("\n").Append(CategoryName(d)).Append(" - Tier ").Append(d.Tier);
                if (d.Stats != null && !d.Stats.IsEmpty) sb.Append("\n").Append(d.Stats.Describe("\n"));
                if (d.DamageBonusPercent > 0)
                    sb.Append("\n+").Append(d.DamageBonusPercent).Append("% ").Append(WeaponTypeName(d.HatType).ToLowerInvariant()).Append(" damage");
                if (d.Ability != ChainAbility.None)
                    sb.Append("\nAbility (Space): ").Append(ChainAbility.Name(d.Ability))
                      .Append(" - ").Append(F(Balance.AbilityCooldown(d.Ability))).Append("s cooldown");
            }
            else if (d.IsContainer)
            {
                sb.Append("\n").Append(CategoryName(d)).Append(": +").Append(d.ContainerSlots).Append(" slots");
            }
            else if (s.Count > 1)
            {
                sb.Append(" x").Append(s.Count);
            }
            if (!string.IsNullOrEmpty(d.Description)) sb.Append("\n").Append(d.Description);
            return sb.ToString();
        }
    }
}
