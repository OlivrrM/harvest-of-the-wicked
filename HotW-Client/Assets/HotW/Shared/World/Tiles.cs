using System;
using System.Collections.Generic;

namespace HotW.Shared
{
    /// <summary>Floor layer of a tile. Decides walkability; visuals are chosen by the client.</summary>
    public static class GroundType
    {
        public const byte Void = 0;
        public const byte Grass = 1;
        public const byte Dirt = 2;
        public const byte Sand = 3;
        public const byte Snow = 4;
        public const byte Ash = 5;
        public const byte Mud = 6;
        public const byte Blight = 7;
        public const byte Stone = 8;
        public const byte WoodFloor = 9;
        public const byte Water = 10;
        public const byte Road = 11;
        /// <summary>A kept garden lawn (the Wicked's neighbourhood): walks like grass, drawn with its own texture.</summary>
        public const byte Lawn = 12;
        public const int Count = 13;
    }

    /// <summary>Block layer of a tile (walls, trees, props, player placed blocks...).</summary>
    public static class BlockType
    {
        public const byte None = 0;
        public const byte StoneWall = 1;
        public const byte Boulder = 2;
        public const byte Tree = 3;
        public const byte Stump = 4;
        public const byte LumberWall = 5;
        public const byte Door = 6;
        public const byte Torch = 7;
        public const byte BaseWall = 8;
        public const byte BuildingWall = 9;
        public const byte BuildingDoor = 10;
        public const byte InteriorWall = 11;
        public const byte InteriorExit = 12;
        public const byte CrackedWall = 13;
        public const byte MetalWall = 14;
        public const byte Hedge = 15;
        public const byte Lamppost = 16;
        public const byte Crate = 17;
        public const byte Table = 18;
        public const byte SawBench = 19;
        public const byte Pillar = 20;
        public const byte Rubble = 21;
        /// <summary>A medic's bed: revived characters wake up next to one.</summary>
        public const byte Bed = 22;
        /// <summary>
        /// The stone walls of ruins (and the Hollow's ring). Plays exactly like StoneWall; it is a separate block
        /// only so ruins can look like crumbling masonry while StoneWall stays natural rock.
        /// </summary>
        public const byte RuinWall = 23;
        /// <summary>The well in the middle of a village plaza (3 x 3 tiles, see Scenery).</summary>
        public const byte Well = 24;
        /// <summary>A ritual fire: a campfire ring that lights the night.</summary>
        public const byte Campfire = 25;
        /// <summary>A 3-tile iron fence panel (see Scenery); walkers are stopped by a thin rail, bullets pass.</summary>
        public const byte Fence = 26;
        /// <summary>A shuttered barn: closed scenery, not an enterable building (4 x 3 tiles).</summary>
        public const byte Barn = 27;
        /// <summary>A boarded shack: closed scenery (3 x 3 tiles).</summary>
        public const byte Shack = 28;
        /// <summary>Tufts of sedge grass: passable dressing.</summary>
        public const byte Sedge = 29;
        /// <summary>Tied refuse sacks: passable dressing.</summary>
        public const byte BinBag = 30;
        /// <summary>A kerbside mailbox (one of four designs), turned to face the street.</summary>
        public const byte Mailbox = 31;
        /// <summary>A wheelie bin, shut or with its lid ajar.</summary>
        public const byte WheelieBin = 32;
        /// <summary>A steel drum, sealed or open.</summary>
        public const byte Drum = 33;
        /// <summary>A steel drum with a fire burning in it: lights the night.</summary>
        public const byte FireDrum = 34;
        /// <summary>A grey folding chair left out in a yard.</summary>
        public const byte Chair = 35;
        /// <summary>Tied rubbish bags put out by the kerb: passable dressing.</summary>
        public const byte CurbBag = 36;
        /// <summary>A parked car or pickup (1 x 3 tiles, see Scenery): solid scenery.</summary>
        public const byte Car = 37;
        /// <summary>A 2-tile chain-link fence section along a tile edge (see Scenery): stops walkers, not shots.</summary>
        public const byte ChainLink = 38;
        /// <summary>A 1-tile chain-link return along a tile edge (see Scenery).</summary>
        public const byte ChainLinkEnd = 39;
        public const byte MillStock = 40;
        public const byte Hoard = 41;
        public const byte Furnace=42, Pole=43, Snapped=44, PawnBoard=45, Atm=46, Effigy=47, Rejects=48;
        public const int Count = Rejects + 1;
    }

