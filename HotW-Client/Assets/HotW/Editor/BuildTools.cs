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

        [MenuItem("HotW/Build/Windows", false, 20)]
        public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64, "Windows/HotW.exe"); }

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
