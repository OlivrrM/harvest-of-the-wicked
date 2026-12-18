using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HotW.Client;
using HotW.Shared;
using UnityEditor;
using UnityEngine;

namespace HotW.EditorTools
{
    /// <summary>
    /// HotW > Art > Export World Model Templates writes the current placeholder world as starting points for
    /// world art, into Assets/HotW/Art/WorldTemplates:
    ///  * an OBJ model of every block (tree.obj, door.obj...), every wall piece (stonewall_corner.obj...) and every
    ///    building (building_medic.obj, building_medic_end.obj...), at the exact size, position and facing the game
    ///    expects (1 unit = 1 tile, origin at the centre of the tile or footprint on the ground, north = +z);
    ///  * world.png, the colour palette all of them use (one pixel per colour), world_mask.png (green = glows)
    ///    and world.mtl, so they open textured in modelling programs;
    ///  * ground_*.png at 32 pixels per tile, and ground_blend.png.
    /// Copy any of them into Assets/HotW/Art/World to try them in the game, or paint and model over them.
    /// </summary>
    public static class WorldTemplates
    {
        public const string Folder = "Assets/HotW/Art/WorldTemplates";
        const int PaletteSize = 16;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static readonly byte[] Blocks =
        {
            BlockType.StoneWall, BlockType.Boulder, BlockType.Tree, BlockType.Stump, BlockType.LumberWall, BlockType.Door,
            BlockType.Torch, BlockType.BaseWall, BlockType.BuildingWall, BlockType.BuildingDoor, BlockType.InteriorWall,
            BlockType.InteriorExit, BlockType.CrackedWall, BlockType.MetalWall, BlockType.Hedge, BlockType.Lamppost,
            BlockType.Crate, BlockType.Table, BlockType.SawBench, BlockType.Pillar, BlockType.Rubble, BlockType.Bed
        };

        // Joined sides for each wall piece as made: N=1, E=2, S=4, W=8.
        static readonly int[] PieceJoins = { 0, 0, 1, 5, 3, 7, 15 };

        /// <summary>One pixel per colour; glowing colours are kept apart from plain ones of the same shade.</summary>
        sealed class Palette
        {
            public readonly List<Color32> Colors = new List<Color32>();
            public readonly List<bool> Glow = new List<bool>();
            readonly Dictionary<int, int> _index = new Dictionary<int, int>();
            public bool Overflow;

            public int IndexOf(Color32 c)
            {
                bool glow = c.a < 255;
                int key = (c.r << 16) | (c.g << 8) | c.b | (glow ? 1 << 24 : 0);
                int i;
                if (_index.TryGetValue(key, out i)) return i;
                if (Colors.Count >= PaletteSize * PaletteSize)
                {
                    Overflow = true;
                    return Colors.Count - 1;
                }
                i = Colors.Count;
                Colors.Add(new Color32(c.r, c.g, c.b, 255));
                Glow.Add(glow);
                _index[key] = i;
                return i;
            }

            public static Vector2 Uv(int i)
            {
                return new Vector2((i % PaletteSize + 0.5f) / PaletteSize, (i / PaletteSize + 0.5f) / PaletteSize);
            }
        }

