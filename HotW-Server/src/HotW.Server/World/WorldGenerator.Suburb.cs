using HotW.Shared;
using HotW.Server.Core;

namespace HotW.Server.World;

/// <summary>
/// The Wicked's neighbourhood, laid out like the art's street preview: a 1990s Memphis suburb the forest has closed
/// in on. It is small, a couple of houses for each house model there is (HomesPerModel), so it grows as models are
/// made. One-tile gravel streets cross a clearing (a short main street and often a side street, which ends in a
/// small turning circle or runs out into the woods). Modelled houses (HouseStyle) stand two tiles apart in runs of
/// one to three, with the woods between the runs and right behind the houses, and seldom straight across the street
/// from one another (FacingChance). Each faces the street over a small front garden: lawn from the house front out
/// to a chain-link fence (open at the one-tile walk to the door, often a tile missing beside it), a mailbox on the
/// verge outside, bins, bags, a drum or a folding chair, bushes against the house, trees and rocks in the gaps
/// between houses. A few drums have fires in them; a car or two stands in a garage apron or is parked on the far
/// verge, the two car models taking turns. Now and then a house stands off on its own down a gravel track. Houses
/// only for now: the faction's working buildings come in a later pass.
/// </summary>
public static partial class WorldGenerator
{
    /// <summary>
    /// Houses in the neighbourhood for each house model there is (give or take one in all), so it only grows when
    /// new house models are made.
    /// </summary>
    const int HomesPerModel = 2;

    /// <summary>
    /// The chance a house may stand straight across the street from another; otherwise it moves along to stand
    /// beside the gap.
    /// </summary>
    const float FacingChance = 0.15f;

    /// <summary>
    /// The neighbourhood's open ground while it is laid out (verges, front gardens, the strip in front of a gap
    /// between houses): free for dressing, but never forest.
    /// </summary>
    const byte OccYard = 4;

    /// <summary>A house lot's gaps and back: no street or other lot goes there, but the woods may grow back in.</summary>
    const byte OccLot = 5;

    /// <summary>The most houses on one side of one stretch of street.</summary>
    const int StretchHouses = 3;

    /// <summary>Rows from a street to the fronts of the houses on it: the verge, then two of front garden.</summary>
    const int Setback = 3;

    /// <summary>
    /// One side of a street. Its tiles are addressed by a (along the street, the way x or z grows) and d (0 on the
    /// first row off the street's edge, growing away from it).
    /// </summary>
    readonly struct Frame
    {
        public readonly bool AlongX;
        public readonly int E, Side;

        public Frame(bool alongX, int e, int side)
        {
            AlongX = alongX;
            E = e;
            Side = side;
        }

        public (int X, int Z) Tile(int a, int d) => AlongX ? (a, E + Side * d) : (E + Side * d, a);
        public (int A, int D) Local(int x, int z) => AlongX ? (x, (z - E) * Side) : (z, (x - E) * Side);
        /// <summary>Away from the street.</summary>
        public int Nx => AlongX ? 0 : Side;
        public int Nz => AlongX ? Side : 0;
        /// <summary>The way a grows.</summary>
        public int Ux => AlongX ? 1 : 0;
        public int Uz => AlongX ? 0 : 1;
        /// <summary>Quarter turns of a house whose door faces the street.</summary>
        public int HouseTurns => HouseStyle.TurnsFor(-Nx, -Nz);
    }

    /// <summary>Which house goes on a lot, decided before looking for room.</summary>
    sealed class Plan
    {
        public byte Style;
        public int Mw, Mh;
        /// <summary>Rows of the lot behind the house.</summary>
        public int Back;
    }

    /// <summary>
    /// A house and its lot. In the street's frame the house's columns are P to P + Mw - 1 and its front row is
    /// Setback; the lot adds a column either side (the gap to the next house) and Back rows behind.
    /// </summary>
    sealed class Home
    {
        public BuildingInfo B;
        public Frame F;
        public Plan Plan;
        public int P, Turns;
        /// <summary>The walk's column (the door's): rows 0 to Setback - 1 are gravel.</summary>
        public int WalkA;
        /// <summary>The house's open corners (the 606's wing recesses, the 707's garage apron): lawn.</summary>
        public readonly List<(int A, int D)> Notch = new();
        /// <summary>The 707's garage apron columns, which the front fence leaves open.</summary>
        public readonly List<int> Apron = new();
        /// <summary>The columns the front fence covers.</summary>
        public readonly HashSet<int> Fenced = new();
        public bool Scattered;
        /// <summary>A house off on its own: the gravel track out to the street.</summary>
        public readonly HashSet<(int, int)> Track = new();

        public int Last => P + Plan.Mw - 1;
    }

    sealed class Suburb
    {
        public Village V;
        /// <summary>The wild ground of the biome, under everything that is not garden or gravel.</summary>
        public byte Wild;
        public readonly HashSet<(int, int)> StreetTiles = new();
        /// <summary>Gravel tracks and worn trails out into the woods, which let the trees come closer than streets do.</summary>
        public readonly HashSet<(int, int)> Tracks = new();
        public readonly List<Home> Homes = new();
        public readonly List<(int X, int Z, byte Block, int Turns)> Fences = new();
        public int Cars, FireDrums;
        /// <summary>Houses still to place in the current part of the layout (TryHome takes one each).</summary>
        public int Budget;
        /// <summary>Which car model the first car gets; after it they take turns (Scenery.SecondModelBit).</summary>
        public int FirstModel;
        /// <summary>The house models still to build, each as often as the next, so every model is seen about equally.</summary>
        public readonly List<byte> Deck = new();
    }

