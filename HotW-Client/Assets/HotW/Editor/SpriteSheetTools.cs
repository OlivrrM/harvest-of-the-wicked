using System.Collections.Generic;
using System.IO;
using HotW.Client;
using HotW.Shared;
using UnityEditor;
using UnityEngine;

namespace HotW.EditorTools
{
    /// <summary>
    /// Art pipeline.
    ///
    /// HotW > Art > Export Placeholder Sprite Sheets writes every placeholder sheet as a PNG template to
    /// Assets/HotW/Art/Templates. Paint over a copy and drop it into Assets/HotW/Art/Sheets.
    ///
    /// Any PNG in Assets/HotW/Art/Sheets is imported automatically:
    ///  * Rows top to bottom: Stand, Walk, Firearm, Melee, Orb, [Dash, Cast]  (5 or 7 rows).
    ///  * Each row holds 2 frames. Directional sheets (file name starts with "player" or ends with "_dir")
    ///    hold 8 columns: Down0 Down1 Up0 Up1 Left0 Left1 Right0 Right1.
    ///  * The file name (minus "_dir") is the sprite key, e.g. "rat", "guard_2" (faction 2 variant), "player_1".
    ///  * Cells are sliced evenly, pivot at the bottom centre, pixels-per-unit = cell height (one cell = one tile tall).
    ///  * A SpriteSet asset with the same name is created/updated in Assets/HotW/Resources/HotW/SpriteSets,
    ///    where the game loads it. Timing values on that asset can be tuned in the inspector; re-importing
    ///    the PNG keeps them.
    ///  * Clothing masks: "name_mask.png" next to a sheet, same size and layout. Red pixels are clothing,
    ///    which armour tints; in every cell one or two green pixels sit just above the top centre of the head,
    ///    where hats are drawn. Everything else black.
    ///  * Unarmoured sheets: "player_1_unarmoured.png" next to "player_1.png", the same size and layout, is drawn
    ///    while no armour is worn. The main sheet's clothing is then white, and armour dyes it (multiplies it by
    ///    the armour's colour). Hats and the mask always come from the main sheet.
    ///  * Hats: "hat_melee_3.png" (the item's art key, see /items): one row of 4 square cells, Down, Up, Left,
    ///    Right, each as big as a character cell. The point that sits on the head is the middle of the cell's
    ///    width, a quarter of the way up from its bottom.
    /// </summary>
    public sealed class SpriteSheetTools : AssetPostprocessor
    {
        public const string SheetFolder = "Assets/HotW/Art/Sheets";
        public const string TemplateFolder = "Assets/HotW/Art/Templates";
        public const string SetFolder = "Assets/HotW/Resources/HotW/SpriteSets";

        // ------------------------------------------------------------------ export templates

