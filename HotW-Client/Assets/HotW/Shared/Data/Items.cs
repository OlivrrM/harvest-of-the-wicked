using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HotW.Shared
{
    public enum WeaponType : byte { None = 0, Melee = 1, Firearm = 2, Orb = 3 }

    public enum WeaponMotion : byte { Automatic, Blade, Axe, Pistol, Smg, Rifle }

    public enum MeleeStyle : byte { Swing, Scratch, Rake, Bite }

    public enum AmmoType : byte { None = 0, Light = 1, Medium = 2, Heavy = 3 }

    public enum ItemCategory : byte
    {
        None = 0, Weapon = 1, Ammo = 2, Material = 3, Placeable = 4, Trophy = 5,
        Armour = 6, Hat = 7, Chain = 8, Container = 9, Cartridge = 10, Ability = 11, Currency = 12
    }

    /// <summary>Active gear. IDs also select the effect sent to nearby players.</summary>
    public static class GearAbility
    {
        public const byte None = 0;
        public const byte Vanish = 1, Fear = 2, Blind = 3;

        public static string Name(byte a)
        {
            switch (a)
            {
                case Vanish: return "Vanish";
                case Fear: return "Fear";
                case Blind: return "Blind";
                default: return "";
            }
        }
    }

    public enum ChainPassive : byte { None, LastStand, Executioner, Reap }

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

    public enum ItemQuality : byte { Standard, Custom }

    public enum ItemMaterial : byte { Automatic, Stone, Wood, Shiny, Metal, Equipment, Cloth, Plastic, Paper, Coin }

    public sealed class ItemDef
    {
        public ushort Id;
        public string Name;
        public string Description = "";
        public ItemCategory Category;
        public ItemMaterial Handling;

        public ItemMaterial SoundMaterial
        {
            get
            {
                if (Handling != ItemMaterial.Automatic) return Handling;
                switch (Category)
                {
                    case ItemCategory.Weapon:
                        if (Weapon == WeaponType.Orb) return ItemMaterial.Stone;
                        if (Weapon == WeaponType.Firearm) return ItemMaterial.Equipment;
                        return IsTool ? ItemMaterial.Wood : ItemMaterial.Metal;
                    case ItemCategory.Ammo: return ItemMaterial.Metal;
                    case ItemCategory.Chain: return ItemMaterial.Shiny;
                    case ItemCategory.Container: return IsBelt ? ItemMaterial.Equipment : ItemMaterial.Cloth;
                    case ItemCategory.Hat:
                    case ItemCategory.Armour: return ItemMaterial.Cloth;
                    case ItemCategory.Ability: return ItemMaterial.Stone;
                    case ItemCategory.Cartridge: return ItemMaterial.Plastic;
                    case ItemCategory.Currency: return ItemMaterial.Paper;
                    case ItemCategory.Material:
                    case ItemCategory.Placeable: return ItemMaterial.Wood;
                    default: return ItemMaterial.Equipment;
                }
            }
        }
        public WeaponType Weapon;
        public int Tier = 1;
        public ItemQuality Quality;
        public uint QualityColor = 0xE3BF86;
        /// <summary>Tier 0 equipment issued at creation. One bit per faction, as in Factions.AliveMaskAll.</summary>
        public int StarterFactions;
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
        public float ReloadTime;
        public MeleeStyle Style;
        public bool IsTool;
        public WeaponMotion Motion;
        public bool NoRandomLoot;
        public int MaxStack = 1;
        // Zero selects the tier curve. Explicit values let designers tune exceptional items.
        public int FuelPower, PawnCents;
        static readonly int[] Heat = {1,2,4,8,17,36,78,165,350,750,1600};
        static readonly int[] Copper = {1,9,20,43,90,185,390,805,1625,3315,6760};
        // One cent always burns for one hundredth of the configured dollar reward.
        public decimal Fuel
        {
            get
            {
                if (Id==Items.Cent) return Items.Get(Items.Dollars).Fuel / 100m;
                return FuelPower>0 ? FuelPower : Heat[Math.Max(0,Math.Min(10,Tier))];
            }
        }
        public int PawnValue { get { return StarterOnly || Category==ItemCategory.Currency || NpcOnly ? 0 :
            PawnCents>0 ? PawnCents : Id==Items.Jawbone?5:Id==Items.Lumber?4:Copper[Math.Max(0,Math.Min(10,Tier))]; } }
        public byte PlacesBlock;
        public bool NpcOnly;
        /// <summary>Original unique faction marker. Excludes these weapons from conquest rolls. NPC drops are explicit.</summary>
        public byte UniqueFrom;
        public uint Color = 0xC0C0C0;
        public byte ProjectileKind;
        public byte BigProjectileKind;

        /// <summary>Stat bonuses while equipped (armour, ability gear and chains).</summary>
        public StatBlock Stats;
        /// <summary>Hats: the weapon type the hat is made for.</summary>
        public WeaponType HatType;
        public byte Ability;
        public ChainPassive Passive;
        /// <summary>Bags and pouch belts: inventory slots they add.</summary>
        public int ContainerSlots;
        /// <summary>Containers: a pouch belt (belt slots) rather than a bag (bag slots).</summary>
        public bool IsBelt;
        /// <summary>Sprite key of the hat graphic ("hat_melee_3"); see the art pipeline in the README.</summary>
        public string ArtKey = "";

        public bool IsWeapon { get { return Category == ItemCategory.Weapon; } }
        // Untiered supplies also store zero. Only equippable gear can be starter-only.
        public bool StarterOnly { get { return Tier == 0 && (IsWeapon || IsGear); } }
        public bool CanDash { get { return Weapon == WeaponType.Melee && Tier >= 1 && Id != Items.LumberjackAxe; } }
        public bool CanChargeOrb { get { return Weapon == WeaponType.Orb && Tier >= 1; } }
        public bool IsContainer { get { return Category == ItemCategory.Container; } }
        /// <summary>Armour, ability gear and chains.</summary>
        public bool IsGear { get { return Category == ItemCategory.Armour || Category == ItemCategory.Ability || Category == ItemCategory.Chain; } }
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

    public static partial class Items
    {
        static partial void RegisterDesigns();

        public static WeaponMotion MotionFor(ushort id)
        {
            ItemDef d = Get(id);
            if (d == null) return WeaponMotion.Automatic;
            if (d.Motion != WeaponMotion.Automatic) return d.Motion;
            if (d.Weapon == WeaponType.Melee) return d.IsTool ? WeaponMotion.Axe : WeaponMotion.Blade;
            if (d.Weapon != WeaponType.Firearm) return WeaponMotion.Automatic;
            switch (id)
            {
                case ResidentUzi: case ScrapSmg: case RicochetRepeater: return WeaponMotion.Smg;
                case ResidentAK: case HollowRifle: case SovereignRifle:
                case HuntingRifle: case GraveCarbine: case SovereignLongshot: return WeaponMotion.Rifle;
                default: return WeaponMotion.Pistol;
            }
        }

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
        public const ushort Dollars = 44, Jawbone = 45, Cent = 46;
        // Boss uniques
        public const ushort ThornLash = 50, CinderCannon = 51, RimefangBlade = 52, BogEye = 53, SovereignLongshot = 54, HollowCrownBlade = 55;
        public const ushort VictorsBanner = 60;
        // Containers
        public const ushort Bag = 70, PouchBelt = 71, JumpyCoupe = 72, CubeFall = 73, NegativeOne = 74;
        // IDs 80–85 were retired with the temporary starter gear in Build 101.
        // NPC only weapons
        public const ushort RatSwipe = 100, GhoulClaws = 101, WispSpark = 102, BatFang = 103, WerewolfMaul = 104, WitchOrb = 105,
            GuardSpear = 106, RiflemanMusket = 107, MysticOrb = 108, HuskClaws = 109, HollowRifle = 110, SeerOrb = 111, VendorFists = 112, StrayBite = 113,
            ResidentPistol = 114, ResidentUzi = 115, ResidentAK = 116, MaggotBite = 117, HeronBill = 118, PincerBite = 119;
        public const ushort ThornmotherStaff = 120, CinderTyrantGun = 121, RimeWardenBlade = 122, BogMatriarchOrb = 123,
            SovereignRifle = 124, HollowKingBlade = 125;

        public const int MaxGearTier = 10;
        public const int MaxAccessoryTier = 5;
        const ushort ArmourBase = 200, HatBase = 300, ChainBase = 400, AbilityBase = 500;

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

        // Keep ten IDs per family so later ranks have room. Retired hats occupy 301-330.
        public static ushort AbilityId(byte ability, int tier)
        {
            return (ushort)(AbilityBase + (ability - 1) * 10 + Math.Max(1, Math.Min(Balance.ActiveAbilityTiers, tier)));
        }

        public static ushort ChainId(int variant, int tier)
        {
            return (ushort)(ChainBase + variant * 10 + Math.Max(1, Math.Min(MaxAccessoryTier, tier)));
        }

        public static int AccessoryTier(int gearTier)
        {
            return Math.Min(MaxAccessoryTier, (Clamp(gearTier) + 1) / 2);
        }

        // Only the save reader accepts retired IDs. The catalogue, loot and admin commands never expose them.
        public static ushort SavedItemId(ushort id)
        {
            // Build 119 test gear above T2 resolves to the highest available successor.
            int old = id - AbilityBase - 1;
            if (old >= 0 && old < 25 && old % 10 < 5)
                return AbilityId((byte)(1 + old / 10), old % 10 + 1);
            if (id > HatBase && id <= HatBase + 30)
            {
                int offset = id - HatBase - 1;
                byte ability = offset < 10 ? GearAbility.Blind : offset < 20 ? GearAbility.Fear : GearAbility.Vanish;
                return AbilityId(ability, AccessoryTier(offset % 10 + 1));
            }
            if (id > ChainBase && id <= ChainBase + ChainVariants.Length * 10)
            {
                int offset = id - ChainBase - 1;
                return ChainId(offset / 10, offset % 10 + 1);
            }
            return id;
        }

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
            new[] { StatId.Lifeblood }, new[] { StatId.Invocation }, new[] { StatId.Finesse }, new[] { StatId.Precision },
            new[] { StatId.Quickness }, new[] { StatId.Hardiness },
            new[] { StatId.Lifeblood, StatId.Hardiness }, new[] { StatId.Finesse, StatId.Quickness },
            new[] { StatId.Precision, StatId.Quickness }, new[] { StatId.Invocation, StatId.Lifeblood }
        };

        static readonly string[] ChainVariantNames = { "", "", "", "", "", "", "Warden's", "Duelist's", "Hunter's", "Sage's" };
        static readonly ChainPassive[] ChainPassives =
        {
            ChainPassive.LastStand, ChainPassive.Reap, ChainPassive.Executioner, ChainPassive.Executioner,
            ChainPassive.Reap, ChainPassive.LastStand, ChainPassive.LastStand, ChainPassive.Executioner,
            ChainPassive.Executioner, ChainPassive.Reap
        };

        static readonly uint[] StatColors = { 0xD04848, 0x9A64E6, 0xE0962E, 0x4A94E0, 0x5CC466, 0xA8A8B8, 0xC85A38, 0xD6BD58, 0x47B499 };

        static Items()
        {
            // ---- Melee: left click swipes, right click dashes (tier 1+ except Lumber Axe, costs Finesse).
            Melee(RustedBlade, "Rusted Blade", 1, 6, 10, 1.6f, 0.45f, 0xA08F7A, "A notched blade. Better than nothing.");
            ItemDef axe = Melee(LumberjackAxe, "Lumber Axe", 1, 5, 8, 1.4f, 0.6f, 0x9C6B3C, "Chops trees into logs. Too clumsy to dash with.");
            axe.IsTool = true;
            Melee(IronLongsword, "Iron Longsword", 2, 11, 17, 1.8f, 0.5f, 0xB8C0C8, "Balanced steel. Long enough to dash through a crowd.");
            Melee(BoneCleaver, "Bone Cleaver", 2, 15, 23, 1.5f, 0.7f, 0xE0D8C0, "Heavy, slow and very final.");
            Melee(ReaverScythe, "Reaver Scythe", 3, 19, 29, 2.2f, 0.55f, 0x7A8A9A, "Harvests in wide arcs.");
            Melee(WickedEdge, "Wicked Edge", 4, 27, 39, 2.0f, 0.45f, 0x9A3A6A, "It hungers.");

            // ---- Firearms: left click fires, right click aims (narrows the shot arc). Need ammunition.
            Gun(OldRevolver, "Old Revolver", 1, AmmoType.Medium, 11, 16, 18f, 1f, 0.55f, 24f, 6, 0x8A7A6A, "Six chambers and a prayer.", 1.65f);
            Gun(ScrapSmg, "Scrap SMG", 1, AmmoType.Light, 4, 6, 14f, 1f, 0.12f, 22f, 25, 0x6A6A6A, "Sprays light rounds. Eats ammunition.", 1.85f);
            Gun(HuntingRifle, "Hunting Rifle", 2, AmmoType.Heavy, 30, 44, 26f, 2f, 1.2f, 32f, 5, 0x7A5A3A, "One shot, one harvest.", 2.4f);
            Gun(ServicePistol, "Service Pistol", 2, AmmoType.Medium, 15, 22, 20f, 2f, 0.45f, 26f, 8, 0x5A6A7A, "Reliable sidearm with a springy barrel.", 1.25f);
            Gun(GraveCarbine, "Grave Carbine", 3, AmmoType.Medium, 21, 30, 22f, 2f, 0.35f, 28f, 15, 0x4A5A4A, "Dug up, cleaned, still deadly.", 2.1f);
            Gun(RicochetRepeater, "Ricochet Repeater", 3, AmmoType.Light, 7, 11, 16f, 4f, 0.1f, 24f, 32, 0xB0A040, "Bullets that refuse to stop bouncing.", 2.0f);

            // ---- Orbs: left click slowing bolts (5% damage), right click charged cast (100% damage). Cost Invocation.
            Orb(CrackedOrb, "Cracked Orb", 1, 30, 40, 1.4f, 9f, 0.35f, 0x8A6ACA, "Leaks a little power with every spell.");
            Orb(GlimmerOrb, "Glimmer Orb", 2, 45, 60, 1.3f, 10f, 0.32f, 0x6AAAEA, "Hums softly at night.");
            Orb(HexedOrb, "Hexed Orb", 3, 65, 85, 1.2f, 11f, 0.3f, 0x9A4ACA, "Whispers the names of the slain.");
            Orb(WickedOrb, "Orb of the Wicked", 4, 90, 120, 1.1f, 12f, 0.28f, 0xCA3A7A, "A harvest of souls, made glass.");

            // ---- Ammunition (scarce: firearms hit very hard)
            Stack(LightAmmo, "Light Ammo", ItemCategory.Ammo, 0xD8C860, "Small rounds for SMGs and repeaters. Press R or drag onto your equipped gun to reload.");
            Stack(MediumAmmo, "Medium Ammo", ItemCategory.Ammo, 0xD89040, "Rounds for pistols and carbines. Press R or drag onto your equipped gun to reload.");
            Stack(HeavyAmmo, "Heavy Ammo", ItemCategory.Ammo, 0xD85040, "Rare rifle rounds. Press R or drag onto your equipped gun to reload.");
            Get(LightAmmo).Ammo = AmmoType.Light;
            Get(MediumAmmo).Ammo = AmmoType.Medium;
            Get(HeavyAmmo).Ammo = AmmoType.Heavy;

            // ---- Building
            Stack(Dollars, "Dollars", ItemCategory.Currency, 0x829067, "Folded bills held together with a rubber band.").Handling = ItemMaterial.Paper;
            Stack(Cent,"Cent",ItemCategory.Currency,0xAB7044,"Worn copper change. A hundred to the dollar.").Handling = ItemMaterial.Coin;
            Get(Cent).MaxStack=999;
            Stack(Jawbone, "Intact Dog Jawbone", ItemCategory.Material, 0xB9A388, "A heavy lower jaw. Bits of gristle cling to the bone, and every tooth is still in place.").Handling = ItemMaterial.Stone;
            Stack(Log, "Wood", ItemCategory.Material, 0x8A5A2A, "Saw two pieces into a plank at the West Wood workshop.");
            Stack(Lumber, "Planks", ItemCategory.Placeable, 0xC09060, "Use in the wilderness to build a wall. Adjoining planks connect.").PlacesBlock = BlockType.LumberWall;
            Stack(Door, "Door", ItemCategory.Placeable, 0x7A4A2A, "Only your faction can walk through it.").PlacesBlock = BlockType.Door;
            Stack(Torch, "Torch", ItemCategory.Placeable, 0xF0A040, "Light against the night.").PlacesBlock = BlockType.Torch;

            // ---- Boss uniques (only other factions can earn these)
            Unique(Orb(ThornLash, "Thornmother's Lash", 3, 70, 90, 1.0f, 11f, 0.28f, 0x5FC040, "Unique: taken from the Thornmother."), FactionId.Wicked);
            Unique(Gun(CinderCannon, "Cinder Hand-Cannon", 3, AmmoType.Heavy, 45, 60, 21f, 3f, 0.9f, 26f, 4, 0xE0602A, "Unique: pried from the Cinder Tyrant.", 2.25f), FactionId.Ashborn);
            Unique(Melee(RimefangBlade, "Rimefang Greatsword", 3, 24, 34, 2.0f, 0.5f, 0x9FD8F0, "Unique: shattered from the Rime Warden."), FactionId.Frostbound);
            Unique(Orb(BogEye, "Bog Matriarch's Eye", 3, 60, 80, 1.3f, 10f, 0.22f, 0x4AAA8A, "Unique: plucked from the Bog Matriarch."), FactionId.Mirefolk);
            Unique(Gun(SovereignLongshot, "Sovereign's Longshot", 3, AmmoType.Heavy, 55, 75, 30f, 2f, 1.4f, 40f, 4, 0xE8C050, "Unique: claimed from the Sand Sovereign.", 2.75f), FactionId.Dunewalkers);
            Unique(Melee(HollowCrownBlade, "Hollow Crown Blade", 4, 30, 44, 2.2f, 0.45f, 0x8A3ABA, "Unique: cut from the Hollow King."), FactionId.Hollow);
            Stack(VictorsBanner, "Victor's Banner", ItemCategory.Trophy, 0xF0D060, "Awarded to the faction that conquered an instance.");

            // ---- Containers
            Stack(NegativeOne, "Negative One", ItemCategory.Trophy, 0xD4BDA2, "A cold piece of the cartridge. There is one more face than there should be.");
            Stack(CubeFall, "Cube Fall", ItemCategory.Cartridge, 0x46F6EB, "Game cartridge 02. Roll through the gaps before the screen catches you.");
            Stack(JumpyCoupe, "Jumpy Coupe", ItemCategory.Cartridge, 0x7ADC83, "Game cartridge 01. Play on the console by the CRT in West Wood.");
            Container(Bag, "Bag", false, 0xA07A4A, "A sturdy cloth bag with room for 4 more items. Equip it in a bag slot.");
            Container(PouchBelt, "Pouch Belt", true, 0x7A5A8A, "A belt of pouches with room for 4 more items. Only the most dangerous creatures carry one.");

            // ---- Armour follows weapon progression. Abilities and chains advance half as often.
            for (int t = 1; t <= MaxGearTier; t++)
            {
                ItemDef a = Gear(ArmourId(t), ArmourNames[t], ItemCategory.Armour, t, MixColor(0x8A7A62, 0x5A3A7A, (t - 1) / 9f),
                    "Cloth armour.");
                a.Stats.With(StatId.Hardiness, 2 + 3 * t);
                if (t >= 3) a.Stats.With(StatId.Lifeblood, t - 2);
            }

            for (int t = 1; t <= MaxAccessoryTier; t++)
            {
                if (t <= Balance.ActiveAbilityTiers)
                {
                    MakeAbility(GearAbility.Vanish, t, 0x796D88);
                    MakeAbility(GearAbility.Fear, t, 0xAD534A);
                    MakeAbility(GearAbility.Blind, t, 0xC5B58A);
                }

                for (int v = 0; v < ChainVariants.Length; v++)
                {
                    int[] stats = ChainVariants[v];
                    string name = stats.Length == 1
                        ? ChainMaterial[t] + " Chain of " + StatId.Name(stats[0])
                        : ChainMaterial[t] + " " + ChainVariantNames[v] + " Chain";
                    uint color = stats.Length == 1 ? StatColors[stats[0]] : MixColor(StatColors[stats[0]], StatColors[stats[1]], 0.5f);
                    ItemDef c = Gear(ChainId(v, t), name, ItemCategory.Chain, t, color, "");
                    for (int k = 0; k < stats.Length; k++) c.Stats.With(stats[k], stats.Length == 1 ? 2 * t + 1 : t + 1);
                    if (t >= Balance.PassiveMinTier) c.Passive = ChainPassives[v];
                }
            }

            // ---- NPC weapons (never dropped)
            Npc(Melee(StrayBite, "Stray Bite", 1, 1, 2, 0.9f, 1.1f, 0xA68B74, "", MeleeStyle.Bite));
            Npc(Melee(MaggotBite, "Maggot Bite", 1, 7, 9, 1.1f, 1.25f, 0xB5A161, "", MeleeStyle.Bite));
            Npc(Melee(PincerBite, "Pincer Bite", 1, 31, 36, 1.35f, 1.1f, 0xB19577, "", MeleeStyle.Bite));
            Npc(Melee(HeronBill, "Carrion Peck", 1, 16, 19, 1.65f, 1.05f, 0xB1A281, "", MeleeStyle.Rake));
            Npc(Melee(RatSwipe, "Rat Swipe", 1, 8, 10, 1.05f, 1.05f, 0x927569, "", MeleeStyle.Swing));
            Npc(Melee(GhoulClaws, "Ghoul Claws", 1, 6, 10, 1.2f, 0.9f, 0x80A080, "", MeleeStyle.Scratch));
            Npc(Orb(WispSpark, "Wisp Spark", 1, 22, 30, 1.8f, 8f, 0.9f, 0x60E0E0, ""));
            Npc(Melee(BatFang, "Bat Fang", 1, 2, 4, 0.9f, 0.6f, 0x605060, "", MeleeStyle.Bite));
            Npc(Melee(WerewolfMaul, "Werewolf Maul", 2, 14, 22, 1.6f, 0.75f, 0x7A5A3A, "", MeleeStyle.Scratch));
            Npc(Orb(WitchOrb, "Moon Witch Orb", 2, 35, 50, 1.5f, 9f, 0.6f, 0xB070F0, ""));
            Npc(Melee(GuardSpear, "Guard Spear", 2, 8, 12, 1.8f, 0.8f, 0xA0A0A0, ""));
            Npc(Gun(RiflemanMusket, "Musket", 1, AmmoType.None, 12, 18, 12f, 1f, 1.4f, 22f, 1, 0x806040, "", 2.4f));
            Npc(Orb(MysticOrb, "Mystic Orb", 1, 28, 38, 1.6f, 9f, 0.7f, 0x80A0F0, ""));
            Npc(Melee(HuskClaws, "Husk Claws", 1, 7, 11, 1.2f, 0.85f, 0x705070, "", MeleeStyle.Rake));
            Npc(Gun(HollowRifle, "Hollow Rifle", 1, AmmoType.None, 10, 15, 11f, 2f, 1.2f, 20f, 5, 0x503050, "", 2.2f));
            Npc(Orb(SeerOrb, "Seer Orb", 1, 30, 42, 1.6f, 9f, 0.7f, 0xA040C0, ""));
            Npc(Gun(ResidentPistol, "Resident pistol", 1, AmmoType.Medium, 5, 8, 9f, 0f, .81f, 21f, 8, 0x726761, "", 1.45f));
            Npc(Gun(ResidentUzi, "Resident Uzi", 1, AmmoType.Light, 2, 3, 8f, 0f, .26f, 20f, 18, 0x625956, "", 1.95f));
            Npc(Gun(ResidentAK, "Resident AK-47", 1, AmmoType.Heavy, 8, 12, 11f, 0f, 1.18f, 25f, 12, 0x906040, "", 2.35f));
            Npc(Melee(VendorFists, "Fists", 1, 4, 6, 1.0f, 1.0f, 0xC0A080, ""));
            Npc(Orb(ThornmotherStaff, "Thornmother's Staff", 3, 60, 80, 1.4f, 11f, 0.4f, 0x5FC040, ""));
            Npc(Gun(CinderTyrantGun, "Cinder Gatling", 3, AmmoType.None, 14, 20, 13f, 3f, 0.18f, 24f, 36, 0xE0602A, "", 2.65f));
            Npc(Melee(RimeWardenBlade, "Rime Warden's Blade", 3, 22, 32, 2.2f, 0.7f, 0x9FD8F0, ""));
            Npc(Orb(BogMatriarchOrb, "Matriarch's Orb", 3, 55, 75, 1.6f, 10f, 0.35f, 0x4AAA8A, ""));
            Npc(Gun(SovereignRifle, "Sovereign's Rifle", 3, AmmoType.None, 40, 55, 20f, 2f, 1.6f, 34f, 4, 0xE8C050, "", 2.75f));
            Npc(Melee(HollowKingBlade, "Hollow King's Blade", 4, 30, 45, 2.4f, 0.65f, 0x8A3ABA, ""));
            RegisterDesigns();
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

        static ItemDef Melee(ushort id, string name, int tier, int min, int max, float range, float cooldown, uint color, string desc, MeleeStyle style = MeleeStyle.Swing)
        {
            ItemDef d = new ItemDef();
            d.Id = id;
            d.Name = name;
            d.Category = ItemCategory.Weapon;
            d.Weapon = WeaponType.Melee;
            d.Style = style;
            d.Tier = tier;
            SetDamage(d, min, max);
            d.Range = range;
            d.Cooldown = cooldown;
            d.Color = color;
            d.Description = desc;
            return Add(d);
        }

        static ItemDef Gun(ushort id, string name, int tier, AmmoType ammo, int min, int max, float range, float ricochet,
            float cooldown, float speed, int capacity, uint color, string desc, float reload)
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
            d.ReloadTime = reload;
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

        static ItemDef Stack(ushort id, string name, ItemCategory category, uint color, string desc)
        {
            ItemDef d = new ItemDef();
            d.Id = id;
            d.Name = name;
            d.Category = category;
            d.Color = color;
            d.Description = desc;
            d.Tier = 0;
            if (category == ItemCategory.Ammo || category == ItemCategory.Material || category == ItemCategory.Currency || category == ItemCategory.Placeable)
                d.MaxStack = id == LightAmmo ? 300 : 200;
            return Add(d);
        }

        static ItemDef Container(ushort id, string name, bool belt, uint color, string desc)
        {
            ItemDef d = Stack(id, name, ItemCategory.Container, color, desc);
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

        static void MakeAbility(byte ability, int tier, uint color)
        {
            ItemDef gear = Gear(AbilityId(ability, tier), GearAbility.Name(ability) + (tier == 1 ? " I" : " II"),
                ItemCategory.Ability, tier, color, "");
            gear.Ability = ability;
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
                case ItemCategory.Ability: return "Ability";
                case ItemCategory.Chain: return "Chain";
                case ItemCategory.Container: return d.IsBelt ? "Pouch belt" : "Bag";
                case ItemCategory.Ammo: return "Ammunition";
                default: return "";
            }
        }

        static string F(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        // The designer reads these same tier descriptions, including the cooldown and range.
        public static string AbilityDescription(byte ability, int tier)
        {
            if (ability == GearAbility.None) return "";
            StringBuilder sb = new StringBuilder("Shift - ");
            sb.Append(GearAbility.Name(ability)).Append(" (").Append(F(Balance.AbilityCooldown(ability))).Append("s cooldown)");
            switch (ability)
            {
                case GearAbility.Vanish:
                    sb.Append("\nInvisible for ").Append(F(Balance.VanishSeconds(tier))).Append("s. Damage reveals you.")
                      .Append("\nEnemies detect you within ").Append(F(Balance.DetectionRadius(tier))).Append(" yd.");
                    break;
                case GearAbility.Fear:
                    sb.Append("\nEnemies within ").Append(F(Balance.FearRadius(tier))).Append(" yd flee for ")
                      .Append(F(Balance.ControlSeconds)).Append("s.\nDirect damage breaks fear.");
                    break;
                case GearAbility.Blind:
                    sb.Append("\nThrow a volley up to ").Append(F(Balance.AbilityRange)).Append(" yd. Radius ")
                      .Append(F(Balance.BlindRadius(tier))).Append(" yd.\nEnemies wander and attack at random for ")
                      .Append(F(Balance.ControlSeconds)).Append("s.\nThey sense targets within ").Append(F(Balance.BlindSight)).Append(" yd.");
                    break;
            }
            return sb.ToString();
        }

        /// <summary>Tooltip text. Stats that do not apply to the item are not shown.</summary>
        public static string Describe(ItemStack s, StatsMsg stats = null, bool detailsOnly = false)
        {
            ItemDef d = s.Def;
            if (d == null) return "";
            StringBuilder sb = new StringBuilder();
            if (!detailsOnly)
            {
                sb.Append(d.Name);
                if (d.StarterOnly) sb.Append("\nStarter gear");
            }
            if (d.IsWeapon)
            {
                if (!detailsOnly) sb.Append("\n").Append(WeaponTypeName(d.Weapon)).Append(" - Tier ").Append(d.Tier);
                if (!detailsOnly) sb.Append("\nRequires ").Append(Balance.StatName(d.Weapon)).Append(" ").Append(Balance.StatRequiredForTier(d.Tier));
                if (!detailsOnly && d.IsTool && Balance.ForestryRequired(d.Tier) > 0)
                    sb.Append(" and Forestry ").Append(Balance.ForestryRequired(d.Tier));
                int bonus = stats != null ? stats.Lethality : 0;
                int haste = stats != null ? stats.Haste : 0;
                if (d.Weapon != WeaponType.Orb || d.CanChargeOrb)
                    sb.Append(d.Weapon == WeaponType.Orb ? "\nCast damage " : "\nDamage ").Append(d.DamageMin + bonus).Append(" to ").Append(d.DamageMax + bonus);
                if (d.Weapon == WeaponType.Orb)
                {
                    sb.Append("\nBolt damage ").Append(Balance.OrbBoltDamage(d.DamageMin) + bonus).Append(" to ").Append(Balance.OrbBoltDamage(d.DamageMax) + bonus);
                    if (d.CanChargeOrb && !detailsOnly) sb.Append("\nCast time ").Append(F(Balance.CastDuration(d, haste))).Append("s");
                }
                sb.Append("\nRange ").Append(F(d.Range));
                if (d.Weapon == WeaponType.Firearm) sb.Append("\nRicochet ").Append(F(d.Ricochet));
                sb.Append(d.Weapon == WeaponType.Orb ? "\nBolt cooldown " : "\nCooldown ").Append(F(Balance.AttackCooldown(d, haste))).Append("s");
                switch (d.Weapon)
                {
                    case WeaponType.Firearm:
                        if (d.Ammo != AmmoType.None)
                            sb.Append("\nAmmo ").Append(AmmoName(d.Ammo)).Append(" (").Append(s.Ammo).Append("/").Append(d.AmmoCapacity).Append(")");
                        if (d.ReloadTime > 0) sb.Append("\nReload (R) ").Append(F(Balance.ReloadDuration(d, haste))).Append("s");
                        sb.Append("\nShot arc ").Append(F(Balance.GunMaxArc(d.GunClass))).Append(" deg, aimed ")
                          .Append(F(Balance.GunMinArc(d.GunClass, stats != null ? Balance.PrecisionSurplus(stats.Precision, d.Tier) : 0))).Append(" deg");
                        sb.Append("\nDamage grows with distance flown");
                        sb.Append("\nPistol whip (V): stuns");
                        break;
                    case WeaponType.Orb:
                        sb.Append("\nInvocation per bolt ").Append(F(Balance.OrbBoltCost(d.Tier)));
                        if (d.CanChargeOrb && !detailsOnly) sb.Append(", per cast ").Append(F(Balance.OrbCastCost(d.Tier)));
                        else if (!d.CanChargeOrb) sb.Append("\nBolts only. Charged casts unlock at Tier 1.");
                        break;
                    case WeaponType.Melee:
                        if (d.CanDash && !detailsOnly)
                            sb.Append("\nDash cooldown ").Append(F(Balance.DashCooldownFor(d.Cooldown))).Append("s, costs ")
                              .Append(F(Balance.DashCost(d.Tier))).Append(" Finesse");
                        else if (!d.CanDash) sb.Append(d.StarterOnly ? "\nDash unlocks at Tier 1." : "\nNo dash.");
                        break;
                }
                if (d.IsTool) sb.Append("\nTool: chops trees");
            }
            else if (d.IsGear)
            {
                if (!detailsOnly) sb.Append("\n").Append(CategoryName(d)).Append(" - Tier ").Append(d.Tier);
                if (d.Stats != null && !d.Stats.IsEmpty) sb.Append("\n").Append(d.Stats.Describe("\n"));
                if (d.Category == ItemCategory.Ability && d.Ability == GearAbility.None) sb.Append("\nNo active effect yet.");
                if (d.Ability != GearAbility.None) sb.Append("\n").Append(AbilityDescription(d.Ability, d.Tier));
                switch (d.Passive)
                {
                    case ChainPassive.LastStand:
                        sb.Append("\nPassive - Last Stand\nTake ").Append(Balance.PassivePercent(d.Tier))
                          .Append("% less damage at or below half HP.");
                        break;
                    case ChainPassive.Executioner:
                        sb.Append("\nPassive - Executioner\nDeal ").Append(Balance.PassivePercent(d.Tier))
                          .Append("% more weapon damage to targets at or below half HP.");
                        break;
                    case ChainPassive.Reap:
                        sb.Append("\nPassive - Reap\nRecover ").Append(Balance.ReapHeal(d.Tier)).Append(" HP on a weapon kill.");
                        break;
                }
            }
            else if (d.IsContainer)
            {
                sb.Append("\n").Append(CategoryName(d)).Append(": +").Append(d.ContainerSlots).Append(" slots");
            }
            else if (!detailsOnly && s.Count > 1)
            {
                sb.Append(" x").Append(s.Count);
            }
            if (detailsOnly) return sb.ToString().TrimStart();
            if (!string.IsNullOrEmpty(d.Description)) sb.Append("\n").Append(d.Description);
            return sb.ToString();
        }
    }
}
