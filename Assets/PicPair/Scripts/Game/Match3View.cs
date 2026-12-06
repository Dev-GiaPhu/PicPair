using System;
using System.Collections;
using System.Collections.Generic;
using PicPair.Core;
using PicPair.Services;
using PicPair.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>
    /// Draws an <see cref="M3Board"/> with the same chunky tiles as the pair mode and plays back every swap:
    /// drag a piece onto a neighbour (or tap one, then the other) to swap them.
    /// </summary>
    public sealed class Match3View : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public M3Board Model { get; private set; }
        public RectTransform Rt { get; private set; }
        public bool InputEnabled;
        public bool Busy { get; private set; }
        public bool HammerMode;

        /// <summary>Called after a move has fully played out (valid or not, swap or hammer).</summary>
        public event Action<M3Result, bool> MoveFinished;
        /// <summary>Called for each wave so the HUD can count goals and score as pieces vanish.</summary>
        public event Action<M3Cascade, int> WavePlayed;

        private TileView[,] views;
        private Image[,] iceViews;
        private RectTransform cellLayer, iceLayer, pieceLayer, fxLayer;
        private Sprite[] pictures;
        private bool[] isPhoto;
        private Color[] burst;
        private float cell, tileScale;
        private TileView selected;
        private M3Cell? dragFrom;
        private bool dragUsed;
        private float idle;
        private (M3Cell a, M3Cell b)? hint;
        public int[] Collected;

        public static Match3View Create(RectTransform parent)
        {
            var rt = UIKit.Rect("Match3", parent).Stretch();
            var v = rt.gameObject.AddComponent<Match3View>();
            v.Rt = rt;
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            v.cellLayer = UIKit.Rect("Cells", rt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            v.iceLayer = UIKit.Rect("IceUnder", rt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            v.pieceLayer = UIKit.Rect("Pieces", rt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            v.fxLayer = UIKit.Rect("Fx", rt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return v;
        }

        public void Clear()
        {
            StopAllCoroutines();
            Busy = false;
            foreach (Transform layer in new Transform[] { cellLayer, iceLayer, pieceLayer, fxLayer })
                for (int i = layer.childCount - 1; i >= 0; i--) Destroy(layer.GetChild(i).gameObject);
            views = null;
            iceViews = null;
            selected = null;
            hint = null;
            Model = null;
        }

        public void Build(M3Board board, Sprite[] typePictures, bool[] typeIsPhoto)
        {
            Clear();
            Model = board;
            pictures = typePictures;
            isPhoto = typeIsPhoto;
            burst = new Color[pictures.Length];
            for (int i = 0; i < pictures.Length; i++) burst[i] = BoardView.AverageColor(pictures[i]);
            Collected = new int[pictures.Length];

            var area = Rt.rect.size;
            cell = Mathf.Min(area.x / (board.Cols + 0.4f), area.y / (board.Rows + 0.4f));
            tileScale = cell * 0.96f / TileView.FaceW;
            views = new TileView[board.Rows, board.Cols];
            iceViews = new Image[board.Rows, board.Cols];

            // Board plate with a soft checker so empty cells read as slots.
            var plate = UIKit.Img(cellLayer, Art.Ui("pill_dark"), "Plate", true);
            plate.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell * board.Cols + cell * 0.3f, cell * board.Rows + cell * 0.3f));
            plate.pixelsPerUnitMultiplier = 0.6f;
            for (int r = 0; r < board.Rows; r++)
                for (int c = 0; c < board.Cols; c++)
                {
                    var slot = UIKit.Img(cellLayer, Art.Ui("white"), "Slot", false, new Color(1, 1, 1, (r + c) % 2 == 0 ? 0.09f : 0.03f));
                    slot.preserveAspect = false;
                    slot.rectTransform.Place(new Vector2(0.5f, 0.5f), Centre(r, c), new Vector2(cell, cell));
                    int ice = board.IceAt(r, c);
                    if (ice > 0)
                    {
                        var iv = UIKit.Img(iceLayer, Art.Tile("tile_ice"), "Ice", false);
                        iv.rectTransform.Place(new Vector2(0.5f, 0.5f), PiecePos(r, c), new Vector2(TileView.SpriteW * tileScale * 1.02f, TileView.SpriteH * tileScale * 1.02f));
                        iceViews[r, c] = iv;
                        SetIceLook(r, c, ice);
                    }
                }
            for (int r = 0; r < board.Rows; r++)
                for (int c = 0; c < board.Cols; c++)
                {
                    var t = Spawn(board[r, c], r, c);
                    t.Appear(0.1f + (r + c) * 0.03f);
                }
            Sort();
            idle = 0;
        }

        private void SetIceLook(int r, int c, int layers)
        {
            var iv = iceViews[r, c];
            if (iv == null) return;
            // Ice sits over the cell and its piece; thicker ice is more opaque.
            iv.transform.SetParent(fxLayer.parent, false);
            iv.transform.SetSiblingIndex(fxLayer.GetSiblingIndex());
            iv.color = layers >= 2 ? new Color(0.72f, 0.84f, 1f, 1f) : new Color(1, 1, 1, 0.92f);
            iv.rectTransform.localScale = Vector3.one * (layers >= 2 ? 1.05f : 1f);
        }

        public Vector2 Centre(int r, int c) =>
            new Vector2((c - (Model.Cols - 1) * 0.5f) * cell, -(r - (Model.Rows - 1) * 0.5f) * cell);

        private Vector2 PiecePos(int r, int c) => Centre(r, c) + new Vector2(0, -TileView.FaceLift * tileScale);

        private TileView Spawn(M3Piece p, int r, int c)
        {
            var t = TileView.Create(pieceLayer, tileScale);
            int type = p.Type;
            var pic = type >= 0 && type < pictures.Length ? pictures[type] : null;
            t.Setup(default, type, false, false, pic, type >= 0 && type < isPhoto.Length && isPhoto[type]);
            t.SetSpecial(p.Special);
            t.Rt.anchoredPosition = PiecePos(r, c);
            t.Clicked = OnTileClicked;
            if (r >= 0) views[r, c] = t;
            return t;
        }

        private void Sort()
        {
            for (int r = 0; r < Model.Rows; r++)
                for (int c = 0; c < Model.Cols; c++)
                    if (views[r, c] != null) views[r, c].transform.SetSiblingIndex(r * Model.Cols + c);
        }

        private bool Find(TileView t, out M3Cell at)
        {
            at = default;
            if (views == null) return false;
            for (int r = 0; r < Model.Rows; r++)
                for (int c = 0; c < Model.Cols; c++)
                    if (views[r, c] == t) { at = new M3Cell(r, c); return true; }
            return false;
        }

        // ------------------------------------------------------------ input

        private bool CanAct => InputEnabled && !Busy && Model != null && !App.I.HasDialog;

        private void OnTileClicked(TileView t)
        {
            if (!CanAct || dragUsed) { dragUsed = false; return; }
            if (!Find(t, out var at)) return;
            if (HammerMode)
            {
                HammerMode = false;
                Select(null);
                StartCoroutine(Play(Model.Smash(at), true));
                return;
            }
            if (selected == null) { Select(t); return; }
            if (selected == t) { Select(null); AudioFx.Play(Sfx.Click, 0.8f); return; }
            Find(selected, out var from);
            if (from.IsNextTo(at))
            {
                Select(null);
                TrySwap(from, at);
            }
            else Select(t);
        }

        private void Select(TileView t)
        {
            if (selected != null) selected.SetSelected(false);
            selected = t;
            if (t != null)
            {
                t.SetSelected(true);
                AudioFx.Play(Sfx.Select, 1f + UnityEngine.Random.Range(-0.05f, 0.05f));
            }
        }

        private M3Cell? CellAt(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pieceLayer, e.position, e.pressEventCamera, out var local)) return null;
            int c = Mathf.RoundToInt(local.x / cell + (Model.Cols - 1) * 0.5f);
            int r = Mathf.RoundToInt(-local.y / cell + (Model.Rows - 1) * 0.5f);
            var p = new M3Cell(r, c);
            return Model.InBounds(p) ? p : (M3Cell?)null;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            dragFrom = CanAct && !HammerMode && Model != null ? CellAt(new PointerEventData(EventSystem.current) { position = e.pressPosition }) : null;
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragFrom == null || !CanAct) return;
            var delta = e.position - e.pressPosition;
            float scaleF = Rt.lossyScale.x > 0 ? Rt.lossyScale.x : 1f;
            if (delta.magnitude / scaleF < cell * 0.35f) return;
            var from = dragFrom.Value;
            dragFrom = null;
            dragUsed = true;
            var to = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                ? new M3Cell(from.R, from.C + (delta.x > 0 ? 1 : -1))
                : new M3Cell(from.R + (delta.y > 0 ? -1 : 1), from.C);
            Select(null);
            if (Model.InBounds(to)) TrySwap(from, to);
        }

        public void OnEndDrag(PointerEventData e)
        {
            dragFrom = null;
            Tween.Delay(0.05f, () => dragUsed = false);
        }

        private void TrySwap(M3Cell a, M3Cell b)
        {
            var result = Model.Swap(a, b);
            StartCoroutine(PlaySwap(a, b, result));
        }

        // ------------------------------------------------------------ playback

        private IEnumerator PlaySwap(M3Cell a, M3Cell b, M3Result result)
        {
            Busy = true;
            ClearHint();
            var ta = views[a.R, a.C];
            var tb = views[b.R, b.C];
            const float dur = 0.16f;
            ta.Rt.MoveTo(PiecePos(b.R, b.C), dur, Ease.OutQuad);
            tb.Rt.MoveTo(PiecePos(a.R, a.C), dur, Ease.OutQuad);
            AudioFx.Play(Sfx.Whoosh, 1.5f, 0.5f);
            yield return Wait(dur);
            if (!result.Valid)
            {
                ta.Rt.MoveTo(PiecePos(a.R, a.C), dur, Ease.OutQuad);
                tb.Rt.MoveTo(PiecePos(b.R, b.C), dur, Ease.OutQuad);
                ta.ErrorShake();
                tb.ErrorShake();
                AudioFx.Play(Sfx.Error);
                Haptics.Light();
                yield return Wait(dur);
                Busy = false;
                MoveFinished?.Invoke(result, false);
                yield break;
            }
            views[a.R, a.C] = tb;
            views[b.R, b.C] = ta;
            yield return Play(result, false);
        }

        private IEnumerator Play(M3Result result, bool hammer)
        {
            Busy = true;
            ClearHint();
            if (!result.Valid) { Busy = false; yield break; }
            int wave = 0;
            foreach (var cascade in result.Cascades)
            {
                wave++;
                yield return PlayWave(cascade, wave);
            }
            Sort();
            if (result.Shuffled)
            {
                App.I.Toast(Loc.T("no_moves"));
                yield return Wait(0.4f);
                yield return Reshuffle();
            }
            Busy = false;
            idle = 0;
            MoveFinished?.Invoke(result, hammer);
        }

        private IEnumerator PlayWave(M3Cascade w, int wave)
        {
            // 1) blasts of special pieces
            foreach (var (p, kind) in w.Triggered) Blast(p, kind);
            if (w.Triggered.Count > 0)
            {
                AudioFx.Play(Sfx.Shuffle, 1.2f);
                Haptics.Medium();
            }

            // 2) cleared pieces pop
            float pitch = 1f + Mathf.Min(wave - 1, 8) * 0.07f;
            AudioFx.Play(Sfx.Match, pitch);
            foreach (var (p, piece) in w.Cleared)
            {
                var t = views[p.R, p.C];
                views[p.R, p.C] = null;
                if (t == null) continue;
                var col = piece.Type >= 0 && piece.Type < burst.Length ? burst[piece.Type] : UIKit.Gold;
                t.PlayRemove(col, null);
            }
            foreach (var (p, layers) in w.Ice)
            {
                var iv = iceViews[p.R, p.C];
                if (iv == null) continue;
                Fx.Burst(iv.rectTransform, new Color(0.75f, 0.92f, 1f), 8, 380f, 30f);
                if (layers <= 0)
                {
                    iceViews[p.R, p.C] = null;
                    iv.rectTransform.ScaleTo(1.25f, 0.25f, Ease.OutQuad);
                    iv.ColorTo(new Color(1, 1, 1, 0), 0.25f, Ease.OutQuad, () => { if (iv) Destroy(iv.gameObject); });
                }
                else SetIceLook(p.R, p.C, layers);
            }
            if (w.Ice.Count > 0) AudioFx.Play(Sfx.Ice, 1.1f);

            // 3) new specials pop up in place
            foreach (var (p, piece) in w.Created)
            {
                var old = views[p.R, p.C];
                if (old != null) Destroy(old.gameObject);
                var t = Spawn(piece, p.R, p.C);
                t.Visual.localScale = Vector3.zero;
                t.Visual.ScaleTo(1f, 0.35f, Ease.OutBack);
                Fx.Burst(t.Rt, UIKit.Gold, 12, 520f, 40f * tileScale * 4);
                AudioFx.Play(Sfx.Star, 1.2f);
            }
            foreach (var (_, piece) in w.Cleared) if (piece.Type >= 0 && piece.Type < Collected.Length) Collected[piece.Type]++;
            foreach (var (_, piece) in w.Created) if (piece.Type >= 0 && piece.Type < Collected.Length) Collected[piece.Type]++;
            WavePlayed?.Invoke(w, wave);
            yield return Wait(0.26f);

            // 4) everything falls; new pieces drop in from above the board
            float longest = 0;
            var moved = new TileView[Model.Rows, Model.Cols];
            foreach (var f in w.Falls)
            {
                TileView t;
                if (f.From.R < 0)
                {
                    t = Spawn(f.Piece, -1, f.To.C);
                    t.Rt.anchoredPosition = PiecePos(f.From.R, f.From.C);
                }
                else
                {
                    t = views[f.From.R, f.From.C];
                    views[f.From.R, f.From.C] = null;
                    if (t == null) continue;
                }
                moved[f.To.R, f.To.C] = t;
                int dist = f.To.R - f.From.R;
                float dur = 0.12f + 0.045f * dist;
                longest = Mathf.Max(longest, dur);
                t.Rt.MoveTo(PiecePos(f.To.R, f.To.C), dur, Ease.OutBounce);
            }
            for (int r = 0; r < Model.Rows; r++)
                for (int c = 0; c < Model.Cols; c++)
                    if (moved[r, c] != null) views[r, c] = moved[r, c];
            Sort();
            if (longest > 0) AudioFx.Play(Sfx.Pop, 0.9f, 0.5f);
            yield return Wait(longest + 0.04f);
        }

        /// <summary>A beam across the row/column, or a ring for a bomb.</summary>
        private void Blast(M3Cell p, M3Special kind)
        {
            var centre = Centre(p.R, p.C);
            if (kind == M3Special.LineH || kind == M3Special.LineV)
            {
                bool h = kind == M3Special.LineH;
                var beam = UIKit.Img(fxLayer, Art.Fx("line"), "Beam", false, new Color(1f, 0.95f, 0.6f, 1f));
                beam.preserveAspect = false;
                var rt = beam.rectTransform;
                rt.Place(new Vector2(0.5f, 0.5f), h ? new Vector2(0, centre.y) : new Vector2(centre.x, 0),
                    h ? new Vector2(cell * Model.Cols, cell * 0.5f) : new Vector2(cell * 0.5f, cell * Model.Rows));
                Tween.Run(beam, "beam", 0.35f, Ease.OutQuad, k =>
                {
                    if (!beam) return;
                    rt.localScale = h ? new Vector3(1, 1 - k * 0.8f, 1) : new Vector3(1 - k * 0.8f, 1, 1);
                    beam.color = new Color(1f, 0.95f, 0.6f, 1 - k);
                }, () => { if (beam) Destroy(beam.gameObject); });
            }
            else
            {
                var ring = UIKit.Img(fxLayer, Art.Fx("glow"), "Blast", false, kind == M3Special.Rainbow ? Color.white : new Color(1f, 0.6f, 0.25f, 1f));
                var rt = ring.rectTransform;
                rt.Place(new Vector2(0.5f, 0.5f), centre, Vector2.one * cell);
                float grow = kind == M3Special.Rainbow ? 9f : 4f;
                Tween.Run(ring, "blast", 0.4f, Ease.OutCubic, k =>
                {
                    if (!ring) return;
                    rt.localScale = Vector3.one * (1 + k * grow);
                    ring.color = new Color(ring.color.r, ring.color.g, ring.color.b, 1 - k);
                }, () => { if (ring) Destroy(ring.gameObject); });
            }
        }

        /// <summary>Like WaitForSecondsRealtime, but the clock stops while a dialog (pause, settings) is open,
        /// so a running cascade holds still until the player comes back.</summary>
        private static IEnumerator Wait(float seconds)
        {
            float t = 0;
            while (t < seconds)
            {
                yield return null;
                if (!App.I.GameplayPaused) t += Time.unscaledDeltaTime;
            }
            while (App.I.GameplayPaused) yield return null;
        }

        private IEnumerator Reshuffle()
        {
            AudioFx.Play(Sfx.Shuffle);
            for (int r = 0; r < Model.Rows; r++)
                for (int c = 0; c < Model.Cols; c++)
                    if (views[r, c] != null) Destroy(views[r, c].gameObject);
            for (int r = 0; r < Model.Rows; r++)
                for (int c = 0; c < Model.Cols; c++)
                {
                    var t = Spawn(Model[r, c], r, c);
                    t.Appear((r + c) * 0.02f);
                }
            Sort();
            yield return Wait(0.5f);
        }

        /// <summary>Shuffle booster.</summary>
        public void Shuffle()
        {
            if (Busy || Model == null) return;
            Model.Shuffle();
            StartCoroutine(Reshuffle());
        }

        // ------------------------------------------------------------ hints

        public bool ShowHint()
        {
            if (Model == null || Busy) return false;
            var m = Model.FindMove();
            if (m == null) return false;
            ClearHint();
            hint = m;
            var a = views[m.Value.a.R, m.Value.a.C];
            var b = views[m.Value.b.R, m.Value.b.C];
            if (a != null) { a.SetHint(true); a.transform.Punch(0.15f); }
            if (b != null) { b.SetHint(true); b.transform.Punch(0.15f); }
            return true;
        }

        private void ClearHint()
        {
            if (hint == null || views == null) return;
            var (a, b) = hint.Value;
            if (views[a.R, a.C] != null) views[a.R, a.C].SetHint(false);
            if (views[b.R, b.C] != null) views[b.R, b.C].SetHint(false);
            hint = null;
        }

        private void Update()
        {
            if (Model == null || Busy || !InputEnabled || App.I.HasDialog) return;
            idle += Time.unscaledDeltaTime;
            // A gentle nudge after a while without moving (free, does not use a hint).
            if (idle > 7f && hint == null && views != null)
            {
                var m = Model.FindMove();
                if (m != null)
                {
                    var a = views[m.Value.a.R, m.Value.a.C];
                    var b = views[m.Value.b.R, m.Value.b.C];
                    if (a != null) a.transform.Punch(0.12f);
                    if (b != null) b.transform.Punch(0.12f);
                }
                idle = 4.5f;
            }
        }

        // ------------------------------------------------------------ dev helpers

        public void DebugPlayAnyMove()
        {
            var m = Model?.FindMove();
            if (m != null && !Busy) TrySwap(m.Value.a, m.Value.b);
        }
    }
}
