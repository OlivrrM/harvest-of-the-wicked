using System;
using System.Collections.Generic;

namespace HotW.Shared
{
    public static class BuildingKind
    {
        public const byte Sawmill = 1;
        public const byte Workshop = 2;
        public const byte Quartermaster = 3;
        public const byte Hall = 4;
        public const byte House = 5;
        public const byte Keep = 6;
        /// <summary>The infirmary: characters who died wake up here next to a bed (more uses to come).</summary>
        public const byte Medic = 7;

        public static string Name(byte kind)
        {
            switch (kind)
            {
                case Sawmill: return "Sawmill";
                case Workshop: return "Workshop";
                case Quartermaster: return "Quartermaster";
                case Hall: return "Hall";
                case House: return "House";
                case Keep: return "Keep";
                case Medic: return "Medic";
                default: return "Building";
            }
        }

        public const byte First = Sawmill, Last = Medic;

        /// <summary>
        /// The footprint every building of a kind is generated with: w tiles along x by h along z, whichever
        /// side its door is on. Building models are made to these sizes.
        /// </summary>
        public static void Footprint(byte kind, out int w, out int h)
        {
            switch (kind)
            {
                case Keep: w = 10; h = 7; return;
                case Hall: w = 8; h = 6; return;
                case Sawmill:
                case Medic: w = 7; h = 5; return;
                case Workshop:
                case Quartermaster: w = 6; h = 5; return;
                default: w = 5; h = 4; return; // House
            }
        }

        /// <summary>
        /// Whether a building has an open, walkable deck: The Wicked's sawmill model works logs on a timber deck
        /// under a low roof at its west end (as made, door south).
        /// </summary>
        public static bool HasOpenDeck(byte kind, int faction)
        {
            return kind == Sawmill && faction == FactionId.Wicked;
        }

        /// <summary>
        /// How a building's model is placed, as WorldArt.ResolveBuilding does: the side its door faces decides
        /// whether the long-front model (door south) or the "_end" model (door on a short side) is used, and how it
        /// is turned and mirrored. 0 south, 1 north (mirrored front to back), 2 east (end model, turned three
        /// quarters), 3 west (end model, turned and mirrored).
        /// </summary>
        public static int Facing(BuildingInfo b)
        {
            int dx = b.OutX - b.DoorX, dz = b.OutZ - b.DoorZ;
            if (dz > 0) return 1;
            if (dx > 0) return 2;
            if (dx < 0) return 3;
            return 0;
        }

        /// <summary>A point in a building model's own frame (tiles from the footprint's middle) in the world.</summary>
        public static void ModelToWorld(BuildingInfo b, float lx, float lz, out float wx, out float wz)
        {
            float ox, oz;
            switch (Facing(b))
            {
                case 1: ox = lx; oz = -lz; break;
                case 2: ox = -lz; oz = lx; break;
                case 3: ox = lz; oz = lx; break;
                default: ox = lx; oz = lz; break;
            }
            wx = b.X + b.W * 0.5f + ox;
            wz = b.Z + b.H * 0.5f + oz;
        }

        /// <summary>
        /// The deck tiles of a building with an open deck, as x, z, bench triples (bench 1 on the saw bench's
        /// tile): the two tile columns at the west end of the model, except the last row, where logs are stacked.
        /// </summary>
        public static List<int> DeckTiles(BuildingInfo b)
        {
            List<int> list = new List<int>();
            if (!HasOpenDeck(b.Kind, b.Faction)) return list;
            bool end = Facing(b) >= 2;
            int mw = end ? b.H : b.W, mh = end ? b.W : b.H;
            // Bench: (-2.33, -1.38) on the long-front model, (-1.63, -2.38) on the end model (see the art notes).
            float benchX = end ? -1.6278f : -2.3338f, benchZ = end ? -2.38f : -1.38f;
            for (int col = 0; col < 2; col++)
            {
                for (int row = 0; row < mh - 1; row++)
                {
                    float lx = -mw * 0.5f + col + 0.5f, lz = -mh * 0.5f + row + 0.5f;
                    bool bench = Math.Abs(benchX - lx) < 0.5f && Math.Abs(benchZ - lz) < 0.5f;
                    float wx, wz;
                    ModelToWorld(b, lx, lz, out wx, out wz);
                    list.Add((int)Math.Floor(wx));
                    list.Add((int)Math.Floor(wz));
                    list.Add(bench ? 1 : 0);
                }
            }
            return list;
        }
    }

    /// <summary>
    /// The shapes of modelled homes (The Wicked's neighbourhood). A house with a style keeps it in its
    /// BuildingInfo, and its model, the tiles it stands on, its door and the tile in front of the door all turn
    /// together, a quarter at a time, with the side its door faces: south as made, west one quarter turn, north
    /// two, east three (Scenery.TurnOffset), its bounds swapping for east and west. A house without a style is the
    /// plain rectangle of its kind's footprint.
    /// </summary>
    public static class HouseStyle
    {
        public const byte None = 0;
        /// <summary>The 808: a five by four box with its door in the middle of the long front.</summary>
        public const byte Box = 1;
        /// <summary>The 606: seven by five, a T whose stem carries the front door.</summary>
        public const byte Tee = 2;
        /// <summary>The 707: six by four, an L with its door in the notch beside the garage apron.</summary>
        public const byte Ell = 3;
        public const byte Count = 4;

