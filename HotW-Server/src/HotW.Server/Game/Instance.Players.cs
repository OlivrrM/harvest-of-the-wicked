using HotW.Server.Data;
using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    // ------------------------------------------------------------------ joining and leaving

    public PlayerEntity AddPlayer(Session s, CharacterRecord c, RosterRecord roster)
    {
        PlayerEntity p = new()
        {
            Session = s,
            Character = c,
            PendingDollars = c.PendingDollars,
            Roster = roster,
            TypeId = EntityTypes.Player,
            Def = EntityTypes.Get(EntityTypes.Player),
            Kind = EntityKind.Player,
            Faction = c.Faction,
            Name = c.Name,
            Level = Math.Clamp(c.Level, 1, Balance.MaxLevel),
            Radius = Balance.PlayerRadius
        };
        c.Level = p.Level;
        List<ItemStack> loose = LoadInventory(p, c);
        RecalcStats(p);

        p.CivState = (byte)Math.Clamp(c.CivState, 0, 2);
        p.CivTimer = c.DisarmRemaining;
        // Build 0 called anyone holding a weapon "armed". Now only hurting people costs civilian status.
        if (p.CivState == CivilianState.Armed)
        {
            p.CivState = CivilianState.Disarming;
            p.CivTimer = _gp.CivilianDelaySeconds;
        }
        if (p.CivState == CivilianState.Disarming && p.CivTimer <= 0f) p.CivState = CivilianState.Civilian;
        p.Hp = c.Hp > 0 ? Math.Min(c.Hp, p.MaxHp) : p.MaxHp;
        p.Sim.Mana = Balance.ResourceMax(p.Stats[StatId.Invocation]);
        p.Sim.Finesse = Balance.ResourceMax(p.Stats[StatId.Finesse]);
        p.LookArmour = p.ArmourId;
        p.LookWeapon = p.WeaponStack.Id;

        float x = Layout.PlayerSpawnX[c.Faction], z = Layout.PlayerSpawnZ[c.Faction];
        bool wokeInMedic = false;
        if (c.HasPosition && (c.WorldVersion == State.GeneratorVersion ||
            (c.X < Layout.MainWidth && WorldGenerator.SameOutdoors(c.WorldVersion, State.GeneratorVersion))) && ValidPosition(c.X, c.Z, p.Radius, p.Faction))
        {
            x = c.X;
            z = c.Z;
        }
        else if (c.WakeInMedic && MedicWakeSpot(c.Faction, p.Radius, out float wx, out float wz))
        {
            // Back from the dead: wake up beside a bed in the faction's medic building.
            x = wx;
            z = wz;
            wokeInMedic = true;
        }
        c.WakeInMedic = false;
        p.Sim.X = x;
        p.Sim.Z = z;
        p.Sim.Facing = -MathF.PI / 2f;
        p.Space = SpaceAt(x, z);
        foreach (ItemStack st in loose)
        {
            if (st.Id == Items.Dollars) p.PendingDollars += st.Count;
            else AddStack(p, st);
        }
        UpdatePlayerContext(p);
        AddEntity(p);

        s.Send(new WorldInitMsg
        {
            InstanceId = Id,
            InstanceName = Name,
            Width = Map.Width,
            Height = Map.Height,
            MainWidth = Layout.MainWidth, Grid=_power,
            MyEntityId = p.Id,
            MyFaction = (byte)p.Faction,
            ServerTime = Time,
            DayLength = Clock.DayLength,
            NightLength = Clock.NightLength,
            MoonSeed = Clock.Seed,
            FullMoonChance = Clock.FullMoonChance,
            AliveMask = AliveMask,
            Buildings = Layout.Buildings,
            Zones = Layout.Zones
        });
        s.Send(new ReputationMsg { Table = Rep });
        s.Send(BuildFactionState());
        SendStats(p);
        SendInventory(p);
        if (p.PendingDollars > 0)
            s.Notice($"${p.PendingDollars} from old stacks will return as you make room in your bags.", NoticeKind.Warning);
        SendPlayerState(p);
        BroadcastChat(ChatChannel.System, "", 0, $"{p.Name} of {Factions.NameOf(p.Faction)} entered the realm.");
        if (wokeInMedic)
            s.Notice("You wake up in the medic's house, aching but alive.");
        if (p.CivState == CivilianState.Civilian)
            s.Notice("You are a civilian: most faction guards leave you alone. Hurting another faction's people ends that for five minutes.");
        return p;
    }

    /// <summary>
    /// A free point beside a bed in the faction's medic building. False when the faction has none or it lies in
    /// ruins (the character then appears in the plaza as before).
    /// </summary>
    bool MedicWakeSpot(int faction, float radius, out float x, out float z)
    {
        x = z = 0f;
        BuildingInfo b = Layout.MedicOf(faction);
        if (b == null || b.Destroyed || !Layout.WakeSpots.TryGetValue(b.Id, out List<(float X, float Z)> spots) || spots.Count == 0)
            return false;
        int start = _rng.Next(spots.Count);
        int fallback = -1;
        for (int i = 0; i < spots.Count; i++)
        {
            (float sx, float sz) = spots[(start + i) % spots.Count];
            if (!ValidPosition(sx, sz, radius, faction)) continue;
            if (fallback < 0) fallback = (start + i) % spots.Count;
            // Prefer a bed nobody is standing at.
            QueryNear(sx, sz, 0.8f, _query);
            bool taken = false;
            foreach (ServerEntity e in _query)
                if (e.Alive && e.Space == b.Id) { taken = true; break; }
            if (taken) continue;
            x = sx;
            z = sz;
            return true;
        }
        if (fallback < 0) return false;
        (x, z) = spots[fallback];
        return true;
    }

    /// <summary>
    /// Fills the entity's slots from the saved character. Build 0 characters (a weapon slot and four bag slots) are
    /// moved into the new layout with a starter bag. Returns items that had no valid place.
    /// </summary>
    static List<ItemStack> LoadInventory(PlayerEntity p, CharacterRecord c)
    {
        List<ItemStack> loose = new();
        for (int i = 0; i < p.Inv.Length; i++) p.Inv[i] = new ItemStack();
        if (c.Slots != null)
        {
            for (int i = 0; i < c.Slots.Length; i++)
            {
                if (c.Slots[i] == null) continue;
                ItemStack st = c.Slots[i].ToStack();
                if (st.IsEmpty) continue;
                if (i < p.Inv.Length) p.Inv[i] = st;
                else loose.Add(st);
            }
        }
        else
        {
            if (c.Weapon != null) p.Inv[InventoryLayout.Weapon] = c.Weapon.ToStack();
            p.Inv[InventoryLayout.Bag1] = new ItemStack(Items.Bag, 1, 0);
            if (c.Inventory != null)
            {
                for (int i = 0; i < c.Inventory.Length; i++)
                {
                    if (c.Inventory[i] == null) continue;
                    ItemStack st = c.Inventory[i].ToStack();
                    if (st.IsEmpty) continue;
                    if (i < InventoryLayout.SlotsPerContainer) p.Inv[InventoryLayout.FirstItem + i] = st;
                    else loose.Add(st);
                }
            }
        }
        // Repair old saves where the default bag could be taken off.
        if (p.Inv[InventoryLayout.Bag1].Id != Items.Bag)
        {
            // A legacy character may have equipped a different bag here. Keep it accessible.
            if (!p.Inv[InventoryLayout.Bag1].IsEmpty) loose.Add(p.Inv[InventoryLayout.Bag1]);
            p.Inv[InventoryLayout.Bag1] = ItemStack.Of(Items.Bag, 1);
        }
        c.Weapon = null;
        c.Inventory = null;
        // Anything in a slot that cannot hold it goes back into the bags (containers come first, so their
        // item slots are checked against the containers that stay).
        for (int i = 0; i < p.Inv.Length; i++)
        {
            ItemStack st = p.Inv[i];
            if (st.IsEmpty) continue;
            // Keep the original pocket. Repack the excess after validating every container.
            if (st.Id == Items.Dollars && st.Count > st.Def.MaxStack)
            {
                p.PendingDollars += st.Count - st.Def.MaxStack;
                st.Count = (ushort)st.Def.MaxStack;
                p.Inv[i] = st;
            }
            // Convert the old oversized magazines into real reserve stacks once.
            if (st.Def?.Weapon == WeaponType.Firearm && st.Ammo > st.Def.AmmoCapacity)
            {
                loose.Add(ItemStack.Of(Items.AmmoItemFor(st.Def.Ammo), st.Ammo - st.Def.AmmoCapacity));
                st.Ammo = (ushort)st.Def.AmmoCapacity;
                p.Inv[i] = st;
            }
            bool fits = InventoryLayout.IsItemSlot(i) ? InventoryLayout.ItemSlotOpen(p.Inv, i) : InventoryLayout.Accepts(i, st.Def);
            if (fits) continue;
            p.Inv[i] = new ItemStack();
            loose.Add(st);
        }
        return loose;
    }

    bool ValidPosition(float x, float z, float r, int faction)
    {
        if (!Map.InBounds((int)x, (int)z)) return false;
        if (Collision.Overlaps(Map, x, z, r, faction)) return false;
        int space = SpaceAt(x, z);
        if (space >= 0)
        {
            BuildingInfo b = Layout.BuildingById(space);
            if (b == null || b.Destroyed) return false;
        }
        else if (x >= Layout.MainWidth)
        {
            return false;
        }
        return true;
    }

    /// <summary>Copies the live entity back into its saved character record.</summary>
    public void StoreCharacter(PlayerEntity p)
    {
        CharacterRecord c = p.Character;
        c.Level = p.Level;
        c.PendingDollars = p.PendingDollars;
        c.Slots = new ItemRecord[InventoryLayout.Total];
        for (int i = 0; i < p.Inv.Length; i++) c.Slots[i] = ItemRecord.From(p.Inv[i]);
        c.Weapon = null;
        c.Inventory = null;
        c.CivState = p.CivState;
        c.DisarmRemaining = p.CivTimer;
        if (p.Alive)
        {
            c.HasPosition = true;
            c.WorldVersion = State.GeneratorVersion;
            c.X = p.X;
            c.Z = p.Z;
            c.Hp = p.Hp;
        }
        Server.Accounts.MarkDirty(p.Session.Account);
    }

    public void RemovePlayer(PlayerEntity p)
    {
        if (p.Removed) return;
        if (p.Alive) StoreCharacter(p);
        CloseDialog(p);
        RemoveEntity(p, DespawnReason.Removed);
        if (p.Alive) BroadcastChat(ChatChannel.System, "", 0, $"{p.Name} left the realm.");
    }

    // ------------------------------------------------------------------ input

    public void QueueInput(PlayerEntity p, PlayerInput input)
    {
        if (!p.Alive) return;
        if (input.Seq <= p.LastInputSeq && p.LastInputSeq != 0) return;
        if (p.Inputs.Count >= 90)
        {
            p.Inputs.Clear();
        }
        p.Inputs.Enqueue(input);
    }

    void TickPlayers(float dt)
    {
        _iter.Clear();
        _iter.AddRange(Players);
        foreach (ServerEntity e in _iter)
        {
            PlayerEntity p = (PlayerEntity)e;
            if (p.Removed || !p.Alive) continue;
            // One input per tick keeps the simulation in lockstep with the client's prediction. A client
            // that fell behind (lag spike) is allowed to catch up a little faster.
            if (p.Inputs.Count == 0) CheckWire(p, p.X, p.Z);
            int budget = p.Inputs.Count > 6 ? 2 : 1;
            for (int i = 0; i < budget && p.Inputs.Count > 0 && p.Alive && !p.Removed; i++)
            {
                float x=p.X, z=p.Z;
                int space=p.Space;
                StepPlayer(p, p.Inputs.Dequeue(), dt);
                if (p.Space==space) CheckWire(p,x,z);
            }
        }
    }

    /// <summary>The equipped weapon if the player has the stat to use it, otherwise null (they fight unarmed).</summary>
    public ItemDef UsableWeapon(PlayerEntity p)
    {
        ItemDef w = p.Equipped(InventoryLayout.Weapon);
        return w != null && CanWield(p, w) ? w : null;
    }

    void UpdatePlayerContext(PlayerEntity p)
    {
        p.Ctx.Map = Map;
        p.Ctx.Faction = p.Faction;
        p.Ctx.Radius = p.Radius;
        ItemDef w = UsableWeapon(p);
        p.Ctx.Weapon = w;
        p.Ctx.HasAmmo = w == null || w.Weapon != WeaponType.Firearm || w.Ammo == AmmoType.None || p.WeaponStack.Ammo > 0;
        p.Ctx.CanAttack = true;
        p.Ctx.UsesResources = true;
        p.Ctx.ManaMax = Balance.ResourceMax(p.Stats[StatId.Invocation]);
        p.Ctx.FinesseMax = Balance.ResourceMax(p.Stats[StatId.Finesse]);
        p.Ctx.Precision = p.Stats[StatId.Precision];
        p.Ctx.Haste = p.Stats[StatId.Haste];
        p.Ctx.Quickness = p.Stats[StatId.Quickness];
        p.Ctx.Seed = p.Id;
        p.Ctx.MoveSpeed = PlayerMoveSpeed(p) * (p.SlowTimer > 0f ? Balance.ProjectileSpeedFactor(p.Ctx.Quickness) : 1f);
    }

    /// <summary>Walking speed from Quickness, before temporary slows.</summary>
    public float PlayerMoveSpeed(PlayerEntity p) =>
        Balance.MoveSpeedFor(p.Stats[StatId.Quickness]);

    void StepPlayer(PlayerEntity p, PlayerInput input, float dt)
    {
        p.LastInputSeq = input.Seq;
        UpdatePlayerContext(p);
        float ox = p.X, oz = p.Z;
        p.Events.Clear();
        PlayerSim.Step(ref p.Sim, input, p.Ctx, dt, p.Events);
        MeleeSwing oldSwing = p.Swing;
        HandleSimEvents(p, ox, oz);
        if (p.Swing != null && p.Swing != oldSwing && p.Swing.Weapon.IsTool)
        {
            p.Swing.PointerRange = input.AimDistance / 64f;
            p.Swing.Trunk = MeleeSim.TreeTarget(Map,p.X,p.Z,p.Swing.Aim,p.Swing.Range);
        }
        if (p.Removed || !p.Alive) return;
        _grid.Update(p);
        CheckTriggers(p);
    }

    /// <summary>Walking into a building's door takes you inside; walking onto the exit takes you back out.</summary>
    void CheckTriggers(PlayerEntity p)
    {
        int x0 = (int)MathF.Floor(p.X - p.Radius), x1 = (int)MathF.Floor(p.X + p.Radius);
        int z0 = (int)MathF.Floor(p.Z - p.Radius), z1 = (int)MathF.Floor(p.Z + p.Radius);
        for (int z = z0; z <= z1; z++)
        {
            for (int x = x0; x <= x1; x++)
            {
                byte b = Map.BlockAt(x, z);
                if (b != BlockType.BuildingDoor && b != BlockType.InteriorExit) continue;
                if (!Collision.TouchesTile(p.X, p.Z, p.Radius, x, z)) continue;
                if (b == BlockType.BuildingDoor)
                {
                    if (Layout.TileToBuilding.TryGetValue(Map.Index(x, z), out BuildingInfo bi) && !bi.Destroyed)
                    {
                        Teleport(p, bi.SpawnX + 0.5f, bi.SpawnZ + 0.5f);
                        if (bi.OnFire) p.Session.Notice("The building is on fire!", NoticeKind.Warning);
                        return;
                    }
                }
                else
                {
                    BuildingInfo bi = Layout.InteriorAt(x, z);
                    if (bi != null)
                    {
                        Teleport(p, bi.OutX + 0.5f, bi.OutZ + 0.5f);
                        return;
                    }
                }
            }
        }
    }

    // ------------------------------------------------------------------ status effects

    void TickStatus(float dt)
    {
        foreach (PlayerEntity p in Players)
        {
            if (!p.Alive) continue;
            if (p.Sim.ReloadLeft > 0) TickReload(p, dt);
            if (p.SlowTimer > 0f) p.SlowTimer = MathF.Max(0f, p.SlowTimer - dt);
            if (p.CivState != CivilianState.Civilian)
            {
                p.CivTimer -= dt;
                if (p.CivTimer <= 0f)
                {
                    p.CivTimer = 0f;
                    p.CivState = CivilianState.Civilian;
                    p.StatsDirty = true;
                    p.Session.Notice("You have kept the peace: you are a civilian again.");
                }
            }
            if (p.Hp < p.MaxHp && Time - Math.Max(p.LastDamagedAt, p.LastAttackAt) >= Balance.CombatRegenDelay)
            {
                double rate = Balance.HealthRegen(p.Stats[StatId.Revitalization]);
                p.RegenAccumulator += rate * dt;
                if (p.RegenAccumulator >= 1)
                {
                    int add = (int)p.RegenAccumulator;
                    p.RegenAccumulator -= add;
                    p.Hp = Math.Min(p.MaxHp, p.Hp + add);
                }
            }
            else
            {
                p.RegenAccumulator = 0;
            }
        }
        foreach (NpcEntity n in _npcs)
        {
            if (n.SlowTimer > 0f) n.SlowTimer = MathF.Max(0f, n.SlowTimer - dt);
            if (n.Hp >= n.MaxHp || !n.Alive)
            {
                n.RegenCarry = 0f;
                continue;
            }
            // Heading home after being kited: heals fast, so a fight abandoned is a fight lost.
            float fraction = n.State == AiState.Return ? Balance.NpcReturnRegenFraction
                : n.TargetId == 0 && Time - n.LastDamagedAt > 6 ? 0.04f : 0f;
            if (fraction <= 0f) continue;
            n.RegenCarry += n.MaxHp * fraction * dt;
            if (n.RegenCarry >= 1f)
            {
                int add = (int)n.RegenCarry;
                n.RegenCarry -= add;
                n.Hp = Math.Min(n.MaxHp, n.Hp + add);
            }
        }
    }

    /// <summary>Hurting a member of a playable faction costs civilian status until five quiet minutes pass.</summary>
    void OnHostileAct(PlayerEntity p)
    {
        bool wasCivilian = p.IsCivilian;
        bool fresh = p.CivTimer < _gp.CivilianDelaySeconds - 1f;
        p.CivState = CivilianState.Disarming;
        p.CivTimer = _gp.CivilianDelaySeconds;
        if (wasCivilian || fresh) p.StatsDirty = true;
        if (wasCivilian)
        {
            int secs = (int)_gp.CivilianDelaySeconds;
            p.Session.Notice($"You drew blood: you are no longer a civilian. Keep the peace for {secs / 60}:{secs % 60:00} to become one again.", NoticeKind.Warning);
        }
    }

    // ------------------------------------------------------------------ progression

    public bool CanWield(PlayerEntity p, ItemDef d) =>
        d != null && d.IsWeapon && !d.NpcOnly && CharacterMath.CanWield(d, p.StatFor(d.Weapon), p.Character.Forestry);

    /// <summary>Recomputes stats from level, proficiency and equipment, and the hit points and resources that follow from them.</summary>
    public void RecalcStats(PlayerEntity p)
    {
        CharacterRecord c = p.Character;
        CharacterMath.BaseStats(p.Level, c.ProfPoints, c.LifebloodBonus, p.BaseStats);
        Array.Clear(p.GearStats);
        for (int slot = 0; slot < InventoryLayout.EquipCount; slot++)
        {
            ItemDef d = p.Equipped(slot);
            if (d != null && d.Stats != null) d.Stats.AddTo(p.GearStats);
        }
        for (int i = 0; i < StatId.Count; i++) p.Stats[i] = p.BaseStats[i] + p.GearStats[i];
        p.MaxHp = Balance.MaxHpFor(p.Stats[StatId.Lifeblood]);
        if (p.Hp > p.MaxHp) p.Hp = p.MaxHp;
        p.Sim.Mana = MathF.Min(p.Sim.Mana, Balance.ResourceMax(p.Stats[StatId.Invocation]));
        p.Sim.Finesse = MathF.Min(p.Sim.Finesse, Balance.ResourceMax(p.Stats[StatId.Finesse]));
        p.StatsDirty = true;
    }

    void GainProficiency(PlayerEntity p, WeaponType t, int amount)
    {
        int stat = StatId.ForWeapon(t);
        if (stat < 0 || amount <= 0) return;
        int i = (int)t;
        CharacterRecord c = p.Character;
        c.ProfXp[i] += amount;
        // Progress is paced by the earned stat, so equipment that raises the stat does not slow learning.
        int need = Balance.ProficiencyToNext(p.BaseStats[stat]);
        bool gained = false;
        while (c.ProfXp[i] >= need)
        {
            c.ProfXp[i] -= need;
            c.ProfPoints[i]++;
            p.BaseStats[stat]++;
            gained = true;
            need = Balance.ProficiencyToNext(p.BaseStats[stat]);
        }
        if (gained)
        {
            RecalcStats(p);
            p.Session.Notice($"{Balance.StatName(t)} increased to {p.StatFor(t)}.", NoticeKind.Achievement);
        }
        p.StatsDirty = true;
    }

    // XP can be awarded inside a combat query. Never replace the caller's list.
    readonly List<ServerEntity> _pulseTargets = new();
    void LevelPulse(PlayerEntity p)
    {
        const float radius = Balance.LevelPulseRadius;
        QueryNear(p.X, p.Z, radius, _pulseTargets);
        foreach (ServerEntity other in _pulseTargets)
        {
            if (other is not NpcEntity n || n.IsStatic || !CanHit(p,n) || !IsHostileTo(n,p)) continue;
            float dx=n.X-p.X, dz=n.Z-p.Z;
            if (dx*dx+dz*dz>radius*radius || !LineOfSight(p.X,p.Z,n.X,n.Z)) continue;
            if (dx*dx+dz*dz<.000001f) dx=1;
            Push(n,dx,dz,Balance.LevelPulsePush);
        }
        _pulseTargets.Clear();
    }

    public void AddXp(PlayerEntity p, long amount)
    {
        if (amount <= 0 || !p.Alive) return;
        CharacterRecord c = p.Character;
        c.Xp += amount;
        bool leveled = false;
        while (p.Level < Balance.MaxLevel && c.Xp >= Balance.XpToNext(p.Level))
        {
            c.Xp -= Balance.XpToNext(p.Level);
            p.Level++;
            leveled = true;
        }
        if (p.Level >= Balance.MaxLevel) c.Xp = Math.Min(c.Xp, Balance.XpToNext(p.Level));
        c.Level = p.Level;
        if (leveled)
        {
            RecalcStats(p);
            p.Hp = p.MaxHp;
            p.Sim.Mana = Balance.ResourceMax(p.Stats[StatId.Invocation]);
            p.Sim.Finesse = Balance.ResourceMax(p.Stats[StatId.Finesse]);
            LevelPulse(p);
            SendNear(new EntityActionMsg { Id = p.Id, Action = EntityActionType.LevelUp, Param = p.Level }, p.Space, p.X, p.Z, ViewRadius);
            p.Session.Notice($"Level {p.Level}! Every stat increased.", NoticeKind.Achievement);
        }
        p.StatsDirty = true;
    }

    public void SetLevel(PlayerEntity p, int level)
    {
        p.Level = Math.Clamp(level, 1, Balance.MaxLevel);
        p.Character.Level = p.Level;
        p.Character.Xp = 0;
        p.Character.FuelRemainder = 0;
        RecalcStats(p);
        p.Hp = p.MaxHp;
        UpdatePlayerContext(p);
    }

    // ------------------------------------------------------------------ inventory

    // A starter belongs to its original owner. Never merge it into a communal loot bag.
    void DropPlayerItem(PlayerEntity p, ItemStack stack)
    {
        bool personal = stack.Def?.StarterOnly == true;
        var bag = DropBag(p.X, p.Z, p.Space, new List<ItemStack> { stack }, 0, fresh: personal);
        if (personal) bag.ReservedFor = p.Session.Name;
    }

    /// <summary>Adds items to the inventory; whatever does not fit is dropped at the player's feet.</summary>
    public void AddStack(PlayerEntity p, ItemStack s)
    {
        ItemStack rest = Insert(p, s);
        if (!rest.IsEmpty)
        {
            DropPlayerItem(p, rest);
            p.Session.Notice("Your bags are full; the rest was dropped at your feet.", NoticeKind.Warning);
        }
    }

    /// <summary>Admin: puts a new item straight into its equipment slot; whatever was there goes to the bags.</summary>
    public bool AdminEquip(PlayerEntity p, ItemDef d)
    {
        int slot = InventoryLayout.EquipSlotFor(d);
        if (slot < 0 || !InventoryLayout.IsEquip(slot)) return false;
        ItemStack old = p.Inv[slot];
        p.SetSlot(slot, d.IsWeapon ? new ItemStack(d.Id, 1, (ushort)d.AmmoCapacity) : ItemStack.Of(d.Id, 1));
        if (!old.IsEmpty) AddStack(p, old);
        OnEquipmentChanged(p, slot == InventoryLayout.Weapon);
        return true;
    }

    /// <summary>Admin: takes off what is worn in an equipment slot and puts it in the bags (dropped if they are full).</summary>
    public bool AdminUnequip(PlayerEntity p, int slot)
    {
        if (!InventoryLayout.IsEquip(slot) || p.Inv[slot].IsEmpty) return false;
        ItemStack old = p.Inv[slot];
        p.SetSlot(slot, new ItemStack());
        AddStack(p, old);
        OnEquipmentChanged(p, slot == InventoryLayout.Weapon);
        return true;
    }

    /// <summary>Puts as much of the stack into the inventory as fits and returns the remainder.</summary>
    public ItemStack Insert(PlayerEntity p, ItemStack s)
    {
        ItemDef d = s.Def;
        if (d == null || s.IsEmpty) return new ItemStack();
        // Containers travel as normal items until placed in the bags window.
        if (d.Stackable)
        {
            for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total && s.Count > 0; i++)
            {
                if (p.Inv[i].Id != s.Id || p.Inv[i].Count >= d.MaxStack || !InventoryLayout.ItemSlotOpen(p.Inv, i)) continue;
                int n = Math.Min(d.MaxStack - p.Inv[i].Count, s.Count);
                p.Inv[i].Count += (ushort)n;
                s.Count -= (ushort)n;
                p.InventoryDirty = true;
            }
        }
        for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total && s.Count > 0; i++)
        {
            if (!p.Inv[i].IsEmpty || !InventoryLayout.ItemSlotOpen(p.Inv, i)) continue;
            int n = Math.Min(d.MaxStack, s.Count);
            p.Inv[i] = new ItemStack(s.Id, (ushort)n, s.Ammo);
            s.Count -= (ushort)n;
            p.InventoryDirty = true;
        }
        return s.Count > 0 ? s : new ItemStack();
    }

    /// <summary>How many of an item the player carries in their bags and belts.</summary>
    public int CountItem(PlayerEntity p, ushort id)
    {
        int n = 0;
        for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total; i++) if (p.Inv[i].Id == id) n += p.Inv[i].Count;
        return n;
    }

    public bool TakeItem(PlayerEntity p, ushort id, int count)
    {
        if (CountItem(p, id) < count) return false;
        for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total && count > 0; i++)
        {
            if (p.Inv[i].Id != id) continue;
            int n = Math.Min(count, p.Inv[i].Count);
            p.Inv[i].Count -= (ushort)n;
            count -= n;
            if (p.Inv[i].Count == 0) p.Inv[i] = new ItemStack();
        }
        p.InventoryDirty = true;
        return true;
    }

    /// <summary>Free item slots in the open bags and belts.</summary>
    public int FreeItemSlots(PlayerEntity p)
    {
        int n = 0;
        for (int i = InventoryLayout.FirstItem; i < InventoryLayout.Total; i++)
            if (p.Inv[i].IsEmpty && InventoryLayout.ItemSlotOpen(p.Inv, i)) n++;
        return n;
    }

    void BeginReload(PlayerEntity p)
    {
        ItemDef gun = UsableWeapon(p);
        if (gun?.Weapon != WeaponType.Firearm || p.Sim.Stun > 0 || p.Sim.ReloadLeft > 0) return;
        if (p.WeaponStack.Ammo >= gun.AmmoCapacity) { p.Session.Notice("Already fully loaded."); return; }
        if (CountItem(p, Items.AmmoItemFor(gun.Ammo)) == 0)
        {
            p.Session.Notice($"No {Items.AmmoName(gun.Ammo).ToLowerInvariant()} ammo.", NoticeKind.Warning);
            return;
        }
        p.Sim.Focus = 0;
        p.Swing = null;
        p.Sim.ReloadLeft = p.Sim.ReloadTotal = Balance.ReloadDuration(gun, p.Stats[StatId.Haste]);
        Action(p, EntityActionType.Reload, p.Sim.Facing, p.Sim.ReloadTotal);
    }

    void CancelReload(PlayerEntity p)
    {
        if (p.Sim.ReloadLeft <= 0) return;
        p.Sim.ReloadLeft = p.Sim.ReloadTotal = 0;
        Action(p, EntityActionType.Reload, p.Sim.Facing, 0);
    }

    void TickReload(PlayerEntity p, float dt)
    {
        ItemDef gun = UsableWeapon(p);
        if (gun?.Weapon != WeaponType.Firearm || p.Sim.Stun > 0) { CancelReload(p); return; }
        p.Sim.ReloadLeft = Math.Max(0, p.Sim.ReloadLeft - dt);
        if (p.Sim.ReloadLeft > 0) return;
        p.Sim.ReloadTotal = 0;
        // Recheck both the magazine and all stacks at completion. Nothing is reserved or spent up front.
        ushort id = Items.AmmoItemFor(gun.Ammo);
        int count = Math.Min(gun.AmmoCapacity - p.WeaponStack.Ammo, CountItem(p, id));
        if (count > 0 && TakeItem(p, id, count)) p.WeaponStack.Ammo += (ushort)count;
    }

    public void MoveItem(PlayerEntity p, int from, int to)
    {
        if (from == InventoryLayout.Bag1 || to == InventoryLayout.Bag1) return;
        if (!p.Alive || from == to || !InventoryLayout.IsValid(from)) return;
        if (from == InventoryLayout.Weapon && to == InventoryLayout.Reload) { BeginReload(p); return; }
        ItemStack a = p.Inv[from];
        if (a.IsEmpty) return;
        ItemDef da = a.Def;
        if (da == null) return;
        bool containerOut = InventoryLayout.IsContainerSlot(from);
        if (to == InventoryLayout.Burn)
        {
            if(!InventoryLayout.IsItemSlot(from)||!InventoryLayout.ItemSlotOpen(p.Inv,from)||
               p.Space>=0||_power.Count==0||!_power[0].InReach(p.X,p.Z)) return;
            p.SetSlot(from,default);
            decimal reward=da.Fuel*a.Count;
            Feed(p,a.Id,(float)reward);
            long units=(long)(reward*100)+p.Character.FuelRemainder;
            p.Character.FuelRemainder=(int)(units%100);
            AddXp(p,units/100);
            p.Session.Notice($"+{reward:0.##} XP",NoticeKind.Achievement);
            return;
        }
        if (to == InventoryLayout.Drop)
        {
            if (containerOut && !InventoryLayout.ContainerEmpty(p.Inv, from))
            {
                p.Session.Notice($"Empty the {da.Name.ToLowerInvariant()} before taking it off.", NoticeKind.Warning);
                return;
            }
            p.SetSlot(from, new ItemStack());
            DropPlayerItem(p, a);
            p.Session.Send(new EntityActionMsg { Id = p.Id, Action = EntityActionType.GroundDrop, Angle = a.Id });
            if (InventoryLayout.IsEquip(from)) OnEquipmentChanged(p, from == InventoryLayout.Weapon);
            return;
        }
        if (!InventoryLayout.IsValid(to)) return;
        if (InventoryLayout.IsItemSlot(to) && !InventoryLayout.ItemSlotOpen(p.Inv, to))
        {
            p.Session.Notice("That slot needs a bag or pouch belt first.", NoticeKind.Warning);
            return;
        }
        ItemStack b = p.Inv[to];
        ItemDef db = b.IsEmpty ? null : b.Def;

        // Dragging ammunition onto a gun loads it.
        if (da.Category == ItemCategory.Ammo && db != null && db.Weapon == WeaponType.Firearm)
        {
            if (db.Ammo != da.Ammo)
            {
                p.Session.Notice($"The {db.Name} takes {Items.AmmoName(db.Ammo).ToLowerInvariant()} ammo.", NoticeKind.Warning);
                return;
            }
            if (to == InventoryLayout.Weapon) BeginReload(p);
            else p.Session.Notice("Equip the gun first.", NoticeKind.Warning);
            return;
        }

        // Same stackable item: merge.
        if (db != null && a.Id == b.Id && da.Stackable)
        {
            int n = Math.Min(da.MaxStack - b.Count, a.Count);
            if (n <= 0) return;
            b.Count += (ushort)n;
            a.Count -= (ushort)n;
            p.SetSlot(to, b);
            p.SetSlot(from, a);
            return;
        }

        // Anything else swaps the two slots, as long as each slot takes what lands in it.
        if (!InventoryLayout.Accepts(to, da))
        {
            p.Session.Notice(SlotRule(to), NoticeKind.Warning);
            return;
        }
        if (db != null && !InventoryLayout.Accepts(from, db))
        {
            p.Session.Notice(SlotRule(from), NoticeKind.Warning);
            return;
        }
        if (to == InventoryLayout.Weapon && !CheckEquip(p, da)) return;
        if (from == InventoryLayout.Weapon && db != null && !CheckEquip(p, db)) return;
        // A container keeps its four slots: it only comes off empty, unless another container takes its place.
        if (containerOut && db == null)
        {
            if (!InventoryLayout.ContainerEmpty(p.Inv, from))
            {
                p.Session.Notice($"Empty the {da.Name.ToLowerInvariant()} before taking it off.", NoticeKind.Warning);
                return;
            }
            if (InventoryLayout.IsItemSlot(to) && InventoryLayout.ContainerOf(to) == from)
            {
                p.Session.Notice($"The {da.Name.ToLowerInvariant()} can't go inside itself.", NoticeKind.Warning);
                return;
            }
        }
        p.SetSlot(from, b);
        p.SetSlot(to, a);
        if (InventoryLayout.IsEquip(from) || InventoryLayout.IsEquip(to))
            OnEquipmentChanged(p, from == InventoryLayout.Weapon || to == InventoryLayout.Weapon);
    }

    static string SlotRule(int slot) => slot switch
    {
        InventoryLayout.Weapon => "Only weapons go in the weapon slot.",
        InventoryLayout.Armour => "Only armour goes in the armour slot.",
        InventoryLayout.Ability => "Only active ability items go in the ability slot.",
        InventoryLayout.Chain => "Only chains go in the chain slot.",
        InventoryLayout.Bag1 or InventoryLayout.Bag2 => "Only bags go in the bag slots.",
        InventoryLayout.Belt1 or InventoryLayout.Belt2 => "Only pouch belts go in the belt slots.",
        _ => "That doesn't fit there."
    };

    bool CheckEquip(PlayerEntity p, ItemDef d)
    {
        if (!d.IsWeapon)
        {
            p.Session.Notice("Only weapons go in the weapon slot.", NoticeKind.Warning);
            return false;
        }
        if (d.IsTool && p.Character.Forestry < Balance.ForestryRequired(d.Tier))
        {
            p.Session.Notice($"You need Forestry {Balance.ForestryRequired(d.Tier)} to wield {d.Name}.", NoticeKind.Warning);
            return false;
        }
        if (!CanWield(p, d))
        {
            p.Session.Notice($"You need {Balance.StatName(d.Weapon)} {Balance.StatRequiredForTier(d.Tier)} to wield {d.Name} (you have {p.StatFor(d.Weapon)}).", NoticeKind.Warning);
            return false;
        }
        return true;
    }

    /// <summary>Equipment changed: stats, the weapon in hand and what others see all follow.</summary>
    void OnEquipmentChanged(PlayerEntity p, bool weaponChanged)
    {
        ItemDef held = p.Equipped(InventoryLayout.Weapon);
        bool couldWield = held != null && CanWield(p, held);
        if (weaponChanged)
        {
            CancelReload(p);
            p.Sim.CastProgress = 0f;
            p.Sim.Focus = 0f;
            p.Swing = null;
        }
        RecalcStats(p);
        UpdatePlayerContext(p);
        if (!weaponChanged && couldWield && !CanWield(p, held))
            p.Session.Notice($"Without it you can no longer wield the {held.Name} ({Balance.StatName(held.Weapon)} {Balance.StatRequiredForTier(held.Tier)} needed).", NoticeKind.Warning);
        if (p.ArmourId != p.LookArmour || p.WeaponStack.Id != p.LookWeapon)
        {
            p.LookArmour = p.ArmourId;
            p.LookWeapon = p.WeaponStack.Id;
            EntityLookMsg m = new() { Id = p.Id, Armour = p.LookArmour, WeaponId = p.LookWeapon };
            foreach (PlayerEntity o in Players)
                if (o == p || o.Known.Contains(p.Id)) o.Session.Send(m);
        }
    }

    // ------------------------------------------------------------------ building

    public void PlaceBlock(PlayerEntity p, int x, int z, int slot)
    {
        if (!p.Alive || Time - p.LastPlaceAt < 0.15) return;
        if (!InventoryLayout.IsItemSlot(slot) || !InventoryLayout.ItemSlotOpen(p.Inv, slot)) return;
        ItemStack s = p.GetSlot(slot);
        ItemDef d = s.IsEmpty ? null : s.Def;
        if (d == null || d.PlacesBlock == BlockType.None)
        {
            p.Session.Notice("That can't be placed.", NoticeKind.Warning);
            return;
        }
        if (p.Space >= 0)
        {
            p.Session.Notice("You can't build indoors.", NoticeKind.Warning);
            return;
        }
        if (Dist(p.X, p.Z, x + 0.5f, z + 0.5f) > BuildRules.MaxPlaceDistance)
        {
            p.Session.Notice("That's too far away.", NoticeKind.Warning);
            return;
        }
        if (!BuildRules.CanPlaceAt(Map, Layout.Zones, Layout.MainWidth, x, z, out string reason))
        {
            p.Session.Notice(reason, NoticeKind.Warning);
            return;
        }
        BlockDef bd = TileDefs.Block(d.PlacesBlock);
        if (bd.Has(BlockFlags.Solid) && AnyEntityOnTile(x, z, d.PlacesBlock))
        {
            p.Session.Notice("Something is in the way.", NoticeKind.Warning);
            return;
        }
        SetTile(x, z, Map.GroundAt(x, z), d.PlacesBlock, (byte)(TileDefs.PlayerPlacedBit | (p.Faction & 7)));
        s.Count--;
        p.SetSlot(slot, s);
        p.LastPlaceAt = Time;
    }
}
