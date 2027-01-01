using System.Collections.Generic;
using System.IO;
using HotW.Client;
using UnityEditor;
using UnityEngine;

namespace HotW.EditorTools
{
    /// <summary>
    /// World art pipeline: models for blocks and buildings, and ground textures (see the README's Art section).
    ///
    /// Save files in Assets/HotW/Art/World (subfolders are fine; file names must be unique):
    ///  * Models (FBX, OBJ...): named after what they are, e.g. tree.fbx, basewall_corner.fbx, building_medic.fbx.
    ///    Each is baked into a WorldModel asset in Resources/HotW/WorldArt/Models, which the game loads. Its
    ///    Scale, Offset, Quarter Turns, Turn and Sun Shading settings survive re-importing.
    ///  * Model textures: name.png for name.fbx. Without one, the name is shortened one "_part" at a time
    ///    (basewall_corner_2 -> basewall_corner -> basewall), and then world.png, a texture page shared by all.
    ///    name_mask.png beside a texture: red shows the owning faction's colour, green glows in the dark.
    ///  * Ground textures: ground_grass.png and so on, baked into WorldGround assets in
    ///    Resources/HotW/WorldArt/Ground. ground_blend.png shapes the ragged edges between grounds.
    ///  * Wall surfaces: stonewall.png (or crackedwall, metalwall, ruinwall, hedge.png) is also baked into a
    ///    WorldGround asset in Resources/HotW/WorldArt/Surfaces: the texture that wall's faces repeat across when
    ///    the game shapes it (always for rock; for the others only while they have no models).
    /// Textures are imported pixel for pixel (point filtering, no mipmaps or compression) and kept readable so
    /// the game can pack them into one atlas.
    /// </summary>
    public sealed class WorldArtTools : AssetPostprocessor
    {
        public const string ArtFolder = "Assets/HotW/Art/World";
        public const string ModelSetFolder = "Assets/HotW/Resources/HotW/WorldArt/Models";
        public const string GroundSetFolder = "Assets/HotW/Resources/HotW/WorldArt/Ground";
        public const string SurfaceSetFolder = "Assets/HotW/Resources/HotW/WorldArt/Surfaces";
        const string MaskSuffix = "_mask";
        const string GroundPrefix = "ground_";
        static readonly string[] ModelExtensions = { ".fbx", ".obj", ".dae", ".3ds", ".dxf", ".blend" };
        static readonly string[] TextureExtensions = { ".png", ".tga", ".psd", ".jpg", ".jpeg", ".bmp" };