        [MenuItem("HotW/Art/Export World Model Templates", false, 45)]
        public static void Export()
        {
            Directory.CreateDirectory(Folder);
            Palette pal = new Palette();
            ChunkMeshBuilder builder = new ChunkMeshBuilder();
            int models = 0;

            foreach (byte block in Blocks)
            {
                string key = WorldArt.BlockKey(block);
                if (ChunkMeshBuilder.IsFullBlock(block) && block != BlockType.BuildingDoor)
                {
                    // The plain block (as a post), and each connecting piece.
                    for (int piece = WorldArt.PiecePost; piece <= WorldArt.PieceCross; piece++)
                    {
                        ClientWorld w = BlockWorld(block, PieceJoins[piece]);
                        string name = piece == WorldArt.PiecePost ? key : key + "_" + WorldArt.PieceNames[piece];
                        WriteBlock(builder, w, name, pal, PieceNote(piece));
                        models++;
                        if (piece == WorldArt.PiecePost)
                        {
                            WriteBlock(builder, w, key + "_post", pal, PieceNote(piece));
                            models++;
                        }
                    }
                }
                else
                {
                    WriteBlock(builder, BlockWorld(block, 0), key, pal, BlockNote(block));
                    models++;
                }
            }

            for (byte kind = BuildingKind.First; kind <= BuildingKind.Last; kind++)
            {
                int w, h;
                BuildingKind.Footprint(kind, out w, out h);
                string key = WorldArt.BuildingKey(kind);
                WriteBuilding(builder, kind, w, h, key, pal,
                    "Door in the middle of the south side (" + w + " x " + h + " tiles); for even widths, the tile just east of the middle. Used for south doors, and mirrored front to back for north doors.");
                models++;
                if (kind != BuildingKind.Keep)
                {
                    WriteBuilding(builder, kind, h, w, key + "_end", pal,
                        "The same building with its door on a short side, made facing south (" + h + " x " + w + " tiles). Turned to face east, and mirrored for west.");
                    models++;
                }
            }

            WritePalette(pal);
            File.WriteAllText(Folder + "/world.mtl", "# Palette for the Harvest of the Wicked world templates\nnewmtl world\nKd 1 1 1\nmap_Kd world.png\n");
            int grounds = WriteGrounds();
            if (pal.Overflow) Debug.LogWarning("HotW: the template palette ran out of room; some colours were merged.");
            AssetDatabase.Refresh();
            Debug.Log("HotW: exported " + models + " world model templates, " + grounds + " ground textures and a " + pal.Colors.Count + "-colour palette to " + Folder);
        }

        static string PieceNote(int piece)
        {
            switch (piece)
            {
                case WorldArt.PieceEnd: return "Wall end: joins the wall to the north only.";
                case WorldArt.PieceStraight: return "Straight wall: runs north-south.";
                case WorldArt.PieceCorner: return "Wall corner: joins north and east.";
                case WorldArt.PieceTee: return "Wall tee: joins north, east and south.";
                case WorldArt.PieceCross: return "Wall crossing: joins all four sides.";
                default: return "A wall with nothing next to it (post). The plain name is used for any piece that has no model of its own.";
            }
        }

        static string BlockNote(byte block)
        {
            switch (block)
            {
                case BlockType.Door: return "Placed door: runs east-west, with walls to its east and west.";
                case BlockType.Bed: return "Bed: head to the north (against a wall), foot to the south.";
                case BlockType.BuildingDoor: return "Door tile of a building drawn from tiles: the outside is to the south.";
                default: return "One tile.";
            }
        }

        // ------------------------------------------------------------------ worlds to build from

        static ClientWorld MakeWorld(int w, int h, List<BuildingInfo> buildings)
        {
            WorldInitMsg init = new WorldInitMsg();
            init.Width = w;
            init.Height = h;
            init.MainWidth = w;
            init.DayLength = 600f;
            init.NightLength = 300f;
            if (buildings != null) init.Buildings = buildings;
            return new ClientWorld(init);
        }

        /// <summary>A small patch of grass with the block in the middle and walls of the same kind on the joined sides.</summary>
        static ClientWorld BlockWorld(byte block, int joins)
        {
            const int n = 7, c = 3;
            List<BuildingInfo> buildings = new List<BuildingInfo>();
            if (block == BlockType.BuildingDoor)
            {
                BuildingInfo b = new BuildingInfo();
                b.Id = 1;
                b.X = c;
                b.Z = c;
                b.W = 1;
                b.H = 1;
                b.DoorX = c;
                b.DoorZ = c;
                b.OutX = c;
                b.OutZ = c - 1;
                buildings.Add(b);
            }
            ClientWorld w = MakeWorld(n, n, buildings);
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                    w.Map.Set(x, z, GroundType.Grass, BlockType.None, 0);
            w.Map.Set(c, c, GroundType.Grass, block, 0);
            if ((joins & 1) != 0) w.Map.Set(c, c + 1, GroundType.Grass, block, 0);
            if ((joins & 2) != 0) w.Map.Set(c + 1, c, GroundType.Grass, block, 0);
            if ((joins & 4) != 0) w.Map.Set(c, c - 1, GroundType.Grass, block, 0);
            if ((joins & 8) != 0) w.Map.Set(c - 1, c, GroundType.Grass, block, 0);
            if (block == BlockType.Door)
            {
                w.Map.Set(c - 1, c, GroundType.Grass, BlockType.LumberWall, 0);
                w.Map.Set(c + 1, c, GroundType.Grass, BlockType.LumberWall, 0);
            }
            if (block == BlockType.Bed) w.Map.Set(c, c + 1, GroundType.WoodFloor, BlockType.InteriorWall, 0);
            return w;
        }

