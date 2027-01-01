using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>Shared and NPC-specific rows are additive. Scripted rewards live outside this roller.</summary>
public static class Loot
{
    // Conquest grants are independent of NPC and cache drops.
    public static ItemStack RandomWeapon(Random rng, int tier)
    {
        var weapons = Items.All.Where(d => d.IsWeapon && !d.NpcOnly && !d.StarterOnly && !d.NoRandomLoot &&
            d.UniqueFrom == 0 && !d.IsTool && d.Tier <= tier).ToList();
        if (weapons.Count == 0) return default;
        int best = weapons.Max(d => d.Tier);
        weapons.RemoveAll(d => d.Tier != best);
        return MakeWeapon(weapons[rng.Next(weapons.Count)], rng);
    }

    /// <summary>Found guns hold a few rounds (an eighth to a quarter of a magazine) so they can be tried straight away.</summary>
    public static ItemStack MakeWeapon(ItemDef d, Random rng)
    {
        ushort ammo = 0;
        if (d.Weapon == WeaponType.Firearm && d.AmmoCapacity > 0)
            ammo = (ushort)rng.Next(Math.Max(1, d.AmmoCapacity / 8), Math.Max(1, d.AmmoCapacity / 4) + 1);
        return new ItemStack(d.Id, 1, ammo);
    }

    public static List<ItemStack> Roll(Random rng, LootTableDef table, LootEntry[] individual = null)
    {
        List<ItemStack> items = new();
        void RollRows(LootEntry[] rows)
        {
            if (rows == null) return;
            foreach (LootEntry row in rows)
            {
                ItemDef item = Items.Get(row.Item);
                if (item == null || item.NpcOnly || item.StarterOnly || row.Chance <= 0 || row.Min < 1 ||
                    row.Max < row.Min || row.Max > item.MaxStack) continue;
                if (row.Chance < 100 && rng.NextDouble() * 100 >= row.Chance) continue;
                items.Add(item.IsWeapon ? MakeWeapon(item, rng)
                    : ItemStack.Of(item.Id, rng.Next(row.Min, row.Max + 1)));
            }
        }
        RollRows(table?.Drops);
        RollRows(individual);
        return items;
    }
}
