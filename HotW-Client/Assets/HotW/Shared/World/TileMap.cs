using System;

namespace HotW.Shared
{
    /// <summary>
    /// The tile grid every instance is built on. Gameplay happens on the X/Z plane; a tile covers
    /// the unit square [x, x+1) x [z, z+1). Each tile has a ground byte, a block byte and a data byte.
    /// </summary>
    public sealed class TileMap
    {
        public const int ChunkSize = 16;

        public readonly int Width;
        public readonly int Height;
        public readonly int ChunksX;
        public readonly int ChunksZ;
        public readonly byte[] Ground;
        public readonly byte[] Block;
        public readonly byte[] Data;

        readonly bool[] _chunkLoaded;

        public TileMap(int width, int height)
        {
            Width = width;
            Height = height;
            ChunksX = (width + ChunkSize - 1) / ChunkSize;
            ChunksZ = (height + ChunkSize - 1) / ChunkSize;
            Ground = new byte[width * height];
            Block = new byte[width * height];
            Data = new byte[width * height];
            _chunkLoaded = new bool[ChunksX * ChunksZ];
        }

        public bool InBounds(int x, int z) { return x >= 0 && z >= 0 && x < Width && z < Height; }
        public int Index(int x, int z) { return z * Width + x; }

        public byte GroundAt(int x, int z) { return InBounds(x, z) ? Ground[z * Width + x] : GroundType.Void; }
        public byte BlockAt(int x, int z) { return InBounds(x, z) ? Block[z * Width + x] : BlockType.None; }
        public byte DataAt(int x, int z) { return InBounds(x, z) ? Data[z * Width + x] : (byte)0; }

        public BlockDef BlockDefAt(int x, int z) { return TileDefs.Block(BlockAt(x, z)); }

        public void Set(int x, int z, byte ground, byte block, byte data)
        {
            if (!InBounds(x, z)) return;
            int i = z * Width + x;
            Ground[i] = ground;
            Block[i] = block;
            Data[i] = data;
        }

        public void SetBlock(int x, int z, byte block, byte data)
        {
            if (!InBounds(x, z)) return;
            int i = z * Width + x;
            Block[i] = block;
            Data[i] = data;
        }

        public void SetGround(int x, int z, byte ground)
        {
            if (!InBounds(x, z)) return;
            Ground[z * Width + x] = ground;
        }

        public static int OwnerFaction(byte data) { return data & 7; }
        public static bool IsPlayerPlaced(byte data) { return (data & TileDefs.PlayerPlacedBit) != 0; }

        /// <summary>Whether an entity of the given faction is blocked by this tile.</summary>
        public bool BlocksMovement(int x, int z, int faction)
        {
            if (!InBounds(x, z)) return true;
            int i = z * Width + x;
            byte b = Block[i];
            if (b != 0)
            {
                BlockDef d = TileDefs.Block(b);
                if ((d.Flags & BlockFlags.Solid) != 0)
                {
                    if ((d.Flags & BlockFlags.FactionDoor) != 0 && faction != 0 && (Data[i] & 7) == faction) return false;
                    return true;
                }
            }
            return !TileDefs.Ground(Ground[i]).Walkable;
        }

        public bool BlocksProjectiles(int x, int z)
        {
            if (!InBounds(x, z)) return true;
            int i = z * Width + x;
            byte b = Block[i];
            if (b != 0 && (TileDefs.Block(b).Flags & BlockFlags.BlocksProjectiles) != 0) return true;
            return TileDefs.Ground(Ground[i]).BlocksProjectiles;
        }

        public float RicochetDecay(int x, int z)
        {
            if (!InBounds(x, z)) return 1f;
            int i = z * Width + x;
            byte b = Block[i];
            if (b != 0)
            {
                BlockDef d = TileDefs.Block(b);
                if ((d.Flags & BlockFlags.BlocksProjectiles) != 0) return d.RicochetDecay;
            }
            return 1f;
        }

