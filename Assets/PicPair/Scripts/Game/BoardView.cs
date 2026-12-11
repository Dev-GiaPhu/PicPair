using System;
using System.Collections.Generic;
using PicPair.Core;
using PicPair.Services;
using PicPair.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>Renders a <see cref="Board"/> and turns clicks into matches with all the juice.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        public Board Model { get; private set; }
        public RectTransform Rt { get; private set; }
        public bool InputEnabled = true;

        public event Action<MatchResult, TileView, TileView> Matched;
        public event Action Mismatched;
        public event Action Cleared;
        public event Action AutoShuffled;

        private readonly Dictionary<Cell, TileView> tiles = new Dictionary<Cell, TileView>();
        private Sprite[] pictures;
        private bool[] isPhoto;
        private Color[] burstColors;
        private TileView selected;
        private (TileView a, TileView b)? hint;
        private float cellW, cellH, tileScale;
        private RectTransform tileLayer, lineLayer;
        private float busyUntil, lockToastAt = -10f;
        private System.Random rng = new System.Random();

        public static BoardView Create(RectTransform parent)
        {
            var rt = UIKit.Rect("Board", parent).Stretch();
            var v = rt.gameObject.AddComponent<BoardView>();
            v.Rt = rt;
            v.tileLayer = UIKit.Rect("Tiles", rt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            v.lineLayer = UIKit.Rect("Lines", rt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return v;
        }

        public void Clear()
        {
            foreach (var t in tiles.Values) if (t) Destroy(t.gameObject);
            tiles.Clear();
            selected = null;
            hint = null;
            for (int i = lineLayer.childCount - 1; i >= 0; i--) Destroy(lineLayer.GetChild(i).gameObject);
            Model = null;
        }

        public void Build(Board board, Sprite[] typePictures, bool[] typeIsPhoto, int seed, bool animateTiles = true)
        {
            Clear();
            Model = board;
            pictures = typePictures;
            isPhoto = typeIsPhoto;
            rng = new System.Random(seed);
            burstColors = new Color[pictures.Length];
            for (int i = 0; i < pictures.Length; i++) burstColors[i] = AverageColor(pictures[i]);

            var area = Rt.rect.size;
            // Fit the actual tile bounds (including the shadow frame) to the
            // editor-adjustable board viewport. This makes the 9x16 grid use the
            // available area instead of leaving large, unexplained margins.
            const float rowPitch = 1.08f;
            float tileScalePerCell = 1.02f / TileView.FaceW;
            float tileWidthPerCell = TileView.SpriteW * tileScalePerCell;
            float tileHeightPerCell = TileView.SpriteH * tileScalePerCell;
            float widthFootprint = Mathf.Max(1, board.Cols - 1) + tileWidthPerCell;
            float heightFootprint = Mathf.Max(1, board.Rows - 1) * rowPitch + tileHeightPerCell;
            float fitCell = Mathf.Min(area.x / widthFootprint, area.y / heightFootprint);
            cellW = fitCell;
            cellH = fitCell * rowPitch;
            tileScale = fitCell * tileScalePerCell;

            int order = 0;
            for (int r = 1; r <= board.Rows; r++)
                for (int c = 1; c <= board.Cols; c++)
                {
                    var cell = new Cell(r, c);
                    int v = board.Get(cell);
                    if (v == Board.Empty) continue;
                    var t = TileView.Create(tileLayer, tileScale);
                    bool stone = v == Board.Stone;
                    t.Setup(cell, v, stone, board.IsFrozen(cell), stone ? null : pictures[v % pictures.Length], !stone && isPhoto[v % isPhoto.Length]);
                    t.Rt.anchoredPosition = TilePos(cell);
                    t.Clicked = OnTileClicked;
                    if (animateTiles)
                    {
                        t.Appear(0.15f + (r + c) * 0.025f);
                    }
                    else
                    {
                        // Editor layout snapshots use the real TileView hierarchy,
                        // but settle immediately without creating the runtime Tween host.
                        t.Visual.anchoredPosition = Vector2.zero;
                        t.Visual.localEulerAngles = Vector3.zero;
                        t.Visual.localScale = Vector3.one;
                    }
                    tiles[cell] = t;
                    order++;
                }
            SortSiblings();
            busyUntil = Time.unscaledTime + 0.4f;
        }

        public Vector2 CellCenter(Cell cell) =>
            new Vector2((cell.C - (Model.Cols + 1) * 0.5f) * cellW, -(cell.R - (Model.Rows + 1) * 0.5f) * cellH);

        private Vector2 TilePos(Cell cell) => CellCenter(cell) + new Vector2(0, -TileView.FaceLift * tileScale);

        private void SortSiblings()
        {
            var list = new List<TileView>(tiles.Values);
            list.Sort((a, b) => a.Cell.R != b.Cell.R ? a.Cell.R.CompareTo(b.Cell.R) : a.Cell.C.CompareTo(b.Cell.C));
            for (int i = 0; i < list.Count; i++) list[i].transform.SetSiblingIndex(i);
        }

        // ------------------------------------------------------------ input

        private void OnTileClicked(TileView t)
        {
            if (!InputEnabled || Model == null || Time.unscaledTime < busyUntil) return;
            if (t.IsStone)
            {
                t.ErrorShake();
                AudioFx.Play(Sfx.Error, 1.3f, 0.5f);
                return;
            }
            if (t.Frozen)
            {
                t.ErrorShake();
                AudioFx.Play(Sfx.Error, 1.2f, 0.6f);
                if (Time.unscaledTime - lockToastAt > 3f) { lockToastAt = Time.unscaledTime; App.I.Toast(Loc.T("pair_lock_refuse")); }
                Haptics.Light();
                return;
            }

            if (selected == null)
            {
                Select(t);
                return;
            }
            if (selected == t)
            {
                selected.SetSelected(false);
                selected = null;
                AudioFx.Play(Sfx.Click, 0.8f);
                return;
            }

            var first = selected;
            if (first.Type == t.Type)
            {
                var result = Model.TryMatch(first.Cell, t.Cell);
                if (result != null)
                {
                    selected = null;
                    DoMatch(result, first, t);
                    return;
                }
            }
            // mismatch
            first.SetSelected(false);
            t.SetSelected(false);
            selected = null;
            first.ErrorShake();
            t.ErrorShake();
            AudioFx.PlayForSelectedPack(Sfx.OhNo);
            Haptics.Error();
            Mismatched?.Invoke();
        }

        private void Select(TileView t)
        {
            selected = t;
            t.SetSelected(true);
            AudioFx.PlayForSelectedPack(Sfx.Select, 1f + UnityEngine.Random.Range(-0.05f, 0.05f));
        }

        private void DoMatch(MatchResult result, TileView a, TileView b)
        {
            ClearHint();
            tiles.Remove(a.Cell);
            tiles.Remove(b.Cell);
            var color = burstColors[a.Type % burstColors.Length];
            DrawPath(result.Path, color);
            a.PlayRemove(color, null);
            b.PlayRemove(color, null);
            Haptics.Medium();

            foreach (var cell in result.Thawed)
                if (tiles.TryGetValue(cell, out var tv)) tv.SetFrozen(false, true);

            Matched?.Invoke(result, a, b);

            float shiftDelay = 0.22f;
            busyUntil = Time.unscaledTime + (result.Moves.Count > 0 ? 0.42f : 0.12f);
            if (result.Moves.Count > 0)
            {
                // Re-key tiles first (moves are ordered so targets are always free), then animate.
                var moving = new List<(TileView t, Cell to)>();
                foreach (var m in result.Moves)
                {
                    if (!tiles.TryGetValue(m.From, out var tv)) continue;
                    tiles.Remove(m.From);
                    moving.Add((tv, m.To));
                }
                foreach (var (tv, to) in moving)
                {
                    tv.Cell = to;
                    tiles[to] = tv;
                    tv.MoveTo(TilePos(to), shiftDelay);
                }
                Tween.Delay(shiftDelay + 0.05f, SortSiblings);
                if (moving.Count > 0) Tween.Delay(shiftDelay, () => AudioFx.Play(Sfx.Whoosh, 1.4f, 0.5f));
            }

            if (Model.Remaining == 0)
            {
                InputEnabled = false;
                Tween.Delay(0.5f, () => Cleared?.Invoke());
                return;
            }
            if (!Model.HasAnyMove())
            {
                busyUntil = Time.unscaledTime + 1.2f;
                Tween.Delay(0.6f, () =>
                {
                    App.I.Toast(Loc.T("no_moves"));
                    Shuffle();
                    AutoShuffled?.Invoke();
                });
            }
        }

        // ------------------------------------------------------------ path line

        private void DrawPath(List<Cell> path, Color color)
        {
            if (path == null || path.Count < 2) return;
            var root = UIKit.Rect("Path", lineLayer);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            float glowW = cellW * 0.36f, coreW = cellW * 0.12f;
            float total = 0;
            for (int i = 1; i < path.Count; i++) total += Vector2.Distance(CellCenter(path[i - 1]), CellCenter(path[i]));

            float acc = 0;
            for (int i = 1; i < path.Count; i++)
            {
                var p0 = CellCenter(path[i - 1]);
                var p1 = CellCenter(path[i]);
                float len = Vector2.Distance(p0, p1);
                float start = acc / Mathf.Max(1, total);
                acc += len;
                float end = acc / Mathf.Max(1, total);
                Segment(root, p0, p1, glowW, Color.Lerp(color, UIKit.Gold, 0.5f), start, end);
                Segment(root, p0, p1, coreW, Color.white, start, end);
            }
            foreach (var c in path)
            {
                var dot = UIKit.Img(root, Art.Fx("spark"), "Corner", false, Color.white);
                dot.rectTransform.Place(new Vector2(0.5f, 0.5f), CellCenter(c), Vector2.one * cellW * 0.5f);
                dot.rectTransform.localScale = Vector3.zero;
                dot.rectTransform.ScaleTo(1f, 0.2f, Ease.OutBack);
            }
            cg.FadeTo(0, 0.25f, Ease.InQuad, () => { if (root) Destroy(root.gameObject); }, 0.28f);
        }

        private void Segment(RectTransform parent, Vector2 a, Vector2 b, float width, Color color, float t0, float t1)
        {
            var img = UIKit.Img(parent, Art.Fx("line"), "Seg", false, color);
            img.preserveAspect = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0, 0.5f);
            var d = b - a;
            float len = d.magnitude;
            rt.anchoredPosition = a;
            rt.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            rt.sizeDelta = new Vector2(0, width);
            const float drawTime = 0.14f;
            Tween.Run(rt, "grow", drawTime * Mathf.Max(0.05f, t1 - t0), Ease.Linear,
                p => { if (rt) rt.sizeDelta = new Vector2(len * p + width * 0.5f, width); }, null, drawTime * t0);        }

        // ------------------------------------------------------------ helpers & tools

        public bool ShowHint()
        {
            ClearHint();
            if (Model == null || !Model.FindAnyPair(out var a, out var b)) return false;
            if (!tiles.TryGetValue(a, out var ta) || !tiles.TryGetValue(b, out var tb)) return false;
            ta.SetHint(true);
            tb.SetHint(true);
            ta.transform.Punch(0.15f);
            tb.transform.Punch(0.15f);
            hint = (ta, tb);
            return true;
        }

        private void ClearHint()
        {
            if (hint.HasValue)
            {
                if (hint.Value.a) hint.Value.a.SetHint(false);
                if (hint.Value.b) hint.Value.b.SetHint(false);
                hint = null;
            }
        }

        public void Shuffle()
        {
            if (Model == null || Model.Remaining == 0) return;
            ClearHint();
            if (selected != null) { selected.SetSelected(false); selected = null; }
            Model.ShuffleSolvable(rng);
            AudioFx.Play(Sfx.Shuffle);
            Haptics.Medium();
            busyUntil = Time.unscaledTime + 0.9f;
            int i = 0;
            foreach (var kv in tiles)
            {
                var t = kv.Value;
                if (t.IsStone) continue;
                int type = Model.Get(kv.Key);
                t.Type = type;
                t.SpinSwap(pictures[type % pictures.Length], isPhoto[type % isPhoto.Length], Model.IsFrozen(kv.Key), (i++ % 12) * 0.02f);
            }
        }

        public void SetInteractive(bool on) => InputEnabled = on;

        public void DebugMatchAny()
        {
            // Prefer a pair with a bent path so the line effect is visible.
            var pairs = Model.AllPairs();
            pairs.Sort((p, q) => (Model.FindPath(q.Item1, q.Item2).Count).CompareTo(Model.FindPath(p.Item1, p.Item2).Count));
            if (pairs.Count == 0) return;
            busyUntil = 0;
            OnTileClicked(tiles[pairs[0].Item1]);
            OnTileClicked(tiles[pairs[0].Item2]);
        }

        public void DebugSelectAny()
        {
            foreach (var t in tiles.Values)
                if (!t.IsStone && !t.Frozen && (!hint.HasValue || (t != hint.Value.a && t != hint.Value.b))) { busyUntil = 0; OnTileClicked(t); return; }
        }

        internal static Color AverageColor(Sprite s)
        {
            if (s == null) return UIKit.Gold;
            try
            {
                var tex = s.texture;
                if (!tex.isReadable) return UIKit.Gold;
                var px = tex.GetPixels(0, 0, tex.width, tex.height);
                Color sum = Color.clear;
                float n = 0;
                for (int i = 0; i < px.Length; i += 37)
                {
                    if (px[i].a < 0.5f) continue;
                    sum += px[i];
                    n++;
                }
                if (n < 1) return UIKit.Gold;
                var c = sum / n;
                Color.RGBToHSV(c, out var h, out var sat, out var v);
                return Color.HSVToRGB(h, Mathf.Clamp01(sat * 1.3f + 0.1f), Mathf.Clamp01(v * 1.1f + 0.1f));
            }
            catch
            {
                return UIKit.Gold;
            }
        }
    }
}
