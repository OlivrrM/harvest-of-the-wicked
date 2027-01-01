using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HotW.EditorTools
{
    /// <summary>
    /// HotW > Setup Project: applies the player settings the game needs, registers the controller axes in
    /// the Input Manager and creates the (almost empty) main scene. Safe to run repeatedly.
    /// Batch mode: Unity -batchmode -quit -projectPath ... -executeMethod HotW.EditorTools.ProjectSetup.Run
    /// Note: on this machine Unity 5.4.1 crashes ~7 s after start-up when its web services can reach the
    /// internet (old TLS stack). Setting HTTP_PROXY/HTTPS_PROXY to a dead address (e.g. http://127.0.0.1:9)
    /// before launching it avoids that; see tools/unity-batch.sh.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/HotW/Scenes/Main.unity";

        // Unity 5.4's browser heap is fixed at launch. Leave room for terrain streaming
        // and the first use of animation sheets after the world atlas has been packed.
        internal static void ConfigureWebGLMemory()
        {
            PlayerSettings.SetPropertyInt("memorySize", 768, BuildTargetGroup.WebGL);
        }

        /// <summary>Progress goes to Library/hotw-setup.log (and to the console when not in batch mode).</summary>
        internal static void Log(string msg)
        {
            try { File.AppendAllText("Library/hotw-setup.log", System.DateTime.Now.ToString("HH:mm:ss.fff") + " " + msg + "\n"); }
            catch (IOException) { }
            if (!UnityEditorInternal.InternalEditorUtility.inBatchMode) Debug.Log("HotW: " + msg);
        }

        [MenuItem("HotW/Setup Project", false, 0)]

        public static void Run()
        {
            Log("setup starting");
            // Converting every asset to text crashes Unity 5.4 in batch mode; only do it from the menu.
            if (!UnityEditorInternal.InternalEditorUtility.inBatchMode)
                EditorSettings.serializationMode = SerializationMode.ForceText;
            EditorSettings.externalVersionControl = "Visible Meta Files";

            PlayerSettings.companyName = "HotW";
            PlayerSettings.productName = "Harvest of the Wicked";
            PlayerSettings.bundleIdentifier = "com.hotw.client";
            PlayerSettings.bundleVersion = HotW.Shared.Protocol.GameVersion;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.defaultIsFullScreen = false;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.displayResolutionDialog = ResolutionDialogSetting.Disabled;
            PlayerSettings.apiCompatibilityLevel = ApiCompatibilityLevel.NET_2_0;
            PlayerSettings.Android.forceInternetPermission = true;
            ConfigureWebGLMemory();

            Log("player settings applied");
            AddInputAxes();
            AssetDatabase.SaveAssets();
            Log("input axes added");
            CreateScene();
            Log("scene ready");
            AssetDatabase.SaveAssets();
            Log("project setup complete.");
        }

        /// <summary>Batch entry point: run without -quit; exits by itself.</summary>
        public static void BatchSetup()
        {
            Run();
            EditorApplication.Exit(0);
        }

        // ------------------------------------------------------------------ input manager

        static void AddInputAxes()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Log("WARNING InputManager.asset not found; controller axes not added.");
                return;
            }
            SerializedObject so = new SerializedObject(assets[0]);
            SerializedProperty axes = so.FindProperty("m_Axes");
            // Axis numbers are zero based: 0 = X, 1 = Y, 3 = 4th axis (right stick X on XInput) ...
            Axis(axes, "HotW Move X", 0, false);
            Axis(axes, "HotW Move Y", 1, false);
            Axis(axes, "HotW Aim X", 3, false);
            Axis(axes, "HotW Aim Y", 4, false);
            Axis(axes, "HotW LT", 8, false);
            Axis(axes, "HotW RT", 9, false);
            so.ApplyModifiedProperties();
        }

        static void Axis(SerializedProperty axes, string name, int axis, bool invert)
        {
            SerializedProperty p = null;
            for (int i = 0; i < axes.arraySize; i++)
            {
                SerializedProperty a = axes.GetArrayElementAtIndex(i);
                if (a.FindPropertyRelative("m_Name").stringValue == name)
                {
                    p = a;
                    break;
                }
            }
            if (p == null)
            {
                axes.arraySize++;
                p = axes.GetArrayElementAtIndex(axes.arraySize - 1);
            }
            p.FindPropertyRelative("m_Name").stringValue = name;
            p.FindPropertyRelative("descriptiveName").stringValue = "";
            p.FindPropertyRelative("descriptiveNegativeName").stringValue = "";
            p.FindPropertyRelative("negativeButton").stringValue = "";
            p.FindPropertyRelative("positiveButton").stringValue = "";
            p.FindPropertyRelative("altNegativeButton").stringValue = "";
            p.FindPropertyRelative("altPositiveButton").stringValue = "";
            p.FindPropertyRelative("gravity").floatValue = 0f;
            p.FindPropertyRelative("dead").floatValue = 0.19f;
            p.FindPropertyRelative("sensitivity").floatValue = 1f;
            p.FindPropertyRelative("snap").boolValue = false;
            p.FindPropertyRelative("invert").boolValue = invert;
            p.FindPropertyRelative("type").intValue = 2; // joystick axis
            p.FindPropertyRelative("axis").intValue = axis;
            p.FindPropertyRelative("joyNum").intValue = 0; // all joysticks
        }

        // ------------------------------------------------------------------ scene

        static void CreateScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!File.Exists(ScenePath))
            {
                Log("creating scene");
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Log("new scene made");
                GameObject cam = new GameObject("Main Camera");
                cam.tag = "MainCamera";
                Camera c = cam.AddComponent<Camera>();
                c.orthographic = true;
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = new Color(0.05f, 0.05f, 0.06f);
                // Everything else (the client, its UI and the world) is created at runtime by GameClient.
                EditorSceneManager.SaveScene(scene, ScenePath);
                Log("scene saved");
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
