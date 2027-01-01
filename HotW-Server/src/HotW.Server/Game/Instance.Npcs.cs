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
        bool varyingSize = def.VariesInSize;
        def = def.RollSpawn(_rng);
        if (def.RadiusTo > 0 && Collision.Overlaps(Map, x, z, def.Radius, def.Faction != 0 ? def.Faction : faction)) return null;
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
            SpawnFlags = (byte)((varyingSize ? SpawnFlags.CustomSize : 0) | (def.Kind == EntityKind.Boss ? SpawnFlags.Boss : 0) | (def.Role != NpcRole.None ? SpawnFlags.Interactable : 0))
        };
        if (n.IsPest)
        {
            // Deep in the wild, far from any base, the same creatures are older and meaner.
            int bonus = WildLevelBonus(x, z);
            if (bonus > 0)
            {
                // Explicit level and HP ranges already define the final bounds. Keep legacy scaling for fixed fields.
                if (def.LevelTo == 0) n.Level += bonus;
                if (def.MaxHpTo == 0) n.MaxHp = (int)MathF.Round(def.MaxHp * (1f + 0.12f * bonus));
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
        n.Magazine = n.Ctx.Weapon?.AmmoCapacity ?? 0;
        n.Space = sp != null && sp.BuildingId >= 0 ? sp.BuildingId : SpaceAt(x, z);
        if (type == EntityTypes.WashedLarvae && !PlaceLarva(n)) return null;
        if (type == EntityTypes.MillHand) n.NextVisit = Time + 24;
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
        SpawnCategory.StrayDog => 60,
        SpawnCategory.Resident => 90,
        _ => 600
    };

    /// <summary>Spawns the occupant of a spawn point. Respawns of playable factions cost population.</summary>
    bool SpawnFromPoint(SpawnPoint sp, bool free)
    {
        if (!_gp.FactionNpcs && FactionPerson(sp)) return false;
        if (CreatureSpawn(sp) && !CreatureOn(sp.Type)) return false;
        // A player's construction may now occupy this point. Retry without digging through it.
        float spawnX = sp.X, spawnZ = sp.Z;
        if (sp.Category == SpawnCategory.StrayDog)
        {
            for(int i=0;i<=20;i++)
            {
                spawnX=sp.X+(i==20?0:_rng.Next(-3,4));
                spawnZ=sp.Z+(i==20?0:_rng.Next(-3,4));
                if(ResidentStop(spawnX,spawnZ) && !Collision.Overlaps(Map,spawnX,spawnZ,EntityTypes.Get(sp.Type).Radius,sp.Faction)
                    && !Layout.Buildings.Any(b=>b.OutX==(int)spawnX && b.OutZ==(int)spawnZ))break;
                if(i==20)return false;
            }
        }
        if (sp.Category == SpawnCategory.Resident)
        {
            if (!free && BuildingsStanding(sp.Faction) == 0) return false;
            if (sp.BuildingId < 0 && !FindStop(sp.X, sp.Z, (sp.Index & 1) == 0 ? 1 : -1, out spawnX, out spawnZ)) return false;
        }
        if (sp.BuildingId >= 0)
        {
            BuildingInfo b = Layout.BuildingById(sp.BuildingId);
            if (b == null || b.Destroyed) return false;
        }
        if (sp.Category == SpawnCategory.Cache)
        {
            List<ItemStack> items = Loot.Roll(_rng, LootTables.Cache);
            if (items.Count == 0)
            {
                // A failed cache roll waits for the next cycle without creating an empty bag.
                sp.RespawnAt = LootTables.Cache == null ? double.MaxValue : Time + RespawnDelay(sp);
                return true;
            }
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
        return SpawnNpc(sp.Type, sp.Faction, spawnX, spawnZ, sp) != null;
    }

    /// <summary>The creatures GameplayConfig.Creatures lets spawn, by type (built when first needed).</summary>
    HashSet<ushort> _creaturesOn;
    bool _wildPestsOn;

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
                else
                {
                    _creaturesOn.Add(d.Id);
                    if (d.Kind == EntityKind.Pest) _wildPestsOn = true;
                }
            }
        }
        return _creaturesOn.Contains(type);
    }

    /// <summary>A naturally occurring creature, which GameplayConfig.Creatures must list.</summary>
    static bool CreatureSpawn(SpawnPoint sp) => sp.Category == SpawnCategory.StrayDog ||
        sp.Category == SpawnCategory.Hollow || sp.Category == SpawnCategory.HollowBoss;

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
        if (!_wildPestsOn) return;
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
            if (pd.Biome != 0 && pd.Biome != Layout.BiomeAt((int)x, (int)z)) continue;
            // Full-moon creatures keep much further from the bases than ordinary pests.
            float buffer = PestBaseBuffer(pd);
            if (!CanSpawnPestAt(x, z, buffer)) continue;
            bool packs = pd != null && (pd.PestSlot == EntityTypes.PestSlotDayLow || pd.PestSlot == EntityTypes.PestSlotNightLow ||
                                        type == EntityTypes.Rat || type == EntityTypes.Bat);
            int pack = packs ? _rng.Next(1, type == EntityTypes.Rat ? 3 : 4) : 1;
            for (int k = 0; k < pack && pests < target; k++)
            {
                float px = x + (float)(_rng.NextDouble() - 0.5) * 2f, pz = z + (float)(_rng.NextDouble() - 0.5) * 2f;
                if (pd.Biome != 0 && pd.Biome != Layout.BiomeAt((int)px,(int)pz)) continue;
                if (!CanSpawnPestAt(px, pz, buffer)) continue;
                if (type == EntityTypes.DitchHeron && !FindHeronBank(ref px, ref pz, pd.Biome, buffer)) continue;
                if (SpawnNpc(type, FactionId.Pests, px, pz, null) != null) pests++;
            }
        }
    }

    /// <summary>
    /// Each biome has its own pests: a small and a mid-sized creature by day, two by night and one under the full
    /// moon. The Hollow's blight keeps the old creatures.
    /// </summary>
    ushort PickPest(int biome, bool night, bool fullMoon)
    {
        EntityTypeDef larva = EntityTypes.Get(EntityTypes.WashedLarvae);
        if (CreatureOn(larva.Id) && (larva.Biome == 0 || larva.Biome == biome) &&
            (!larva.NightOnly || night) && (!larva.FullMoonOnly || fullMoon) && _rng.Next(100)<6)
            return larva.Id;
        // Custom pests still require explicit enablement in Gameplay.Creatures.
        int eligible = 0;
        ushort candidate = 0;
        foreach (ushort id in _creaturesOn)
        {
            if (id < EntityTypes.FirstDesign && id != EntityTypes.Maggot && id != EntityTypes.DitchHeron && id != EntityTypes.Rat) continue;
            EntityTypeDef d = EntityTypes.Get(id);
            if (d.Kind != EntityKind.Pest || (d.Biome != 0 && d.Biome != biome) ||
                (d.NightOnly && !night) || (d.FullMoonOnly && !fullMoon)) continue;
            if (_rng.Next(++eligible) == 0) candidate = id;
        }
        if (eligible > 0 && _rng.Next(eligible + 3) < eligible) return candidate;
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
            if (eligible > 0 && !CreatureOn(type)) return candidate;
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

    // Prefer a dry bank, but allow occasional sightings in scrub on drier maps.
    bool FindHeronBank(ref float x, ref float z, int biome, float buffer)
    {
        for (int radius = 0; radius <= 5; radius++)
        for (int i = -radius; i <= radius; i++)
        for (int j = -radius; j <= radius; j++)
        {
            if (Math.Max(Math.Abs(i), Math.Abs(j)) != radius) continue;
            int a = (int)x + i, b = (int)z + j;
            if (Map.GroundAt(a,b) == GroundType.Water ||
                (Map.GroundAt(a+1,b) != GroundType.Water && Map.GroundAt(a-1,b) != GroundType.Water &&
                 Map.GroundAt(a,b+1) != GroundType.Water && Map.GroundAt(a,b-1) != GroundType.Water)) continue;
            if (biome != 0 && Layout.BiomeAt(a,b) != biome || !CanSpawnPestAt(a+.5f,b+.5f,buffer)) continue;
            x = a + .5f; z = b + .5f;
            return true;
        }
        return !Map.Wading(x,z) && _rng.Next(3) == 0;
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
            bool afraid = n.FearUntil > Time;
            bool controlled = afraid || n.BlindUntil > Time;
            if (n.TargetId != 0 && Entities.TryGetValue(n.TargetId, out var quarry) && !Detects(n,quarry))
                LoseTarget(n);
            if (!controlled && n.Windup == null && Time >= n.NextThink) Think(n);
            if (n.Asleep) continue;
            if (n.Ctx.Weapon?.Weapon == WeaponType.Firearm) TickNpcMagazine(n, dt);
            bool committed = n.Windup != null || Time < n.RecoveryUntil;
            if (committed) n.Input = default;
            else if (controlled) DisorientedInput(n, afraid);
            else BuildInput(n);
            float ox = n.X, oz = n.Z;
            n.Events.Clear();
            n.Ctx.MoveSpeed = (afraid ? MathF.Max(n.Def.Speed, Balance.PlayerSpeed) * Balance.FearSpeed : n.Def.Speed) * (n.SlowTimer > 0f ? Balance.OrbSlowMultiplier : 1f);
            PlayerSim.Step(ref n.Sim, n.Input, n.Ctx, dt, n.Events);
            if (n.Windup != null) ResolveSpecial(n, dt);
            else HandleSimEvents(n, ox, oz);
            if (!n.Removed && n.Body != null) TrailLarva(n,ox,oz);
            if (!n.Removed) _grid.Update(n);
        }
    }

    // NPCs have spare ammunition but expose a real pause between magazines.
    void TickNpcMagazine(NpcEntity n, float dt)
    {
        if (n.Magazine > 0) return;
        n.Ctx.CanAttack = false;
        if (Time - n.LastAttackAt < .18 || n.Sim.Stun > 0) return;
        if (n.Sim.ReloadLeft <= 0)
        {
            n.Sim.ReloadLeft = n.Sim.ReloadTotal = n.Ctx.Weapon.ReloadTime;
            Action(n, EntityActionType.Reload, n.Sim.Facing, n.Sim.ReloadTotal);
        }
        n.Sim.ReloadLeft = Math.Max(0, n.Sim.ReloadLeft - dt);
        if (n.Sim.ReloadLeft > 0) return;
        n.Sim.ReloadTotal = 0;
        n.Magazine = n.Ctx.Weapon.AmmoCapacity;
        n.Ctx.CanAttack = true;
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
        // Anything capable of combat, including neutral animals and runners,
        // treats the escaped object as a threat regardless of normal faction rules.
        LostCube quarry = CubeInSight(n);
        if (quarry != null)
        {
            n.Asleep = false;
            n.State = AiState.Chase;
            n.TargetId = quarry.Id;
            n.WantsCast = false;
            if (!n.IsStatic) PlanPath(n, quarry.X, quarry.Z);
            return;
        }
        bool awake = false;
        foreach (PlayerEntity p in Players)
        {
            if (p.Space == n.Space && MathF.Abs(p.X - n.X) < WakeRadius && MathF.Abs(p.Z - n.Z) < WakeRadius)
            {
                awake = true;
                break;
            }
        }
        bool resident = EntityTypes.IsResident(n.TypeId) && n.Spawn != null;
        // Visits must finish even when the last player goes outside. A player
        // waiting indoors also keeps the street by that house active.
        if (!awake && resident)
        {
            awake = n.Space >= 0;
            if (!awake)
                foreach (PlayerEntity p in Players)
                    if (p.Space >= 0 && Layout.BuildingById(p.Space) is BuildingInfo house &&
                        Dist(n.X, n.Z, house.OutX, house.OutZ) < WakeRadius) { awake = true; break; }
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

        float homeDist = resident && n.Space >= 0 ? 0 : Dist(n.X, n.Z, n.HomeX, n.HomeZ);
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
        bool onErrand = resident && n.Space<0 && (n.UsingMachine || Time<n.AtMachineUntil) && target==null && n.TargetId==0;
        bool beyondLeash = !n.IsPest && !onErrand && homeDist > leash;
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
        if (target != null && (n.Def.ResidentVariant == EntityTypes.PeonRunner || n.Def.ResidentVariant == EntityTypes.Peon && n.Hp * 2 <= n.MaxHp))
        {
            RunFrom(n, target);
            return;
        }
        // A growl means this creature picked YOU. Preserve stealth, neutrality
        // and flight decisions, then deliver after the client knows the source.
        if (target is PlayerEntity prey && n.TargetId != prey.Id && Time >= n.NextAlert)
            n.PendingAlert = prey.Id;
        else if (target == null || target.Id != n.PendingAlert) n.PendingAlert = 0;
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
                n.WantsCast = w != null && w.CanChargeOrb && _rng.NextDouble() < n.Def.CastPreference;
                n.NextAttackDecision = Time + (n.WantsCast ? 2.5 + w.CastTime : 1.2 + _rng.NextDouble());
                n.AimError = (float)((_rng.NextDouble() - 0.5) * 0.12);
            }
            if (resident) { n.ApproachingDoor = false; n.UsingMachine=false; n.AtMachineUntil=0; }
            if (n.TypeId == EntityTypes.StrayDog || EntityTypes.IsResident(n.TypeId)) n.HasWander = false;
            if (!n.IsStatic) PlanPath(n, target.X, target.Z);
            return;
        }

        n.WantsCast = false;
        if (EntityTypes.IsResident(n.TypeId) && n.Spawn != null)
        {
            ResidentRoutine(n);
            return;
        }
        if (!n.IsStatic && n.Spawn != null && n.Spawn.WanderRadius > 0f && Time >= n.NextWander && !n.HasWander)
        {
            n.NextWander = Time + 3 + _rng.NextDouble() * 5;
            float a = (float)(_rng.NextDouble() * MathUtil.TwoPi);
            float r = (float)_rng.NextDouble() * n.Spawn.WanderRadius;
            float wx = n.HomeX + MathF.Cos(a) * r, wz = n.HomeZ + MathF.Sin(a) * r;
            if (!Collision.Overlaps(Map, wx, wz, n.Radius, n.Faction) && SpaceAt(wx, wz) == n.Space &&
                (n.TypeId != EntityTypes.StrayDog || (!Map.Wading(wx, wz) && WalkLineClear(n, wx, wz))))
            {
                n.WanderX = wx;
                n.WanderZ = wz;
                n.HasWander = true;
                n.Path.Clear();
            }
        }
        else if (n.IsPest && !n.IsStatic && n.TypeId != EntityTypes.DitchHeron && !n.HasWander && Time >= n.NextWander)
        {
            n.NextWander = Time + (n.Body != null ? 1.8 + _rng.NextDouble() * 1.3 : 4 + _rng.NextDouble() * 6);
            float a = (float)(_rng.NextDouble() * MathUtil.TwoPi);
            float wx = n.X + MathF.Cos(a) * 5f, wz = n.Z + MathF.Sin(a) * 5f;
            if ((n.Body==null || WalkLineClear(n,wx,wz)) && !Collision.Overlaps(Map, wx, wz, n.Radius, n.Faction) && DistanceToFactionBase(wx, wz) > PestKeepOut(n) + 2f)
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
            if (!Detects(n,t) || !PestMayHunt(n, t)) continue;
            float d = Dist(n, t);
            // Someone shooting at it from afar is still worth chasing.
            float reach = n.Def.Sight * (Time - kv.Value <= Balance.NpcDisengageSeconds ? 3f : 1.6f);
            if (d > reach || d >= bestD) continue;
            best = t;
            bestD = d;
        }
        if (best != null || n.Def.RetaliateOnly) return best;
        QueryNear(n.X, n.Z, n.Def.Sight, _query);
        foreach (ServerEntity t in _query)
        {
            if (t == n || !t.Targetable || t.Space != n.Space || t.Invulnerable) continue;
            if (!Detects(n,t) || !IsHostileTo(n, t) || !PestMayHunt(n, t)) continue;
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

    // Local steering only while the direct route is clear. Never override pathfinding,
    // errands, retreat, committed strikes or a stationary cast. Speed stays data-driven.
    void CombatFootwork(NpcEntity n, ServerEntity t, ItemDef w, float d, float desired, ref float mx, ref float mz)
    {
        var mode = n.Def.MovementPattern;
        if (mode == CombatMovement.Direct || n.IsStatic || n.Def.Speed <= 0 || d < .05f ||
            n.PathIndex < n.Path.Count || d > Math.Max(6, desired * 1.65f) || !WalkLineClear(n,t.X,t.Z)) return;

        float age = (float)(Time - n.ChaseStarted);
        float side = (n.Id & 1) == 0 ? 1 : -1;
        float since = (float)(Time - n.LastAttackAt);
        float dx = (t.X-n.X)/d, dz = (t.Z-n.Z)/d;
        float forward = 1, across = 0;
        bool melee = w.Weapon == WeaponType.Melee;
        float reach = melee ? w.Range+t.Radius : desired;
        bool close = d <= reach;
        switch (mode)
        {
            case CombatMovement.Slither:
                // Contract, curl round the prey, then straighten out for the bite.
                if (close) return;
                float beat = age % 1.64f;
                if (beat > 1.36f) { mx = mz = 0; return; }
                // Alternate the bend as the body stretches out.
                across = .81f * MathF.Sin(age * 3.83f);
                forward = MathF.Sqrt(1-across*across);
                break;
            case CombatMovement.Skitter:
                // Dart in on a diagonal, break across the target's last direction
                // of travel, then slip past one shoulder during recovery.
                if (n.Sim.AttackCooldown > 0f && d < reach + .95f)
                {
                    across = .96f;
                    forward = d < reach ? -.28f : .28f;
                }
                else
                {
                    if (close) return;
                    float leg = (age + (n.Id % 5)*.13f) % 1.19f;
                    across = leg < .34f ? .65f : leg < .55f ? -.84f : .11f;
                    forward = MathF.Sqrt(1-across*across);
                    float lateral = n.LeadZ*dx - n.LeadX*dz;
                    if (MathF.Abs(lateral) > 1f && leg >= .55f)
                    {
                        side = MathF.Sign(lateral);
                        across = .46f; forward = .888f;
                    }
                }
                break;
            case CombatMovement.Weave:
                if (close) return;
                across = MathF.Sin(age * 6.5f) * .83f;
                forward = MathF.Sqrt(1-across*across);
                break;
            case CombatMovement.Flank:
                if (close) return;
                float flank = age % 3.3f;
                if (flank > 1.05f) return;
                across = .89f;
                forward = .45f;
                break;
            case CombatMovement.HitAndRun:
                if (since > 1.15f) return;
                if (d > reach + 2.4f) { mx = mz = 0; return; }
                forward = -.78f;
                across = .59f;
                break;
            case CombatMovement.Orbit:
                // Ranged attackers circle at firing distance. Melee ones circle between strikes.
                if (melee && n.Sim.AttackCooldown < .25f) return;
                forward = Math.Clamp((d-reach)*.76f,-.73f,.86f);
                across = MathF.Sqrt(1-forward*forward);
                break;
            case CombatMovement.KeepDistance:
                if (melee && n.Sim.AttackCooldown < .2f) return;
                if (d > reach*1.12f) return;
                if (d > reach*.72f) { mx = mz = 0; return; }
                forward = -.92f;
                across = .32f;
                break;
        }
        // Try the other shoulder at a wall. Otherwise keep the original steering.
        for (int i=0; i<2; ++i, side=-side)
        {
            float vx=dx*forward-dz*across*side, vz=dz*forward+dx*across*side;
            float x=n.X, z=n.Z;
            if (Collision.Move(Map,ref x,ref z,vx*.52f,vz*.52f,n.Radius,n.Faction) ||
                SpaceAt(x,z)!=n.Space || !LineOfSight(x,z,t.X,t.Z)) continue;
            mx=vx; mz=vz;
            return;
        }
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
            if (los) Observe(n, t);
            else n.ObservedTarget = 0;
            bool withdrawing = n.Def.MovementPattern == CombatMovement.HitAndRun && Time-n.LastAttackAt < 1.15;
            if (los && !withdrawing && !HuntsGrub(n,t) && (
                (n.Body!=null && TryCounterbite(n,t,w,d)) || TrySpecial(n, t, w, aim, d) ||
                (w.Weapon == WeaponType.Melee && TryAdvance(n, t, w, d))))
            {
                n.Input = default;
                return;
            }
            bool move = !n.IsStatic && (d > desired || !los);
            float goalX = t.X, goalZ = t.Z;
            bool hunting = HuntsGrub(n,t) && w.Id == Items.PincerBite && !n.IsStatic && n.Def.Speed > 0;
            if (hunting && los)
            {
                if (StalkGrub(n,t,w,d,ref goalX,ref goalZ)) return;
                move = d > w.Range * (1 - MeleeSim.BiteRadius);
            }
            // Cut across a circle instead of following the target's old footsteps.
            if ((!hunting || d > 6) && move && los && w.Weapon == WeaponType.Melee && n.TypeId != EntityTypes.StrayDog &&
                d > w.Range + t.Radius && Time - n.TrackingSince > .16)
            {
                float lead = Math.Min(.56f, d * .13f);
                float x = t.X + n.LeadX * lead, z = t.Z + n.LeadZ * lead;
                if (WalkLineClear(n, x, z) && SpaceAt(x,z) == n.Space)
                {
                    goalX = x; goalZ = z;
                }
            }
            if (move && Steer(n, goalX, goalZ, out float sx, out float sz, out int doorX, out int doorZ))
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
                if (!hunting && buttons == 0) CombatFootwork(n,t,w,d,desired,ref mx,ref mz);
                switch (w.Weapon)
                {
                    case WeaponType.Melee:
                        if (!hunting && !withdrawing && d <= w.Range + t.Radius) buttons |= PlayerInput.Primary;
                        break;
                    case WeaponType.Firearm:
                        aim += n.AimError;
                        if (!withdrawing && d <= w.Range * 0.95f) buttons |= PlayerInput.Primary;
                        break;
                    case WeaponType.Orb:
                        aim += n.AimError * 0.5f;
                        if (!withdrawing && d <= w.Range * 0.95f)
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
            if (Dist(n.X, n.Z, n.WanderX, n.WanderZ) < (n.UsingMachine ? .09f : n.DisplayX!=0 ? .16f : .4f) || !Steer(n, n.WanderX, n.WanderZ, out float sx, out float sz, out _, out _))
            {
                if (EntityTypes.IsResident(n.TypeId)) EndErrand(n);
                else n.HasWander = false;
            }
            else
            {
                float pace = Time < n.FleeUntil ? 1f : EntityTypes.IsPeon(n.TypeId) ? .79f : .55f;
                mx = sx * pace;
                mz = sz * pace;
            }
        }

        if (n.Body != null && (mx!=0 || mz!=0) && n.Def.MovementPattern==CombatMovement.Slither &&
            (t==null || Dist(n,t)>6f) && n.PathIndex>=n.Path.Count)
        {
            float phase=(float)(Time%1000)*3.65f+n.Id;
            float wave=.74f*MathF.Sin(phase);
            float pace=(t==null ? 1.34f : .9f)+.095f*MathF.Sin(phase*2);
            float sx=pace*(mx*MathF.Cos(wave)-mz*MathF.Sin(wave));
            float sz=pace*(mz*MathF.Cos(wave)+mx*MathF.Sin(wave));
            if (WalkLineClear(n,n.X+sx*.76f,n.Z+sz*.76f)) { mx=sx; mz=sz; }
        }
        if ((n.Body!=null || (n.TypeId==EntityTypes.PeonRunner && n.Spawn?.BuildingId>=0)) && buttons==0 && (mx!=0 || mz!=0)) aim=MathF.Atan2(mz,mx);
        PlayerInput input = default;
        input.MoveX = MathUtil.QuantizeAxis(mx);
        input.MoveZ = MathUtil.QuantizeAxis(mz);
        input.Aim = MathUtil.QuantizeAngle(aim);
        input.Buttons = buttons;
        n.Input = input;
    }
}
