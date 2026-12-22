using HotW.Shared;
using HotW.Server.Core;

namespace HotW.Server.World;

/// <summary>
/// Faction villages: a small, irregular plaza with a well at its heart, the buildings packed close around it
/// with short paths to their doors, and the forest growing back in a few tiles from anything built, so each
/// village is a clearing hidden deep in the woods with a trail or two leading out. Braziers light the paths.
/// The Wicked's village (the only one with its own art so far) is also dressed with ritual fires, iron fence
/// panels and brick posts scattered at random, a barn and a shack, sedge and refuse sacks, and its sawmill
/// has an open deck with an outdoor saw bench.
/// </summary>
public static partial class WorldGenerator
{
    /// <summary>Radius of the paved plaza around the well, before its edge is roughened.</summary>
    const float PlazaRadius = 3.3f;

    // Occupancy of the village square while it is laid out.
    const byte OccFree = 0, OccSolid = 1, OccPath = 2, OccKeepClear = 3;

    sealed class Village
    {
        public Gen G;
        public int F, Bx, Bz, X0, Z0, X1, Z1, W;
        public float Cx, Cz;
        public byte[] Occ;
        public bool[] Plaza;
        public readonly List<(int X, int Z, int W, int H)> Rects = new();
        public readonly List<BuildingInfo> Buildings = new();
        public readonly HashSet<(int, int)> Paths = new();
        public readonly List<(int X, int Z)> Doors = new();
        /// <summary>How far the buildings reach from the middle: scenery stays within it, fires sit at its edge.</summary>
        public float Reach;
        /// <summary>Half the side of the square (BaseHalfOf).</summary>
        public int Half;
        /// <summary>Where the faction's players appear: just south of the well, or on The Wicked's main street.</summary>
        public float SpawnX, SpawnZ;

        public bool In(int x, int z) => x > X0 && z > Z0 && x < X1 && z < Z1;
        public int I(int x, int z) => (z - Z0) * W + (x - X0);
        public byte At(int x, int z) => In(x, z) ? Occ[I(x, z)] : OccSolid;
        public void Set(int x, int z, byte o) { if (In(x, z)) Occ[I(x, z)] = o; }
        public bool IsPlaza(int x, int z) => In(x, z) && Plaza[I(x, z)];
        public float DistC(float x, float z) => Dist(x, z, Cx, Cz);

        /// <summary>Free for scenery: nothing there, not a path or plaza, and not in front of a door.</summary>
        public bool Free(int x, int z) => In(x, z) && Occ[I(x, z)] == OccFree && G.Map.BlockAt(x, z) == BlockType.None;
    }

