using System.IO;
using UnityEditor;
using UnityEngine;

namespace HotW.EditorTools
{
    /// <summary>
    /// HotW > Build menu. Output goes to Builds/&lt;platform&gt; next to the Assets folder.
    /// Batch mode: Unity -batchmode -quit -projectPath ... -executeMethod HotW.EditorTools.BuildTools.BuildWindows
    /// Each platform needs its Unity build support installed (WebGL support is a separate install).
    /// </summary>
    public static class BuildTools
    {
        static string Root { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds")); } }

        [MenuItem("HotW/Designer/Refresh NPC previews")]
        public static void ExportDesignerSprites()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../HotW-Server/tools/HotW.Designer/wwwroot/sprites"));
            if (!Directory.Exists(Path.GetDirectoryName(path))) return;
            Directory.CreateDirectory(path);
            ExportResidents(path);
            foreach (HotW.Shared.EntityTypeDef d in HotW.Shared.EntityTypes.All)
            {
                if (d.Kind == HotW.Shared.EntityKind.Player || d.Kind == HotW.Shared.EntityKind.LootBag ||
                    d.Id == HotW.Shared.EntityTypes.LostCube || d.ResidentVariant != 0) continue;
                string key = d.SpriteKey;
                if (!System.Text.RegularExpressions.Regex.IsMatch(key, "^[a-zA-Z0-9_-]+$")) continue;
                string source = Path.Combine(Application.dataPath, "HotW/Art/Sheets/" + key + ".png");
                if (File.Exists(source)) File.Copy(source, Path.Combine(path,key+".png"),true);
                else if (string.IsNullOrEmpty(d.ArtTemplate))
                {
                    Texture2D sheet = HotW.Client.PlaceholderArt.BuildSheet(key,d.Faction,false);
                    File.WriteAllBytes(Path.Combine(path,key+".png"),sheet.EncodeToPNG());
                    Object.DestroyImmediate(sheet);
                }
            }
        }

        // Same first right-facing standing frame as ResidentMotion. One square per variant.
        static void ExportResidents(string path)
        {
            const int cell = 84;
            Texture2D atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D frame = new Texture2D(cell, cell, TextureFormat.RGBA32, false);
            try
            {
                string src = Path.Combine(Application.dataPath, "HotW/Resources/HotW/Motion/residents.bytes");
                if (!atlas.LoadImage(File.ReadAllBytes(src)) || atlas.width != 24 * cell || atlas.height != 25 * cell)
                    throw new System.InvalidOperationException("Check resident preview layout against ResidentMotion.");
                for (int id = HotW.Shared.EntityTypes.Resident; id <= HotW.Shared.EntityTypes.PeonRunner; id++)
                {
                    int row = 5 * (id - HotW.Shared.EntityTypes.Resident);
                    frame.SetPixels(atlas.GetPixels(HotW.Client.SpriteSet.DirRight * 6 * cell, (24 - row) * cell, cell, cell));
                    frame.Apply();
                    File.WriteAllBytes(Path.Combine(path, "resident_" + id + ".png"), frame.EncodeToPNG());
                }
            }
            finally { Object.DestroyImmediate(frame); Object.DestroyImmediate(atlas); }
        }

        [MenuItem("HotW/Build/Windows", false, 20)]
        public static void BuildWindows() { ExportDesignerSprites(); Build(BuildTarget.StandaloneWindows64, "Windows/HotW.exe"); }

        [MenuItem("HotW/Build/Linux", false, 21)]
        public static void BuildLinux() { Build(BuildTarget.StandaloneLinuxUniversal, "Linux/HotW"); }

        [MenuItem("HotW/Build/Mac", false, 22)]
        public static void BuildMac() { Build(BuildTarget.StandaloneOSXUniversal, "Mac/HotW.app"); }

        [MenuItem("HotW/Build/Android", false, 23)]
        public static void BuildAndroid() { Build(BuildTarget.Android, "Android/HotW.apk"); }

        [MenuItem("HotW/Build/WebGL", false, 24)]
        public static void BuildWebGL() { Build(BuildTarget.WebGL, "WebGL"); }

        [MenuItem("HotW/Build/Xbox 360", false, 25)]
        public static void BuildXbox360() { Build(BuildTarget.XBOX360, "Xbox360"); }

        static void Build(BuildTarget target, string relative)
        {
            if (EditorBuildSettings.scenes.Length == 0) ProjectSetup.Run();
            if (target == BuildTarget.WebGL) ProjectSetup.ConfigureWebGLMemory();
            string path = Path.Combine(Root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string[] scenes = new string[EditorBuildSettings.scenes.Length];
            for (int i = 0; i < scenes.Length; i++) scenes[i] = EditorBuildSettings.scenes[i].path;
            Debug.Log("HotW: building " + target + " to " + path);
            string error = BuildPipeline.BuildPlayer(scenes, path, target, BuildOptions.None);
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogError("HotW: build failed: " + error);
                if (UnityEditorInternal.InternalEditorUtility.inBatchMode) EditorApplication.Exit(1);
                return;
            }
            Debug.Log("HotW: build finished: " + path);
        }
    }
}