        static void WriteBlock(ChunkMeshBuilder builder, ClientWorld w, string name, Palette pal, string note)
        {
            GeometryBuffer g = NewBuffer();
            builder.BuildBlockForExport(w, 3, 3, g);
            WriteObj(name, g, new Vector3(3.5f, 0f, 3.5f), pal, note);
        }

        static void WriteBuilding(ChunkMeshBuilder builder, byte kind, int w, int h, string name, Palette pal, string note)
        {
            const int m = 2;
            BuildingInfo b = new BuildingInfo();
            b.Id = 1;
            b.Kind = kind;
            b.X = m;
            b.Z = m;
            b.W = w;
            b.H = h;
            b.DoorX = m + w / 2;
            b.DoorZ = m;
            b.OutX = b.DoorX;
            b.OutZ = m - 1;
            b.MaxHp = 1000;
            b.Hp = 1000;
            ClientWorld world = MakeWorld(w + m * 2, h + m * 2, new List<BuildingInfo> { b });
            for (int z = 0; z < h + m * 2; z++)
                for (int x = 0; x < w + m * 2; x++)
                    world.Map.Set(x, z, GroundType.Grass, BlockType.None, 0);
            for (int z = b.Z; z < b.Z + h; z++)
                for (int x = b.X; x < b.X + w; x++)
                    world.Map.Set(x, z, GroundType.Stone, x == b.DoorX && z == b.DoorZ ? BlockType.BuildingDoor : BlockType.BuildingWall, 0);
            GeometryBuffer g = NewBuffer();
            for (int z = b.Z; z < b.Z + h; z++)
                for (int x = b.X; x < b.X + w; x++)
                    builder.BuildBlockForExport(world, x, z, g);
            g.PenPlaceholder();
            BuildingRenderer.Roof(g, b);
            WriteObj(name, g, new Vector3(b.X + w * 0.5f, 0f, b.Z + h * 0.5f), pal, note);
        }

        static GeometryBuffer NewBuffer()
        {
            GeometryBuffer g = new GeometryBuffer();
            g.Textured = false;
            g.Unshaded = true;
            return g;
        }

        // ------------------------------------------------------------------ files

