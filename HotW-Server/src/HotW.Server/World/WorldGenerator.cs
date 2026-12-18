using HotW.Shared;

namespace HotW.Server.World;

/// <summary>
/// Builds an instance's world from its seed. The same seed always gives the same world, so only the tiles
/// that changed since generation need to be saved.
///
/// Layout: five faction biomes arranged around the Hollow's blight at the centre. Each biome holds its
/// faction's base (buildings joined by small paths, NPCs, boss). No roads lead between the bases: the wild is
/// meant to feel unknown. The strip of map to the right of the playable world (x >= MainWidth) holds the
/// interior rooms of every enterable building; each room's exit is on the same side as the building's door.
/// </summary>
public static class WorldGenerator
{
    /// <summary>
    /// Bump whenever the same seed would give a different world. Saved tile edits only fit the world they were
    /// made in, so an instance saved by another version drops them (see Instance.BuildWorld).
    /// </summary>
    public const int Version = 3;

    /// <summary>Identifies the world a save was made in: the generator version and its options.</summary>
    public static int Signature(bool baseWalls) => Version * 10 + (baseWalls ? 1 : 0);

    public const int InteriorWidth = 128;
    const int BaseHalf = 24;
    const int Border = 3;

    const int South = 0, North = 1, West = 2, East = 3;

    sealed class Gen
    {
        public uint Seed;
        public Rng Rng;
        public TileMap Map;
        public WorldLayout L;
        public int Size;
        public int NextBuildingId = 1;
        public int RoomX, RoomZ, RoomRowHeight;
        public float Cx, Cz;
        public readonly float[] BaseX = new float[FactionId.Count];
        public readonly float[] BaseZ = new float[FactionId.Count];
        public readonly int[] Order = new int[FactionId.PlayableCount];
        public float HollowRadius;
        public bool BaseWalls;
        public readonly List<(int X, int Z, int W, int H)> Reserved = new();
    }

