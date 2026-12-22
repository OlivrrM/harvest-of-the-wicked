using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>
/// Loot tables referenced by EntityTypeDef.LootTable (placeholder balance; tweak freely).
/// The tier of what drops follows the level of the enemy, and what kind of item it is follows the biome or
/// faction it came from (see Affinity).
/// </summary>
public static class Loot
{
    public const byte SmallPest = 1, NightPest = 2, MoonPest = 3, FactionMember = 4, FactionBoss = 5, Hollow = 6, HollowKing = 7, Cache = 8;

    /// <summary>What a drop can be.</summary>
    enum Kind { Melee, Firearm, Orb, Armour, Hat, Chain }

    const int KindCount = 6;

    /// <summary>Weapons players can find, by type and tier (no tools, uniques or NPC weapons).</summary>
    static readonly Dictionary<int, List<ItemDef>> WeaponsByTypeTier = new();
    static readonly Dictionary<int, List<ItemDef>> WeaponsByTier = new();
    static readonly int[] MaxWeaponTier = new int[4];

    static Loot()
    {
        foreach (ItemDef d in Items.All)
        {
            if (!d.IsWeapon || d.NpcOnly || d.UniqueFrom != 0 || d.IsTool) continue;
            Add(WeaponsByTypeTier, (int)d.Weapon * 100 + d.Tier, d);
            Add(WeaponsByTier, d.Tier, d);
            MaxWeaponTier[(int)d.Weapon] = Math.Max(MaxWeaponTier[(int)d.Weapon], d.Tier);
        }
    }

    static void Add(Dictionary<int, List<ItemDef>> map, int key, ItemDef d)
    {
        if (!map.TryGetValue(key, out List<ItemDef> list))
        {
            list = new List<ItemDef>();
            map[key] = list;
        }
        list.Add(d);
    }

    public static ItemStack RandomWeapon(Random rng, int tier)
    {
        tier = Math.Clamp(tier, 1, 4);
        while (tier > 1 && !WeaponsByTier.ContainsKey(tier)) tier--;
        List<ItemDef> list = WeaponsByTier[tier];
        return MakeWeapon(list[rng.Next(list.Count)], rng);
    }

    /// <summary>Found guns hold a few rounds (an eighth to a quarter of a magazine) so they can be tried straight away.</summary>
    public static ItemStack MakeWeapon(ItemDef d, Random rng)
    {
        ushort ammo = 0;
        if (d.Weapon == WeaponType.Firearm && d.AmmoCapacity > 0)
            ammo = (ushort)rng.Next(Math.Max(1, d.AmmoCapacity / 8), Math.Max(1, d.AmmoCapacity / 4) + 1);
        return new ItemStack(d.Id, 1, ammo);
    }

    /// <summary>Item tier for an enemy level: roughly one tier per five levels, give or take one.</summary>
    public static int TierForLevel(int level, Random rng)
    {
        int t = 1 + Math.Max(0, level - 1) / 5;
        double r = rng.NextDouble();
        if (r < 0.2) t--;
        else if (r > 0.85) t++;
        return Math.Clamp(t, 1, Items.MaxGearTier);
    }

    // ------------------------------------------------------------------ affinities

    /// <summary>
    /// How likely each kind of item is to drop in a biome (biome = faction id; pests use the biome they live in,
    /// the Hollow and anything else get an even spread), at a tier.
    ///   The Wicked (1): plenty of low-tier melee, good high-tier firearms, armour at every tier, hats mostly at high tiers.
    ///   Ashborn (2): almost only orbs, hats at every tier, armour at every tier but rarer.
    ///   Frostbound, Mirefolk, Dunewalkers (3-5): placeholders until their affinities are designed.
    /// </summary>
    static float Affinity(int biome, Kind kind, int tier)
    {
        switch (biome)
        {
            case FactionId.Wicked:
                switch (kind)
                {
                    case Kind.Melee: return tier <= 2 ? 5f : tier == 3 ? 1.5f : 0.6f;
                    case Kind.Firearm: return tier <= 1 ? 0.4f : tier == 2 ? 1.5f : 4f;
                    case Kind.Orb: return 0.2f;
                    case Kind.Armour: return 3f;
                    case Kind.Hat: return tier <= 3 ? 0.25f : tier <= 6 ? 1f : 3f;
                    default: return 1f;
                }
            case FactionId.Ashborn:
                switch (kind)
                {
                    case Kind.Melee: return 0.08f;
                    case Kind.Firearm: return 0.08f;
                    case Kind.Orb: return 6f;
                    case Kind.Armour: return 1.2f;
                    case Kind.Hat: return 3f;
                    default: return 1f;
                }
            case FactionId.Frostbound:
                switch (kind)
                {
                    case Kind.Firearm: return 4f;
                    case Kind.Armour: return 3f;
                    case Kind.Orb: return 0.5f;
                    default: return 1f;
                }
            case FactionId.Mirefolk:
                switch (kind)
                {
                    case Kind.Orb: return 4f;
                    case Kind.Chain: return 3f;
                    case Kind.Firearm: return 0.5f;
                    default: return 1f;
                }
            case FactionId.Dunewalkers:
                switch (kind)
                {
                    case Kind.Firearm: return 4f;
                    case Kind.Hat: return 2.5f;
                    case Kind.Chain: return 2.5f;
                    case Kind.Melee: return 0.5f;
                    case Kind.Orb: return 0.5f;
                    default: return 1f;
                }
            default:
                return 1f;
        }
    }

