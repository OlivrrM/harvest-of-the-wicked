using HotW.Shared;

namespace HotW.Server.Game;

/// <summary>Area of interest: which tiles, entities and events each client is told about.</summary>
public sealed partial class Instance
{
    const int ChunksPerTick = 6;
    readonly HashSet<int> _visible = new();
    readonly List<int> _gone = new();
    readonly PacketWriter _chunkScratch = new(4096);
    readonly EntityUpdatesMsg _updates = new();
    readonly PlayerStateMsg _playerState = new();

    void SyncAll()
    {
        FlushTileChanges();
        if (_buildingDirty.Count > 0 && _tick % 10 == 0)
        {
            foreach (int id in _buildingDirty)
            {
                BuildingInfo b = Layout.BuildingById(id);
                if (b == null) continue;
                BuildingStateMsg m = new() { Id = b.Id, Hp = b.Hp, MaxHp = b.MaxHp, Destroyed = b.Destroyed };
                foreach (PlayerEntity p in Players) p.Session.Send(m);
            }
            _buildingDirty.Clear();
        }
        if (_repDirty && Time >= _nextRepSend)
        {
            _repDirty = false;
            _nextRepSend = Time + 1.0;
            ReputationMsg m = new() { Table = Rep };
            foreach (PlayerEntity p in Players) p.Session.Send(m);
        }
        if (_factionDirty && _tick % 15 == 0)
        {
            _factionDirty = false;
            FactionStateMsg m = BuildFactionState();
            foreach (PlayerEntity p in Players) p.Session.Send(m);
        }
        bool sendUpdates = (_tick & 1) == 0;
        foreach (PlayerEntity p in Players) SyncPlayer(p, sendUpdates);
    }

    void FlushTileChanges()
    {
        if (_tileChanges.Count == 0) return;
        foreach (PlayerEntity p in Players)
        {
            TileChangesMsg m = null;
            foreach (TileChange c in _tileChanges)
            {
                int key = (c.Z / TileMap.ChunkSize) * Map.ChunksX + c.X / TileMap.ChunkSize;
                if (!p.SentChunks.Contains(key)) continue;
                (m ??= new TileChangesMsg()).Changes.Add(c);
            }
            if (m != null) p.Session.Send(m);
        }
        _tileChanges.Clear();
    }

    void SyncPlayer(PlayerEntity p, bool sendUpdates)
    {
        StreamChunks(p);

        _visible.Clear();
        ServerEntity eye = (ServerEntity)p.Game?.Cube ?? p;
        QueryNear(eye.X, eye.Z, ViewRadius, _query);
        foreach (ServerEntity e in _query)
        {
            if (e.Removed || e.Space != eye.Space) continue;
            if (e != p && e is PlayerEntity hidden && hidden.VanishUntil > Time) continue;
            _visible.Add(e.Id);
            if (p.Known.Add(e.Id))
            {
                p.Session.Send(SpawnMessage(e));
                if (e == p && p.VanishUntil > Time)
                    p.Session.Send(new EntityActionMsg { Id=e.Id, Action=EntityActionType.Vanished, Param=(float)(p.VanishUntil-Time) });
                if (e is NpcEntity npc)
                {
                    if (npc.FearUntil > Time) p.Session.Send(new EntityActionMsg { Id=e.Id, Action=EntityActionType.Feared, Param=(float)(npc.FearUntil-Time) });
                    if (npc.BlindUntil > Time) p.Session.Send(new EntityActionMsg { Id=e.Id, Action=EntityActionType.Blinded, Param=(float)(npc.BlindUntil-Time) });
                }
                if (e is NpcEntity { Windup: not null } mob) p.Session.Send(mob.Windup);
                if (e != p && e.Sim.ReloadLeft > 0)
                    p.Session.Send(new EntityActionMsg { Id = e.Id, Action = EntityActionType.Reload, Param = e.Sim.ReloadLeft });
            }
            if (e is NpcEntity alert && alert.PendingAlert == p.Id && alert.TargetId == p.Id && alert.Alive)
            {
                alert.PendingAlert = 0;
                alert.NextAlert = Time + 5;
                p.Session.Send(new EntityActionMsg { Id = alert.Id, Action = EntityActionType.Detected });
            }
        }
        _gone.Clear();
        foreach (int id in p.Known) if (!_visible.Contains(id)) _gone.Add(id);
        foreach (int id in _gone)
        {
            p.Known.Remove(id);
            p.Session.Send(new EntityDespawnMsg { Id = id, Reason = DespawnReason.OutOfRange });
        }

        if (sendUpdates)
        {
            _updates.Time = Time;
            _updates.Updates.Clear();
            foreach (int id in _visible)
            {
                if (id == p.Id || !Entities.TryGetValue(id, out ServerEntity e)) continue;
                _updates.Updates.Add(new EntityUpdate
                {
                    Id = e.Id,
                    X = e.X,
                    Z = e.Z,
                    Facing = MathUtil.QuantizeAngle(e.Sim.Facing),
                    Anim = e.Anim,
                    Body = (e as NpcEntity)?.Body,
                    Hp = e.HpByte
                });
            }
            if (_updates.Updates.Count > 0) p.Session.Send(_updates);
        }

        SendPlayerState(p);
        if (p.StatsDirty) SendStats(p);
        if (p.InventoryDirty) SendInventory(p);
    }

