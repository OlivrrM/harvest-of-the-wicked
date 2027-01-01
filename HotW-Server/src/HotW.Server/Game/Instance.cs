using System.Diagnostics;
using System.Security.Cryptography;
using HotW.Server.Core;
using HotW.Server.Data;
using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server.Game;

public sealed class FactionRuntime
{
    public int Faction;
    public bool Eliminated;
    public float Population;
    /// <summary>When a player of another faction last hurt one of its people or buildings (population regrows faster in peace).</summary>
    public double LastAttackedAt = -1e9;
}

/// <summary>
/// One world. Owns the tile map, every entity and projectile, factions, reputation and the day/night clock.
/// Split into partial files: Players (joining, input, inventory), Combat, Npcs (AI, spawning, factions),
/// Interest (what each client is sent) and Dialogs.
/// </summary>
public sealed partial class Instance
{
    public const float ViewRadius = 30f;
    const int ChunkRadius = 2;

    public readonly GameServer Server;
    public readonly InstanceConfig Config;
    readonly GameplayConfig _gp;

    public InstanceState State;
    public TileMap Map;
    public WorldLayout Layout;
    byte[] _baseGround, _baseBlock, _baseData;
    Pathfinder _pathfinder;

    public readonly DayNightCycle Clock = new();
    public double Time;
    public readonly ReputationTable Rep = new();

    public readonly Dictionary<int, ServerEntity> Entities = new();
    public readonly List<PlayerEntity> Players = new();
    readonly List<NpcEntity> _npcs = new();
    readonly List<LootBagEntity> _bags = new();
    readonly SpatialGrid _grid = new();
    readonly List<ServerProjectile> _projectiles = new();
    readonly Dictionary<int, int> _tileHp = new();
    readonly Dictionary<int, double> _regrow = new();
    readonly List<TileChange> _tileChanges = new();
    readonly FactionRuntime[] _factions = new FactionRuntime[FactionId.Count];
    readonly Dictionary<int, double> _buildingLastHit = new();
    /// <summary>When each building's owners were last told it is under attack.</summary>
    readonly Dictionary<int, double> _buildingWarnedAt = new();
    readonly Dictionary<int, double> _buildingDestroyedAt = new();
    readonly HashSet<int> _buildingDirty = new();
    readonly Random _rng = new();
    readonly List<ServerEntity> _query = new();
    readonly List<ServerEntity> _iter = new();

    int _nextEntityId = 1;
    int _nextProjectileId = 1;
    long _tick;
    bool _repDirty;
    bool _factionDirty;
    bool _eliminationCheck;
    double _nextRepSend;
    public double ResetAt = -1;
    int _pendingWinner;

    public Instance(GameServer server, InstanceConfig cfg)
    {
        Server = server;
        Config = cfg;
        _gp = server.Config.Gameplay;
        for (int f = 0; f < FactionId.Count; f++) _factions[f] = new FactionRuntime { Faction = f };
    }

    public int Id => Config.Id;
    public string Name => Config.Name;
    public int Generation => State.Generation;
    public int Day => Clock.DayNumber(Time);
    public bool IsNight => Clock.IsNight(Time);
    public bool IsFullMoon => Clock.IsFullMoon(Time);
    public bool ResetPending => ResetAt >= 0;

    public bool IsEliminated(int faction) => Factions.IsPlayable(faction) && _factions[faction].Eliminated;

    public byte AliveMask
    {
        get
        {
            byte m = 0;
            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
                if (!_factions[f].Eliminated) m |= (byte)(1 << f);
            return m;
        }
    }