    static void BuildFactionBase(Gen g, int f)
    {
        int bx = (int)g.BaseX[f], bz = (int)g.BaseZ[f];
        int half = BaseHalfOf(f);
        int x0 = bx - half, z0 = bz - half, x1 = bx + half, z1 = bz + half;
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

        Village v = new()
        {
            G = g, F = f, Bx = bx, Bz = bz, X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, W = x1 - x0 + 1,
            Cx = bx + 0.5f, Cz = bz + 0.5f, Half = half, SpawnX = bx + 0.5f, SpawnZ = bz + 0.5f - 3f
        };
        v.Occ = new byte[v.W * v.W];
        v.Plaza = new bool[v.W * v.W];

        // The square is cleared first (ground, walls); the forest grows back into it at the end.
        for (int z = z0; z <= z1; z++)
        {
            for (int x = x0; x <= x1; x++)
            {
                bool edge = x == x0 || x == x1 || z == z0 || z == z1;
                bool gate = Math.Abs(x - bx) <= 2 || Math.Abs(z - bz) <= 2;
                byte block = g.BaseWalls && edge && !gate ? BlockType.BaseWall : BlockType.None;
                g.Map.Set(x, z, biomeGround, block, fb);
                if (edge) v.Set(x, z, OccSolid);
            }
        }
        Reserve(g, x0, z0, x1 - x0 + 1, z1 - z0 + 1, false);

        if (f == FactionId.Wicked)
        {
            // The Wicked live in a neighbourhood of modelled houses (WorldGenerator.Suburb), which grows its own
            // woods back.
            LayOutSuburb(v);
            VillageSpawns(v);
            return;
        }

        // A small plaza with a ragged, roughly round edge.
        for (int z = bz - 7; z <= bz + 7; z++)
        {
            for (int x = bx - 7; x <= bx + 7; x++)
            {
                float d = Dist(x + 0.5f, z + 0.5f, v.Cx, v.Cz);
                float edge = PlazaRadius + (Noise.Fbm(g.Seed + 301, x / 2.5f, z / 2.5f, 2) - 0.5f) * 1.4f;
                if (d > edge) continue;
                v.Plaza[v.I(x, z)] = true;
                v.Set(x, z, OccPath);
                g.Map.SetGround(x, z, GroundType.Road);
            }
        }

        // The well stands at the heart of the plaza (its model's pivot is the middle of tile bx, bz).
        PlaceScenery(v, BlockType.Well, bx, bz, 0, force: true);

        // Buildings, packed close around the plaza. The medic goes first: revived characters wake up there.
        byte[] kinds =
        {
            BuildingKind.Medic, BuildingKind.Sawmill, BuildingKind.Hall, BuildingKind.Workshop,
            BuildingKind.Quartermaster, BuildingKind.House, BuildingKind.House
        };
        foreach (byte kind in kinds) PlaceVillageBuilding(v, kind);

        // The Wicked's closed outbuildings sit among the houses.
        if (f == FactionId.Wicked)
        {
            PlaceOutbuilding(v, BlockType.Barn);
            PlaceOutbuilding(v, BlockType.Shack);
        }

        foreach (var r in v.Rects)
            foreach ((int cx, int cz) in new[] { (r.X, r.Z), (r.X + r.W, r.Z), (r.X, r.Z + r.H), (r.X + r.W, r.Z + r.H) })
                v.Reach = MathF.Max(v.Reach, v.DistC(cx, cz));

        // Short paths from every door to the plaza, merging where they can.
        Func<int, int, bool> plaza = v.IsPlaza;
        foreach ((int dx, int dz) in v.Doors)
            BasePath(g, dx, dz, x0, z0, x1, z1, plaza, v.Rects, (x, z) => v.At(x, z) == OccSolid, v.Paths);
        // Trails lead out of the clearing through the forest: to the gates when there are walls.
        // Trails lead out of the clearing through the forest (to the gates when there are walls): worn dirt
        // that wanders a little.
        HashSet<(int, int)> trails = new();
        foreach ((int tx, int tz) in TrailEnds(v))
            BasePath(g, tx, tz, x0, z0, x1, z1, (x, z) => plaza(x, z) || v.Paths.Contains((x, z)), v.Rects, (x, z) => v.At(x, z) == OccSolid && v.In(x, z), trails,
                (x, z) => (int)(MathUtil.Hash01(g.Seed + 307, x, z) * 14f), GroundType.Dirt);
        foreach (var t in trails) if (!v.Paths.Contains(t)) v.Set(t.Item1, t.Item2, OccPath);
        foreach ((int px, int pz) in v.Paths) v.Set(px, pz, OccPath);
        foreach ((int dx, int dz) in v.Doors) v.Set(dx, dz, OccKeepClear);

        PlaceBraziers(v);
        if (f == FactionId.Wicked) DressWickedVillage(v);
        RegrowForest(v);
        VillageSpawns(v);
    }

    // ------------------------------------------------------------------ buildings

    static void PlaceVillageBuilding(Village v, byte kind)
    {
        Gen g = v.G;
        BuildingKind.Footprint(kind, out int w, out int h);
        for (int attempt = 0; attempt < 900; attempt++)
        {
            // Start close to the plaza and drift outwards, so the village stays tight.
            float reach = PlazaRadius + 2.5f + attempt / 45f + MathF.Max(w, h) * 0.5f;
            float a = g.Rng.NextFloat() * MathUtil.TwoPi;
            float cx = v.Cx + MathF.Cos(a) * reach, cz = v.Cz + MathF.Sin(a) * reach;
            int x = (int)MathF.Round(cx - w / 2f), z = (int)MathF.Round(cz - h / 2f);
            if (!FitsVillage(v, x, z, w, h, 2)) continue;
            if (g.BaseWalls && GateLine(v, x, z, w, h)) continue;
            // Doors face the plaza.
            float cxB = x + w / 2f, czB = z + h / 2f;
            int side = Math.Abs(cxB - v.Bx) < Math.Abs(czB - v.Bz) ? (czB < v.Bz ? North : South) : (cxB < v.Bx ? East : West);
            BuildingInfo b = AddBuilding(g, v.F, kind, x, z, w, h, side, null);
            v.Buildings.Add(b);
            v.Rects.Add((x, z, w, h));
            for (int tz = z; tz < z + h; tz++)
                for (int tx = x; tx < x + w; tx++)
                    v.Set(tx, tz, OccSolid);
            v.Doors.Add((b.OutX, b.OutZ));
            v.Set(b.OutX, b.OutZ, OccKeepClear);
            if (kind == BuildingKind.Sawmill && BuildingKind.HasOpenDeck(kind, v.F)) OpenDeck(g, b);
            return;
        }
        Log.Warn($"World: no room for a {BuildingKind.Name(kind)} in faction {v.F}'s village.");
    }