    [Flags]
    public enum BlockFlags
    {
        None = 0,
        /// <summary>Blocks movement.</summary>
        Solid = 1,
        /// <summary>Projectiles collide with (and possibly ricochet off) this block.</summary>
        BlocksProjectiles = 2,
        /// <summary>Counts as a wall when testing whether a player is in a fully enclosed space.</summary>
        Encloses = 4,
        Destructible = 8,
        PlayerPlaced = 16,
        /// <summary>Only damaged by tools (the Lumber Axe).</summary>
        Choppable = 32,
        Light = 64,
        /// <summary>Walking onto it triggers something (building entrances / exits).</summary>
        Trigger = 128,
        /// <summary>Solid for everyone except the faction stored in the tile data.</summary>
        FactionDoor = 256
    }

    public sealed class GroundDef
    {
        public byte Id;
        public string Name;
        public bool Walkable;
        /// <summary>
        /// Water: walkers wade through it (TileMap.Wading) at Speed, drawn half under, and nothing can be built on
        /// it. Its shores are drawn like those of ground no one can walk on (a crisp edge and a band of mud).
        /// </summary>
        public bool Liquid;
        /// <summary>How fast walkers move while wading in it (1 = full speed). Only liquids slow walkers.</summary>
        public float Speed = 1f;
        public bool BlocksProjectiles;
        public bool Encloses;
    }

    public sealed class BlockDef
    {
        public byte Id;
        public string Name;
        public BlockFlags Flags;
        /// <summary>How much of a projectile's ricochet budget a bounce off this block costs (default 1, 0.5 doubles bounces).</summary>
        public float RicochetDecay = 1f;
        public int MaxHp;
        public int ForestryXp;
        public float LightRadius;
        /// <summary>
        /// Half the width of the square this block blocks walkers and shots with, centred in its tile. 0.5 fills
        /// the whole tile (walls); smaller lets players brush past and shoot between props whose model is thin,
        /// like a tree trunk. Walls keep 0.5 so they join up.
        /// </summary>
        public float Half = 0.5f;
        /// <summary>
        /// A hitbox that is not square: half its size along the block's own x and z (before the block is turned,
        /// see Scenery). Zero means use Half. Fences are long and thin.
        /// </summary>
        public float HalfX, HalfZ;
        /// <summary>
        /// How far the hitbox's middle is from the tile's middle along the block's own z (before it is turned).
        /// Chain-link sits on the tile's edge. The box must stay inside the tile.
        /// </summary>
        public float OffsetZ;
        /// <summary>
        /// For a piece two tiles wide (a car): how far each column's hitbox middle is from its tile's middle along
        /// the block's own x, towards the piece's middle line (+x in its own -x column, marked with
        /// Scenery.LeftColumnBit; -x in the other). The box must stay inside the tile.
        /// </summary>
        public float PairOffset;

        public bool Has(BlockFlags f) { return (Flags & f) != 0; }
    }

    public static class TileDefs
    {
        public static readonly GroundDef[] Grounds = new GroundDef[GroundType.Count];
        public static readonly BlockDef[] Blocks = new BlockDef[BlockType.Count];

        /// <summary>Bit set in tile data when a player placed the block. Low 3 bits hold the owner faction.</summary>
        public const byte PlayerPlacedBit = 0x08;

