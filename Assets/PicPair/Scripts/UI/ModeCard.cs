using PicPair.Services;
using TMPro;
using UnityEngine;

namespace PicPair.UI
{
    /// <summary>Menu card for one game mode: a small animated preview, its progress and a Play button.</summary>
    public sealed class ModeCard : MonoBehaviour
    {
        private GameMode mode;
        private TextMeshProUGUI progress;
        private RectTransform preview;

        public static ModeCard Create(RectTransform parent, GameMode mode, Vector2 pos)
        {
            var panel = UIKit.Panel(parent, "panel", "Mode" + mode);
            var rt = panel.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(640, 450));
            var card = panel.gameObject.AddComponent<ModeCard>();
            card.mode = mode;
            bool m3 = mode == GameMode.Match3;

            var title = UIKit.LocText(rt, m3 ? "mode_match3" : "mode_pair", 56, UIKit.Ink, Art.DarkOutlineMaterial, TextAlignmentOptions.Left);
            title.color = m3 ? new Color32(255, 140, 60, 255) : UIKit.Sky;
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(44, -26), new Vector2(330, 76), new Vector2(0, 1));
            title.textWrappingMode = TextWrappingModes.NoWrap;

            var pill = UIKit.Img(rt, Art.Ui("pill_dark"), "Progress", true);
            pill.rectTransform.Place(new Vector2(1, 1), new Vector2(-34, -30), new Vector2(230, 70), new Vector2(1, 1));
            card.progress = UIKit.Text(pill.transform, "", 34, UIKit.Gold, Art.SoftMaterial);
            card.progress.rectTransform.Stretch(16, 16, 0, 4);
            card.progress.textWrappingMode = TextWrappingModes.NoWrap;

            card.preview = UIKit.Rect("Preview", rt).Place(new Vector2(0.5f, 0.5f), new Vector2(0, 35), new Vector2(560, 140));
            card.BuildPreview(m3);

            var desc = UIKit.LocText(rt, m3 ? "mode_match3_desc" : "mode_pair_desc", 30, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.8f));
            desc.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -58), new Vector2(570, 42));
            desc.textWrappingMode = TextWrappingModes.NoWrap;
            desc.enableAutoSizing = true;
            desc.fontSizeMin = 20;
            desc.fontSizeMax = 30;

            var play = UIKit.Button(rt, "green", "play", "play", new Vector2(380, 120), () => SetPickerDialog.Open(mode), 52);
            ((RectTransform)play.transform).Place(new Vector2(0.5f, 0), new Vector2(-62, 22), new Vector2(380, 116), new Vector2(0.5f, 0));
            var levels = UIKit.IconButton(rt, "blue", "star", 112, () => App.I.ShowLevels(mode));
            ((RectTransform)levels.transform).Place(new Vector2(0.5f, 0), new Vector2(200, 22), new Vector2(112, 118), new Vector2(0.5f, 0));
            card.Refresh();
            return card;
        }

        private void BuildPreview(bool m3)
        {
            var cre = Art.Creatures;
            if (cre.Count == 0) return;
            Sprite pick(int i) => cre[i % cre.Count];
            float w = 104, h = 118;
            var tiles = new System.Collections.Generic.List<RectTransform>();
            if (m3)
            {
                // A row of four: one piece is out of line, the arrow shows the swap that completes three.
                int[] pics = { 6, 6, 14, 6 };
                for (int i = 0; i < 4; i++)
                {
                    var t = Tile(pick(pics[i]), new Vector2(-180 + i * 120, i == 2 ? 0 : 0), w, h);
                    tiles.Add(t);
                }
                var arrow = UIKit.Img(preview, Art.Icon("shuffle"), "Swap", false, UIKit.Gold);
                arrow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(120, 56), new Vector2(60, 60));
                Tween.Run(arrow, "bob", 100000f, Ease.Linear, p =>
                {
                    if (arrow) arrow.rectTransform.localScale = Vector3.one * (1 + 0.15f * Mathf.Sin(Time.unscaledTime * 5));
                });
            }
            else
            {
                // Two matching tiles linked by a path that bends around a third.
                var a = Tile(pick(3), new Vector2(-200, -10), w, h);
                Tile(pick(21), new Vector2(0, -10), w, h);
                var b = Tile(pick(3), new Vector2(200, -10), w, h);
                tiles.Add(a); tiles.Add(b);
                Line(new Vector2(-200, 60), new Vector2(-200, 74));
                Line(new Vector2(-200, 74), new Vector2(200, 74));
                Line(new Vector2(200, 74), new Vector2(200, 60));
            }
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                float ph = i * 0.7f;
                Tween.Run(t, "float", 100000f, Ease.Linear, p =>
                {
                    if (t) t.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 2.4f + ph) * 3f);
                });
            }
        }

        private RectTransform Tile(Sprite pic, Vector2 pos, float w, float h)
        {
            var tile = UIKit.Img(preview, Art.Tile("tile_base"), "Tile");
            tile.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(w, h));
            var ic = UIKit.Img(tile.transform, pic, "Pic");
            ic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, h * 0.075f), new Vector2(w * 0.92f, w * 0.92f));
            return tile.rectTransform;
        }

        private void Line(Vector2 a, Vector2 b)
        {
            var l = UIKit.Img(preview, Art.Ui("white"), "Path", false, UIKit.Gold);
            l.preserveAspect = false;
            var d = b - a;
            l.rectTransform.Place(new Vector2(0.5f, 0.5f), (a + b) / 2f, new Vector2(Mathf.Abs(d.x) + 12, Mathf.Abs(d.y) + 12));
            l.transform.SetAsFirstSibling();
        }

        public void Refresh()
        {
            var p = SaveSystem.Data.Of(mode);
            progress.text = Loc.T("level_n", Mathf.Max(1, p.unlocked));
        }
    }
}