    /// <summary>Whether a w x h rectangle (plus a margin) lies inside the village, clear of the plaza and other buildings.</summary>
    static bool FitsVillage(Village v, int x, int z, int w, int h, int margin)
    {
        if (x - margin <= v.X0 + 2 || z - margin <= v.Z0 + 2 || x + w + margin >= v.X1 - 2 || z + h + margin >= v.Z1 - 2) return false;
        for (int tz = z - margin; tz < z + h + margin; tz++)
            for (int tx = x - margin; tx < x + w + margin; tx++)
            {
                if (v.IsPlaza(tx, tz)) return false;
                bool inside = tx >= x && tx < x + w && tz >= z && tz < z + h;
                byte o = v.At(tx, tz);
                if (o == OccSolid || (inside && o != OccFree)) return false;
                if (o == OccKeepClear) return false;
            }
        return true;
    }

    static bool GateLine(Village v, int x, int z, int w, int h)
    {
        return RectsOverlap(x - 1, z - 1, w + 2, h + 2, v.Bx - 3, v.Z0, 7, v.Z1 - v.Z0 + 1) ||
               RectsOverlap(x - 1, z - 1, w + 2, h + 2, v.X0, v.Bz - 3, v.X1 - v.X0 + 1, 7);
    }

    /// <summary>
    /// The Wicked's sawmill model has an open timber deck along one end, under a low roof (see the art notes):
    /// those tiles are walkable, with the outdoor saw bench on one of them. The deck's last row holds the log
    /// stack and stays solid. Tiles are worked out in the model's own frame, then placed as the client places
    /// the model (BuildingKind.ModelToWorld).
    /// </summary>
    static void OpenDeck(Gen g, BuildingInfo b)
    {
        byte data = b.Faction;
        List<int> deck = BuildingKind.DeckTiles(b);
        for (int i = 0; i + 2 < deck.Count; i += 3)
            g.Map.Set(deck[i], deck[i + 1], GroundType.Stone, deck[i + 2] != 0 ? BlockType.SawBench : BlockType.None, data);
    }

    // ------------------------------------------------------------------ scenery

    /// <summary>Places a multi-tile scenery piece (see Scenery) if all its tiles are free; false otherwise.</summary>
    static bool PlaceScenery(Village v, byte block, int ax, int az, int turns, bool force = false)
    {
        List<int> tiles = Scenery.Tiles(block, ax, az, turns);
        if (!force)
            for (int i = 0; i < tiles.Count; i += 2)
                if (!v.Free(tiles[i], tiles[i + 1])) return false;
        for (int i = 0; i < tiles.Count; i += 2)
        {
            int x = tiles[i], z = tiles[i + 1];
            bool anchor = x == ax && z == az;
            v.G.Map.SetBlock(x, z, block, Scenery.Data(v.F, turns, !anchor));
            v.Set(x, z, OccSolid);
        }
        return true;
    }

    static void PlaceOutbuilding(Village v, byte block)
    {
        Gen g = v.G;
        Scenery.Size(block, out int sw, out int sh);
        for (int attempt = 0; attempt < 600; attempt++)
        {
            int turns = g.Rng.Next(4);
            int w = (turns & 1) == 0 ? sw : sh, h = (turns & 1) == 0 ? sh : sw;
            float reach = PlazaRadius + 5f + attempt / 40f;
            float a = g.Rng.NextFloat() * MathUtil.TwoPi;
            int ax = (int)MathF.Round(v.Cx + MathF.Cos(a) * reach), az = (int)MathF.Round(v.Cz + MathF.Sin(a) * reach);
            List<int> tiles = Scenery.Tiles(block, ax, az, turns);
            int mx = int.MaxValue, mz = int.MaxValue;
            for (int i = 0; i < tiles.Count; i += 2)
            {
                mx = Math.Min(mx, tiles[i]);
                mz = Math.Min(mz, tiles[i + 1]);
            }
            if (!FitsVillage(v, mx, mz, w, h, 2)) continue;
            if (g.BaseWalls && GateLine(v, mx, mz, w, h)) continue;
            if (!PlaceScenery(v, block, ax, az, turns)) continue;
            v.Rects.Add((mx, mz, w, h));
            return;
        }
    }

