using System;
using System.Collections.Generic;
using System.Diagnostics;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>Estimates the instance clock from timestamps the server sends (double precision).</summary>
    public sealed class ServerClock
    {
        readonly Stopwatch _watch = Stopwatch.StartNew();
        double _offset;
        bool _has;

        public double Local { get { return _watch.Elapsed.TotalSeconds; } }
        public double Now { get { return Local + _offset; } }

        public void Observe(double serverTime)
        {
            double sample = serverTime - Local;
            if (!_has || Math.Abs(sample - _offset) > 1.0)
            {
                _offset = sample;
                _has = true;
            }
            else
            {
                _offset += (sample - _offset) * 0.05;
            }
        }
    }

    /// <summary>
    /// A remote entity as the client knows it: a buffer of timestamped snapshots that is sampled slightly in
    /// the past so movement looks smooth even though updates only arrive 15 times a second.
    /// </summary>
    public sealed class ClientEntity
    {
        public LarvaPose Body;
        public float NextDrip;
        const int BufferSize = 16;

        public int Id;
        public ushort TypeId;
        public EntityTypeDef Def;
        public int Faction;
        public string Name = "";
        public int Level;
        public int Hp;
        public int MaxHp;
        public byte Flags;
        public bool IsLocal;
        /// <summary>Players: worn armour and hat item ids (0 = none), for the clothing hue and the hat sprite.</summary>
        public ushort Armour, Hat, WeaponId;
        /// <summary>Time.time until which the entity shows as stunned.</summary>
        public float StunnedUntil, VanishedUntil, FearedUntil, BlindedUntil;
        public float ReloadStart, ReloadDuration;
        public EntityActionMsg Warning;
        // A bite or rake lands part-way through its release animation.
        public EntityActionMsg MeleeMark;
        public float WarningStart;
        public bool WarningSound;
        public float NextHurtSound;
        /// <summary>Whether the entity is stunned right now (refreshed every frame by the world view).</summary>
        public bool Stunned;

        // Interpolated state, refreshed every frame.
        public float X, Z, Facing;
        public byte Anim;
        public float HpFraction = 1f;
        public float HpBeforeHit;
        public float LevelAt = -100f;
        /// <summary>Distance walked, drives the walk animation.</summary>
        public float Walked;
        public float LastFootDistance, NextFootAt;
        public bool FootReady, WetFeet;

        // Last action (swing, shot...) for animation and effects.
        public byte LastAction;
        public double LastActionTime = -100.0;
        public float ActionAngle;
        public float ActionParam;
        public double LastHitTime = -100.0;
        // Local visual phase written by WickedMotion. Zero outside the cuff glance.
        public float GlanceProgress;

        // When each kind of attack last happened (drives the two-sprite attack animations).
        public bool Backhand, ReturnReady, Chopping;
        public double BillHitAt = -200;
        public double FeedAt = -100.0, TidyAt = -100.0;
        public int StockGesture = -1;
        public double ShotAt = -100.0, SwingAt = -100.0, BoltAt = -100.0, ReleaseAt = -100.0, DashAt = -100.0, WhipAt = -100.0;
        /// <summary>Cooldown of the entity's weapon (exact for NPCs and the local player, estimated for others).</summary>
        public float Cooldown = 0.5f;

        public bool Dying;
        public double DeathTime;

        public void RecordAction(byte action, double time, float angle, float param)
        {
            LastAction = action;
            LastActionTime = time;
            ActionAngle = angle;
            ActionParam = param;
            switch (action)
            {
                case EntityActionType.Fire: ShotAt = time; break;
                case EntityActionType.MeleeSwing:
                case EntityActionType.Backhand:
                    SwingAt = time;
                    Backhand = action == EntityActionType.Backhand;
                    break;
                case EntityActionType.PistolWhip: WhipAt = time; break;
                case EntityActionType.OrbBolt: BoltAt = time; break;
                case EntityActionType.CastRelease: ReleaseAt = time; break;
                case EntityActionType.DashStart: DashAt = time; SwingAt = -100; break;
            }
        }

        readonly double[] _t = new double[BufferSize];
        readonly float[] _x = new float[BufferSize];
        readonly float[] _z = new float[BufferSize];
        readonly float[] _f = new float[BufferSize];
        readonly byte[] _a = new byte[BufferSize];
        int _count;
        int _head; // index of the newest snapshot
        float _lastX, _lastZ;
        bool _sampled;

        public bool IsPlayer { get { return TypeId == EntityTypes.Player; } }
        public bool IsWickedPlayer { get { return IsPlayer && Faction == FactionId.Wicked; } }
        public bool IsBoss { get { return (Flags & SpawnFlags.Boss) != 0; } }
        public bool IsInteractable { get { return (Flags & SpawnFlags.Interactable) != 0; } }
        public bool IsLootBag { get { return Def != null && Def.Kind == EntityKind.LootBag; } }
        public bool IsCivilian { get { return EntityAnim.Has(Anim, EntityAnim.Civilian); } }
        public WeaponType Weapon { get { return EntityAnim.Weapon(Anim); } }
        public float Radius { get { return Def != null ? Def.Radius : 0.35f; } }

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrEmpty(Name)) return Name;
                return Def != null ? Def.Name : "?";
            }
        }

        public void AddSnapshot(double time, float x, float z, float facing, byte anim)
        {
            if (_count > 0 && time <= _t[_head])
            {
                // Same timestamp (or reordered): overwrite the newest snapshot.
                if (time < _t[_head] - 0.5) return;
                _x[_head] = x;
                _z[_head] = z;
                _f[_head] = facing;
                _a[_head] = anim;
                return;
            }
            _head = (_head + 1) % BufferSize;
            _t[_head] = time;
            _x[_head] = x;
            _z[_head] = z;
            _f[_head] = facing;
            _a[_head] = anim;
            if (_count < BufferSize) _count++;
        }

        /// <summary>Places the entity where it was at 'renderTime' (server clock).</summary>
        public void Sample(double renderTime)
        {
            if (_count == 0) return;
            int newest = _head;
            int idx1 = -1, idx0 = -1;
            for (int k = 0; k < _count; k++)
            {
                int i = (newest - k + BufferSize) % BufferSize;
                if (_t[i] <= renderTime)
                {
                    idx0 = i;
                    break;
                }
                idx1 = i;
            }
            float x, z, f;
            byte a;
            if (idx0 < 0)
            {
                // Render time is older than everything we have: use the oldest snapshot.
                int oldest = (newest - _count + 1 + BufferSize) % BufferSize;
                x = _x[oldest]; z = _z[oldest]; f = _f[oldest]; a = _a[oldest];
            }
            else if (idx1 < 0)
            {
                // Newer than the newest snapshot: extrapolate briefly from the last two, then hold.
                x = _x[idx0]; z = _z[idx0]; f = _f[idx0]; a = _a[idx0];
                if (_count >= 2)
                {
                    int prev = (idx0 - 1 + BufferSize) % BufferSize;
                    double span = _t[idx0] - _t[prev];
                    double ahead = Math.Min(renderTime - _t[idx0], 0.15);
                    if (span > 1e-4 && span < 0.5 && EntityAnim.Has(a, EntityAnim.Moving))
                    {
                        float k = (float)(ahead / span);
                        x += (_x[idx0] - _x[prev]) * k;
                        z += (_z[idx0] - _z[prev]) * k;
                    }
                }
            }
            else
            {
                double span = _t[idx1] - _t[idx0];
                float k = span > 1e-6 ? (float)((renderTime - _t[idx0]) / span) : 1f;
                // Large jumps (teleports through doors) snap instead of sliding across the map.
                float dx = _x[idx1] - _x[idx0], dz = _z[idx1] - _z[idx0];
                if (dx * dx + dz * dz > 36f) k = k < 0.5f ? 0f : 1f;
                x = _x[idx0] + dx * k;
                z = _z[idx0] + dz * k;
                f = _f[idx0] + MathUtil.AngleDiff(_f[idx0], _f[idx1]) * k;
                a = k < 0.5f ? _a[idx0] : _a[idx1];
            }
            if (_sampled)
            {
                float mdx = x - _lastX, mdz = z - _lastZ;
                float d = (float)Math.Sqrt(mdx * mdx + mdz * mdz);
                if (d < 3f) Walked += d;
            }
            _sampled = true;
            _lastX = x;
            _lastZ = z;
            X = x;
            Z = z;
            Facing = f;
            Anim = a;
        }

        public void SetPositionImmediate(float x, float z, float facing, byte anim)
        {
            X = x;
            Z = z;
            Facing = facing;
            Anim = anim;
            _lastX = x;
            _lastZ = z;
        }
    }

    /// <summary>Everything the client knows about the instance it is playing in. Pure data, no rendering.</summary>
    public sealed class ClientWorld
    {
        public readonly WorldInitMsg Init;
        public readonly TileMap Map;
        public readonly int MainWidth;
        public readonly List<BuildingInfo> Buildings;
        public readonly List<ZoneInfo> Zones;
        public readonly DayNightCycle Cycle;
        public readonly ReputationTable Rep = new ReputationTable();
        public readonly ServerClock Clock = new ServerClock();
        public readonly int MyId;
        public readonly int MyFaction;
        public readonly Dictionary<int, ClientEntity> Entities = new Dictionary<int, ClientEntity>();
        public readonly HashSet<int> DirtyChunks = new HashSet<int>();

        public FactionStateMsg FactionState;
        public InventoryMsg Inventory = new InventoryMsg();
        public StatsMsg Stats;
        /// <summary>Time.time when Stats arrived (timers in it count down from then).</summary>
        public float StatsReceivedAt;
        public byte AliveMask;
        /// <summary>Increments whenever any tile changes (lighting and enclosure caches watch it).</summary>
        public int TileVersion;
        public int ChunksLoaded;
        public int InventoryVersion;
        /// <summary>Increments whenever a building's health or state changes (roofs and fire watch it).</summary>
        public int BuildingVersion;

        readonly Dictionary<int, BuildingInfo> _buildingById = new Dictionary<int, BuildingInfo>();
        readonly Dictionary<int, BuildingInfo> _footprint = new Dictionary<int, BuildingInfo>();

        public ClientWorld(WorldInitMsg init)
        {
            Init = init;
            Map = new TileMap(init.Width, init.Height);
            MainWidth = init.MainWidth;
            Buildings = init.Buildings;
            Zones = init.Zones;
            MyId = init.MyEntityId;
            MyFaction = init.MyFaction;
            AliveMask = init.AliveMask;
            Cycle = new DayNightCycle();
            Cycle.DayLength = init.DayLength;
            Cycle.NightLength = init.NightLength;
            Cycle.Seed = init.MoonSeed;
            Cycle.FullMoonChance = init.FullMoonChance;
            Clock.Observe(init.ServerTime);
            for (int i = 0; i < Buildings.Count; i++)
            {
                BuildingInfo b = Buildings[i];
                _buildingById[b.Id] = b;
                for (int z = b.Z; z < b.Z + b.H; z++)
                    for (int x = b.X; x < b.X + b.W; x++)
                        if (b.FootprintContains(x, z)) _footprint[z * Map.Width + x] = b;
            }
        }

        public double Now { get { return Clock.Now; } }
        public bool IsNight { get { return Cycle.IsNight(Now); } }
        public bool IsFullMoon { get { return Cycle.IsFullMoon(Now); } }

        public BuildingInfo BuildingById(int id)
        {
            BuildingInfo b;
            return _buildingById.TryGetValue(id, out b) ? b : null;
        }

        public BuildingInfo BuildingAtFootprint(int x, int z)
        {
            if (!Map.InBounds(x, z)) return null;
            BuildingInfo b;
            return _footprint.TryGetValue(z * Map.Width + x, out b) ? b : null;
        }

        /// <summary>True once every chunk under the building's footprint has streamed in.</summary>
        public bool FootprintLoaded(BuildingInfo b)
        {
            int cs = TileMap.ChunkSize;
            for (int cz = b.Z / cs; cz <= (b.Z + b.H - 1) / cs; cz++)
                for (int cx = b.X / cs; cx <= (b.X + b.W - 1) / cs; cx++)
                    if (!Map.IsChunkLoaded(cx, cz)) return false;
            return true;
        }

        public BuildingInfo InteriorAt(int x, int z)
        {
            if (x < MainWidth) return null;
            for (int i = 0; i < Buildings.Count; i++)
                if (Buildings[i].InteriorContains(x, z)) return Buildings[i];
            return null;
        }

        public void ApplyChunk(ChunkMsg m)
        {
            Map.DecodeChunk(m.Cx, m.Cz, m.Data);
            ChunksLoaded++;
            TileVersion++;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    MarkChunkDirty(m.Cx + dx, m.Cz + dz);
        }

        public void ApplyTileChanges(TileChangesMsg m)
        {
            for (int i = 0; i < m.Changes.Count; i++)
            {
                TileChange c = m.Changes[i];
                if (!Map.InBounds(c.X, c.Z)) continue;
                byte g = c.Ground < GroundType.Count ? c.Ground : GroundType.Void;
                byte b = c.Block < BlockType.Count ? c.Block : BlockType.None;
                Map.Set(c.X, c.Z, g, b, c.Data);
                MarkTileDirty(c.X, c.Z);
            }
            TileVersion++;
        }

        public void MarkTileDirty(int x, int z)
        {
            // The tile's chunk, and any chunk holding a tile within two of it: their faces, corner shading, ground
            // edges and wall shapes may change too, and a prop's shadow reaches two tiles.
            int cs = TileMap.ChunkSize;
            int cx0 = (x - 2 < 0 ? 0 : x - 2) / cs, cx1 = (x + 2) / cs;
            int cz0 = (z - 2 < 0 ? 0 : z - 2) / cs, cz1 = (z + 2) / cs;
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                    MarkChunkDirty(cx, cz);
        }

        public void MarkChunkDirty(int cx, int cz)
        {
            if (cx < 0 || cz < 0 || cx >= Map.ChunksX || cz >= Map.ChunksZ) return;
            if (!Map.IsChunkLoaded(cx, cz)) return;
            DirtyChunks.Add(cz * Map.ChunksX + cx);
        }

        public void ApplyBuildingState(BuildingStateMsg m)
        {
            BuildingInfo b = BuildingById(m.Id);
            if (b == null) return;
            bool wasFire = b.OnFire;
            b.Hp = m.Hp;
            b.MaxHp = m.MaxHp;
            b.Destroyed = m.Destroyed;
            if (wasFire != b.OnFire || b.Destroyed) BuildingVersion++;
            BuildingHpVersion++;
        }

        /// <summary>Increments on every building health change (roof charring follows health).</summary>
        public int BuildingHpVersion;

        /// <summary>Weapon the local player can actually use (mirrors the server's checks).</summary>
        public ItemDef UsableWeapon()
        {
            if (Inventory == null || Inventory.Weapon.IsEmpty) return null;
            ItemDef w = Items.Get(Inventory.Weapon.Id);
            if (w == null || !w.IsWeapon) return null;
            if (Stats != null && !CharacterMath.CanWield(w, Stats.StatFor(w.Weapon), Stats.Forestry)) return null;
            return w;
        }

        public ClientEntity Find(int id)
        {
            ClientEntity e;
            return Entities.TryGetValue(id, out e) ? e : null;
        }
    }
}