        [MenuItem("HotW/Art/Reimport World Art", false, 46)]
        public static void ReimportAll()
        {
            if (!Directory.Exists(ArtFolder)) return;
            foreach (string file in Directory.GetFiles(ArtFolder, "*", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                if (IsModel(path) || IsTexture(path)) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        // The atlas packer can change UVs on existing fixtures when a single new prop is added.
        [MenuItem("HotW/Art/Reimport West Wood Works", false, 47)]
        public static void ReimportWorks()
        {
            foreach (string file in Directory.GetFiles(ArtFolder + "/WestWood/Joinery", "works*.obj"))
            {
                string path = file.Replace('\\', '/');
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                BakeModel(path);
            }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ classification

        static bool InArt(string path)
        {
            return path.Replace('\\', '/').StartsWith(ArtFolder + "/");
        }

        static bool HasExtension(string path, string[] extensions)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            for (int i = 0; i < extensions.Length; i++)
                if (ext == extensions[i]) return true;
            return false;
        }

        static bool IsModel(string path)
        {
            return InArt(path) && HasExtension(path, ModelExtensions);
        }

        static bool IsTexture(string path)
        {
            return InArt(path) && HasExtension(path, TextureExtensions);
        }

        static string NameOf(string path)
        {
            return Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        }

        static bool IsGround(string path)
        {
            string n = NameOf(path);
            return IsTexture(path) && n.StartsWith(GroundPrefix) && !n.EndsWith(MaskSuffix);
        }

        /// <summary>A texture named after a wall the game can shape (stonewall.png...): that wall's surface.</summary>
        static bool IsSurface(string path)
        {
            if (!IsTexture(path)) return false;
            int block = WorldArt.BlockOf(NameOf(path));
            return block > 0 && WorldArt.ShapedWall((byte)block);
        }

        // ------------------------------------------------------------------ import settings

        /// <summary>Exported templates get the same import settings (pixel-sharp, no material files) but are never baked.</summary>
        static bool InTemplates(string path)
        {
            return path.Replace('\\', '/').StartsWith(WorldTemplates.Folder + "/");
        }

        void OnPreprocessTexture()
        {
            if (assetPath.Replace('\\', '/').StartsWith("Assets/HotW/Resources/HotW/Effects/"))
            {
                // Flame sprite sheets (see FireSprites) and the water's animation sheet (WorldArt.LoadWater): pixel for
                // pixel, whole, uncompressed.
                TextureImporter fi = (TextureImporter)assetImporter;
                fi.textureType = TextureImporterType.Advanced;
                fi.spriteImportMode = SpriteImportMode.None;
                // Filter attack indicators only. World particles keep the same crisp texels as the terrain.
                bool combat = assetPath.EndsWith("/combat.png") || assetPath.EndsWith("/wild_melee.png") || assetPath.EndsWith("/melee_tell.png");
                fi.filterMode = combat ? FilterMode.Bilinear : FilterMode.Point;
                fi.mipmapEnabled = combat;
                fi.wrapMode = TextureWrapMode.Clamp;
                fi.textureFormat = TextureImporterFormat.AutomaticTruecolor;
                fi.npotScale = TextureImporterNPOTScale.None;
                fi.alphaIsTransparency = false;
                fi.isReadable = false;
                fi.anisoLevel = 0;
                fi.maxTextureSize = 1024;
                return;
            }
            if (!InArt(assetPath) && !InTemplates(assetPath)) return;
            TextureImporter ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Advanced;
            ti.spriteImportMode = SpriteImportMode.None;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.textureFormat = TextureImporterFormat.AutomaticTruecolor;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = false;
            ti.isReadable = true;
            ti.anisoLevel = 0;
            ti.maxTextureSize = 4096;
        }

        void OnPreprocessModel()
        {
            if (!InArt(assetPath) && !InTemplates(assetPath)) return;
            ModelImporter mi = (ModelImporter)assetImporter;
            mi.importMaterials = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.isReadable = true;
            mi.importNormals = ModelImporterNormals.Import;
            mi.optimizeMesh = false;
            mi.generateSecondaryUV = false;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool textures = false;
            bool changed = false;
            foreach (string p in deleted) changed |= Forget(p, ref textures);
            foreach (string p in movedFrom) changed |= Forget(p, ref textures);
            List<string> all = new List<string>(imported);
            all.AddRange(moved);
            foreach (string p in all)
            {
                if (IsModel(p))
                {
                    BakeModel(p);
                    changed = true;
                }
                else if (IsGround(p))
                {
                    BakeGround(p);
                    textures = true;
                    changed = true;
                }
                else if (IsSurface(p))
                {
                    // Also a model texture (crackedwall.png textures crackedwall_*.obj), so models are relinked too.
                    BakeSurface(p);
                    textures = true;
                    changed = true;
                }
                else if (IsTexture(p))
                {
                    textures = true;
                }
            }
            if (textures) RelinkAll();
            if (changed || textures) AssetDatabase.SaveAssets();
        }

        /// <summary>Removes the asset made from a deleted file. Returns true when something changed.</summary>
        static bool Forget(string path, ref bool textures)
        {
            if (IsModel(path))
            {
                string asset = ModelSetFolder + "/" + NameOf(path) + ".asset";
                if (File.Exists(asset)) AssetDatabase.DeleteAsset(asset);
                return true;
            }
            if (IsGround(path))
            {
                string asset = GroundSetFolder + "/" + NameOf(path).Substring(GroundPrefix.Length) + ".asset";
                if (File.Exists(asset)) AssetDatabase.DeleteAsset(asset);
                textures = true;
                return true;
            }
            if (IsSurface(path))
            {
                string asset = SurfaceSetFolder + "/" + NameOf(path) + ".asset";
                if (File.Exists(asset)) AssetDatabase.DeleteAsset(asset);
                textures = true;
                return true;
            }
            if (IsTexture(path))
            {
                textures = true;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ models

        static void BakeModel(string path)
        {
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root == null)
            {
                Debug.LogWarning("HotW: could not load the world model " + path);
                return;
            }
            string key = NameOf(path);
            List<Vector3> pos = new List<Vector3>();
            List<Vector3> nrm = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color32> col = new List<Color32>();
            List<int> tri = new List<int>();
            bool anyColour = false;

            // Keep the root's own turn and scale (a Blender export stands up through it) but not its position.
            Transform rt = root.transform;
            Matrix4x4 fix = Matrix4x4.TRS(Vector3.zero, rt.localRotation, rt.localScale) * rt.worldToLocalMatrix;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null) continue;
                Matrix4x4 m = fix * mf.transform.localToWorldMatrix;
                bool flip = m.determinant < 0f;
                Vector3[] v = mesh.vertices;
                Vector3[] n = mesh.normals;
                Vector2[] u = mesh.uv;
                Color32[] c = mesh.colors32;
                int start = pos.Count;
                for (int i = 0; i < v.Length; i++)
                {
                    pos.Add(m.MultiplyPoint3x4(v[i]));
                    nrm.Add(n != null && n.Length == v.Length ? m.MultiplyVector(n[i]).normalized : Vector3.up);
                    uv.Add(u != null && u.Length == v.Length ? u[i] : Vector2.zero);
                    if (c != null && c.Length == v.Length)
                    {
                        col.Add(c[i]);
                        anyColour = true;
                    }
                    else
                    {
                        col.Add(new Color32(255, 255, 255, 255));
                    }
                }
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    int[] t = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        tri.Add(start + t[i]);
                        tri.Add(start + (flip ? t[i + 2] : t[i + 1]));
                        tri.Add(start + (flip ? t[i + 1] : t[i + 2]));
                    }
                }
            }
            if (root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0)
                Debug.LogWarning("HotW: " + path + " has skinned meshes; world models are static, so those parts are left out.");
            if (pos.Count == 0 || tri.Count == 0)
            {
                Debug.LogWarning("HotW: " + path + " has no meshes to use as a world model.");
                return;
            }

            Directory.CreateDirectory(ModelSetFolder);
            string assetPath = ModelSetFolder + "/" + key + ".asset";
            WorldModel w = AssetDatabase.LoadAssetAtPath<WorldModel>(assetPath);
            bool create = w == null;
            if (create) w = ScriptableObject.CreateInstance<WorldModel>();
            w.Key = key;
            w.Positions = pos.ToArray();
            w.Normals = nrm.ToArray();
            w.Uvs = uv.ToArray();
            w.Colors = anyColour ? col.ToArray() : new Color32[0];
            w.Triangles = tri.ToArray();
            Vector3 min = pos[0], max = pos[0];
            for (int i = 1; i < pos.Count; i++)
            {
                min = Vector3.Min(min, pos[i]);
                max = Vector3.Max(max, pos[i]);
            }
            w.BoundsMin = min;
            w.BoundsMax = max;
            BakeHeights(w, pos, tri);
            LinkTextures(w, TextureIndex());

            if (create) AssetDatabase.CreateAsset(w, assetPath);
            else EditorUtility.SetDirty(w);
            Vector3 size = max - min;
            Debug.Log("HotW: world model '" + key + "' baked from " + path + ": " + pos.Count + " vertices, " + tri.Count / 3 + " triangles, " +
                      size.x.ToString("0.##") + " x " + size.y.ToString("0.##") + " x " + size.z.ToString("0.##") + " tiles (x by height by z), texture " +
                      (w.Texture != null ? w.Texture.name : "none") + (w.Mask != null ? " with mask" : "") + ".");
            if (SizeLooksWrong(size)) Debug.LogWarning("HotW: '" + key + "' is " + size.x.ToString("0.#") + " x " + size.z.ToString("0.#") + " tiles across. 1 model unit should be 1 tile; set its Scale if it came in too big or too small.");
        }