    static IEnumerable<(int X, int Z)> TrailEnds(Village v)
    {
        Gen g = v.G;
        if (g.BaseWalls)
        {
            yield return (v.Bx, v.Z0 + 1);
            yield return (v.Bx, v.Z1 - 1);
            yield return (v.X0 + 1, v.Bz);
            yield return (v.X1 - 1, v.Bz);
            yield break;
        }
        // One trail heads towards the middle of the world, one more somewhere else.
        float toward = MathF.Atan2(g.Cz - v.Cz, g.Cx - v.Cx);
        float[] angles = { toward + g.Rng.Range(-0.5f, 0.5f), toward + MathF.PI + g.Rng.Range(-1.2f, 1.2f) };
        foreach (float a in angles)
        {
            float r = v.Half - 1.5f;
            int x = (int)MathF.Round(v.Cx + MathF.Cos(a) * r * 1.5f), z = (int)MathF.Round(v.Cz + MathF.Sin(a) * r * 1.5f);
            x = Math.Clamp(x, v.X0 + 1, v.X1 - 1);
            z = Math.Clamp(z, v.Z0 + 1, v.Z1 - 1);
            yield return (x, z);
        }
    }

    /// <summary>Braziers (lampposts) stand beside the paths here and there, and around the plaza.</summary>
    static void PlaceBraziers(Village v)
    {
        Gen g = v.G;
        List<(int X, int Z)> lamps = new();
        bool FarFromLamps(int x, int z, float d)
        {
            foreach (var l in lamps) if (Dist(x, z, l.X, l.Z) < d) return false;
            return true;
        }
        bool NearDoor(int x, int z)
        {
            foreach (var d in v.Doors) if (Math.Abs(d.X - x) <= 1 && Math.Abs(d.Z - z) <= 1) return true;
            return false;
        }
        void Put(int x, int z)
        {
            g.Map.SetBlock(x, z, BlockType.Lamppost, (byte)v.F);
            v.Set(x, z, OccSolid);
            lamps.Add((x, z));
        }
        // Around the plaza, at uneven angles.
        int ring = 3 + g.Rng.Next(2);
        float a0 = g.Rng.NextFloat() * MathUtil.TwoPi;
        for (int i = 0; i < ring; i++)
        {
            float a = a0 + i * MathUtil.TwoPi / ring + g.Rng.Range(-0.5f, 0.5f);
            for (float r = PlazaRadius + 0.8f; r < PlazaRadius + 3.5f; r += 0.5f)
            {
                int x = (int)MathF.Floor(v.Cx + MathF.Cos(a) * r), z = (int)MathF.Floor(v.Cz + MathF.Sin(a) * r);
                if (!v.Free(x, z) || NearDoor(x, z) || !FarFromLamps(x, z, 4f)) continue;
                Put(x, z);
                break;
            }
        }
        // Beside the paths.
        List<(int, int)> path = v.Paths.ToList();
        for (int i = path.Count - 1; i > 0; i--)
        {
            int j = g.Rng.Next(i + 1);
            (path[i], path[j]) = (path[j], path[i]);
        }
        foreach ((int px, int pz) in path)
        {
            if (v.IsPlaza(px, pz) || g.Rng.NextFloat() > 0.18f) continue;
            int[] ox = { 1, -1, 0, 0 }, oz = { 0, 0, 1, -1 };
            int k = g.Rng.Next(4);
            for (int n = 0; n < 4; n++)
            {
                int x = px + ox[(k + n) & 3], z = pz + oz[(k + n) & 3];
                if (!v.Free(x, z) || NearDoor(x, z) || !FarFromLamps(x, z, 6f)) continue;
                Put(x, z);
                break;
            }
        }
    }