    /// <summary>Generates a world. baseWalls = surround each faction base with a wall (off by default).</summary>
    public static WorldLayout Generate(uint seed, int size, out TileMap map, bool baseWalls = false)
    {
        size = Math.Clamp(size, 256, 2048);
        map = new TileMap(size + InteriorWidth, size);
        Gen g = new()
        {
            Seed = seed,
            Rng = new Rng(seed * 2654435761UL + 1),
            Map = map,
            Size = size,
            L = new WorldLayout { Size = size, MainWidth = size, Biome = new byte[size * size] },
            Cx = size / 2f,
            Cz = size / 2f,
            RoomX = size + 2,
            RoomZ = 2,
            BaseWalls = baseWalls
        };
        PlaceBases(g);
        AssignBiomes(g);
        Terrain(g);
        Ruins(g);
        MakeBorder(g);
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++) BuildFactionBase(g, f);
        BuildHollowLair(g);
        WildHouses(g);
        for (int i = 0; i < g.L.Spawns.Count; i++) g.L.Spawns[i].Index = i;
        map.MarkAllLoaded();
        return g.L;
    }

    // ------------------------------------------------------------------ layout

    static void PlaceBases(Gen g)
    {
        for (int i = 0; i < g.Order.Length; i++) g.Order[i] = i + 1;
        for (int i = g.Order.Length - 1; i > 0; i--)
        {
            int j = g.Rng.Next(i + 1);
            (g.Order[i], g.Order[j]) = (g.Order[j], g.Order[i]);
        }
        float a0 = g.Rng.NextFloat() * MathUtil.TwoPi;
        float radius = g.Size * 0.34f;
        float margin = BaseHalf + 16;
        for (int i = 0; i < g.Order.Length; i++)
        {
            int f = g.Order[i];
            float a = a0 + i * MathUtil.TwoPi / g.Order.Length + g.Rng.Range(-0.15f, 0.15f);
            float r = radius + g.Rng.Range(-g.Size * 0.025f, g.Size * 0.025f);
            g.BaseX[f] = MathF.Round(Math.Clamp(g.Cx + MathF.Cos(a) * r, margin, g.Size - margin));
            g.BaseZ[f] = MathF.Round(Math.Clamp(g.Cz + MathF.Sin(a) * r, margin, g.Size - margin));
        }
        g.HollowRadius = g.Size * 0.12f;
    }

    static void AssignBiomes(Gen g)
    {
        int size = g.Size;
        for (int z = 0; z < size; z++)
        {
            for (int x = 0; x < size; x++)
            {
                float dc = Dist(x, z, g.Cx, g.Cz) + (Noise.Fbm(g.Seed + 11, x / 24f, z / 24f, 3) - 0.5f) * 24f;
                byte biome;
                if (dc < g.HollowRadius)
                {
                    biome = FactionId.Hollow;
                }
                else
                {
                    float best = float.MaxValue;
                    biome = FactionId.FirstPlayable;
                    for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
                    {
                        float d = Dist(x, z, g.BaseX[f], g.BaseZ[f]) +
                                  (Noise.Fbm(g.Seed + 100 + (uint)f * 7, x / 48f, z / 48f, 3) - 0.5f) * 80f;
                        if (d < best)
                        {
                            best = d;
                            biome = (byte)f;
                        }
                    }
                }
                g.L.Biome[z * size + x] = biome;
            }
        }
    }

    static byte BiomeGround(int biome) => biome == FactionId.Hollow ? GroundType.Blight : Factions.Get(biome).Ground;

    static byte PatchGround(int biome)
    {
        switch (biome)
        {
            case FactionId.Frostbound: return GroundType.Stone;
            case FactionId.Dunewalkers: return GroundType.Dirt;
            case FactionId.Hollow: return GroundType.Ash;
            case FactionId.Ashborn: return GroundType.Stone;
            default: return GroundType.Dirt;
        }
    }

    static float TreeDensity(int biome)
    {
        switch (biome)
        {
            case FactionId.Verdant: return 0.10f;
            case FactionId.Mirefolk: return 0.07f;
            case FactionId.Frostbound: return 0.055f;
            case FactionId.Ashborn: return 0.025f;
            case FactionId.Dunewalkers: return 0.012f;
            case FactionId.Hollow: return 0.02f;
            default: return 0.04f;
        }
    }

    static void Terrain(Gen g)
    {
        int size = g.Size;
        uint s = g.Seed;
        for (int z = 0; z < size; z++)
        {
            for (int x = 0; x < size; x++)
            {
                int biome = g.L.Biome[z * size + x];
                byte ground = BiomeGround(biome);
                byte block = BlockType.None;
                float patch = Noise.Fbm(s + 21, x / 14f, z / 14f, 3);
                float wet = Noise.Fbm(s + 31, x / 30f, z / 30f, 3);
                float rock = Noise.Fbm(s + 41, x / 11f, z / 11f, 2);
                float forest = Noise.Fbm(s + 51, x / 22f, z / 22f, 3);
                if (patch > 0.64f) ground = PatchGround(biome);
                float waterLevel = biome == FactionId.Dunewalkers || biome == FactionId.Hollow || biome == FactionId.Ashborn ? 0.79f : 0.71f;
                if (wet > waterLevel)
                {
                    ground = GroundType.Water;
                }
                else if (rock > 0.73f)
                {
                    block = BlockType.StoneWall;
                }
                else
                {
                    float h = MathUtil.Hash01(s + 61, x, z);
                    float density = TreeDensity(biome) * (0.2f + 2.4f * forest * forest);
                    if (h < density) block = BlockType.Tree;
                    else if (h < density + 0.004f) block = BlockType.Boulder;
                    else if ((biome == FactionId.Verdant || biome == FactionId.Mirefolk) && h < density + 0.0065f) block = BlockType.Hedge;
                }
                g.Map.Set(x, z, ground, block, 0);
            }
        }
    }

    /// <summary>Crumbling walled ruins scattered through the wild: cover and ricochet playgrounds.</summary>
    static void Ruins(Gen g)
    {
        int count = g.Size * g.Size / 9000;
        for (int i = 0; i < count; i++)
        {
            int w = g.Rng.Range(6, 12), h = g.Rng.Range(6, 12);
            int x0 = g.Rng.Range(Border + 6, g.Size - w - Border - 6);
            int z0 = g.Rng.Range(Border + 6, g.Size - h - Border - 6);
            if (NearAnyBase(g, x0 + w / 2f, z0 + h / 2f, BaseHalf + 14)) continue;
            if (Dist(x0 + w / 2f, z0 + h / 2f, g.Cx, g.Cz) < g.HollowRadius * 0.8f) continue;
            int roll = g.Rng.Next(100);
            byte wall = roll < 35 ? BlockType.MetalWall : roll < 65 ? BlockType.CrackedWall : BlockType.StoneWall;
            for (int z = z0; z < z0 + h; z++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    bool edge = x == x0 || z == z0 || x == x0 + w - 1 || z == z0 + h - 1;
                    byte ground = g.Map.GroundAt(x, z);
                    if (ground == GroundType.Water) ground = GroundType.Stone;
                    if (edge)
                    {
                        bool keep = MathUtil.Hash01(g.Seed + 71, x, z) < 0.62f;
                        g.Map.Set(x, z, ground, keep ? wall : BlockType.None, 0);
                    }
                    else
                    {
                        g.Map.Set(x, z, MathUtil.Hash01(g.Seed + 73, x, z) < 0.5f ? GroundType.Stone : ground, BlockType.None, 0);
                    }
                }
            }
            if (w >= 9 && h >= 9) g.Map.SetBlock(x0 + w / 2, z0 + h / 2, BlockType.Pillar, 0);
        }
    }

    static void MakeBorder(Gen g)
    {
        for (int z = 0; z < g.Size; z++)
            for (int x = 0; x < g.Size; x++)
                if (x < Border || z < Border || x >= g.Size - Border || z >= g.Size - Border)
                    g.Map.Set(x, z, GroundType.Stone, BlockType.StoneWall, 0);
    }

    // ------------------------------------------------------------------ faction bases

    static void BuildFactionBase(Gen g, int f)
    {
        int bx = (int)g.BaseX[f], bz = (int)g.BaseZ[f];
        int x0 = bx - BaseHalf, z0 = bz - BaseHalf, x1 = bx + BaseHalf, z1 = bz + BaseHalf;
        const int PlazaHalf = 9;
        byte fb = (byte)f;
        byte biomeGround = Factions.Get(f).Ground;
        g.L.Zones.Add(new ZoneInfo { Kind = ZoneKind.FactionBase, Faction = fb, X = x0, Z = z0, W = x1 - x0 + 1, H = z1 - z0 + 1 });

        if (g.BaseWalls)
        {
            // Clear a ring around the walls so the gates are always reachable.
            for (int z = z0 - 4; z <= z1 + 4; z++)
            {
                for (int x = x0 - 4; x <= x1 + 4; x++)
                {
                    if (x >= x0 && x <= x1 && z >= z0 && z <= z1) continue;
                    if (x < Border || z < Border || x >= g.Size - Border || z >= g.Size - Border) continue;
                    byte ground = g.Map.GroundAt(x, z);
                    if (ground == GroundType.Water) ground = biomeGround;
                    g.Map.Set(x, z, ground, BlockType.None, 0);
                }
            }
        }

        for (int z = z0; z <= z1; z++)
        {
            for (int x = x0; x <= x1; x++)
            {
                bool edge = x == x0 || x == x1 || z == z0 || z == z1;
                bool gate = Math.Abs(x - bx) <= 2 || Math.Abs(z - bz) <= 2;
                bool plaza = Math.Abs(x - bx) <= PlazaHalf && Math.Abs(z - bz) <= PlazaHalf;
                byte ground = plaza ? GroundType.Stone : biomeGround;
                byte block = g.BaseWalls && edge && !gate ? BlockType.BaseWall : BlockType.None;
                g.Map.Set(x, z, ground, block, fb);
            }
        }
        Reserve(g, x0, z0, x1 - x0 + 1, z1 - z0 + 1, false);

        // Lampposts light the corners of the plaza (and the gates, when there are walls).
        List<(int X, int Z)> lamps = new()
        {
            (bx - PlazaHalf, bz - PlazaHalf), (bx + PlazaHalf, bz - PlazaHalf), (bx - PlazaHalf, bz + PlazaHalf), (bx + PlazaHalf, bz + PlazaHalf)
        };
        if (g.BaseWalls)
        {
            lamps.AddRange(new[] { (bx - 4, z0 + 1), (bx + 4, z0 + 1), (bx - 4, z1 - 1), (bx + 4, z1 - 1),
                                   (x0 + 1, bz - 4), (x0 + 1, bz + 4), (x1 - 1, bz - 4), (x1 - 1, bz + 4) });
        }

        // The keep (boss) sits at the heart of the base, door facing south.
        BuildingKind.Footprint(BuildingKind.Keep, out int keepW, out int keepH);
        BuildingInfo keep = AddBuilding(g, f, BuildingKind.Keep, bx - 5, bz - 3, keepW, keepH, South, "Keep");
        List<(int X, int Z, int W, int H)> placed = new() { (keep.X, keep.Z, keep.W, keep.H) };
        List<BuildingInfo> buildings = new() { keep };

        // The medic goes first, while the base is still empty: it is where revived characters wake up.
        // Sizes come from BuildingKind.Footprint (shared with the client, whose building models fit them).
        byte[] others =
        {
            BuildingKind.Medic,
            BuildingKind.Sawmill, BuildingKind.Workshop, BuildingKind.Quartermaster,
            BuildingKind.Hall, BuildingKind.House, BuildingKind.House
        };
        foreach (byte kind in others)
        {
            BuildingKind.Footprint(kind, out int w, out int h);
            for (int attempt = 0; attempt < 400; attempt++)
            {
                int x = g.Rng.Range(x0 + 3, x1 - 2 - w);
                int z = g.Rng.Range(z0 + 3, z1 - 2 - h);
                // The plaza stays open (the keep is its only building).
                if (RectsOverlap(x - 1, z - 1, w + 2, h + 2, bx - PlazaHalf, bz - PlazaHalf, PlazaHalf * 2 + 1, PlazaHalf * 2 + 1)) continue;
                if (g.BaseWalls)
                {
                    if (RectsOverlap(x - 1, z - 1, w + 2, h + 2, bx - 3, z0, 7, z1 - z0 + 1)) continue; // north-south gate line
                    if (RectsOverlap(x - 1, z - 1, w + 2, h + 2, x0, bz - 3, x1 - x0 + 1, 7)) continue; // east-west gate line
                }
                bool clash = false;
                foreach (var p in placed)
                    if (RectsOverlap(x - 3, z - 3, w + 6, h + 6, p.X, p.Z, p.W, p.H)) { clash = true; break; }
                if (clash) continue;
                if (RectsOverlap(x - 1, z - 1, w + 2, h + 2, x0 + 1, z0 + 1, 4, 4) || RectsOverlap(x - 1, z - 1, w + 2, h + 2, x1 - 4, z0 + 1, 4, 4) ||
                    RectsOverlap(x - 1, z - 1, w + 2, h + 2, x0 + 1, z1 - 4, 4, 4) || RectsOverlap(x - 1, z - 1, w + 2, h + 2, x1 - 4, z1 - 4, 4, 4))
                    continue; // keep the corners free for riflemen
                // Doors face the plaza.
                float cxB = x + w / 2f, czB = z + h / 2f;
                int side = Math.Abs(cxB - bx) < Math.Abs(czB - bz) ? (czB < bz ? North : South) : (cxB < bx ? East : West);
                BuildingInfo b = AddBuilding(g, f, kind, x, z, w, h, side, null);
                buildings.Add(b);
                placed.Add((x, z, w, h));
                break;
            }
        }

        // Small paths lead from every door to the plaza.
        foreach (BuildingInfo b in buildings)
        {
            if (b == keep) continue;
            BasePath(g, b, x0, z0, x1, z1, bx, bz, PlazaHalf, placed);
        }
        foreach ((int lx, int lz) in lamps)
            if (g.Map.BlockAt(lx, lz) == BlockType.None && g.Map.GroundAt(lx, lz) != GroundType.Road) g.Map.SetBlock(lx, lz, BlockType.Lamppost, fb);

        // Faction members.
        AddSpawn(g, EntityTypes.Guard, f, bx + 3.5f, z0 + 2.5f, 2f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Guard, f, bx - 2.5f, z1 - 1.5f, 2f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Guard, f, x0 + 2.5f, bz + 3.5f, 2f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Guard, f, x1 - 1.5f, bz - 2.5f, 2f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Guard, f, bx - 7.5f, bz - 7.5f, 5f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Guard, f, bx + 8.5f, bz + 8.5f, 5f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Rifleman, f, x0 + 2.5f, z0 + 2.5f, 1.5f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Rifleman, f, x1 - 1.5f, z0 + 2.5f, 1.5f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Rifleman, f, x0 + 2.5f, z1 - 1.5f, 1.5f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Rifleman, f, x1 - 1.5f, z1 - 1.5f, 1.5f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Mystic, f, bx - 8.5f, bz + 7.5f, 4f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Mystic, f, bx + 8.5f, bz - 6.5f, 4f, SpawnCategory.Guard);
        AddSpawn(g, EntityTypes.Mystic, f, bx + 0.5f, bz + 8.5f, 4f, SpawnCategory.Guard);

        // Players of this faction appear in the plaza just south of the keep.
        g.L.PlayerSpawnX[f] = bx + 0.5f;
        g.L.PlayerSpawnZ[f] = bz - 6.5f;
    }

    /// <summary>
    /// Lays a one-tile road from a building's door to the plaza, going around other buildings and preferring
    /// straight runs (Dijkstra over tiles and headings, with a cost for every turn).
    /// </summary>
    static void BasePath(Gen g, BuildingInfo b, int x0, int z0, int x1, int z1, int bx, int bz, int plazaHalf,
        List<(int X, int Z, int W, int H)> buildings)
    {
        int w = x1 - x0 + 1, h = z1 - z0 + 1;
        bool[] blocked = new bool[w * h];
        foreach (var r in buildings)
            for (int z = r.Z; z < r.Z + r.H; z++)
                for (int x = r.X; x < r.X + r.W; x++)
                    if (x >= x0 && x <= x1 && z >= z0 && z <= z1) blocked[(z - z0) * w + (x - x0)] = true;
        if (b.OutX < x0 || b.OutX > x1 || b.OutZ < z0 || b.OutZ > z1) return;

        int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
        int states = w * h * 4;
        int[] cost = new int[states];
        int[] prev = new int[states];
        Array.Fill(cost, int.MaxValue);
        Array.Fill(prev, -1);
        PriorityQueue<int, int> open = new();
        int start = (b.OutZ - z0) * w + (b.OutX - x0);
        for (int d = 0; d < 4; d++)
        {
            cost[start * 4 + d] = 0;
            open.Enqueue(start * 4 + d, 0);
        }
        int goal = -1;
        while (open.TryDequeue(out int st, out int c))
        {
            if (c != cost[st]) continue;
            int tile = st / 4, dir = st % 4;
            int tx = tile % w + x0, tz = tile / w + z0;
            if (Math.Abs(tx - bx) <= plazaHalf && Math.Abs(tz - bz) <= plazaHalf)
            {
                goal = st;
                break;
            }
            for (int nd = 0; nd < 4; nd++)
            {
                int nx = tx + dx[nd], nz = tz + dz[nd];
                if (nx <= x0 || nz <= z0 || nx >= x1 || nz >= z1) continue;
                int nt = (nz - z0) * w + (nx - x0);
                if (blocked[nt]) continue;
                int ns = nt * 4 + nd;
                int nc = c + 10 + (nd == dir ? 0 : 6);
                if (nc >= cost[ns]) continue;
                cost[ns] = nc;
                prev[ns] = st;
                open.Enqueue(ns, nc);
            }
        }
        if (goal < 0) return;
        for (int st = goal; st >= 0; st = prev[st])
        {
            int tile = st / 4;
            int tx = tile % w + x0, tz = tile / w + z0;
            if (g.Map.BlockAt(tx, tz) != BlockType.None && g.Map.BlockAt(tx, tz) != BlockType.Lamppost) continue;
            if (g.Map.GroundAt(tx, tz) != GroundType.Stone || !(Math.Abs(tx - bx) <= plazaHalf && Math.Abs(tz - bz) <= plazaHalf))
                g.Map.SetGround(tx, tz, GroundType.Road);
        }
    }

    static BuildingInfo AddBuilding(Gen g, int faction, byte kind, int x, int z, int w, int h, int side, string name)
    {
        BuildingInfo b = new()
        {
            Id = g.NextBuildingId++,
            Faction = (byte)faction,
            Kind = kind,
            Name = name ?? BuildingKind.Name(kind),
            X = x,
            Z = z,
            W = w,
            H = h
        };
        byte data = (byte)faction;
        for (int tz = z; tz < z + h; tz++)
        {
            for (int tx = x; tx < x + w; tx++)
            {
                g.Map.Set(tx, tz, GroundType.Stone, BlockType.BuildingWall, data);
                g.L.TileToBuilding[g.Map.Index(tx, tz)] = b;
            }
        }
        int nx = 0, nz = 0;
        switch (side)
        {
            case South: b.DoorX = x + w / 2; b.DoorZ = z; nz = -1; break;
            case North: b.DoorX = x + w / 2; b.DoorZ = z + h - 1; nz = 1; break;
            case West: b.DoorX = x; b.DoorZ = z + h / 2; nx = -1; break;
            default: b.DoorX = x + w - 1; b.DoorZ = z + h / 2; nx = 1; break;
        }
        g.Map.SetBlock(b.DoorX, b.DoorZ, BlockType.BuildingDoor, data);
        b.OutX = b.DoorX + nx;
        b.OutZ = b.DoorZ + nz;
        // Keep a short path in front of the door clear.
        for (int k = 1; k <= 2; k++)
        {
            int px = b.DoorX + nx * k, pz = b.DoorZ + nz * k;
            byte ground = g.Map.GroundAt(px, pz);
            if (ground == GroundType.Water || ground == GroundType.Void) ground = GroundType.Dirt;
            if (g.Map.BlockAt(px, pz) != BlockType.BaseWall && g.Map.BlockAt(px, pz) != BlockType.BuildingWall)
                g.Map.Set(px, pz, ground, BlockType.None, g.Map.DataAt(px, pz));
        }

        b.MaxHp = kind switch
        {
            BuildingKind.Keep => 9000,
            BuildingKind.Hall => 5000,
            BuildingKind.House => 2500,
            _ => 4000
        };
        b.Hp = b.MaxHp;

        (int rw, int rh) = kind switch
        {
            BuildingKind.Keep => (24, 18),
            BuildingKind.Hall => (16, 12),
            BuildingKind.Sawmill => (14, 10),
            BuildingKind.Medic => (14, 10),
            BuildingKind.House => (10, 8),
            _ => (12, 10)
        };
        Room room = AllocateRoom(g, b, rw, rh, side);
        Furnish(g, b, room);
        g.L.Buildings.Add(b);
        return b;
    }

    /// <summary>
    /// An interior room seen from its exit: u runs along the exit wall (0..W-1), v from the exit wall inwards
    /// (0..H-1). The room is turned so its exit is on the same side as the building's door, so walking in through
    /// a north door you keep walking south inside, away from the exit, instead of straight back out.
    /// </summary>
    readonly struct Room
    {
        public readonly int X, Z, W, H, Side;

        public Room(int x, int z, int w, int h, int side)
        {
            X = x;
            Z = z;
            W = w;
            H = h;
            Side = side;
        }

        /// <summary>World size of the room along x and z.</summary>
        public int WorldW => Side == West || Side == East ? H : W;
        public int WorldH => Side == West || Side == East ? W : H;

        public (int X, int Z) Tile(int u, int v) => Side switch
        {
            South => (X + u, Z + v),
            North => (X + W - 1 - u, Z + H - 1 - v),
            West => (X + v, Z + W - 1 - u),
            _ => (X + H - 1 - v, Z + u)
        };

        public (float X, float Z) Point(float u, float v) => Side switch
        {
            South => (X + u, Z + v),
            North => (X + W - u, Z + H - v),
            West => (X + v, Z + W - u),
            _ => (X + H - v, Z + u)
        };
    }

    static Room AllocateRoom(Gen g, BuildingInfo b, int rw, int rh, int side)
    {
        bool turned = side == West || side == East;
        int ww = turned ? rh : rw, wh = turned ? rw : rh;
        int limit = g.Map.Width - 2;
        if (g.RoomX + ww > limit)
        {
            g.RoomX = g.Size + 2;
            g.RoomZ += g.RoomRowHeight + 3;
            g.RoomRowHeight = 0;
        }
        if (g.RoomZ + wh > g.Size - 2) throw new InvalidOperationException("Interior zone is full; raise WorldGenerator.InteriorWidth.");
        b.InX = g.RoomX;
        b.InZ = g.RoomZ;
        b.InW = ww;
        b.InH = wh;
        g.RoomX += ww + 3;
        g.RoomRowHeight = Math.Max(g.RoomRowHeight, wh);
        Room room = new(b.InX, b.InZ, rw, rh, side);

        byte floor = b.Kind == BuildingKind.Keep ? GroundType.Stone : GroundType.WoodFloor;
        byte data = b.Faction;
        for (int z = b.InZ; z < b.InZ + wh; z++)
        {
            for (int x = b.InX; x < b.InX + ww; x++)
            {
                bool edge = x == b.InX || z == b.InZ || x == b.InX + ww - 1 || z == b.InZ + wh - 1;
                g.Map.Set(x, z, floor, edge ? BlockType.InteriorWall : BlockType.None, data);
            }
        }
        (b.ExitX, b.ExitZ) = room.Tile(rw / 2, 0);
        g.Map.SetBlock(b.ExitX, b.ExitZ, BlockType.InteriorExit, data);
        (b.SpawnX, b.SpawnZ) = room.Tile(rw / 2, 1);
        return room;
    }

    static void Furnish(Gen g, BuildingInfo b, Room r)
    {
        int w = r.W, h = r.H;
        int back = h - 3;
        byte d = b.Faction;
        float vu = w / 2 + 0.5f, vv = back + 0.5f;

        void Put(int u, int v, byte block)
        {
            (int x, int z) = r.Tile(u, v);
            g.Map.SetBlock(x, z, block, d);
        }

        void Spawn(ushort type, int faction, float u, float v, float wander, SpawnCategory cat)
        {
            (float x, float z) = r.Point(u, v);
            AddSpawn(g, type, faction, x, z, wander, cat, b.Id);
        }

        switch (b.Kind)
        {
            case BuildingKind.Keep:
                Put(5, 5, BlockType.Pillar);
                Put(w - 6, 5, BlockType.Pillar);
                Put(5, h - 6, BlockType.MetalWall);
                Put(w - 6, h - 6, BlockType.MetalWall);
                Put(3, h / 2, BlockType.Crate);
                Put(w - 4, h / 2, BlockType.Crate);
                if (b.Faction == FactionId.Hollow)
                {
                    Spawn(EntityTypes.HollowKing, b.Faction, vu, h - 4.5f, 3f, SpawnCategory.HollowBoss);
                    Spawn(EntityTypes.HollowSeer, b.Faction, 3.5f, h - 3.5f, 2f, SpawnCategory.Hollow);
                    Spawn(EntityTypes.HollowGunner, b.Faction, w - 3.5f, h - 3.5f, 2f, SpawnCategory.Hollow);
                }
                else
                {
                    Spawn(Factions.Get(b.Faction).BossType, b.Faction, vu, h - 4.5f, 3f, SpawnCategory.Boss);
                    Spawn(EntityTypes.Guard, b.Faction, 3.5f, 3.5f, 2f, SpawnCategory.Guard);
                    Spawn(EntityTypes.Guard, b.Faction, w - 3.5f, 3.5f, 2f, SpawnCategory.Guard);
                }
                break;
            case BuildingKind.Sawmill:
                Put(2, back, BlockType.SawBench);
                Put(3, back, BlockType.SawBench);
                Put(w - 3, 2, BlockType.Crate);
                Put(w - 3, 3, BlockType.Crate);
                Spawn(EntityTypes.Sawyer, b.Faction, vu, vv, 0f, SpawnCategory.Vendor);
                break;
            case BuildingKind.Workshop:
                Put(2, back, BlockType.Table);
                Put(w - 3, back, BlockType.Table);
                Spawn(EntityTypes.Carpenter, b.Faction, vu, vv, 0f, SpawnCategory.Vendor);
                break;
            case BuildingKind.Quartermaster:
                for (int u = 1; u < w - 1; u += 2) Put(u, h - 2, BlockType.Crate);
                Spawn(EntityTypes.Quartermaster, b.Faction, vu, vv - 1f, 0f, SpawnCategory.Vendor);
                break;
            case BuildingKind.Hall:
                Put(w / 2 - 1, h / 2, BlockType.Table);
                Put(w / 2, h / 2, BlockType.Table);
                Put(3, 3, BlockType.Pillar);
                Put(w - 4, 3, BlockType.Pillar);
                Spawn(EntityTypes.Elder, b.Faction, vu, vv, 0f, SpawnCategory.Vendor);
                break;
            case BuildingKind.Medic:
            {
                // Beds line both side walls and the back wall, heads to the wall, with a table of remedies in the
                // middle of the back row. Revived characters wake on the floor beside a bed.
                List<(float X, float Z)> wake = new();
                void BedAt(int u, int v, int wu, int wv)
                {
                    Put(u, v, BlockType.Bed);
                    wake.Add(r.Point(wu + 0.5f, wv + 0.5f));
                }
                for (int v = 2; v <= h - 4; v += 2)
                {
                    BedAt(1, v, 2, v);
                    BedAt(w - 2, v, w - 3, v);
                }
                foreach (int u in new[] { 3, 5, w - 6, w - 4 })
                    BedAt(u, h - 2, u, h - 3);
                Put(w / 2 - 1, h - 2, BlockType.Table);
                Put(w / 2, h - 2, BlockType.Table);
                g.L.WakeSpots[b.Id] = wake;
                break;
            }
            case BuildingKind.House:
                Put(2, back, BlockType.Table);
                Put(w - 3, back, BlockType.Crate);
                if (b.Faction == FactionId.None)
                    Spawn(EntityTypes.LootBag, FactionId.None, vu, h / 2 + 0.5f, 0f, SpawnCategory.Cache);
                break;
        }
    }

    // ------------------------------------------------------------------ the Hollow

    static void BuildHollowLair(Gen g)
    {
        float r = g.HollowRadius * 0.62f;
        int cx = (int)g.Cx, cz = (int)g.Cz;
        int ri = (int)MathF.Ceiling(r) + 2;
        g.L.Zones.Add(new ZoneInfo { Kind = ZoneKind.HollowLair, Faction = FactionId.Hollow, X = cx - ri, Z = cz - ri, W = ri * 2 + 1, H = ri * 2 + 1 });
        float gapA = g.Rng.NextFloat() * MathUtil.TwoPi;
        for (int z = cz - ri; z <= cz + ri; z++)
        {
            for (int x = cx - ri; x <= cx + ri; x++)
            {
                float d = Dist(x + 0.5f, z + 0.5f, cx + 0.5f, cz + 0.5f);
                if (d > r + 1.5f) continue;
                byte block = BlockType.None;
                if (d >= r - 1f)
                {
                    float a = MathF.Atan2(z - cz, x - cx);
                    float rel = MathUtil.WrapAngle(a - gapA);
                    float sector = (rel + MathF.PI) / MathUtil.TwoPi * 12f; // 12 sectors
                    int si = (int)sector;
                    float within = sector - si;
                    bool gap = (si == 0 || si == 6) && within > 0.3f && within < 0.7f;
                    bool cracked = (si == 3 || si == 9) || (si % 2 == 1 && within > 0.35f && within < 0.65f);
                    block = gap ? BlockType.None : cracked ? BlockType.CrackedWall : BlockType.StoneWall;
                }
                else if (MathUtil.Hash01(g.Seed + 97, x, z) < 0.012f && d > 9f)
                {
                    block = BlockType.Pillar;
                }
                g.Map.Set(x, z, MathUtil.Hash01(g.Seed + 98, x, z) < 0.2f ? GroundType.Ash : GroundType.Blight, block, FactionId.Hollow);
            }
        }
        Reserve(g, cx - ri, cz - ri, ri * 2 + 1, ri * 2 + 1, false);
        BuildingKind.Footprint(BuildingKind.Keep, out int keepW, out int keepH);
        AddBuilding(g, FactionId.Hollow, BuildingKind.Keep, cx - 5, cz - 3, keepW, keepH, South, "Hollow Keep");

        int inside = 0;
        for (int attempt = 0; attempt < 600 && inside < 21; attempt++)
        {
            float a = g.Rng.NextFloat() * MathUtil.TwoPi;
            float d = g.Rng.Range(8f, r - 4f);
            float x = cx + 0.5f + MathF.Cos(a) * d, z = cz + 0.5f + MathF.Sin(a) * d;
            if (!Free(g, x, z)) continue;
            ushort type = inside < 10 ? EntityTypes.Husk : inside < 16 ? EntityTypes.HollowGunner : EntityTypes.HollowSeer;
            AddSpawn(g, type, FactionId.Hollow, x, z, 4f, SpawnCategory.Hollow);
            inside++;
        }
        // Stragglers roam the surrounding blight.
        int outside = 0;
        for (int attempt = 0; attempt < 600 && outside < 10; attempt++)
        {
            float a = g.Rng.NextFloat() * MathUtil.TwoPi;
            float d = g.Rng.Range(r + 4f, g.HollowRadius + 6f);
            float x = cx + 0.5f + MathF.Cos(a) * d, z = cz + 0.5f + MathF.Sin(a) * d;
            if (!Free(g, x, z)) continue;
            AddSpawn(g, outside % 3 == 2 ? EntityTypes.HollowGunner : EntityTypes.Husk, FactionId.Hollow, x, z, 6f, SpawnCategory.Hollow);
            outside++;
        }
    }

    // ------------------------------------------------------------------ wild houses

    static void WildHouses(Gen g)
    {
        int want = Math.Max(6, g.Size * g.Size / 18000);
        int made = 0;
        for (int attempt = 0; attempt < want * 60 && made < want; attempt++)
        {
            BuildingKind.Footprint(BuildingKind.House, out int w, out int h);
            int x = g.Rng.Range(Border + 8, g.Size - Border - 8 - w);
            int z = g.Rng.Range(Border + 8, g.Size - Border - 8 - h);
            if (NearAnyBase(g, x, z, BaseHalf + 12)) continue;
            if (Dist(x, z, g.Cx, g.Cz) < g.HollowRadius + 8f) continue;
            bool blocked = false;
            foreach (var r in g.Reserved)
                if (RectsOverlap(x - 3, z - 3, w + 6, h + 6, r.X, r.Z, r.W, r.H)) { blocked = true; break; }
            if (blocked) continue;
            int water = 0;
            for (int tz = z - 1; tz <= z + h; tz++)
                for (int tx = x - 1; tx <= x + w; tx++)
                    if (g.Map.GroundAt(tx, tz) == GroundType.Water) water++;
            if (water > 0) continue;
            for (int tz = z - 2; tz <= z + h + 1; tz++)
                for (int tx = x - 2; tx <= x + w + 1; tx++)
                    g.Map.SetBlock(tx, tz, BlockType.None, 0);
            AddBuilding(g, FactionId.None, BuildingKind.House, x, z, w, h, g.Rng.Next(4), "Abandoned House");
            Reserve(g, x - 2, z - 2, w + 4, h + 4, false);
            made++;
        }
    }

    // ------------------------------------------------------------------ helpers

    static bool Structural(byte block) =>
        block == BlockType.BuildingWall || block == BlockType.BuildingDoor || block == BlockType.BaseWall ||
        block == BlockType.InteriorWall || block == BlockType.InteriorExit || block == BlockType.Lamppost;

    static void AddSpawn(Gen g, ushort type, int faction, float x, float z, float wander, SpawnCategory cat, int buildingId = -1)
    {
        int tx = (int)MathF.Floor(x), tz = (int)MathF.Floor(z);
        if (buildingId < 0 && Structural(g.Map.BlockAt(tx, tz)))
        {
            // Never punch holes in buildings: move the spawn to the nearest open tile instead.
            bool found = false;
            for (int r = 1; r <= 8 && !found; r++)
            {
                for (int dz = -r; dz <= r && !found; dz++)
                {
                    for (int dx = -r; dx <= r && !found; dx++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dz) != r) continue;
                        int nx = tx + dx, nz = tz + dz;
                        if (g.Map.BlocksMovement(nx, nz, 0) || g.Map.BlockAt(nx, nz) != BlockType.None) continue;
                        tx = nx;
                        tz = nz;
                        found = true;
                    }
                }
            }
            x = tx + 0.5f;
            z = tz + 0.5f;
        }
        g.L.Spawns.Add(new SpawnPoint
        {
            Type = type,
            Faction = faction,
            X = x,
            Z = z,
            WanderRadius = wander,
            Category = cat,
            BuildingId = buildingId
        });
        if (buildingId < 0 && g.Map.BlockAt(tx, tz) != BlockType.None && !Structural(g.Map.BlockAt(tx, tz)))
            g.Map.SetBlock(tx, tz, BlockType.None, g.Map.DataAt(tx, tz));
        if (g.Map.GroundAt(tx, tz) == GroundType.Water) g.Map.SetGround(tx, tz, GroundType.Dirt);
    }

    static bool Free(Gen g, float x, float z)
    {
        int tx = (int)MathF.Floor(x), tz = (int)MathF.Floor(z);
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (g.Map.BlocksMovement(tx + dx, tz + dz, 0)) return false;
        return true;
    }

    static void Reserve(Gen g, int x, int z, int w, int h, bool _) => g.Reserved.Add((x, z, w, h));

    static bool NearAnyBase(Gen g, float x, float z, float dist)
    {
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            if (MathF.Abs(x - g.BaseX[f]) < dist && MathF.Abs(z - g.BaseZ[f]) < dist) return true;
        return false;
    }

    static bool RectsOverlap(int ax, int az, int aw, int ah, int bx, int bz, int bw, int bh)
        => ax < bx + bw && bx < ax + aw && az < bz + bh && bz < az + ah;

    static float Dist(float x0, float z0, float x1, float z1)
    {
        float dx = x1 - x0, dz = z1 - z0;
        return MathF.Sqrt(dx * dx + dz * dz);
    }
}