    static readonly float[] Weights = new float[KindCount];

    /// <summary>One random piece of equipment for an enemy of a level from a biome.</summary>
    public static ItemStack RandomGear(Random rng, int level, int biome)
    {
        int tier = TierForLevel(level, rng);
        float total = 0f;
        for (int k = 0; k < KindCount; k++)
        {
            Weights[k] = Affinity(biome, (Kind)k, tier);
            total += Weights[k];
        }
        double r = rng.NextDouble() * total;
        Kind kind = Kind.Chain;
        for (int k = 0; k < KindCount; k++)
        {
            r -= Weights[k];
            if (r < 0)
            {
                kind = (Kind)k;
                break;
            }
        }
        switch (kind)
        {
            case Kind.Melee: return WeaponOf(rng, WeaponType.Melee, tier);
            case Kind.Firearm: return WeaponOf(rng, WeaponType.Firearm, tier);
            case Kind.Orb: return WeaponOf(rng, WeaponType.Orb, tier);
            case Kind.Armour: return new ItemStack(Items.ArmourId(tier), 1, 0);
            case Kind.Hat:
            {
                // Hats favour the weapons the biome is known for.
                float m = Affinity(biome, Kind.Melee, tier), f = Affinity(biome, Kind.Firearm, tier), o = Affinity(biome, Kind.Orb, tier);
                double h = rng.NextDouble() * (m + f + o);
                WeaponType type = h < m ? WeaponType.Melee : h < m + f ? WeaponType.Firearm : WeaponType.Orb;
                return new ItemStack(Items.HatId(type, tier), 1, 0);
            }
            default:
                return new ItemStack(Items.ChainId(rng.Next(Items.ChainVariants.Length), tier), 1, 0);
        }
    }

    /// <summary>A weapon of a type; tiers past the best that exists give the best.</summary>
    static ItemStack WeaponOf(Random rng, WeaponType type, int tier)
    {
        tier = Math.Clamp(tier, 1, Math.Max(1, MaxWeaponTier[(int)type]));
        while (tier > 1 && !WeaponsByTypeTier.ContainsKey((int)type * 100 + tier)) tier--;
        if (!WeaponsByTypeTier.TryGetValue((int)type * 100 + tier, out List<ItemDef> list)) return RandomWeapon(rng, tier);
        return MakeWeapon(list[rng.Next(list.Count)], rng);
    }

    // ------------------------------------------------------------------ ammunition

    /// <summary>
    /// Ammunition is scarce. Low-level enemies carry light and medium rounds; heavy rounds come from strong enemies.
    /// </summary>
    static void MaybeAmmo(Random rng, List<ItemStack> into, double chance, int level)
    {
        if (rng.NextDouble() >= chance) return;
        float light = Math.Max(0.15f, 1.4f - level * 0.06f);
        float medium = 1f;
        float heavy = Math.Min(1.8f, 0.05f + level * 0.07f);
        double r = rng.NextDouble() * (light + medium + heavy);
        float more = 1f + Math.Min(1.5f, level * 0.04f);
        if (r < light) into.Add(ItemStack.Of(Items.LightAmmo, (int)(rng.Next(8, 19) * more)));
        else if (r < light + medium) into.Add(ItemStack.Of(Items.MediumAmmo, (int)(rng.Next(4, 11) * more)));
        else into.Add(ItemStack.Of(Items.HeavyAmmo, (int)(rng.Next(2, 5) * more)));
    }

    static void Maybe(Random rng, List<ItemStack> into, double chance, ushort item, int min, int max)
    {
        if (rng.NextDouble() < chance) into.Add(ItemStack.Of(item, rng.Next(min, max + 1)));
    }