    static void LayOutSuburb(Village v)
    {
        Gen g = v.G;
        Suburb s = new() { V = v, Wild = Factions.Get(v.F).Ground, FirstModel = g.Rng.Next(2) };

        // How many houses: a couple for each house model there is, give or take one, dealt from a deck holding each
        // model that many times.
        int budget = Math.Max(1, (HouseStyle.Count - 1) * HomesPerModel + g.Rng.Range(-1, 1));
        for (int k = 0; k < budget; k++) s.Deck.Add((byte)(HouseStyle.Box + k % (HouseStyle.Count - 1)));

        // Most often a side street runs north or south from the main street (with walls, one each way out to the
        // gates).
        bool north, south;
        if (g.BaseWalls) north = south = true;
        else if (g.Rng.Chance(0.7f))
        {
            north = g.Rng.Chance(0.5f);
            south = !north;
        }
        else north = south = false;

        // Share the houses out: now and then one off on its own, two or three up the side street, the rest on the
        // main street. Whatever a part has no room for passes on to the next.
        int lone = !g.BaseWalls && budget >= 5 && g.Rng.Chance(0.4f) ? 1 : 0;
        int up = north || south ? Math.Max(0, Math.Min(g.Rng.Range(2, 3), budget - lone - 2)) : 0;
        int along = budget - lone - up;

        // The main street crosses the clearing east to west, a little off its middle, about long enough for its
        // houses to keep mostly to one side each (through the gates when there are walls).
        int mz = g.BaseWalls ? v.Bz + g.Rng.Range(-1, 1) : v.Bz + g.Rng.Range(-3, 3);
        int reach = 4 + 4 * along;
        int xa = g.BaseWalls ? v.X0 + 1 : Math.Max(v.X0 + 3, v.Bx - reach - g.Rng.Range(0, 4));
        int xb = g.BaseWalls ? v.X1 - 1 : Math.Min(v.X1 - 3, v.Bx + reach + g.Rng.Range(0, 4));
        Pave(s, xa, mz, xb, mz);
        int sign = g.Rng.Chance(0.5f) ? 1 : -1;
        int nx = g.BaseWalls ? v.Bx : v.Bx + sign * g.Rng.Range(3, 7);
        int sx = g.BaseWalls ? v.Bx : nx;
        int nEnd = g.BaseWalls ? v.Z1 - 1 : Math.Min(mz + g.Rng.Range(11, 15), v.Z1 - 18);
        int sEnd = g.BaseWalls ? v.Z0 + 1 : Math.Max(mz - g.Rng.Range(11, 15), v.Z0 + 18);
        bool nCircle = !g.BaseWalls && g.Rng.Chance(0.65f), sCircle = !g.BaseWalls && g.Rng.Chance(0.65f);
        int nTop = nEnd, sBottom = sEnd;
        if (north)
        {
            Pave(s, nx, mz + 1, nx, nEnd);
            if (nCircle) nTop = TurningCircle(s, nx, nEnd, 1);
        }
        if (south)
        {
            Pave(s, sx, sEnd, sx, mz - 1);
            if (sCircle) sBottom = TurningCircle(s, sx, sEnd, -1);
        }

        // Up the side street first (it takes its corners): the house at the end of its turning circle, then its
        // two sides, either first, the second mostly standing clear of the houses across from it.
        s.Budget = up;
        if (north)
        {
            if (nCircle) EndHouse(s, new Frame(true, nTop + 1, 1), nx);
            SideStreet(s, nx, mz + 2, nEnd - (nCircle ? 1 : 0));
        }
        if (south)
        {
            if (sCircle) EndHouse(s, new Frame(true, sBottom - 1, -1), sx);
            SideStreet(s, sx, sEnd + (sCircle ? 1 : 0), mz - 2);
        }

        // Then the main street, a side at a time (either first), each side a stretch either side of a corner. The
        // first side leaves one or two houses for the second, which mostly stands clear of the houses across from
        // it. A corner keeps a row of verge between the main street and the first lot up a side street.
        Frame northSide = new(true, mz + 1, 1), southSide = new(true, mz - 1, -1);
        List<(Frame F, int A0, int A1)> first = new(), second = new();
        if (north)
        {
            first.Add((northSide, xa, nx - 2));
            first.Add((northSide, nx + 2, xb));
        }
        else first.Add((northSide, xa, xb));
        if (south)
        {
            second.Add((southSide, xa, sx - 2));
            second.Add((southSide, sx + 2, xb));
        }
        else second.Add((southSide, xa, xb));
        if (g.Rng.Chance(0.5f)) (first, second) = (second, first);
        Shuffle(g, first);
        Shuffle(g, second);
        int firstShare = along >= 3 ? along - g.Rng.Range(1, 2) : along;
        s.Budget += firstShare;
        foreach (var (f, a0, a1) in first) LineStretch(s, f, a0, a1);
        s.Budget += along - firstShare;
        foreach (var (f, a0, a1) in second) LineStretch(s, f, a0, a1);

        // A house off on its own down a gravel track (and any the streets had no room for).
        s.Budget += lone;
        ScatterHomes(s, Math.Min(s.Budget, 2));

        // Consume the normal decoration rolls so swapping tenants never shifts the seeded map.
        var pawn=HousePlan.PawnHouse(g.L.Buildings);
        foreach (Home h in s.Homes)
        {
            if(h.B!=pawn){DressHome(s,h);continue;}
            var before=(byte[])g.Map.Block.Clone();
            DressHome(s,h);
            for(int i=0;i<before.Length;i++)
                if(before[i]==BlockType.None && g.Map.Block[i] is BlockType.Mailbox or BlockType.WheelieBin
                    or BlockType.CurbBag or BlockType.Chair or BlockType.Drum or BlockType.Hedge)
                    g.Map.SetBlock(i%g.Map.Width,i/g.Map.Width,BlockType.None,0);
        }
        FireDrums(s);
        // Two cars at least (now and then three), so both car models are seen.
        ParkedCars(s, g.Rng.Chance(0.3f) ? 3 : 2);
        TerminalPosts(s);

        // Worn trails lead on from the street ends into the forest.
        List<(int X, int Z)> ends = new();
        if (!g.BaseWalls)
        {
            ends.Add((v.X0 + 1, mz + g.Rng.Range(-4, 4)));
            ends.Add((v.X1 - 1, mz + g.Rng.Range(-4, 4)));
            if (north && !nCircle) ends.Add((nx + g.Rng.Range(-4, 4), v.Z1 - 1));
            if (south && !sCircle) ends.Add((sx + g.Rng.Range(-4, 4), v.Z0 + 1));
        }
        HashSet<(int, int)> trails = new();
        foreach ((int tx, int tz) in ends)
            BasePath(g, Math.Clamp(tx, v.X0 + 1, v.X1 - 1), Math.Clamp(tz, v.Z0 + 1, v.Z1 - 1), v.X0, v.Z0, v.X1, v.Z1,
                (x, z) => s.StreetTiles.Contains((x, z)), v.Rects, (x, z) => Built(v.At(x, z)), trails,
                (x, z) => (int)(MathUtil.Hash01(g.Seed + 307, x, z) * 14f), GroundType.Dirt);
        foreach (var t in trails)
        {
            if (v.At(t.Item1, t.Item2) == OccFree) v.Set(t.Item1, t.Item2, OccPath);
            v.Paths.Add(t);
            if (!s.StreetTiles.Contains(t)) s.Tracks.Add(t);
        }

        RegrowSuburbForest(s);
        // The trails that reached the edge of the square run on out into the woods, which thin out gradually past it.
        List<(int X, int Z, int Dx, int Dz)> exits = new();
        foreach ((int tx, int tz) in ends)
        {
            int ex = Math.Clamp(tx, v.X0 + 1, v.X1 - 1), ez = Math.Clamp(tz, v.Z0 + 1, v.Z1 - 1);
            if (!trails.Contains((ex, ez))) continue;
            int dx = ex == v.X0 + 1 ? -1 : ex == v.X1 - 1 ? 1 : 0;
            int dz = dx != 0 ? 0 : ez == v.Z0 + 1 ? -1 : 1;
            exits.Add((ex, ez, dx, dz));
        }
        SuburbFringe(s, exits);

        // Players of the faction appear on the main street, near the middle of the neighbourhood.
        v.SpawnX = v.Bx + 0.5f;
        v.SpawnZ = mz + 0.5f;

        // Keep two strays on opposite sides of the street and one along a trail into the woods.
        // This uses neither the terrain RNG nor any tile edits, so existing worlds keep their layout.
        void Stray(int x, int z) => AddSpawn(g, EntityTypes.StrayDog, FactionId.Pests,
            x + 0.5f, z + 0.5f, 4f, SpawnCategory.StrayDog);
        Stray(Math.Max(xa, v.Bx - 8), mz);
        Stray(Math.Min(xb, v.Bx + 12), mz);
        float best = float.MaxValue;
        int edgeX = 0, edgeZ = 0;
        foreach ((int tx, int tz) in s.Tracks)
        {
            float distance = Dist(tx, tz, v.Bx, mz);
            if (distance < 20 || g.Map.BlockAt(tx, tz) != BlockType.None) continue;
            float score = Math.Abs(distance - 29f) + MathUtil.Hash01(g.Seed + 311, tx, tz) * 5f;
            if (score >= best) continue;
            best = score;
            edgeX = tx;
            edgeZ = tz;
        }
        if (best < float.MaxValue) Stray(edgeX, edgeZ);
        Log.Info($"World: The Wicked's neighbourhood has {Count(s.Homes.Count, "house")}, {Count(s.Fences.Count, "fence section")} and {Count(s.Cars, "parked car")}.");
    }

