using System.IO.Compression;
using HotW.Shared;

namespace HotW.Server.World;

/// <summary>Draws a generated world to a PNG (north up). Handy for checking the world generator.</summary>
public static class MapRenderer
{
    public static void Write(string path, TileMap map, WorldLayout layout)
    {
        int w = map.Width, h = map.Height;
        byte[] rgb = new byte[w * h * 3];
        for (int z = 0; z < h; z++)
        {
            for (int x = 0; x < w; x++)
            {
                uint c = TileColor(map, x, z);
                int o = ((h - 1 - z) * w + x) * 3;
                rgb[o] = (byte)(c >> 16);
                rgb[o + 1] = (byte)(c >> 8);
                rgb[o + 2] = (byte)c;
            }
        }
        foreach (SpawnPoint sp in layout.Spawns)
        {
            uint c = sp.IsBoss ? 0xFF2020u : sp.Category == SpawnCategory.Vendor ? 0x20FFFFu : sp.Category == SpawnCategory.Cache ? 0xFFD700u : 0xFFFFFFu;
            Dot(rgb, w, h, (int)sp.X, (int)sp.Z, c);
        }
        for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
            Dot(rgb, w, h, (int)layout.PlayerSpawnX[f], (int)layout.PlayerSpawnZ[f], 0x00FF00u);
        WritePng(path, w, h, rgb);
    }

    static void Dot(byte[] rgb, int w, int h, int x, int z, uint c)
    {
        for (int dz = 0; dz <= 1; dz++)
        {
            for (int dx = 0; dx <= 1; dx++)
            {
                int px = x + dx, pz = z + dz;
                if (px < 0 || pz < 0 || px >= w || pz >= h) continue;
                int o = ((h - 1 - pz) * w + px) * 3;
                rgb[o] = (byte)(c >> 16);
                rgb[o + 1] = (byte)(c >> 8);
                rgb[o + 2] = (byte)c;
            }
        }
    }

    static uint TileColor(TileMap map, int x, int z)
    {
        byte b = map.BlockAt(x, z);
        int faction = map.DataAt(x, z) & 7;
        switch (b)
        {
            case BlockType.StoneWall: return 0x3C3C41;
            case BlockType.Boulder: return 0x5A5A5A;
            case BlockType.Tree: return 0x15461A;
            case BlockType.Stump: return 0x5A4628;
            case BlockType.LumberWall: return 0xA0784A;
            case BlockType.Door: return 0x7A4A2A;
            case BlockType.Torch: return 0xFFB040;
            case BlockType.BaseWall: return Darken(Factions.Get(faction).Color, 0.55f);
            case BlockType.BuildingWall: return faction == 0 ? 0x8A7A6Au : Factions.Get(faction).Color;
            case BlockType.BuildingDoor: return 0xFFFF00;
            case BlockType.InteriorWall: return 0x64503C;
            case BlockType.InteriorExit: return 0xFF00FF;
            case BlockType.CrackedWall: return 0x8A7058;
            case BlockType.MetalWall: return 0xA0AAB4;
            case BlockType.Hedge: return 0x286428;
            case BlockType.Lamppost: return 0xFFDC78;
            case BlockType.Crate:
            case BlockType.Table:
            case BlockType.SawBench: return 0x966E46;
            case BlockType.Bed: return 0xD8D2C4;
            case BlockType.Pillar: return 0xAAAAAA;
            case BlockType.Rubble: return 0x645F5A;
            case BlockType.RuinWall: return 0x5A5550;
            case BlockType.Mailbox: return 0xE0E0E0;
            case BlockType.WheelieBin: return 0x2E4A2E;
            case BlockType.Drum: return 0x4A5A6A;
            case BlockType.FireDrum: return 0xFF7020;
            case BlockType.Chair: return 0x9A9A9A;
            case BlockType.CurbBag: return 0x202020;
            case BlockType.Car: return 0x3070C0;
            case BlockType.ChainLink:
            case BlockType.ChainLinkEnd: return 0x101010;
        }
        switch (map.GroundAt(x, z))
        {
            case GroundType.Grass: return 0x700908; // West Wood's deep red grass
            case GroundType.Dirt: return 0x6E5A3C;
            case GroundType.Sand: return 0xC8B46E;
            case GroundType.Snow: return 0xDCE1EB;
            case GroundType.Ash: return 0x504B4B;
            case GroundType.Mud: return 0x46503A;
            case GroundType.Blight: return 0x50285A;
            case GroundType.Stone: return 0x78787D;
            case GroundType.WoodFloor: return 0x8C643C;
            case GroundType.Water: return 0x28468C;
            case GroundType.Road: return 0x968264;
            case GroundType.Lawn: return 0x9A2A1C;
            default: return 0x000000;
        }
    }

    static uint Darken(uint c, float f) =>
        ((uint)(((c >> 16) & 0xFF) * f) << 16) | ((uint)(((c >> 8) & 0xFF) * f) << 8) | (uint)((c & 0xFF) * f);

    // ------------------------------------------------------------------ minimal PNG encoder

    static void WritePng(string path, int w, int h, byte[] rgb)
    {
        using MemoryStream raw = new();
        for (int y = 0; y < h; y++)
        {
            raw.WriteByte(0);
            raw.Write(rgb, y * w * 3, w * 3);
        }
        byte[] compressed;
        using (MemoryStream ms = new())
        {
            using (ZLibStream z = new(ms, CompressionLevel.Optimal, true)) raw.WriteTo(z);
            compressed = ms.ToArray();
        }
        using FileStream fs = File.Create(path);
        fs.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        byte[] ihdr = new byte[13];
        BE(ihdr, 0, (uint)w);
        BE(ihdr, 4, (uint)h);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 2;  // colour type RGB
        Chunk(fs, "IHDR", ihdr);
        Chunk(fs, "IDAT", compressed);
        Chunk(fs, "IEND", Array.Empty<byte>());
    }

    static void BE(byte[] b, int o, uint v)
    {
        b[o] = (byte)(v >> 24);
        b[o + 1] = (byte)(v >> 16);
        b[o + 2] = (byte)(v >> 8);
        b[o + 3] = (byte)v;
    }

    static void Chunk(Stream s, string type, byte[] data)
    {
        byte[] len = new byte[4];
        BE(len, 0, (uint)data.Length);
        s.Write(len);
        byte[] t = System.Text.Encoding.ASCII.GetBytes(type);
        s.Write(t);
        s.Write(data);
        uint crc = Crc(Crc(0xFFFFFFFFu, t), data) ^ 0xFFFFFFFFu;
        byte[] c = new byte[4];
        BE(c, 0, crc);
        s.Write(c);
    }

    static readonly uint[] CrcTable = BuildCrcTable();

    static uint[] BuildCrcTable()
    {
        uint[] table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }

    static uint Crc(uint crc, byte[] data)
    {
        foreach (byte b in data) crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }
}