    static void MaybeGear(Random rng, List<ItemStack> into, double chance, int level, int biome)
    {
        if (rng.NextDouble() < chance) into.Add(RandomGear(rng, level, biome));
    }

    /// <summary>Bags are rare drops from most enemies.</summary>
    static void MaybeBag(Random rng, List<ItemStack> into, double chance)
    {
        if (rng.NextDouble() < chance) into.Add(ItemStack.Of(Items.Bag, 1));
    }

    /// <summary>Pouch belts are rarer, and only the dangerous carry them.</summary>
    static void MaybeBelt(Random rng, List<ItemStack> into, double chance)
    {
        if (rng.NextDouble() < chance) into.Add(ItemStack.Of(Items.PouchBelt, 1));
    }

    // ------------------------------------------------------------------ tables

    /// <summary>
    /// Rolls a table for an enemy of a level from a biome. killerFaction decides boss uniques: a boss's rewards only go
    /// to other factions.
    /// </summary>
    public static List<ItemStack> Roll(byte table, Random rng, int level, int biome, int victimFaction, int killerFaction)
    {
        List<ItemStack> items = new();
        level = Math.Max(1, level);
        // Build 2: ordinary enemies drop about half as often as before (quests are to become the main source of
        // gear). Roughly: small pests 11%, night pests 16%, faction members 23%, the Hollow 19%, full-moon
        // creatures 85%; bosses and caches are unchanged.
        switch (table)
        {
            case SmallPest:
                MaybeAmmo(rng, items, 0.07, level);
                MaybeGear(rng, items, 0.02, level, biome);
                Maybe(rng, items, 0.02, Items.Log, 1, 2);
                MaybeBag(rng, items, 0.006);
                break;
            case NightPest:
                MaybeAmmo(rng, items, 0.11, level);
                MaybeGear(rng, items, 0.045, level, biome);
                MaybeBag(rng, items, 0.008);
                break;
            case MoonPest:
                MaybeGear(rng, items, 0.7, level, biome);
                MaybeGear(rng, items, 0.2, level, biome);
                MaybeAmmo(rng, items, 0.35, level);
                MaybeBag(rng, items, 0.02);
                MaybeBelt(rng, items, 0.04);
                break;
            case FactionMember:
                MaybeAmmo(rng, items, 0.1, level);
                MaybeGear(rng, items, 0.04, level, biome);
                Maybe(rng, items, 0.1, Items.Lumber, 2, 5);
                MaybeBag(rng, items, 0.008);
                break;
            case FactionBoss:
            {
                bool rival = Factions.IsPlayable(killerFaction) && killerFaction != victimFaction;
                if (rival)
                {
                    foreach (ItemDef d in Items.All)
                        if (d.UniqueFrom == victimFaction) items.Add(MakeWeapon(d, rng));
                }
                items.Add(RandomGear(rng, level, biome));
                items.Add(RandomGear(rng, level, biome));
                MaybeAmmo(rng, items, 0.8, level);
                Maybe(rng, items, 0.8, Items.Lumber, 10, 20);
                MaybeBag(rng, items, 0.25);
                MaybeBelt(rng, items, 0.35);
                break;
            }
            case Hollow:
                MaybeAmmo(rng, items, 0.14, level);
                MaybeGear(rng, items, 0.05, level, biome);
                MaybeBag(rng, items, 0.008);
                if (level >= 12) MaybeBelt(rng, items, 0.012);
                break;
            case HollowKing:
                foreach (ItemDef d in Items.All)
                    if (d.UniqueFrom == FactionId.Hollow) items.Add(MakeWeapon(d, rng));
                for (int i = 0; i < 3; i++) items.Add(RandomGear(rng, level, biome));
                items.Add(ItemStack.Of(Items.HeavyAmmo, rng.Next(10, 21)));
                MaybeBag(rng, items, 0.5);
                MaybeBelt(rng, items, 0.75);
                break;
            case Cache:
                MaybeAmmo(rng, items, 0.45, level);
                MaybeAmmo(rng, items, 0.2, level);
                Maybe(rng, items, 0.4, Items.Lumber, 3, 8);
                Maybe(rng, items, 0.25, Items.Torch, 2, 4);
                MaybeGear(rng, items, 0.4, level, biome);
                MaybeBag(rng, items, 0.04);
                if (items.Count == 0) items.Add(ItemStack.Of(Items.Log, rng.Next(2, 5)));
                break;
        }
        return items;
    }
}
