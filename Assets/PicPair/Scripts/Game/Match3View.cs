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
    public sealed class Match3View : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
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
        private Image[,] blocks;
        private RectTransform cellLayer, pieceLayer, fxLayer;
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
            v.pieceLayer = UIKit.Rect("Pieces", rt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            v.fxLayer = UIKit.Rect("Fx", rt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return v;
        }

        public void Clear()
        {
            StopAllCoroutines();
            Busy = false;
            foreach (Transform layer in new Transform[] { cellLayer, pieceLayer, fxLayer })
                for (int i = layer.childCount - 1; i >= 0; i--) Destroy(layer.GetChild(i).gameObject);
            views = null;
            blocks = null;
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
            blocks = new Image[board.Rows, board.Cols];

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
                    if (board[r, c].IsBlock) MakeBlock(r, c, board.IceAt(r, c));
                }
            for (int r = 0; r < board.Rows; r++)
                for (int c = 0; c < board.Cols; c++)
                {
                    var t = Spawn(board[r, c], r, c);
                    if (t != null) t.Appear(0.1f + (r + c) * 0.03f);
                    else { var bt = blocks[r, c].rectTransform; bt.localScale = Vector3.zero; bt.ScaleTo(1f, 0.4f, Ease.OutBack, null, 0.1f + (r + c) * 0.03f); }
                }
            Sort();
            idle = 0;
        }

        /// <summary>An ice block fills the whole cell: there is no piece under it.</summary>
        private void MakeBlock(int r, int c, int layers)
        {
            var b = UIKit.Img(pieceLayer, Art.Tile(layers >= 2 ? "tile_iceblock2" : "tile_iceblock"), "IceBlock", false);
            b.raycastTarget = false;
            b.rectTransform.Place(new Vector2(0.5f, 0.5f), PiecePos(r, c), new Vector2(TileView.SpriteW * tileScale, TileView.SpriteH * tileScale));
            blocks[r, c] = b;
        }

        public Vector2 Centre(int r, int c) =>
            new Vector2((c - (Model.Cols - 1) * 0.5f) * cell, -(r - (Model.Rows - 1) * 0.5f) * cell);

        private Vector2 PiecePos(int r, int c) => Centre(r, c) + new Vector2(0, -TileView.FaceLift * tileScale);

        /// <summary>Makes the view for a piece (none for an ice block). Locked cells get their padlock.</summary>
        private TileView Spawn(M3Piece p, int r, int c)
        {
            if (p.IsBlock) return null;
            var t = TileView.Create(pieceLayer, tileScale);
            int type = p.Type;
            var pic = type >= 0 && type < pictures.Length ? pictures[type] : null;
            t.Setup(default, type, false, false, pic, type >= 0 && type < isPhoto.Length && isPhoto[type]);
            t.SetSpecial(p.Special);
            t.Rt.anchoredPosition = PiecePos(r, c);
            t.Clicked = OnTileClicked;
            if (r >= 0)
            {
                views[r, c] = t;
                t.SetLock(Model.LockAt(r, c), false);
            }
            return t;
        }

        private void Sort()
        {
            int i = 0;
            for (int r = 0; r < Model.Rows; r++)
                for (int c = 0; c < Model.Cols; c++)
                {
                    if (views[r, c] != null) views[r, c].transform.SetSiblingIndex(i++);
                    if (blocks[r, c] != null) blocks[r, c].transform.SetSiblingIndex(i++);
                }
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
            if (Model.IsFixed(at)) { Select(null); Refuse(at); return; }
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
            if (Model.IsFixed(a) || Model.IsFixed(b)) { Refuse(Model.IsFixed(a) ? a : b); return; }
            var result = Model.Swap(a, b);
            StartCoroutine(PlaySwap(a, b, result));
        }

        private float refusedAt = -10f;

        /// <summary>Ice blocks and locked pieces don't move: shake them and say why (not too often).</summary>
        private void Refuse(M3Cell p)
        {
            var v = views[p.R, p.C];
            if (v != null) v.ErrorShake();
            var b = blocks[p.R, p.C];
            if (b != null) b.transform.Punch(0.12f, 0.3f);
            AudioFx.Play(b != null ? Sfx.Ice : Sfx.Error, b != null ? 0.7f : 1.2f, 0.6f);
            Haptics.Light();
            if (Time.unscaledTime - refusedAt > 3f)
            {
                refusedAt = Time.unscaledTime;
                App.I.Toast(Loc.T(b != null ? "m3_block_refuse" : "m3_lock_refuse"));
            }
        }

        /// <summary>Taps that land on an ice block (blocks have no view of their own): hammer it or explain.</summary>
        public void OnPointerClick(PointerEventData e)
        {
            if (!CanAct || dragUsed || e.dragging) return;
            var at = CellAt(e);
            if (at == null || !Model[at.Value].IsBlock) return;
            if (HammerMode)
            {
                HammerMode = false;
                Select(null);
                StartCoroutine(Play(Model.Smash(at.Value), true));
                return;
            }
            Select(null);
            Refuse(at.Value);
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
            foreach (var (p, kind) in w.Triggered) Blast(p, kind, w);
            if (w.Triggered.Count > 0)
            {
                AudioFx.Play(Sfx.Shuffle, 1.2f);
                Haptics.Medium();
            }

            // 2) cleared pieces pop
            float pitch = 1f + Mathf.Min(wave - 1, 8) * 0.07f;
            AudioFx.Play(Sfx.Match, pitch);
            // Locks first: a lock that opens pops off, then the piece under it is cleared like any other.
            foreach (var (p, locks) in w.Locks)
            {
                var t = views[p.R, p.C];
                if (t == null) continue;
                if (locks > 0) t.SetSpecial(M3Special.None); // a double lock keeps the piece; its special has gone off
                t.SetLock(locks, true);
            }
            foreach (var (p, piece) in w.Cleared)
            {
                var t = views[p.R, p.C];
                views[p.R, p.C] = null;
                if (t == null) continue;
                var col = piece.Type >= 0 && piece.Type < burst.Length ? burst[piece.Type] : UIKit.Gold;
                // smaller bursts when specials go off, so their beams and blasts stay readable
                bool blast = w.Triggered.Count > 0;
                t.PlayRemove(col, null, blast ? 0.45f : 0.7f, blast ? 6 : 12);
            }
            foreach (var (p, layers) in w.Ice) HitBlock(p, layers);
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

        /// <summary>An ice block takes a hit: a thick block cracks down to a thin one, a thin one shatters and frees
        /// its cell.</summary>
        private void HitBlock(M3Cell p, int layers)
        {
            var b = blocks[p.R, p.C];
            if (b == null) return;
            var ice = new Color(0.72f, 0.9f, 1f);
            Fx.Burst(b.rectTransform, ice, 10, 420f, 34f * tileScale * 4);
            if (layers > 0)
            {
                b.sprite = Art.Tile(layers >= 2 ? "tile_iceblock2" : "tile_iceblock");
                b.transform.Punch(0.18f, 0.3f);
                return;
            }
            blocks[p.R, p.C] = null;
            Fx.Burst(b.rectTransform, Color.white, 8, 600f, 26f * tileScale * 4);
            var rt = b.rectTransform;
            Tween.Run(b, "shatter", 0.28f, Ease.OutQuad, k =>
            {
                if (!b) return;
                rt.localScale = Vector3.one * (1f + 0.3f * k);
                rt.localEulerAngles = new Vector3(0, 0, 12f * k);
                b.color = new Color(1, 1, 1, 1 - k);
            }, () => { if (b) Destroy(b.gameObject); });
        }

        /// <summary>Shows what a special does as it goes off: a beam racing to both ends of its row/column, a 3x3
        /// shock square for a bomb, or zaps from a rainbow star to every tile it clears.</summary>
        private void Blast(M3Cell p, M3Special kind, M3Cascade w)
        {
            var centre = Centre(p.R, p.C);
            Flash(centre, cell * 1.6f, Color.white, 0.3f);
            switch (kind)
            {
                case M3Special.LineH:
                case M3Special.LineV:
                {
                    bool h = kind == M3Special.LineH;
                    // two half-beams growing from the special to the board edges
                    float toMin = h ? centre.x - Centre(0, 0).x + cell * 0.5f : Centre(Model.Rows - 1, 0).y - centre.y - cell * 0.5f;
                    float toMax = h ? Centre(0, Model.Cols - 1).x - centre.x + cell * 0.5f : Centre(0, 0).y - centre.y + cell * 0.5f;
                    HalfBeam(centre, h, -1, Mathf.Abs(toMin));
                    HalfBeam(centre, h, 1, Mathf.Abs(toMax));
                    break;
                }
                case M3Special.Bomb:
                {
                    var sq = UIKit.Img(fxLayer, Art.Ui("white"), "Shock", false, new Color(1f, 0.6f, 0.2f, 0.75f));
                    sq.preserveAspect = false;
                    var rt = sq.rectTransform;
                    rt.Place(new Vector2(0.5f, 0.5f), centre, Vector2.one * cell * 3f);
                    Tween.Run(sq, "shock", 0.5f, Ease.Linear, k =>
                    {
                        if (!sq) return;
                        rt.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.05f, Tween.Evaluate(Ease.OutBack, Mathf.Min(1, k * 2.5f)));
                        sq.color = new Color(1f, 0.55f + 0.25f * k, 0.15f, 0.8f * (1 - k * k));
                    }, () => { if (sq) Destroy(sq.gameObject); });
                    Flash(centre, cell * 4.5f, new Color(1f, 0.55f, 0.2f), 0.45f);
                    Shake(cell * 0.12f);
                    break;
                }
                case M3Special.Rainbow:
                {
                    Flash(centre, cell * 9f, Color.white, 0.5f);
                    int n = 0;
                    foreach (var (q, _) in w.Cleared)
                    {
                        if (q.Equals(p) || n++ > 24) continue;
                        Zap(centre, Centre(q.R, q.C), Color.HSVToRGB(Mathf.Repeat(n * 0.13f, 1f), 0.55f, 1f), n * 0.012f);
                    }
                    break;
                }
            }
        }

        private void HalfBeam(Vector2 from, bool horizontal, int dir, float length)
        {
            if (length < 1) return;
            var beam = UIKit.Img(fxLayer, Art.Fx("line"), "Beam", false, new Color(1f, 0.78f, 0.2f, 1f));
            beam.preserveAspect = false;
            var rt = beam.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = from;
            rt.localEulerAngles = new Vector3(0, 0, horizontal ? (dir > 0 ? 0 : 180) : (dir > 0 ? 90 : 270));
            float thick = cell * 0.8f;
            BeamCore(beam);
            var tip = UIKit.Img(fxLayer, Art.Fx("spark"), "Tip", false, Color.white);
            var trt = tip.rectTransform;
            trt.Place(new Vector2(0.5f, 0.5f), from, Vector2.one * cell * 0.9f);
            Vector2 axis = horizontal ? new Vector2(dir, 0) : new Vector2(0, dir);
            Tween.Run(beam, "beam", 0.42f, Ease.Linear, k =>
            {
                if (!beam) return;
                float grow = Tween.Evaluate(Ease.OutCubic, Mathf.Min(1f, k / 0.45f));
                rt.sizeDelta = new Vector2(length * grow, thick * (1f - 0.6f * k));
                beam.color = new Color(1f, 0.78f, 0.2f, k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f);
                if (tip)
                {
                    trt.anchoredPosition = from + axis * length * grow;
                    trt.localEulerAngles = new Vector3(0, 0, k * 360f);
                    tip.color = new Color(1, 1, 1, 1f - k);
                }
            }, () =>
            {
                if (beam) Destroy(beam.gameObject);
                if (tip) Destroy(tip.gameObject);
            });
        }

        /// <summary>White-hot centre line inside a beam (fades with the beam).</summary>
        private static void BeamCore(Image beam)
        {
            var core = UIKit.Img(beam.transform, Art.Fx("line"), "Core", false, Color.white);
            core.preserveAspect = false;
            var c = core.rectTransform;
            c.anchorMin = new Vector2(0, 0.3f);
            c.anchorMax = new Vector2(1, 0.7f);
            c.offsetMin = c.offsetMax = Vector2.zero;
            Tween.Run(core, "core", 100f, Ease.Linear, _ => { if (core && beam) core.color = new Color(1, 1, 1, beam.color.a); });
        }

        private void Zap(Vector2 from, Vector2 to, Color color, float delay)
        {
            var d = to - from;
            var line = UIKit.Img(fxLayer, Art.Fx("line"), "Zap", false, new Color(color.r, color.g, color.b, 0f));
            line.preserveAspect = false;
            var rt = line.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = from;
            rt.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            rt.sizeDelta = new Vector2(0, cell * 0.36f);
            BeamCore(line);
            Tween.Run(line, "zap", 0.4f, Ease.Linear, k =>
            {
                if (!line) return;
                rt.sizeDelta = new Vector2(d.magnitude * Mathf.Min(1f, k * 3f), cell * 0.36f);
                line.color = new Color(color.r, color.g, color.b, k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f);
            }, () => { if (line) Destroy(line.gameObject); }, delay);
        }

        private void Flash(Vector2 at, float size, Color color, float dur)
        {
            var ring = UIKit.Img(fxLayer, Art.Fx("glow"), "Flash", false, color);
            var rt = ring.rectTransform;
            rt.Place(new Vector2(0.5f, 0.5f), at, Vector2.one * size * 0.4f);
            Tween.Run(ring, "flash", dur, Ease.OutCubic, k =>
            {
                if (!ring) return;
                rt.localScale = Vector3.one * (1 + k * 1.5f);
                ring.color = new Color(color.r, color.g, color.b, 1 - k);
            }, () => { if (ring) Destroy(ring.gameObject); });
        }

        /// <summary>Brief board shake for big blasts.</summary>
        private void Shake(float amount)
        {
            var rt = pieceLayer;
            Tween.Run(rt, "shake", 0.3f, Ease.Linear, k =>
            {
                if (!rt) return;
                float a = amount * (1 - k);
                rt.anchoredPosition = new Vector2(Mathf.Sin(k * 60f) * a, Mathf.Cos(k * 47f) * a * 0.6f);
            }, () => { if (rt) rt.anchoredPosition = Vector2.zero; });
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
                    if (t != null) t.Appear((r + c) * 0.02f);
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

        /// <summary>Screenshot tour: turn a few free pieces into each kind of special.</summary>
        public void DebugSpecials()
        {
            if (Model == null || Busy) return;
            var kinds = new[] { M3Special.LineH, M3Special.LineV, M3Special.Bomb, M3Special.Rainbow };
            int k = 0;
            for (int r = 1; r < Model.Rows && k < kinds.Length; r += 2)
                for (int c = 1 + r % 3; c < Model.Cols && k < kinds.Length; c += 3)
                {
                    if (Model.IsFixed(r, c) || views[r, c] == null) continue;
                    var p = Model[r, c];
                    Model.Set(r, c, new M3Piece(kinds[k] == M3Special.Rainbow ? -1 : p.Type, kinds[k]));
                    views[r, c].SetSpecial(kinds[k]);
                    k++;
                }
        }

        /// <summary>Screenshot tour: set off the first special on the board (as if hammered).</summary>
        public void DebugBlast(M3Special kind)
        {
            if (Model == null || Busy) return;
            for (int r = 0; r < Model.Rows; r++)
                for (int c = 0; c < Model.Cols; c++)
                    if (Model[r, c].Special == kind) { StartCoroutine(Play(Model.Smash(new M3Cell(r, c)), true)); return; }
        }
    }
}