    /// <summary>
    /// The Wicked's village feels like a cult's hideout: ritual fires at the edge of the clearing, iron fence
    /// panels and brick posts standing about at random (never in neat rows), sheds, sedge by the walls and
    /// refuse sacks.
    /// </summary>
    static void DressWickedVillage(Village v)
    {
        Gen g = v.G;
        byte fb = (byte)v.F;

        // Ritual fires: open ground near the edge of the clearing, a walkable ring kept clear around each.
        int fires = 2 + (g.Rng.NextFloat() < 0.4f ? 1 : 0);
        List<(int X, int Z)> firesAt = new();
        for (int n = 0, attempt = 0; n < fires && attempt < 500; attempt++)
        {
            float a = g.Rng.NextFloat() * MathUtil.TwoPi;
            float r = g.Rng.Range(v.Reach - 1f, v.Reach + 3f);
            int x = (int)MathF.Floor(v.Cx + MathF.Cos(a) * r), z = (int)MathF.Floor(v.Cz + MathF.Sin(a) * r);
            bool ok = true;
            foreach (var fire in firesAt) if (Dist(x, z, fire.X, fire.Z) < 9f) ok = false;
            for (int dz = -2; dz <= 2 && ok; dz++)
                for (int dx = -2; dx <= 2 && ok; dx++)
                    if (!v.Free(x + dx, z + dz)) ok = false;
            if (!ok) continue;
            g.Map.SetBlock(x, z, BlockType.Campfire, fb);
            firesAt.Add((x, z));
            for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 2; dx++)
                    v.Set(x + dx, z + dz, OccKeepClear);
            v.Set(x, z, OccSolid);
            // A short trail to the nearest path, so the circle is found.
            HashSet<(int, int)> trail = new();
            BasePath(g, x, z - 2, v.X0, v.Z0, v.X1, v.Z1, (px, pz) => v.Paths.Contains((px, pz)), v.Rects, (px, pz) => v.At(px, pz) == OccSolid, trail);
            foreach ((int px, int pz) in trail)
                if (v.At(px, pz) == OccFree) v.Set(px, pz, OccPath);
            n++;
        }