        static readonly string[] Keys = { null, "building_house_1", "wicked_house_606", "wicked_house_707" };

        // As made (door south), rows from north to south: '#' house, 'D' its door (part of the house), '.' open.
        static readonly string[][] Rows =
        {
            null,
            new[] { "#####", "#####", "#####", "##D##" },
            new[] { "#######", "#######", "#######", "..###..", "..#D#.." },
            new[] { "######", "######", "####..", "###D.." },
        };

        public static bool Valid(byte style) { return style > None && style < Count; }

        /// <summary>The model's name, e.g. "wicked_house_606".</summary>
        public static string ModelKey(byte style) { return Valid(style) ? Keys[style] : null; }

        /// <summary>The bounds as made (door south): w tiles along x by h along z.</summary>
        public static void Size(byte style, out int w, out int h)
        {
            if (!Valid(style))
            {
                w = h = 0;
                return;
            }
            w = Rows[style][0].Length;
            h = Rows[style].Length;
        }

        /// <summary>Quarter turns for a door facing (dx, dz): south 0, west 1, north 2, east 3.</summary>
        public static int TurnsFor(int dx, int dz)
        {
            if (dx < 0) return 1;
            if (dz > 0) return 2;
            if (dx > 0) return 3;
            return 0;
        }

        /// <summary>A house's quarter turns, from the side its door faces.</summary>
        public static int Turns(BuildingInfo b) { return TurnsFor(b.OutX - b.DoorX, b.OutZ - b.DoorZ); }

        /// <summary>The bounds once turned: w along x, h along z.</summary>
        public static void WorldSize(byte style, int turns, out int w, out int h)
        {
            int mw, mh;
            Size(style, out mw, out mh);
            bool side = (turns & 1) != 0;
            w = side ? mh : mw;
            h = side ? mw : mh;
        }

        /// <summary>Whether the cell at column col (west to east) and row (north to south), as made, is house.</summary>
        public static bool Solid(byte style, int col, int row)
        {
            if (!Valid(style)) return false;
            string[] rows = Rows[style];
            return row >= 0 && row < rows.Length && col >= 0 && col < rows[row].Length && rows[row][col] != '.';
        }

        /// <summary>The door's cell as made.</summary>
        public static void DoorCell(byte style, out int col, out int row)
        {
            col = row = 0;
            if (!Valid(style)) return;
            string[] rows = Rows[style];
            for (int j = 0; j < rows.Length; j++)
            {
                int i = rows[j].IndexOf('D');
                if (i < 0) continue;
                col = i;
                row = j;
                return;
            }
        }

        /// <summary>The world tile of a cell, for a house whose turned bounds start at (x0, z0).</summary>
        public static void CellTile(byte style, int turns, int x0, int z0, int col, int row, out int x, out int z)
        {
            int mw, mh, w, h;
            Size(style, out mw, out mh);
            WorldSize(style, turns, out w, out h);
            float tx, tz;
            Scenery.TurnOffset(col + 0.5f - mw * 0.5f, mh * 0.5f - row - 0.5f, turns, out tx, out tz);
            x = (int)Math.Floor(x0 + w * 0.5f + tx);
            z = (int)Math.Floor(z0 + h * 0.5f + tz);
        }

        /// <summary>The cell as made under a world tile of a house whose turned bounds start at (x0, z0).</summary>
        public static void TileCell(byte style, int turns, int x0, int z0, int x, int z, out int col, out int row)
        {
            int mw, mh, w, h;
            Size(style, out mw, out mh);
            WorldSize(style, turns, out w, out h);
            float lx, lz;
            Scenery.TurnOffset(x + 0.5f - x0 - w * 0.5f, z + 0.5f - z0 - h * 0.5f, (4 - turns) & 3, out lx, out lz);
            col = (int)Math.Floor(lx + mw * 0.5f);
            row = (int)Math.Floor(mh * 0.5f - lz);
        }

        /// <summary>Whether a styled house stands on a tile of its bounds (its open corners are yard).</summary>
        public static bool Covers(BuildingInfo b, int x, int z)
        {
            int col, row;
            TileCell(b.Style, Turns(b), b.X, b.Z, x, z, out col, out row);
            return Solid(b.Style, col, row);
        }
    }

    /// <summary>
    /// A generated building. The outside is a small 3D model occupying its footprint tiles; walking into
    /// its door tile moves you to a separate, larger interior room (Zelda style).
    /// </summary>
    public sealed class BuildingInfo
    {
        public int Id;
        public byte Faction;
        public byte Kind;
        /// <summary>The shape and model of a modelled home (HouseStyle), or 0 for a plain footprint rectangle.</summary>
        public byte Style;
        public string Name = "";
        public int X, Z, W, H;
        public int DoorX, DoorZ;
        public int OutX, OutZ;
        public int InX, InZ, InW, InH;
        public int SpawnX, SpawnZ;
        public int ExitX, ExitZ;
        public int Hp, MaxHp;
        public bool Destroyed;