        static bool SizeLooksWrong(Vector3 size)
        {
            float across = Mathf.Max(size.x, size.z);
            return across > 40f || (across < 0.05f && size.y < 0.05f);
        }

        /// <summary>The top surface height over a grid covering the model, sampled across every triangle.</summary>
        static void BakeHeights(WorldModel w, List<Vector3> pos, List<int> tri)
        {
            const float cell = WorldModel.HeightCell;
            Vector3 min = w.BoundsMin, max = w.BoundsMax;
            int cols = Mathf.Clamp(Mathf.CeilToInt((max.x - min.x) / cell), 1, 512);
            int rows = Mathf.Clamp(Mathf.CeilToInt((max.z - min.z) / cell), 1, 512);
            float[] h = new float[cols * rows];
            for (int i = 0; i < h.Length; i++) h[i] = float.MinValue;
            for (int t = 0; t + 2 < tri.Count; t += 3)
            {
                Vector3 a = pos[tri[t]], b = pos[tri[t + 1]], c = pos[tri[t + 2]];
                float edge = Mathf.Max(Vector3.Distance(a, b), Mathf.Max(Vector3.Distance(b, c), Vector3.Distance(c, a)));
                int steps = Mathf.Clamp(Mathf.CeilToInt(edge / (cell * 0.5f)), 1, 160);
                for (int i = 0; i <= steps; i++)
                {
                    for (int j = 0; j <= steps - i; j++)
                    {
                        Vector3 p = a + (b - a) * (i / (float)steps) + (c - a) * (j / (float)steps);
                        int cx = Mathf.Clamp(Mathf.FloorToInt((p.x - min.x) / cell), 0, cols - 1);
                        int cz = Mathf.Clamp(Mathf.FloorToInt((p.z - min.z) / cell), 0, rows - 1);
                        int k = cz * cols + cx;
                        if (p.y > h[k]) h[k] = p.y;
                    }
                }
            }
            // Cells no triangle passed over take their neighbours' height.
            for (int pass = 0; pass < 8; pass++)
            {
                bool any = false;
                for (int z = 0; z < rows; z++)
                {
                    for (int x = 0; x < cols; x++)
                    {
                        if (h[z * cols + x] != float.MinValue) continue;
                        float best = float.MinValue;
                        if (x > 0) best = Mathf.Max(best, h[z * cols + x - 1]);
                        if (x < cols - 1) best = Mathf.Max(best, h[z * cols + x + 1]);
                        if (z > 0) best = Mathf.Max(best, h[(z - 1) * cols + x]);
                        if (z < rows - 1) best = Mathf.Max(best, h[(z + 1) * cols + x]);
                        if (best != float.MinValue) h[z * cols + x] = best;
                        else any = true;
                    }
                }
                if (!any) break;
            }
            for (int i = 0; i < h.Length; i++)
                if (h[i] == float.MinValue) h[i] = max.y;
            w.Heights = h;
            w.HeightCols = cols;
            w.HeightRows = rows;
        }