        static TileDefs()
        {
            G(GroundType.Void, "Void", false, true, true);
            G(GroundType.Grass, "Grass", true, false, false);
            G(GroundType.Dirt, "Dirt", true, false, false);
            G(GroundType.Sand, "Sand", true, false, false);
            G(GroundType.Snow, "Snow", true, false, false);
            G(GroundType.Ash, "Ash", true, false, false);
            G(GroundType.Mud, "Mud", true, false, false);
            G(GroundType.Blight, "Blight", true, false, false);
            G(GroundType.Stone, "Stone", true, false, false);
            G(GroundType.WoodFloor, "Wood Floor", true, false, false);
            G(GroundType.Water, "Water", true, false, false);
            Grounds[GroundType.Water].Liquid = true;
            Grounds[GroundType.Water].Speed = Balance.WadeSpeedMultiplier;
            G(GroundType.Road, "Road", true, false, false);
            G(GroundType.Lawn, "Lawn", true, false, false);

            const BlockFlags wall = BlockFlags.Solid | BlockFlags.BlocksProjectiles | BlockFlags.Encloses;

            B(BlockType.None, "None", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.StoneWall, "Stone Wall", wall, 1f, 0, 0f);
            B(BlockType.Boulder, "Boulder", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Tree, "Tree", BlockFlags.Solid | BlockFlags.BlocksProjectiles | BlockFlags.Destructible | BlockFlags.Choppable, 1f, 140, 0f);
            B(BlockType.Stump, "Stump", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.LumberWall, "Lumber Wall", wall | BlockFlags.Destructible | BlockFlags.PlayerPlaced, 1f, 120, 0f);
            B(BlockType.Door, "Door", wall | BlockFlags.Destructible | BlockFlags.PlayerPlaced | BlockFlags.FactionDoor, 1f, 80, 0f);
            B(BlockType.Torch, "Torch", BlockFlags.Destructible | BlockFlags.PlayerPlaced | BlockFlags.Light, 1f, 20, 6f);
            B(BlockType.BaseWall, "Base Wall", wall, 1f, 0, 0f);
            B(BlockType.BuildingWall, "Building", wall | BlockFlags.Destructible, 1f, 0, 0f);
            B(BlockType.BuildingDoor, "Building Door", BlockFlags.BlocksProjectiles | BlockFlags.Destructible | BlockFlags.Trigger, 1f, 0, 0f);
            B(BlockType.InteriorWall, "Interior Wall", wall, 1f, 0, 0f);
            B(BlockType.InteriorExit, "Exit", BlockFlags.Trigger, 1f, 0, 0f);
            // Crumbling walls soak up bounces (decay 2) and can be broken through.
            B(BlockType.CrackedWall, "Cracked Wall", wall | BlockFlags.Destructible, 2f, 150, 0f);
            // Metal walls are springy: a bounce only costs half a ricochet, doubling the bounces.
            B(BlockType.MetalWall, "Metal Wall", wall, 0.5f, 0, 0f);
            // Hedges (drawn as bushes where a bush model exists) are undergrowth: walkers and bullets pass through.
            B(BlockType.Hedge, "Hedge", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.Lamppost, "Lamppost", BlockFlags.Solid | BlockFlags.BlocksProjectiles | BlockFlags.Light, 1f, 0, 7f);
            B(BlockType.Crate, "Crate", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Table, "Table", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.SawBench, "Saw Bench", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.Pillar, "Pillar", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Rubble, "Rubble", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.Bed, "Bed", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.RuinWall, "Ruin Wall", wall, 1f, 0, 0f);
            B(BlockType.Well, "Well", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Campfire, "Ritual Fire", BlockFlags.Solid | BlockFlags.Light, 1f, 0, 4.5f);
            B(BlockType.Fence, "Iron Fence", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.Barn, "Barn", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Shack, "Shack", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Sedge, "Sedge", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.BinBag, "Refuse Sacks", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.Mailbox, "Mailbox", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.WheelieBin, "Wheelie Bin", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Drum, "Steel Drum", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.FireDrum, "Burning Drum", BlockFlags.Solid | BlockFlags.BlocksProjectiles | BlockFlags.Light, 1f, 0, 4.5f);
            B(BlockType.MillStock, "Mill stock", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.Furnace,"The Cinder Maw",BlockFlags.Solid|BlockFlags.BlocksProjectiles|BlockFlags.Light,1f,0,4f);
            B(BlockType.Pole,"Power pole",BlockFlags.Solid,1f,0,0);
            B(BlockType.Snapped,"Broken pole",BlockFlags.None,1f,0,0);
            B(BlockType.Atm,"ATM",BlockFlags.Solid,1f,0,0);
            B(BlockType.Effigy,"Weathered statue",BlockFlags.Solid,1f,0,0);
            B(BlockType.Rejects,"Unsold junk",BlockFlags.Solid,1f,0,0);
            B(BlockType.PawnBoard,"Pawn shop",BlockFlags.Solid,1f,0,0);
            B(BlockType.Hoard, "Salvage", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.Chair, "Folding Chair", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.CurbBag, "Rubbish Bags", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.Car, "Parked Car", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.ChainLink, "Chain-link Fence", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.ChainLinkEnd, "Chain-link Fence", BlockFlags.Solid, 1f, 0, 0f);

            // Hitboxes smaller than the tile, sized to the models (half widths, 0.5 = whole tile). Tree trunks are
            // thin enough (0.3 wide) for a player (0.6 wide) to slip between two trees, side by side or diagonal.
            Block(BlockType.Tree).ForestryXp = 1;
            Hitbox(BlockType.Tree, 0.15f);
            Hitbox(BlockType.Boulder, 0.4f);
            Hitbox(BlockType.Lamppost, 0.15f);
            Hitbox(BlockType.Pillar, 0.35f);
            Hitbox(BlockType.Crate, 0.4f);
            Hitbox(BlockType.Table, 0.45f);
            Hitbox(BlockType.SawBench, 0.45f);
            Hitbox(BlockType.Bed, 0.45f);
            Hitbox(BlockType.Campfire, 0.4f);
            Blocks[BlockType.Fence].HalfX = 0.5f;
            Blocks[BlockType.Fence].HalfZ = 0.08f;
            // The kerbside props' boxes sit inside their models (bins 0.44 x 0.5, drums 0.4 across, chairs 0.42 x
            // 0.55) rather than round them, so any two of them a tile apart leave a gap (at least 0.65) a player
            // fits through, and a player who brushes one is not drawn clear of it.
            Hitbox(BlockType.Mailbox, 0.1f);
            Hitbox(BlockType.WheelieBin, 0.17f);
            Hitbox(BlockType.Drum, 0.15f);
            Hitbox(BlockType.FireDrum, 0.15f);
            Hitbox(BlockType.MillStock, .41f);
            Hitbox(BlockType.Pole,.13f);
            Hitbox(BlockType.PawnBoard,.35f);
            Hitbox(BlockType.Atm,.37f);
            Hitbox(BlockType.Effigy,.28f);
            Hitbox(BlockType.Rejects,.42f);
            Hitbox(BlockType.Hoard, .43f);
            Hitbox(BlockType.Chair, 0.16f);
            // A car stands across two columns of tiles, its middle on the line between them: each column's box
            // covers the half of the body over it (about 1.25 tiles wide in all) and the tile's whole length.
            Blocks[BlockType.Car].HalfX = 0.31f;
            Blocks[BlockType.Car].HalfZ = 0.5f;
            Blocks[BlockType.Car].PairOffset = 0.19f;
            // Chain-link runs along the tile's own south edge: a thin rail just inside the tile, so walkers stop
            // at the wire from either side.
            for (byte b = BlockType.ChainLink; b <= BlockType.ChainLinkEnd; b++)
            {
                Blocks[b].HalfX = 0.5f;
                Blocks[b].HalfZ = 0.06f;
                Blocks[b].OffsetZ = -0.44f;
            }
        }

