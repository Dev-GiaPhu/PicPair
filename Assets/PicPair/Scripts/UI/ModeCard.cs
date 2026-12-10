using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>
    /// Wide menu card for one game mode: tag, big title, one-line description, "Play now" and a small
    /// illustration on the right. The whole card is a button (opens the picture picker).
    /// </summary>
    public sealed class ModeCard : MonoBehaviour
    {
        private GameMode mode;
        private TextMeshProUGUI progress;
        private RectTransform art, disc, titleRt, descRt, rootRt, playRt;
        private float lastW = -1;

        public static ModeCard Create(RectTransform parent, GameMode mode, Vector2 pos)
        {
            bool m3 = mode == GameMode.Match3, block = mode == GameMode.Block;
            Color tint = block ? new Color32(223, 238, 255, 255) : m3 ? new Color32(240, 232, 255, 255) : new Color32(224, 247, 239, 255);
            Color accent = block ? MenuScreen.Blue : m3 ? MenuScreen.Violet : MenuScreen.Teal;
            Color circle = block ? new Color32(188, 218, 252, 255) : m3 ? new Color32(214, 198, 251, 255) : new Color32(186, 232, 216, 255);
            string style = block ? "blue" : m3 ? "purple" : "green";
            string key = block ? "block" : m3 ? "match3" : "pair";
            var size = new Vector2(768, 330);

            var root = UIKit.Rect("Mode" + mode, parent).Place(new Vector2(0.5f, 0.5f), pos, size);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var visual = UIKit.Rect("Visual", root).Stretch();
            // Chunky card: the white button sprite (thick 3D lip) tinted with the mode colour.
            var bg = UIKit.Img(visual, Art.Ui("button_white"), "BG", true, tint);
            bg.rectTransform.Stretch(0, 0, 0, -10);
            bg.pixelsPerUnitMultiplier = 0.75f;
            var card = root.gameObject.AddComponent<ModeCard>();
            card.mode = mode;

            // Illustration: a soft circle with a few tiles, tucked into the right side.
            var discImg = UIKit.Img(visual, Art.Ui("circle"), "Disc", false, circle);
            card.disc = discImg.rectTransform;
            discImg.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-215, 10), new Vector2(230, 230));
            card.art = UIKit.Rect("Art", visual).Place(new Vector2(1, 0.5f), new Vector2(-215, 4), new Vector2(300, 240));
            card.BuildArt();

            // Tag + level
            var tagImg = UIKit.Img(visual, Art.Ui("button_" + style), "Tag", true);
            tagImg.pixelsPerUnitMultiplier = 3f;
            var tag = UIKit.LocText(tagImg.transform, "tag_" + key, 24, Color.white, Art.TitleMaterial, TextAlignmentOptions.Center);
            tag.characterSpacing = 2;
            tag.enableAutoSizing = false;
            tag.textWrappingMode = TextWrappingModes.NoWrap;
            float tagW = tag.GetPreferredValues(tag.text).x + 44;
            tagImg.rectTransform.Place(new Vector2(0, 1), new Vector2(30, -24), new Vector2(tagW, 52), new Vector2(0, 1));
            tag.rectTransform.Stretch(0, 0, 0, 8);

            card.progress = UIKit.Text(visual, "", 28, accent, null, TextAlignmentOptions.Left);
            card.progress.textWrappingMode = TextWrappingModes.NoWrap;
            card.progress.rectTransform.Place(new Vector2(0, 1), new Vector2(30 + tagW + 14, -26), new Vector2(220, 46), new Vector2(0, 1));

            var title = UIKit.LocText(visual, "mode_" + key, 74, new Color32(46, 37, 87, 255), null, TextAlignmentOptions.Left);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.enableAutoSizing = true;
            title.fontSizeMin = 46;
            title.fontSizeMax = 74;
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(30, -70), new Vector2(380, 84), new Vector2(0, 1));
            card.titleRt = title.rectTransform;

            var desc = UIKit.LocText(visual, "mode_" + key + "_desc", 25, new Color32(95, 85, 133, 255), null, TextAlignmentOptions.TopLeft).Body();
            desc.overflowMode = TextOverflowModes.Ellipsis;
            desc.fontSizeMin = 20;
            desc.lineSpacing = -10;
            desc.rectTransform.Place(new Vector2(0, 1), new Vector2(32, -144), new Vector2(370, 66), new Vector2(0, 1));
            card.descRt = desc.rectTransform;

            // Big PLAY button
            var play = UIKit.Button(visual, style, "play", "play", new Vector2(230, 90), () => App.I.RequestPlayMode(mode), 46);
            ((RectTransform)play.transform).Place(new Vector2(0, 0), new Vector2(44, 34), new Vector2(230, 90), new Vector2(0, 0));
            var playRt = play.transform;
            card.playRt = (RectTransform)playRt;
            Tween.Run(playRt, "breathe", 100000f, Ease.Linear, p =>
            {
                if (playRt)
                    playRt.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 3f + (int)mode * 1.5f) * 0.025f);
            });

            // Level map shortcut (the endless mode has no levels: its leaderboard instead)
            var levels = block
                ? UIKit.IconButton(visual, "white", "trophy", 84, () => { LeaderboardDialog.LastMode = GameMode.Block; Dialog.Create<LeaderboardDialog>(); })
                : UIKit.IconButton(visual, "white", "star", 84, () => App.I.ShowLevels(mode));
            ((RectTransform)levels.transform).Place(new Vector2(1, 1), new Vector2(-34, -30), new Vector2(84, 88), new Vector2(1, 1));

            var btn = root.gameObject.AddComponent<PicButton>();
            btn.Visual = visual;
            btn.OnClick = () => App.I.RequestPlayMode(mode);
            card.rootRt = root;
            card.Refresh();
            return card;
        }

        private void BuildArt()
        {
            bool m3 = mode == GameMode.Match3;
            var cre = Art.Creatures;
            if (cre.Count == 0) return;
            Sprite pick(int i) => cre[i % cre.Count];
            if (mode == GameMode.Block)
            {
                // a T piece on the floor and a single block being dropped in
                Tile(pick(12), new Vector2(-34, 34), 74, 0, false);
                Tile(pick(12), new Vector2(-106, -34), 74, 0, false);
                Tile(pick(12), new Vector2(-34, -34), 74, 0, false);
                Tile(pick(12), new Vector2(38, -34), 74, 0, false);
                Tile(pick(27), new Vector2(104, 62), 70, 12);
            }
            else if (m3)
            {
                Tile(pick(3), new Vector2(-86, -20), 100, -10);
                Tile(pick(3), new Vector2(2, 22), 100, 6);
                Tile(pick(3), new Vector2(90, -18), 100, 12);
            }
            else
            {
                var a = new Vector2(-66, -22);
                var b = new Vector2(66, 0);
                Line(new Vector2(a.x, a.y + 60), new Vector2(a.x, 78));
                Line(new Vector2(a.x, 78), new Vector2(b.x, 78));
                Line(new Vector2(b.x, 78), new Vector2(b.x, b.y + 60));
                Tile(pick(20), a, 104, -8);
                Tile(pick(20), b, 104, 8);
            }
        }

        private void Tile(Sprite pic, Vector2 pos, float w, float tilt, bool wobble = true)
        {
            float h = w * 1.12f;
            var tile = UIKit.Img(art, Art.Tile("tile_base"), "Tile");
            tile.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(w, h));
            tile.rectTransform.localEulerAngles = new Vector3(0, 0, tilt);
            var ic = UIKit.Img(tile.transform, pic, "Pic");
            ic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, h * 0.075f), new Vector2(w * 0.72f, w * 0.72f));
            float ph = pos.x * 0.03f;
            var rt = tile.rectTransform;
            if (!wobble) return;
            Tween.Run(rt, "float", 100000f, Ease.Linear, p =>
            {
                if (rt) rt.localEulerAngles = new Vector3(0, 0, tilt + Mathf.Sin(Time.unscaledTime * 2f + ph) * 2.5f);
            });
        }

        private void Line(Vector2 a, Vector2 b)
        {
            var l = UIKit.Img(art, Art.Ui("white"), "Path", false, new Color32(22, 140, 122, 200));
            l.preserveAspect = false;
            var d = b - a;
            l.rectTransform.Place(new Vector2(0.5f, 0.5f), (a + b) / 2f, new Vector2(Mathf.Abs(d.x) + 6, Mathf.Abs(d.y) + 6));
            l.transform.SetAsFirstSibling();
        }

        private const float Compact = 640f;

        /// <summary>Cards stretch with the screen width: on narrow screens the picture shrinks and the text box
        /// gets the space left of it, so text never runs under the picture.</summary>
        private void Update()
        {
            if (rootRt == null) return;
            float w = rootRt.rect.width;
            if (Mathf.Approximately(w, lastW) || w < 10) return;
            lastW = w;
            if (w < Compact)
            {
                // Three cards in a row: the picture goes small into the bottom-right corner, next to PLAY,
                // and the text gets the full width.
                const float s = 0.5f;
                art.localScale = disc.localScale = Vector3.one * s;
                art.anchoredPosition = new Vector2(-96f, -86f);
                disc.anchoredPosition = new Vector2(-96f, -80f);
                titleRt.sizeDelta = new Vector2(w - 150f, titleRt.sizeDelta.y);
                descRt.sizeDelta = new Vector2(w - 64f, descRt.sizeDelta.y);
                playRt.sizeDelta = new Vector2(Mathf.Min(230f, w - 230f), playRt.sizeDelta.y);
            }
            else
            {
                float s = Mathf.Clamp((w - 420f) / 350f, 0.7f, 1f);
                float x = -60f - 155f * s;
                art.localScale = disc.localScale = Vector3.one * s;
                art.anchoredPosition = new Vector2(x, 4f);
                disc.anchoredPosition = new Vector2(x, 10f);
                float textW = w - 40f + x - 160f * s;
                titleRt.sizeDelta = new Vector2(Mathf.Max(200f, textW), titleRt.sizeDelta.y);
                descRt.sizeDelta = new Vector2(Mathf.Max(200f, textW), descRt.sizeDelta.y);
                playRt.sizeDelta = new Vector2(230f, playRt.sizeDelta.y);
            }
        }

        public void Refresh()
        {
            if (mode == GameMode.Block)
            {
                int best = SaveSystem.Data.blockBest;
                progress.text = best > 0 ? Loc.T("best") + " " + best.ToString("N0") : "";
                return;
            }
            var p = SaveSystem.Data.Of(mode);
            progress.text = Loc.T("level_n", Mathf.Max(1, p.unlocked));
        }
    }
}