        public bool Encloses(int x, int z)
        {
            if (!InBounds(x, z)) return true;
            int i = z * Width + x;
            byte b = Block[i];
            if (b != 0 && (TileDefs.Block(b).Flags & BlockFlags.Encloses) != 0) return true;
            return TileDefs.Ground(Ground[i]).Encloses;
        }

        // ---------------------------------------------------------------- chunks

        public bool IsChunkLoaded(int cx, int cz)
        {
            if (cx < 0 || cz < 0 || cx >= ChunksX || cz >= ChunksZ) return false;
            return _chunkLoaded[cz * ChunksX + cx];
        }

        public bool IsLoadedAt(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            return _chunkLoaded[(z / ChunkSize) * ChunksX + (x / ChunkSize)];
        }

        public void SetChunkLoaded(int cx, int cz, bool loaded)
        {
            if (cx < 0 || cz < 0 || cx >= ChunksX || cz >= ChunksZ) return;
            _chunkLoaded[cz * ChunksX + cx] = loaded;
        }

        public void MarkAllLoaded()
        {
            for (int i = 0; i < _chunkLoaded.Length; i++) _chunkLoaded[i] = true;
        }

        public void ClearLoaded()
        {
            for (int i = 0; i < _chunkLoaded.Length; i++) _chunkLoaded[i] = false;
        }

        /// <summary>Run-length encodes a chunk as repeated [count][ground][block][data].</summary>
        public byte[] EncodeChunk(int cx, int cz, PacketWriter scratch)
        {
            scratch.Reset();
            int x0 = cx * ChunkSize, z0 = cz * ChunkSize;
            int x1 = Math.Min(x0 + ChunkSize, Width), z1 = Math.Min(z0 + ChunkSize, Height);
            int run = 0;
            byte rg = 0, rb = 0, rd = 0;
            for (int z = z0; z < z1; z++)
            {
                for (int x = x0; x < x1; x++)
                {
                    int i = z * Width + x;
                    byte g = Ground[i], b = Block[i], d = Data[i];
                    if (run > 0 && run < 255 && g == rg && b == rb && d == rd)
                    {
                        run++;
                        continue;
                    }
                    if (run > 0)
                    {
                        scratch.WriteByte((byte)run);
                        scratch.WriteByte(rg);
                        scratch.WriteByte(rb);
                        scratch.WriteByte(rd);
                    }
                    run = 1;
                    rg = g;
                    rb = b;
                    rd = d;
                }
            }
            if (run > 0)
            {
                scratch.WriteByte((byte)run);
                scratch.WriteByte(rg);
                scratch.WriteByte(rb);
                scratch.WriteByte(rd);
            }
            return scratch.ToArray();
        }

        public void DecodeChunk(int cx, int cz, byte[] data)
        {
            if (cx < 0 || cz < 0 || cx >= ChunksX || cz >= ChunksZ) throw new ProtocolException("Chunk out of range");
            int x0 = cx * ChunkSize, z0 = cz * ChunkSize;
            int x1 = Math.Min(x0 + ChunkSize, Width), z1 = Math.Min(z0 + ChunkSize, Height);
            int total = (x1 - x0) * (z1 - z0);
            int written = 0;
            int p = 0;
            while (p + 4 <= data.Length && written < total)
            {
                int run = data[p];
                byte g = data[p + 1], b = data[p + 2], d = data[p + 3];
                p += 4;
                for (int k = 0; k < run && written < total; k++)
                {
                    int lx = written % (x1 - x0);
                    int lz = written / (x1 - x0);
                    int i = (z0 + lz) * Width + (x0 + lx);
                    Ground[i] = g < GroundType.Count ? g : GroundType.Void;
                    Block[i] = b < BlockType.Count ? b : BlockType.None;
                    Data[i] = d;
                    written++;
                }
            }
            if (written != total) throw new ProtocolException("Chunk data size mismatch");
            SetChunkLoaded(cx, cz, true);
        }
    }
}
