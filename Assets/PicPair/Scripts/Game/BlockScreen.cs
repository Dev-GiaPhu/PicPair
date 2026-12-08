using System.Collections.Generic;
using PicPair.Core;
using PicPair.Services;
using PicPair.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>
    /// "Xếp khối": endless block puzzle. Drag the three offered picture blocks onto the 8x8 board; a full row or
    /// column clears. Clearing again within three placements keeps a streak for bonus points. The game ends when
    /// no offered block fits. Blocks show the animals or the player's own photo set.
    /// </summary>
    public sealed class BlockScreen : ScreenBase
    {
        private const int Types = 6, TipId = 300;
        private const float TrayCell = 52f;

        // HUD
        private TextMeshProUGUI scoreText, bestText, streakText, linesText, comboText;
        private readonly List<Image> pips = new List<Image>();
        private RectTransform boardArea, boardRt, tray;
        private readonly RectTransform[] slots = new RectTransform[BlockBoard.TraySize];

        // board view
        private RectTransform tileLayer, ghostLayer, hlLayer;
        private RectTransform[,] tiles;
        private readonly List<RectTransform> ghosts = new List<RectTransform>();
        private Image[] rowHl, colHl;
        private float cell;
        private Vector2 lastSize;

        private BlockBoard model;
        private Sprite[] pictures;
        private bool[] isPhoto;
        private Color[] colors;
        private readonly PieceView[] pieces = new PieceView[BlockBoard.TraySize];
        private int shownScore, bestAtStart;
        private bool running, over, bestToastShown;
        /// <summary>Bumped on every new game and when leaving, so delayed game-over steps of an old game do nothing.</summary>
        private int gameId;

        // drag
        private RectTransform dragLayer;
        private PieceView dragging;
        private int dragPointer;
        private Vector2 dragTarget;
        private Vector2 grabOffset;
        private bool touchLift;
        private int hoverRow = int.MinValue, hoverCol;

        private sealed class PieceView
        {
            public BlockPiece Piece;
            public RectTransform Rt;
            public CanvasGroup Group;
            public int Slot;
        }

        protected override void Build()
        {
            var top = UIKit.Rect("TopBar", Root);
            top.anchorMin = new Vector2(0, 1);
            top.anchorMax = new Vector2(1, 1);
            top.offsetMin = new Vector2(30, -150);
            top.offsetMax = new Vector2(-30, -20);

            var pause = UIKit.IconButton(top, "blue", "pause", 116, OpenPause);
            ((RectTransform)pause.transform).Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(116, 122), new Vector2(0, 0.5f));

            // Score: the one number that matters, big and in the middle.
            var scorePill = UIKit.Img(top, Art.Ui("pill_dark"), "Score", true).rectTransform;
            scorePill.Place(new Vector2(0.5f, 0.5f), new Vector2(-60, 0), new Vector2(460, 124));
            var sl = UIKit.LocText(scorePill, "score", 32, new Color(1, 1, 1, 0.8f), Art.SoftMaterial, TextAlignmentOptions.Left);
            sl.rectTransform.Stretch(34, 250, 0, 6);
            scoreText = UIKit.Text(scorePill, "0", 74, UIKit.Gold, Art.TitleMaterial, TextAlignmentOptions.Right);
            scoreText.rectTransform.Stretch(150, 34, 0, 8);
            scoreText.textWrappingMode = TextWrappingModes.NoWrap;

            var bestPill = UIKit.Img(top, Art.Ui("pill_dark"), "Best", true).rectTransform;
            bestPill.Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(400, 104), new Vector2(1, 0.5f));
            var star = UIKit.Img(bestPill, Art.Ui("star_full"), "Star");
            star.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(52, 4), new Vector2(78, 78));
            var bl = UIKit.LocText(bestPill, "best", 30, new Color(1, 1, 1, 0.8f), Art.SoftMaterial, TextAlignmentOptions.Left);
            bl.rectTransform.Stretch(100, 150, 0, 6);
            bestText = UIKit.Text(bestPill, "0", 48, Color.white, Art.SoftMaterial, TextAlignmentOptions.Right);
            bestText.rectTransform.Stretch(170, 30, 0, 6);
            bestText.textWrappingMode = TextWrappingModes.NoWrap;

            // Streak + lines (left)
            var info = UIKit.Panel(Root, "panel_blue", "Info").rectTransform;
            info.Place(new Vector2(0, 0.5f), new Vector2(30, -70), new Vector2(250, 560), new Vector2(0, 0.5f));
            var st = UIKit.LocText(info, "streak", 40, UIKit.Gold, Art.SoftMaterial);
            st.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(220, 56), new Vector2(0.5f, 1));
            streakText = UIKit.Text(info, "x0", 96, Color.white, Art.TitleMaterial);
            streakText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(220, 110), new Vector2(0.5f, 1));
            for (int i = 0; i < BlockBoard.StreakGrace; i++)
            {
                var pip = UIKit.Img(info, Art.Ui("circle"), "Pip" + i, false, new Color(1, 1, 1, 0.25f));
                pip.rectTransform.Place(new Vector2(0.5f, 1), new Vector2((i - 1) * 50, -228), new Vector2(34, 34));
                pips.Add(pip);
            }
            var ll = UIKit.LocText(info, "lines", 34, UIKit.Gold, Art.SoftMaterial);
            ll.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(230, 90), new Vector2(0.5f, 1));
            ll.enableAutoSizing = true;
            ll.fontSizeMin = 24;
            ll.fontSizeMax = 34;
            linesText = UIKit.Text(info, "0", 80, Color.white, Art.TitleMaterial);
            linesText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -390), new Vector2(220, 100), new Vector2(0.5f, 1));

            // Tray (right): three slots stacked
            tray = UIKit.Panel(Root, "panel_blue", "Tray").rectTransform;
            tray.Place(new Vector2(1, 0.5f), new Vector2(-30, -70), new Vector2(370, 870), new Vector2(1, 0.5f));
            for (int i = 0; i < slots.Length; i++)
            {
                var s = UIKit.Rect("Slot" + i, tray).Place(new Vector2(0.5f, 0.5f), new Vector2(0, (1 - i) * 278), new Vector2(340, 270));
                var hit = s.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                var h = s.gameObject.AddComponent<SlotInput>();
                h.Owner = this;
                h.Slot = i;
                slots[i] = s;
            }

            boardArea = UIKit.Rect("BoardArea", Root);
            boardArea.anchorMin = Vector2.zero;
            boardArea.anchorMax = Vector2.one;
            boardArea.offsetMin = new Vector2(300, 20);
            boardArea.offsetMax = new Vector2(-420, -165);
            boardRt = UIKit.Rect("Board", boardArea).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            comboText = UIKit.Text(Root, "", 76, UIKit.Gold, Art.TitleMaterial);
            comboText.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 260));
            comboText.textWrappingMode = TextWrappingModes.NoWrap;
            comboText.alpha = 0;
            comboText.raycastTarget = false;

            dragLayer = UIKit.Rect("Drag", Root).Stretch();
        }

        // ------------------------------------------------------------ game flow

        public void NewGame()
        {
            gameId++;
            over = false;
            running = false;
            bestToastShown = false;
            EndDragSilently();
            int seed = Pictures.NewSeed(0);
            model = new BlockBoard(Types, seed);
            (pictures, isPhoto) = Pictures.Pick(Types, seed);
            colors = new Color[pictures.Length];
            for (int i = 0; i < pictures.Length; i++) colors[i] = BoardView.AverageColor(pictures[i]);
            bestAtStart = SaveSystem.Data.blockBest;
            shownScore = 0;
            Canvas.ForceUpdateCanvases();
            BuildBoard(true);
            BuildTray(true);
            UpdateHud(false);
            AudioFx.Play(Sfx.Whoosh);
            if (!ShowTip()) running = true;
        }

        private bool ShowTip()
        {
            var seen = SaveSystem.Data.seenTips;
            if (seen.Contains(TipId)) return false;
            seen.Add(TipId);
            SaveSystem.Save();
            Tween.Delay(0.7f, () =>
            {
                var d = Dialog.Create<PhaseDialog>();
                d.Setup("mode_block", "block_tip", "demo_block", null, 0);
                d.Closed += () => running = true;
            });
            return true;
        }

        // ------------------------------------------------------------ board view

        private Vector2 Centre(int r, int c) =>
            new Vector2((c - (BlockBoard.Size - 1) * 0.5f) * cell, -(r - (BlockBoard.Size - 1) * 0.5f) * cell);

        private void BuildBoard(bool animate)
        {
            for (int i = boardRt.childCount - 1; i >= 0; i--) Destroy(boardRt.GetChild(i).gameObject);
            ghosts.Clear();
            swapped.Clear();
            int n = BlockBoard.Size;
            var area = boardArea.rect.size;
            lastSize = Root.rect.size;
            cell = Mathf.Floor(Mathf.Min(area.x, area.y) / (n + 0.35f));

            var plate = UIKit.Img(boardRt, Art.Ui("pill_dark"), "Plate", true);
            plate.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell * (n + 0.3f), cell * (n + 0.3f)));
            plate.pixelsPerUnitMultiplier = 0.6f;
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    var slot = UIKit.Img(boardRt, Art.Ui("white"), "Slot", false, new Color(1, 1, 1, (r + c) % 2 == 0 ? 0.09f : 0.04f));
                    slot.preserveAspect = false;
                    slot.rectTransform.Place(new Vector2(0.5f, 0.5f), Centre(r, c), new Vector2(cell - 4, cell - 4));
                }
            tileLayer = UIKit.Rect("Tiles", boardRt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            ghostLayer = UIKit.Rect("Ghost", boardRt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var ghostGroup = ghostLayer.gameObject.AddComponent<CanvasGroup>();
            ghostGroup.alpha = 0.5f;
            ghostGroup.blocksRaycasts = false;
            hlLayer = UIKit.Rect("Highlight", boardRt).Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            rowHl = new Image[n];
            colHl = new Image[n];
            for (int i = 0; i < n; i++)
            {
                rowHl[i] = HighlightBar(new Vector2(0, Centre(i, 0).y), new Vector2(cell * n, cell));
                colHl[i] = HighlightBar(new Vector2(Centre(0, i).x, 0), new Vector2(cell, cell * n));
            }

            tiles = new RectTransform[n, n];
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    if (model.IsEmpty(r, c)) continue;
                    var t = MakeTile(tileLayer, model[r, c], cell);
                    t.anchoredPosition = Centre(r, c);
                    tiles[r, c] = t;
                }
            SortTiles();
            if (animate)
            {
                plate.rectTransform.localScale = Vector3.one * 0.9f;
                plate.rectTransform.ScaleTo(1f, 0.4f, Ease.OutBack);
            }
        }

        private Image HighlightBar(Vector2 pos, Vector2 size)
        {
            var img = UIKit.Img(hlLayer, Art.Ui("white"), "Hl", false, new Color(1f, 0.86f, 0.3f, 0f));
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, size);
            img.gameObject.SetActive(false);
            return img;
        }

        /// <summary>One picture block: the chunky tile with the picture on its face, centred on its cell.</summary>
        private RectTransform MakeTile(Transform parent, int type, float size)
        {
            var root = UIKit.Rect("Block", parent);
            root.sizeDelta = new Vector2(size, size);
            float s = size * 0.98f / TileView.FaceW;
            bool photo = type >= 0 && type < isPhoto.Length && isPhoto[type];
            var b = UIKit.Img(root, Art.Tile(photo ? "tile_face_photo" : "tile_base"), "Base");
            b.raycastTarget = false;
            b.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -TileView.FaceLift * s), new Vector2(TileView.SpriteW * s, TileView.SpriteH * s));
            var ic = UIKit.Img(root, type >= 0 && type < pictures.Length ? pictures[type] : null, "Icon");
            ic.raycastTarget = false;
            float isz = (photo ? TileView.PhotoSize : TileView.IconSize) * s;
            ic.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(isz, isz));
            return root;
        }

        /// <summary>Lower rows are drawn last so each tile's thick lip sits behind the row below it.</summary>
        private void SortTiles()
        {
            int i = 0;
            for (int r = 0; r < BlockBoard.Size; r++)
                for (int c = 0; c < BlockBoard.Size; c++)
                    if (tiles[r, c] != null) tiles[r, c].SetSiblingIndex(i++);
        }

        // ------------------------------------------------------------ tray

        private void BuildTray(bool animate)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] != null && pieces[i].Rt) Destroy(pieces[i].Rt.gameObject);
                pieces[i] = null;
            }
            for (int i = 0; i < pieces.Length; i++)
                if (model.Tray[i] != null) pieces[i] = MakePiece(i, model.Tray[i], animate ? 0.15f + i * 0.1f : -1f);
            UpdateFits();
        }

        private PieceView MakePiece(int slot, BlockPiece p, float appearDelay)
        {
            var rt = UIKit.Rect("Piece", slots[slot]).Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(p.Cols * cell, p.Rows * cell));
            var view = new PieceView { Piece = p, Rt = rt, Slot = slot, Group = rt.gameObject.AddComponent<CanvasGroup>() };
            view.Group.blocksRaycasts = false;
            foreach (var (r, c) in p.Cells)
            {
                var t = MakeTile(rt, p.Type, cell);
                t.anchoredPosition = new Vector2((c - (p.Cols - 1) * 0.5f) * cell, -(r - (p.Rows - 1) * 0.5f) * cell);
            }
            float s = TrayScale(p);
            if (appearDelay >= 0)
            {
                rt.localScale = Vector3.zero;
                rt.ScaleTo(s, 0.4f, Ease.OutBack, null, appearDelay);
            }
            else rt.localScale = Vector3.one * s;
            return view;
        }

        private float TrayScale(BlockPiece p)
        {
            float s = TrayCell / cell;
            float fit = Mathf.Min(320f / (p.Cols * TrayCell), 250f / (p.Rows * TrayCell));
            return s * Mathf.Min(1f, fit);
        }

        /// <summary>Blocks that can't go anywhere right now are faded, so the player sees the danger coming.</summary>
        private void UpdateFits()
        {
            foreach (var v in pieces)
            {
                if (v == null || v == dragging) continue;
                v.Group.alpha = model.Fits(v.Piece) ? 1f : 0.4f;
            }
        }

        // ------------------------------------------------------------ drag & drop

        private bool CanAct => running && !over && model != null && !App.I.HasDialog;

        internal void PointerDown(int slot, PointerEventData e)
        {
            if (!CanAct || dragging != null || pieces[slot] == null) return;
            // Keep the spot that was pressed under the pointer while the block grows to board size,
            // so the block never jumps away from the finger or the mouse.
            var v = pieces[slot];
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, e.position, e.pressEventCamera, out var press);
            Vector2 centre = dragLayer.InverseTransformPoint(v.Rt.position);
            float now = v.Rt.lossyScale.x / dragLayer.lossyScale.x;
            var grab = (centre - press) * (DragScale / Mathf.Max(0.01f, now));
            float hx = v.Piece.Cols * cell * 0.5f * DragScale, hy = v.Piece.Rows * cell * 0.5f * DragScale;
            grabOffset = new Vector2(Mathf.Clamp(grab.x, -hx, hx), Mathf.Clamp(grab.y, -hy, hy));
            // On a phone the block floats just above the finger instead, so the finger doesn't hide it
            // (the lift shrinks near the bottom of the screen, see TouchLift).
            touchLift = IsTouch(e);
            if (touchLift) grabOffset = new Vector2(0, hy + cell * 0.9f);
            BeginDrag(slot);
            dragPointer = e.pointerId;
            dragTarget = ToDragLocal(e);
        }

        internal void Drag(PointerEventData e)
        {
            if (dragging == null || e.pointerId != dragPointer) return;
            dragTarget = ToDragLocal(e);
        }

        internal void PointerUp(PointerEventData e)
        {
            if (dragging == null || e.pointerId != dragPointer) return;
            dragTarget = ToDragLocal(e);
            dragging.Rt.localPosition = dragTarget;
            Drop();
        }

        private static bool IsTouch(PointerEventData e)
        {
            if (e is UnityEngine.InputSystem.UI.ExtendedPointerEventData x)
                return x.pointerType == UnityEngine.InputSystem.UI.UIPointerType.Touch;
            return Input.touchCount > 0;
        }

        private Vector2 ToDragLocal(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, e.position, e.pressEventCamera, out var local);
            if (touchLift) return local + new Vector2(0, TouchLift(local.y));
            return local + grabOffset;
        }

        /// <summary>
        /// How far the dragged block floats above the finger. On a short (landscape) screen the full lift would
        /// keep the block off the bottom rows, since the finger can't go below the screen edge. So the lift
        /// shrinks as the finger nears the bottom: a finger a little above the edge puts the block's lowest
        /// cells on the board's bottom row. Higher up the block keeps the full lift.
        /// </summary>
        private float TouchLift(float fingerY)
        {
            float full = grabOffset.y;
            if (dragging == null) return full;
            // block centre that puts its lowest cells on the board's bottom row
            float boardBottom = dragLayer.InverseTransformPoint(boardRt.TransformPoint(
                new Vector2(0, Centre(BlockBoard.Size - 1, 0).y - cell * 0.5f))).y;
            float centreOnBottomRow = boardBottom + dragging.Piece.Rows * cell * 0.5f;
            // lowest spot a finger comfortably reaches (clear of the iOS home bar)
            float lowestFinger = dragLayer.rect.yMin + cell * 0.9f;
            float low = centreOnBottomRow - lowestFinger;
            if (low >= full) return full;
            float t = Mathf.Clamp01((fingerY - lowestFinger) / Mathf.Max(1f, full - low + cell));
            return Mathf.Lerp(Mathf.Max(0f, low), full, t);
        }

        private const float DragScale = 1.06f;

        private void BeginDrag(int slot)
        {
            var v = pieces[slot];
            dragging = v;
            Tween.Kill(v.Rt);
            v.Rt.SetParent(dragLayer, true);
            v.Rt.ScaleTo(DragScale, 0.15f, Ease.OutQuad);
            v.Group.alpha = 1f;
            AudioFx.Play(Sfx.Select, 1.1f);
            Haptics.Light();
        }

        private void Update()
        {
            if (model == null) return;
            if (dragging == null && !over && lastSize != Vector2.zero && Root.rect.size != lastSize)
            {
                // window resized: rebuild the views from the model
                BuildBoard(false);
                BuildTray(false);
            }
            if (dragging != null)
            {
                var rt = dragging.Rt;
                rt.localPosition = Vector2.Lerp(rt.localPosition, dragTarget, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 30f));
                UpdateHover();
            }
            // pulsing highlight on lines that would clear
            float a = 0.42f + 0.14f * Mathf.Sin(Time.unscaledTime * 9f);
            if (rowHl != null)
                for (int i = 0; i < rowHl.Length; i++)
                {
                    if (rowHl[i].gameObject.activeSelf) rowHl[i].color = new Color(1f, 0.8f, 0.2f, a);
                    if (colHl[i].gameObject.activeSelf) colHl[i].color = new Color(1f, 0.8f, 0.2f, a);
                }
        }

        /// <summary>The board cell under the dragged block's top-left cell.</summary>
        private (int row, int col) TargetCell()
        {
            var p = dragging.Piece;
            Vector2 centre = boardRt.InverseTransformPoint(dragging.Rt.position);
            var topLeft = centre + new Vector2(-(p.Cols - 1) * 0.5f * cell, (p.Rows - 1) * 0.5f * cell);
            var origin = Centre(0, 0);
            int col = Mathf.RoundToInt((topLeft.x - origin.x) / cell);
            int row = Mathf.RoundToInt((origin.y - topLeft.y) / cell);
            return (row, col);
        }

        private void UpdateHover()
        {
            var (row, col) = TargetCell();
            if (row == hoverRow && col == hoverCol) return;
            hoverRow = row;
            hoverCol = col;
            ShowPreview(model.CanPlace(dragging.Piece, row, col) ? dragging.Piece : null, row, col);
        }

        private void ShowPreview(BlockPiece p, int row, int col)
        {
            if (rowHl == null) return;
            for (int i = 0; i < BlockBoard.Size; i++)
            {
                rowHl[i].gameObject.SetActive(false);
                colHl[i].gameObject.SetActive(false);
            }
            foreach (var g in ghosts) g.gameObject.SetActive(false);
            // tiles that took the dragged block's picture go back to their own
            foreach (var (r, c) in swapped)
                if (tiles[r, c] != null && !model.IsEmpty(r, c)) SetTileType(tiles[r, c], model[r, c]);
            swapped.Clear();
            if (p == null) return;
            while (ghosts.Count < p.Cells.Length) ghosts.Add(MakeTile(ghostLayer, p.Type, cell));
            for (int i = 0; i < p.Cells.Length; i++)
            {
                var g = ghosts[i];
                SetTileType(g, p.Type);
                g.gameObject.SetActive(true);
                g.anchoredPosition = Centre(row + p.Cells[i].r, col + p.Cells[i].c);
            }
            var (rows, cols) = model.WouldClear(p, row, col);
            foreach (var r in rows) rowHl[r].gameObject.SetActive(true);
            foreach (var c in cols) colHl[c].gameObject.SetActive(true);
            // Every tile in a line that will clear turns into the dragged block's picture, so the player sees
            // exactly what is about to go.
            foreach (var r in rows)
                for (int c = 0; c < BlockBoard.Size; c++) Swap(r, c, p.Type);
            foreach (var c in cols)
                for (int r = 0; r < BlockBoard.Size; r++) Swap(r, c, p.Type);
            if (rows.Count + cols.Count > 0) Haptics.Light();
        }

        private readonly List<(int r, int c)> swapped = new List<(int, int)>();

        private void Swap(int r, int c, int type)
        {
            var t = tiles[r, c];
            if (t == null || swapped.Contains((r, c))) return;
            SetTileType(t, type);
            t.Punch(0.06f, 0.2f);
            swapped.Add((r, c));
        }

        private void SetTileType(RectTransform tile, int type)
        {
            bool photo = isPhoto[type];
            tile.Find("Base").GetComponent<Image>().sprite = Art.Tile(photo ? "tile_face_photo" : "tile_base");
            var ic = tile.Find("Icon").GetComponent<Image>();
            ic.sprite = pictures[type];
            float isz = (photo ? TileView.PhotoSize : TileView.IconSize) * cell * 0.98f / TileView.FaceW;
            ic.rectTransform.sizeDelta = new Vector2(isz, isz);
        }

        private void Drop()
        {
            var v = dragging;
            var (row, col) = TargetCell();
            ShowPreview(null, 0, 0);
            hoverRow = int.MinValue;
            dragging = null;
            if (!model.CanPlace(v.Piece, row, col))
            {
                // back to its slot
                v.Rt.SetParent(slots[v.Slot], true);
                v.Rt.MoveTo(Vector2.zero, 0.25f, Ease.OutBack);
                v.Rt.ScaleTo(TrayScale(v.Piece), 0.25f, Ease.OutQuad);
                AudioFx.Play(Sfx.Click, 0.8f);
                UpdateFits();
                return;
            }
            Place(v, row, col);
        }

        /// <summary>Cancels a drag (new game, pause): the block goes back to its slot.</summary>
        private void EndDragSilently()
        {
            ShowPreview(null, 0, 0);
            hoverRow = int.MinValue;
            if (dragging == null) return;
            var v = dragging;
            dragging = null;
            if (v.Rt)
            {
                Tween.Kill(v.Rt);
                v.Rt.SetParent(slots[v.Slot], false);
                v.Rt.anchoredPosition = Vector2.zero;
                v.Rt.localScale = Vector3.one * TrayScale(v.Piece);
            }
        }

        // ------------------------------------------------------------ placing & clearing

        private void Place(PieceView v, int row, int col)
        {
            var p = v.Piece;
            var res = model.Place(v.Slot, row, col);
            pieces[v.Slot] = null;
            Destroy(v.Rt.gameObject);

            // The block lands: tiles take their cells with a small bounce.
            Vector2 sum = Vector2.zero;
            foreach (var (r, c) in p.Cells)
            {
                var t = MakeTile(tileLayer, p.Type, cell);
                t.anchoredPosition = Centre(row + r, col + c);
                t.localScale = Vector3.one * 1.12f;
                t.ScaleTo(1f, 0.22f, Ease.OutBack);
                tiles[row + r, col + c] = t;
                sum += Centre(row + r, col + c);
            }
            SortTiles();
            Vector2 landing = sum / p.Cells.Length;
            AudioFx.Play(Sfx.Pop, 0.9f + Random.Range(-0.04f, 0.04f));
            Haptics.Light();

            if (res.Lines > 0) PlayClear(res, landing, p.Type);
            var at = UIKit.Rect("At", boardRt);
            at.anchoredPosition = landing;
            Fx.FloatText(at, "+" + res.Points, Color.white, res.Lines > 0 ? 60 : 42);
            Destroy(at.gameObject, 2f);

            if (res.Dealt)
            {
                int id = gameId;
                Tween.Delay(res.Lines > 0 ? 0.35f : 0.1f, () => { if (id == gameId) BuildTray(true); });
            }
            else UpdateFits();
            UpdateHud(true);
            if (res.GameOver) GameOver(res.Lines > 0 ? 1.0f : 0.5f);
        }

        private void PlayClear(BlockResult res, Vector2 from, int placedType)
        {
            int lines = res.Lines;
            // Light beams shoot along each cleared line from where the block landed.
            foreach (var r in res.Rows) Beam(true, Centre(r, 0).y, from.x);
            foreach (var c in res.Cols) Beam(false, Centre(0, c).x, from.y);
            if (lines >= 3) BoardFlash();

            // Every cleared tile first turns into the placed block's picture, then they pop in a wave that
            // follows the beams.
            var color = placedType >= 0 && placedType < colors.Length ? colors[placedType] : UIKit.Gold;
            int fxCount = res.Cleared.Count > 24 ? 6 : 10;
            foreach (var (r, c, _) in res.Cleared)
            {
                var t = tiles[r, c];
                tiles[r, c] = null;
                if (t == null) continue;
                SetTileType(t, placedType);
                t.SetAsLastSibling();
                float dist = Vector2.Distance(Centre(r, c), from) / cell;
                float delay = 0.04f + dist * 0.035f;
                t.ScaleTo(1.25f, 0.1f, Ease.OutQuad, () =>
                {
                    if (!t) return;
                    Fx.Burst(t, color, fxCount, 620f, 40f);
                    t.ScaleTo(0f, 0.2f, Ease.InBack, () => { if (t) Destroy(t.gameObject); });
                }, delay);
            }

            AudioFx.Play(Sfx.Match, 1f + 0.08f * Mathf.Min(lines - 1, 4));
            if (lines >= 2) Tween.Delay(0.15f, () => AudioFx.Play(Sfx.Star, 1f + 0.1f * lines));
            if (lines >= 2) { Haptics.Heavy(); boardRt.Shake(6f + 4f * Mathf.Min(lines, 4), 0.35f); }
            else Haptics.Medium();

            // Praise for several lines at once, and the running combo.
            string msg = null;
            if (res.BoardCleared) msg = Loc.T("block_clean");
            else if (lines >= 2) msg = Loc.T(lines >= 4 ? "praise_3" : lines == 3 ? "praise_2" : "praise_1");
            if (res.Streak >= 2) msg = (msg != null ? msg + "\n" : "") + "<size=80%>" + Loc.T("block_streak", res.Streak) + "</size>";
            if (msg != null) Combo(msg, lines >= 3 || res.BoardCleared);
            if (res.BoardCleared)
            {
                Fx.Confetti(80);
                AudioFx.Play(Sfx.Win, 1.2f, 0.7f);
            }
        }

        /// <summary>A bright bar that grows from <paramref name="origin"/> to both ends of a row (or column), then fades.</summary>
        private void Beam(bool row, float at, float origin)
        {
            float half = cell * BlockBoard.Size * 0.5f;
            origin = Mathf.Clamp(origin, -half, half);
            for (int side = 0; side < 2; side++)
            {
                float len = side == 0 ? origin + half : half - origin;
                if (len <= 1f) continue;
                foreach (var (thick, col) in new[] { (1.0f, new Color(1f, 0.78f, 0.25f, 0.75f)), (0.34f, new Color(1, 1, 1, 0.95f)) })
                {
                    var img = UIKit.Img(hlLayer, Art.Ui("white"), "Beam", false, col);
                    img.preserveAspect = false;
                    img.raycastTarget = false;
                    var rt = img.rectTransform;
                    var pivot = row ? new Vector2(side == 0 ? 1 : 0, 0.5f) : new Vector2(0.5f, side == 0 ? 1 : 0);
                    rt.Place(new Vector2(0.5f, 0.5f), row ? new Vector2(origin, at) : new Vector2(at, origin),
                        row ? new Vector2(len, cell * thick) : new Vector2(cell * thick, len), pivot);
                    rt.localScale = row ? new Vector3(0, 1, 1) : new Vector3(1, 0, 1);
                    Tween.Run(rt, "beam", 0.28f, Ease.OutCubic, p =>
                    {
                        if (rt) rt.localScale = row ? new Vector3(p, 1 - 0.3f * p, 1) : new Vector3(1 - 0.3f * p, p, 1);
                    });
                    img.ColorTo(new Color(col.r, col.g, col.b, 0), 0.3f, Ease.InQuad, () => { if (img) Destroy(img.gameObject); }, 0.22f);
                }
            }
        }

        private void BoardFlash()
        {
            var img = UIKit.Img(hlLayer, Art.Ui("white"), "Flash", false, new Color(1, 1, 1, 0.55f));
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell * BlockBoard.Size, cell * BlockBoard.Size));
            img.ColorTo(new Color(1, 1, 1, 0), 0.45f, Ease.OutQuad, () => { if (img) Destroy(img.gameObject); });
        }

        private void Combo(string text, bool big)
        {
            comboText.text = text;
            comboText.fontSize = big ? 100 : 80;
            comboText.color = big ? new Color(1f, 0.6f, 0.3f) : UIKit.Gold;
            comboText.transform.localScale = Vector3.one * 0.3f;
            comboText.transform.localEulerAngles = new Vector3(0, 0, big ? -6 : -3);
            comboText.transform.ScaleTo(1f, 0.45f, Ease.OutBack);
            comboText.alpha = 1;
            Tween.Run(comboText, "fade", 0.5f, Ease.Linear, p => { if (comboText) comboText.alpha = 1 - p; }, null, big ? 1.2f : 0.9f);
        }

        // ------------------------------------------------------------ HUD

        private void UpdateHud(bool animate)
        {
            int score = model.Score;
            if (animate && score != shownScore)
            {
                int from = shownScore;
                Tween.Run(scoreText, "count", 0.4f, Ease.OutCubic, p =>
                {
                    if (scoreText) scoreText.text = Mathf.RoundToInt(Mathf.Lerp(from, score, p)).ToString("N0");
                });
                scoreText.transform.Punch(0.1f, 0.25f);
            }
            else
            {
                Tween.Kill(scoreText, "count");
                scoreText.text = score.ToString("N0");
            }
            shownScore = score;

            int best = Mathf.Max(bestAtStart, score);
            bestText.text = best.ToString("N0");
            bool beaten = score > bestAtStart && bestAtStart > 0;
            bestText.color = beaten ? UIKit.Gold : Color.white;
            if (animate && beaten && !bestToastShown)
            {
                bestToastShown = true;
                App.I.Toast(Loc.T("new_best"), UIKit.Gold);
                bestText.transform.Punch(0.3f, 0.4f);
                AudioFx.Play(Sfx.Star, 1.4f);
            }

            string streak = "x" + model.Streak;
            if (animate && streakText.text != streak && model.Streak > 0) streakText.transform.Punch(0.3f, 0.35f);
            streakText.text = streak;
            streakText.color = model.Streak >= 2 ? UIKit.Gold : Color.white;
            int left = model.StreakMovesLeft;
            for (int i = 0; i < pips.Count; i++)
                pips[i].color = i < left ? UIKit.Gold : new Color(1, 1, 1, 0.22f);
            linesText.text = model.LinesCleared.ToString();
        }

        // ------------------------------------------------------------ game over

        private void GameOver(float delay)
        {
            over = true;
            running = false;
            int id = gameId;
            Tween.Delay(delay, () =>
            {
                if (id != gameId) return;
                // the board greys out row by row
                for (int r = 0; r < BlockBoard.Size; r++)
                    for (int c = 0; c < BlockBoard.Size; c++)
                    {
                        var t = tiles[r, c];
                        if (t == null) continue;
                        foreach (var img in t.GetComponentsInChildren<Image>())
                            img.ColorTo(new Color(0.55f, 0.55f, 0.62f, 1f), 0.3f, Ease.OutQuad, null, r * 0.06f);
                    }
                foreach (var v in pieces) if (v != null) v.Group.alpha = 0.4f;
                AudioFx.Play(Sfx.Lose);
                Haptics.Heavy();
            });
            Tween.Delay(delay + 1.1f, () =>
            {
                if (id != gameId) return;
                var data = SaveSystem.Data;
                bool record = model.Score > data.blockBest && model.Score > 0;
                int rank = data.RecordBlock(model.Score, model.LinesCleared);
                SaveSystem.Save();
                var d = Dialog.Create<BlockOverDialog>();
                d.Setup(model.Score, data.blockBest, model.LinesCleared, record, rank, NewGame, () => App.I.Show(App.I.Menu));
            });
        }

        // ------------------------------------------------------------ pause & navigation

        private void OpenPause()
        {
            if (model == null || over) return;
            EndDragSilently();
            var d = Dialog.Create<PauseDialog>();
            d.OnRestart = NewGame;
            d.HideLevels();
        }

        public void AutoPause()
        {
            if (running && isActiveAndEnabled && !App.I.HasDialog) OpenPause();
        }

        public override void OnBack() => OpenPause();

        protected override void OnHidden()
        {
            gameId++;
            EndDragSilently();
            running = false;
            over = true;
        }

        // ------------------------------------------------------------ dev helpers (screenshot tour)

        /// <summary>A half-full board where the first block clears two rows and a column at once.</summary>
        public void DebugSetup()
        {
            gameId++;
            running = true;
            over = false;
            model = new BlockBoard(Types, 7);
            var rng = new System.Random(3);
            for (int r = 0; r < BlockBoard.Size; r++)
                for (int c = 0; c < BlockBoard.Size; c++)
                {
                    bool fill = (r >= 6 && c != 3) || (c == 3 && r < 6) || (r >= 3 && c != 3 && rng.Next(3) == 0);
                    if (fill) model.Set(r, c, rng.Next(Types));
                }
            model.SetTray(0, new BlockPiece(BlockPiece.Shape("X|X"), 2));
            model.SetTray(1, new BlockPiece(BlockPiece.Shape("XXX|.X."), 4));
            model.SetTray(2, new BlockPiece(BlockPiece.Shape("XX|XX"), 1));
            BuildBoard(false);
            BuildTray(false);
            UpdateHud(false);
        }

        /// <summary>Holds the first block over the spot where it clears three lines.</summary>
        public void DebugHover()
        {
            if (pieces[0] == null) return;
            grabOffset = Vector2.zero;
            touchLift = false;
            BeginDrag(0);
            Vector2 centre = (Centre(6, 3) + Centre(7, 3)) / 2f + new Vector2(cell * 0.18f, cell * 0.32f);
            Vector3 world = boardRt.TransformPoint(centre);
            dragTarget = dragLayer.InverseTransformPoint(world);
            dragging.Rt.localPosition = dragTarget;
        }

        public void DebugDrop()
        {
            if (dragging == null) return;
            dragging.Rt.localPosition = dragTarget;
            Drop();
        }

        public void DebugGameOver()
        {
            if (model != null && !over) GameOver(0.1f);
        }
    }

    /// <summary>Forwards press / drag / release on a tray slot to the screen.</summary>
    public sealed class SlotInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public BlockScreen Owner;
        public int Slot;
        public void OnPointerDown(PointerEventData e) => Owner.PointerDown(Slot, e);
        public void OnDrag(PointerEventData e) => Owner.Drag(e);
        public void OnPointerUp(PointerEventData e) => Owner.PointerUp(e);
    }

    /// <summary>End of a block game: score, best and a way to go again.</summary>
    public sealed class BlockOverDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(960, 760);
        private bool built;

        protected override void Build() { Dismissable = false; }

        public void Setup(int score, int best, int lines, bool record, int rank, System.Action again, System.Action home)
        {
            if (built) return;
            built = true;
            Title("block_over");

            var label = UIKit.LocText(Body, "score", 40, UIKit.Ink);
            label.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -130), new Vector2(600, 60));
            var big = UIKit.Text(Body, "0", 130, UIKit.Gold, Art.TitleMaterial);
            big.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -250), new Vector2(800, 160));
            big.textWrappingMode = TextWrappingModes.NoWrap;
            Tween.Run(big, "count", 1.0f, Ease.OutCubic, p =>
            {
                if (big) big.text = Mathf.RoundToInt(score * p).ToString("N0");
            }, () => { if (big && record) { big.transform.Punch(0.2f, 0.4f); Fx.Confetti(); AudioFx.Play(Sfx.Win); } }, 0.3f);

            var info = UIKit.Text(Body, Loc.T("best") + ": " + best.ToString("N0") + "     " + Loc.T("lines_n", lines), 40, UIKit.Ink);
            info.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -360), new Vector2(860, 60));
            info.textWrappingMode = TextWrappingModes.NoWrap;

            if (record || (rank > 0 && rank <= 10))
            {
                var pill = UIKit.Img(Panel, Art.Ui("pill_dark"), "Badge", true, new Color(0.85f, 0.3f, 0.35f, 1f));
                pill.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-30, -110), new Vector2(record ? 290 : 250, 66), new Vector2(1f, 1f));
                var rt = UIKit.Text(pill.transform, record ? Loc.T("new_best") : Loc.T("lb_rank", rank), 34, Color.white, Art.SoftMaterial);
                rt.rectTransform.Stretch(14, 14, 0, 4);
                pill.rectTransform.localEulerAngles = new Vector3(0, 0, -8);
                pill.rectTransform.localScale = Vector3.zero;
                pill.rectTransform.ScaleTo(1f, 0.5f, Ease.OutBack, null, 1.3f);
            }

            var again1 = UIKit.Button(Body, "green", "new_game", "retry", new Vector2(400, 140), () => { Close(); again(); });
            ((RectTransform)again1.transform).Place(new Vector2(0.5f, 0), new Vector2(90, 80), new Vector2(400, 140));
            again1.transform.Punch(0.08f, 0.6f);
            var homeB = UIKit.IconButton(Body, "blue", "home", 130, () => { Close(); home(); });
            ((RectTransform)homeB.transform).Place(new Vector2(0.5f, 0), new Vector2(-230, 80), new Vector2(130, 136));
            var lbB = UIKit.IconButton(Body, "yellow", "trophy", 130, () =>
            {
                LeaderboardDialog.LastMode = GameMode.Block;
                Create<LeaderboardDialog>();
            });
            ((RectTransform)lbB.transform).Place(new Vector2(0.5f, 0), new Vector2(-380, 80), new Vector2(130, 136));
        }
    }
}