        // ------------------------------------------------------------------ textures

        /// <summary>Every texture in the art folder by lower-case name.</summary>
        static Dictionary<string, string> TextureIndex()
        {
            Dictionary<string, string> index = new Dictionary<string, string>();
            if (!Directory.Exists(ArtFolder)) return index;
            foreach (string file in Directory.GetFiles(ArtFolder, "*", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                if (!IsTexture(path)) continue;
                string name = NameOf(path);
                if (!index.ContainsKey(name)) index[name] = path;
            }
            return index;
        }

        /// <summary>Finds a model's texture: its own name, then shorter names, then world.png; and the texture's mask.</summary>
        static void LinkTextures(WorldModel w, Dictionary<string, string> index)
        {
            w.Texture = null;
            w.Mask = null;
            string name = w.Key;
            while (!string.IsNullOrEmpty(name))
            {
                if (Link(w, name, index)) return;
                int cut = name.LastIndexOf('_');
                if (cut <= 0) break;
                name = name.Substring(0, cut);
            }
            Link(w, "world", index);
        }

        static bool Link(WorldModel w, string name, Dictionary<string, string> index)
        {
            string path;
            if (name.EndsWith(MaskSuffix) || name.StartsWith(GroundPrefix) || !index.TryGetValue(name, out path)) return false;
            w.Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            string maskPath;
            if (index.TryGetValue(name + MaskSuffix, out maskPath)) w.Mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            return w.Texture != null;
        }

        /// <summary>Re-finds every model's texture after textures were added, changed or removed.</summary>
        static void RelinkAll()
        {
            if (!Directory.Exists(ModelSetFolder)) return;
            Dictionary<string, string> index = TextureIndex();
            foreach (string guid in AssetDatabase.FindAssets("t:WorldModel", new[] { ModelSetFolder }))
            {
                WorldModel w = AssetDatabase.LoadAssetAtPath<WorldModel>(AssetDatabase.GUIDToAssetPath(guid));
                if (w == null) continue;
                Texture2D tex = w.Texture, mask = w.Mask;
                LinkTextures(w, index);
                if (tex != w.Texture || mask != w.Mask) EditorUtility.SetDirty(w);
            }
        }

        // ------------------------------------------------------------------ ground

        static void BakeGround(string path)
        {
            string key = NameOf(path).Substring(GroundPrefix.Length);
            int type = WorldArt.GroundOf(key);
            if (key != "blend" && type <= 0)
            {
                Debug.LogWarning("HotW: " + path + ": '" + key + "' is not a ground. Use grass, dirt, sand, snow, ash, mud, blight, stone, woodfloor, water, road, lawn or blend.");
                return;
            }
            Directory.CreateDirectory(GroundSetFolder);
            string assetPath = GroundSetFolder + "/" + key + ".asset";
            WorldGround g = AssetDatabase.LoadAssetAtPath<WorldGround>(assetPath);
            bool create = g == null;
            if (create)
            {
                g = ScriptableObject.CreateInstance<WorldGround>();
                g.Priority = type > 0 ? WorldArt.DefaultPriority(type) : 0;
                g.BlendEdges = type > 0 && WorldArt.DefaultBlend(type);
            }
            g.Key = key;
            g.Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (create) AssetDatabase.CreateAsset(g, assetPath);
            else EditorUtility.SetDirty(g);
            Debug.Log("HotW: ground '" + key + "' from " + path + (g.Texture != null ? " (" + g.Texture.width + "x" + g.Texture.height + ", " + g.Tiles.ToString("0.##") + " tiles across)" : ""));
        }

        // ------------------------------------------------------------------ wall surfaces

        static void BakeSurface(string path)
        {
            string key = NameOf(path);
            Directory.CreateDirectory(SurfaceSetFolder);
            string assetPath = SurfaceSetFolder + "/" + key + ".asset";
            WorldGround g = AssetDatabase.LoadAssetAtPath<WorldGround>(assetPath);
            bool create = g == null;
            if (create)
            {
                g = ScriptableObject.CreateInstance<WorldGround>();
                g.BlendEdges = false;
            }
            g.Key = key;
            g.Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (create) AssetDatabase.CreateAsset(g, assetPath);
            else EditorUtility.SetDirty(g);
            Debug.Log("HotW: wall surface '" + key + "' from " + path + (g.Texture != null ? " (" + g.Texture.width + "x" + g.Texture.height + ", " + g.Tiles.ToString("0.##") + " tiles across)" : ""));
        }
    }
}
