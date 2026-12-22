using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Generated walls: rock, and ruin walls (cracked, metal, stone) and hedges that have no model. Instead of a box
    /// per tile, touching tiles make one mass with leaning sides, a bevel around the top and an outline that wanders
    /// in and out of the tile edges, with outer corners cut and inner corners filled. Rock is the roughest: every
    /// stretch of its outline kinks at a jittered point, its sides break at a ledge part way up, its top rises and
    /// falls and big masses swell into humps. Masonry and metal keep straight sides with their corners cut square
    /// across; hedges are low and rounded. Movement still uses whole tiles.
    ///
    /// A wall with a surface texture (stonewall.png) carries it on every face, projected straight onto the face
    /// from whichever axis it faces most (tops from above), 32 texture pixels a tile like the ground.
    ///
    /// The shape is built around each tile corner from the four tiles that meet there (the corner's "cell": a
    /// quarter of each of those tiles). Points shared with the next cell depend only on the tiles both cells can see,
    /// and every random wobble comes from a hash of the point's position, so cells (and chunks) always meet exactly.
    /// </summary>
    public sealed partial class ChunkMeshBuilder
    {
        /// <summary>How one kind of generated wall is shaped. Lengths are in tiles.</summary>
        sealed class WallStyle
        {
            public float Height;
            /// <summary>How far the outline wanders across the tile edge (mostly inwards).</summary>
            public float Jitter;
            /// <summary>Outer corners are cut back this far along both edges.</summary>
            public float Cut;
            /// <summary>Cut outer corners straight across (masonry) rather than pulling one point in (rock).</summary>
            public bool Chamfer;
            /// <summary>Inner corners are filled out this far.</summary>
            public float Fill;
            /// <summary>How far the sides lean in between the foot and the shoulder.</summary>
            public float Lean;
            /// <summary>How far the ledge part way up a side juts out or sinks in (0: flat sides).</summary>
            public float Ledge;
            /// <summary>The bevel between the sides and the top: its height and how far it reaches in.</summary>
            public float BevelDrop, BevelIn;
            /// <summary>How far points on top rise and fall.</summary>
            public float Bumps;
            /// <summary>How far the top can swell well inside a big mass (at least a tile from any edge).</summary>
            public float Rise;
            /// <summary>Brightness varies by up to this much from face to face.</summary>
            public float Variation;
            /// <summary>Each stretch of outline kinks at a point pushed this far in or out (0: straight stretches).</summary>
            public float Kink;
            /// <summary>How much the slopes of the top count in its shading (0 or 1: as they are; more: its facets show).</summary>
            public float Facets;
            public bool Cracks;
        }

        // Rock's outline limits (Jitter, Cut, Lean, BevelIn) keep the top of a lone corner from folding over its
        // middle: an outline point can reach at most 0.4 of a tile in. Its roughness comes from the kinks, ledges,
        // bumps and the facets of its top instead.
        static readonly WallStyle RockWallStyle = new WallStyle
        {
            Height = 1f, Jitter = 0.12f, Cut = 0.2f, Fill = 0.07f, Lean = 0.1f, Ledge = 0.15f,
            BevelDrop = 0.24f, BevelIn = 0.13f, Bumps = 0.18f, Rise = 0.45f, Variation = 0.16f, Kink = 0.07f, Facets = 3f
        };
        static readonly WallStyle CrackedWallStyle = new WallStyle
        {
            Height = 1f, Jitter = 0.05f, Cut = 0.16f, Chamfer = true, Fill = 0.04f, Lean = 0.05f,
            BevelDrop = 0.12f, BevelIn = 0.1f, Bumps = 0.03f, Variation = 0.05f, Cracks = true
        };
        static readonly WallStyle RuinWallStyle = new WallStyle
        {
            Height = 1f, Jitter = 0.04f, Cut = 0.15f, Chamfer = true, Fill = 0.04f, Lean = 0.04f,
            BevelDrop = 0.1f, BevelIn = 0.08f, Bumps = 0.03f, Variation = 0.05f
        };
        static readonly WallStyle MetalWallStyle = new WallStyle
        {
            Height = 1f, Cut = 0.14f, Chamfer = true, Lean = 0.02f, BevelDrop = 0.08f, BevelIn = 0.07f, Variation = 0.03f
        };
        static readonly WallStyle HedgeStyle = new WallStyle
        {
            Height = 0.6f, Jitter = 0.08f, Cut = 0.24f, Fill = 0.05f, Lean = 0.06f, Ledge = 0.03f,
            BevelDrop = 0.2f, BevelIn = 0.18f, Bumps = 0.04f, Variation = 0.06f, Kink = 0.04f, Facets = 1.5f
        };

        /// <summary>Walls of one family join into one mass: rock and ruin walls are one family, hedges another.</summary>
        const int FamilyRock = 1, FamilyHedge = 2;
        /// <summary>The foot flares out this far and sinks this far into the ground, so no seam shows.</summary>
        const float WallFoot = 0.02f;
        /// <summary>Sides darken towards the ground, as the placeholder boxes do; a ledge sits part way.</summary>
        const float WallBaseDarken = 0.72f, WallLedgeDarken = 0.86f;

        // The four tiles around a corner point, counter-clockwise from the south-west, as offsets from the point.
        static readonly int[] QuadX = { -1, 0, 0, -1 };
        static readonly int[] QuadZ = { -1, -1, 0, 0 };
        // Their centres, and the midpoints of the four tile edges that meet at the point (side i lies between
        // quadrants i and i + 1), relative to the point.
        static readonly Vector2[] CentreAt = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };
        static readonly Vector2[] SideAt = { new Vector2(0f, -0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 0.5f), new Vector2(-0.5f, 0f) };

        /// <summary>A point on a wall's outline (xz), the way into the wall, and its foot, ledge, shoulder and top-of-bevel points.</summary>
        struct RimPoint
        {
            public Vector2 P;
            public Vector2 In;
            public Vector3 Foot, Mid, Shoulder, Top;
            /// <summary>The quadrant whose tile the wall here belongs to (its colours).</summary>
            public int Owner;
        }

        // The cell being built: its corner point, which quadrants are wall, their styles and the tops of their centres.
        int _px, _pz, _mask;
        readonly WallStyle[] _cellStyle = new WallStyle[4];
        readonly Vector3[] _centreTop = new Vector3[4];

        // ------------------------------------------------------------------ which tiles

        /// <summary>
        /// The family of the generated wall on a tile, or 0: no wall, a built wall, or a ruin wall or hedge that a
        /// model draws. Rock is always shaped here.
        /// </summary>
        int WallFamily(int x, int z)
        {
            if (_g.Unshaded || !_map.InBounds(x, z)) return 0;
            byte b = _map.BlockAt(x, z);
            switch (b)
            {
                case BlockType.StoneWall:
                    return FamilyRock;
                case BlockType.CrackedWall:
                case BlockType.MetalWall:
                case BlockType.RuinWall:
                    return Modelled(x, z, b) ? 0 : FamilyRock;
                case BlockType.Hedge:
                    return Modelled(x, z, b) ? 0 : FamilyHedge;
                default:
                    return 0;
            }
        }

        /// <summary>True when a model will draw this block (the same lookup Model makes).</summary>
        bool Modelled(int x, int z, byte b)
        {
            if (!_g.Textured || !WorldArt.BlockHasArt(b)) return false;
            int turns;
            int piece = Pieced(b) ? PieceFor(JoinMask(x, z), out turns) : WorldArt.PieceNone;
            bool usedPiece;
            int faction = BlockFaction(x, z, b, _map.DataAt(x, z));
            return WorldArt.BlockModels(b, piece, faction, _map.GroundAt(x, z), out usedPiece) != null;
        }

        /// <summary>True when every tile around is the same wall, so nothing of this tile's ground can show.</summary>
        bool WallInterior(int x, int z, int family)
        {
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dz != 0) && WallFamily(x + dx, z + dz) != family) return false;
            return true;
        }

        static WallStyle StyleOf(byte block)
        {
            switch (block)
            {
                case BlockType.CrackedWall: return CrackedWallStyle;
                case BlockType.MetalWall: return MetalWallStyle;
                case BlockType.RuinWall: return RuinWallStyle;
                case BlockType.Hedge: return HedgeStyle;
                default: return RockWallStyle;
            }
        }

        /// <summary>
        /// Side and top colours of a generated wall tile. Hedges take the leaf colour of their biome's trees; a wall
        /// with a surface texture is white (the texture gives the colour) and only shaded.
        /// </summary>
        void WallColours(int x, int z, out Color side, out Color top)
        {
            byte b = _map.BlockAt(x, z);
            if (_g.Textured && WorldArt.HasSurface(b))
            {
                side = Vary(Color.white, x, z, 0.05f);
                top = Color.white;
                return;
            }
            switch (b)
            {
                case BlockType.CrackedWall:
                    side = Vary(new Color(0.44f, 0.4f, 0.36f), x, z, 0.08f);
                    top = new Color(0.5f, 0.46f, 0.42f);
                    break;
                case BlockType.MetalWall:
                    side = Vary(new Color(0.46f, 0.51f, 0.57f), x, z, 0.03f);
                    top = new Color(0.62f, 0.67f, 0.73f);
                    break;
                case BlockType.RuinWall:
                    side = Vary(new Color(0.5f, 0.48f, 0.45f), x, z, 0.06f);
                    top = new Color(0.58f, 0.56f, 0.52f);
                    break;
                case BlockType.Hedge:
                {
                    int biome = TileMap.NaturalBiome(BlockType.Hedge, _map.DataAt(x, z));
                    byte ground = biome > 0 ? Factions.Get(biome).Ground : GroundType.Dirt;
                    side = TilePalette.Canopy(ground, x, z);
                    top = TilePalette.Scale(side, 1.18f);
                    break;
                }
                default:
                    side = Vary(new Color(0.45f, 0.44f, 0.46f), x, z, 0.06f);
                    top = new Color(0.55f, 0.54f, 0.56f);
                    break;
            }
        }

        // ------------------------------------------------------------------ cells

        /// <summary>Builds the walls around one tile corner (once for each family present there).</summary>
        void WallCorner(int px, int pz)
        {
            int f0 = WallFamily(px - 1, pz - 1), f1 = WallFamily(px, pz - 1), f2 = WallFamily(px, pz), f3 = WallFamily(px - 1, pz);
            if (f0 == 0 && f1 == 0 && f2 == 0 && f3 == 0) return;
            _g.Reserve(256);
            for (int family = FamilyRock; family <= FamilyHedge; family++)
            {
                int mask = (f0 == family ? 1 : 0) | (f1 == family ? 2 : 0) | (f2 == family ? 4 : 0) | (f3 == family ? 8 : 0);
                if (mask != 0) WallCell(px, pz, mask);
            }
        }

        void WallCell(int px, int pz, int mask)
        {
            _px = px;
            _pz = pz;
            _mask = mask;
            int walls = 0;
            for (int q = 0; q < 4; q++)
            {
                _cellStyle[q] = null;
                if ((mask & (1 << q)) == 0) continue;
                walls++;
                int tx = px + QuadX[q], tz = pz + QuadZ[q];
                WallStyle st = StyleOf(_map.BlockAt(tx, tz));
                _cellStyle[q] = st;
                int kx = 2 * tx + 1, kz = 2 * tz + 1;
                _centreTop[q] = At(new Vector2(tx + 0.5f, tz + 0.5f), TopHeight(kx, kz, st.Height, st.Bumps) + Rise(kx, kz));
            }
            switch (walls)
            {
                case 4:
                    WallFull();
                    break;
                case 1:
                    for (int q = 0; q < 4; q++)
                        if (CellWall(q)) WallConvex(q);
                    break;
                case 3:
                    for (int o = 0; o < 4; o++)
                        if (!CellWall(o)) WallConcave(o);
                    break;
                default:
                    if (mask == 5)
                    {
                        // Two walls touching only at the corner stay apart, each with its corner cut.
                        WallConvex(0);
                        WallConvex(2);
                    }
                    else if (mask == 10)
                    {
                        WallConvex(1);
                        WallConvex(3);
                    }
                    else
                    {
                        for (int q = 0; q < 4; q++)
                        {
                            if (!CellWall(q) || !CellWall(q + 1)) continue;
                            WallEdge(q);
                            break;
                        }
                    }
                    break;
            }
        }

        bool CellWall(int q)
        {
            return (_mask & (1 << (q & 3))) != 0;
        }

        /// <summary>One wall tile alone in the cell: an outer corner, cut back.</summary>
        void WallConvex(int q)
        {
            WallStyle st = _cellStyle[q];
            RimPoint a = Rim((q + 3) & 3), b = Rim(q);
            Vector3 c = _centreTop[q];
            if (st.Chamfer)
            {
                // Cut straight across, so the sides run straight right up to the cut.
                Vector2 p1 = CornerAt(SideAt[(q + 3) & 3] * (2f * st.Cut), st);
                Vector2 p2 = CornerAt(SideAt[q] * (2f * st.Cut), st);
                RimPoint k1 = RimCorner(p1, CentreAt[q], a.P, a.In, p2, Vector2.zero, q, st);
                RimPoint k2 = RimCorner(p2, CentreAt[q], p1, Vector2.zero, b.P, b.In, q, st);
                SideAndTop(a, k1, q, c);
                SideAndTop(k1, k2, q, c);
                SideAndTop(k2, b, q, c);
                return;
            }
            RimPoint k = RimCorner(CornerAt(CentreAt[q] * (2f * st.Cut), st), CentreAt[q], a.P, a.In, b.P, b.In, q, st);
            SideAndTop(a, k, a.Owner, c);
            SideAndTop(k, b, b.Owner, c);
        }

        /// <summary>Two wall tiles side by side: a straight stretch of wall, with a wobble at the corner point.</summary>
        void WallEdge(int q)
        {
            int q1 = (q + 1) & 3;
            RimPoint a = Rim((q + 3) & 3), b = Rim(q1);
            WallStyle st = Rougher(_cellStyle[q], _cellStyle[q1]);
            RimPoint k = RimCorner(CornerAt(Vector2.zero, st), a.In, a.P, a.In, b.P, b.In, a.Owner, st);
            Vector3 m = SideTop(q);
            SideAndTop(a, k, a.Owner, m);
            SideAndTop(k, b, b.Owner, m);
            TopTri(m, _centreTop[q1], b.Top);
            TopTri(m, a.Top, _centreTop[q]);
        }

        /// <summary>Three wall tiles: an inner corner around the open one, filled out a little.</summary>
        void WallConcave(int o)
        {
            int q1 = (o + 1) & 3, q2 = (o + 2) & 3, q3 = (o + 3) & 3;
            RimPoint a = Rim(o), b = Rim(q3);
            WallStyle st = Rougher(_cellStyle[q1], _cellStyle[q3]);
            RimPoint k = RimCorner(CornerAt(CentreAt[o] * (2f * st.Fill), st), -CentreAt[o], a.P, a.In, b.P, b.In, a.Owner, st);
            SideAndTop(a, k, a.Owner, _centreTop[q1]);
            SideAndTop(k, b, b.Owner, _centreTop[q3]);
            Vector3 m1 = SideTop(q1), m2 = SideTop(q2);
            TopTri(k.Top, _centreTop[q1], m1);
            TopTri(k.Top, m1, _centreTop[q2]);
            TopTri(k.Top, _centreTop[q2], m2);
            TopTri(k.Top, m2, _centreTop[q3]);
        }

        /// <summary>
        /// The side from outline point a to b and the top between it and fan (a point on the wall's top). When the
        /// style has a Kink and the stretch is long enough, the side breaks at a jittered point between them, with
        /// its own ledge and shoulder, and the top's edge rises or falls there (staying on the line from a to b, so
        /// the top never folds). Only this cell draws the stretch, so the kink needs no partner in the next cell.
        /// </summary>
        void SideAndTop(RimPoint a, RimPoint b, int owner, Vector3 fan)
        {
            WallStyle st = _cellStyle[owner];
            if (st.Kink <= 0f || (b.P - a.P).sqrMagnitude < 0.1225f)
            {
                WallSide(a, b, owner);
                TopTri(fan, a.Top, b.Top);
                return;
            }
            Vector2 inward = SegmentInward(a.P, b.P, a.In + b.In);
            int fx = Mathf.RoundToInt((a.P.x + b.P.x) * 8f), fz = Mathf.RoundToInt((a.P.y + b.P.y) * 8f);
            // Mostly inwards, like the rest of the outline, so walls hardly reach over the tiles next to them.
            float push = (MathUtil.Hash01(283u, fx, fz) - 0.35f) * 2f * st.Kink;
            float along = 0.35f + 0.3f * MathUtil.Hash01(293u, fx, fz);
            Vector2 p = Vector2.Lerp(a.P, b.P, along) + inward * push;
            RimPoint m = MakeRim(p, inward, owner, st, fx, fz);
            Vector3 top = Vector3.Lerp(a.Top, b.Top, along);
            m.Top = new Vector3(top.x, m.Top.y, top.z);
            WallSide(a, m, owner);
            WallSide(m, b, owner);
            TopTri(fan, a.Top, m.Top);
            TopTri(fan, m.Top, b.Top);
        }

        /// <summary>Wall all round: only the top, rising and falling a little (and swelling inside big rock masses).</summary>
        void WallFull()
        {
            float bumps = Mathf.Min(Mathf.Min(_cellStyle[0].Bumps, _cellStyle[1].Bumps), Mathf.Min(_cellStyle[2].Bumps, _cellStyle[3].Bumps));
            int kx = 2 * _px, kz = 2 * _pz;
            Vector3 o = At(new Vector2(_px, _pz), TopHeight(kx, kz, _cellStyle[0].Height, bumps) + Rise(kx, kz));
            for (int i = 0; i < 4; i++)
            {
                Vector3 m = SideTop(i);
                TopTri(o, _centreTop[i], m);
                TopTri(o, m, _centreTop[(i + 1) & 3]);
            }
        }

        static WallStyle Rougher(WallStyle a, WallStyle b)
        {
            return a.Jitter >= b.Jitter ? a : b;
        }

        // ------------------------------------------------------------------ points

        static Vector3 At(Vector2 p, float y)
        {
            return new Vector3(p.x, y, p.y);
        }

        static float TopHeight(int kx, int kz, float height, float bumps)
        {
            return height + (MathUtil.Hash01(229u, kx, kz) - 0.5f) * 2f * bumps;
        }

        /// <summary>
        /// The shoulder (where the bevel starts) below a point on top: BevelDrop down, give or take half the bumps,
        /// so however the top rises and falls the bevel never turns upside down.
        /// </summary>
        static float ShoulderHeight(float top, int kx, int kz, WallStyle st)
        {
            return top - st.BevelDrop + (MathUtil.Hash01(233u, kx, kz) - 0.5f) * st.Bumps;
        }

        /// <summary>
        /// How far a point on top (at doubled coordinates kx, kz) swells above the wall's height. Only where every
        /// tile within a tile of the point is generated wall, so the outline, and what a wall hides behind it, keep
        /// the usual height; the least of those tiles' styles' Rise applies (none where masonry or metal is near).
        /// </summary>
        float Rise(int kx, int kz)
        {
            float x = kx * 0.5f, z = kz * 0.5f;
            int x0 = Mathf.FloorToInt(x - 2f) + 1, x1 = Mathf.CeilToInt(x + 1f) - 1;
            int z0 = Mathf.FloorToInt(z - 2f) + 1, z1 = Mathf.CeilToInt(z + 1f) - 1;
            float rise = float.MaxValue;
            for (int tz = z0; tz <= z1; tz++)
            {
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (WallFamily(tx, tz) == 0) return 0f;
                    rise = Mathf.Min(rise, StyleOf(_map.BlockAt(tx, tz)).Rise);
                }
            }
            if (rise <= 0f) return 0f;
            return rise * (0.4f + 0.6f * MathUtil.Hash01(271u, kx, kz));
        }

        /// <summary>
        /// Where the outline crosses a side of the cell (a tile edge with wall on one side only). It is shared with
        /// the neighbouring cell, so it depends only on the two tiles along the edge.
        /// </summary>
        RimPoint Rim(int side)
        {
            int wallQ = CellWall(side) ? side & 3 : (side + 1) & 3;
            WallStyle st = _cellStyle[wallQ];
            Vector2 at = SideAt[side & 3];
            Vector2 inward = (CentreAt[wallQ] - at) * 2f;
            int kx = 2 * _px + (int)(at.x * 2f), kz = 2 * _pz + (int)(at.y * 2f);
            // Mostly inwards, so walls hardly reach over the walkable tiles next to them.
            float j = (MathUtil.Hash01(211u, kx, kz) - 0.3f) * 2f * st.Jitter;
            Vector2 p = new Vector2(_px + at.x, _pz + at.y) + inward * j;
            return MakeRim(p, inward, wallQ, st, kx, kz);
        }

        /// <summary>A point of the cell's own (local to the corner point), with its wobble.</summary>
        Vector2 CornerAt(Vector2 local, WallStyle st)
        {
            int kx = 2 * _px, kz = 2 * _pz;
            Vector2 p = new Vector2(_px, _pz) + local;
            p.x += (MathUtil.Hash01(223u, kx, kz) - 0.5f) * 2f * st.Jitter;
            p.y += (MathUtil.Hash01(227u, kx, kz) - 0.5f) * 2f * st.Jitter;
            return p;
        }

        /// <summary>The cell's own outline point p, between outline points prev and next (hint points into the wall).</summary>
        RimPoint RimCorner(Vector2 p, Vector2 hint, Vector2 prev, Vector2 prevIn, Vector2 next, Vector2 nextIn, int owner, WallStyle st)
        {
            Vector2 n1 = SegmentInward(prev, p, prevIn + hint);
            Vector2 n2 = SegmentInward(p, next, nextIn + hint);
            // Mitred, so the shoulder and the top of the bevel keep their distance from both sides of the corner.
            float denom = Mathf.Max(0.25f, 1f + Vector2.Dot(n1, n2));
            return MakeRim(p, (n1 + n2) / denom, owner, st, 2 * _px, 2 * _pz);
        }

        /// <summary>The foot, ledge, shoulder and top of the bevel above outline point p (heights hashed from kx, kz).</summary>
        static RimPoint MakeRim(Vector2 p, Vector2 inward, int owner, WallStyle st, int kx, int kz)
        {
            float top = TopHeight(kx, kz, st.Height, st.Bumps);
            float shoulder = ShoulderHeight(top, kx, kz, st);
            RimPoint r;
            r.P = p;
            r.In = inward;
            r.Owner = owner;
            r.Foot = At(p - inward * WallFoot, -WallFoot);
            r.Shoulder = At(p + inward * st.Lean, shoulder);
            r.Top = At(p + inward * (st.Lean + st.BevelIn), top);
            // The ledge: part way up, jutting out of (or sinking into) the straight line from foot to shoulder.
            float t = 0.4f + MathUtil.Hash01(263u, kx, kz) * 0.25f;
            float jut = (MathUtil.Hash01(269u, kx, kz) - 0.5f) * 2f * st.Ledge;
            r.Mid = At(p + inward * (st.Lean * t - jut), shoulder * t);
            return r;
        }

        /// <summary>The unit normal of the segment from p to q that points into the wall (the side hint is on).</summary>
        static Vector2 SegmentInward(Vector2 p, Vector2 q, Vector2 hint)
        {
            Vector2 d = q - p;
            if (d.sqrMagnitude < 1e-8f) return hint.normalized;
            Vector2 n = new Vector2(d.y, -d.x).normalized;
            return Vector2.Dot(n, hint) < 0f ? -n : n;
        }

        /// <summary>The top of a cell side with wall on both sides: its midpoint, at the top's height.</summary>
        Vector3 SideTop(int side)
        {
            WallStyle s0 = _cellStyle[side & 3], s1 = _cellStyle[(side + 1) & 3];
            Vector2 at = SideAt[side & 3];
            int kx = 2 * _px + (int)(at.x * 2f), kz = 2 * _pz + (int)(at.y * 2f);
            return At(new Vector2(_px + at.x, _pz + at.y), TopHeight(kx, kz, s0.Height, Mathf.Min(s0.Bumps, s1.Bumps)) + Rise(kx, kz));
        }

        // ------------------------------------------------------------------ faces

        /// <summary>The leaning side (two facets when the wall has a ledge) and the bevel above it, from outline point a to b.</summary>
        void WallSide(RimPoint a, RimPoint b, int owner)
        {
            int tx = _px + QuadX[owner], tz = _pz + QuadZ[owner];
            WallStyle st = _cellStyle[owner];
            byte surface = SurfaceOf(tx, tz);
            Color side, top;
            WallColours(tx, tz, out side, out top);
            Vector2 inward = SegmentInward(a.P, b.P, a.In + b.In);
            Vector3 outward = new Vector3(-inward.x, 0f, -inward.y);
            int fx = Mathf.RoundToInt((a.P.x + b.P.x) * 8f), fz = Mathf.RoundToInt((a.P.y + b.P.y) * 8f);
            float vary = 1f + (MathUtil.Hash01(239u, fx, fz) - 0.5f) * 2f * st.Variation;
            if (st.Ledge > 0f)
            {
                float varyUp = 1f + (MathUtil.Hash01(281u, fx, fz) - 0.5f) * 2f * st.Variation;
                WallQuad(a.Foot, a.Mid, b.Mid, b.Foot, outward, side, vary, WallBaseDarken, WallLedgeDarken, surface);
                WallQuad(a.Mid, a.Shoulder, b.Shoulder, b.Mid, outward, side, varyUp, WallLedgeDarken, 1f, surface);
            }
            else
            {
                WallQuad(a.Foot, a.Shoulder, b.Shoulder, b.Foot, outward, side, vary, WallBaseDarken, 1f, surface);
            }
            WallQuad(a.Shoulder, a.Top, b.Top, b.Shoulder, outward + Vector3.up, TilePalette.Mix(side, top, 0.5f), vary, 1f, 1f, surface);
            if (st.Cracks && MathUtil.Hash01(241u, fx, fz) < 0.4f) Crack(a.Foot, a.Shoulder, b.Shoulder, b.Foot, outward, fx, fz);
        }

        /// <summary>The block whose surface texture a wall tile's faces carry, or 0 for plain coloured faces.</summary>
        byte SurfaceOf(int x, int z)
        {
            if (!_g.Textured) return 0;
            byte b = _map.BlockAt(x, z);
            return WorldArt.HasSurface(b) ? b : (byte)0;
        }

        /// <summary>
        /// A flat-shaded quad (a, d along its lower edge, b, c along its upper one), turned to face the hint's way.
        /// Its lower and upper edges are shaded by their own factors (sides darken towards the ground). surface:
        /// the block whose texture it carries, or 0.
        /// </summary>
        void WallQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint, Color colour, float vary, float lowerK, float upperK, byte surface)
        {
            Vector3 n = Vector3.Cross(c - a, d - b);
            if (n.sqrMagnitude < 1e-10f) return;
            bool flip = Vector3.Dot(n, hint) < 0f;
            if (flip) n = -n;
            n.Normalize();
            float k = WorldArt.SunShade(n) * vary;
            Color32 upper = C(colour, k * upperK, 255);
            Color32 lower = C(colour, k * lowerK, 255);
            if (surface != 0)
            {
                if (flip) SurfaceQuad(a, d, c, b, lower, lower, upper, upper, n, surface);
                else SurfaceQuad(a, b, c, d, lower, upper, upper, lower, n, surface);
                return;
            }
            if (flip) _g.Quad(a, d, c, b, lower, lower, upper, upper);
            else _g.Quad(a, b, c, d, lower, upper, upper, lower);
        }

        /// <summary>A quad (listed clockwise from its front) carrying a wall's surface texture.</summary>
        void SurfaceQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd, Vector3 n, byte surface)
        {
            Vector4 rect = WorldArt.SurfaceRect(surface);
            float inv = 1f / WorldArt.SurfaceTiles(surface);
            Vector4 extra = new Vector4(1f, 1f, 1f, 1f);
            int i = _g.Vertex(a, ca, Project(a, n) * inv, rect, extra);
            _g.Vertex(b, cb, Project(b, n) * inv, rect, extra);
            _g.Vertex(c, cc, Project(c, n) * inv, rect, extra);
            _g.Vertex(d, cd, Project(d, n) * inv, rect, extra);
            _g.Triangle(i, i + 1, i + 2);
            _g.Triangle(i, i + 2, i + 3);
        }

        /// <summary>
        /// Texture coordinates (in tiles) of a point on a face with normal n: straight from above for faces that look
        /// up most, otherwise straight from the side they face, the right way round as seen from outside.
        /// </summary>
        static Vector2 Project(Vector3 p, Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ay >= ax && ay >= az) return new Vector2(p.x, p.z);
            if (ax >= az) return new Vector2(n.x > 0f ? p.z : -p.z, p.y);
            return new Vector2(n.z < 0f ? p.x : -p.x, p.y);
        }

        /// <summary>A dark, slanting crack on a side face (foot f0 to f1, shoulder s0 to s1).</summary>
        void Crack(Vector3 f0, Vector3 s0, Vector3 s1, Vector3 f1, Vector3 hint, int kx, int kz)
        {
            float u = 0.2f + MathUtil.Hash01(251u, kx, kz) * 0.5f;
            float slant = (MathUtil.Hash01(257u, kx, kz) - 0.5f) * 0.3f;
            const float w = 0.12f;
            Vector3 n = Vector3.Cross(s1 - f0, f1 - s0);
            if (n.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(n, hint) < 0f) n = -n;
            Vector3 lift = n.normalized * 0.01f;
            Vector3 a = OnFace(f0, s0, s1, f1, u, 0.15f) + lift;
            Vector3 b = OnFace(f0, s0, s1, f1, u + slant, 0.85f) + lift;
            Vector3 c = OnFace(f0, s0, s1, f1, u + slant + w, 0.85f) + lift;
            Vector3 d = OnFace(f0, s0, s1, f1, u + w, 0.15f) + lift;
            WallQuad(a, b, c, d, hint, new Color(0.16f, 0.14f, 0.13f), 1f, 1f, 1f, 0);
        }

        static Vector3 OnFace(Vector3 f0, Vector3 s0, Vector3 s1, Vector3 f1, float u, float v)
        {
            return Vector3.Lerp(Vector3.Lerp(f0, f1, u), Vector3.Lerp(s0, s1, u), v);
        }

        /// <summary>A flat-shaded triangle of a wall's top, coloured by the tile it lies on.</summary>
        void TopTri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) return;
            if (n.y < 0f)
            {
                Vector3 t = b;
                b = c;
                c = t;
                n = -n;
            }
            float cx = (a.x + b.x + c.x) / 3f, cz = (a.z + b.z + c.z) / 3f;
            int q = cx < _px ? (cz < _pz ? 0 : 3) : (cz < _pz ? 1 : 2);
            if (!CellWall(q))
                for (int i = 0; i < 4; i++)
                    if (CellWall(i))
                    {
                        q = i;
                        break;
                    }
            int tx = _px + QuadX[q], tz = _pz + QuadZ[q];
            Color side, top;
            WallColours(tx, tz, out side, out top);
            float vary = 1f + (MathUtil.Hash01(239u, Mathf.RoundToInt(cx * 16f), Mathf.RoundToInt(cz * 16f)) - 0.5f) * _cellStyle[q].Variation;
            n.Normalize();
            // Rough tops shade as if their slopes were steeper, so their facets show (the texture keeps the real slope).
            float facets = Mathf.Max(1f, _cellStyle[q].Facets);
            Vector3 shading = new Vector3(n.x * facets, n.y, n.z * facets).normalized;
            Color32 col = C(top, WorldArt.SunShade(shading) * vary, 255);
            byte surface = SurfaceOf(tx, tz);
            if (surface == 0)
            {
                _g.Tri(a, b, c, col);
                return;
            }
            Vector4 rect = WorldArt.SurfaceRect(surface);
            float inv = 1f / WorldArt.SurfaceTiles(surface);
            Vector4 extra = new Vector4(1f, 1f, 1f, 1f);
            int first = _g.Vertex(a, col, Project(a, n) * inv, rect, extra);
            _g.Vertex(b, col, Project(b, n) * inv, rect, extra);
            _g.Vertex(c, col, Project(c, n) * inv, rect, extra);
            _g.Triangle(first, first + 1, first + 2);
        }
    }
}
