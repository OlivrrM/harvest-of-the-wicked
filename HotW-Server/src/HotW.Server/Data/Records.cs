using HotW.Shared;

namespace HotW.Server.Data;

/// <summary>One account. Accounts are per server (self-hosted servers keep their own accounts, like private WoW servers).</summary>
public sealed class AccountRecord
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Salt { get; set; } = "";
    public int Iterations { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime LastLoginUtc { get; set; }
    public bool IsAdmin { get; set; }
    public bool Banned { get; set; }
    // One ledger for all characters and realms on this server.
    public BankRecord Bank { get; set; } = new();
    /// <summary>The five-character rotation for each instance, keyed by instance id.</summary>
    public Dictionary<int, RosterRecord> Rosters { get; set; } = new();
    /// <summary>Conquest rewards waiting for a free inventory slot (delivered to whichever character is played next).</summary>
    public List<ItemRecord> PendingRewards { get; set; } = new();
    /// <summary>How many instances this account's faction has conquered.</summary>
    public int Victories { get; set; }
}

public sealed class BankRecord
{
    public List<ItemRecord> Slots { get; set; } = new();
    // Prices can grow past any fixed integer. JSON stores the partial payment as decimal text.
    public long CashCents { get; set; }
    public string Paid { get; set; } = "0";
}

public sealed class RosterRecord
{
    /// <summary>The faction whose character must be played next (1..5).</summary>
    public int ActiveFaction { get; set; } = FactionId.FirstPlayable;
    /// <summary>Characters keyed by faction id.</summary>
    public Dictionary<int, CharacterRecord> Characters { get; set; } = new();
    /// <summary>Instance generation this roster last saw; a change means the instance was reset.</summary>
    public int Generation { get; set; }
}

public sealed class CharacterRecord
{
    public string Name { get; set; } = "";
    public int Faction { get; set; }
    public int Level { get; set; } = 1;
    public long Xp { get; set; }
    public int FuelRemainder { get; set; } // Hundredths of one character XP.
    public bool Alive { get; set; } = true;
    /// <summary>Proficiency points earned by using each weapon type, indexed by (int)WeaponType.</summary>
    public int Forestry { get; set; }
    public int ForestryXp { get; set; }
    public int[] ProfPoints { get; set; } = new int[4];
    public int[] ProfXp { get; set; } = new int[4];
    public int LifebloodBonus { get; set; }
    /// <summary>Every inventory slot, indexed as described by InventoryLayout (equipment, containers, items).</summary>
    public ItemRecord[] Slots { get; set; }
    /// <summary>Excess from pre-157 cash stacks, restored as pockets become available.</summary>
    public int PendingDollars { get; set; }
    public ushort ConsoleCartridge { get; set; }
    /// <summary>Build 0 layout (weapon + four slots). Moved into Slots the next time the character is played.</summary>
    public ItemRecord Weapon { get; set; }
    public ItemRecord[] Inventory { get; set; }
    /// <summary>World (WorldGenerator signature) the saved position belongs to; positions from another world are ignored.</summary>
    public int WorldVersion { get; set; }
    public bool HasPosition { get; set; }
    public float X { get; set; }
    public float Z { get; set; }
    public int Hp { get; set; }
    public int CivState { get; set; } = CivilianState.Civilian;
    public float DisarmRemaining { get; set; }
    public int Deaths { get; set; }
    public int Kills { get; set; }
    public int Revivals { get; set; }
    /// <summary>Set when a dead character is revived: it wakes up beside a bed in its faction's medic building.</summary>
    public bool WakeInMedic { get; set; }
    public DateTime CreatedUtc { get; set; }
    public bool BoughtAxe { get; set; }
    public byte JawCollection { get; set; } // 0 available, 1 collecting, 2 complete
    public DateTime QuartermasterAmmoUtc { get; set; }
}

public sealed class ItemRecord
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double PawnReady { get; set; }
    public ushort Id { get; set; }
    public ushort Count { get; set; }
    public ushort Ammo { get; set; }

    public static ItemRecord From(ItemStack s) => s.IsEmpty ? null : new ItemRecord { Id = s.Id, Count = s.Count, Ammo = s.Ammo };
    public ItemStack ToStack()
    {
        ushort id = Items.SavedItemId(Id);
        return Items.Get(id) == null ? new ItemStack() : new ItemStack(id, Count, Ammo);
    }
}

/// <summary>Persistent state of an instance: the seed plus every tile that differs from the generated world.</summary>
public sealed class InstanceState
{
    public uint Seed { get; set; }
    public int Generation { get; set; }
    public double Time { get; set; }
    public Dictionary<int,List<ItemRecord>> PawnStock { get; set; } = new();
    public List<int[]> Tiles { get; set; } = new();
    public List<double[]> Regrow { get; set; } = new();
    public List<FactionStateRecord> Factions { get; set; } = new();
    public short[] Reputation { get; set; }
    public List<int[]> Buildings { get; set; } = new();
    public List<HistoryEntry> History { get; set; } = new();
    /// <summary>World generator version that produced the saved tiles. When the generator changes, saved tile edits are discarded.</summary>
    public int GeneratorVersion { get; set; }
}

public sealed class FactionStateRecord
{
    public int Faction { get; set; }
    public bool Eliminated { get; set; }
    public int Population { get; set; }
}

public sealed class HistoryEntry
{
    public DateTime Utc { get; set; }
    public int Generation { get; set; }
    public string Text { get; set; } = "";
}
