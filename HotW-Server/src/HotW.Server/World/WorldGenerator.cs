using HotW.Shared;

namespace HotW.Server.World;

/// <summary>
/// Builds an instance's world from its seed. The same seed always gives the same world, so only the tiles
/// that changed since generation need to be saved.
///
/// Layout: five faction biomes arranged around the Hollow's blight at the centre. Each biome holds its
/// faction's base (buildings joined by small paths around an open plaza, and NPCs). No roads lead between the bases: the wild is
/// meant to feel unknown. For now (GameplayConfig.OtherBiomes off) the whole map is West Wood with only The Wicked's
/// neighbourhood, in the middle: the other biomes, their bases and the Hollow's blight and lair come back as their art is
/// made. The strip of map to the right of the playable world (x >= MainWidth) holds the
/// interior rooms of every enterable building; each room's exit is on the same side as the building's door.
/// </summary>
public static partial class WorldGenerator
{
    /// <summary>
    /// Bump whenever the same seed would give a different world. Saved tile edits only fit the world they were
    /// made in, so an instance saved by another version drops them (see Instance.BuildWorld).
    /// 4: trees, boulders and hedges record their biome in the tile data (TileMap.NaturalBiome).
    /// 5: ruins and the Hollow's ring are built of RuinWall instead of StoneWall (which is now only natural rock),
    ///    and faction plazas are paved with road, like the paths that lead to them.
    /// 6: bushes grow in clumps, boulders gather near rock walls and sometimes lie in packs.
    /// 7: faction bases have no keep (and so no boss); the middle of the plaza is left open for a well.
    /// 8: villages: a small round plaza with a well, buildings packed around it, forest growing back around the
    ///    clearing, braziers, and (for The Wicked) ritual fires, fences, posts, sheds and clutter; The Wicked's
    ///    sawmill has an open deck with a saw bench.
    /// 9: The Wicked live in a neighbourhood instead of a village: modelled houses (shaped footprints) spread along
    ///    gravel streets with lawns, driveways, mailboxes, chain-link, bins, drums and the odd parked car, in a
    ///    larger clearing; their other buildings are gone for now.
    /// 10: The neighbourhood follows the art's street preview: one-tile streets and walks, houses two tiles apart
    ///    behind small fenced front gardens (the only lawn), no drives, cars two tiles wide, the woods close behind.
    /// 11: The neighbourhood is small (two houses per house model, give or take one) on a short main street and at
    ///    most one side street (with walls, a street out to each gate); houses seldom face each other across a
    ///    street; two or three cars, the two car models taking turns.
    /// 12: unless the other biomes are on, the whole map is West Wood: The Wicked's neighbourhood in the middle, no
    ///    other faction bases, no Hollow blight or lair (ruins and abandoned houses stay).
    /// 13: the woods round The Wicked's neighbourhood thin out gradually past its square instead of stopping at its
    ///    edge, and its trails run on out through them.
    /// 14: ruins are rare (three on a 512 map); lakes and rock outcrops die away towards The Wicked's
    ///    neighbourhood instead of being cut off straight by its square; lake shores meander (no straight sides).
    /// 15: house floors follow exterior footprints. The outdoor generator and room reservations are unchanged.
    /// </summary>
    public const int Version = 15;

    public static bool SameOutdoors(int oldSignature, int current) =>
        current / 100 == 15 && oldSignature == current - 100;

    /// <summary>Identifies the world a save was made in: the generator version and its options.</summary>
    public static int Signature(bool baseWalls, bool otherBiomes) => Version * 100 + (otherBiomes ? 10 : 0) + (baseWalls ? 1 : 0);

