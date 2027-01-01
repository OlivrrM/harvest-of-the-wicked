using System.Collections.Generic;
using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    /// <summary>
    /// Turns one 16x16 chunk of the tile grid into mesh geometry (world coordinates).
    ///
    /// Ground: every ground has a texture (art, or one GroundPlaceholders made), drawn flat with corner shading
    /// next to walls and a soft round shadow under props; modelled props also get a tight, dark contact shadow
    /// round their foot, built apart (ContactShadows). Natural grounds spill over lower-priority neighbours
    /// with ragged, speckled edges, so the tiles blend instead of reading as squares; water lies flat and the
    /// land's edge spills over it.
    ///
    /// Generated walls (rock, and ruin walls and hedges with no model) are one bevelled, rough mass per group of
    /// touching tiles (see ChunkMeshBuilder.Walls.cs). Built walls (base, building, interior and lumber walls) are
    /// boxes; props (trees, torches, lampposts...) are made of a few small boxes. Vertex alpha below 1 marks
    /// emissive parts (flames, lamps) that stay bright at night.
    ///
    /// World art (see WorldArt and the README) replaces any block's placeholder; rock is always shaped here, with
    /// stonewall.png on its faces when there is one. A block with a model is drawn as that model, turned to fit
    /// (wall pieces join their neighbours, doors run along their wall, beds lie against a wall; a wild hedge is a
    /// bush). The tiles of a building that has its own model are left to BuildingRenderer.
    /// </summary>
    public sealed partial class ChunkMeshBuilder
    {
        const float VoidDepth = -1.2f;

        // Face shading for a fixed "sun" so walls read as solid shapes from every camera angle.
        const float ShadeTop = 1f, ShadeSouth = 0.84f, ShadeEast = 0.74f, ShadeWest = 0.68f, ShadeNorth = 0.6f;
        const float BaseDarken = 0.7f;

        const int SkipSouth = 1, SkipNorth = 2, SkipEast = 4, SkipWest = 8, SkipTop = 16;

        // Wall connections, clockwise: a quarter turn takes each to the next.
        const int JoinNorth = 1, JoinEast = 2, JoinSouth = 4, JoinWest = 8;

        readonly GeometryBuffer _own = new GeometryBuffer();
        readonly GeometryBuffer _contact = new GeometryBuffer();
        readonly List<byte> _overlays = new List<byte>(8);
        GeometryBuffer _g;
        ClientWorld _world;
        TileMap _map;
        BuildingModels _buildings;
        bool _withContact;

        public ChunkMeshBuilder()
        {
            _g = _own;
        }

        /// <summary>The geometry of the last chunk built (one or more mesh parts).</summary>
        public GeometryBuffer Geometry { get { return _own; } }
        public int LastVertexCount { get { return _own.VertexCount; } }

        /// <summary>
        /// The contact shadows under the last chunk's props (one part, drawn with HotWMaterials.ContactShadow): a quad
        /// round each prop's foot whose uv0 is the point in the foot's frame and uv1 the foot's shape (FootShadow).
        /// </summary>
        public GeometryBuffer ContactShadows { get { return _contact; } }

        public void Build(ClientWorld world, BuildingModels buildings, int cx, int cz)
        {
            _world = world;
            _map = world.Map;
            _buildings = buildings;
            _g = _own;
            _g.Clear();
            _g.Textured = WorldArt.Enabled;
            _g.Unshaded = false;
            _contact.Clear();
            _contact.Textured = true;
            _withContact = true;
            int x0 = cx * TileMap.ChunkSize, z0 = cz * TileMap.ChunkSize;
            int x1 = Mathf.Min(x0 + TileMap.ChunkSize, _map.Width), z1 = Mathf.Min(z0 + TileMap.ChunkSize, _map.Height);
            for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                    Tile(x, z);
            // Generated walls are built around tile corners: each chunk takes the corners at its tiles' south-west,
            // and the last chunks also the corners along the far edges of the map.
            int px1 = x1 == _map.Width ? x1 : x1 - 1, pz1 = z1 == _map.Height ? z1 : z1 - 1;
            _g.PenPlaceholder();
            for (int pz = z0; pz <= pz1; pz++)
                for (int px = x0; px <= px1; px++)
                    WallCorner(px, pz);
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
            _withContact = false;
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
                case BlockType.RuinWall:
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
                case BlockType.RuinWall:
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

        /// <summary>
        /// Props whose models get a random quarter turn unless told otherwise (a wild hedge is a bush; sedge, sacks,
        /// posts and ritual fires are dropped about the village at any angle).
        /// </summary>
        public static bool NaturalProp(byte b)
        {
            return b == BlockType.Tree || b == BlockType.Boulder || b == BlockType.Stump || b == BlockType.Crate || b == BlockType.Rubble ||
                   b == BlockType.Hedge || b == BlockType.Sedge || b == BlockType.BinBag || b == BlockType.Pillar || b == BlockType.Campfire;
        }

        /// <summary>The quarter turns a one-tile block's model is drawn with (the same everywhere it is worked out).</summary>
        public static int PropTurns(WorldArt.Model m, byte b, int x, int z)
        {
            if (m.Turn == WorldModel.TurnMode.Random || (m.Turn == WorldModel.TurnMode.Auto && NaturalProp(b)))
                return (int)(MathUtil.Hash01(53u, x, z) * 4f) & 3;
            return 0;
        }

        /// <summary>True for the blocks whose flames are drawn as sprites on their models (see FireSprites).</summary>
        public static bool Burns(byte b)
        {
            return b == BlockType.Lamppost || b == BlockType.Campfire || b == BlockType.FireDrum;
        }

        /// <summary>
        /// The model a lamppost, campfire or burning drum is drawn with, where it stands (the tile's middle, moved a
        /// little for a drum left askew) and its quarter turns and swing, or null.
        /// </summary>
        public static WorldArt.Model FireModel(TileMap map, int x, int z, out int turns, out Vector3 at, out float yaw)
        {
            turns = 0;
            yaw = 0f;
            at = new Vector3(x + 0.5f, 0f, z + 0.5f);
            byte b = map.BlockAt(x, z);
            if (!Burns(b) || !WorldArt.BlockHasArt(b)) return null;
            bool usedPiece;
            byte d = map.DataAt(x, z);
            List<WorldArt.Model> v = WorldArt.BlockModels(b, WorldArt.PieceNone, d & 7, map.GroundAt(x, z), out usedPiece);
            if (v == null) return null;
            WorldArt.Model m = WorldArt.Pick(v, x, z);
            if (Askew(b))
            {
                turns = Scenery.Turns(d);
                at += AskewOffset(b, x, z, out yaw);
            }
            else turns = PropTurns(m, b, x, z);
            return m;
        }

        /// <summary>
        /// Kerbside and garden props: turned the way the world generator says (tile data, as scenery is), and set
        /// down a little askew and off the tile's middle, as things left about a yard are.
        /// </summary>
        public static bool Askew(byte b)
        {
            switch (b)
            {
                case BlockType.Mailbox:
                case BlockType.WheelieBin:
                case BlockType.Drum:
                case BlockType.FireDrum:
                case BlockType.Chair:
                case BlockType.CurbBag:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// How far an askew prop is off its tile's middle and how far it is swung (radians), the same every time for
        /// a tile. Mailboxes stay nearly square to the street; bags slump any which way.
        /// </summary>
        public static Vector3 AskewOffset(byte b, int x, int z, out float yaw)
        {
            float swing, shift;
            switch (b)
            {
                case BlockType.Mailbox: swing = 0.12f; shift = 0f; break;
                case BlockType.CurbBag: swing = 0.8f; shift = 0.1f; break;
                case BlockType.Chair: swing = 0.6f; shift = 0.06f; break;
                default: swing = 0.45f; shift = 0.05f; break;
            }
            yaw = (MathUtil.Hash01(227u, x, z) * 2f - 1f) * swing;
            return new Vector3((MathUtil.Hash01(229u, x, z) * 2f - 1f) * shift, 0f, (MathUtil.Hash01(233u, x, z) * 2f - 1f) * shift);
        }

        bool FullAt(int x, int z)
        {
            if (!_map.InBounds(x, z)) return false;
            return IsFullBlock(_map.BlockAt(x, z));
        }

        /// <summary>
        /// Height of a neighbouring box wall that hides a face. Models and generated walls never hide placeholder
        /// faces (they do not fill the whole tile).
        /// </summary>
        float FullHeightAt(int x, int z)
        {
            if (!_map.InBounds(x, z)) return 0f;
            byte b = _map.BlockAt(x, z);
            if (!IsFullBlock(b) || WallFamily(x, z) != 0) return 0f;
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

        // ------------------------------------------------------------------ tiles

        bool TimberWall(int x,int z)
        {
            WorldArt.Model post = WorldArt.Attachment("yard_post",0);
            WorldArt.Model rail = WorldArt.Attachment("yard_rail",0);
            WorldArt.Model patch = WorldArt.Attachment("yard_patch",0);
            if (post == null || rail == null || patch == null) return false;
            Vector3 at = new Vector3(x+.5f,0,z+.5f);
            WorldArt.Emit(_g,post,at,0,false,false,Color.white,1f);
            int mask=_map.TimberMask(x,z);
            for (int turn=0;turn<4;turn++)
            {
                Vector3 step = WorldArt.TurnQuarter(Vector3.right,turn);
                int side=step.x<0?1:step.x>0?2:step.z<0?4:8;
                if ((mask&side)!=0)
                {
                    int variation = (x * 37 + z * 71 + turn * 13) % 7;
                    WorldArt.Model section = variation < 3 ? rail : patch;
                    WorldArt.Emit(_g,section,at,turn,false,false,Color.white,1f);
                    FootShadow(section,at,turn,0f,BlockType.LumberWall);
                }
            }
            return true;
        }

        void Tile(int x, int z)
        {
            byte g = _map.GroundAt(x, z);
            byte b = _map.BlockAt(x, z);
            byte d = _map.DataAt(x, z);
            if (g == GroundType.Void && b == BlockType.None) return;
            _g.Reserve(512);
            if (b>=BlockType.PawnBoard || b==BlockType.Pole || b==BlockType.Snapped || b==BlockType.Furnace)
            {
                Ground(x,z,g,BlockType.None);
                if(b==BlockType.Furnace && d==0)return;
                WorldArt.Model part=WorldArt.Attachment("works_"+(b==BlockType.Atm?"atm":b==BlockType.Rejects?"reject"+(d>>2):b==BlockType.Effigy?"effigy":b==BlockType.PawnBoard?"board":b==BlockType.Furnace?(d==2?"scrap":d==3?"tools":"furnace"):b==BlockType.Snapped?"broken":Support.Meter(x,z)?"meter":"mast"),0);
                if(part!=null)
                {
                    Vector3 pos=new Vector3(x+.5f,0,z+.5f);
                    WorldArt.Emit(_g,part,pos,b>=BlockType.PawnBoard?(d&3):0,false,false,Color.white,1);
                    FootShadow(part,pos,b>=BlockType.PawnBoard?(d&3):0,0f,BlockType.LumberWall);
                }
                return;
            }
            if (b==BlockType.Hoard)
            {
                Ground(x,z,g,BlockType.None);
                int pile=d>>4;
                HoardPart(pile==0?"wreck":pile==1?"open":pile==2?"spill":pile==3?"tapes":"fan",
                    new Vector3(x+.5f,0,z+.5f)+WorldArt.TurnQuarter(
                       new Vector3(pile==0?.079f:pile==3?.057f:-.06f,0,pile==0?-.11f:pile==3?-.085f:.04f),d&3),d&3);
                return;
            }
            if (b == BlockType.MillStock)
            {
                Ground(x,z,g,BlockType.None);
                return; // the stock itself belongs to the exterior house mesh
            }
            if (_g.Textured && b == BlockType.Door && TileMap.IsPlayerPlaced(d))
            {
                WorldArt.Model gate = WorldArt.Attachment("yard_gate",0);
                if (gate != null)
                {
                    int turns = OrientTurns(x,z,b);
                    Vector3 at = new Vector3(x+.5f,0,z+.5f);
                    Ground(x,z,g,BlockType.None);
                    WorldArt.Emit(_g,gate,at,turns,false,false,TilePalette.Faction(TileMap.OwnerFaction(d)),1f);
                    FootShadow(gate,at,turns,0f,BlockType.LumberWall);
                    return;
                }
            }
            if (b == BlockType.LumberWall)
            {
                if (!_g.Textured || !TimberWall(x,z))
                {
                    _g.PenPlaceholder();
                    Block(x,z,g,b,d);
                }
                Ground(x,z,g,BlockType.None);
                return;
            }
            if (_g.Textured && x >= _world.MainWidth && HouseTile(x, z, b)) return;

            if (Scenery.IsScenery(b))
            {
                // A piece over several tiles (well, fence panel, barn, shack): its anchor tile draws it whole, the
                // others only their ground.
                Ground(x, z, g, b);
                if (!Scenery.IsPart(d)) SceneryPiece(x, z, g, b, d);
                return;
            }
            if (b == BlockType.SawBench && DeckBench(x, z))
            {
                // The open deck's bench is part of the building's art (BuildingRenderer).
                Ground(x, z, g, BlockType.None);
                return;
            }
            if (_g.Textured && ModeledBuilding(x, z, b) != null)
            {
                // The building's own model (BuildingRenderer) stands here; only the ground under it is drawn.
                Ground(x, z, g, b);
                return;
            }
            int family = WallFamily(x, z);
            if (family != 0)
            {
                // A generated wall: its shape comes from WallCorner. The ground shows around its uneven foot,
                // so it is drawn unless the tile is buried in the wall.
                if (!WallInterior(x, z, family)) Ground(x, z, g, b);
                return;
            }
            bool modeled = _g.Textured && b != BlockType.None && Model(x, z, g, b, d);
            if (!IsFullBlock(b) || modeled) Ground(x, z, g, b);
            if (modeled) return;
            _g.PenPlaceholder();
            Block(x, z, g, b, d);
        }

        /// <summary>True for a saw bench on the open deck of a building drawn as a model.</summary>
        bool DeckBench(int x, int z)
        {
            if (_buildings == null || !_g.Textured) return false;
            BuildingInfo bi = _world.BuildingAtFootprint(x, z);
            return bi != null && !bi.Destroyed && BuildingKind.HasOpenDeck(bi.Kind, bi.Faction) && _buildings.For(bi) != null &&
                   WorldArt.Attachment("sawbench", bi.Faction) != null;
        }

        /// <summary>A scenery piece from its anchor tile: its model, or a plain block over its footprint.</summary>
        void SceneryPiece(int x, int z, byte g, byte b, byte d)
        {
            int turns = Scenery.Turns(d);
            float ox, oz;
            Scenery.ModelOffset(b, turns, out ox, out oz);
            if(b==BlockType.ChainLink || b==BlockType.ChainLinkEnd)
            {
                BuildingInfo shop=HousePlan.PawnHouse(_world.Buildings);
                if(HousePlan.ShopFence(shop,x,z,turns))
                {
                    WorldArt.Model rail=WorldArt.Attachment(b==BlockType.ChainLink?"works_rail2":"works_rail1",0);
                    if(rail!=null)
                    {
                        WorldArt.Emit(_g,rail,new Vector3(x+.5f+ox,0,z+.5f+oz),turns,false,false,Color.white,1);
                        return;
                    }
                }
            }
            if (_g.Textured && WorldArt.BlockHasArt(b))
            {
                bool usedPiece;
                List<WorldArt.Model> v = WorldArt.BlockModels(b, WorldArt.PieceNone, d & 7, g, out usedPiece);
                if (v != null)
                {
                    WorldArt.Model m = WorldArt.PickScenery(v, b, d, x, z);
                    Color tint = (d & 7) > 0 ? TilePalette.Faction(d & 7) : Color.white;
                    Vector3 at = new Vector3(x + 0.5f + ox, 0f, z + 0.5f + oz);
                    WorldArt.Emit(_g, m, at, turns, false, false, tint, 1f);
                    FootShadow(m, at, turns, 0f, b);
                    if (Scenery.OnEdge(b) && (d & Scenery.EndPostBit) != 0)
                    {
                        // The section's free end gets a terminal post (each section brings only its start post).
                        WorldArt.Model post = WorldArt.Attachment(WorldArt.ChainLinkPost, 0);
                        int w0, h0;
                        Scenery.Size(b, out w0, out h0);
                        if (post != null)
                        {
                            Vector3 end = at + WorldArt.TurnQuarter(new Vector3(w0 * 0.5f, 0f, 0f), turns);
                            WorldArt.Emit(_g, post, end, turns, false, false, tint, 1f);
                            FootShadow(post, end, turns, 0f, b);
                        }
                    }
                    return;
                }
            }
            _g.PenPlaceholder();
            int w, h;
            Scenery.Size(b, out w, out h);
            float hx = w * 0.5f, hz = h * 0.5f;
            if ((turns & 1) == 1)
            {
                float t = hx;
                hx = hz;
                hz = t;
            }
            float cx = x + 0.5f + ox, cz = z + 0.5f + oz;
            switch (b)
            {
                case BlockType.Well:
                {
                    Color stone = new Color(0.42f, 0.41f, 0.4f);
                    Box(cx - 1.2f, cz - 1.2f, cx + 1.2f, cz + 1.2f, 0f, 0.7f, stone, TilePalette.Scale(stone, 1.1f), 255, 0, true);
                    Color dark = new Color(0.05f, 0.05f, 0.06f);
                    Box(cx - 0.8f, cz - 0.8f, cx + 0.8f, cz + 0.8f, 0.7f, 0.71f, dark, dark, 255, 0, false);
                    break;
                }
                case BlockType.Fence:
                {
                    Color iron = new Color(0.16f, 0.16f, 0.18f);
                    float tx = (turns & 1) == 0 ? hx : 0.08f, tz = (turns & 1) == 0 ? 0.08f : hz;
                    Box(cx - tx, cz - tz, cx + tx, cz + tz, 0f, 1.3f, iron, iron, 255, 0, true);
                    break;
                }
                case BlockType.ChainLink:
                case BlockType.ChainLinkEnd:
                {
                    // A thin dark rail along the tile edge (the piece's model pivot is on it).
                    Color wire = new Color(0.12f, 0.12f, 0.13f);
                    float tx = (turns & 1) == 0 ? hx : 0.04f, tz = (turns & 1) == 0 ? 0.04f : hz;
                    Box(cx - tx, cz - tz, cx + tx, cz + tz, 0f, 0.72f, wire, wire, 255, 0, true);
                    break;
                }
                case BlockType.Car:
                {
                    Color body = Vary(new Color(0.32f, 0.36f, 0.42f), x, z, 0.06f);
                    float tx = (turns & 1) == 0 ? 0.62f : 1.45f, tz = (turns & 1) == 0 ? 1.45f : 0.62f;
                    Box(cx - tx, cz - tz, cx + tx, cz + tz, 0f, 0.6f, body, TilePalette.Scale(body, 1.1f), 255, 0, true);
                    Box(cx - tx * 0.8f, cz - tz * 0.5f, cx + tx * 0.8f, cz + tz * 0.5f, 0.6f, 1f, body, TilePalette.Scale(body, 1.15f), 255, 0, false);
                    break;
                }
                default:
                {
                    Color wood = Vary(new Color(0.33f, 0.25f, 0.18f), x, z, 0.05f);
                    Box(cx - hx + 0.1f, cz - hz + 0.1f, cx + hx - 0.1f, cz + hz - 0.1f, 0f, 2.2f, wood, new Color(0.3f, 0.27f, 0.2f), 255, 0, true);
                    break;
                }
            }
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
                case BlockType.RuinWall:
                    Wall(x, z, b, Vary(new Color(0.5f, 0.48f, 0.45f), x, z, 0.06f), new Color(0.58f, 0.56f, 0.52f));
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
                    Color side = Vary(new Color(.29f,.25f,.22f), x, z, .04f);
                    Color top = new Color(.32f,.27f,.24f);
                    if (TileMap.IsPlayerPlaced(d)) top = TilePalette.Mix(top, TilePalette.Faction(TileMap.OwnerFaction(d)), 0.35f);
                    TileMap.Shape shape=_map.HitShape(x,z,false);
                    for(int part=0;part<shape.Count;part++)
                    {
                        TileMap.Box board=shape[part];
                        Box(board.Left,board.Bottom,board.Right,board.Top,0,part==0?1.05f:1.03f,side,top,255,0,true);
                    }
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
                case BlockType.Campfire:
                {
                    Color stone = new Color(0.35f, 0.34f, 0.33f);
                    Box(x + 0.1f, z + 0.1f, x + 0.9f, z + 0.9f, 0f, 0.16f, stone, stone, 255, 0, true);
                    Box(x + 0.3f, z + 0.3f, x + 0.7f, z + 0.7f, 0.16f, 0.45f, new Color(1f, 0.55f, 0.22f), new Color(1f, 0.75f, 0.4f), 0, 0, false);
                    break;
                }
                case BlockType.Sedge:
                {
                    Color grass = Vary(new Color(0.42f, 0.45f, 0.33f), x, z, 0.08f);
                    Box(x + 0.25f, z + 0.25f, x + 0.75f, z + 0.75f, 0f, 0.5f, grass, TilePalette.Scale(grass, 1.1f), 255, 0, true);
                    break;
                }
                case BlockType.BinBag:
                {
                    Color bag = new Color(0.1f, 0.1f, 0.11f);
                    Box(x + 0.22f, z + 0.22f, x + 0.78f, z + 0.78f, 0f, 0.55f, bag, TilePalette.Scale(bag, 1.3f), 255, 0, true);
                    break;
                }
                case BlockType.Mailbox:
                {
                    Color post = new Color(0.2f, 0.2f, 0.22f);
                    Box(x + 0.45f, z + 0.45f, x + 0.55f, z + 0.55f, 0f, 0.7f, post, post, 255, 0, true);
                    Box(x + 0.38f, z + 0.32f, x + 0.62f, z + 0.68f, 0.7f, 0.9f, new Color(0.5f, 0.5f, 0.52f), new Color(0.56f, 0.56f, 0.58f), 255, 0, false);
                    break;
                }
                case BlockType.WheelieBin:
                {
                    Color bin = Vary(new Color(0.18f, 0.26f, 0.2f), x, z, 0.04f);
                    Box(x + 0.28f, z + 0.26f, x + 0.72f, z + 0.74f, 0f, 0.68f, bin, TilePalette.Scale(bin, 1.15f), 255, 0, true);
                    break;
                }
                case BlockType.Drum:
                case BlockType.FireDrum:
                {
                    Color steel = Vary(new Color(0.3f, 0.32f, 0.34f), x, z, 0.05f);
                    Box(x + 0.31f, z + 0.31f, x + 0.69f, z + 0.69f, 0f, 0.57f, steel, TilePalette.Scale(steel, 1.1f), 255, 0, true);
                    if (b == BlockType.FireDrum)
                        Box(x + 0.36f, z + 0.36f, x + 0.64f, z + 0.64f, 0.57f, 0.85f, new Color(1f, 0.55f, 0.22f), new Color(1f, 0.75f, 0.4f), 0, 0, false);
                    break;
                }
                case BlockType.Chair:
                {
                    Color grey = new Color(0.5f, 0.5f, 0.52f);
                    Box(x + 0.3f, z + 0.3f, x + 0.7f, z + 0.7f, 0.38f, 0.44f, grey, grey, 255, 0, true);
                    Box(x + 0.3f, z + 0.64f, x + 0.7f, z + 0.7f, 0.44f, 0.77f, grey, grey, 255, 0, false);
                    break;
                }
                case BlockType.CurbBag:
                {
                    Color bag = new Color(0.08f, 0.08f, 0.09f);
                    Box(x + 0.3f, z + 0.3f, x + 0.7f, z + 0.7f, 0f, 0.42f, bag, TilePalette.Scale(bag, 1.4f), 255, 0, true);
                    break;
                }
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
            Color tint = faction > 0 ? TilePalette.Faction(faction) : Color.white;
            if (Askew(b))
            {
                float yaw;
                Vector3 at = new Vector3(x + 0.5f, 0f, z + 0.5f) + AskewOffset(b, x, z, out yaw);
                WorldArt.Emit(_g, m, at, Scenery.Turns(d), false, false, tint, 1f, 1f, Vector3.zero, yaw);
                FootShadow(m, at, Scenery.Turns(d), yaw, b);
                return true;
            }
            if (usedPiece) turns = pieceTurns;
            else if (Oriented(b)) turns = OrientTurns(x, z, b);
            else turns = PropTurns(m, b, x, z);
            WorldArt.Emit(_g, m, new Vector3(x + 0.5f, 0f, z + 0.5f), turns, false, false, tint, 1f);
            // A run of joined pieces (a hedge) would get a rounded shadow per tile, scalloped at every seam: none.
            if (!usedPiece) FootShadow(m, new Vector3(x + 0.5f, 0f, z + 0.5f), turns, 0f, b);
            return true;
        }

        /// <summary>
        /// The faction a block belongs to (its colour shows in its model's mask and picks name_faction models), or 0.
        /// For trees, stumps, boulders and hedges that is the biome they grew in, so tree_1 is West Wood's tree.
        /// </summary>
        int BlockFaction(int x, int z, byte b, byte d)
        {
            if (TileMap.IsNaturalProp(b)) return TileMap.NaturalBiome(b, d);
            switch (b)
            {
                case BlockType.BaseWall:
                case BlockType.Lamppost:
                case BlockType.Bed:
                case BlockType.Pillar:
                case BlockType.Campfire:
                case BlockType.Sedge:
                case BlockType.BinBag:
                case BlockType.Mailbox:
                case BlockType.WheelieBin:
                case BlockType.Drum:
                case BlockType.FireDrum:
                case BlockType.Chair:
                case BlockType.CurbBag:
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

        // The nine points a ground tile with a prop shadow on it is drawn through: clockwise round its edge from
        // the south-west corner (corners and the middles of the sides), then the centre.
        static readonly float[] FanX = { 0f, 0f, 0f, 0.5f, 1f, 1f, 1f, 0.5f, 0.5f };
        static readonly float[] FanZ = { 0f, 0.5f, 1f, 1f, 1f, 0.5f, 0f, 0f, 0.5f };
        readonly float[] _shade = new float[9];
        readonly float[] _shadeKept = new float[9];
        readonly float[] _cover = new float[9];

        void Ground(int x, int z, byte g, byte b)
        {
            const float y = 0f;
            float a00 = Corner(x, z), a01 = Corner(x, z + 1), a11 = Corner(x + 1, z + 1), a10 = Corner(x + 1, z);
            // Under and around props the tile is drawn as a fan of eight triangles, so their shadows can be round.
            bool fan = PropShadows(x, z, a00, a01, a11, a10);
            bool textured = _g.Textured && WorldArt.GroundTextured(g);
            Color col = Color.white;
            if (textured)
            {
                // Drawn as the art is, so the ground looks as it does in the art's previews.
                Vector4 rect = WorldArt.GroundRect(g);
                float inv = 1f / WorldArt.GroundTiles(g);
                Vector4 solid = new Vector4(1f, 1f, 1f, 1f);
                float s00 = 1f, s01 = 1f, s11 = 1f, s10 = 1f;
                if (g == GroundType.Water)
                {
                    // Water reads the current frame of its animation in the shader (a negative width flags it), and
                    // darkens towards its banks, inside the mud's outline.
                    if (WorldArt.WaterAnimated) rect.z = -rect.z;
                    s00 = ShoreCorner(x, z);
                    s01 = ShoreCorner(x, z + 1);
                    s11 = ShoreCorner(x + 1, z + 1);
                    s10 = ShoreCorner(x + 1, z);
                }
                bool shore = s00 < 1f || s01 < 1f || s11 < 1f || s10 < 1f;
                float k00 = a00 * s00, k01 = a01 * s01, k11 = a11 * s11, k10 = a10 * s10;
                if (fan)
                {
                    if (shore)
                    {
                        // The water itself darkens by the bank; the overlays drawn over it after keep _shade as it was.
                        for (int f = 0; f < 9; f++)
                        {
                            _shadeKept[f] = _shade[f];
                            _shade[f] *= Mathf.Lerp(Mathf.Lerp(s00, s10, FanX[f]), Mathf.Lerp(s01, s11, FanX[f]), FanZ[f]);
                        }
                    }
                    Fan(x, z, y, Color.white, true, rect, inv, 0f, null, 1f, 1f, 1f);
                    if (shore) System.Array.Copy(_shadeKept, _shade, 9);
                }
                else
                {
                    int i = _g.Vertex(new Vector3(x, y, z), C(Color.white, k00, 255), new Vector2(x * inv, z * inv), rect, solid);
                    _g.Vertex(new Vector3(x, y, z + 1), C(Color.white, k01, 255), new Vector2(x * inv, (z + 1) * inv), rect, solid);
                    _g.Vertex(new Vector3(x + 1, y, z + 1), C(Color.white, k11, 255), new Vector2((x + 1) * inv, (z + 1) * inv), rect, solid);
                    _g.Vertex(new Vector3(x + 1, y, z), C(Color.white, k10, 255), new Vector2((x + 1) * inv, z * inv), rect, solid);
                    _g.Triangle(i, i + 1, i + 2);
                    _g.Triangle(i, i + 2, i + 3);
                }
            }
            else
            {
                col = TilePalette.GroundAt(g, x, z);
                if (b == BlockType.Tree) col = TilePalette.Scale(col, 0.78f);
                _g.PenPlaceholder();
                if (fan)
                {
                    Fan(x, z, y, col, false, Vector4.zero, 1f, 0f, null, 1f, 1f, 1f);
                }
                else
                {
                    Color32 c00 = C(col, a00, 255);
                    Color32 c01 = C(col, a01, 255);
                    Color32 c11 = C(col, a11, 255);
                    Color32 c10 = C(col, a10, 255);
                    Quad(new Vector3(x, y, z), new Vector3(x, y, z + 1), new Vector3(x + 1, y, z + 1), new Vector3(x + 1, y, z), c00, c01, c11, c10);
                }
            }

            if (_g.Textured && g != GroundType.Void) Overlays(x, z, g, y, a00, a01, a11, a10, fan);
            // Cliffs at the edge of the world.
            Side(x, z, 0, -1, g, col, textured);
            Side(x, z, 0, 1, g, col, textured);
            Side(x, z, 1, 0, g, col, textured);
            Side(x, z, -1, 0, g, col, textured);
        }

        /// <summary>How dark water is at its banks (a tile corner touching land), fading to none a tile out.</summary>
        const float ShoreShade = 0.72f;

        /// <summary>ShoreShade at a corner of a water tile that touches a tile of any other ground, else 1.</summary>
        float ShoreCorner(int cx, int cz)
        {
            for (int dz = -1; dz <= 0; dz++)
            {
                for (int dx = -1; dx <= 0; dx++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (_map.InBounds(nx, nz) && _map.GroundAt(nx, nz) != GroundType.Water) return ShoreShade;
                }
            }
            return 1f;
        }

        /// <summary>
        /// A ground tile (or an overlay on one) as eight triangles round its centre, shaded by _shade at the nine
        /// fan points. cover (null for the tile's own ground) is how much of an overlay shows at each point; soft
        /// and reach are the overlay's fade and how far it spreads (see Overlays).
        /// </summary>
        void Fan(int x, int z, float y, Color col, bool textured, Vector4 rect, float inv, float layer, float[] cover, float soft, float reach, float rim)
        {
            int first = -1;
            for (int i = 0; i < 9; i++)
            {
                float px = x + FanX[i], pz = z + FanZ[i];
                Vector3 p = new Vector3(px, y, pz);
                Color32 c = C(col, _shade[i], 255);
                int v = textured
                    ? _g.Vertex(p, c, new Vector2(px * inv, pz * inv), rect, cover != null ? new Vector4(rim, soft, reach, layer + cover[i]) : new Vector4(1f, 1f, 1f, 1f))
                    : _g.Vertex(p, c);
                if (i == 0) first = v;
            }
            for (int i = 0; i < 8; i++) _g.Triangle(first + i, first + ((i + 1) & 7), first + 8);
        }

        /// <summary>
        /// Higher-priority textured grounds around this tile spill onto it: one overlay per such ground, opaque at
        /// the corners it touches and fading (with a ragged, noise-cut edge in the shader) towards the others.
        /// A tile you cannot walk on never counts as fully covered, so even a one-tile pond still shows, and its
        /// overlays fade over a short way close to the tile edge (soft 0 in extra.g), so a shore looks as far away
        /// as it is; on ground you walk on they fade out wide (soft 1). Gravel and lawn keep close to their own tiles
        /// (extra.b: WorldArt.GroundReach), so a one-tile walk looks one tile wide and a garden's lawn stays inside its
        /// fence, and gravel darkens towards its edge (extra.r: WorldArt.GroundRim). fan: the tile is drawn as a fan
        /// (it has a prop shadow), so its overlays are too, shaded the same way.
        /// </summary>
        void Overlays(int x, int z, byte g, float y, float a00, float a01, float a11, float a10, bool fan)
        {
            if (!WorldArt.GroundTakesSpills(g)) return;
            int own = WorldArt.GroundPriority(g);
            GroundDef gd = TileDefs.Ground(g);
            bool walkable = gd.Walkable && !gd.Liquid;
            float soft = walkable ? 1f : 0f;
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
                // Walkable ground surrounded at every corner vanishes under its neighbour (no stray specks), but
                // ground you cannot walk on keeps some of its middle, so even a one-tile pond still shows.
                float corners = sw + nw + ne + se;
                float mid = corners >= 4f && walkable ? 1f : Mathf.Min(corners * 0.25f, 0.75f);
                // Each overlay lies in the ground's own plane, so tile edges meet exactly; the shader draws layer
                // k + 1 as if a little higher (OverlayLayer), so it wins the depth test over the layers below.
                float layer = OverlayLayer * (k + 1);
                Vector4 rect = WorldArt.GroundRect(n);
                float inv = 1f / WorldArt.GroundTiles(n);
                float reach = WorldArt.GroundReach(n), rim = WorldArt.GroundRim(n);
                if (fan)
                {
                    // Covers along the sides are the same as plain interpolation would give, so a fan changes nothing
                    // but the shading.
                    _cover[0] = sw;
                    _cover[1] = (sw + nw) * 0.5f;
                    _cover[2] = nw;
                    _cover[3] = (nw + ne) * 0.5f;
                    _cover[4] = ne;
                    _cover[5] = (ne + se) * 0.5f;
                    _cover[6] = se;
                    _cover[7] = (se + sw) * 0.5f;
                    _cover[8] = mid;
                    Fan(x, z, y, Color.white, true, rect, inv, layer, _cover, soft, reach, rim);
                    continue;
                }
                float am = (a00 + a01 + a11 + a10) * 0.25f;
                int i0 = _g.Vertex(new Vector3(x, y, z), C(Color.white, a00, 255), new Vector2(x * inv, z * inv), rect, new Vector4(rim, soft, reach, layer + sw));
                int i1 = _g.Vertex(new Vector3(x, y, z + 1), C(Color.white, a01, 255), new Vector2(x * inv, (z + 1) * inv), rect, new Vector4(rim, soft, reach, layer + nw));
                int i2 = _g.Vertex(new Vector3(x + 1, y, z + 1), C(Color.white, a11, 255), new Vector2((x + 1) * inv, (z + 1) * inv), rect, new Vector4(rim, soft, reach, layer + ne));
                int i3 = _g.Vertex(new Vector3(x + 1, y, z), C(Color.white, a10, 255), new Vector2((x + 1) * inv, z * inv), rect, new Vector4(rim, soft, reach, layer + se));
                int ic = _g.Vertex(new Vector3(x + 0.5f, y, z + 0.5f), C(Color.white, am, 255), new Vector2((x + 0.5f) * inv, (z + 0.5f) * inv), rect, new Vector4(rim, soft, reach, layer + mid));
                _g.Triangle(i0, i1, ic);
                _g.Triangle(i1, i2, ic);
                _g.Triangle(i2, i3, ic);
                _g.Triangle(i3, i0, ic);
            }
        }

        /// <summary>
        /// Added to an overlay vertex's cover (its extra.a) once per layer: the WorldArt shader reads the layer back
        /// as floor(extra.a / 4). Everything else stores 0 to 2 there, so it stays on layer 0.
        /// </summary>
        const float OverlayLayer = 4f;

        /// <summary>True when a tile shows ground n (in the world and not under a wall).</summary>
        bool Has(int x, int z, byte n)
        {
            return _map.InBounds(x, z) && _map.GroundAt(x, z) == n && !IsFullBlock(_map.BlockAt(x, z));
        }

        void Side(int x, int z, int dx, int dz, byte g, Color col, bool textured)
        {
            int nx = x + dx, nz = z + dz;
            if (!IsVoidAt(nx, nz)) return;
            float bottom = VoidDepth, k = 0.32f;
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

        /// <summary>A cliff face at the edge of the world, carrying the ground's texture (u runs along the face, v down it).</summary>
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
            if (Occludes(cx - 1, cz - 1)) n++;
            if (Occludes(cx, cz - 1)) n++;
            if (Occludes(cx - 1, cz)) n++;
            if (Occludes(cx, cz)) n++;
            switch (n)
            {
                case 0: return 1f;
                case 1: return 0.8f;
                case 2: return 0.68f;
                default: return 0.6f;
            }
        }

        /// <summary>Walls darken the ground corners they touch; hedges (bushes) cast a round prop shadow instead.</summary>
        bool Occludes(int x, int z)
        {
            if (!_map.InBounds(x, z)) return false;
            byte b = _map.BlockAt(x, z);
            return IsFullBlock(b) && b != BlockType.Hedge;
        }

        /// <summary>The farthest any prop's shadow reaches from the middle of its tile.</summary>
        const float MaxShadowRadius = 1.5f;

        /// <summary>How many tiles away a prop can be and still shade a tile (its shadow reaching past its own tile's edge).</summary>
        const int ShadowReach = 2;

        /// <summary>The darkest prop shadows get where several overlap (deep in a wood), as a share of the light.</summary>
        const float ShadowFloor = 0.5f;

        /// <summary>
        /// How much a prop darkens the ground right under its middle (0: no shadow), and how far (in tiles) its
        /// shadow reaches. Soft and round, like ambient occlusion: darkest under the prop, fading to nothing at the
        /// radius. Trees' reach past their canopies, which hide the ground right around their trunks.
        /// </summary>
        static float PropShadow(byte b, out float radius)
        {
            switch (b)
            {
                case BlockType.Tree: radius = 1.5f; return 0.38f;
                case BlockType.Boulder: radius = 1f; return 0.36f;
                case BlockType.Hedge: radius = 1f; return 0.34f;
                case BlockType.Pillar: radius = 0.9f; return 0.3f;
                case BlockType.Crate: radius = 0.85f; return 0.28f;
                case BlockType.Table:
                case BlockType.SawBench:
                case BlockType.Bed: radius = 0.85f; return 0.24f;
                case BlockType.Stump: radius = 0.8f; return 0.26f;
                case BlockType.Lamppost: radius = 0.7f; return 0.2f;
                case BlockType.Rubble: radius = 0.7f; return 0.16f;
                case BlockType.Torch: radius = 0.5f; return 0.14f;
                case BlockType.Campfire: radius = 1.1f; return 0.22f;
                case BlockType.BinBag: radius = 0.7f; return 0.22f;
                case BlockType.Sedge: radius = 0.6f; return 0.12f;
                case BlockType.Fence: radius = 0.75f; return 0.16f;
                case BlockType.Well: radius = 1.5f; return 0.2f;
                case BlockType.Barn:
                case BlockType.Shack: radius = 1.3f; return 0.3f;
                case BlockType.Car: radius = 0.85f; return 0.22f;
                case BlockType.WheelieBin:
                case BlockType.Drum:
                case BlockType.FireDrum: radius = 0.6f; return 0.24f;
                case BlockType.Chair: radius = 0.6f; return 0.16f;
                case BlockType.CurbBag: radius = 0.55f; return 0.2f;
                case BlockType.Mailbox: radius = 0.45f; return 0.14f;
                default: radius = 0f; return 0f;
            }
        }

        /// <summary>
        /// Fills _shade with the shade at a tile's nine fan points (its corners' occlusion, blended across, darkened
        /// by the shadows of nearby props). False when no prop is near enough to shade it, so it needs no fan.
        /// </summary>
        bool PropShadows(int x, int z, float a00, float a01, float a11, float a10)
        {
            if (_g.Unshaded) return false;
            bool near = false;
            for (int dz = -ShadowReach; dz <= ShadowReach && !near; dz++)
            {
                for (int dx = -ShadowReach; dx <= ShadowReach; dx++)
                {
                    float r;
                    if (_map.InBounds(x + dx, z + dz) && PropShadow(_map.BlockAt(x + dx, z + dz), out r) > 0f)
                    {
                        near = true;
                        break;
                    }
                }
            }
            if (!near) return false;
            _shade[0] = a00;
            _shade[1] = (a00 + a01) * 0.5f;
            _shade[2] = a01;
            _shade[3] = (a01 + a11) * 0.5f;
            _shade[4] = a11;
            _shade[5] = (a11 + a10) * 0.5f;
            _shade[6] = a10;
            _shade[7] = (a10 + a00) * 0.5f;
            _shade[8] = (a00 + a01 + a11 + a10) * 0.25f;
            for (int i = 0; i < 9; i++) _shade[i] *= PropShade(x + FanX[i], z + FanZ[i]);
            return true;
        }

        /// <summary>How much light reaches the ground at a point past the props around it (1: no shadow).</summary>
        float PropShade(float px, float pz)
        {
            float k = 1f;
            int x0 = Mathf.FloorToInt(px - MaxShadowRadius - 0.5f), x1 = Mathf.FloorToInt(px + MaxShadowRadius - 0.5f);
            int z0 = Mathf.FloorToInt(pz - MaxShadowRadius - 0.5f), z1 = Mathf.FloorToInt(pz + MaxShadowRadius - 0.5f);
            for (int tz = z0; tz <= z1; tz++)
            {
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (!_map.InBounds(tx, tz)) continue;
                    float r;
                    float s = PropShadow(_map.BlockAt(tx, tz), out r);
                    if (s <= 0f) continue;
                    float dx = px - (tx + 0.5f), dz = pz - (tz + 0.5f);
                    float t = (dx * dx + dz * dz) / (r * r);
                    if (t >= 1f) continue;
                    k *= 1f - s * (1f - t);
                }
            }
            return Mathf.Max(k, ShadowFloor);
        }

        // ------------------------------------------------------------------ contact shadows

        /// <summary>How high the contact shadows lie over the ground (they are also drawn pulled towards the camera).</summary>
        const float ContactLift = 0.01f;
        /// <summary>
        /// How round a contact shadow's corners are at most (tiles): small props stand in round shadows, while cars,
        /// barns and other long or big props keep their corners.
        /// </summary>
        const float ContactRound = 0.2f;
        /// <summary>How much wider than its dense base a bush's contact shadow is, on each side (tiles).</summary>
        const float BushGrow = 0.06f;

        /// <summary>
        /// How dark the ground is under a prop's foot (0: no contact shadow) and how far past the foot the darkness
        /// fades out (tiles). Tight and dark, as in the art's street preview but a little lighter, so props stand on
        /// the ground; on top of the soft round shadow round them (PropShadow, above). Chain-link and fences get only
        /// a faint line.
        /// </summary>
        static float ContactShadow(byte b, out float soft)
        {
            soft = 0.22f;
            switch (b)
            {
                case BlockType.LumberWall: soft = .23f; return .46f;
                case BlockType.Car: soft = 0.3f; return 0.65f;
                case BlockType.WheelieBin:
                case BlockType.Drum:
                case BlockType.FireDrum:
                case BlockType.Mailbox:
                case BlockType.CurbBag: return 0.5f;
                case BlockType.Chair: return 0.45f;
                case BlockType.Boulder:
                case BlockType.Stump: return 0.42f;
                case BlockType.Hedge: return 0.38f;
                case BlockType.Tree:
                case BlockType.Lamppost:
                case BlockType.Campfire:
                case BlockType.Torch:
                case BlockType.Pillar:
                case BlockType.Crate:
                case BlockType.Rubble:
                case BlockType.BinBag:
                case BlockType.Table:
                case BlockType.SawBench:
                case BlockType.Well:
                case BlockType.Barn:
                case BlockType.Shack: return 0.34f;
                case BlockType.Sedge: return 0.22f;
                case BlockType.Fence:
                case BlockType.ChainLink:
                case BlockType.ChainLinkEnd: soft = 0.18f; return 0.25f;
                default: soft = 0f; return 0f;
            }
        }

        /// <summary>
        /// The contact shadow of a model placed as WorldArt.Emit places it (origin, quarter turns, then swung by yaw):
        /// a quad on the ground round the model's foot (WorldArt.Model.Foot), turned with it. The ContactShadow shader
        /// darkens it as a box with rounded corners: darkest under the foot, fading out past it.
        /// </summary>
        void FootShadow(WorldArt.Model m, Vector3 origin, int turns, float yaw, byte b)
        {
            if (!_withContact) return;
            float soft;
            float dark = ContactShadow(b, out soft);
            if (dark <= 0f) return;
            // A bush's twigs splay out just above its base; only the dense base shades the ground, a little widened.
            Vector4 foot = b == BlockType.Hedge ? m.Base : m.Foot;
            float hx = foot.z, hz = foot.w;
            if (b == BlockType.Hedge)
            {
                hx += BushGrow;
                hz += BushGrow;
            }
            if (hx <= 0f && hz <= 0f) return;
            float cy = Mathf.Cos(yaw), sy = Mathf.Sin(yaw);
            Vector3 middle = Swing(WorldArt.TurnQuarter(new Vector3(foot.x, 0f, foot.y), turns), cy, sy);
            Vector3 ax = Swing(WorldArt.TurnQuarter(Vector3.right, turns), cy, sy);
            Vector3 az = Swing(WorldArt.TurnQuarter(Vector3.forward, turns), cy, sy);
            Vector3 c = origin + middle + new Vector3(0f, ContactLift, 0f);
            float round = Mathf.Min(Mathf.Min(hx, hz) * 0.7f, ContactRound);
            Vector4 shape = new Vector4(hx - round, hz - round, round, soft);
            float ex = hx + soft, ez = hz + soft;
            Color32 col = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(dark * 255f));
            _contact.Reserve(4);
            int i = _contact.Vertex(c - ax * ex - az * ez, col, new Vector2(-ex, -ez), shape, Vector4.zero);
            _contact.Vertex(c - ax * ex + az * ez, col, new Vector2(-ex, ez), shape, Vector4.zero);
            _contact.Vertex(c + ax * ex + az * ez, col, new Vector2(ex, ez), shape, Vector4.zero);
            _contact.Vertex(c + ax * ex - az * ez, col, new Vector2(ex, -ez), shape, Vector4.zero);
            _contact.Triangle(i, i + 1, i + 2);
            _contact.Triangle(i, i + 2, i + 3);
        }

        /// <summary>Swings a point about the origin, clockwise seen from above (as WorldArt.Emit swings a model).</summary>
        static Vector3 Swing(Vector3 p, float cy, float sy)
        {
            return new Vector3(p.x * cy + p.z * sy, p.y, p.z * cy - p.x * sy);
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
            Color plank = Vary(new Color(.32f,.26f,.22f), x, z, .04f);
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