        bool NearPathOrDoor(int x, int z)
        {
            // Keeps clear of door fronts and fire rings, and a tile away from walls (the sawmill's deck stays open).
            foreach (var rct in v.Rects)
                if (x >= rct.X - 1 && x <= rct.X + rct.W && z >= rct.Z - 1 && z <= rct.Z + rct.H) return true;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    byte o = v.At(x + dx, z + dz);
                    if (o == OccKeepClear) return true;
                }
            return false;
        }
        float VillageReach() => MathF.Max(PlazaRadius + 4f, v.Reach - 1.5f);
        bool FenceClear(int x, int z, int turns)
        {
            List<int> tiles = Scenery.Tiles(BlockType.Fence, x, z, turns);
            for (int i = 0; i < tiles.Count; i += 2)
            {
                if (NearPathOrDoor(tiles[i], tiles[i + 1])) return false;
                // Never shoulder to shoulder with another panel: that would read as a planned fence.
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (g.Map.BlockAt(tiles[i] + dx, tiles[i + 1] + dz) == BlockType.Fence) return false;
            }
            return true;
        }

        // Iron fence panels, alone or in short broken runs, at odd angles to everything; sometimes a brick post
        // at an end.
        int panels = g.Rng.Range(7, 12);
        for (int n = 0, attempt = 0; n < panels && attempt < 800; attempt++)
        {
            float a = g.Rng.NextFloat() * MathUtil.TwoPi;
            float r = g.Rng.Range(PlazaRadius + 2f, VillageReach());
            int x = (int)MathF.Floor(v.Cx + MathF.Cos(a) * r), z = (int)MathF.Floor(v.Cz + MathF.Sin(a) * r);
            int turns = g.Rng.Next(4);
            if (!FenceClear(x, z, turns)) continue;
            if (!PlaceScenery(v, BlockType.Fence, x, z, turns)) continue;
            n++;
            Scenery.TurnOffset(1f, 0f, turns, out float ux, out float uz);
            int sx = (int)MathF.Round(ux), sz = (int)MathF.Round(uz);
            // Rarely, the run carries on past a gap; otherwise a brick post may stand at an end.
            if (g.Rng.NextFloat() < 0.15f)
            {
                int nx = x + sx * 4, nz = z + sz * 4;
                if (FenceClear(nx, nz, turns) && PlaceScenery(v, BlockType.Fence, nx, nz, turns ^ (g.Rng.NextFloat() < 0.3f ? 2 : 0))) n++;
            }
            else if (g.Rng.NextFloat() < 0.45f)
            {
                int end = g.Rng.NextFloat() < 0.5f ? 2 : -2;
                if (v.Free(x + sx * end, z + sz * end)) PlacePost(v, x + sx * end, z + sz * end);
            }
        }

        bool NearDoorFront(int x, int z)
        {
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    if (v.At(x + dx, z + dz) == OccKeepClear) return true;
            return false;
        }

        // Lone posts standing where a wall once was.
        int posts = g.Rng.Range(7, 13);
        for (int n = 0, attempt = 0; n < posts && attempt < 600; attempt++)
        {
            float a = g.Rng.NextFloat() * MathUtil.TwoPi;
            float r = g.Rng.Range(PlazaRadius + 1.5f, VillageReach());
            int x = (int)MathF.Floor(v.Cx + MathF.Cos(a) * r), z = (int)MathF.Floor(v.Cz + MathF.Sin(a) * r);
            if (!v.Free(x, z) || NearPathOrDoor(x, z)) continue;
            bool lonely = true;
            for (int dz = -2; dz <= 2 && lonely; dz++)
                for (int dx = -2; dx <= 2 && lonely; dx++)
                    if (g.Map.BlockAt(x + dx, z + dz) == BlockType.Pillar) lonely = false;
            if (!lonely) continue;
            PlacePost(v, x, z);
            n++;
        }

        // Sedge along the walls of buildings and sheds, and in a few clumps.
        foreach (var rct in v.Rects)
        {
            for (int z = rct.Z - 1; z <= rct.Z + rct.H; z++)
                for (int x = rct.X - 1; x <= rct.X + rct.W; x++)
                {
                    bool ring = x == rct.X - 1 || z == rct.Z - 1 || x == rct.X + rct.W || z == rct.Z + rct.H;
                    if (!ring || !v.Free(x, z) || g.Rng.NextFloat() > 0.3f) continue;
                    g.Map.SetBlock(x, z, BlockType.Sedge, fb);
                }
        }
        for (int c = 0; c < 5; c++)
        {
            float a = g.Rng.NextFloat() * MathUtil.TwoPi;
            float r = g.Rng.Range(PlazaRadius + 2f, VillageReach());
            int cx = (int)MathF.Floor(v.Cx + MathF.Cos(a) * r), cz = (int)MathF.Floor(v.Cz + MathF.Sin(a) * r);
            int tufts = g.Rng.Range(3, 7);
            for (int t = 0; t < tufts; t++)
            {
                int x = cx + g.Rng.Range(-2, 3), z = cz + g.Rng.Range(-2, 3);
                if (v.Free(x, z)) g.Map.SetBlock(x, z, BlockType.Sedge, fb);
            }
        }

        // Refuse sacks dumped against a wall here and there.
        int bags = g.Rng.Range(4, 8);
        for (int n = 0, attempt = 0; n < bags && attempt < 300; attempt++)
        {
            var rct = v.Rects[g.Rng.Next(v.Rects.Count)];
            int side = g.Rng.Next(4);
            int x = side switch { 0 => rct.X - 1, 1 => rct.X + rct.W, _ => rct.X + g.Rng.Next(rct.W) };
            int z = side switch { 2 => rct.Z - 1, 3 => rct.Z + rct.H, _ => rct.Z + g.Rng.Next(rct.H) };
            if (!v.Free(x, z) && g.Map.BlockAt(x, z) != BlockType.Sedge) continue;
            if (v.At(x, z) != OccFree || NearDoorFront(x, z)) continue;
            g.Map.SetBlock(x, z, BlockType.BinBag, fb);
            n++;
        }
    }

    static void PlacePost(Village v, int x, int z)
    {
        v.G.Map.SetBlock(x, z, BlockType.Pillar, (byte)v.F);
        v.Set(x, z, OccSolid);
    }

    // ------------------------------------------------------------------ forest

    /// <summary>
    /// The woods close back in around the village: a few tiles from anything built (paths, buildings, scenery),
    /// trees grow again, thicker further out, with the odd boulder and bush, so the clearing feels hidden.
    /// </summary>
    static void RegrowForest(Village v)
    {
        Gen g = v.G;
        int n = v.W * v.W;
        int[] dist = new int[n];
        Array.Fill(dist, int.MaxValue);
        Queue<int> q = new();
        for (int z = v.Z0 + 1; z < v.Z1; z++)
            for (int x = v.X0 + 1; x < v.X1; x++)
            {
                byte o = v.At(x, z);
                if (o != OccFree || g.Map.BlockAt(x, z) != BlockType.None)
                {
                    int i = v.I(x, z);
                    dist[i] = 0;
                    q.Enqueue(i);
                }
            }
        while (q.Count > 0)
        {
            int i = q.Dequeue();
            int x = i % v.W + v.X0, z = i / v.W + v.Z0;
            for (int k = 0; k < 4; k++)
            {
                int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (!v.In(nx, nz)) continue;
                int j = v.I(nx, nz);
                if (dist[j] <= dist[i] + 1) continue;
                dist[j] = dist[i] + 1;
                q.Enqueue(j);
            }
        }
        byte biome = (byte)v.F;
        for (int z = v.Z0 + 1; z < v.Z1; z++)
        {
            for (int x = v.X0 + 1; x < v.X1; x++)
            {
                int d = dist[v.I(x, z)];
                if (d == int.MaxValue || g.Map.BlockAt(x, z) != BlockType.None) continue;
                float edge = 2.3f + Noise.Fbm(g.Seed + 311, x / 4f, z / 4f, 2) * 2.2f;
                float h = MathUtil.Hash01(g.Seed + 313, x, z);
                if (d < edge)
                {
                    // The odd lone tree stands among the houses, two tiles clear of everything.
                    if (d >= 2 && h < 0.045f) g.Map.SetBlock(x, z, BlockType.Tree, biome);
                    continue;
                }
                float trees = MathF.Min(0.5f, 0.12f + (d - edge) * 0.07f);
                if (h < trees) g.Map.SetBlock(x, z, BlockType.Tree, biome);
                else if (h < trees + 0.015f) g.Map.SetBlock(x, z, BlockType.Boulder, biome);
                else if (h < trees + 0.05f && (v.F == FactionId.Wicked || v.F == FactionId.Mirefolk)) g.Map.SetBlock(x, z, BlockType.Hedge, biome);
            }
        }
    }

    // ------------------------------------------------------------------ people

    static void VillageSpawns(Village v)
    {
        Gen g = v.G;
        int f = v.F;
        (float X, float Z) Spot(float a, float r)
        {
            int cx = (int)MathF.Floor(v.Cx + MathF.Cos(a) * r), cz = (int)MathF.Floor(v.Cz + MathF.Sin(a) * r);
            for (int rr = 0; rr <= 6; rr++)
                for (int dz = -rr; dz <= rr; dz++)
                    for (int dx = -rr; dx <= rr; dx++)
                    {
                        if (Math.Abs(dx) != rr && Math.Abs(dz) != rr) continue;
                        int x = cx + dx, z = cz + dz;
                        if (!v.In(x, z) || g.Map.BlockAt(x, z) != BlockType.None || g.Map.BlocksMovement(x, z, 0)) continue;
                        if (v.At(x, z) == OccKeepClear && !v.Paths.Contains((x, z))) continue;
                        return (x + 0.5f, z + 0.5f);
                    }
            return (v.SpawnX, v.SpawnZ);
        }
        float a0 = g.Rng.NextFloat() * MathUtil.TwoPi;
        // Guards walk the lanes between the houses.
        for (int i = 0; i < 6; i++)
        {
            var s = Spot(a0 + i * MathUtil.TwoPi / 6f, g.Rng.Range(PlazaRadius + 3f, PlazaRadius + 10f));
            AddSpawn(g, EntityTypes.Guard, f, s.X, s.Z, 3f, SpawnCategory.Guard);
        }
        // Riflemen watch the edge of the clearing.
        for (int i = 0; i < 4; i++)
        {
            var s = Spot(a0 + MathF.PI / 4f + i * MathF.PI / 2f, v.Half - 9f);
            AddSpawn(g, EntityTypes.Rifleman, f, s.X, s.Z, 1.5f, SpawnCategory.Guard);
        }
        // Mystics keep to the plaza.
        for (int i = 0; i < 3; i++)
        {
            var s = Spot(a0 + 0.6f + i * MathUtil.TwoPi / 3f, PlazaRadius + 1.5f);
            AddSpawn(g, EntityTypes.Mystic, f, s.X, s.Z, 3f, SpawnCategory.Guard);
        }
        // Players of this faction appear on the plaza, just south of the well (The Wicked: on their main street).
        g.L.PlayerSpawnX[f] = v.SpawnX;
        g.L.PlayerSpawnZ[f] = v.SpawnZ;
    }
}