        [MenuItem("HotW/Art/Export Placeholder Sprite Sheets", false, 40)]
        public static void ExportPlaceholders()
        {
            Directory.CreateDirectory(TemplateFolder);
            Directory.CreateDirectory(SheetFolder);
            HashSet<string> done = new HashSet<string>();
            int count = 0;
            foreach (EntityTypeDef def in EntityTypes.All)
            {
                if (def == null || string.IsNullOrEmpty(def.SpriteKey)) continue;
                bool directional = def.Kind == EntityKind.Player;
                if (def.FactionVariant)
                {
                    for (int f = FactionId.FirstPlayable; f <= FactionId.LastPlayable; f++)
                        if (Export(def.SpriteKey + "_" + f, def.SpriteKey, f, directional, done)) count++;
                }
                else if (Export(def.SpriteKey, def.SpriteKey, def.Faction, directional, done)) count++;
            }
            foreach (ItemDef item in Items.All)
            {
                if (item == null || item.Category != ItemCategory.Hat || string.IsNullOrEmpty(item.ArtKey)) continue;
                if (!done.Add(item.ArtKey)) continue;
                Texture2D tex = PlaceholderArt.BuildHatSheet(item);
                File.WriteAllBytes(Path.Combine(TemplateFolder, item.ArtKey + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                count++;
            }
            AssetDatabase.Refresh();
            Debug.Log("HotW: exported " + count + " placeholder sheet(s) to " + TemplateFolder);
        }

        static bool Export(string fileKey, string key, int faction, bool directional, HashSet<string> done)
        {
            if (!done.Add(fileKey)) return false;
            Texture2D tex = PlaceholderArt.BuildSheet(key, faction, directional);
            string name = fileKey + (directional && !fileKey.StartsWith("player") ? "_dir" : "");
            File.WriteAllBytes(Path.Combine(TemplateFolder, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            if (directional)
            {
                Texture2D mask = PlaceholderArt.BuildMask(key, faction, directional);
                File.WriteAllBytes(Path.Combine(TemplateFolder, name + MaskSuffix + ".png"), mask.EncodeToPNG());
                Object.DestroyImmediate(mask);
            }
            return true;
        }

        [MenuItem("HotW/Art/Reimport Sprite Sheets", false, 41)]
        public static void ReimportAll()
        {
            if (!Directory.Exists(SheetFolder)) return;
            foreach (string file in Directory.GetFiles(SheetFolder, "*.png"))
                AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
        }

        // ------------------------------------------------------------------ import

        static bool IsSheet(string path)
        {
            return path.Replace('\\', '/').StartsWith(SheetFolder + "/") && path.ToLowerInvariant().EndsWith(".png");
        }

        public const string MaskSuffix = "_mask";

        static bool IsMask(string name)
        {
            return name.ToLowerInvariant().EndsWith(MaskSuffix);
        }

        static bool IsHat(string name)
        {
            return name.ToLowerInvariant().StartsWith("hat_");
        }

        static bool IsDirectional(string name)
        {
            string n = name.ToLowerInvariant();
            return n.StartsWith("player") || n.EndsWith("_dir");
        }

        static string KeyOf(string name)
        {
            string n = name.ToLowerInvariant();
            return n.EndsWith("_dir") ? n.Substring(0, n.Length - 4) : n;
        }

        struct Layout
        {
            public int Cols, Rows, CellW, CellH, Width, Height;
        }

        static Layout LayoutFor(string name, int width, int height)
        {
            Layout l = new Layout();
            l.Width = width;
            l.Height = height;
            if (IsHat(name))
            {
                l.Cols = 4;
                l.Rows = 1;
                l.CellW = Mathf.Max(1, width / 4);
                l.CellH = height;
                return l;
            }
            l.Cols = IsDirectional(name) ? 8 : 2;
            l.CellW = Mathf.Max(1, width / l.Cols);
            // 5 rows normally; 7 when the optional Dash and Cast rows are present.
            float rows = height / (float)l.CellW;
            l.Rows = height % 7 == 0 && (height % 5 != 0 || rows > 6f) ? 7 : 5;
            l.CellH = Mathf.Max(1, height / l.Rows);
            return l;
        }

        /// <summary>Reads width and height straight from the PNG header (the texture is not loaded yet).</summary>
        static bool PngSize(string path, out int w, out int h)
        {
            w = h = 0;
            try
            {
                using (FileStream fs = File.OpenRead(path))
                {
                    byte[] b = new byte[24];
                    if (fs.Read(b, 0, 24) < 24) return false;
                    w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
                    h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                    return w > 0 && h > 0;
                }
            }
            catch (IOException)
            {
                return false;
            }
        }

        void OnPreprocessTexture()
        {
            if (!IsSheet(assetPath)) return;
            int w, h;
            if (!PngSize(assetPath, out w, out h)) return;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            TextureImporter ti = (TextureImporter)assetImporter;
            if (IsMask(name))
            {
                // A plain texture sampled pixel for pixel alongside the sheet.
                ti.textureType = TextureImporterType.Advanced;
                ti.spriteImportMode = SpriteImportMode.None;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureFormat = TextureImporterFormat.AutomaticTruecolor;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.alphaIsTransparency = false;
                ti.linearTexture = true;
                ti.isReadable = false;
                ti.maxTextureSize = 4096;
                return;
            }
            Layout l = LayoutFor(name, w, h);
            bool hat = IsHat(name);

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureFormat = TextureImporterFormat.AutomaticTruecolor;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.spritePixelsPerUnit = l.CellH;
            ti.maxTextureSize = 4096;

            List<SpriteMetaData> metas = new List<SpriteMetaData>();
            for (int row = 0; row < l.Rows; row++)
            {
                for (int col = 0; col < l.Cols; col++)
                {
                    SpriteMetaData m = new SpriteMetaData();
                    m.name = name + "_r" + row + "_c" + col;
                    m.rect = new Rect(col * l.CellW, l.Height - (row + 1) * l.CellH, l.CellW, l.CellH);
                    m.alignment = (int)SpriteAlignment.Custom;
                    m.pivot = hat ? new Vector2(PlaceholderArt.HatPivotX, PlaceholderArt.HatPivotY) : new Vector2(0.5f, 1f / l.CellH);
                    metas.Add(m);
                }
            }
            ti.spritesheet = metas.ToArray();
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
            {
                if (!IsSheet(path)) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                if (IsMask(name))
                {
                    // Re-link the sheet the mask belongs to.
                    string sheet = Path.GetDirectoryName(path).Replace('\\', '/') + "/" + name.Substring(0, name.Length - MaskSuffix.Length) + ".png";
                    if (File.Exists(sheet)) BuildSet(sheet);
                    continue;
                }
                BuildSet(path);
            }
        }

        static void BuildSet(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            int w, h;
            if (!PngSize(path, out w, out h)) return;
            Layout l = LayoutFor(name, w, h);

            Dictionary<string, Sprite> byName = new Dictionary<string, Sprite>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                Sprite s = o as Sprite;
                if (s != null) byName[s.name] = s;
            }
            if (byName.Count == 0) return;

            // Load the pixels separately to find empty cells (the imported texture is not readable).
            Texture2D pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool havePixels = pixels.LoadImage(File.ReadAllBytes(path)) && pixels.width == l.Width && pixels.height == l.Height;
            Color32[] px = havePixels ? pixels.GetPixels32() : null;

            Directory.CreateDirectory(SetFolder);
            string setPath = SetFolder + "/" + name + ".asset";
            SpriteSet set = AssetDatabase.LoadAssetAtPath<SpriteSet>(setPath);
            bool create = set == null;
            if (create) set = ScriptableObject.CreateInstance<SpriteSet>();
            set.Key = KeyOf(name);
            set.Directional = IsDirectional(name) || IsHat(name);

            for (int row = 0; row < SpriteSet.RowCount; row++)
            {
                if (row >= l.Rows)
                {
                    set.SetRow(row, new Sprite[0]);
                    continue;
                }
                Sprite[] sprites = new Sprite[l.Cols];
                bool any = false;
                for (int col = 0; col < l.Cols; col++)
                {
                    Sprite s;
                    byName.TryGetValue(name + "_r" + row + "_c" + col, out s);
                    if (s != null && havePixels && CellEmpty(px, l, row, col)) s = null;
                    sprites[col] = s;
                    any |= s != null;
                }
                set.SetRow(row, any ? sprites : new Sprite[0]);
            }
            Object.DestroyImmediate(pixels);
            LinkMask(path, name, l, set);

            if (create) AssetDatabase.CreateAsset(set, setPath);
            else EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            string note = IsUnarmoured(name) ? CheckUnarmoured(path, name, l) : "";
            Debug.Log("HotW: sprite set '" + set.Key + "' updated from " + path + " (" + l.Cols + "x" + l.Rows + " cells of " + l.CellW + "x" + l.CellH + ")" + note);
        }

        static bool IsUnarmoured(string name)
        {
            return name.ToLowerInvariant().EndsWith(SpriteLibrary.UnarmouredSuffix);
        }

        /// <summary>An unarmoured sheet must match its main sheet, cell for cell; warns when it can't.</summary>
        static string CheckUnarmoured(string path, string name, Layout l)
        {
            string main = Path.GetDirectoryName(path).Replace('\\', '/') + "/" + name.Substring(0, name.Length - SpriteLibrary.UnarmouredSuffix.Length) + ".png";
            int w, h;
            if (!File.Exists(main) || !PngSize(main, out w, out h))
            {
                Debug.LogWarning("HotW: " + path + " is drawn while no armour is worn, but its main sheet " + main + " is missing");
                return "";
            }
            if (w != l.Width || h != l.Height)
                Debug.LogWarning("HotW: " + path + " must be the same size as " + main + " (" + w + "x" + h + ")");
            return ", shown while no armour is worn";
        }

        /// <summary>Attaches name_mask.png (if present) and reads the head anchors from its green pixels.</summary>
        static void LinkMask(string sheetPath, string name, Layout l, SpriteSet set)
        {
            string maskPath = Path.GetDirectoryName(sheetPath).Replace('\\', '/') + "/" + name + MaskSuffix + ".png";
            set.Mask = null;
            set.HeadAnchors = new Vector2[0];
            set.AnchorColumns = l.Cols;
            if (IsHat(name) || !File.Exists(maskPath)) return;
            Texture2D pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (pixels.LoadImage(File.ReadAllBytes(maskPath)) && pixels.width == l.Width && pixels.height == l.Height)
            {
                set.Mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
                set.HeadAnchors = SpriteSet.AnchorsFromMask(pixels.GetPixels32(), l.Width, l.Height, l.Cols, l.Rows);
            }
            else
            {
                Debug.LogWarning("HotW: " + maskPath + " must be the same size as " + sheetPath + " (" + l.Width + "x" + l.Height + ")");
            }
            Object.DestroyImmediate(pixels);
        }

        static bool CellEmpty(Color32[] px, Layout l, int row, int col)
        {
            int y0 = l.Height - (row + 1) * l.CellH;
            for (int y = y0; y < y0 + l.CellH; y++)
                for (int x = col * l.CellW; x < (col + 1) * l.CellW; x++)
                    if (px[y * l.Width + x].a > 8) return false;
            return true;
        }
    }
}
