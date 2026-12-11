using System.IO;
using System.Linq;
using System.Text;
using PicPair.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PicPair.EditorTools
{
    /// <summary>Exports saved GameUILayout scene transforms for the runtime UI factory.</summary>
    [InitializeOnLoad]
    internal static class GameUILayoutProfileSync
    {
        private const string ScenePath = "Assets/PicPair/Scenes/GameUILayout.unity";
        private const string ProfilePath = "Assets/Resources/PicPair/GameUILayoutProfile.json";

        static GameUILayoutProfileSync()
        {
            EditorSceneManager.sceneSaved -= OnSceneSaved;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.delayCall += SyncAlreadyOpenScene;
            EditorApplication.update += WaitForLayoutScene;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == ScenePath) Export(scene);
        }

        private static void WaitForLayoutScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) return;
            EditorApplication.update -= WaitForLayoutScene;
            Export(scene);
        }

        private static void SyncAlreadyOpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (scene.IsValid() && scene.isLoaded) Export(scene);
        }

        [MenuItem("Tools/PicPair/Sync Runtime Layout From GameUILayout")]
        private static void SyncActiveScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogError("Open GameUILayout.unity and save it to sync the runtime layout.");
                return;
            }
            Export(scene);
        }

        private static void OnSceneSaved(Scene scene)
        {
            if (scene.path == ScenePath) Export(scene);
        }

        private static void Export(Scene scene)
        {
            var canvas = scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .FirstOrDefault(go => go.name == "Canvas" && go.GetComponent<CanvasScaler>() != null);
            var screen = canvas != null ? canvas.transform.Find("Safe/Screens/GameScreen") : null;
            if (canvas == null || screen == null)
            {
                Debug.LogError("GameUILayout must contain Canvas/Safe/Screens/GameScreen before its layout can sync.");
                return;
            }

            var profile = new GameUILayoutProfile();
            var scaler = canvas.GetComponent<CanvasScaler>();
            profile.uiScaleMode = (int)scaler.uiScaleMode;
            profile.referenceResolution = scaler.referenceResolution;
            profile.screenMatchMode = (int)scaler.screenMatchMode;
            profile.matchWidthOrHeight = scaler.matchWidthOrHeight;

            foreach (var rect in screen.GetComponentsInChildren<RectTransform>(true))
            {
                string path = GameUILayoutProfile.RelativePath((RectTransform)screen, rect);
                if (string.IsNullOrEmpty(path) || path.StartsWith("BoardArea#0/Board#0/Tiles#0/Tile#")) continue;
                profile.rects.Add(new GameUILayoutProfile.RectEntry
                {
                    path = path,
                    anchorMin = rect.anchorMin,
                    anchorMax = rect.anchorMax,
                    pivot = rect.pivot,
                    anchoredPosition = rect.anchoredPosition,
                    sizeDelta = rect.sizeDelta
                });
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath));
            File.WriteAllText(ProfilePath, JsonUtility.ToJson(profile, true), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(ProfilePath, ImportAssetOptions.ForceUpdate);
            Debug.Log($"Synced {profile.rects.Count} RectTransforms and CanvasScaler from GameUILayout to runtime.");
        }
    }
}
