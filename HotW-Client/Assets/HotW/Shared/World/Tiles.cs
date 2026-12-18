using System;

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
        public const int Count = 12;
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
        public const int Count = 23;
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
        /// <summary>Only damaged by tools (the lumberjack axe).</summary>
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
        public float LightRadius;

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
            G(GroundType.Water, "Water", false, false, false);
            G(GroundType.Road, "Road", true, false, false);

            const BlockFlags wall = BlockFlags.Solid | BlockFlags.BlocksProjectiles | BlockFlags.Encloses;

            B(BlockType.None, "None", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.StoneWall, "Stone Wall", wall, 1f, 0, 0f);
            B(BlockType.Boulder, "Boulder", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Tree, "Tree", BlockFlags.Solid | BlockFlags.BlocksProjectiles | BlockFlags.Destructible | BlockFlags.Choppable, 1f, 30, 0f);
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
            // Hedges stop walkers but bullets fly over them.
            B(BlockType.Hedge, "Hedge", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.Lamppost, "Lamppost", BlockFlags.Solid | BlockFlags.BlocksProjectiles | BlockFlags.Light, 1f, 0, 7f);
            B(BlockType.Crate, "Crate", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Table, "Table", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.SawBench, "Saw Bench", BlockFlags.Solid, 1f, 0, 0f);
            B(BlockType.Pillar, "Pillar", BlockFlags.Solid | BlockFlags.BlocksProjectiles, 1f, 0, 0f);
            B(BlockType.Rubble, "Rubble", BlockFlags.None, 1f, 0, 0f);
            B(BlockType.Bed, "Bed", BlockFlags.Solid, 1f, 0, 0f);
        }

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
}
