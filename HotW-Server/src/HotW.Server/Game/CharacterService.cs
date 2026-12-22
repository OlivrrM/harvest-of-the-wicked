using HotW.Server.Core;
using HotW.Server.Data;
using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>
/// The five-character rotation. Every account has one roster per instance with a slot per playable faction.
/// You must play the active faction's character; when it dies the rotation moves on to the next faction
/// (skipping factions that have been wiped out). When the rotation wraps around to a dead character it
/// comes back, but greatly set back.
/// </summary>
public sealed class CharacterService
{
    readonly AccountService _accounts;
    readonly GameplayConfig _gp;

    public CharacterService(AccountService accounts, GameplayConfig gp)
    {
        _accounts = accounts;
        _gp = gp;
    }

    public static int NextAvailable(Instance inst, int faction)
    {
        for (int k = 1; k <= FactionId.PlayableCount; k++)
        {
            int f = (faction - FactionId.FirstPlayable + k) % FactionId.PlayableCount + FactionId.FirstPlayable;
            if (!inst.IsEliminated(f)) return f;
        }
        return Factions.IsPlayable(faction) ? faction : FactionId.FirstPlayable;
    }

    public static int FirstAvailable(Instance inst) => NextAvailable(inst, FactionId.LastPlayable);

    /// <summary>Gets (creating or resetting as needed) the account's roster for an instance.</summary>
    public RosterRecord GetRoster(AccountRecord a, Instance inst)
    {
        if (!a.Rosters.TryGetValue(inst.Id, out RosterRecord r))
        {
            r = new RosterRecord { ActiveFaction = FirstAvailable(inst), Generation = inst.Generation };
            a.Rosters[inst.Id] = r;
            _accounts.MarkDirty(a);
        }
        else if (r.Generation != inst.Generation)
        {
            // The instance was conquered and reborn: a fresh world means fresh characters.
            r.Characters.Clear();
            r.ActiveFaction = FirstAvailable(inst);
            r.Generation = inst.Generation;
            _accounts.MarkDirty(a);
        }
        if (!Factions.IsPlayable(r.ActiveFaction) || inst.IsEliminated(r.ActiveFaction))
        {
            r.ActiveFaction = NextAvailable(inst, Factions.IsPlayable(r.ActiveFaction) ? r.ActiveFaction : FactionId.LastPlayable);
            _accounts.MarkDirty(a);
        }
        // Characters are always named after their account (older characters had names of their own).
        foreach (CharacterRecord c in r.Characters.Values)
        {
            if (c.Name == a.Username) continue;
            c.Name = a.Username;
            _accounts.MarkDirty(a);
        }
        return r;
    }

    public RosterMsg BuildRoster(AccountRecord a, Instance inst, string text)
    {
        RosterRecord r = GetRoster(a, inst);
        RosterMsg m = new()
        {
            InstanceId = inst.Id,
            InstanceName = inst.Name,
            ActiveFaction = (byte)r.ActiveFaction,
            NeedsCreate = !r.Characters.ContainsKey(r.ActiveFaction),
            Text = text ?? DescribeRoster(r, inst)
        };
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
        {
            RosterSlot slot = m.Slots[f];
            slot.Eliminated = inst.IsEliminated(f);
            if (r.Characters.TryGetValue(f, out CharacterRecord c))
            {
                slot.Exists = true;
                slot.Name = c.Name;
                slot.Level = c.Level;
                slot.Alive = c.Alive;
            }
        }
        return m;
    }

    string DescribeRoster(RosterRecord r, Instance inst)
    {
        string faction = Factions.NameOf(r.ActiveFaction);
        if (!r.Characters.TryGetValue(r.ActiveFaction, out CharacterRecord c))
            return $"Your rotation has reached {faction}. Create a character to continue.";
        if (!c.Alive)
            return $"The rotation has come back around to {c.Name}. They will return, but greatly set back.";
        return $"{c.Name} of {faction} is ready.";
    }

