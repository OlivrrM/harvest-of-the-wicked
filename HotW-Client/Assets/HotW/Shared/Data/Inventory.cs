namespace HotW.Shared
{
    /// <summary>
    /// Slot numbers of a character's inventory, as used by the protocol and the saved character:
    ///   0-3   equipment: weapon, armour, ability, chain (equipped items are always active)
    ///   4-7   containers: bag 1, bag 2, pouch belt 1, pouch belt 2
    ///   8-23  item slots, four per container: 8-11 belong to bag 1, 12-15 to bag 2, 16-19 to belt 1, 20-23 to belt 2
    /// Item slots only exist while their container is equipped. Characters have one permanent bag (4 slots), so
    /// two bags and two pouch belts give the maximum of 16.
    /// </summary>
    public static class InventoryLayout
    {
        public const byte Weapon = 0, Armour = 1, Ability = 2, Chain = 3;
        public const int EquipCount = 4;
        public const byte Bag1 = 4, Bag2 = 5, Belt1 = 6, Belt2 = 7;
        public const int ContainerCount = 4;
        public const byte FirstItem = 8;
        public const int SlotsPerContainer = 4;
        public const int ItemSlotCount = ContainerCount * SlotsPerContainer;
        public const int Total = FirstItem + ItemSlotCount;
        /// <summary>InventoryMove destination that drops the item on the ground.</summary>
        public const byte Burn = 253;
        public const byte Drop = 255;
        public const byte Reload = 254;

        public static bool IsEquip(int slot) { return slot >= 0 && slot < EquipCount; }
        public static bool IsContainerSlot(int slot) { return slot >= Bag1 && slot <= Belt2; }
        public static bool IsBeltSlot(int slot) { return slot == Belt1 || slot == Belt2; }
        public static bool IsItemSlot(int slot) { return slot >= FirstItem && slot < Total; }
        public static bool IsValid(int slot) { return slot >= 0 && slot < Total; }

        /// <summary>The container slot whose container holds an item slot.</summary>
        public static int ContainerOf(int itemSlot) { return Bag1 + (itemSlot - FirstItem) / SlotsPerContainer; }

        /// <summary>The first item slot belonging to a container slot.</summary>
        public static int FirstItemOf(int containerSlot) { return FirstItem + (containerSlot - Bag1) * SlotsPerContainer; }

        /// <summary>An item slot can hold items only while its container is equipped.</summary>
        public static bool ItemSlotOpen(ItemStack[] slots, int itemSlot)
        {
            if (!IsItemSlot(itemSlot) || slots == null || slots.Length < Total) return false;
            return !slots[ContainerOf(itemSlot)].IsEmpty;
        }

        public static int OpenItemSlots(ItemStack[] slots)
        {
            int n = 0;
            for (int s = FirstItem; s < Total; s++) if (ItemSlotOpen(slots, s)) n++;
            return n;
        }

        /// <summary>True when every item slot of a container slot is empty (so the container can be taken off).</summary>
        public static bool ContainerEmpty(ItemStack[] slots, int containerSlot)
        {
            int first = FirstItemOf(containerSlot);
            for (int s = first; s < first + SlotsPerContainer; s++) if (!slots[s].IsEmpty) return false;
            return true;
        }

        /// <summary>The n-th open item slot in display order (number keys use this), or -1.</summary>
        public static int NthOpenItemSlot(ItemStack[] slots, int n)
        {
            for (int s = FirstItem; s < Total; s++)
            {
                if (!ItemSlotOpen(slots, s)) continue;
                if (n == 0) return s;
                n--;
            }
            return -1;
        }

        /// <summary>The equipment slot an item is worn in, or -1 (containers: see Accepts).</summary>
        public static int EquipSlotFor(ItemDef d)
        {
            if (d == null) return -1;
            switch (d.Category)
            {
                case ItemCategory.Weapon: return Weapon;
                case ItemCategory.Armour: return Armour;
                case ItemCategory.Ability: return Ability;
                case ItemCategory.Chain: return Chain;
                default: return -1;
            }
        }

        /// <summary>Whether a slot may hold an item at all (equipment and container slots only take their own kind).</summary>
        public static bool Accepts(int slot, ItemDef d)
        {
            if (d == null) return false;
            switch (slot)
            {
                case Weapon: return d.IsWeapon;
                case Armour: return d.Category == ItemCategory.Armour;
                case Ability: return d.Category == ItemCategory.Ability;
                case Chain: return d.Category == ItemCategory.Chain;
                case Bag1:
                case Bag2: return d.IsContainer && !d.IsBelt;
                case Belt1:
                case Belt2: return d.IsContainer && d.IsBelt;
                default: return IsItemSlot(slot);
            }
        }

        public static string SlotName(int slot)
        {
            switch (slot)
            {
                case Weapon: return "Weapon";
                case Armour: return "Armour";
                case Ability: return "Ability";
                case Chain: return "Chain";
                case Bag1:
                case Bag2: return "Bag";
                case Belt1:
                case Belt2: return "Belt";
                default: return "";
            }
        }
    }
}