        static void Hitbox(byte id, float half) { Blocks[id].Half = half; }

        static void G(byte id, string name, bool walkable, bool blocksProjectiles, bool encloses)
        {
            GroundDef d = new GroundDef();
            d.Id = id;
            d.Name = name;
            d.Walkable = walkable;
            d.BlocksProjectiles = blocksProjectiles;
            d.Encloses = encloses;
            Grounds[id] = d;
        }

        static void B(byte id, string name, BlockFlags flags, float decay, int hp, float light)
        {
            BlockDef d = new BlockDef();
            d.Id = id;
            d.Name = name;
            d.Flags = flags;
            d.RicochetDecay = decay;
            d.MaxHp = hp;
            d.LightRadius = light;
            Blocks[id] = d;
        }

        public static BlockDef Block(byte id)
        {
            return id < Blocks.Length ? Blocks[id] : Blocks[0];
        }

        public static GroundDef Ground(byte id)
        {
            return id < Grounds.Length ? Grounds[id] : Grounds[0];
        }
    }

    /// <summary>
    /// Scenery that is more than one tile, or that faces a way (wells, fences, sheds, ritual fires). Every tile of
    /// a piece carries the same block, and its data holds:
    ///   bits 0-2: the faction (or biome) it belongs to, which picks its models (well_1 is The Wicked's);
    ///   bits 4-5: quarter turns clockwise (one turn takes the piece's own x towards -z... see TurnOffset);
    ///   bit 6: set on every tile but the anchor, which alone draws the model.
    /// A piece of w by h tiles (along its own x and z) covers the tiles at offsets i - w/2, j - h/2 from its
    /// anchor (integer division), turned with it, and its model sits at the middle of that rectangle.
    /// </summary>
    public static class Scenery
    {
        public const byte PartBit = 0x40;

