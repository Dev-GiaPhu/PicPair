using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace PicPair.EditorTools
{
    /// <summary>One-click project setup (also run from the command line in batch mode).</summary>
    public static class ProjectSetup
    {
        private const string FontDir = "Assets/PicPair/Resources/PicPair/Fonts/";
        private const string ScenePath = "Assets/PicPair/Scenes/Main.unity";

        [MenuItem("PicPair/Setup/1. Import TMP Essentials")]
        public static void ImportTmp()
        {
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        /// <summary>Batch mode: run WITHOUT -quit; exits when the package import finishes.</summary>
        public static void ImportTmpAndExit()
        {
            AssetDatabase.importPackageCompleted += _ => EditorApplication.Exit(0);
            AssetDatabase.importPackageFailed += (_, err) => { Debug.LogError(err); EditorApplication.Exit(1); };
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        [MenuItem("PicPair/Setup/2. Configure Project")]
        public static void Configure()
        {
            CreateFont();
            CreateScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[PicPair] Project configured.");
        }

        public static void CreateFont()
        {
            var main = MakeFont("Baloo2-ExtraBold", "Baloo2 SDF", 90, 18);
            MakeFont("Baloo2-SemiBold", "Baloo2 Body SDF", 72, 8);
            if (main == null) return;
            var settings = TMP_Settings.instance;
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                var p = so.FindProperty("m_defaultFontAsset");
                if (p != null) { p.objectReferenceValue = main; so.ApplyModifiedProperties(); }
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Batch mode: rebuild only the font assets.</summary>
        public static void BatchFonts() => CreateFont();

        private static TMP_FontAsset MakeFont(string ttfName, string assetName, int sampling, int padding)
        {
            string ttfPath = FontDir + ttfName + ".ttf", assetPath = FontDir + assetName + ".asset";
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (ttf == null) { Debug.LogError("[PicPair] Font missing: " + ttfPath); return null; }
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) AssetDatabase.DeleteAsset(assetPath);

            var fa = TMP_FontAsset.CreateFontAsset(ttf, sampling, padding, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            fa.name = assetName;
            // Baloo has a very deep descender (made for Devanagari), which makes Latin labels sit high in buttons.
            // A shallower descent line centres them like other fonts; Vietnamese marks still fit under the ascent.
            var fi = fa.faceInfo;
            fi.descentLine = -0.42f * fi.pointSize;
            fi.lineHeight = fi.ascentLine - fi.descentLine + 0.06f * fi.pointSize;
            fa.faceInfo = fi;
            AssetDatabase.CreateAsset(fa, assetPath);
            fa.atlasTextures[0].name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);

            // Check Vietnamese coverage.
            const string vi = "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯưẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ★▶•×";
            bool ok = fa.TryAddCharacters(vi, out string missing);
            if (!ok && !string.IsNullOrEmpty(missing)) Debug.LogWarning("[PicPair] " + assetName + " is missing glyphs: " + missing);
            else Debug.Log("[PicPair] " + assetName + " covers Vietnamese.");
            fa.ClearFontAssetData(true);
            EditorUtility.SetDirty(fa);
            return fa;
        }

        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(47, 87, 184, 255);
            camGo.transform.position = new Vector3(0, 0, -10);
            var note = new GameObject("PicPair boots automatically (see App.Boot)");
            note.hideFlags = HideFlags.None;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity") != null)
                AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
        }

        public static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Dev-GiaPhu";
            PlayerSettings.productName = "PicPair";
            ApplyVersion();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.devgiaphu.picpair");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PicPair/Resources/PicPair/Sprites/creatures/c00_emberpup.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        [MenuItem("PicPair/Build/Windows")]
        public static void BuildWindows()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/PicPair.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            Debug.Log("[PicPair] Windows build: " + report.summary.result + " " + report.summary.totalSize / (1024 * 1024) + " MB");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("PicPair/Build/Android APK")]
        public static void BuildAndroid()
        {
            ApplyVersion();
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Android/PicPair.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            Debug.Log("[PicPair] Android build: " + report.summary.result + " " + report.summary.totalSize / (1024 * 1024) + " MB");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        // ---- Releases (in-game updates, see Services/Updater.cs) ----
        // Release/version.txt holds the build number of the last release ("2"). Each release bumps it by one;
        // the phone compares it with its installed versionCode. Keep building on this PC: the APK must be signed
        // with the same key (~/.android/debug.keystore) or Android refuses to install it over the old one.
        private const string VersionFile = "Release/version.txt", NotesFile = "Release/notes.txt";

        public static int ReleaseCode
        {
            get
            {
                if (System.IO.File.Exists(VersionFile) && int.TryParse(System.IO.File.ReadAllText(VersionFile).Trim(), out int c)) return c;
                return 1;
            }
        }

        public static string VersionName(int code) => "1." + code;

        private static void ApplyVersion()
        {
            int code = ReleaseCode;
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.bundleVersion = VersionName(code);
        }

        /// <summary>
        /// Bumps the build number, builds the APK and writes Builds/Android/version.json for the GitHub release.
        /// Release/notes.txt (optional): first line Vietnamese, second line English "what's new".
        /// Then run Release/publish.sh to upload both files.
        /// </summary>
        [MenuItem("PicPair/Build/Android Release (bump version)")]
        public static void BuildRelease()
        {
            int code = ReleaseCode + 1;
            System.IO.Directory.CreateDirectory("Release");
            System.IO.File.WriteAllText(VersionFile, code + "\n");
            BuildAndroid();
            string vi = "", en = "";
            if (System.IO.File.Exists(NotesFile))
            {
                var lines = System.IO.File.ReadAllLines(NotesFile);
                if (lines.Length > 0) vi = lines[0].Trim();
                if (lines.Length > 1) en = lines[1].Trim();
            }
            var json = "{\n" +
                       "  \"code\": " + code + ",\n" +
                       "  \"version\": \"" + VersionName(code) + "\",\n" +
                       "  \"apk\": \"https://github.com/Dev-GiaPhu/PicPair/releases/download/v" + VersionName(code) + "/PicPair.apk\",\n" +
                       "  \"notes_vi\": \"" + Escape(vi) + "\",\n" +
                       "  \"notes_en\": \"" + Escape(en) + "\"\n}\n";
            System.IO.File.WriteAllText("Builds/Android/version.json", json, new UTF8Encoding(false));
            Debug.Log("[PicPair] Release " + VersionName(code) + " (code " + code + ") ready in Builds/Android.");
        }

        private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        /// <summary>Batch: regenerate art then build Windows.</summary>
        public static void BatchArtAndBuild()
        {
            ArtGenerator.GenerateAll();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildWindows();
        }

        /// <summary>Batch: generate art, configure, done.</summary>
        public static void BatchAll()
        {
            ArtGenerator.GenerateAll();
            Configure();
        }
    }
}