    public InstanceSummary BuildSummary(AccountRecord a, Instance inst)
    {
        InstanceSummary s = new()
        {
            Id = inst.Id,
            Name = inst.Name,
            Description = inst.Config.Description,
            Status = inst.StatusText,
            PlayersOnline = inst.Players.Count,
            AliveMask = inst.AliveMask,
            Day = inst.Day,
            ActiveName = ""
        };
        if (a.Rosters.TryGetValue(inst.Id, out RosterRecord r) && r.Generation == inst.Generation)
        {
            s.ActiveFaction = (byte)r.ActiveFaction;
            if (r.Characters.TryGetValue(r.ActiveFaction, out CharacterRecord c))
            {
                s.HasCharacter = c.Alive && !inst.IsEliminated(c.Faction);
                s.ActiveName = c.Name;
                s.ActiveLevel = c.Level;
            }
        }
        else
        {
            s.ActiveFaction = (byte)FirstAvailable(inst);
        }
        return s;
    }

    /// <summary>Creates the active faction's character. Characters carry the account's username as their name.</summary>
    public string CreateCharacter(AccountRecord a, Instance inst)
    {
        RosterRecord r = GetRoster(a, inst);
        if (inst.IsEliminated(r.ActiveFaction)) return "That faction has been wiped out in this realm.";
        if (r.Characters.ContainsKey(r.ActiveFaction)) return "You already have a character for this faction.";
        CharacterRecord c = new()
        {
            Name = a.Username,
            Faction = r.ActiveFaction,
            Level = 1,
            CreatedUtc = DateTime.UtcNow
        };
        GiveStarterKit(c);
        r.Characters[r.ActiveFaction] = c;
        _accounts.MarkDirty(a);
        Log.Info($"{a.Username} created a {Factions.NameOf(c.Faction)} character in {inst.Name}");
        return null;
    }

    /// <summary>
    /// Returns the character the account must play next in this instance, or null when one has to be created.
    /// A dead character whose turn has come round again is revived here with its setback.
    /// </summary>
    public CharacterRecord PrepareActive(AccountRecord a, Instance inst, out string notice)
    {
        notice = null;
        RosterRecord r = GetRoster(a, inst);
        if (!r.Characters.TryGetValue(r.ActiveFaction, out CharacterRecord c)) return null;
        if (!c.Alive)
        {
            int before = c.Level;
            Revive(c);
            _accounts.MarkDirty(a);
            notice = $"{c.Name} returns, but greatly set back: level {before} -> {c.Level}.";
        }
        return c;
    }

    void Revive(CharacterRecord c)
    {
        int lose = (int)Math.Ceiling(c.Level * Math.Clamp(_gp.DeathLevelLossFraction, 0f, 1f));
        c.Level = Math.Max(1, c.Level - lose);
        c.Xp = 0;
        for (int i = 0; i < c.ProfPoints.Length; i++)
        {
            c.ProfPoints[i] /= 2;
            c.ProfXp[i] = 0;
        }
        c.LifebloodBonus /= 2;
        c.Alive = true;
        c.Revivals++;
        c.WakeInMedic = true;
        c.HasPosition = false;
        c.Hp = 0;
        // Someone who lost everything starts over with the faction's starter kit.
        bool empty = c.Weapon == null;
        if (c.Inventory != null) foreach (ItemRecord it in c.Inventory) if (it != null) empty = false;
        if (c.Slots != null) foreach (ItemRecord it in c.Slots) if (it != null) empty = false;
        if (empty) GiveStarterKit(c);
        c.CivState = CivilianState.Civilian;
        c.DisarmRemaining = 0;
    }

    /// <summary>Marks the character dead and moves the rotation on. Returns the next faction to play.</summary>
    public int OnDeath(AccountRecord a, Instance inst, CharacterRecord c)
    {
        RosterRecord r = GetRoster(a, inst);
        c.Alive = false;
        c.Deaths++;
        c.HasPosition = false;
        r.ActiveFaction = NextAvailable(inst, c.Faction);
        _accounts.MarkDirty(a);
        return r.ActiveFaction;
    }