    EntitySpawnMsg SpawnMessage(ServerEntity e) => new()
    {
        Id = e.Id,
        EntityType = e.TypeId,
        Faction = (byte)e.Faction,
        X = e.X,
        Z = e.Z,
        Facing = MathUtil.QuantizeAngle(e.Sim.Facing),
        Name = e.Name,
        Hp = e.Hp,
        MaxHp = e.MaxHp,
        Flags = e.SpawnFlags,
        Anim = e.Anim,
        Level = e.Level,
        Radius = e.Radius,
        SpriteScale = e.Def?.SpriteScale ?? 1f,
        Armour = e is PlayerEntity pa ? pa.LookArmour : (ushort)0,
        WeaponId = e is PlayerEntity pw ? pw.LookWeapon : (ushort)0
    };

    /// <summary>Sends tile chunks around the player, nearest first, a few per tick.</summary>
    void StreamChunks(PlayerEntity p)
    {
        ServerEntity eye = (ServerEntity)p.Game?.Cube ?? p;
        int pcx = (int)MathF.Floor(eye.X) / TileMap.ChunkSize, pcz = (int)MathF.Floor(eye.Z) / TileMap.ChunkSize;
        int sent = 0;
        for (int r = 0; r <= ChunkRadius; r++)
        {
            for (int cz = pcz - r; cz <= pcz + r; cz++)
            {
                for (int cx = pcx - r; cx <= pcx + r; cx++)
                {
                    if (Math.Abs(cx - pcx) != r && Math.Abs(cz - pcz) != r) continue;
                    if (cx < 0 || cz < 0 || cx >= Map.ChunksX || cz >= Map.ChunksZ) continue;
                    int key = cz * Map.ChunksX + cx;
                    if (!p.SentChunks.Add(key)) continue;
                    byte[] data = Map.EncodeChunk(cx, cz, _chunkScratch);
                    p.Session.Send(new ChunkMsg { Cx = (short)cx, Cz = (short)cz, Data = data });
                    if (++sent >= ChunksPerTick) return;
                }
            }
        }
    }

    void SendPlayerState(PlayerEntity p)
    {
        _playerState.LastInputSeq = p.LastInputSeq;
        _playerState.TeleportSeq = p.TeleportSeq;
        _playerState.Biome = (byte)Layout.BiomeAt((int)p.X, (int)p.Z);
        _playerState.State = p.Sim;
        _playerState.Hp = p.Hp;
        _playerState.MaxHp = p.MaxHp;
        _playerState.SlowTimer = p.SlowTimer;
        _playerState.LastAbility = p.LastAbility;
        _playerState.AbilityCooldown = (float)Math.Max(0, p.AbilityReadyAt - Time);
        _playerState.Time = Time;
        p.Session.Send(_playerState);
    }

    public void SendStats(PlayerEntity p)
    {
        p.StatsDirty = false;
        StatsMsg m = new()
        {
            Name = p.Name,
            Level = p.Level,
            Xp = p.Character.Xp,
            XpNext = Balance.XpToNext(p.Level),
            Forestry = p.Character.Forestry,
            ForestryXp = p.Character.ForestryXp,
            CivState = p.CivState,
            CivTimer = p.CivTimer,
            MoveSpeed = PlayerMoveSpeed(p),
            Kills = p.Character.Kills
        };
        for (int i = 0; i < StatId.Count; i++)
        {
            m.Stats[i] = p.Stats[i];
            m.Gear[i] = p.GearStats[i];
        }
        for (int i = 1; i < 4; i++)
        {
            int stat = StatId.ForWeapon((WeaponType)i);
            m.ProfXp[i] = p.Character.ProfXp[i];
            m.ProfNext[i] = Balance.ProficiencyToNext(stat >= 0 ? p.BaseStats[stat] : 0);
        }
        p.Session.Send(m);
    }

    public void SendInventory(PlayerEntity p)
    {
        // Old stacks could hold $999. Never spill the balance on the ground on login.
        if (p.Alive && p.PendingDollars > 0)
        {
            ItemStack cash = ItemStack.Of(Items.Dollars, p.PendingDollars);
            p.PendingDollars -= cash.Count - Insert(p, cash).Count;
        }
        p.InventoryDirty = false;
        InventoryMsg m = new() { ConsoleCartridge = p.Character.ConsoleCartridge, JawCollection = p.Character.JawCollection };
        for (int i = 0; i < p.Inv.Length; i++) m.Slots[i] = p.Inv[i];
        p.Session.Send(m);
        p.Dialog?.InventoryChanged?.Invoke();
    }
}
