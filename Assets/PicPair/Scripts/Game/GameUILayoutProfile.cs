using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>
    /// Layout data exported automatically from the GameUILayout scene when it is saved.
    /// The runtime UI factory applies these RectTransforms so scene edits are the source of truth.
    /// </summary>
    [Serializable]
    public sealed class GameUILayoutProfile
    {
        public int version = 1;
        public Vector2 referenceResolution = new Vector2(1920, 1080);
        public int uiScaleMode = (int)CanvasScaler.ScaleMode.ScaleWithScreenSize;
        public int screenMatchMode = (int)CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        public float matchWidthOrHeight = 0.5f;
        public List<RectEntry> rects = new List<RectEntry>();

        [Serializable]
        public sealed class RectEntry
        {
            public string path;
            public Vector2 anchorMin;
            public Vector2 anchorMax;
            public Vector2 pivot;
            public Vector2 anchoredPosition;
            public Vector2 sizeDelta;
        }

        private static GameUILayoutProfile cached;
        private static bool loaded;
        private Dictionary<string, RectEntry> byPath;

        public static GameUILayoutProfile Load()
        {
            if (loaded) return cached;
            loaded = true;
            var json = Resources.Load<TextAsset>("PicPair/GameUILayoutProfile");
            if (json == null) return null;
            try
            {
                cached = JsonUtility.FromJson<GameUILayoutProfile>(json.text);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PicPair] Could not read GameUILayout profile: " + ex.Message);
            }
            return cached;
        }

        public void Configure(CanvasScaler scaler)
        {
            if (scaler == null) return;
            scaler.uiScaleMode = (CanvasScaler.ScaleMode)uiScaleMode;
            scaler.referenceResolution = referenceResolution;
            scaler.screenMatchMode = (CanvasScaler.ScreenMatchMode)screenMatchMode;
            scaler.matchWidthOrHeight = matchWidthOrHeight;
        }

        public void Apply(RectTransform root)
        {
            if (root == null || rects == null) return;
            BuildIndex();
            foreach (var rect in root.GetComponentsInChildren<RectTransform>(true))
            {
                // The board's individual tiles are generated from the current level.
                // The scene controls the board viewport, while BoardView fits each grid.
                string path = RelativePath(root, rect);
                if (path.StartsWith("BoardArea#0/Board#0/Tiles#0/Tile#", StringComparison.Ordinal)) continue;
                if (byPath.TryGetValue(path, out var data)) Apply(rect, data);
            }
        }

        public RectEntry Find(string path)
        {
            BuildIndex();
            return byPath.TryGetValue(path, out var entry) ? entry : null;
        }

        public void ApplyOne(RectTransform root, RectTransform target)
        {
            if (root == null || target == null) return;
            var entry = Find(RelativePath(root, target));
            if (entry != null) Apply(target, entry);
        }

        private void BuildIndex()
        {
            if (byPath != null) return;
            byPath = new Dictionary<string, RectEntry>(StringComparer.Ordinal);
            if (rects == null) return;
            foreach (var rect in rects)
                if (rect != null && !string.IsNullOrEmpty(rect.path)) byPath[rect.path] = rect;
        }

        public static string RelativePath(RectTransform root, RectTransform target)
        {
            if (root == null || target == null || target == root) return string.Empty;
            var names = new Stack<string>();
            Transform current = target;
            while (current != null && current != root)
            {
                int sameNameIndex = 0;
                if (current.parent != null)
                    for (int i = 0; i < current.GetSiblingIndex(); i++)
                        if (current.parent.GetChild(i).name == current.name) sameNameIndex++;
                names.Push(current.name + "#" + sameNameIndex);
                current = current.parent;
            }
            return current == root ? string.Join("/", names.ToArray()) : string.Empty;
        }

        public static void Apply(RectTransform rect, RectEntry data)
        {
            rect.anchorMin = data.anchorMin;
            rect.anchorMax = data.anchorMax;
            rect.pivot = data.pivot;
            rect.anchoredPosition = data.anchoredPosition;
            rect.sizeDelta = data.sizeDelta;
        }
    }
}