    /// <summary>Called when the active faction has been wiped out: the rotation skips it.</summary>
    public void SkipEliminated(AccountRecord a, Instance inst) => GetRoster(a, inst);

    public string Transfer(AccountRecord a, Instance from, Instance to)
    {
        if (from == to) return "Pick a different realm.";
        if (to.ResetPending) return $"{to.Name} is about to be reborn.";
        RosterRecord rf = GetRoster(a, from);
        if (!rf.Characters.TryGetValue(rf.ActiveFaction, out CharacterRecord c) || !c.Alive)
            return $"You have no living character to bring from {from.Name}.";
        if (to.IsEliminated(c.Faction))
            return $"{Factions.NameOf(c.Faction)} have been wiped out in {to.Name}.";
        RosterRecord rt = GetRoster(a, to);
        if (rt.Characters.TryGetValue(c.Faction, out CharacterRecord existing))
            return $"You already have a {Factions.NameOf(c.Faction)} character in {to.Name} ({existing.Name}).";
        rf.Characters.Remove(c.Faction);
        rt.Characters[c.Faction] = c;
        rt.ActiveFaction = c.Faction;
        c.HasPosition = false;
        _accounts.MarkDirty(a);
        Log.Info($"{a.Username} took {c.Name} from {from.Name} to {to.Name}");
        return null;
    }

    /// <summary>
    /// Every character starts with one bag (four slots) and a faction kit, already equipped:
    ///   The Wicked: tier 1 melee weapon and tier 1 armour.
    ///   Ashborn: tier 1 orb and tier 1 orb hat.
    ///   Frostbound, Mirefolk, Dunewalkers: placeholders until their kits are decided.
    /// </summary>
    public static void GiveStarterKit(CharacterRecord c)
    {
        c.Weapon = null;
        c.Inventory = null;
        c.Slots = new ItemRecord[InventoryLayout.Total];
        c.Slots[InventoryLayout.Bag1] = new ItemRecord { Id = Items.Bag, Count = 1 };
        ItemRecord revolver = new() { Id = Items.OldRevolver, Count = 1, Ammo = (ushort)Items.Get(Items.OldRevolver).AmmoCapacity };
        switch (c.Faction)
        {
            case FactionId.Wicked:
                c.Slots[InventoryLayout.Weapon] = new ItemRecord { Id = Items.RustedBlade, Count = 1 };
                c.Slots[InventoryLayout.Armour] = new ItemRecord { Id = Items.ArmourId(1), Count = 1 };
                break;
            case FactionId.Ashborn:
                c.Slots[InventoryLayout.Weapon] = new ItemRecord { Id = Items.CrackedOrb, Count = 1 };
                c.Slots[InventoryLayout.Hat] = new ItemRecord { Id = Items.HatId(WeaponType.Orb, 1), Count = 1 };
                break;
            case FactionId.Frostbound:
                c.Slots[InventoryLayout.Weapon] = revolver;
                c.Slots[InventoryLayout.Hat] = new ItemRecord { Id = Items.HatId(WeaponType.Firearm, 1), Count = 1 };
                break;
            case FactionId.Mirefolk:
                c.Slots[InventoryLayout.Weapon] = new ItemRecord { Id = Items.CrackedOrb, Count = 1 };
                c.Slots[InventoryLayout.Armour] = new ItemRecord { Id = Items.ArmourId(1), Count = 1 };
                break;
            default:
                c.Slots[InventoryLayout.Weapon] = revolver;
                c.Slots[InventoryLayout.Armour] = new ItemRecord { Id = Items.ArmourId(1), Count = 1 };
                break;
        }
        c.CivState = CivilianState.Civilian;
    }
}
