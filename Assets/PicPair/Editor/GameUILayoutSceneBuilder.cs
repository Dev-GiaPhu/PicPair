using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PicPair.Core;
using PicPair.Game;
using PicPair.Services;
using PicPair.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PicPair.EditorTools
{
    /// <summary>
    /// Creates a static, editable snapshot from the actual GameScreen and BoardView runtime builders.
    /// This deliberately calls ScreenBase.Create<GameScreen>; it does not redraw the gameplay UI.
    /// </summary>
    internal static class GameUILayoutSceneBuilder
    {
        private const string ScenePath = "Assets/PicPair/Scenes/GameUILayout.unity";
        private const string RebuildMarker = "Temp/PicPair-Use-Edited-Prefab.once";

        [InitializeOnLoadMethod]
        private static void RebuildIfRequested()
        {
            string projectRoot = System.IO.Directory.GetParent(Application.dataPath).FullName;
            string marker = System.IO.Path.Combine(projectRoot, RebuildMarker);
            if (!System.IO.File.Exists(marker)) return;
            EditorApplication.delayCall += () => RebuildWhenEditorIsReady(marker);
        }

        private static void RebuildWhenEditorIsReady(string marker)
        {
            if (!System.IO.File.Exists(marker)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += () => RebuildWhenEditorIsReady(marker);
                return;
            }

            System.IO.File.Delete(marker);
            RebuildScene();
        }

        [MenuItem("Tools/PicPair/Create UI Layout Scene")]
        private static void OpenScene()
        {
            if (System.IO.File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }

            RebuildScene();
        }

        [MenuItem("Tools/PicPair/Rebuild UI Layout Scene")]
        private static void RebuildScene()
        {
            var oldLayout = SceneManager.GetSceneByPath(ScenePath);
            if (oldLayout.IsValid() && oldLayout.isLoaded)
            {
                if (oldLayout.isDirty)
                {
                    Debug.LogError("GameUILayout.unity has manual edits. Save or close it before rebuilding from the runtime UI.");
                    return;
                }
                EditorSceneManager.CloseScene(oldLayout, true);
            }

            var previousScenes = new List<Scene>();
            for (int i = 0; i < SceneManager.sceneCount; i++) previousScenes.Add(SceneManager.GetSceneAt(i));
            var untitled = previousScenes.FirstOrDefault(s => string.IsNullOrEmpty(s.path));
            if (untitled.IsValid())
            {
                var roots = untitled.GetRootGameObjects();
                var canvas = roots.FirstOrDefault(go => go.name == "Canvas");
                bool isOurPartialLayout = canvas != null &&
                    canvas.transform.Find("Safe/Screens") != null &&
                    roots.All(go => go == canvas || go.name == "[Tween]");
                if (!isOurPartialLayout)
                {
                    Debug.LogError("Cannot rebuild over this untitled scene because it contains user content. Save it first; the existing scene has been left untouched.");
                    return;
                }

                // A previous editor build left this exact partial runtime canvas in
                // Untitled after the tile animation tried to create its Tween host.
                // Replace only those known generated roots, keeping all other scenes
                // and user-authored content untouched, then save it as the UI scene.
                foreach (var root in roots) UnityEngine.Object.DestroyImmediate(root);
                EditorSceneManager.SetActiveScene(untitled);
                BuildFromRuntimeUI();
                EditorSceneManager.SaveScene(untitled, ScenePath);
                SceneView.lastActiveSceneView?.FrameSelected();
                Debug.Log("Built GameUILayout from the real GameScreen and BoardView in the user's edited prefab layout: " + ScenePath);
                return;
            }

            // Saved scenes can remain open while this UI-only scene is generated.
            var mode = previousScenes.Count == 0 ? NewSceneMode.Single : NewSceneMode.Additive;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            EditorSceneManager.SetActiveScene(scene);
            BuildFromRuntimeUI();
            EditorSceneManager.SaveScene(scene, ScenePath);
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log("Built an editable scene from the game's actual GameScreen and BoardView: " + ScenePath);
        }

        private static void BuildFromRuntimeUI()
        {
            Art.SetTheme("forest");
            Loc.Init(Lang.Vi);

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            BuildActualBackground((RectTransform)canvasGo.transform);

            var safe = UIKit.Rect("Safe", canvasGo.transform).Stretch();
            safe.gameObject.AddComponent<SafeArea>();
            var screens = UIKit.Rect("Screens", safe).Stretch();
            UIKit.Rect("Fx", canvasGo.transform).Stretch();
            UIKit.Rect("Dialogs", canvasGo.transform).Stretch();
            UIKit.Rect("Overlay", canvasGo.transform).Stretch();

            // This is the exact runtime factory used by App.BuildUi().
            var game = ScreenBase.Create<GameScreen>(screens);
            game.gameObject.SetActive(true);
            var group = game.GetComponent<CanvasGroup>();
            group.alpha = 1;
            group.blocksRaycasts = true;

            Canvas.ForceUpdateCanvases();
            var boardView = game.GetComponentInChildren<BoardView>(true);
            var pictures = Art.Pokemon.ToArray();
            if (pictures.Length == 0) pictures = Art.Creatures.ToArray();
            var model = CreateSampleBoard(9, 16, 7163);
            var isPhoto = new bool[pictures.Length];
            boardView.Build(model, pictures, isPhoto, 7163, animateTiles: false);

            // Keep a plausible live level state and use the actual game's localized UI labels.
            SetPrivate(game, "level", 1);
            SetPrivate(game, "score", 0);
            SetPrivate(game, "hints", 2);
            SetPrivate(game, "shuffles", 2);
            SetPrivate(game, "freezes", 1);
            SetPrivate(game, "timeLeft", 300f);
            SetPrivate(game, "timeTotal", 300f);
            SetPrivate(game, "spec", LevelSpec.For(1, pictures.Length));

            SetTextAt(game.transform.Find("TopBar/RunInfo"), 0, Loc.T("level_n", 1));
            SetTextAt(game.transform.Find("TopBar/RunInfo"), 1, "0");
            SetTextAt(game.transform.Find("Timer/TimerReadout"), 0, "5:00");
            SetTextAt(game.transform.Find("Rule"), 0, Loc.T("phase_0"));
            SetTextAt(game.transform.Find("Rule"), 1, Loc.T("shift_None"));
            var ruleIcons = game.transform.Find("Rule/Icons");
            if (ruleIcons != null)
            {
                var star = UIKit.Img(ruleIcons, Art.Ui("star_full"), "S");
                star.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
                ruleIcons.localScale = Vector3.one;
            }

            var cards = game.GetComponentsInChildren<PowerCard>(true);
            int[] counts = { 2, 2, 1 };
            for (int i = 0; i < cards.Length && i < counts.Length; i++)
            {
                var countText = cards[i].GetComponentsInChildren<TextMeshProUGUI>(true);
                if (countText.Length > 0) countText[countText.Length - 1].text = counts[i].ToString();
                var badge = cards[i].transform.Find("Visual/Badge")?.GetComponent<Image>();
                if (badge != null) badge.color = UIKit.Coral;
            }

            // The runtime board animates its tiles into place. Present the same settled state as a static scene.
            foreach (var tile in game.GetComponentsInChildren<TileView>(true))
                if (tile.transform.Find("Visual") is Transform visual) visual.localScale = Vector3.one;

            // Retain every runtime-created Transform, Image, TMP text, and hit graphic.
            // Strip controllers whose delegates point at App/save/gameplay services; this scene is for layout editing.
            foreach (var component in canvasGo.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var ns = component.GetType().Namespace ?? "";
                if (ns.StartsWith("PicPair.", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(component);
            }

            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Art.Theme.Background;
            camera.orthographic = true;
            camera.orthographicSize = 540;
            cameraGo.transform.position = new Vector3(0, 0, -10);
        }

        private static void BuildActualBackground(RectTransform canvas)
        {
            var bg = UIKit.Img(canvas, Art.Ui("white"), "BG", false, Art.Theme.Background);
            bg.preserveAspect = false;
            bg.rectTransform.Stretch();

            if (Art.Theme.Light && Art.Ui("bg_soft") is Sprite soft)
            {
                var blobs = UIKit.Img(canvas, soft, "Blobs", false);
                blobs.preserveAspect = false;
                blobs.rectTransform.Stretch();
            }
            else
            {
                var patternRt = UIKit.Rect("Pattern", canvas).Stretch();
                var pattern = patternRt.gameObject.AddComponent<RawImage>();
                var patternSprite = Art.Ui("bg_pattern");
                if (patternSprite != null) pattern.texture = patternSprite.texture;
                pattern.raycastTarget = false;

                var vignette = UIKit.Img(canvas, Art.Ui("vignette"), "Vignette", false, new Color(1, 1, 1, 0.9f));
                vignette.preserveAspect = false;
                vignette.rectTransform.Stretch();
            }
        }

        private static Board CreateSampleBoard(int rows, int cols, int seed)
        {
            var types = new List<int>(rows * cols);
            for (int i = 0; i < rows * cols / 2; i++)
            {
                types.Add(i);
                types.Add(i);
            }
            var rng = new System.Random(seed);
            for (int i = types.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (types[i], types[j]) = (types[j], types[i]);
            }

            var layout = new int[rows, cols];
            for (int i = 0; i < types.Count; i++) layout[i / cols, i % cols] = types[i];
            var board = new Board(rows, cols);
            board.SetLayout(layout);
            return board;
        }

        private static void SetTextAt(Transform root, int index, string value)
        {
            if (root == null) return;
            var labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            if (index >= 0 && index < labels.Length) labels[index].text = value;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null) field.SetValue(target, value);
        }
    }
}

// One-shot layout snapshot import is guarded by a temporary project marker.

// Snapshot tiles settle immediately in Editor; gameplay still uses tile appearance animation.

// Trigger one guarded scene refresh from the user-edited PicPair prefab layout.