        /// <summary>
        /// Set on the anchor of a chain-link section whose far (+x) end is free: the client stands a terminal post
        /// there (each section brings only its own start post).
        /// </summary>
        public const byte EndPostBit = 0x80;

        /// <summary>
        /// Set on a car's tiles in its own -x column (the same bit as EndPostBit, which only chain-link uses): their
        /// hitboxes lean the other way from the rest (see BlockDef.PairOffset). Those tiles are always parts; on the
        /// anchor, which is never in that column, the same bit is SecondModelBit.
        /// </summary>
        public const byte LeftColumnBit = 0x80;

        /// <summary>
        /// Set on a car's anchor (the same bit again, free there): it is drawn with the second of its models (the
        /// Camry) rather than the first (the C1500). The generator chooses, taking turns, so both are seen.
        /// </summary>
        public const byte SecondModelBit = 0x80;

        /// <summary>True on a tile in a car's own -x column (see LeftColumnBit).</summary>
        public static bool LeftColumn(byte data) { return (data & LeftColumnBit) != 0 && IsPart(data); }

        /// <summary>True on a car's anchor that is drawn with its second model (see SecondModelBit).</summary>
        public static bool SecondModel(byte data) { return (data & SecondModelBit) != 0 && !IsPart(data); }

        public static bool IsScenery(byte block)
        {
            return block == BlockType.Well || block == BlockType.Fence || block == BlockType.Barn || block == BlockType.Shack ||
                   block == BlockType.Car || block == BlockType.ChainLink || block == BlockType.ChainLinkEnd;
        }

        /// <summary>Chain-link lies along a tile edge (the anchor's own south edge), not through the tiles' middles.</summary>
        public static bool OnEdge(byte block)
        {
            return block == BlockType.ChainLink || block == BlockType.ChainLinkEnd;
        }

        public static void Size(byte block, out int w, out int h)
        {
            switch (block)
            {
                case BlockType.Well: w = 3; h = 3; return;
                case BlockType.Fence: w = 3; h = 1; return;
                case BlockType.Barn: w = 4; h = 3; return;
                case BlockType.Shack: w = 3; h = 3; return;
                case BlockType.Car: w = 2; h = 3; return;
                case BlockType.ChainLink: w = 2; h = 1; return;
                default: w = 1; h = 1; return;
            }
        }

        public static int Turns(byte data) { return (data >> 4) & 3; }
        public static bool IsPart(byte data) { return (data & PartBit) != 0; }

        public static byte Data(int faction, int turns, bool part)
        {
            return (byte)((faction & 7) | ((turns & 3) << 4) | (part ? (int)PartBit : 0));
        }

        /// <summary>
        /// A local offset turned by quarter turns clockwise seen from above (as the client turns models: one turn
        /// takes +z to +x).
        /// </summary>
        public static void TurnOffset(float x, float z, int turns, out float tx, out float tz)
        {
            switch (turns & 3)
            {
                case 1: tx = z; tz = -x; return;
                case 2: tx = -x; tz = -z; return;
                case 3: tx = -z; tz = x; return;
                default: tx = x; tz = z; return;
            }
        }

        /// <summary>The tiles a piece anchored at (ax, az) covers, turned.</summary>
        public static List<int> Tiles(byte block, int ax, int az, int turns)
        {
            int w, h;
            Size(block, out w, out h);
            List<int> list = new List<int>(w * h * 2);
            for (int j = 0; j < h; j++)
            {
                for (int i = 0; i < w; i++)
                {
                    float tx, tz;
                    TurnOffset(i - w / 2, j - h / 2, turns, out tx, out tz);
                    list.Add(ax + (int)Math.Round(tx));
                    list.Add(az + (int)Math.Round(tz));
                }
            }
            return list;
        }

        /// <summary>Where a piece's model goes, relative to its anchor tile's centre.</summary>
        public static void ModelOffset(byte block, int turns, out float ox, out float oz)
        {
            int w, h;
            Size(block, out w, out h);
            float lz = h % 2 == 0 ? -0.5f : 0f;
            if (OnEdge(block)) lz -= 0.5f;
            TurnOffset(w % 2 == 0 ? -0.5f : 0f, lz, turns, out ox, out oz);
        }
    }
}
