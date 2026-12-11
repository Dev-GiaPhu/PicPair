using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEditor.iOS.Xcode;

namespace PicPair.EditorTools
{
    /// <summary>One-click project setup (also run from the command line in batch mode).</summary>
    public static class ProjectSetup
    {
        private const string FontDir = "Assets/PicPair/Resources/PicPair/Fonts/";
        private const string ScenePath = "Assets/PicPair/Scenes/Main.unity";
        private const string WindowsLogoPath = "Assets/PicPair/Resources/PicPair/Sprites/icons/picpair_logo_turtle_square_v1.png";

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

            ApplyWindowsIcon();
        }

        private static void ApplyWindowsIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(WindowsLogoPath);
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Standalone, new[] { icon }, IconKind.Any);
        }

        [MenuItem("PicPair/Build/Windows")]
        public static void BuildWindows()
        {
            ApplyVersion();
            ApplyWindowsIcon();
            // Ship a self-contained Windows player with the game assemblies compiled in.
            // This project setting can be left on IL2CPP by an Android build session.
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            HotUpdateBuild.Ensure(false); // Windows (Mono) keeps the game code compiled in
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
            HotUpdateBuild.PrepareAndroid();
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

        /// <summary>
        /// Xcode project for iOS (game code compiled in, no HybridCLR). Output: Builds/iOS, or the folder after
        /// -picpair-out on the command line. The IPA is built from it by the PicPair-ios repo's GitHub Action.
        /// </summary>
        [MenuItem("PicPair/Build/iOS (Xcode project)")]
        public static void BuildIOS()
        {
            ApplyVersion();
            HotUpdateBuild.Ensure(false);
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-picpair-out");
            string output = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Builds/iOS";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            });
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                ConfigureIOSNativeGallery(output);
            Debug.Log("[PicPair] iOS build: " + report.summary.result + " -> " + output);
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        private static void ConfigureIOSNativeGallery(string output)
        {
            string projectPath = PBXProject.GetPBXProjectPath(output);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            string frameworkTarget = project.GetUnityFrameworkTargetGuid();
            project.AddFrameworkToProject(frameworkTarget, "PhotosUI.framework", true);
            project.AddFrameworkToProject(frameworkTarget, "Photos.framework", false);
            project.AddFrameworkToProject(frameworkTarget, "MobileCoreServices.framework", false);
            project.AddFrameworkToProject(frameworkTarget, "ImageIO.framework", false);
            System.IO.File.WriteAllText(projectPath, project.WriteToString());

            string plistPath = System.IO.Path.Combine(output, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSPhotoLibraryUsageDescription", "The app requires access to Photos to interact with it.");
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", "The app requires access to Photos to save media to it.");
            plist.root.SetBoolean("PHPhotoLibraryPreventAutomaticLimitedAccessAlert", true);
            plist.WriteToFile(plistPath);
        }

        // ---- Releases (updates in the game, see Boot/Boot.cs) ----
        // Release/version.txt: build number of the last APK ("3"). Release/patch.txt: the last code patch on top of it.
        // An APK release needs a one-tap reinstall on the phone; a patch (game code only) installs inside the game.
        // Keep building on this PC: the APK must be signed with the same key (~/.android/debug.keystore).
        private const string VersionFile = "Release/version.txt", PatchFile = "Release/patch.txt", NotesFile = "Release/notes.txt";
        private const string Downloads = "https://github.com/Dev-GiaPhu/PicPair/releases/download/";

        private static int ReadInt(string file, int fallback) =>
            System.IO.File.Exists(file) && int.TryParse(System.IO.File.ReadAllText(file).Trim(), out int c) ? c : fallback;

        public static int ReleaseCode => ReadInt(VersionFile, 1);
        public static int PatchNumber => ReadInt(PatchFile, 0);
        public static string VersionName(int code) => "1." + code;
        public static string PatchName(int code, int patch) => VersionName(code) + "." + patch;

        private static void ApplyVersion()
        {
            int code = ReleaseCode;
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.iOS.buildNumber = code.ToString();
            PlayerSettings.bundleVersion = VersionName(code);
        }

        /// <summary>
        /// New APK: bumps the build number, builds, writes Builds/Android/version.json. Then: Release/publish.sh apk.
        /// Release/notes.txt (optional): first line Vietnamese, second line English "what's new".
        /// </summary>
        [MenuItem("PicPair/Build/Android Release (new APK)")]
        public static void BuildRelease()
        {
            int code = ReleaseCode + 1;
            System.IO.Directory.CreateDirectory("Release");
            System.IO.File.WriteAllText(VersionFile, code + "\n");
            System.IO.File.WriteAllText(PatchFile, "0\n");
            BuildAndroid();
            WriteManifest(code, 0, null);
            Debug.Log("[PicPair] Release " + VersionName(code) + " (code " + code + ") ready in Builds/Android.");
        }

        /// <summary>
        /// Code-only update for phones that have the current APK: installs inside the game, no reinstall.
        /// Writes Builds/Android/patch/*.dll.bytes + version.json. Then: Release/publish.sh patch.
        /// Use a new APK instead after adding packages/plugins or changing engine settings.
        /// </summary>
        [MenuItem("PicPair/Build/Android Patch (code only)")]
        public static void BuildPatch()
        {
            int code = ReleaseCode, patch = PatchNumber + 1;
            System.IO.File.WriteAllText(PatchFile, patch + "\n");
            var files = HotUpdateBuild.CompilePatch("Builds/Android/patch");
            WriteManifest(code, patch, files);
            Debug.Log("[PicPair] Patch " + PatchName(code, patch) + " ready in Builds/Android/patch.");
        }

        private static void WriteManifest(int code, int patch, string[] files)
        {
            string vi = "", en = "";
            if (System.IO.File.Exists(NotesFile))
            {
                var lines = System.IO.File.ReadAllLines(NotesFile);
                if (lines.Length > 0) vi = lines[0].Trim();
                if (lines.Length > 1) en = lines[1].Trim();
            }
            string patchTag = "v" + PatchName(code, patch);
            string fileList = files == null ? "" : string.Join(", ", System.Linq.Enumerable.Select(files, f => "\"" + Downloads + patchTag + "/" + f + "\""));
            var json = "{\n" +
                       "  \"code\": " + code + ",\n" +
                       "  \"version\": \"" + VersionName(code) + "\",\n" +
                       "  \"apk\": \"" + Downloads + "v" + VersionName(code) + "/PicPair.apk\",\n" +
                       "  \"patch\": " + patch + ",\n" +
                       "  \"patch_base\": " + code + ",\n" +
                       "  \"patch_version\": \"" + PatchName(code, patch) + "\",\n" +
                       "  \"patch_files\": [" + fileList + "],\n" +
                       "  \"notes_vi\": \"" + Escape(vi) + "\",\n" +
                       "  \"notes_en\": \"" + Escape(en) + "\"\n}\n";
            System.IO.Directory.CreateDirectory("Builds/Android");
            System.IO.File.WriteAllText("Builds/Android/version.json", json, new UTF8Encoding(false));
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
