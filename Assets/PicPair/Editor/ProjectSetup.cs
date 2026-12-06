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
        private const string FontTtf = "Assets/PicPair/Resources/PicPair/Fonts/SNPro-Bold.ttf";
        private const string FontAsset = "Assets/PicPair/Resources/PicPair/Fonts/SNPro SDF.asset";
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
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
            if (ttf == null) { Debug.LogError("[PicPair] Font missing: " + FontTtf); return; }
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAsset) != null) AssetDatabase.DeleteAsset(FontAsset);

            var fa = TMP_FontAsset.CreateFontAsset(ttf, 72, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            fa.name = "SNPro SDF";
            AssetDatabase.CreateAsset(fa, FontAsset);
            fa.atlasTextures[0].name = "SNPro SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = "SNPro SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);

            // Check Vietnamese coverage.
            const string vi = "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯưẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";
            bool ok = fa.TryAddCharacters(vi, out string missing);
            if (!ok && !string.IsNullOrEmpty(missing)) Debug.LogWarning("[PicPair] Font is missing Vietnamese glyphs: " + missing);
            else Debug.Log("[PicPair] Font covers Vietnamese.");
            fa.ClearFontAssetData(true);
            EditorUtility.SetDirty(fa);

            var settings = TMP_Settings.instance;
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                var p = so.FindProperty("m_defaultFontAsset");
                if (p != null) { p.objectReferenceValue = fa; so.ApplyModifiedProperties(); }
            }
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
            PlayerSettings.bundleVersion = "0.1.0";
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
