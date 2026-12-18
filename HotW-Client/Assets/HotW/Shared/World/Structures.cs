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
        public string Name = "";
        public int X, Z, W, H;
        public int DoorX, DoorZ;
        public int OutX, OutZ;
        public int InX, InZ, InW, InH;
        public int SpawnX, SpawnZ;
        public int ExitX, ExitZ;
        public int Hp, MaxHp;
        public bool Destroyed;

        public bool FootprintContains(int x, int z) { return x >= X && z >= Z && x < X + W && z < Z + H; }
        public bool InteriorContains(int x, int z) { return x >= InX && z >= InZ && x < InX + InW && z < InZ + InH; }
        public bool OnFire { get { return !Destroyed && MaxHp > 0 && Hp * 2 < MaxHp; } }

        public void Write(PacketWriter w)
        {
            w.WriteInt(Id);
            w.WriteByte(Faction);
            w.WriteByte(Kind);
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
            if (!TileDefs.Ground(map.GroundAt(x, z)).Walkable)
            {
                reason = "You can't build on that ground.";
                return false;
            }
            return true;
        }
    }
}
