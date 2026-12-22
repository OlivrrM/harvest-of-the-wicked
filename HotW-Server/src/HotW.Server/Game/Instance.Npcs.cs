using HotW.Server.Core;
using HotW.Server.Data;
using HotW.Server.World;
using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    const float WakeRadius = 44f;
    readonly List<int> _scratchPath = new();

    // ------------------------------------------------------------------ spawning

    public NpcEntity SpawnNpc(ushort type, int faction, float x, float z, SpawnPoint sp)
    {
        EntityTypeDef def = EntityTypes.Get(type);
        if (def == null || def.Kind == EntityKind.Player || def.Kind == EntityKind.LootBag) return null;
        NpcEntity n = new()
        {
            TypeId = type,
            Def = def,
            Kind = def.Kind,
            Faction = def.Faction != 0 ? def.Faction : faction,
            Name = def.Name,
            Level = Math.Max(1, def.Level),
            MaxHp = def.MaxHp,
            Hp = def.MaxHp,
            Radius = def.Radius,
            Spawn = sp,
            HomeX = x,
            HomeZ = z,
            SpawnFlags = (byte)((def.Kind == EntityKind.Boss ? SpawnFlags.Boss : 0) | (def.Role != NpcRole.None ? SpawnFlags.Interactable : 0))
        };
        if (n.IsPest)
        {
            // Deep in the wild, far from any base, the same creatures are older and meaner.
            int bonus = WildLevelBonus(x, z);
            if (bonus > 0)
            {
                n.Level += bonus;
                n.MaxHp = (int)MathF.Round(def.MaxHp * (1f + 0.12f * bonus));
                n.Hp = n.MaxHp;
                n.DamageMult = 1f + 0.08f * bonus;
            }
        }
        n.Sim.X = x;
        n.Sim.Z = z;
        n.Sim.Facing = (float)(_rng.NextDouble() * MathUtil.TwoPi);
        n.Ctx.Map = Map;
        n.Ctx.Faction = n.Faction;
        n.Ctx.Weapon = Items.Get(def.Weapon);
        n.Ctx.MoveSpeed = def.Speed;
        n.Ctx.Radius = def.Radius;
        n.Ctx.HasAmmo = true;
        n.Space = sp != null && sp.BuildingId >= 0 ? sp.BuildingId : SpaceAt(x, z);
        n.NextThink = Time + _rng.NextDouble() * 0.5;
        AddEntity(n);
        if (sp != null) sp.EntityId = n.Id;
        return n;
    }

    /// <summary>Extra levels for creatures far from every faction base (one per 30 tiles past the first 50).</summary>
    int WildLevelBonus(float x, float z)
    {
        float nearest = float.MaxValue;
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            nearest = MathF.Min(nearest, Dist(x, z, Layout.PlayerSpawnX[f], Layout.PlayerSpawnZ[f]));
        if (nearest == float.MaxValue) return 0;
        return Math.Clamp((int)((nearest - 50f) / 30f), 0, 8);
    }

    double RespawnDelay(SpawnPoint sp) => sp.Category switch
    {
        SpawnCategory.Guard => _gp.GuardRespawnSeconds,
        SpawnCategory.Vendor => _gp.VendorRespawnSeconds,
        SpawnCategory.Boss => _gp.BossRespawnSeconds,
        SpawnCategory.HollowBoss => _gp.BossRespawnSeconds,
        SpawnCategory.Hollow => _gp.HollowRespawnSeconds,
        _ => 600
    };

    /// <summary>Spawns the occupant of a spawn point. Respawns of playable factions cost population.</summary>
    bool SpawnFromPoint(SpawnPoint sp, bool free)
    {
        if (!_gp.FactionNpcs && FactionPerson(sp)) return false;
        if (CreatureSpawn(sp) && !CreatureOn(sp.Type)) return false;
        if (sp.BuildingId >= 0)
        {
            BuildingInfo b = Layout.BuildingById(sp.BuildingId);
            if (b == null || b.Destroyed) return false;
        }
        if (sp.Category == SpawnCategory.Cache)
        {
            BuildingInfo cb = sp.BuildingId >= 0 ? Layout.BuildingById(sp.BuildingId) : null;
            int biome = cb != null && cb.OutX >= 0 && cb.OutX < Layout.MainWidth && cb.OutZ >= 0 && cb.OutZ < Map.Height ? Layout.BiomeAt(cb.OutX, cb.OutZ) : 0;
            int level = 3 + (cb != null ? WildLevelBonus(cb.OutX, cb.OutZ) * 3 : 0);
            List<ItemStack> items = Loot.Roll(Loot.Cache, _rng, level, biome, 0, 0);
            LootBagEntity bag = DropBag(sp.X, sp.Z, sp.BuildingId, items, 0, sp);
            sp.EntityId = bag.Id;
            return true;
        }
        if (sp.UsesPopulation)
        {
            FactionRuntime fr = _factions[sp.Faction];
            if (fr.Eliminated) return false;
            int cost = sp.IsBoss ? _gp.BossPopulationCost : 1;
            if (!free)
            {
                if (fr.Population < cost) return false;
                fr.Population -= cost;
                _factionDirty = true;
            }
        }
        return SpawnNpc(sp.Type, sp.Faction, sp.X, sp.Z, sp) != null;
    }

    /// <summary>The creatures GameplayConfig.Creatures lets spawn, by type (built when first needed).</summary>
    HashSet<ushort> _creaturesOn;

    /// <summary>True when an enemy creature of this type may spawn by itself (GameplayConfig.Creatures).</summary>
    bool CreatureOn(ushort type)
    {
        if (_creaturesOn == null)
        {
            _creaturesOn = new HashSet<ushort>();
            foreach (string name in _gp.Creatures ?? new List<string>())
            {
                EntityTypeDef d = EntityTypes.FindByName(name);
                if (d == null) Log.Warn($"Gameplay.Creatures: no creature is called '{name}'.");
                else _creaturesOn.Add(d.Id);
            }
        }
        return _creaturesOn.Contains(type);
    }

    /// <summary>An enemy that spawns by itself (the Hollow's creatures), which GameplayConfig.Creatures must list.</summary>
    static bool CreatureSpawn(SpawnPoint sp) => sp.Category == SpawnCategory.Hollow || sp.Category == SpawnCategory.HollowBoss;

    /// <summary>One of a playable faction's people (a guard, vendor or boss), which GameplayConfig.FactionNpcs can turn off.</summary>
    static bool FactionPerson(SpawnPoint sp) =>
        Factions.IsPlayable(sp.Faction) &&
        (sp.Category == SpawnCategory.Guard || sp.Category == SpawnCategory.Vendor || sp.Category == SpawnCategory.Boss);

    void TickRespawns()
    {
        foreach (SpawnPoint sp in Layout.Spawns)
        {
            if (sp.EntityId != 0 || Time < sp.RespawnAt) continue;
            if (IsEliminated(sp.Faction)) continue;
            if (!SpawnFromPoint(sp, false)) sp.RespawnAt = Time + 10;
            else if (sp.IsBoss) BroadcastNotice($"{EntityTypes.Get(sp.Type).Name} has returned.", NoticeKind.Warning);
        }
    }

    /// <summary>
    /// Factions regrow their population over time, quickly once no player of another faction has hurt their people
    /// or buildings for a while, slowly while they are under attack. Pests do not count as an attack, so a faction
    /// is never worn down to nothing by pests alone.
    /// </summary>
    void TickPopulation()
    {
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
        {
            FactionRuntime fr = _factions[f];
            if (fr.Eliminated) continue;
            // With every building in ruins there is nowhere to raise new people.
            if (BuildingsStanding(f) == 0) continue;
            bool peaceful = Time - fr.LastAttackedAt >= _gp.PopulationPeaceSeconds;
            float seconds = peaceful ? _gp.PeacefulPopulationRegenSeconds : _gp.PopulationRegenSeconds;
            float regen = seconds > 0 ? 1f / seconds : 0f;
            float before = fr.Population;
            fr.Population = Math.Min(_gp.FactionPopulationMax, fr.Population + regen);
            if ((int)before != (int)fr.Population) _factionDirty = true;
        }
    }

    // ------------------------------------------------------------------ factions

    FactionStateMsg BuildFactionState()
    {
        FactionStateMsg m = new() { AliveMask = AliveMask };
        for (int f = 0; f < FactionId.Count; f++) m.Population[f] = (int)_factions[f].Population;
        foreach (NpcEntity n in _npcs)
            if (n.Kind == EntityKind.Boss && n.Faction >= 0 && n.Faction < FactionId.Count) m.BossAlive[n.Faction] = true;
        foreach (BuildingInfo b in Layout.Buildings)
        {
            if (b.Faction >= FactionId.Count) continue;
            if (m.BuildingsTotal[b.Faction] < 255) m.BuildingsTotal[b.Faction]++;
            if (!b.Destroyed && m.BuildingsStanding[b.Faction] < 255) m.BuildingsStanding[b.Faction]++;
        }
        return m;
    }

    /// <summary>How many of a faction's buildings are standing (not in ruins).</summary>
    public int BuildingsStanding(int faction)
    {
        int n = 0;
        foreach (BuildingInfo b in Layout.Buildings)
            if (b.Faction == faction && !b.Destroyed) n++;
        return n;
    }

    /// <summary>
    /// A faction is wiped out once all of its buildings are destroyed and its population is gone: nothing left in
    /// its pool to raise new people and none of its people alive. Buildings rebuild after a while
    /// (BuildingRebuildSeconds), so they have to be down at the same time.
    /// </summary>
    void CheckEliminations()
    {
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
        {
            FactionRuntime fr = _factions[f];
            if (fr.Eliminated || fr.Population >= 1f || BuildingsStanding(f) > 0) continue;
            bool anyAlive = false;
            foreach (NpcEntity n in _npcs)
            {
                if (n.Faction == f && n.Spawn != null && n.Alive)
                {
                    anyAlive = true;
                    break;
                }
            }
            if (!anyAlive) Eliminate(f);
            if (RemainingFactions <= 1) break;
        }
    }

    /// <summary>
    /// Admin test of the elimination rule: destroys every building of a faction and empties its population pool;
    /// with people, also kills all of its people, which should wipe it out.
    /// </summary>
    public string Ruin(int f, bool people)
    {
        foreach (BuildingInfo b in Layout.Buildings)
            if (b.Faction == f && !b.Destroyed) DestroyBuilding(b, null);
        _factions[f].Population = 0;
        _factionDirty = true;
        if (people)
            foreach (NpcEntity n in _npcs.Where(n => n.Faction == f && n.Alive).ToList())
                Kill(n, null, -1);
        _eliminationCheck = true;
        int alive = _npcs.Count(n => n.Faction == f && n.Spawn != null && n.Alive);
        return $"{Factions.NameOf(f)}: buildings {BuildingsStanding(f)} standing, population 0, {alive} people alive.";
    }

    /// <summary>Wipes a faction out: nobody may play it in this instance any more, and the rotation skips it.</summary>
    public void Eliminate(int f)
    {
        if (!Factions.IsPlayable(f) || _factions[f].Eliminated) return;
        _factions[f].Eliminated = true;
        _factions[f].Population = 0;
        _factionDirty = true;
        foreach (NpcEntity n in _npcs.Where(n => n.Faction == f).ToList())
        {
            n.Alive = false;
            if (n.Spawn != null) n.Spawn.EntityId = 0;
            RemoveEntity(n, DespawnReason.Died);
        }
        string text = $"{Factions.NameOf(f)} have been wiped out of {Name}! Their characters can no longer be played here.";
        BroadcastNotice(text, NoticeKind.Broadcast);
        Server.BroadcastAll(new ChatMsg { Channel = ChatChannel.System, Sender = "", Text = text });
        State.History.Add(new HistoryEntry { Utc = DateTime.UtcNow, Generation = Generation, Text = $"{Factions.NameOf(f)} were wiped out on day {Day}." });
        Log.Info($"Instance {Id}: {text}");
        foreach (PlayerEntity p in Players.Where(p => p.Faction == f).ToList())
            Server.ReturnToMenu(p.Session, $"{Factions.NameOf(f)} have been wiped out. Your rotation moves on to the next faction.", true);
        int remaining = RemainingFactions;
        if (remaining == 1)
        {
            for (int w = FactionId.FirstPlayable; w <= FactionId.LastPlayable; w++)
                if (!_factions[w].Eliminated) ScheduleReset(w);
        }
    }

    // ------------------------------------------------------------------ pests

    void TickPests()
    {
        int pests = 0;
        foreach (NpcEntity n in _npcs) if (n.IsPest) pests++;

        // Despawn pests nobody is near, and night creatures once day breaks (when unobserved).
        bool night = IsNight, fullMoon = IsFullMoon;
        foreach (NpcEntity n in _npcs.Where(n => n.IsPest).ToList())
        {
            float nearest = NearestPlayerDistance(n);
            bool outOfTime = (n.Def.NightOnly && !night) || (n.Def.FullMoonOnly && !fullMoon);
            if (nearest > 52f || (outOfTime && nearest > 22f))
            {
                if (n.FarSince < 0) n.FarSince = Time;
                if (Time - n.FarSince > (outOfTime ? 3 : 20))
                {
                    RemoveEntity(n, DespawnReason.Removed);
                    pests--;
                }
            }
            else
            {
                n.FarSince = -1;
            }
        }

        // Only the creatures GameplayConfig.Creatures lists spawn; with none listed, no pests at all.
        CreatureOn(0);
        if (_creaturesOn.Count == 0) return;
        int perPlayer = fullMoon ? _gp.PestsPerPlayerFullMoon : night ? _gp.PestsPerPlayerNight : _gp.PestsPerPlayerDay;
        int outdoors = 0;
        foreach (PlayerEntity p in Players) if (p.Space < 0 && p.Alive) outdoors++;
        int target = Math.Min(_gp.MaxPestsPerInstance, outdoors * perPlayer);
        int attempts = 0;
        while (pests < target && attempts++ < 12)
        {
            PlayerEntity anchor = Players[_rng.Next(Players.Count)];
            if (anchor.Space >= 0 || !anchor.Alive) continue;
            // Count pests already near this player so they spread out between players.
            int near = 0;
            QueryNear(anchor.X, anchor.Z, 34f, _query);
            foreach (ServerEntity e in _query) if (e is NpcEntity pn && pn.IsPest) near++;
            if (near >= perPlayer) continue;
            float a = (float)(_rng.NextDouble() * MathUtil.TwoPi);
            float d = 17f + (float)_rng.NextDouble() * 12f;
            float x = anchor.X + MathF.Cos(a) * d, z = anchor.Z + MathF.Sin(a) * d;
            if (!CanSpawnPestAt(x, z, _gp.PestBaseBuffer)) continue;
            ushort type = PickPest(Layout.BiomeAt((int)x, (int)z), night, fullMoon);
            // Picks of creatures that are switched off are tried again a few times, so the ones that are on keep
            // roughly their usual numbers.
            for (int retry = 0; retry < 8 && !CreatureOn(type); retry++) type = PickPest(Layout.BiomeAt((int)x, (int)z), night, fullMoon);
            if (!CreatureOn(type)) continue;
            EntityTypeDef pd = EntityTypes.Get(type);
            // Full-moon creatures keep much further from the bases than ordinary pests.
            float buffer = PestBaseBuffer(pd);
            if (!CanSpawnPestAt(x, z, buffer)) continue;
            bool packs = pd != null && (pd.PestSlot == EntityTypes.PestSlotDayLow || pd.PestSlot == EntityTypes.PestSlotNightLow ||
                                        type == EntityTypes.Rat || type == EntityTypes.Bat);
            int pack = packs ? _rng.Next(1, 4) : 1;
            for (int k = 0; k < pack && pests < target; k++)
            {
                float px = x + (float)(_rng.NextDouble() - 0.5) * 2f, pz = z + (float)(_rng.NextDouble() - 0.5) * 2f;
                if (!CanSpawnPestAt(px, pz, buffer)) continue;
                SpawnNpc(type, FactionId.Pests, px, pz, null);
                pests++;
            }
        }
    }

    /// <summary>
    /// Each biome has its own pests: a small and a mid-sized creature by day, two by night and one under the full
    /// moon. The Hollow's blight keeps the old creatures.
    /// </summary>
    ushort PickPest(int biome, bool night, bool fullMoon)
    {
        if (Factions.IsPlayable(biome))
        {
            int slot;
            int roll = _rng.Next(100);
            if (!night) slot = roll < 70 ? EntityTypes.PestSlotDayLow : EntityTypes.PestSlotDayMid;
            else if (fullMoon && roll < 22) slot = EntityTypes.PestSlotMoon;
            else
            {
                roll = _rng.Next(100);
                slot = roll < 30 ? EntityTypes.PestSlotDayLow : roll < 52 ? EntityTypes.PestSlotDayMid :
                    roll < 78 ? EntityTypes.PestSlotNightLow : EntityTypes.PestSlotNightMid;
            }
            ushort type = EntityTypes.BiomePest(biome, slot);
            if (EntityTypes.Get(type) != null) return type;
        }
        return PickHollowPest(night, fullMoon);
    }

    ushort PickHollowPest(bool night, bool fullMoon)
    {
        int r = _rng.Next(100);
        if (!night) return EntityTypes.Rat;
        if (fullMoon)
        {
            if (r < 12) return EntityTypes.Werewolf;
            if (r < 22) return EntityTypes.MoonWitch;
            r = _rng.Next(100);
        }
        if (r < 22) return EntityTypes.Rat;
        if (r < 50) return EntityTypes.Bat;
        if (r < 78) return EntityTypes.Ghoul;
        return EntityTypes.Wisp;
    }

    bool CanSpawnPestAt(float x, float z, float baseBuffer)
    {
        int tx = (int)MathF.Floor(x), tz = (int)MathF.Floor(z);
        if (tx < 4 || tz < 4 || tx >= Layout.MainWidth - 4 || tz >= Map.Height - 4) return false;
        if (Map.BlockAt(tx, tz) != BlockType.None || Collision.Overlaps(Map, x, z, 0.45f, FactionId.Pests)) return false;
        ZoneInfo zone = Layout.ZoneAt(tx, tz);
        if (zone != null) return false;
        if (DistanceToFactionBase(x, z) < baseBuffer) return false;
        foreach (PlayerEntity p in Players)
            if (p.Space < 0 && Dist(p.X, p.Z, x, z) < 14f) return false;
        return true;
    }

    static bool IsMoonPest(EntityTypeDef d) => d != null && (d.FullMoonOnly || d.PestSlot == EntityTypes.PestSlotMoon);

    /// <summary>How far from faction bases a pest of this kind may spawn.</summary>
    float PestBaseBuffer(EntityTypeDef d) => IsMoonPest(d) ? _gp.MoonPestBaseBuffer : _gp.PestBaseBuffer;

    /// <summary>
    /// Pests never hunt anyone inside a faction base; full-moon creatures give up even further out. Standing in
    /// your base is safe from pests.
    /// </summary>
    float PestKeepOut(NpcEntity n) => IsMoonPest(n.Def) ? _gp.PestBaseBuffer : 0f;

    bool PestMayHunt(NpcEntity n, ServerEntity t) => !n.IsPest || t.Space >= 0 || DistanceToFactionBase(t.X, t.Z) > PestKeepOut(n);

    /// <summary>Distance from a point to the nearest faction base (0 inside one). centre = the middle of that base.</summary>
    float DistanceToFactionBase(float x, float z) => DistanceToFactionBase(x, z, out _, out _);

    float DistanceToFactionBase(float x, float z, out float centreX, out float centreZ)
    {
        float best = float.MaxValue;
        centreX = centreZ = 0f;
        foreach (ZoneInfo zone in Layout.Zones)
        {
            if (zone.Kind != ZoneKind.FactionBase) continue;
            float dx = MathF.Max(0f, MathF.Max(zone.X - x, x - (zone.X + zone.W)));
            float dz = MathF.Max(0f, MathF.Max(zone.Z - z, z - (zone.Z + zone.H)));
            float d = MathF.Sqrt(dx * dx + dz * dz);
            if (d >= best) continue;
            best = d;
            centreX = zone.X + zone.W * 0.5f;
            centreZ = zone.Z + zone.H * 0.5f;
        }
        return best;
    }

    float NearestPlayerDistance(ServerEntity e)
    {
        float best = float.MaxValue;
        foreach (PlayerEntity p in Players)
        {
            if (p.Space != e.Space) continue;
            float d = Dist(p, e);
            if (d < best) best = d;
        }
        return best;
    }

    // ------------------------------------------------------------------ AI

    void TickNpcs(float dt)
    {
        _iter.Clear();
        foreach (NpcEntity n in _npcs) _iter.Add(n);
        foreach (ServerEntity e in _iter)
        {
            NpcEntity n = (NpcEntity)e;
            if (n.Removed || !n.Alive) continue;
            if (Time >= n.NextThink) Think(n);
            if (n.Asleep) continue;
            BuildInput(n);
            float ox = n.X, oz = n.Z;
            n.Events.Clear();
            n.Ctx.MoveSpeed = n.Def.Speed * (n.SlowTimer > 0f ? Balance.OrbSlowMultiplier : 1f);
            PlayerSim.Step(ref n.Sim, n.Input, n.Ctx, dt, n.Events);
            HandleSimEvents(n, ox, oz);
            if (!n.Removed) _grid.Update(n);
        }
    }

    ServerEntity Target(NpcEntity n)
    {
        if (n.TargetId == 0) return null;
        if (!Entities.TryGetValue(n.TargetId, out ServerEntity t) || !t.Targetable || t.Space != n.Space) return null;
        return t;
    }

    void Think(NpcEntity n)
    {
        n.NextThink = Time + 0.25 + _rng.NextDouble() * 0.2;
        bool awake = false;
        foreach (PlayerEntity p in Players)
        {
            if (p.Space == n.Space && MathF.Abs(p.X - n.X) < WakeRadius && MathF.Abs(p.Z - n.Z) < WakeRadius)
            {
                awake = true;
                break;
            }
        }
        if (!awake && n.TargetId == 0)
        {
            if (!n.Asleep)
            {
                n.Asleep = true;
                n.Input = default;
                n.Sim.Flags = 0;
            }
            n.NextThink = Time + 1.0 + _rng.NextDouble();
            return;
        }
        n.Asleep = false;

        // Forget stale grudges.
        if (n.Aggro.Count > 0)
        {
            List<int> stale = null;
            foreach (KeyValuePair<int, double> kv in n.Aggro)
                if (Time - kv.Value > 25 || !Entities.ContainsKey(kv.Key)) (stale ??= new List<int>()).Add(kv.Key);
            if (stale != null) foreach (int id in stale) n.Aggro.Remove(id);
        }

        float homeDist = Dist(n.X, n.Z, n.HomeX, n.HomeZ);
        if (n.State == AiState.Return)
        {
            if (n.LastDamagedAt > n.ReturnStartedAt)
            {
                // Shot on the way home: it turns and fights again.
                n.State = AiState.Idle;
                n.Path.Clear();
            }
            else if (homeDist < 1.2f)
            {
                n.State = AiState.Idle;
                n.Path.Clear();
            }
            else
            {
                PlanPath(n, n.HomeX, n.HomeZ);
                return;
            }
        }

        // Players may kite an enemy as far from home as they like. Once they stop hurting it for a while it gives up,
        // runs home and heals quickly on the way.
        ServerEntity target = Target(n);
        float leash = n.IsPest ? 60f : n.Def.Leash;
        bool beyondLeash = !n.IsPest && homeDist > leash;
        bool inFight = Time - n.LastDamagedAt <= Balance.NpcDisengageSeconds;
        bool givesUp = beyondLeash && !inFight;
        if (target != null)
        {
            float d = Dist(n, target);
            float sight = n.Def.Sight * (inFight && n.Aggro.ContainsKey(target.Id) ? 3f : 1.8f);
            if (!IsHostileTo(n, target) || d > sight || givesUp || !PestMayHunt(n, target))
                target = null;
        }
        if (target == null && beyondLeash && inFight) target = FindTarget(n);
        if (target == null && !n.IsStatic && beyondLeash)
        {
            n.TargetId = 0;
            n.Aggro.Clear();
            n.State = AiState.Return;
            n.ReturnStartedAt = Time;
            n.WantsCast = false;
            PlanPath(n, n.HomeX, n.HomeZ);
            return;
        }
        if (target == null) target = FindTarget(n);
        if (target == null && n.TargetId != 0 && n.IsPest)
        {
            // Pests settle wherever they lost their prey.
            n.HomeX = n.X;
            n.HomeZ = n.Z;
        }
        n.TargetId = target != null ? target.Id : 0;
        n.State = target != null ? AiState.Chase : AiState.Idle;

        if (target == null && n.IsPest && n.Space < 0)
        {
            // A pest that strayed into (or too near) a faction base heads back out into the wild.
            float keepOut = PestKeepOut(n);
            float baseDist = DistanceToFactionBase(n.X, n.Z, out float bcx, out float bcz);
            if (baseDist <= keepOut + 1f)
            {
                float ax = n.X - bcx, az = n.Z - bcz;
                float al = MathF.Max(0.01f, MathF.Sqrt(ax * ax + az * az));
                n.WanderX = n.X + ax / al * 10f;
                n.WanderZ = n.Z + az / al * 10f;
                n.HasWander = true;
                n.HomeX = n.WanderX;
                n.HomeZ = n.WanderZ;
                n.NextWander = Time + 4;
                n.Path.Clear();
                PlanPath(n, n.WanderX, n.WanderZ);
                return;
            }
        }

        if (target != null)
        {
            ItemDef w = n.Ctx.Weapon;
            if (Time >= n.NextAttackDecision)
            {
                n.WantsCast = w != null && w.Weapon == WeaponType.Orb && _rng.NextDouble() < n.Def.CastPreference;
                n.NextAttackDecision = Time + (n.WantsCast ? 2.5 + w.CastTime : 1.2 + _rng.NextDouble());
                n.AimError = (float)((_rng.NextDouble() - 0.5) * 0.12);
            }
            if (!n.IsStatic) PlanPath(n, target.X, target.Z);
            return;
        }

        n.WantsCast = false;
        if (!n.IsStatic && n.Spawn != null && n.Spawn.WanderRadius > 0f && Time >= n.NextWander && !n.HasWander)
        {
            n.NextWander = Time + 3 + _rng.NextDouble() * 5;
            float a = (float)(_rng.NextDouble() * MathUtil.TwoPi);
            float r = (float)_rng.NextDouble() * n.Spawn.WanderRadius;
            float wx = n.HomeX + MathF.Cos(a) * r, wz = n.HomeZ + MathF.Sin(a) * r;
            if (!Collision.Overlaps(Map, wx, wz, n.Radius, n.Faction) && SpaceAt(wx, wz) == n.Space)
            {
                n.WanderX = wx;
                n.WanderZ = wz;
                n.HasWander = true;
                n.Path.Clear();
            }
        }
        else if (n.IsPest && !n.HasWander && Time >= n.NextWander)
        {
            n.NextWander = Time + 4 + _rng.NextDouble() * 6;
            float a = (float)(_rng.NextDouble() * MathUtil.TwoPi);
            float wx = n.X + MathF.Cos(a) * 5f, wz = n.Z + MathF.Sin(a) * 5f;
            if (!Collision.Overlaps(Map, wx, wz, n.Radius, n.Faction) && DistanceToFactionBase(wx, wz) > PestKeepOut(n) + 2f)
            {
                n.WanderX = wx;
                n.WanderZ = wz;
                n.HasWander = true;
                n.Path.Clear();
            }
        }
    }

    ServerEntity FindTarget(NpcEntity n)
    {
        ServerEntity best = null;
        float bestD = float.MaxValue;
        // Whoever attacked us comes first.
        foreach (KeyValuePair<int, double> kv in n.Aggro)
        {
            if (!Entities.TryGetValue(kv.Key, out ServerEntity t) || !t.Targetable || t.Space != n.Space) continue;
            if (!PestMayHunt(n, t)) continue;
            float d = Dist(n, t);
            // Someone shooting at it from afar is still worth chasing.
            float reach = n.Def.Sight * (Time - kv.Value <= Balance.NpcDisengageSeconds ? 3f : 1.6f);
            if (d > reach || d >= bestD) continue;
            best = t;
            bestD = d;
        }
        if (best != null) return best;
        QueryNear(n.X, n.Z, n.Def.Sight, _query);
        foreach (ServerEntity t in _query)
        {
            if (t == n || !t.Targetable || t.Space != n.Space || t.Invulnerable) continue;
            if (!IsHostileTo(n, t) || !PestMayHunt(n, t)) continue;
            float d = Dist(n, t);
            if (d >= bestD || !LineOfSight(n.X, n.Z, t.X, t.Z)) continue;
            best = t;
            bestD = d;
        }
        return best;
    }

    /// <summary>Walks straight at the goal when nothing is in the way, otherwise plans an A* route.</summary>
    void PlanPath(NpcEntity n, float gx, float gz)
    {
        if (WalkLineClear(n, gx, gz))
        {
            n.Path.Clear();
            n.PathIndex = 0;
            return;
        }
        int gtx = (int)MathF.Floor(gx), gtz = (int)MathF.Floor(gz);
        bool stuck = Dist(n.X, n.Z, n.ProgressX, n.ProgressZ) < 0.3f && Time >= n.ProgressCheckAt;
        if (Time >= n.ProgressCheckAt)
        {
            n.ProgressX = n.X;
            n.ProgressZ = n.Z;
            n.ProgressCheckAt = Time + 1.2;
        }
        bool goalMoved = Math.Abs(gtx - n.PathGoalX) > 2 || Math.Abs(gtz - n.PathGoalZ) > 2;
        bool needPath = n.Path.Count == 0 || n.PathIndex >= n.Path.Count || goalMoved || stuck;
        if (!needPath || Time < n.NextPathAt) return;
        n.NextPathAt = Time + 0.8 + _rng.NextDouble() * 0.4;
        int sx = (int)MathF.Floor(n.X), sz = (int)MathF.Floor(n.Z);
        bool found = _pathfinder.Find(sx, sz, gtx, gtz, n.Faction, n.IsPest, 1600, _scratchPath);
        n.Path.Clear();
        n.PathIndex = 0;
        n.PathGoalX = gtx;
        n.PathGoalZ = gtz;
        if (found) n.Path.AddRange(_scratchPath);
    }

    bool WalkLineClear(NpcEntity n, float gx, float gz)
    {
        float dx = gx - n.X, dz = gz - n.Z;
        float d = MathF.Sqrt(dx * dx + dz * dz);
        if (d < 0.5f) return true;
        int steps = (int)(d / 0.4f) + 1;
        float r = n.Radius * 0.9f;
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            if (Collision.Overlaps(Map, n.X + dx * t, n.Z + dz * t, r, n.Faction)) return false;
        }
        return true;
    }

    /// <summary>Direction to walk toward a goal (following the planned path when there is one).</summary>
    bool Steer(NpcEntity n, float gx, float gz, out float mx, out float mz, out int doorX, out int doorZ)
    {
        doorX = int.MinValue;
        doorZ = 0;
        float tx = gx, tz = gz;
        while (n.PathIndex < n.Path.Count)
        {
            int idx = n.Path[n.PathIndex];
            float wx = idx % Map.Width + 0.5f, wz = idx / Map.Width + 0.5f;
            if (Dist(n.X, n.Z, wx, wz) < 0.4f)
            {
                n.PathIndex++;
                continue;
            }
            int ix = idx % Map.Width, iz = idx / Map.Width;
            if (Map.BlockAt(ix, iz) == BlockType.Door && Map.BlocksMovement(ix, iz, n.Faction))
            {
                doorX = ix;
                doorZ = iz;
            }
            tx = wx;
            tz = wz;
            break;
        }
        float dx = tx - n.X, dz = tz - n.Z;
        float d = MathF.Sqrt(dx * dx + dz * dz);
        if (d < 0.05f)
        {
            mx = mz = 0f;
            return false;
        }
        mx = dx / d;
        mz = dz / d;
        return true;
    }

    void BuildInput(NpcEntity n)
    {
        float mx = 0f, mz = 0f;
        float aim = n.Sim.Facing;
        byte buttons = 0;
        ItemDef w = n.Ctx.Weapon;
        ServerEntity t = n.State == AiState.Chase ? Target(n) : null;

        if (t != null && w != null)
        {
            float dx = t.X - n.X, dz = t.Z - n.Z;
            float d = MathF.Sqrt(dx * dx + dz * dz);
            aim = MathF.Atan2(dz, dx);
            bool los = d < 1.2f || LineOfSight(n.X, n.Z, t.X, t.Z);
            float desired = w.Weapon switch
            {
                WeaponType.Melee => w.Range * 0.7f + t.Radius,
                WeaponType.Firearm => w.Range * 0.55f,
                _ => w.Range * 0.6f
            };
            bool move = !n.IsStatic && (d > desired || !los);
            if (move && Steer(n, t.X, t.Z, out float sx, out float sz, out int doorX, out int doorZ))
            {
                if (doorX != int.MinValue && Dist(n.X, n.Z, doorX + 0.5f, doorZ + 0.5f) < w.Range + 0.6f)
                {
                    // A door stands between us and our prey: break it down.
                    aim = MathF.Atan2(doorZ + 0.5f - n.Z, doorX + 0.5f - n.X);
                    buttons |= PlayerInput.Primary;
                }
                else
                {
                    mx = sx;
                    mz = sz;
                }
            }
            if (los)
            {
                switch (w.Weapon)
                {
                    case WeaponType.Melee:
                        if (d <= w.Range + t.Radius + 0.15f) buttons |= PlayerInput.Primary;
                        if (w.Tier > 1 && d > 2.5f && d < 6.5f && Time >= n.DashReadyAt && _rng.NextDouble() < 0.04)
                        {
                            buttons |= PlayerInput.Secondary;
                            n.DashReadyAt = Time + 3 + _rng.NextDouble() * 2;
                        }
                        break;
                    case WeaponType.Firearm:
                        aim += n.AimError;
                        if (d <= w.Range * 0.95f) buttons |= PlayerInput.Primary;
                        break;
                    case WeaponType.Orb:
                        aim += n.AimError * 0.5f;
                        if (d <= w.Range * 0.95f)
                        {
                            if (n.WantsCast)
                            {
                                buttons |= PlayerInput.Secondary;
                                mx = mz = 0f; // casting needs standing still
                            }
                            else
                            {
                                buttons |= PlayerInput.Primary;
                            }
                        }
                        break;
                }
            }
        }
        else if (n.State == AiState.Return)
        {
            if (Steer(n, n.HomeX, n.HomeZ, out float sx, out float sz, out _, out _))
            {
                mx = sx;
                mz = sz;
            }
        }
        else if (n.HasWander)
        {
            if (Dist(n.X, n.Z, n.WanderX, n.WanderZ) < 0.4f || !Steer(n, n.WanderX, n.WanderZ, out float sx, out float sz, out _, out _))
            {
                n.HasWander = false;
            }
            else
            {
                mx = sx * 0.55f;
                mz = sz * 0.55f;
            }
        }

        PlayerInput input = default;
        input.MoveX = MathUtil.QuantizeAxis(mx);
        input.MoveZ = MathUtil.QuantizeAxis(mz);
        input.Aim = MathUtil.QuantizeAngle(aim);
        input.Buttons = buttons;
        n.Input = input;
    }
}