        /// <summary>Whether the building stands on this tile (a styled house only on its shape's tiles).</summary>
        public bool FootprintContains(int x, int z)
        {
            if (x < X || z < Z || x >= X + W || z >= Z + H) return false;
            return Style == HouseStyle.None || HouseStyle.Covers(this, x, z);
        }

        public bool InteriorContains(int x, int z) { return x >= InX && z >= InZ && x < InX + InW && z < InZ + InH; }
        public bool OnFire { get { return !Destroyed && MaxHp > 0 && Hp * 2 < MaxHp; } }

        public void Write(PacketWriter w)
        {
            w.WriteInt(Id);
            w.WriteByte(Faction);
            w.WriteByte(Kind);
            w.WriteByte(Style);
            w.WriteString(Name);
            w.WriteShort((short)X); w.WriteShort((short)Z); w.WriteShort((short)W); w.WriteShort((short)H);
            w.WriteShort((short)DoorX); w.WriteShort((short)DoorZ);
            w.WriteShort((short)OutX); w.WriteShort((short)OutZ);
            w.WriteShort((short)InX); w.WriteShort((short)InZ); w.WriteShort((short)InW); w.WriteShort((short)InH);
            w.WriteShort((short)SpawnX); w.WriteShort((short)SpawnZ);
            w.WriteShort((short)ExitX); w.WriteShort((short)ExitZ);
            w.WriteInt(Hp);
            w.WriteInt(MaxHp);
            w.WriteBool(Destroyed);
        }

        public static BuildingInfo Read(PacketReader r)
        {
            BuildingInfo b = new BuildingInfo();
            b.Id = r.ReadInt();
            b.Faction = r.ReadByte();
            b.Kind = r.ReadByte();
            b.Style = r.ReadByte();
            b.Name = r.ReadString(64);
            b.X = r.ReadShort(); b.Z = r.ReadShort(); b.W = r.ReadShort(); b.H = r.ReadShort();
            b.DoorX = r.ReadShort(); b.DoorZ = r.ReadShort();
            b.OutX = r.ReadShort(); b.OutZ = r.ReadShort();
            b.InX = r.ReadShort(); b.InZ = r.ReadShort(); b.InW = r.ReadShort(); b.InH = r.ReadShort();
            b.SpawnX = r.ReadShort(); b.SpawnZ = r.ReadShort();
            b.ExitX = r.ReadShort(); b.ExitZ = r.ReadShort();
            b.Hp = r.ReadInt();
            b.MaxHp = r.ReadInt();
            b.Destroyed = r.ReadBool();
            return b;
        }
    }

    public static class ZoneKind
    {
        public const byte FactionBase = 1;
        public const byte HollowLair = 2;
    }

    /// <summary>A rectangular area with special rules (no player building inside faction bases, no pest spawns...).</summary>
    public sealed class ZoneInfo
    {
        public byte Kind;
        public byte Faction;
        public int X, Z, W, H;

        public bool Contains(int x, int z) { return x >= X && z >= Z && x < X + W && z < Z + H; }
        public bool Contains(float x, float z) { return x >= X && z >= Z && x < X + W && z < Z + H; }

        public void Write(PacketWriter w)
        {
            w.WriteByte(Kind);
            w.WriteByte(Faction);
            w.WriteShort((short)X); w.WriteShort((short)Z); w.WriteShort((short)W); w.WriteShort((short)H);
        }

        public static ZoneInfo Read(PacketReader r)
        {
            ZoneInfo z = new ZoneInfo();
            z.Kind = r.ReadByte();
            z.Faction = r.ReadByte();
            z.X = r.ReadShort(); z.Z = r.ReadShort(); z.W = r.ReadShort(); z.H = r.ReadShort();
            return z;
        }

        public static ZoneInfo Find(List<ZoneInfo> zones, int x, int z)
        {
            if (zones == null) return null;
            for (int i = 0; i < zones.Count; i++)
                if (zones[i].Contains(x, z)) return zones[i];
            return null;
        }
    }

    /// <summary>Rules about where players may place blocks. Shared so the client can preview validity.</summary>
    public static class BuildRules
    {
        public const float MaxPlaceDistance = 4.5f;

        public static bool CanPlaceAt(TileMap map, List<ZoneInfo> zones, int mainWidth, int x, int z, out string reason)
        {
            reason = null;
            if (!map.InBounds(x, z) || x >= mainWidth)
            {
                reason = "You can't build here.";
                return false;
            }
            ZoneInfo zone = ZoneInfo.Find(zones, x, z);
            if (zone != null && zone.Kind == ZoneKind.FactionBase)
            {
                reason = "You can only build in the wild, not inside a faction base.";
                return false;
            }
            if (map.BlockAt(x, z) != BlockType.None)
            {
                reason = "That tile is occupied.";
                return false;
            }
            GroundDef ground = TileDefs.Ground(map.GroundAt(x, z));
            if (!ground.Walkable || ground.Liquid)
            {
                reason = "You can't build on that ground.";
                return false;
            }
            return true;
        }
    }
}