    public int RemainingFactions
    {
        get
        {
            int n = 0;
            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++) if (!_factions[f].Eliminated) n++;
            return n;
        }
    }

    public string StatusText
    {
        get
        {
            if (ResetPending) return $"{Factions.NameOf(_pendingWinner)} have conquered this realm. It is about to be reborn.";
            string phase = IsFullMoon ? "a full moon night" : IsNight ? "night" : "day";
            int remaining = RemainingFactions;
            string factions = remaining == FactionId.PlayableCount ? "All five factions stand" : $"{remaining} of 5 factions remain";
            return $"Day {Day}, {phase}. {factions}. Age {Generation}.";
        }
    }

    // ------------------------------------------------------------------ lifecycle

    static uint RandomSeed()
    {
        uint s;
        do { s = (uint)RandomNumberGenerator.GetInt32(int.MaxValue); } while (s == 0);
        return s;
    }

    public void Load()
    {
        InstanceState st = null;
        try
        {
            st = Server.Store.Read<InstanceState>(Server.Store.InstancePath(Id));
        }
        catch (Exception e)
        {
            Log.Error($"Instance {Id}: could not read saved state ({e.Message}); starting fresh.");
        }
        if (st == null)
        {
            st = new InstanceState { Seed = Config.Seed != 0 ? Config.Seed : RandomSeed(), Generation = 1 };
            st.History.Add(new HistoryEntry { Utc = DateTime.UtcNow, Generation = 1, Text = $"{Name} was founded." });
        }
        State = st;
        Time = st.Time;
        BuildWorld(true);
    }

    void BuildWorld(bool restore)
    {
        Stopwatch sw = Stopwatch.StartNew();
        Layout = WorldGenerator.Generate(State.Seed, Config.WorldSize, out TileMap map, _gp.BaseWalls, _gp.OtherBiomes);
        int signature = WorldGenerator.Signature(_gp.BaseWalls, _gp.OtherBiomes);
        Map = map;
        _baseGround = (byte[])map.Ground.Clone();
        _baseBlock = (byte[])map.Block.Clone();
        _baseData = (byte[])map.Data.Clone();
        _pathfinder = new Pathfinder(map);

        Clock.DayLength = Math.Max(30f, _gp.DayLengthSeconds);
        Clock.NightLength = Math.Max(30f, _gp.NightLengthSeconds);
        Clock.FullMoonChance = Math.Clamp(_gp.FullMoonChance, 0f, 1f);
        Clock.Seed = State.Seed;

        foreach (ServerEntity e in Entities.Values) _grid.Remove(e);
        Entities.Clear();
        Players.Clear();
        _npcs.Clear();
        _bags.Clear();
        _projectiles.Clear();
        _blindVolleys.Clear();
        _tileHp.Clear();
        _regrow.Clear();
        _tileChanges.Clear();
        _buildingLastHit.Clear();
        _buildingWarnedAt.Clear();
        _buildingDestroyedAt.Clear();
        _buildingDirty.Clear();
        Rep.Clear();
        ResetAt = -1;
        for (int f = 0; f < FactionId.Count; f++)
        {
            _factions[f].Eliminated = false;
            _factions[f].Population = _gp.FactionPopulationMax;
        }

        // Saved terrain edits and building damage only fit the world they were made in.
        bool houseUpgrade = WorldGenerator.SameOutdoors(State.GeneratorVersion, signature);
        bool sameWorld = State.GeneratorVersion == signature || houseUpgrade;
        if (restore && houseUpgrade)
            State.Tiles.RemoveAll(t => t != null && t.Length > 0 && t[0] % Map.Width >= Layout.MainWidth);
        if (restore && !sameWorld && (State.Tiles.Count > 0 || State.Buildings.Count > 0))
        {
            Log.Warn($"Instance {Id}: the world generator changed since this realm was saved; terrain edits and building damage were reset.");
            State.Tiles.Clear();
            State.Regrow.Clear();
            State.Buildings.Clear();
        }
        State.GeneratorVersion = signature;

        if (restore)
        {
            int n = Map.Width * Map.Height;
            foreach (int[] t in State.Tiles)
            {
                if (t == null || t.Length < 4 || t[0] < 0 || t[0] >= n) continue;
                Map.Ground[t[0]] = (byte)Math.Clamp(t[1], 0, GroundType.Count - 1);
                Map.Block[t[0]] = (byte)Math.Clamp(t[2], 0, BlockType.Count - 1);
                Map.Data[t[0]] = (byte)t[3];
            }
            foreach (double[] r in State.Regrow)
                if (r != null && r.Length >= 2 && r[0] >= 0 && r[0] < n) _regrow[(int)r[0]] = r[1];
            foreach (FactionStateRecord fs in State.Factions)
            {
                if (fs.Faction < 0 || fs.Faction >= FactionId.Count) continue;
                _factions[fs.Faction].Eliminated = fs.Eliminated && Factions.IsPlayable(fs.Faction);
                _factions[fs.Faction].Population = Math.Clamp(fs.Population, 0, _gp.FactionPopulationMax);
            }
            if (State.Reputation != null && State.Reputation.Length == Rep.Raw.Length)
                Array.Copy(State.Reputation, Rep.Raw, Rep.Raw.Length);
            foreach (int[] b in State.Buildings)
            {
                if (b == null || b.Length < 3) continue;
                BuildingInfo info = Layout.BuildingById(b[0]);
                if (info == null) continue;
                info.Hp = Math.Clamp(b[1], 0, info.MaxHp);
                info.Destroyed = b[2] != 0;
                if (info.Destroyed) _buildingDestroyedAt[info.Id] = Time;
            }
        }
        else
        {
            Time = 0;
        }
        ReserveMillStock();
        BuildGrid();
        if(Layout.Spawns.Any(a=>a.Category==SpawnCategory.StrayDog))
        {
            float x=Layout.PlayerSpawnX[FactionId.Wicked], z=Layout.PlayerSpawnZ[FactionId.Wicked];
            if(FindStop(x-17,z,1,out float dx,out float dz))
                Layout.Spawns.Add(new SpawnPoint{Index=Layout.Spawns.Count,Type=EntityTypes.StrayDog,Faction=FactionId.Pests,Category=SpawnCategory.StrayDog,X=dx,Z=dz});
        }
        if (_gp.WestWoodResidents) AddResidents();
        foreach (SpawnPoint sp in Layout.Spawns)
        {
            sp.EntityId = 0;
            sp.RespawnAt = 0;
            if (!IsEliminated(sp.Faction)) SpawnFromPoint(sp, free: true);
        }
        Log.Info($"Instance {Id} '{Name}' ready: seed {State.Seed}, age {Generation}, {Map.Width}x{Map.Height} tiles, " +
                 $"{Layout.Buildings.Count} buildings, {_npcs.Count} NPCs{(_gp.FactionNpcs ? "" : " (guards, vendors and faction bosses off)")}{(_gp.Creatures != null && _gp.Creatures.Count > 0 ? "" : " (no enemy creatures: Gameplay.Creatures is empty)")} ({sw.ElapsedMilliseconds} ms)");
    }

    public void Save()
    {
        State.Time = Time;
        List<int[]> tiles = new();
        int n = Map.Width * Map.Height;
        for (int i = 0; i < n; i++)
        {
            // Derived installations are rebuilt after loading. Never save their collision as player edits.
            if (Map.Block[i] is not (BlockType.Furnace or BlockType.Pole or BlockType.Snapped or BlockType.PawnBoard or BlockType.Atm or BlockType.Effigy or BlockType.Rejects) &&
                (Map.Ground[i] != _baseGround[i] || Map.Block[i] != _baseBlock[i] || Map.Data[i] != _baseData[i]))
                tiles.Add(new[] { i, Map.Ground[i], Map.Block[i], Map.Data[i] });
        }
        State.Tiles = tiles;
        State.Regrow = _regrow.Select(kv => new[] { kv.Key, kv.Value }).ToList();
        State.Factions = _factions.Where(f => f.Faction != FactionId.None)
            .Select(f => new FactionStateRecord { Faction = f.Faction, Eliminated = f.Eliminated, Population = (int)f.Population }).ToList();
        State.Reputation = (short[])Rep.Raw.Clone();
        State.Buildings = Layout.Buildings.Select(b => new[] { b.Id, b.Hp, b.Destroyed ? 1 : 0 }).ToList();
        Server.Store.Save(Server.Store.InstancePath(Id), State);
        foreach (PlayerEntity p in Players) StoreCharacter(p);
    }

    // ------------------------------------------------------------------ tick

    public void Tick(float dt)
    {
        _tick++;
        Time += dt;
        TickPlayers(dt);
        TickCubes(dt);
        TickBlindVolleys();
        TickNpcs(dt);
        TickSwings(dt);
        TickProjectiles(dt);
        TickStatus(dt);
        if (_tick % Protocol.TickRate == 0) TickSecond();
        if (_tick % (Protocol.TickRate * 2) == 0) TickPests();
        SyncAll();
        if (ResetAt >= 0 && Time >= ResetAt) PerformReset();
    }

    void TickSecond()
    {
        TickRespawns();
        TickPopulation();
        TickBags();
        TickBuildings();
        TickDialogs();
        if (_tick % (Protocol.TickRate * 5) == 0) TickRegrow();
        if (_eliminationCheck)
        {
            _eliminationCheck = false;
            CheckEliminations();
        }
        if (_tick % (Protocol.TickRate * 5) == 0)
        {
            TimeSyncMsg ts = new() { ServerTime = Time };
            foreach (PlayerEntity p in Players) p.Session.Send(ts);
        }
    }

    // ------------------------------------------------------------------ entities

    void AddEntity(ServerEntity e)
    {
        e.Id = _nextEntityId++;
        Entities[e.Id] = e;
        _grid.Insert(e);
        switch (e)
        {
            case PlayerEntity p: Players.Add(p); break;
            case NpcEntity n: _npcs.Add(n); break;
            case LootBagEntity b: _bags.Add(b); break;
        }
    }

    void RemoveEntity(ServerEntity e, byte reason)
    {
        if (e.Removed) return;
        e.Removed = true;
        Entities.Remove(e.Id);
        _grid.Remove(e);
        switch (e)
        {
            case PlayerEntity p: Players.Remove(p); break;
            case NpcEntity n: _npcs.Remove(n); break;
            case LootBagEntity b: _bags.Remove(b); break;
        }
        EntityDespawnMsg msg = new() { Id = e.Id, Reason = reason };
        foreach (PlayerEntity p in Players)
            if (p.Known.Remove(e.Id)) p.Session.Send(msg);
    }

    public int SpaceAt(float x, float z)
    {
        BuildingInfo b = Layout.InteriorAt((int)MathF.Floor(x), (int)MathF.Floor(z));
        return b != null ? b.Id : -1;
    }

    void Teleport(ServerEntity e, float x, float z)
    {
        e.Sim.X = x;
        e.Sim.Z = z;
        e.Sim.DashTime = 0f;
        e.Sim.CastProgress = 0f;
        e.Swing = null;
        e.Space = SpaceAt(x, z);
        _grid.Update(e);
        if (e is PlayerEntity p)
        {
            p.TeleportSeq++;
            CloseDialog(p);
        }
    }

    void QueryNear(float x, float z, float r, List<ServerEntity> into)
    {
        into.Clear();
        _grid.Query(x, z, r, into);
    }

    static float Dist(ServerEntity a, ServerEntity b)
    {
        float dx = a.X - b.X, dz = a.Z - b.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    static float Dist(float x0, float z0, float x1, float z1)
    {
        float dx = x1 - x0, dz = z1 - z0;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    bool LineOfSight(float x0, float z0, float x1, float z1)
    {
        float dx = x1 - x0, dz = z1 - z0;
        float d = MathF.Sqrt(dx * dx + dz * dz);
        if (d < 0.01f) return true;
        return !ProjectileSim.Raycast(Map, x0, z0, dx / d, dz / d, d, out _, out _, out _, out _, out _);
    }

    // ------------------------------------------------------------------ tiles

    void SetTile(int x, int z, byte ground, byte block, byte data)
    {
        if (!Map.InBounds(x, z)) return;
        Map.Set(x, z, ground, block, data);
        int idx = Map.Index(x, z);
        _tileHp.Remove(idx);
        _tileChanges.Add(new TileChange { X = x, Z = z, Ground = ground, Block = block, Data = data });
    }

    void RestoreTile(int idx)
    {
        int x = idx % Map.Width, z = idx / Map.Width;
        SetTile(x, z, _baseGround[idx], _baseBlock[idx], _baseData[idx]);
    }

    bool AnyEntityOnTile(int x, int z, byte placement = BlockType.None)
    {
        QueryNear(x + 0.5f, z + 0.5f, 2f, _query);
        foreach (ServerEntity e in _query)
            if (e.Targetable && (placement is BlockType.LumberWall or BlockType.Door
                ? Collision.BlocksTimberPlacement(Map,x,z,placement,e.X,e.Z,e.Radius)
                : Collision.TouchesTile(e.X,e.Z,e.Radius,x,z))) return true;
        return false;
    }

    void TickRegrow()
    {
        if (_regrow.Count == 0) return;
        List<int> due = null;
        foreach (KeyValuePair<int, double> kv in _regrow)
            if (Time >= kv.Value) (due ??= new List<int>()).Add(kv.Key);
        if (due == null) return;
        foreach (int idx in due)
        {
            int x = idx % Map.Width, z = idx / Map.Width;
            if (Map.Block[idx] != BlockType.Stump)
            {
                _regrow.Remove(idx);
                continue;
            }
            if (AnyEntityOnTile(x, z))
            {
                _regrow[idx] = Time + 15;
                continue;
            }
            _regrow.Remove(idx);
            SetTile(x, z, Map.Ground[idx], BlockType.Tree, (byte)TileMap.NaturalBiome(BlockType.Stump, Map.Data[idx]));
        }
    }

    // ------------------------------------------------------------------ reset

    public void ForceReset(int winner)
    {
        _pendingWinner = winner;
        ResetAt = Time;
    }

    void ScheduleReset(int winner)
    {
        if (ResetAt >= 0) return;
        _pendingWinner = winner;
        ResetAt = Time + 60;
        string text = $"{Factions.NameOf(winner)} have conquered {Name}! The realm will be reborn in 60 seconds.";
        BroadcastNotice(text, NoticeKind.Broadcast);
        Server.BroadcastAll(new ChatMsg { Channel = ChatChannel.System, Sender = "", Text = text });
        Log.Info($"Instance {Id}: {text}");
    }

    void PerformReset()
    {
        int winner = _pendingWinner;
        string text = Factions.IsPlayable(winner)
            ? $"{Factions.NameOf(winner)} conquered {Name} on day {Day} of age {Generation}."
            : $"{Name} was reborn on day {Day} of age {Generation}.";
        State.History.Add(new HistoryEntry { Utc = DateTime.UtcNow, Generation = Generation, Text = text });
        if (Factions.IsPlayable(winner)) Server.GrantConquestRewards(this, winner);
        foreach (PlayerEntity p in Players.ToArray())
            Server.ReturnToMenu(p.Session, $"{text} A new age begins.", false);
        State.Generation++;
        State.Seed = RandomSeed();
        State.Tiles.Clear();
        State.Regrow.Clear();
        State.Factions.Clear();
        State.Reputation = null;
        State.Buildings.Clear();
        BuildWorld(false);
        Save();
        Log.Info($"Instance {Id}: reborn (age {Generation}, seed {State.Seed})");
        Server.BroadcastAll(new ChatMsg { Channel = ChatChannel.System, Sender = "", Text = $"{Name} has been reborn. Age {Generation} begins." });
    }

    // ------------------------------------------------------------------ messaging helpers

    void BroadcastNotice(string text, byte kind)
    {
        NoticeMsg m = new() { Kind = kind, Text = text };
        foreach (PlayerEntity p in Players) p.Session.Send(m);
    }

    void BroadcastChat(byte channel, string sender, int senderFaction, string text, int onlyFaction = -1)
    {
        ChatMsg m = new() { Channel = channel, Sender = sender, SenderFaction = (byte)senderFaction, Text = text };
        foreach (PlayerEntity p in Players)
            if (onlyFaction < 0 || p.Faction == onlyFaction) p.Session.Send(m);
    }

    /// <summary>Sends to every player in the same space within 'range' of (x, z), optionally skipping one.</summary>
    void SendNear(Message m, int space, float x, float z, float range, ServerEntity except = null)
    {
        float r2 = range * range;
        foreach (PlayerEntity p in Players)
        {
            ServerEntity eye = (ServerEntity)p.Game?.Cube ?? p;
            if (p == except || eye.Space != space) continue;
            float dx = eye.X - x, dz = eye.Z - z;
            if (dx * dx + dz * dz <= r2) p.Session.Send(m);
        }
    }

    public IEnumerable<string> DescribeFactions()
    {
        for (int f = FactionId.FirstPlayable; f <= FactionId.Hollow; f++)
        {
            if (f == FactionId.Pests) continue;
            FactionRuntime fr = _factions[f];
            int alive = _npcs.Count(n => n.Faction == f && n.Spawn != null);
            bool boss = _npcs.Any(n => n.Faction == f && n.Kind == EntityKind.Boss);
            int total = Layout.Buildings.Count(b => b.Faction == f);
            string state = fr.Eliminated ? "WIPED OUT" : $"{alive} defenders, population {(int)fr.Population}/{_gp.FactionPopulationMax}, buildings {BuildingsStanding(f)}/{total}" + (boss ? ", boss alive" : "");
            if (f == FactionId.Hollow) state = $"{alive} hollowed, king {(boss ? "alive" : "slain")}";
            yield return $"{Factions.NameOf(f)}: {state}";
        }
    }
}