    public const int InteriorWidth = 128;
    const int BaseHalf = 24;
    /// <summary>The Wicked's neighbourhood needs a bigger clearing than a village.</summary>
    const int SuburbHalf = 40;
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
        /// <summary>All five biomes and the Hollow; otherwise West Wood alone (see the class summary).</summary>
        public bool OtherBiomes;
        public readonly List<(int X, int Z, int W, int H)> Reserved = new();
        /// <summary>The walled ruins in the wild, which the woods round a village leave alone.</summary>
        public readonly List<(int X, int Z, int W, int H)> RuinRects = new();
    }

    /// <summary>
    /// Generates a world. baseWalls = surround each faction base with a wall (off by default); otherBiomes = all five
    /// biomes and the Hollow instead of West Wood alone (off by default).
    /// </summary>
    public static WorldLayout Generate(uint seed, int size, out TileMap map, bool baseWalls = false, bool otherBiomes = false)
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
            BaseWalls = baseWalls,
            OtherBiomes = otherBiomes
        };
        PlaceBases(g);
        AssignBiomes(g);
        Terrain(g);
        Ruins(g);
        MakeBorder(g);
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            if (HasBase(g, f)) BuildFactionBase(g, f);
        if (g.OtherBiomes)
        {
            BuildHollowLair(g);
        }
        else
        {
            // The other factions have no base: their characters start in The Wicked's neighbourhood.
            for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            {
                if (HasBase(g, f)) continue;
                g.L.PlayerSpawnX[f] = g.L.PlayerSpawnX[FactionId.Wicked];
                g.L.PlayerSpawnZ[f] = g.L.PlayerSpawnZ[FactionId.Wicked];
            }
        }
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
        for (int i = 0; i < g.Order.Length; i++)
        {
            int f = g.Order[i];
            float margin = BaseHalfOf(f) + 16;
            float a = a0 + i * MathUtil.TwoPi / g.Order.Length + g.Rng.Range(-0.15f, 0.15f);
            float r = radius + g.Rng.Range(-g.Size * 0.025f, g.Size * 0.025f);
            g.BaseX[f] = MathF.Round(Math.Clamp(g.Cx + MathF.Cos(a) * r, margin, g.Size - margin));
            g.BaseZ[f] = MathF.Round(Math.Clamp(g.Cz + MathF.Sin(a) * r, margin, g.Size - margin));
        }
        g.HollowRadius = g.Size * 0.12f;
        if (!g.OtherBiomes)
        {
            // West Wood alone: The Wicked's neighbourhood in the middle, with forest all round.
            g.BaseX[FactionId.Wicked] = MathF.Round(g.Cx);
            g.BaseZ[FactionId.Wicked] = MathF.Round(g.Cz);
        }
    }

    /// <summary>Whether a faction's base is built: all of them with the other biomes, otherwise only The Wicked's.</summary>
    static bool HasBase(Gen g, int f) => g.OtherBiomes || f == FactionId.Wicked;

    static void AssignBiomes(Gen g)
    {
        int size = g.Size;
        if (!g.OtherBiomes)
        {
            Array.Fill(g.L.Biome, (byte)FactionId.Wicked);
            return;
        }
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
            case FactionId.Wicked: return 0.10f;
            case FactionId.Mirefolk: return 0.07f;
            case FactionId.Frostbound: return 0.055f;
            case FactionId.Ashborn: return 0.025f;
            case FactionId.Dunewalkers: return 0.012f;
            case FactionId.Hollow: return 0.02f;
            default: return 0.04f;
        }
    }

    // Natural prop placement (see Terrain).
    const float BoulderSlope = 0.63f, BoulderNearRock = 0.13f, BoulderPack = 0.84f, BoulderPackChance = 0.3f;
    const float BushClump = 0.79f, BushClumpChance = 0.45f;

    /// <summary>
    /// Lakes and rock outcrops give way to a base's square: within ShoreMargin tiles of it (a ragged distance, see
    /// BaseDryness) the water level rises and the rock level falls by up to ShoreRise, so a lake or outcrop that
    /// reaches the square shrinks back along its own outline instead of being cut off straight by the square's edge.
    /// </summary>
    const int ShoreMargin = 18;
    const float ShoreRise = 0.36f;

    /// <summary>
    /// How far (tiles, either way) the water noise is pushed about by a slower noise of WetWarpScale tiles: the
    /// plain noise is built on a square grid, and lakes drawn straight from it have straight sides and square
    /// corners.
    /// </summary>
    const float WetWarp = 26f, WetWarpScale = 17f;

    /// <summary>
    /// 0 more than ShoreMargin tiles from any base's square (or its cleared ring), rising smoothly to 1 at its edge
    /// and inside it. The distance wavers with noise so the shore does not follow the square.
    /// </summary>
    static float BaseDryness(Gen g, int x, int z)
    {
        float best = 0f;
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
        {
            if (!HasBase(g, f)) continue;
            int half = BaseHalfOf(f) + (g.BaseWalls ? 4 : 0);
            int dx = Math.Max(0, Math.Abs(x - (int)g.BaseX[f]) - half), dz = Math.Max(0, Math.Abs(z - (int)g.BaseZ[f]) - half);
            int out_ = Math.Max(dx, dz);
            if (out_ > ShoreMargin + 8) continue;
            float d = out_ + (Noise.Fbm(g.Seed + 347, x / 9f, z / 9f, 3) - 0.5f) * 16f;
            float t = Math.Clamp(1f - d / ShoreMargin, 0f, 1f);
            best = Math.Max(best, t * t * (3f - 2f * t));
        }
        return best;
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
                // The water noise is read through a warp (WetWarp), so shores meander instead of running straight
                // along the noise's grid.
                float wx = x + (Noise.Fbm(s + 33, x / WetWarpScale, z / WetWarpScale, 2) - 0.5f) * WetWarp;
                float wz = z + (Noise.Fbm(s + 35, x / WetWarpScale, z / WetWarpScale, 2) - 0.5f) * WetWarp;
                float wet = Noise.Fbm(s + 31, wx / 30f, wz / 30f, 3);
                float rock = Noise.Fbm(s + 41, x / 11f, z / 11f, 2);
                float forest = Noise.Fbm(s + 51, x / 22f, z / 22f, 3);
                if (patch > 0.64f) ground = PatchGround(biome);
                float waterLevel = biome == FactionId.Dunewalkers || biome == FactionId.Hollow || biome == FactionId.Ashborn ? 0.79f : 0.71f;
                // Lakes and rock outcrops die away towards a base's square rather than being cut off by it.
                float dry = ShoreRise * BaseDryness(g, x, z);
                waterLevel += dry;
                rock -= dry;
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
                    // Boulders: a few anywhere, many more on the slopes around rock walls (the rock noise just
                    // under the wall level), and packs where a small-scale noise peaks.
                    float nearRock = MathUtil.Clamp01((rock - BoulderSlope) / (0.73f - BoulderSlope));
                    float pack = Noise.Fbm(s + 81, x / 3f, z / 3f, 2);
                    float boulder = 0.003f + BoulderNearRock * nearRock * nearRock + (pack > BoulderPack ? BoulderPackChance : 0f);
                    // Bushes grow in clumps: rarely alone, densely where their own noise peaks.
                    float bush = 0f;
                    if (biome == FactionId.Wicked || biome == FactionId.Mirefolk)
                    {
                        float clump = Noise.Fbm(s + 91, x / 3.5f, z / 3.5f, 2);
                        bush = 0.0015f + (clump > BushClump ? BushClumpChance : 0f);
                    }
                    if (h < density) block = BlockType.Tree;
                    else if (h < density + boulder) block = BlockType.Boulder;
                    else if (h < density + boulder + bush) block = BlockType.Hedge;
                }
                // Wild props remember their biome, so each biome can have its own trees (tree_1 is West Wood's).
                g.Map.Set(x, z, ground, block, TileMap.IsNaturalProp(block) ? (byte)biome : (byte)0);
            }
        }
    }

    /// <summary>
    /// Map tiles per ruin: a 512 map has three. Ruins are rare (they were one per 9000 tiles, about 29 on a 512
    /// map), as they are to become dungeon entrances.
    /// </summary>
    const int TilesPerRuin = 80000;

    /// <summary>A few crumbling walled ruins out in the wild (see TilesPerRuin).</summary>
    static void Ruins(Gen g)
    {
        int count = Math.Max(1, g.Size * g.Size / TilesPerRuin);
        for (int attempt = 0; attempt < count * 30 && g.RuinRects.Count < count; attempt++)
        {
            int w = g.Rng.Range(6, 12), h = g.Rng.Range(6, 12);
            int x0 = g.Rng.Range(Border + 6, g.Size - w - Border - 6);
            int z0 = g.Rng.Range(Border + 6, g.Size - h - Border - 6);
            if (NearAnyBase(g, x0 + w / 2f, z0 + h / 2f, 14)) continue;
            if (g.OtherBiomes && Dist(x0 + w / 2f, z0 + h / 2f, g.Cx, g.Cz) < g.HollowRadius * 0.8f) continue;
            g.RuinRects.Add((x0, z0, w, h));
            int roll = g.Rng.Next(100);
            byte wall = roll < 35 ? BlockType.MetalWall : roll < 65 ? BlockType.CrackedWall : BlockType.RuinWall;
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

    /// <summary>
    /// Lays a one-tile road from a building's door to the plaza, going around other buildings and preferring
    /// straight runs (Dijkstra over tiles and headings, with a cost for every turn). Every tile of the way,
    /// including the plaza tile it ends on, goes into path.
    /// </summary>
    static void BasePath(Gen g, int sx, int sz, int x0, int z0, int x1, int z1, Func<int, int, bool> isGoal,
        List<(int X, int Z, int W, int H)> buildings, Func<int, int, bool> avoid, HashSet<(int, int)> path,
        Func<int, int, int> extraCost = null, byte ground = GroundType.Road)
    {
        int w = x1 - x0 + 1, h = z1 - z0 + 1;
        bool[] blocked = new bool[w * h];
        foreach (var r in buildings)
            for (int z = r.Z; z < r.Z + r.H; z++)
                for (int x = r.X; x < r.X + r.W; x++)
                    if (x >= x0 && x <= x1 && z >= z0 && z <= z1) blocked[(z - z0) * w + (x - x0)] = true;
        if (sx < x0 || sx > x1 || sz < z0 || sz > z1) return;

        int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
        int states = w * h * 4;
        int[] cost = new int[states];
        int[] prev = new int[states];
        Array.Fill(cost, int.MaxValue);
        Array.Fill(prev, -1);
        PriorityQueue<int, int> open = new();
        int start = (sz - z0) * w + (sx - x0);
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
            if (isGoal(tx, tz))
            {
                goal = st;
                break;
            }
            for (int nd = 0; nd < 4; nd++)
            {
                int nx = tx + dx[nd], nz = tz + dz[nd];
                if (nx <= x0 || nz <= z0 || nx >= x1 || nz >= z1) continue;
                int nt = (nz - z0) * w + (nx - x0);
                if (blocked[nt] || (avoid != null && avoid(nx, nz))) continue;
                int ns = nt * 4 + nd;
                // Existing paths are cheaper, so routes merge into lanes instead of running side by side.
                int nc = c + (path.Contains((nx, nz)) ? 4 : 10) + (nd == dir ? 0 : 6) + (extraCost != null ? extraCost(nx, nz) : 0);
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
            if (g.Map.BlockAt(tx, tz) != BlockType.None) continue;
            if (isGoal(tx, tz) && g.Map.GroundAt(tx, tz) == GroundType.Road) continue;
            g.Map.SetGround(tx, tz, ground);
            path.Add((tx, tz));
        }
    }

    static BuildingInfo AddBuilding(Gen g, int faction, byte kind, int x, int z, int w, int h, int side, string name)
    {
        BuildingInfo b = NewBuilding(g, faction, kind, x, z, w, h, name);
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
        FinishBuilding(g, b, nx, nz, side);
        return b;
    }

    /// <summary>
    /// A modelled home (HouseStyle) whose turned bounds start at (x, z), its door facing the way turns gives (south
    /// 0, west 1, north 2, east 3). Only the tiles its shape covers are building; its open corners stay yard.
    /// </summary>
    static BuildingInfo AddStyledHouse(Gen g, int faction, byte style, int x, int z, int turns, string name, byte under)
    {
        HouseStyle.WorldSize(style, turns, out int w, out int h);
        BuildingInfo b = NewBuilding(g, faction, BuildingKind.House, x, z, w, h, name);
        b.Style = style;
        byte data = (byte)faction;
        HouseStyle.Size(style, out int mw, out int mh);
        for (int row = 0; row < mh; row++)
        {
            for (int col = 0; col < mw; col++)
            {
                if (!HouseStyle.Solid(style, col, row)) continue;
                HouseStyle.CellTile(style, turns, x, z, col, row, out int tx, out int tz);
                g.Map.Set(tx, tz, under, BlockType.BuildingWall, data);
                g.L.TileToBuilding[g.Map.Index(tx, tz)] = b;
            }
        }
        HouseStyle.DoorCell(style, out int dc, out int dr);
        HouseStyle.CellTile(style, turns, x, z, dc, dr, out b.DoorX, out b.DoorZ);
        Scenery.TurnOffset(0f, -1f, turns, out float fx, out float fz);
        int nx = (int)MathF.Round(fx), nz = (int)MathF.Round(fz);
        int side = nx < 0 ? West : nx > 0 ? East : nz > 0 ? North : South;
        FinishBuilding(g, b, nx, nz, side);
        return b;
    }

    static BuildingInfo NewBuilding(Gen g, int faction, byte kind, int x, int z, int w, int h, string name) => new()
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

    /// <summary>The door (already placed at DoorX, DoorZ) facing (nx, nz), hit points, the interior and its furniture.</summary>
    static void FinishBuilding(Gen g, BuildingInfo b, int nx, int nz, int side)
    {
        byte data = b.Faction;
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

        b.MaxHp = b.Kind switch
        {
            BuildingKind.Keep => 9000,
            BuildingKind.Hall => 5000,
            BuildingKind.House => 2500,
            _ => 4000
        };
        b.Hp = b.MaxHp;

        (int rw, int rh) = b.Kind switch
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
        // Keep the former 10 by 8 reservation so other rooms retain their addresses in v14 saves.
        if (b.Kind == BuildingKind.House)
        {
            b.InW = b.W + 2;
            b.InH = b.H + 2;
            if (b.InW > ww || b.InH > wh) throw new InvalidOperationException("House exceeds room reservation.");
            return HouseRoom(g, b, side);
        }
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

    static Room HouseRoom(Gen g, BuildingInfo b, int side)
    {
        for (int z = b.InZ; z < b.InZ + b.InH; z++)
            for (int x = b.InX; x < b.InX + b.InW; x++)
            {
                if (!HousePlan.Floor(b, x, z))
                {
                    bool rim = false;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++) rim |= HousePlan.Floor(b, x + i, z + j);
                    if (rim) g.Map.Set(x, z, GroundType.WoodFloor, BlockType.InteriorWall, b.Faction);
                    continue;
                }
                HousePlan.Local(b, x, z, out int u, out int v);
                string prop = HousePlan.Furniture(b, u, v);
                byte block = prop == null ? BlockType.None :
                    prop is "fridge" or "case" or "tv" ? BlockType.Crate : BlockType.Table;
                g.Map.Set(x, z, GroundType.WoodFloor, block, b.Faction);
            }
        b.SpawnX = b.InX + 1 + b.DoorX - b.X;
        b.SpawnZ = b.InZ + 1 + b.DoorZ - b.Z;
        b.ExitX = b.SpawnX + b.OutX - b.DoorX;
        b.ExitZ = b.SpawnZ + b.OutZ - b.DoorZ;
        g.Map.SetBlock(b.ExitX, b.ExitZ, BlockType.InteriorExit, b.Faction);
        return new Room(b.InX, b.InZ, HousePlan.Width(b) + 2, HousePlan.Depth(b) + 2, side);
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
                    block = gap ? BlockType.None : cracked ? BlockType.CrackedWall : BlockType.RuinWall;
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
            if (NearAnyBase(g, x, z, 12)) continue;
            if (g.OtherBiomes && Dist(x, z, g.Cx, g.Cz) < g.HollowRadius + 8f) continue;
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
            AddBuilding(g, FactionId.None, BuildingKind.House, x, z, w, h, g.Rng.Next(4), "Hillbilly Hut");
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

    /// <summary>Whether a point is within a faction base's square, grown by margin.</summary>
    static bool NearAnyBase(Gen g, float x, float z, float margin)
    {
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
        {
            if (!HasBase(g, f)) continue;
            float dist = BaseHalfOf(f) + margin;
            if (MathF.Abs(x - g.BaseX[f]) < dist && MathF.Abs(z - g.BaseZ[f]) < dist) return true;
        }
        return false;
    }

    /// <summary>Half the side of a faction's base square (the square is 2 * half + 1 tiles across).</summary>
    static int BaseHalfOf(int f) => f == FactionId.Wicked ? SuburbHalf : BaseHalf;

    static bool RectsOverlap(int ax, int az, int aw, int ah, int bx, int bz, int bw, int bh)
        => ax < bx + bw && bx < ax + aw && az < bz + bh && bz < az + ah;

    static float Dist(float x0, float z0, float x1, float z1)
    {
        float dx = x1 - x0, dz = z1 - z0;
        return MathF.Sqrt(dx * dx + dz * dz);
    }
}
