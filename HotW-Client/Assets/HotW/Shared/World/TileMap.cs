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

        /// <summary>Trees, stumps, boulders and hedges: the wild props that remember the biome they grew in.</summary>
        public static bool IsNaturalProp(byte block)
        {
            return block == BlockType.Tree || block == BlockType.Stump || block == BlockType.Boulder || block == BlockType.Hedge;
        }

        /// <summary>
        /// The biome a natural prop grew in: the number of the faction whose land it is (1 = West Wood), kept in
        /// the tile's data so each biome can have its own models. 0 when unknown or not a natural prop.
        /// </summary>
        public static int NaturalBiome(byte block, byte data)
        {
            return IsNaturalProp(block) && !IsPlayerPlaced(data) ? data & 7 : 0;
        }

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

        public struct Box
        {
            public float Left, Right, Bottom, Top;
            public Box(float left, float right, float bottom, float top)
            {
                Left=left; Right=right; Bottom=bottom; Top=top;
            }
            public bool Overlaps(float x, float z, float radius)
            {
                return x+radius>Left && x-radius<Right && z+radius>Bottom && z-radius<Top;
            }
        }

        // World-space boxes, with no heap allocation in collision and aim queries.
        public struct Shape
        {
            public int Count;
            public Box First, Second, Third;
            public Box this[int i] { get { return i==0 ? First : i==1 ? Second : Third; } }
            public void Add(Box b)
            {
                if (Count==0) First=b;
                else if (Count==1) Second=b;
                else Third=b;
                Count++;
            }
            public bool Overlaps(float x, float z, float r)
            {
                for(int i=0;i<Count;i++) if(this[i].Overlaps(x,z,r)) return true;
                return false;
            }
        }

        bool WoodAt(int x,int z)
        {
            byte b=BlockAt(x,z);
            return b==BlockType.LumberWall || b==BlockType.Door;
        }

        // Neighbours determine both rendered boards and collision. A lone post
        // gets two opposing wings. A dead end stops at its central post.
        public int TimberMask(int x,int z)
        {
            int m=(WoodAt(x-1,z)?1:0)|(WoodAt(x+1,z)?2:0)|(WoodAt(x,z-1)?4:0)|(WoodAt(x,z+1)?8:0);
            return m==0?3:m;
        }

        public static Shape TimberShape(int x,int z,int mask)
        {
            // Keep each run flush across its joins. End caps reach the post
            // edge, including on the outside of a corner.
            float cx=x+.5f, cz=z+.5f;
            const float hx=.061f, hz=.0825f;
            Shape s=new Shape();
            if((mask&3)!=0 || mask==0)
                s.Add(new Box((mask&1)!=0?x:cx-hx,(mask&2)!=0?x+1:cx+hx,cz-hz,cz+hz));
            if((mask&12)!=0)
                s.Add(new Box(cx-hx,cx+hx,(mask&4)!=0?z:cz-hz,(mask&8)!=0?z+1:cz+hz));
            return s;
        }

        public Shape HitShape(int x,int z,bool shot)
        {
            float ox=0,oz=0,hx=.5f,hz=.5f;
            if(InBounds(x,z))
            {
                int i=z*Width+x;
                GroundDef g=TileDefs.Ground(Ground[i]);
                if(shot ? !g.BlocksProjectiles : g.Walkable)
                {
                    if(Block[i]==BlockType.LumberWall) return TimberShape(x,z,TimberMask(x,z));
                    BlockBox(Block[i],Data[i],out ox,out oz,out hx,out hz);
                }
            }
            float cx=x+.5f+ox,cz=z+.5f+oz;
            Shape result=new Shape();
            result.Add(new Box(cx-hx,cx+hx,cz-hz,cz+hz));
            return result;
        }

        /// <summary>
        /// How far into a water tile the water starts on each side that borders land: the land and its band of mud
        /// are drawn over the water's edge (0.33 to 0.58 of a tile in: see the WorldArt shader), so a walker only
        /// wades once past it, where the water is drawn.
        /// </summary>
        public const float ShoreInset = 0.35f;

        /// <summary>
        /// True when a walker standing at (x, z) is in water (a liquid ground, past the drawn shore: ShoreInset): it
        /// is slowed (SpeedAt) and drawn half under.
        /// </summary>
        public bool Wading(float x, float z)
        {
            int tx = MathUtil.FloorToInt(x), tz = MathUtil.FloorToInt(z);
            if (!InBounds(tx, tz)) return false;
            if (!TileDefs.Ground(Ground[tz * Width + tx]).Liquid) return false;
            float fx = x - tx, fz = z - tz;
            if (fx < ShoreInset && Land(tx - 1, tz)) return false;
            if (fx > 1f - ShoreInset && Land(tx + 1, tz)) return false;
            if (fz < ShoreInset && Land(tx, tz - 1)) return false;
            if (fz > 1f - ShoreInset && Land(tx, tz + 1)) return false;
            return true;
        }

        /// <summary>How fast a walker at (x, z) moves (1 = full speed): the water's Speed while wading.</summary>
        public float SpeedAt(float x, float z)
        {
            if (!Wading(x, z)) return 1f;
            return TileDefs.Ground(GroundAt(MathUtil.FloorToInt(x), MathUtil.FloorToInt(z))).Speed;
        }

        /// <summary>Ground you stand on dry (walkable, not a liquid).</summary>
        bool Land(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            GroundDef g = TileDefs.Ground(Ground[z * Width + x]);
            return g.Walkable && !g.Liquid;
        }

        static void BlockBox(byte b, byte data, out float ox, out float oz, out float hx, out float hz)
        {
            ox = oz = 0f;
            hx = hz = 0.5f;
            if (b == 0) return;
            BlockDef d = TileDefs.Block(b);
            if (d.HalfX <= 0f)
            {
                hx = hz = d.Half;
                return;
            }
            int turns = Scenery.Turns(data);
            hx = d.HalfX;
            hz = d.HalfZ;
            if ((turns & 1) != 0)
            {
                float t = hx;
                hx = hz;
                hz = t;
            }
            float lx = 0f;
            if (d.PairOffset != 0f) lx = Scenery.LeftColumn(data) ? d.PairOffset : -d.PairOffset;
            if (lx != 0f || d.OffsetZ != 0f) Scenery.TurnOffset(lx, d.OffsetZ, turns, out ox, out oz);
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