    /// <summary>Part of a house or its lot: kept from streets, tracks and trails.</summary>
    static bool Built(byte occ) => occ == OccSolid || occ == OccYard || occ == OccKeepClear || occ == OccLot;

    static string Count(int n, string thing) => n + " " + thing + (n == 1 ? "" : "s");

    // ------------------------------------------------------------------ streets

    /// <summary>Gravel over a rectangle of tiles (inclusive), as street.</summary>
    static void Pave(Suburb s, int x0, int z0, int x1, int z1)
    {
        for (int z = Math.Min(z0, z1); z <= Math.Max(z0, z1); z++)
            for (int x = Math.Min(x0, x1); x <= Math.Max(x0, x1); x++)
                PaveTile(s, x, z);
    }

    static void PaveTile(Suburb s, int x, int z)
    {
        Village v = s.V;
        if (!v.In(x, z)) return;
        v.G.Map.Set(x, z, GroundType.Road, BlockType.None, 0);
        v.Set(x, z, OccPath);
        v.Paths.Add((x, z));
        s.StreetTiles.Add((x, z));
    }

    /// <summary>
    /// A small round turning circle at the end of a side street (x its column, end its last tile, dir the way it
    /// runs along z): rows of 3, 5, 5 and 3 tiles, or 3, 5, 5, 5 and 3 (its middle on the grid, so it comes out
    /// even). Returns the furthest row it reaches.
    /// </summary>
    static int TurningCircle(Suburb s, int x, int end, int dir)
    {
        Gen g = s.V.G;
        bool big = g.Rng.Chance(0.5f);
        float r = big ? 2.4f : 2.3f;
        float cx = x + 0.5f, cz = end + 0.5f + dir * (big ? 3f : 2.5f);
        int far = end;
        for (int k = 0; k <= 6; k++)
        {
            int z = end + dir * k;
            for (int tx = x - 3; tx <= x + 3; tx++)
            {
                if (Dist(tx + 0.5f, z + 0.5f, cx, cz) > r) continue;
                PaveTile(s, tx, z);
                far = dir > 0 ? Math.Max(far, z) : Math.Min(far, z);
            }
        }
        return far;
    }

    // ------------------------------------------------------------------ houses

    /// <summary>
    /// A house for a lot, from the models still in the deck (any once it is empty), never in style `avoid` (the
    /// house next door, so the same model never stands twice side by side; HouseStyle.None for any) while another
    /// will do. TryHome takes the model out of the deck once the house is built.
    /// </summary>
    static Plan PlanHome(Suburb s, byte avoid = HouseStyle.None)
    {
        Gen g = s.V.G;
        List<byte> pick = s.Deck.Where(m => m != avoid).ToList();
        if (pick.Count == 0) pick = s.Deck.ToList();
        if (pick.Count == 0)
            for (byte m = HouseStyle.Box; m < HouseStyle.Count; m++)
                if (m != avoid) pick.Add(m);
        byte style = pick[g.Rng.Next(pick.Count)];
        Plan pl = new() { Style = style, Back = g.Rng.Range(1, 2) };
        HouseStyle.Size(pl.Style, out pl.Mw, out pl.Mh);
        return pl;
    }

    /// <summary>
    /// Lines one side of a stretch of street, between along-positions a0 and a1, with at most StretchHouses houses
    /// (and no more than the budget allows): runs of one to three standing two tiles apart, with a strip of woods
    /// between runs. A house that would stand straight across the street from another seldom does (FacingChance):
    /// it moves along past that house instead.
    /// </summary>
    static int LineStretch(Suburb s, Frame f, int a0, int a1)
    {
        Gen g = s.V.G;
        // The next lot's first column (its gap on that side).
        int cursor = a0 + g.Rng.Range(0, 2);
        int placed = 0, inRun = 0, runLength = RunLength(g);
        byte last = HouseStyle.None;
        bool tooWide = false;
        for (int tries = 0; placed < StretchHouses && s.Budget > 0 && tries < 40; tries++)
        {
            // Next door to a house the model changes; when nothing fitted last time any model may try.
            Plan pl = PlanHome(s, tooWide ? HouseStyle.None : last);
            int p = cursor + 1;
            // Too wide for what is left of the stretch: a narrower house may still fit.
            tooWide = p + pl.Mw > a1;
            if (tooWide) continue;
            Home across = Across(s, f, p, p + pl.Mw - 1);
            if (across != null && !g.Rng.Chance(FacingChance))
            {
                // It would face the house over the street: move along to stand beside the gap after it.
                cursor = Math.Max(cursor + 1, across.Last + 1);
                inRun = 0;
                last = HouseStyle.None;
                continue;
            }
            if (TryHome(s, f, pl, p) == null)
            {
                // Something is in the way (a corner lot, the clearing's edge): the run breaks here.
                cursor++;
                inRun = 0;
                last = HouseStyle.None;
                continue;
            }
            placed++;
            last = pl.Style;
            // The next lot starts right after this one's gap, so the houses stand two tiles apart.
            cursor = p + pl.Mw + 1;
            if (++inRun >= runLength)
            {
                // The woods break the run.
                cursor += g.Rng.Range(4, 7);
                inRun = 0;
                runLength = RunLength(g);
                last = HouseStyle.None;
            }
        }
        return placed;
    }

    static int RunLength(Gen g)
    {
        float r = g.Rng.NextFloat();
        return r < 0.2f ? 1 : r < 0.55f ? 2 : 3;
    }

    /// <summary>Lines both sides of a side street (its column x, from along-position a0 to a1), either side first.</summary>
    static void SideStreet(Suburb s, int x, int a0, int a1)
    {
        Frame west = new(false, x - 1, -1), east = new(false, x + 1, 1);
        if (s.V.G.Rng.Chance(0.5f)) (west, east) = (east, west);
        LineStretch(s, west, a0, a1);
        LineStretch(s, east, a0, a1);
    }

