using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Turns one 16x16 chunk of the tile grid into mesh geometry (world coordinates).
    ///
    /// Placeholder art: ground tiles become flat vertex-coloured quads with corner shading next to walls; walls
    /// become boxes whose hidden faces are skipped; props (trees, torches, lampposts...) are made of a few small
    /// boxes. Vertex alpha below 1 marks emissive parts (flames, lamps) that stay bright at night.
    ///
    /// World art (see WorldArt and the README) replaces any of it: a block with a model is drawn as that model,
    /// turned to fit (wall pieces join their neighbours, doors run along their wall, beds lie against a wall), and
    /// a ground with a texture is drawn textured, spilling over lower-priority neighbours with ragged edges. The
    /// tiles of a building that has its own model are left to BuildingRenderer.
    /// </summary>
    public sealed class ChunkMeshBuilder
    {
        public const float WaterY = -0.14f;
        const float VoidDepth = -1.2f;

        // Face shading for a fixed "sun" so walls read as solid shapes from every camera angle.
        const float ShadeTop = 1f, ShadeSouth = 0.84f, ShadeEast = 0.74f, ShadeWest = 0.68f, ShadeNorth = 0.6f;
        const float BaseDarken = 0.7f;

        const int SkipSouth = 1, SkipNorth = 2, SkipEast = 4, SkipWest = 8, SkipTop = 16;

        // Wall connections, clockwise: a quarter turn takes each to the next.
        const int JoinNorth = 1, JoinEast = 2, JoinSouth = 4, JoinWest = 8;

        readonly GeometryBuffer _own = new GeometryBuffer();
        readonly List<byte> _overlays = new List<byte>(8);
        GeometryBuffer _g;
        ClientWorld _world;
        TileMap _map;
        BuildingModels _buildings;

        public ChunkMeshBuilder()
        {
            _g = _own;
        }

        /// <summary>The geometry of the last chunk built (one or more mesh parts).</summary>
        public GeometryBuffer Geometry { get { return _own; } }
        public int LastVertexCount { get { return _own.VertexCount; } }

        public void Build(ClientWorld world, BuildingModels buildings, int cx, int cz)
        {
            _world = world;
            _map = world.Map;
            _buildings = buildings;
            _g = _own;
            _g.Clear();
            _g.Textured = WorldArt.Enabled;
            _g.Unshaded = false;
            int x0 = cx * TileMap.ChunkSize, z0 = cz * TileMap.ChunkSize;
            int x1 = Mathf.Min(x0 + TileMap.ChunkSize, _map.Width), z1 = Mathf.Min(z0 + TileMap.ChunkSize, _map.Height);
            for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                    Tile(x, z);
        }

        /// <summary>
        /// Editor template export: the placeholder block on one tile (no ground) into g, which should be set to
        /// Unshaded so colours come out flat.
        /// </summary>
        public void BuildBlockForExport(ClientWorld world, int x, int z, GeometryBuffer g)
        {
            _world = world;
            _map = world.Map;
            _buildings = null;
            _g = g;
            try
            {
                _g.PenPlaceholder();
                Block(x, z, _map.GroundAt(x, z), _map.BlockAt(x, z), _map.DataAt(x, z));
            }
            finally
            {
                _g = _own;
            }
        }

        // ------------------------------------------------------------------ tile classification

        public static bool IsFullBlock(byte b)
        {
            switch (b)
            {
                case BlockType.StoneWall:
                case BlockType.BaseWall:
                case BlockType.BuildingWall:
                case BlockType.BuildingDoor:
                case BlockType.InteriorWall:
                case BlockType.CrackedWall:
                case BlockType.MetalWall:
                case BlockType.LumberWall:
                case BlockType.Hedge:
                    return true;
                default:
                    return false;
            }
        }

        public static float BlockHeight(byte b)
        {
            switch (b)
            {
                case BlockType.BaseWall: return 1.15f;
                case BlockType.BuildingWall:
                case BlockType.BuildingDoor: return 1.1f;
                case BlockType.LumberWall:
                case BlockType.Door: return 0.95f;
                case BlockType.Hedge: return 0.6f;
                case BlockType.None: return 0f;
                default: return 1f;
            }
        }

        /// <summary>Walls that use connecting pieces (post, end, straight, corner, tee, cross) when those models exist.</summary>
        static bool Pieced(byte b)
        {
            switch (b)
            {
                case BlockType.StoneWall:
                case BlockType.LumberWall:
                case BlockType.BaseWall:
                case BlockType.BuildingWall:
                case BlockType.InteriorWall:
                case BlockType.CrackedWall:
                case BlockType.MetalWall:
                case BlockType.Hedge:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Blocks whose model must face a particular way (it is never turned at random).</summary>
        static bool Oriented(byte b)
        {
            return b == BlockType.Door || b == BlockType.Bed || b == BlockType.BuildingDoor;
        }

        /// <summary>Natural props: their models get a random quarter turn unless told otherwise.</summary>
        static bool NaturalProp(byte b)
        {
            return b == BlockType.Tree || b == BlockType.Boulder || b == BlockType.Stump || b == BlockType.Crate || b == BlockType.Rubble;
        }

        bool FullAt(int x, int z)
        {
            if (!_map.InBounds(x, z)) return false;
            return IsFullBlock(_map.BlockAt(x, z));
        }

        /// <summary>Height of a neighbouring box wall that hides a face (models never hide placeholder faces).</summary>
        float FullHeightAt(int x, int z)
        {
            if (!_map.InBounds(x, z)) return 0f;
            byte b = _map.BlockAt(x, z);
            if (!IsFullBlock(b)) return 0f;
            if (_g.Textured && (WorldArt.BlockHasArt(b) || ModeledBuilding(x, z, b) != null)) return 0f;
            return BlockHeight(b);
        }

        /// <summary>The model placement of the building whose tile this is, or null.</summary>
        WorldArt.BuildingPlacement ModeledBuilding(int x, int z, byte b)
        {
            if (_buildings == null || (b != BlockType.BuildingWall && b != BlockType.BuildingDoor)) return null;
            BuildingInfo bi = _world.BuildingAtFootprint(x, z);
            return bi != null && !bi.Destroyed ? _buildings.For(bi) : null;
        }

        bool IsVoidAt(int x, int z)
        {
            return !_map.InBounds(x, z) || (_map.GroundAt(x, z) == GroundType.Void && _map.BlockAt(x, z) == BlockType.None);
        }

        bool IsWaterAt(int x, int z)
        {
            return _map.InBounds(x, z) && _map.GroundAt(x, z) == GroundType.Water && _map.BlockAt(x, z) == BlockType.None;
        }

        // ------------------------------------------------------------------ tiles

        void Tile(int x, int z)
        {
            byte g = _map.GroundAt(x, z);
            byte b = _map.BlockAt(x, z);
            byte d = _map.DataAt(x, z);
            if (g == GroundType.Void && b == BlockType.None) return;
            _g.Reserve(512);

            if (_g.Textured && ModeledBuilding(x, z, b) != null)
            {
                // The building's own model (BuildingRenderer) stands here; only the ground under it is drawn.
                Ground(x, z, g, b);
                return;
            }
            bool modeled = _g.Textured && b != BlockType.None && Model(x, z, g, b, d);
            if (!IsFullBlock(b) || modeled) Ground(x, z, g, b);
            if (modeled) return;
            _g.PenPlaceholder();
            Block(x, z, g, b, d);
        }

        /// <summary>The placeholder geometry for a tile's block.</summary>
        void Block(int x, int z, byte g, byte b, byte d)
        {
            switch (b)
            {
                case BlockType.None: break;
                case BlockType.StoneWall:
                    Wall(x, z, b, Vary(new Color(0.45f, 0.44f, 0.46f), x, z, 0.06f), new Color(0.55f, 0.54f, 0.56f));
                    break;
                case BlockType.BaseWall:
                {
                    Color f = TilePalette.Faction(d & 7);
                    Color side = TilePalette.Mix(Vary(new Color(0.37f, 0.36f, 0.37f), x, z, 0.05f), f, 0.25f);
                    Color top = TilePalette.Mix(new Color(0.47f, 0.46f, 0.47f), f, 0.35f);
                    Wall(x, z, b, side, top);
                    if (((x + z) & 1) == 0)
                    {
                        // Battlements.
                        float h = BlockHeight(b);
                        Box(x + 0.3f, z + 0.3f, x + 0.7f, z + 0.7f, h, h + 0.22f, side, top, 255, 0, false);
                    }
                    break;
                }
                case BlockType.BuildingWall:
                {
                    BuildingInfo bi = _world.BuildingAtFootprint(x, z);
                    int fac = bi != null ? bi.Faction : (d & 7);
                    Color side = TilePalette.Mix(Vary(new Color(0.6f, 0.53f, 0.42f), x, z, 0.04f), TilePalette.Faction(fac), 0.18f);
                    Wall(x, z, b, side, TilePalette.Scale(side, 0.8f));
                    break;
                }
                case BlockType.BuildingDoor:
                {
                    BuildingInfo bi = _world.BuildingAtFootprint(x, z);
                    int fac = bi != null ? bi.Faction : (d & 7);
                    Color side = TilePalette.Mix(new Color(0.6f, 0.53f, 0.42f), TilePalette.Faction(fac), 0.18f);
                    Wall(x, z, b, side, TilePalette.Scale(side, 0.8f));
                    if (bi != null) DoorPanel(x, z, bi.OutX - bi.DoorX, bi.OutZ - bi.DoorZ, BlockHeight(b));
                    break;
                }
                case BlockType.InteriorWall:
                    Wall(x, z, b, Vary(new Color(0.42f, 0.32f, 0.22f), x, z, 0.04f), new Color(0.24f, 0.18f, 0.13f));
                    break;
                case BlockType.CrackedWall:
                {
                    Color side = Vary(new Color(0.44f, 0.4f, 0.36f), x, z, 0.08f);
                    Wall(x, z, b, side, new Color(0.5f, 0.46f, 0.42f));
                    Cracks(x, z);
                    break;
                }
                case BlockType.MetalWall:
                    Wall(x, z, b, Vary(new Color(0.46f, 0.51f, 0.57f), x, z, 0.03f), new Color(0.62f, 0.67f, 0.73f));
                    break;
                case BlockType.LumberWall:
                {
                    Color side = Vary(new Color(0.58f, 0.43f, 0.27f), x, z, 0.06f);
                    Color top = new Color(0.66f, 0.5f, 0.32f);
                    if (TileMap.IsPlayerPlaced(d)) top = TilePalette.Mix(top, TilePalette.Faction(TileMap.OwnerFaction(d)), 0.35f);
                    Wall(x, z, b, side, top);
                    break;
                }
                case BlockType.Door: PlacedDoor(x, z, d); break;
                case BlockType.Bed: Bed(x, z, d); break;
                case BlockType.Hedge:
                    Wall(x, z, b, Vary(new Color(0.2f, 0.35f, 0.17f), x, z, 0.06f), new Color(0.25f, 0.43f, 0.2f));
                    break;
                case BlockType.Tree: Tree(x, z, g); break;
                case BlockType.Stump:
                    Box(x + 0.32f, z + 0.32f, x + 0.68f, z + 0.68f, 0f, 0.22f, new Color(0.36f, 0.25f, 0.15f), new Color(0.62f, 0.5f, 0.34f), 255, 0, true);
                    break;
                case BlockType.Boulder:
                {
                    Color c = Vary(new Color(0.48f, 0.47f, 0.46f), x, z, 0.06f);
                    float o = _g.Unshaded ? 0f : (MathUtil.Hash01(31u, x, z) - 0.5f) * 0.1f;
                    Box(x + 0.11f + o, z + 0.12f, x + 0.89f + o, z + 0.88f, 0f, 0.45f, c, TilePalette.Scale(c, 1.12f), 255, 0, true);
                    Box(x + 0.27f + o, z + 0.3f, x + 0.73f + o, z + 0.72f, 0.45f, 0.62f, c, TilePalette.Scale(c, 1.15f), 255, 0, false);
                    break;
                }
                case BlockType.Torch: Torch(x, z, d); break;
                case BlockType.Lamppost: Lamppost(x, z, d); break;
                case BlockType.Crate:
                    Box(x + 0.11f, z + 0.11f, x + 0.89f, z + 0.89f, 0f, 0.72f, new Color(0.55f, 0.4f, 0.22f), new Color(0.63f, 0.47f, 0.27f), 255, 0, true);
                    break;
                case BlockType.Table:
                    Box(x + 0.43f, z + 0.43f, x + 0.57f, z + 0.57f, 0f, 0.48f, new Color(0.35f, 0.25f, 0.15f), new Color(0.35f, 0.25f, 0.15f), 255, SkipTop, true);
                    Box(x + 0.04f, z + 0.04f, x + 0.96f, z + 0.96f, 0.48f, 0.56f, new Color(0.5f, 0.35f, 0.2f), new Color(0.56f, 0.4f, 0.24f), 255, 0, false);
                    break;
                case BlockType.SawBench:
                    Box(x + 0.05f, z + 0.25f, x + 0.95f, z + 0.75f, 0f, 0.42f, new Color(0.45f, 0.33f, 0.2f), new Color(0.52f, 0.38f, 0.23f), 255, 0, true);
                    Box(x + 0.25f, z + 0.48f, x + 0.75f, z + 0.52f, 0.3f, 0.78f, new Color(0.7f, 0.72f, 0.75f), new Color(0.8f, 0.82f, 0.85f), 255, 0, false);
                    break;
                case BlockType.Pillar:
                {
                    Color c = new Color(0.56f, 0.54f, 0.5f);
                    Box(x + 0.14f, z + 0.14f, x + 0.86f, z + 0.86f, 0f, 0.12f, c, c, 255, 0, true);
                    Box(x + 0.22f, z + 0.22f, x + 0.78f, z + 0.78f, 0.12f, 1.5f, c, c, 255, SkipTop, false);
                    Box(x + 0.14f, z + 0.14f, x + 0.86f, z + 0.86f, 1.5f, 1.62f, c, TilePalette.Scale(c, 1.1f), 255, 0, false);
                    break;
                }
                case BlockType.Rubble: Rubble(x, z, d); break;
                case BlockType.InteriorExit:
                {
                    // A glowing doormat marks the way out.
                    Color32 mat = C(new Color(0.95f, 0.82f, 0.45f), 1f, 90);
                    float y = 0.015f;
                    Quad(new Vector3(x + 0.1f, y, z + 0.08f), new Vector3(x + 0.1f, y, z + 0.92f), new Vector3(x + 0.9f, y, z + 0.92f), new Vector3(x + 0.9f, y, z + 0.08f), mat, mat, mat, mat);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ models

        /// <summary>Draws the tile's block as a world model if one exists; false leaves it to the placeholder.</summary>
        bool Model(int x, int z, byte ground, byte b, byte d)
        {
            if (!WorldArt.BlockHasArt(b)) return false;
            int faction = BlockFaction(x, z, b, d);
            int piece = WorldArt.PieceNone, pieceTurns = 0;
            if (Pieced(b)) piece = PieceFor(JoinMask(x, z), out pieceTurns);
            bool usedPiece;
            List<WorldArt.Model> variants = WorldArt.BlockModels(b, piece, faction, ground, out usedPiece);
            if (variants == null) return false;
            WorldArt.Model m = WorldArt.Pick(variants, x, z);
            int turns = 0;
            if (usedPiece) turns = pieceTurns;
            else if (Oriented(b)) turns = OrientTurns(x, z, b);
            else if (m.Turn == WorldModel.TurnMode.Random || (m.Turn == WorldModel.TurnMode.Auto && NaturalProp(b)))
                turns = (int)(MathUtil.Hash01(53u, x, z) * 4f) & 3;
            Color tint = faction > 0 ? TilePalette.Faction(faction) : Color.white;
            WorldArt.Emit(_g, m, new Vector3(x + 0.5f, 0f, z + 0.5f), turns, false, false, tint, 1f);
            return true;
        }

        /// <summary>The faction a block belongs to (its colour shows in its model's mask), or 0.</summary>
        int BlockFaction(int x, int z, byte b, byte d)
        {
            switch (b)
            {
                case BlockType.BaseWall:
                case BlockType.Lamppost:
                case BlockType.Bed:
                    return d & 7;
                case BlockType.BuildingWall:
                case BlockType.BuildingDoor:
                {
                    BuildingInfo bi = _world.BuildingAtFootprint(x, z);
                    return bi != null ? bi.Faction : (d & 7);
                }
                case BlockType.LumberWall:
                case BlockType.Door:
                case BlockType.Torch:
                    return TileMap.IsPlayerPlaced(d) ? TileMap.OwnerFaction(d) : 0;
                default:
                    return 0;
            }
        }

        /// <summary>Which sides a wall joins: walls, building walls and placed doors next to it.</summary>
        int JoinMask(int x, int z)
        {
            int m = 0;
            if (Joins(x, z + 1)) m |= JoinNorth;
            if (Joins(x + 1, z)) m |= JoinEast;
            if (Joins(x, z - 1)) m |= JoinSouth;
            if (Joins(x - 1, z)) m |= JoinWest;
            return m;
        }

        bool Joins(int x, int z)
        {
            if (!_map.InBounds(x, z)) return false;
            byte b = _map.BlockAt(x, z);
            return IsFullBlock(b) || b == BlockType.Door;
        }

        // Each piece as made: the end joins north, the straight runs north-south, the corner joins north and east,
        // the tee joins north, east and south.
        static readonly int[] PieceMade = { 0, 0, JoinNorth, JoinNorth | JoinSouth, JoinNorth | JoinEast, JoinNorth | JoinEast | JoinSouth, 15 };

        /// <summary>The piece for a set of joined sides, and the quarter turns that line it up.</summary>
        static int PieceFor(int mask, out int turns)
        {
            int bits = 0;
            for (int m = mask; m != 0; m >>= 1) bits += m & 1;
            int piece;
            switch (bits)
            {
                case 0: piece = WorldArt.PiecePost; break;
                case 1: piece = WorldArt.PieceEnd; break;
                case 2: piece = mask == (JoinNorth | JoinSouth) || mask == (JoinEast | JoinWest) ? WorldArt.PieceStraight : WorldArt.PieceCorner; break;
                case 3: piece = WorldArt.PieceTee; break;
                default: piece = WorldArt.PieceCross; break;
            }
            turns = 0;
            int made = PieceMade[piece];
            for (int k = 0; k < 4; k++)
            {
                if (made == mask)
                {
                    turns = k;
                    break;
                }
                made = ((made << 1) | (made >> 3)) & 15;
            }
            return piece;
        }

        /// <summary>Quarter turns for blocks that face a way: as made, doors run east-west, beds lie head to the north and building doors face south.</summary>
        int OrientTurns(int x, int z, byte b)
        {
            switch (b)
            {
                case BlockType.Door:
                {
                    int alongX = (WallLike(x - 1, z) ? 1 : 0) + (WallLike(x + 1, z) ? 1 : 0);
                    int alongZ = (WallLike(x, z - 1) ? 1 : 0) + (WallLike(x, z + 1) ? 1 : 0);
                    return alongX >= alongZ ? 0 : 1;
                }
                case BlockType.Bed:
                {
                    // Head against the first wall found west, east, south, north (as the placeholder bed).
                    if (FullAt(x - 1, z)) return 3;
                    if (FullAt(x + 1, z)) return 1;
                    if (FullAt(x, z - 1)) return 2;
                    if (FullAt(x, z + 1)) return 0;
                    return 2;
                }
                case BlockType.BuildingDoor:
                {
                    BuildingInfo bi = _world.BuildingAtFootprint(x, z);
                    if (bi == null) return 0;
                    int dx = bi.OutX - bi.DoorX, dz = bi.OutZ - bi.DoorZ;
                    if (dx < 0) return 1;
                    if (dz > 0) return 2;
                    if (dx > 0) return 3;
                    return 0;
                }
                default:
                    return 0;
            }
        }

        // ------------------------------------------------------------------ ground

        void Ground(int x, int z, byte g, byte b)
        {
            bool water = g == GroundType.Water && b == BlockType.None;
            float y = water ? WaterY : 0f;
            float a00 = Corner(x, z), a01 = Corner(x, z + 1), a11 = Corner(x + 1, z + 1), a10 = Corner(x + 1, z);
            float under = b == BlockType.Tree ? 0.78f : 1f; // canopy shade
            bool textured = _g.Textured && WorldArt.GroundTextured(g);
            Color col = Color.white;
            if (textured)
            {
                Vector4 rect = WorldArt.GroundRect(g);
                float inv = 1f / WorldArt.GroundTiles(g);
                Vector4 solid = new Vector4(1f, 1f, 1f, 1f);
                int i = _g.Vertex(new Vector3(x, y, z), C(Color.white, a00 * under, 255), new Vector2(x * inv, z * inv), rect, solid);
                _g.Vertex(new Vector3(x, y, z + 1), C(Color.white, a01 * under, 255), new Vector2(x * inv, (z + 1) * inv), rect, solid);
                _g.Vertex(new Vector3(x + 1, y, z + 1), C(Color.white, a11 * under, 255), new Vector2((x + 1) * inv, (z + 1) * inv), rect, solid);
                _g.Vertex(new Vector3(x + 1, y, z), C(Color.white, a10 * under, 255), new Vector2((x + 1) * inv, z * inv), rect, solid);
                _g.Triangle(i, i + 1, i + 2);
                _g.Triangle(i, i + 2, i + 3);
            }
            else
            {
                col = TilePalette.GroundAt(g, x, z);
                if (b == BlockType.Tree) col = TilePalette.Scale(col, 0.78f);
                _g.PenPlaceholder();
                Color32 c00 = C(col, a00, 255);
                Color32 c01 = C(col, a01, 255);
                Color32 c11 = C(col, a11, 255);
                Color32 c10 = C(col, a10, 255);
                Quad(new Vector3(x, y, z), new Vector3(x, y, z + 1), new Vector3(x + 1, y, z + 1), new Vector3(x + 1, y, z), c00, c01, c11, c10);
            }

            if (water) return;
            if (_g.Textured && g != GroundType.Void) Overlays(x, z, g, y, a00, a01, a11, a10, under);
            // Banks down to neighbouring water, and cliffs at the edge of the world.
            Side(x, z, 0, -1, g, col, textured);
            Side(x, z, 0, 1, g, col, textured);
            Side(x, z, 1, 0, g, col, textured);
            Side(x, z, -1, 0, g, col, textured);
        }

        /// <summary>
        /// Higher-priority textured grounds around this tile spill onto it: one overlay per such ground, opaque at
        /// the corners it touches and fading (with a ragged, noise-cut edge in the shader) towards the others.
        /// </summary>
        void Overlays(int x, int z, byte g, float y, float a00, float a01, float a11, float a10, float under)
        {
            int own = WorldArt.GroundPriority(g);
            _overlays.Clear();
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = x + dx, nz = z + dz;
                    if (!_map.InBounds(nx, nz) || IsFullBlock(_map.BlockAt(nx, nz))) continue;
                    byte n = _map.GroundAt(nx, nz);
                    if (n == g || !WorldArt.GroundSpills(n) || WorldArt.GroundPriority(n) <= own || _overlays.Contains(n)) continue;
                    // Lowest priority first, so the highest ends up on top.
                    int at = _overlays.Count;
                    while (at > 0 && WorldArt.GroundPriority(_overlays[at - 1]) > WorldArt.GroundPriority(n)) at--;
                    _overlays.Insert(at, n);
                }
            }
            for (int k = 0; k < _overlays.Count; k++)
            {
                byte n = _overlays[k];
                float sw = Has(x - 1, z, n) || Has(x - 1, z - 1, n) || Has(x, z - 1, n) ? 1f : 0f;
                float nw = Has(x - 1, z, n) || Has(x - 1, z + 1, n) || Has(x, z + 1, n) ? 1f : 0f;
                float ne = Has(x + 1, z, n) || Has(x + 1, z + 1, n) || Has(x, z + 1, n) ? 1f : 0f;
                float se = Has(x + 1, z, n) || Has(x + 1, z - 1, n) || Has(x, z - 1, n) ? 1f : 0f;
                float mid = (sw + nw + ne + se) * 0.25f;
                float ly = y + 0.003f * (k + 1);
                Vector4 rect = WorldArt.GroundRect(n);
                float inv = 1f / WorldArt.GroundTiles(n);
                float am = (a00 + a01 + a11 + a10) * 0.25f;
                int i0 = _g.Vertex(new Vector3(x, ly, z), C(Color.white, a00 * under, 255), new Vector2(x * inv, z * inv), rect, new Vector4(1f, 1f, 1f, sw));
                int i1 = _g.Vertex(new Vector3(x, ly, z + 1), C(Color.white, a01 * under, 255), new Vector2(x * inv, (z + 1) * inv), rect, new Vector4(1f, 1f, 1f, nw));
                int i2 = _g.Vertex(new Vector3(x + 1, ly, z + 1), C(Color.white, a11 * under, 255), new Vector2((x + 1) * inv, (z + 1) * inv), rect, new Vector4(1f, 1f, 1f, ne));
                int i3 = _g.Vertex(new Vector3(x + 1, ly, z), C(Color.white, a10 * under, 255), new Vector2((x + 1) * inv, z * inv), rect, new Vector4(1f, 1f, 1f, se));
                int ic = _g.Vertex(new Vector3(x + 0.5f, ly, z + 0.5f), C(Color.white, am * under, 255), new Vector2((x + 0.5f) * inv, (z + 0.5f) * inv), rect, new Vector4(1f, 1f, 1f, mid));
                _g.Triangle(i0, i1, ic);
                _g.Triangle(i1, i2, ic);
                _g.Triangle(i2, i3, ic);
                _g.Triangle(i3, i0, ic);
            }
        }

        /// <summary>True when a tile shows ground n (in the world and not under a wall).</summary>
        bool Has(int x, int z, byte n)
        {
            return _map.InBounds(x, z) && _map.GroundAt(x, z) == n && !IsFullBlock(_map.BlockAt(x, z));
        }

        void Side(int x, int z, int dx, int dz, byte g, Color col, bool textured)
        {
            int nx = x + dx, nz = z + dz;
            float bottom, k;
            if (IsWaterAt(nx, nz))
            {
                bottom = WaterY;
                k = 0.62f;
            }
            else if (IsVoidAt(nx, nz))
            {
                bottom = VoidDepth;
                k = 0.32f;
            }
            else
            {
                return;
            }
            if (textured)
            {
                TexturedSide(x, z, dx, dz, bottom, k, WorldArt.GroundRect(g), 1f / WorldArt.GroundTiles(g));
                return;
            }
            Color side = TilePalette.Scale(col, k);
            Color32 top = C(side, 1f, 255), bot = C(side, 0.55f, 255);
            if (dz < 0) FaceSouth(x, x + 1, bottom, 0f, z, bot, top);
            else if (dz > 0) FaceNorth(x, x + 1, bottom, 0f, z + 1, bot, top);
            else if (dx > 0) FaceEast(z, z + 1, bottom, 0f, x + 1, bot, top);
            else FaceWest(z, z + 1, bottom, 0f, x, bot, top);
        }

        /// <summary>A bank or cliff face carrying the ground's texture (u runs along the face, v down it).</summary>
        void TexturedSide(int x, int z, int dx, int dz, float bottom, float k, Vector4 rect, float inv)
        {
            Color32 top = C(Color.white, k, 255), bot = C(Color.white, k * 0.55f, 255);
            Vector4 solid = new Vector4(1f, 1f, 1f, 1f);
            Vector3 a, b, c, d;
            float ua, ub;
            if (dz < 0)
            {
                a = new Vector3(x, bottom, z); b = new Vector3(x, 0f, z); c = new Vector3(x + 1, 0f, z); d = new Vector3(x + 1, bottom, z);
                ua = x; ub = x + 1;
            }
            else if (dz > 0)
            {
                a = new Vector3(x + 1, bottom, z + 1); b = new Vector3(x + 1, 0f, z + 1); c = new Vector3(x, 0f, z + 1); d = new Vector3(x, bottom, z + 1);
                ua = x + 1; ub = x;
            }
            else if (dx > 0)
            {
                a = new Vector3(x + 1, bottom, z); b = new Vector3(x + 1, 0f, z); c = new Vector3(x + 1, 0f, z + 1); d = new Vector3(x + 1, bottom, z + 1);
                ua = z; ub = z + 1;
            }
            else
            {
                a = new Vector3(x, bottom, z + 1); b = new Vector3(x, 0f, z + 1); c = new Vector3(x, 0f, z); d = new Vector3(x, bottom, z);
                ua = z + 1; ub = z;
            }
            int i = _g.Vertex(a, bot, new Vector2(ua * inv, bottom * inv), rect, solid);
            _g.Vertex(b, top, new Vector2(ua * inv, 0f), rect, solid);
            _g.Vertex(c, top, new Vector2(ub * inv, 0f), rect, solid);
            _g.Vertex(d, bot, new Vector2(ub * inv, bottom * inv), rect, solid);
            _g.Triangle(i, i + 1, i + 2);
            _g.Triangle(i, i + 2, i + 3);
        }

        /// <summary>Ambient occlusion for a ground corner: darker the more walls touch it.</summary>
        float Corner(int cx, int cz)
        {
            int n = 0;
            if (FullAt(cx - 1, cz - 1)) n++;
            if (FullAt(cx, cz - 1)) n++;
            if (FullAt(cx - 1, cz)) n++;
            if (FullAt(cx, cz)) n++;
            switch (n)
            {
                case 0: return 1f;
                case 1: return 0.8f;
                case 2: return 0.68f;
                default: return 0.6f;
            }
        }

        // ------------------------------------------------------------------ walls and props

        void Wall(int x, int z, byte b, Color side, Color top)
        {
            float h = BlockHeight(b);
            int skip = 0;
            if (FullHeightAt(x, z - 1) >= h) skip |= SkipSouth;
            if (FullHeightAt(x, z + 1) >= h) skip |= SkipNorth;
            if (FullHeightAt(x + 1, z) >= h) skip |= SkipEast;
            if (FullHeightAt(x - 1, z) >= h) skip |= SkipWest;
            // Exported building templates leave out the wall tops under the roof.
            if (_g.Unshaded && (b == BlockType.BuildingWall || b == BlockType.BuildingDoor)) skip |= SkipTop;
            Box(x, z, x + 1, z + 1, 0f, h, side, top, 255, skip, true);
        }

        void DoorPanel(int x, int z, int nx, int nz, float h)
        {
            Color32 dark = C(new Color(0.22f, 0.14f, 0.09f), 1f, 255);
            Color32 frame = C(new Color(0.34f, 0.23f, 0.14f), 1f, 255);
            const float o = 0.012f;
            float top = Mathf.Min(h - 0.15f, 0.82f);
            if (nz < 0)
            {
                FaceSouth(x + 0.18f, x + 0.82f, 0f, top + 0.06f, z - o, frame, frame);
                FaceSouth(x + 0.25f, x + 0.75f, 0f, top, z - o * 2f, dark, dark);
            }
            else if (nz > 0)
            {
                FaceNorth(x + 0.18f, x + 0.82f, 0f, top + 0.06f, z + 1 + o, frame, frame);
                FaceNorth(x + 0.25f, x + 0.75f, 0f, top, z + 1 + o * 2f, dark, dark);
            }
            else if (nx > 0)
            {
                FaceEast(z + 0.18f, z + 0.82f, 0f, top + 0.06f, x + 1 + o, frame, frame);
                FaceEast(z + 0.25f, z + 0.75f, 0f, top, x + 1 + o * 2f, dark, dark);
            }
            else
            {
                FaceWest(z + 0.18f, z + 0.82f, 0f, top + 0.06f, x - o, frame, frame);
                FaceWest(z + 0.25f, z + 0.75f, 0f, top, x - o * 2f, dark, dark);
            }
        }

        /// <summary>Walls and doors a placed door can sit between.</summary>
        bool WallLike(int x, int z)
        {
            if (!_map.InBounds(x, z)) return false;
            byte b = _map.BlockAt(x, z);
            return IsFullBlock(b) || b == BlockType.Door;
        }

        /// <summary>
        /// A player-placed door: two posts and a lintel framing a plank door, with bands and a lintel top in the
        /// owner's faction colour. It runs along the wall it sits in (walls east and west: it spans x).
        /// </summary>
        void PlacedDoor(int x, int z, byte d)
        {
            int alongX = (WallLike(x - 1, z) ? 1 : 0) + (WallLike(x + 1, z) ? 1 : 0);
            int alongZ = (WallLike(x, z - 1) ? 1 : 0) + (WallLike(x, z + 1) ? 1 : 0);
            bool spanX = alongX >= alongZ;
            Color fac = TilePalette.Faction(TileMap.OwnerFaction(d));
            Color frame = new Color(0.36f, 0.24f, 0.14f);
            Color frameTop = TilePalette.Mix(new Color(0.46f, 0.32f, 0.19f), fac, 0.6f);
            Color plank = Vary(new Color(0.55f, 0.38f, 0.22f), x, z, 0.05f);
            Color band = TilePalette.Mix(new Color(0.4f, 0.28f, 0.16f), fac, 0.7f);
            Color iron = new Color(0.78f, 0.7f, 0.45f);
            const float h = 0.95f, lintel = 0.8f;
            DoorPart(x, z, spanX, 0f, 0.12f, 0.3f, 0.7f, 0f, lintel, frame, frameTop, true);
            DoorPart(x, z, spanX, 0.88f, 1f, 0.3f, 0.7f, 0f, lintel, frame, frameTop, true);
            DoorPart(x, z, spanX, 0f, 1f, 0.3f, 0.7f, lintel, h, frame, frameTop, false);
            DoorPart(x, z, spanX, 0.12f, 0.88f, 0.44f, 0.56f, 0f, lintel, plank, plank, true);
            DoorPart(x, z, spanX, 0.13f, 0.87f, 0.41f, 0.59f, 0.16f, 0.25f, band, band, false);
            DoorPart(x, z, spanX, 0.13f, 0.87f, 0.41f, 0.59f, 0.55f, 0.64f, band, band, false);
            DoorPart(x, z, spanX, 0.72f, 0.79f, 0.38f, 0.62f, 0.38f, 0.46f, iron, iron, false);
        }

        /// <summary>A box in door space: u runs along the door, v across it (0..1 within the tile).</summary>
        void DoorPart(int x, int z, bool spanX, float u0, float u1, float v0, float v1, float y0, float y1, Color side, Color top, bool grounded)
        {
            if (spanX) Box(x + u0, z + v0, x + u1, z + v1, y0, y1, side, top, 255, 0, grounded);
            else Box(x + v0, z + u0, x + v1, z + u1, y0, y1, side, top, 255, 0, grounded);
        }

        /// <summary>
        /// A medic's bed with its headboard against the nearest wall: a wooden frame, a mattress, a pillow and a
        /// blanket in the faction's colour.
        /// </summary>
        void Bed(int x, int z, byte d)
        {
            // 0 = head west, 1 = head east, 2 = head south, 3 = head north.
            int dir = FullAt(x - 1, z) ? 0 : FullAt(x + 1, z) ? 1 : FullAt(x, z - 1) ? 2 : FullAt(x, z + 1) ? 3 : 2;
            Color wood = new Color(0.42f, 0.29f, 0.17f);
            Color sheet = new Color(0.86f, 0.84f, 0.79f);
            Color pillow = new Color(0.96f, 0.95f, 0.92f);
            Color blanket = TilePalette.Mix(new Color(0.85f, 0.83f, 0.78f), TilePalette.Faction(d & 7), 0.65f);
            BedPart(x, z, dir, 0.04f, 0.96f, 0.1f, 0.9f, 0f, 0.22f, wood, wood, true);
            BedPart(x, z, dir, 0f, 0.07f, 0.08f, 0.92f, 0f, 0.62f, wood, TilePalette.Scale(wood, 1.15f), true);
            BedPart(x, z, dir, 0.07f, 0.94f, 0.13f, 0.87f, 0.22f, 0.33f, sheet, sheet, false);
            BedPart(x, z, dir, 0.11f, 0.32f, 0.2f, 0.8f, 0.33f, 0.42f, pillow, pillow, false);
            BedPart(x, z, dir, 0.38f, 0.96f, 0.09f, 0.91f, 0.27f, 0.37f, blanket, TilePalette.Scale(blanket, 1.08f), false);
        }

        /// <summary>A box in bed space: a runs from the head (0) to the foot (1), c across the bed.</summary>
        void BedPart(int x, int z, int dir, float a0, float a1, float c0, float c1, float y0, float y1, Color side, Color top, bool grounded)
        {
            switch (dir)
            {
                case 0: Box(x + a0, z + c0, x + a1, z + c1, y0, y1, side, top, 255, 0, grounded); break;
                case 1: Box(x + 1f - a1, z + c0, x + 1f - a0, z + c1, y0, y1, side, top, 255, 0, grounded); break;
                case 2: Box(x + c0, z + a0, x + c1, z + a1, y0, y1, side, top, 255, 0, grounded); break;
                default: Box(x + c0, z + 1f - a1, x + c1, z + 1f - a0, y0, y1, side, top, 255, 0, grounded); break;
            }
        }

        void Cracks(int x, int z)
        {
            Color32 dark = C(new Color(0.16f, 0.14f, 0.13f), 1f, 255);
            const float o = 0.008f;
            float a = 0.3f + MathUtil.Hash01(7u, x, z) * 0.35f;
            if (!FullAt(x, z - 1)) FaceSouth(x + a, x + a + 0.06f, 0.15f, 0.85f, z - o, dark, dark);
            if (!FullAt(x, z + 1)) FaceNorth(x + a, x + a + 0.06f, 0.2f, 0.8f, z + 1 + o, dark, dark);
            if (!FullAt(x + 1, z)) FaceEast(z + a, z + a + 0.06f, 0.1f, 0.75f, x + 1 + o, dark, dark);
            if (!FullAt(x - 1, z)) FaceWest(z + a, z + a + 0.06f, 0.25f, 0.9f, x - o, dark, dark);
        }

        void Tree(int x, int z, byte ground)
        {
            bool plain = _g.Unshaded;
            float jx = plain ? 0f : (MathUtil.Hash01(41u, x, z) - 0.5f) * 0.12f;
            float jz = plain ? 0f : (MathUtil.Hash01(43u, x, z) - 0.5f) * 0.12f;
            float s = plain ? 1f : 0.9f + MathUtil.Hash01(47u, x, z) * 0.2f;
            float cxp = x + 0.5f + jx, czp = z + 0.5f + jz;
            Color trunk = new Color(0.36f, 0.26f, 0.16f);
            Box(cxp - 0.11f, czp - 0.11f, cxp + 0.11f, czp + 0.11f, 0f, 0.62f, trunk, trunk, 255, SkipTop, true);
            Color leaf = TilePalette.Canopy(ground, x, z);
            if (plain) leaf = TilePalette.Canopy(ground, 0, 0);
            float r1 = 0.46f * s, r2 = 0.3f * s;
            float h1 = 0.55f, h2 = 0.55f + 0.7f * s, h3 = h2 + 0.42f * s;
            Box(cxp - r1, czp - r1, cxp + r1, czp + r1, h1, h2, leaf, TilePalette.Scale(leaf, 1.12f), 255, 0, false);
            Box(cxp - r2, czp - r2, cxp + r2, czp + r2, h2, h3, TilePalette.Scale(leaf, 1.08f), TilePalette.Scale(leaf, 1.22f), 255, 0, false);
        }

        void Torch(int x, int z, byte d)
        {
            Color wood = new Color(0.36f, 0.25f, 0.14f);
            Box(x + 0.45f, z + 0.45f, x + 0.55f, z + 0.55f, 0f, 0.7f, wood, wood, 255, SkipTop, true);
            if (TileMap.IsPlayerPlaced(d))
            {
                Color f = TilePalette.Faction(TileMap.OwnerFaction(d));
                Box(x + 0.43f, z + 0.43f, x + 0.57f, z + 0.57f, 0.56f, 0.62f, f, f, 255, 0, false);
            }
            Color flame = new Color(1f, 0.72f, 0.3f);
            Box(x + 0.41f, z + 0.41f, x + 0.59f, z + 0.59f, 0.7f, 0.9f, flame, new Color(1f, 0.88f, 0.55f), 0, 0, false);
        }

        void Lamppost(int x, int z, byte d)
        {
            Color iron = new Color(0.19f, 0.19f, 0.21f);
            Box(x + 0.32f, z + 0.32f, x + 0.68f, z + 0.68f, 0f, 0.12f, iron, iron, 255, 0, true);
            Box(x + 0.45f, z + 0.45f, x + 0.55f, z + 0.55f, 0.12f, 1.5f, iron, iron, 255, SkipTop, false);
            Color f = TilePalette.Faction(d & 7);
            Box(x + 0.43f, z + 0.43f, x + 0.57f, z + 0.57f, 1.1f, 1.2f, f, f, 255, 0, false);
            Box(x + 0.36f, z + 0.36f, x + 0.64f, z + 0.64f, 1.5f, 1.78f, new Color(1f, 0.84f, 0.55f), new Color(1f, 0.9f, 0.7f), 0, 0, false);
            Box(x + 0.32f, z + 0.32f, x + 0.68f, z + 0.68f, 1.78f, 1.85f, iron, iron, 255, 0, false);
        }

        void Rubble(int x, int z, byte d)
        {
            Color stone = new Color(0.42f, 0.4f, 0.38f);
            if ((d & 7) != 0) stone = TilePalette.Mix(stone, new Color(0.3f, 0.22f, 0.15f), 0.4f);
            for (int i = 0; i < 3; i++)
            {
                uint seed = (uint)(61 + i * 7);
                float px = x + 0.18f + MathUtil.Hash01(seed, x, z) * 0.55f;
                float pz = z + 0.18f + MathUtil.Hash01(seed + 3u, x, z) * 0.55f;
                float r = 0.1f + MathUtil.Hash01(seed + 5u, x, z) * 0.08f;
                float h = 0.08f + MathUtil.Hash01(seed + 9u, x, z) * 0.14f;
                Color c = Vary(stone, x + i, z, 0.1f);
                Box(px - r, pz - r, px + r, pz + r, 0f, h, c, TilePalette.Scale(c, 1.1f), 255, 0, true);
            }
        }

        // ------------------------------------------------------------------ geometry helpers

        Color Vary(Color c, int x, int z, float amount)
        {
            if (_g.Unshaded) return new Color(c.r, c.g, c.b, 1f);
            float v = 1f + (MathUtil.Hash01(97u, x, z) - 0.5f) * 2f * amount;
            return new Color(c.r * v, c.g * v, c.b * v, 1f);
        }

        /// <summary>A colour darkened by k (face shading); exported templates keep the flat colour.</summary>
        Color32 C(Color c, float k, byte alpha)
        {
            if (_g.Unshaded) k = 1f;
            return new Color32(
                (byte)Mathf.Clamp(c.r * k * 255f, 0f, 255f),
                (byte)Mathf.Clamp(c.g * k * 255f, 0f, 255f),
                (byte)Mathf.Clamp(c.b * k * 255f, 0f, 255f),
                alpha);
        }

        /// <summary>
        /// An axis aligned box. Side faces darken towards the ground when 'grounded' (contact shadow).
        /// alpha below 255 makes the whole box emissive.
        /// </summary>
        void Box(float x0, float z0, float x1, float z1, float y0, float y1, Color side, Color top, byte alpha, int skip, bool grounded)
        {
            float bk = grounded ? BaseDarken : 0.88f;
            if ((skip & SkipTop) == 0)
            {
                Color32 t = C(top, ShadeTop, alpha);
                Quad(new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), t, t, t, t);
            }
            if ((skip & SkipSouth) == 0) FaceSouth(x0, x1, y0, y1, z0, C(side, ShadeSouth * bk, alpha), C(side, ShadeSouth, alpha));
            if ((skip & SkipNorth) == 0) FaceNorth(x0, x1, y0, y1, z1, C(side, ShadeNorth * bk, alpha), C(side, ShadeNorth, alpha));
            if ((skip & SkipEast) == 0) FaceEast(z0, z1, y0, y1, x1, C(side, ShadeEast * bk, alpha), C(side, ShadeEast, alpha));
            if ((skip & SkipWest) == 0) FaceWest(z0, z1, y0, y1, x0, C(side, ShadeWest * bk, alpha), C(side, ShadeWest, alpha));
        }

        // Each face is listed clockwise as seen from outside, matching Unity's front-face winding.
        void FaceSouth(float x0, float x1, float y0, float y1, float z, Color32 bottom, Color32 top)
        {
            Quad(new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z), bottom, top, top, bottom);
        }

        void FaceNorth(float x0, float x1, float y0, float y1, float z, Color32 bottom, Color32 top)
        {
            Quad(new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), new Vector3(x0, y0, z), bottom, top, top, bottom);
        }

        void FaceEast(float z0, float z1, float y0, float y1, float x, Color32 bottom, Color32 top)
        {
            Quad(new Vector3(x, y0, z0), new Vector3(x, y1, z0), new Vector3(x, y1, z1), new Vector3(x, y0, z1), bottom, top, top, bottom);
        }

        void FaceWest(float z0, float z1, float y0, float y1, float x, Color32 bottom, Color32 top)
        {
            Quad(new Vector3(x, y0, z1), new Vector3(x, y1, z1), new Vector3(x, y1, z0), new Vector3(x, y0, z0), bottom, top, top, bottom);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
        {
            _g.Quad(a, b, c, d, ca, cb, cc, cd);
        }
    }
}