        /// <summary>
        /// Writes Wavefront OBJ. OBJ is right-handed, so x is negated (modelling programs and Unity's own importer
        /// both convert it back), with one flat normal per face and palette texture coordinates.
        /// </summary>
        static void WriteObj(string name, GeometryBuffer g, Vector3 origin, Palette pal, string note)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# Harvest of the Wicked world model template: ").Append(name).Append('\n');
            sb.Append("# ").Append(note).Append('\n');
            sb.Append("# 1 unit = 1 tile. Origin: the centre of the tile (or of the building's footprint) on the ground. North is +z in the game.\n");
            sb.Append("mtllib world.mtl\nusemtl world\n");
            int n = g.PartVertexCount(0);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = g.PartVertex(0, i) - origin;
                sb.Append("v ").Append(F(-p.x)).Append(' ').Append(F(p.y)).Append(' ').Append(F(p.z)).Append('\n');
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 uv = Palette.Uv(pal.IndexOf(g.PartColor(0, i)));
                sb.Append("vt ").Append(F(uv.x)).Append(' ').Append(F(uv.y)).Append('\n');
            }
            List<int> t = g.PartTriangles(0);
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                Vector3 a = g.PartVertex(0, t[i]), b = g.PartVertex(0, t[i + 1]), c = g.PartVertex(0, t[i + 2]);
                Vector3 nr = Vector3.Cross(b - a, c - a).normalized;
                sb.Append("vn ").Append(F(-nr.x)).Append(' ').Append(F(nr.y)).Append(' ').Append(F(nr.z)).Append('\n');
            }
            sb.Append("s off\n");
            // With x negated, each triangle is listed the other way round: counter-clockwise seen from the front, as
            // OBJ expects (Unity's importer then turns it back).
            for (int i = 0, f = 1; i + 2 < t.Count; i += 3, f++)
            {
                sb.Append("f");
                for (int k = 0; k < 3; k++)
                {
                    int v = t[i + (k == 0 ? 0 : 3 - k)] + 1;
                    sb.Append(' ').Append(v).Append('/').Append(v).Append('/').Append(f);
                }
                sb.Append('\n');
            }
            File.WriteAllText(Folder + "/" + name + ".obj", sb.ToString());
        }

        static string F(float v)
        {
            return v.ToString("0.#####", Inv);
        }

        static void WritePalette(Palette pal)
        {
            Texture2D tex = new Texture2D(PaletteSize, PaletteSize, TextureFormat.RGBA32, false);
            Texture2D mask = new Texture2D(PaletteSize, PaletteSize, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[PaletteSize * PaletteSize];
            Color32[] mpx = new Color32[px.Length];
            bool glow = false;
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = i < pal.Colors.Count ? pal.Colors[i] : new Color32(255, 0, 255, 255);
                bool g = i < pal.Glow.Count && pal.Glow[i];
                mpx[i] = g ? new Color32(0, 255, 0, 255) : new Color32(0, 0, 0, 255);
                glow |= g;
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Folder + "/world.png", tex.EncodeToPNG());
            if (glow)
            {
                mask.SetPixels32(mpx);
                mask.Apply();
                File.WriteAllBytes(Folder + "/world_mask.png", mask.EncodeToPNG());
            }
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(mask);
        }

        /// <summary>Each ground as 2 x 2 tiles at 32 pixels per tile, coloured like the placeholder; and the edge noise.</summary>
        static int WriteGrounds()
        {
            int count = 0;
            const int ppt = WorldGround.DefaultPixelsPerTile, size = ppt * 2;
            for (int g = 1; g < GroundType.Count; g++)
            {
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color32[] px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Color c = TilePalette.GroundAt((byte)g, x / ppt, y / ppt);
                        float grain = 0.96f + MathUtil.Hash01(211u, x, y) * 0.08f;
                        px[y * size + x] = new Color(c.r * grain, c.g * grain, c.b * grain, 1f);
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                File.WriteAllBytes(Folder + "/ground_" + WorldArt.GroundKey((byte)g) + ".png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                count++;
            }
            // The built-in edge noise covers 4 tiles with 64 pixels: written at 128 pixels so 32 pixels per tile keeps that size.
            Texture2D blend = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            Texture2D noise = WorldArtNoise();
            Color32[] src = noise.GetPixels32();
            Color32[] dst = new Color32[128 * 128];
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                    dst[y * 128 + x] = src[(y / 2) * 64 + x / 2];
            blend.SetPixels32(dst);
            blend.Apply();
            File.WriteAllBytes(Folder + "/ground_blend.png", blend.EncodeToPNG());
            Object.DestroyImmediate(blend);
            Object.DestroyImmediate(noise);
            return count + 1;
        }

        static Texture2D WorldArtNoise()
        {
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float v = 0.65f * Noise(x, y, 8, 131u) + 0.35f * Noise(x, y, 16, 137u);
                    byte b = (byte)(Mathf.Clamp01(v) * 255f);
                    px[y * n + x] = new Color32(b, b, b, 255);
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static float Noise(int x, int y, int cells, uint seed)
        {
            const int n = 64;
            float fx = x * cells / (float)n, fy = y * cells / (float)n;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float a = MathUtil.Hash01(seed, x0 % cells, y0 % cells);
            float b = MathUtil.Hash01(seed, (x0 + 1) % cells, y0 % cells);
            float c = MathUtil.Hash01(seed, x0 % cells, (y0 + 1) % cells);
            float d = MathUtil.Hash01(seed, (x0 + 1) % cells, (y0 + 1) % cells);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }
    }
}