    /// <summary>
    /// The house straight across the street from columns a0 to a1 of side f (its front within a tile of them), or
    /// null. Houses down their own tracks and at the ends of turning circles face no one.
    /// </summary>
    static Home Across(Suburb s, Frame f, int a0, int a1)
    {
        foreach (Home h in s.Homes)
        {
            Frame o = h.F;
            if (h.Scattered || o.AlongX != f.AlongX || o.Side != -f.Side || o.E - o.Side != f.E - f.Side) continue;
            if (h.P - 1 <= a1 && h.Last + 1 >= a0) return h;
        }
        return null;
    }

    /// <summary>The house at the end of a turning circle, looking back down the street, its walk meeting the circle's middle.</summary>
    static void EndHouse(Suburb s, Frame f, int middle)
    {
        Gen g = s.V.G;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Plan pl = PlanHome(s);
            int p = middle - DoorColumn(f, pl) + (attempt < 3 ? 0 : g.Rng.Range(-1, 1));
            if (TryHome(s, f, pl, p) != null) return;
        }
    }

    /// <summary>How far along the street from a house's first column its door is.</summary>
    static int DoorColumn(Frame f, Plan pl)
    {
        int turns = f.HouseTurns;
        (int x0, int z0) = f.Tile(0, Setback);
        (int x1, int z1) = f.Tile(pl.Mw - 1, Setback + pl.Mh - 1);
        HouseStyle.DoorCell(pl.Style, out int col, out int row);
        HouseStyle.CellTile(pl.Style, turns, Math.Min(x0, x1), Math.Min(z0, z1), col, row, out int x, out int z);
        return f.Local(x, z).A;
    }

    /// <summary>
    /// Builds a house facing the street on frame f with its first column at p, if its whole lot is open ground in
    /// the clearing: the verge (row 0), the front garden (rows 1 and 2, lawn), the house from row Setback and Back
    /// rows behind it, with a column either side. Its walk runs from the door straight out to the street.
    /// </summary>
    static Home TryHome(Suburb s, Frame f, Plan pl, int p)
    {
        Village v = s.V;
        Gen g = v.G;
        if (s.Budget <= 0) return null;
        int a0 = p - 1, a1 = p + pl.Mw, back = Setback + pl.Mh - 1 + pl.Back;
        for (int d = 0; d <= back; d++)
            for (int a = a0; a <= a1; a++)
            {
                (int x, int z) = f.Tile(a, d);
                if (x < v.X0 + 3 || z < v.Z0 + 3 || x > v.X1 - 3 || z > v.Z1 - 3 || !v.Free(x, z)) return null;
            }
        int turns = f.HouseTurns;
        (int cx0, int cz0) = f.Tile(p, Setback);
        (int cx1, int cz1) = f.Tile(p + pl.Mw - 1, Setback + pl.Mh - 1);
        int hx = Math.Min(cx0, cx1), hz = Math.Min(cz0, cz1);
        HouseStyle.WorldSize(pl.Style, turns, out int hw, out int hh);

        // The verge and the front garden stay open; the woods may come back into the gaps and the back.
        for (int d = 0; d <= back; d++)
            for (int a = a0; a <= a1; a++)
            {
                (int x, int z) = f.Tile(a, d);
                v.Set(x, z, d < Setback ? OccYard : OccLot);
            }
        // Lawn from the house front out to the fence line, across the house's width.
        for (int d = 1; d < Setback; d++)
            for (int a = p; a < p + pl.Mw; a++)
            {
                (int x, int z) = f.Tile(a, d);
                g.Map.SetGround(x, z, GroundType.Lawn);
            }

        BuildingInfo b = AddStyledHouse(g, v.F, pl.Style, hx, hz, turns, null, s.Wild);
        Home h = new() { B = b, F = f, Plan = pl, P = p, Turns = turns };
        for (int z = hz; z < hz + hh; z++)
            for (int x = hx; x < hx + hw; x++)
            {
                if (b.FootprintContains(x, z))
                {
                    v.Set(x, z, OccSolid);
                    continue;
                }
                // An open corner of the house is garden too.
                g.Map.SetGround(x, z, GroundType.Lawn);
                v.Set(x, z, OccYard);
                (int na, int nd) = f.Local(x, z);
                h.Notch.Add((na, nd));
                if (pl.Style == HouseStyle.Ell && nd == Setback) h.Apron.Add(na);
            }
        v.Rects.Add((hx, hz, hw, hh));

        // The walk: one tile wide, from the door straight out to the street.
        (int walkA, int walkD) = f.Local(b.OutX, b.OutZ);
        h.WalkA = walkA;
        for (int d = walkD; d >= 0; d--) Gravel(s, f.Tile(walkA, d));
        v.Set(b.OutX, b.OutZ, OccKeepClear);
        s.Homes.Add(h);
        s.Budget--;
        s.Deck.Remove(pl.Style);
        return h;
    }

    static void Gravel(Suburb s, (int X, int Z) t)
    {
        Village v = s.V;
        if (!v.In(t.X, t.Z) || v.G.Map.BlockAt(t.X, t.Z) != BlockType.None) return;
        v.G.Map.SetGround(t.X, t.Z, GroundType.Road);
        v.Set(t.X, t.Z, OccPath);
        v.Paths.Add((t.X, t.Z));
    }

    /// <summary>
    /// Houses standing off by themselves among the trees, each facing the way of the nearest street, with a gravel
    /// track winding out to it from the end of the walk.
    /// </summary>
    static void ScatterHomes(Suburb s, int count)
    {
        Village v = s.V;
        Gen g = v.G;
        if (s.StreetTiles.Count == 0) return;
        for (int n = 0, attempt = 0; n < count && attempt < 400; attempt++)
        {
            int x = g.Rng.Range(v.X0 + 7, v.X1 - 7), z = g.Rng.Range(v.Z0 + 7, v.Z1 - 7);
            int bestX = 0, bestZ = 0;
            float best = float.MaxValue;
            foreach ((int stx, int stz) in s.StreetTiles)
            {
                float d = Dist(x, z, stx, stz);
                if (d < best)
                {
                    best = d;
                    bestX = stx;
                    bestZ = stz;
                }
            }
            if (best < 9f || best > 17f) continue;
            int dx = bestX - x, dz = bestZ - z;
            // The door faces the street's way; the frame's rows run across that way, starting at (x, z).
            int fx = Math.Abs(dx) >= Math.Abs(dz) ? Math.Sign(dx) : 0, fz = fx == 0 ? Math.Sign(dz) : 0;
            Frame f = fz != 0 ? new Frame(true, z, -fz) : new Frame(false, x, -fx);
            Plan pl = PlanHome(s);
            int p = (fz != 0 ? x : z) - pl.Mw / 2;
            Home h = TryHome(s, f, pl, p);
            if (h == null) continue;
            h.Scattered = true;
            // The track out to the street, from the end of the walk on the verge.
            (int wx, int wz) = f.Tile(h.WalkA, 0);
            HashSet<(int, int)> track = new();
            BasePath(g, wx, wz, v.X0, v.Z0, v.X1, v.Z1, (px, pz) => s.StreetTiles.Contains((px, pz)), v.Rects,
                (px, pz) => (px != wx || pz != wz) && Built(v.At(px, pz)), track,
                (px, pz) => (int)(MathUtil.Hash01(g.Seed + 337, px, pz) * 6f));
            foreach (var t in track)
            {
                if (s.StreetTiles.Contains(t) || (t.Item1 == wx && t.Item2 == wz)) continue;
                v.Set(t.Item1, t.Item2, OccPath);
                v.Paths.Add(t);
                h.Track.Add(t);
                s.Tracks.Add(t);
            }
            n++;
        }
    }

    // ------------------------------------------------------------------ dressing

    /// <summary>Open neighbourhood ground with nothing on it yet.</summary>
    static bool YardFree(Village v, (int X, int Z) t) =>
        v.In(t.X, t.Z) && v.At(t.X, t.Z) == OccYard && v.G.Map.BlockAt(t.X, t.Z) == BlockType.None;

    static void Prop(Village v, (int X, int Z) t, byte block, int turns) =>
        v.G.Map.SetBlock(t.X, t.Z, block, Scenery.Data(v.F, turns, false));

    /// <summary>
    /// A house's front garden, as in the art's street preview: chain-link along the front and often down a side,
    /// the mailbox on the verge by the walk, now and then a car in the garage apron, bins at a front corner
    /// (sometimes with bags), a drum, a folding chair by the walk or in a recess, bushes against the house, and
    /// trees and rocks in the gaps beside it.
    /// </summary>
    static void DressHome(Suburb s, Home h)
    {
        Village v = s.V;
        Gen g = v.G;
        Frame f = h.F;
        int toStreet = HouseStyle.TurnsFor(-f.Nx, -f.Nz);

        FrontFence(s, h);
        SideFence(s, h, -1);
        SideFence(s, h, 1);

        // The mailbox stands on the verge beside the walk, facing the road (a house down its own track has it
        // where the track meets the street).
        if (h.Scattered) ScatteredMailbox(s, h);
        else
        {
            int side = g.Rng.Chance(0.5f) ? -1 : 1;
            for (int k = 0; k < 2; k++, side = -side)
            {
                (int, int) t = f.Tile(h.WalkA + side, 0);
                if (!YardFree(v, t)) continue;
                Prop(v, t, BlockType.Mailbox, toStreet);
                break;
            }
        }

        // Now and then a car in the garage apron, nose to the street.
        if (h.Apron.Count == 2 && s.Cars < 2 && g.Rng.Chance(0.45f)) ApronCar(s, h, toStreet);

        // Bins at a front corner of the garden or just outside it in the gap, sometimes with bags in front.
        if (g.Rng.Chance(0.6f))
        {
            int side = g.Rng.Chance(0.5f) ? -1 : 1;
            int corner = side < 0 ? h.P : h.Last, gap = corner + side;
            List<(int A, int D)> spots = g.Rng.Chance(0.5f)
                ? new() { (corner, 2), (gap, 2), (gap, 1) }
                : new() { (gap, 2), (corner, 2), (gap, 1) };
            int bins = g.Rng.Range(1, 2);
            List<(int A, int D)> placed = new();
            foreach ((int a, int d) in spots)
            {
                if (placed.Count >= bins) break;
                (int, int) t = f.Tile(a, d);
                if (!YardFree(v, t) || NearDoor(v, t)) continue;
                Prop(v, t, BlockType.WheelieBin, toStreet);
                placed.Add((a, d));
            }
            if (placed.Count > 0 && g.Rng.Chance(0.5f))
            {
                foreach ((int a, int d) in placed)
                {
                    (int, int) t = f.Tile(a, d - 1);
                    if (d - 1 < 1 || !YardFree(v, t) || NearDoor(v, t) || !g.Rng.Chance(0.7f)) continue;
                    Prop(v, t, BlockType.CurbBag, g.Rng.Next(4));
                }
            }
        }

        // A drum against the house front, or out by the fence.
        if (g.Rng.Chance(0.35f))
        {
            List<(int A, int D)> spots = new();
            for (int a = h.P; a <= h.Last; a++) spots.Add((a, 2));
            Shuffle(g, spots);
            List<(int A, int D)> front = new();
            for (int a = h.P; a <= h.Last; a++) front.Add((a, 1));
            Shuffle(g, front);
            spots.AddRange(front);
            PutProp(s, h, spots, BlockType.Drum, g.Rng.Next(4), false);
        }

        // A folding chair beside the walk at the house front, or in a recess.
        if (g.Rng.Chance(0.35f))
        {
            List<(int A, int D)> spots = new() { (h.WalkA - 1, 2), (h.WalkA + 1, 2) };
            foreach (var n in h.Notch) spots.Add(n);
            Shuffle(g, spots);
            PutProp(s, h, spots, BlockType.Chair, toStreet, true);
        }

        // Bushes against the house front and in its recesses.
        if (g.Rng.Chance(0.7f))
        {
            List<(int A, int D)> spots = new();
            for (int a = h.P; a <= h.Last; a++) spots.Add((a, 2));
            foreach (var n in h.Notch) spots.Add(n);
            Shuffle(g, spots);
            int bushes = g.Rng.Range(1, 3);
            foreach ((int a, int d) in spots)
            {
                if (bushes <= 0) break;
                (int, int) t = f.Tile(a, d);
                if (!YardFree(v, t) || NearDoor(v, t)) continue;
                g.Map.SetBlock(t.Item1, t.Item2, BlockType.Hedge, (byte)v.F);
                bushes--;
            }
        }

        // Trees, rocks and the odd bush in the gaps beside the house, where the woods come in.
        for (int d = Setback; d < Setback + h.Plan.Mh; d++)
        {
            for (int k = 0; k < 2; k++)
            {
                (int x, int z) = f.Tile(k == 0 ? h.P - 1 : h.Last + 1, d);
                if (v.At(x, z) != OccLot || g.Map.BlockAt(x, z) != BlockType.None) continue;
                float r = g.Rng.NextFloat();
                if (r < 0.22f) g.Map.SetBlock(x, z, BlockType.Tree, (byte)v.F);
                else if (r < 0.32f) g.Map.SetBlock(x, z, BlockType.Boulder, (byte)v.F);
                else if (r < 0.4f) g.Map.SetBlock(x, z, BlockType.Hedge, (byte)v.F);
            }
        }
    }

    /// <summary>A prop on the first of the spots (in the house's frame) that is open garden; false when none is.</summary>
    static bool PutProp(Suburb s, Home h, List<(int A, int D)> spots, byte block, int turns, bool byDoor)
    {
        Village v = s.V;
        foreach ((int a, int d) in spots)
        {
            (int, int) t = h.F.Tile(a, d);
            if (!YardFree(v, t) || (!byDoor && NearDoor(v, t))) continue;
            Prop(v, t, block, turns);
            return true;
        }
        return false;
    }

    /// <summary>True on or beside the tile in front of a door, which stays clear.</summary>
    static bool NearDoor(Village v, (int X, int Z) t)
    {
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (v.At(t.X + dx, t.Z + dz) == OccKeepClear) return true;
        return false;
    }

    /// <summary>
    /// The chain-link along the front of the garden, on the fence line between the verge and the lawn: across the
    /// house's width, open at the walk and the garage apron, often a tile missing beside the walk and now and then
    /// another one.
    /// </summary>
    static void FrontFence(Suburb s, Home h)
    {
        Gen g = s.V.G;
        Frame f = h.F;
        for (int a = h.P; a <= h.Last; a++)
            if (a != h.WalkA && !h.Apron.Contains(a)) h.Fenced.Add(a);
        if (g.Rng.Chance(0.65f))
        {
            int side = g.Rng.Chance(0.5f) ? -1 : 1;
            if (!h.Fenced.Remove(h.WalkA + side)) h.Fenced.Remove(h.WalkA - side);
        }
        for (int a = h.P; a <= h.Last; a++)
            if (a != h.WalkA - 1 && a != h.WalkA + 1 && g.Rng.Chance(0.1f)) h.Fenced.Remove(a);

        // Each unbroken run of tiles is a line of sections, the wire on the street side.
        for (int a = h.P; a <= h.Last; a++)
        {
            if (!h.Fenced.Contains(a)) continue;
            List<(int X, int Z)> tiles = new();
            for (; a <= h.Last && h.Fenced.Contains(a); a++) tiles.Add(f.Tile(a, 1));
            FenceLine(s, tiles, -f.Nx, -f.Nz);
        }
    }

    /// <summary>
    /// Chain-link down one side of the front garden (side -1 or 1 along the street), from the fence line back towards
    /// the house: in the gap beside the garden, the wire on the garden's edge. Often, where the front fence reaches
    /// that corner or the corner is the open garage apron; one or two tiles deep, two or three beside an open corner
    /// of the house.
    /// </summary>
    static void SideFence(Suburb s, Home h, int side)
    {
        Village v = s.V;
        Gen g = v.G;
        Frame f = h.F;
        int corner = side < 0 ? h.P : h.Last, gap = corner + side;
        if (!h.Fenced.Contains(corner) && !h.Apron.Contains(corner)) return;
        if (!g.Rng.Chance(0.75f)) return;
        int depth = h.Notch.Contains((corner, Setback)) ? g.Rng.Range(2, 3) : g.Rng.Range(1, 2);
        List<(int X, int Z)> tiles = new();
        for (int d = 1; d <= depth; d++)
        {
            (int X, int Z) t = f.Tile(gap, d);
            byte o = v.At(t.X, t.Z);
            if ((o != OccYard && o != OccLot) || g.Map.BlockAt(t.X, t.Z) != BlockType.None) break;
            tiles.Add(t);
        }
        if (tiles.Count > 0) FenceLine(s, tiles, -side * f.Ux, -side * f.Uz);
    }

    /// <summary>
    /// Chain-link along a straight line of tiles (in order), the wire on their edge on side (ex, ez): two-tile
    /// sections, with a one-tile return somewhere along it when the count is odd.
    /// </summary>
    static void FenceLine(Suburb s, List<(int X, int Z)> tiles, int ex, int ez)
    {
        Gen g = s.V.G;
        int n = tiles.Count;
        int single = n % 2 == 1 ? g.Rng.Range(0, n / 2) * 2 : -1;
        for (int i = 0; i < n;)
        {
            if (i == single)
            {
                ChainLinkReturn(s, tiles[i], ex, ez);
                i++;
            }
            else
            {
                ChainLink(s, tiles[i], tiles[i + 1], ex, ez);
                i += 2;
            }
        }
    }

    /// <summary>The car in a garage apron: across its two columns, from the garden's back row to the garage door.</summary>
    static void ApronCar(Suburb s, Home h, int toStreet)
    {
        Village v = s.V;
        int lo = Math.Min(h.Apron[0], h.Apron[1]), hi = Math.Max(h.Apron[0], h.Apron[1]);
        bool InApron(int x, int z)
        {
            (int a, int d) = h.F.Local(x, z);
            return a >= lo && a <= hi && d >= Setback - 1 && d <= Setback + 1 && v.At(x, z) == OccYard;
        }
        foreach (int a in h.Apron)
        {
            (int ax, int az) = h.F.Tile(a, Setback);
            if (TryCar(s, ax, az, toStreet, InApron)) return;
        }
    }

    /// <summary>
    /// Cars parked along the far verge of a street, across from a house, where nothing else stands on the verge,
    /// until there are `want` cars in all (garage aprons count): one across from each house at most.
    /// </summary>
    static void ParkedCars(Suburb s, int want)
    {
        Village v = s.V;
        Gen g = v.G;
        List<Home> homes = s.Homes.Where(h => !h.Scattered).ToList();
        Shuffle(g, homes);
        foreach (Home h in homes)
        {
            if (s.Cars >= want) return;
            Frame f = h.F;
            // Long side to the street, facing either way along it.
            int turns = f.AlongX ? (g.Rng.Chance(0.5f) ? 1 : 3) : (g.Rng.Chance(0.5f) ? 0 : 2);
            bool OnVerge(int x, int z)
            {
                (int a, int d) = f.Local(x, z);
                if ((d != -2 && d != -3) || v.At(x, z) != OccFree) return false;
                (int sx, int sz) = f.Tile(a, -1);
                return s.StreetTiles.Contains((sx, sz));
            }
            bool parked = false;
            for (int a = h.P - 1; a <= h.Last + 1 && !parked; a++)
            {
                for (int d = -3; d <= -2 && !parked; d++)
                {
                    (int ax, int az) = f.Tile(a, d);
                    parked = TryCar(s, ax, az, turns, OnVerge);
                }
            }
        }
    }

    /// <summary>
    /// A car (two tiles wide, three long) anchored at (ax, az), if all its tiles are open and pass ok. Its tiles in
    /// its own -x column carry Scenery.LeftColumnBit, which places their hitboxes (see BlockDef.PairOffset). The two
    /// car models take turns, from a random first: every other car's anchor carries Scenery.SecondModelBit.
    /// </summary>
    static bool TryCar(Suburb s, int ax, int az, int turns, Func<int, int, bool> ok)
    {
        Village v = s.V;
        TileMap map = v.G.Map;
        List<int> tiles = Scenery.Tiles(BlockType.Car, ax, az, turns);
        for (int i = 0; i < tiles.Count; i += 2)
            if (!v.In(tiles[i], tiles[i + 1]) || map.BlockAt(tiles[i], tiles[i + 1]) != BlockType.None || !ok(tiles[i], tiles[i + 1])) return false;
        Scenery.Size(BlockType.Car, out int w, out _);
        for (int i = 0; i < tiles.Count; i += 2)
        {
            bool anchor = tiles[i] == ax && tiles[i + 1] == az;
            byte data = Scenery.Data(v.F, turns, !anchor);
            if (i / 2 % w == 0) data |= Scenery.LeftColumnBit;
            if (anchor && (s.Cars + s.FirstModel) % 2 == 1) data |= Scenery.SecondModelBit;
            map.SetBlock(tiles[i], tiles[i + 1], BlockType.Car, data);
        }
        s.Cars++;
        return true;
    }

    /// <summary>The mailbox of a house down its own track: where the track meets the street, facing it.</summary>
    static void ScatteredMailbox(Suburb s, Home h)
    {
        Village v = s.V;
        Gen g = v.G;
        int[] ox = { 1, -1, 0, 0 }, oz = { 0, 0, 1, -1 };
        foreach ((int px, int pz) in h.Track.OrderBy(t => t.Item1).ThenBy(t => t.Item2))
        {
            for (int k = 0; k < 4; k++)
            {
                if (!s.StreetTiles.Contains((px + ox[k], pz + oz[k]))) continue;
                // This track tile meets the street; the mailbox stands beside it, facing the street.
                for (int side = 0; side < 4; side++)
                {
                    if (side == k || ox[side] == -ox[k] && oz[side] == -oz[k]) continue;
                    int mx = px + ox[side], mz = pz + oz[side];
                    if (!v.In(mx, mz) || v.At(mx, mz) != OccFree || g.Map.BlockAt(mx, mz) != BlockType.None) continue;
                    g.Map.SetBlock(mx, mz, BlockType.Mailbox, Scenery.Data(v.F, HouseStyle.TurnsFor(ox[k], oz[k]), false));
                    v.Set(mx, mz, OccYard);
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Two or three drums with fires in them, the street's only light besides windows: out in front of a gap between
    /// houses, or failing that in a front garden, well apart.
    /// </summary>
    static void FireDrums(Suburb s)
    {
        Village v = s.V;
        Gen g = v.G;
        int want = g.Rng.Range(2, 3);
        List<(int X, int Z)> fires = new();
        List<Home> homes = s.Homes.Where(h => !h.Scattered).ToList();
        Shuffle(g, homes);
        foreach (Home h in homes)
        {
            if (fires.Count >= want) break;
            List<(int A, int D)> spots = new();
            for (int d = 1; d < Setback; d++)
            {
                spots.Add((h.P - 1, d));
                spots.Add((h.Last + 1, d));
            }
            Shuffle(g, spots);
            List<(int A, int D)> garden = new();
            for (int a = h.P; a <= h.Last; a++)
                for (int d = 1; d < Setback; d++)
                    garden.Add((a, d));
            Shuffle(g, garden);
            spots.AddRange(garden);
            foreach ((int a, int d) in spots)
            {
                (int x, int z) = h.F.Tile(a, d);
                if (!YardFree(v, (x, z)) || NearDoor(v, (x, z))) continue;
                if (fires.Any(t => Math.Abs(t.X - x) + Math.Abs(t.Z - z) < 8)) continue;
                bool byPath = false;
                for (int k = 0; k < 4; k++)
                    if (v.At(x + (k == 0 ? 1 : k == 1 ? -1 : 0), z + (k == 2 ? 1 : k == 3 ? -1 : 0)) == OccPath) byPath = true;
                if (byPath) continue;
                Prop(v, (x, z), BlockType.FireDrum, g.Rng.Next(4));
                fires.Add((x, z));
                break;
            }
        }
        s.FireDrums = fires.Count;
    }

    /// <summary>
    /// The woods close in on the neighbourhood: a row or two behind the houses, a couple of rows past the far verge
    /// of a street, into the gaps between runs of houses, and nearer still to tracks and trails. Streets, verges and
    /// front gardens stay open, with a lone tree, bush or rock here and there.
    /// </summary>
    static void RegrowSuburbForest(Suburb s)
    {
        Village v = s.V;
        Gen g = v.G;
        int[] dist = new int[v.W * v.W];
        Array.Fill(dist, int.MaxValue);
        List<int> ring = new(), next = new(), tracks = new();
        for (int z = v.Z0 + 1; z < v.Z1; z++)
        {
            for (int x = v.X0 + 1; x < v.X1; x++)
            {
                byte o = v.At(x, z);
                if (o == OccFree || o == OccLot) continue;
                int i = v.I(x, z);
                if (s.Tracks.Contains((x, z))) tracks.Add(i);
                else
                {
                    dist[i] = 0;
                    ring.Add(i);
                }
            }
        }
        // Breadth first, a ring at a time; tracks and trails join the first ring out, so the trees come a row
        // closer to them.
        for (int r = 0; ring.Count > 0; r++)
        {
            next.Clear();
            if (r == 0)
            {
                foreach (int i in tracks)
                {
                    if (dist[i] <= 1) continue;
                    dist[i] = 1;
                    next.Add(i);
                }
            }
            foreach (int i in ring)
            {
                int x = i % v.W + v.X0, z = i / v.W + v.Z0;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (!v.In(nx, nz)) continue;
                    int j = v.I(nx, nz);
                    if (dist[j] <= r + 1) continue;
                    dist[j] = r + 1;
                    next.Add(j);
                }
            }
            (ring, next) = (next, ring);
        }

        byte biome = (byte)v.F;
        for (int z = v.Z0 + 1; z < v.Z1; z++)
        {
            for (int x = v.X0 + 1; x < v.X1; x++)
            {
                byte o = v.At(x, z);
                if ((o != OccFree && o != OccLot) || g.Map.BlockAt(x, z) != BlockType.None) continue;
                int d = dist[v.I(x, z)];
                float edge = 1.6f + Noise.Fbm(g.Seed + 311, x / 4f, z / 4f, 2) * 1.3f;
                float h = MathUtil.Hash01(g.Seed + 313, x, z);
                if (d < edge)
                {
                    if (h < 0.025f) g.Map.SetBlock(x, z, BlockType.Tree, biome);
                    else if (h < 0.05f) g.Map.SetBlock(x, z, BlockType.Hedge, biome);
                    else if (h < 0.06f) g.Map.SetBlock(x, z, BlockType.Boulder, biome);
                    continue;
                }
                float trees = MathF.Min(0.55f, 0.3f + (d - edge) * 0.12f);
                if (h < trees) g.Map.SetBlock(x, z, BlockType.Tree, biome);
                else if (h < trees + 0.02f) g.Map.SetBlock(x, z, BlockType.Boulder, biome);
                else if (h < trees + 0.07f) g.Map.SetBlock(x, z, BlockType.Hedge, biome);
            }
        }
    }

    /// <summary>How far past the neighbourhood's square its woods thin out to the ordinary forest (tiles).</summary>
    const int FringeWidth = 22;

    /// <summary>
    /// Past the neighbourhood's square the woods thin out gradually, from the thick forest round the houses
    /// (RegrowSuburbForest) to the biome's ordinary forest, over about FringeWidth tiles with a ragged edge, so the
    /// square doesn't show. The trails that leave the square carry on as worn tracks that fade out into the trees.
    /// Ruins, water, stone and anything already standing are left alone.
    /// </summary>
    static void SuburbFringe(Suburb s, List<(int X, int Z, int Dx, int Dz)> exits)
    {
        Village v = s.V;
        Gen g = v.G;
        byte biome = (byte)v.F;

        // The trails first: they wander a little, and their tiles and the ones beside them stay clear.
        HashSet<(int, int)> clear = new();
        int step = 0;
        foreach (var (ex, ez, dx, dz) in exits)
        {
            int x = ex + dx, z = ez + dz;
            for (int k = 0; k < FringeWidth; k++, step++)
            {
                if (x < Border + 1 || z < Border + 1 || x >= g.Size - Border - 1 || z >= g.Size - Border - 1) break;
                clear.Add((x, z));
                clear.Add((x + dz, z + dx));
                clear.Add((x - dz, z - dx));
                if (g.Map.GroundAt(x, z) != GroundType.Water && TileMap.IsNaturalProp(g.Map.BlockAt(x, z)))
                    g.Map.SetBlock(x, z, BlockType.None, 0);
                // The worn dirt fades out the further it goes.
                byte ground = g.Map.GroundAt(x, z);
                if (ground == s.Wild && MathUtil.Hash01(g.Seed + 331, x, z) > (float)k / FringeWidth)
                    g.Map.SetGround(x, z, GroundType.Dirt);
                // Now and then it steps sideways (keeping the trail joined up) before going on.
                float jog = MathUtil.Hash01(g.Seed + 333, step, k);
                if (k > 1 && jog < 0.25f)
                {
                    int side = jog < 0.125f ? 1 : -1;
                    x += dz * side;
                    z += dx * side;
                    clear.Add((x, z));
                    if (TileMap.IsNaturalProp(g.Map.BlockAt(x, z))) g.Map.SetBlock(x, z, BlockType.None, 0);
                }
                x += dx;
                z += dz;
            }
        }

        int reach = FringeWidth + 4;
        for (int z = v.Z0 - reach; z <= v.Z1 + reach; z++)
        {
            for (int x = v.X0 - reach; x <= v.X1 + reach; x++)
            {
                if (x < Border || z < Border || x >= g.Size - Border || z >= g.Size - Border) continue;
                // Tiles out from the square (0 on its own edge row, which the forest inside never reaches).
                int out_ = Math.Max(Math.Max(v.X0 - x, x - v.X1), Math.Max(v.Z0 - z, z - v.Z1));
                if (out_ < 0) continue;
                // With walls, the ring round them and the ways out of the gates stay clear.
                if (g.BaseWalls && (out_ <= 4 || Math.Abs(x - v.Bx) <= 2 || Math.Abs(z - v.Bz) <= 2)) continue;
                if (clear.Contains((x, z)) || g.Map.BlockAt(x, z) != BlockType.None) continue;
                byte ground = g.Map.GroundAt(x, z);
                if (ground == GroundType.Water || ground == GroundType.Stone || ground == GroundType.Road) continue;
                if (g.L.BiomeAt(x, z) != biome || InRuin(g, x, z)) continue;
                // A ragged fade: the noise pushes the edge in and out by a few tiles.
                float t = (out_ + (Noise.Fbm(g.Seed + 337, x / 6f, z / 6f, 2) - 0.5f) * 10f) / FringeWidth;
                if (t >= 1f) continue;
                t = MathUtil.Clamp01(t);
                float thick = 1f - t * t * (3f - 2f * t);
                float trees = 0.55f * thick;
                float h = MathUtil.Hash01(g.Seed + 339, x, z);
                if (h < trees) g.Map.SetBlock(x, z, BlockType.Tree, biome);
                else if (h < trees + 0.02f * thick) g.Map.SetBlock(x, z, BlockType.Boulder, biome);
                else if (h < trees + 0.07f * thick) g.Map.SetBlock(x, z, BlockType.Hedge, biome);
            }
        }
    }

    /// <summary>Whether a tile is in or right beside one of the wild's walled ruins.</summary>
    static bool InRuin(Gen g, int x, int z)
    {
        foreach (var r in g.RuinRects)
            if (x >= r.X - 1 && x <= r.X + r.W && z >= r.Z - 1 && z <= r.Z + r.H) return true;
        return false;
    }

    // ------------------------------------------------------------------ chain-link

    /// <summary>
    /// A 2-tile chain-link section on two side by side tiles, the wire along their edge on side (ex, ez). Turned so
    /// its own south edge faces that way; the anchor is the tile at its own +x end (see Scenery).
    /// </summary>
    static void ChainLink(Suburb s, (int X, int Z) t0, (int X, int Z) t1, int ex, int ez)
    {
        Village v = s.V;
        int turns = HouseStyle.TurnsFor(ex, ez);
        Scenery.TurnOffset(1f, 0f, turns, out float ux, out float uz);
        bool firstIsAnchor = (t0.X - t1.X) * ux + (t0.Z - t1.Z) * uz > 0f;
        (int X, int Z) anchor = firstIsAnchor ? t0 : t1, part = firstIsAnchor ? t1 : t0;
        v.G.Map.SetBlock(anchor.X, anchor.Z, BlockType.ChainLink, Scenery.Data(v.F, turns, false));
        v.G.Map.SetBlock(part.X, part.Z, BlockType.ChainLink, Scenery.Data(v.F, turns, true));
        s.Fences.Add((anchor.X, anchor.Z, BlockType.ChainLink, turns));
    }

    /// <summary>A 1-tile return, the wire along the tile's edge on side (ex, ez).</summary>
    static void ChainLinkReturn(Suburb s, (int X, int Z) t, int ex, int ez)
    {
        Village v = s.V;
        int turns = HouseStyle.TurnsFor(ex, ez);
        v.G.Map.SetBlock(t.X, t.Z, BlockType.ChainLinkEnd, Scenery.Data(v.F, turns, false));
        if (v.At(t.X, t.Z) == OccFree) v.Set(t.X, t.Z, OccYard);
        s.Fences.Add((t.X, t.Z, BlockType.ChainLinkEnd, turns));
    }

    /// <summary>
    /// Every section brings the post at its start; a section whose far end meets no other section's start gets a
    /// terminal post there (Scenery.EndPostBit), unless another free end already has one at that point.
    /// </summary>
    static void TerminalPosts(Suburb s)
    {
        HashSet<(int, int)> posts = new();
        foreach (var fence in s.Fences) posts.Add(FenceEnd(fence.X, fence.Z, fence.Block, fence.Turns, -1));
        foreach (var fence in s.Fences)
        {
            (int, int) end = FenceEnd(fence.X, fence.Z, fence.Block, fence.Turns, 1);
            if (!posts.Add(end)) continue;
            TileMap map = s.V.G.Map;
            map.SetBlock(fence.X, fence.Z, fence.Block, (byte)(map.DataAt(fence.X, fence.Z) | Scenery.EndPostBit));
        }
    }

    /// <summary>A section's start (end -1) or far end (1), in half tiles.</summary>
    static (int, int) FenceEnd(int ax, int az, byte block, int turns, int end)
    {
        Scenery.Size(block, out int w, out _);
        Scenery.ModelOffset(block, turns, out float ox, out float oz);
        Scenery.TurnOffset(end * w * 0.5f, 0f, turns, out float tx, out float tz);
        return ((int)MathF.Round((ax + 0.5f + ox + tx) * 2f), (int)MathF.Round((az + 0.5f + oz + tz) * 2f));
    }

    static void Shuffle<T>(Gen g, List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = g.Rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
