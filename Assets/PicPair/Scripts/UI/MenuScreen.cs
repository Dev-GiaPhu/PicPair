using System.Collections.Generic;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>
    /// Home page: a calm, airy layout. Logo and tagline on the left, a little "board with friends" scene on the
    /// right, and the two game modes as wide cards along the bottom. Everything keeps a wide margin from the edges.
    /// </summary>
    public sealed class MenuScreen : ScreenBase
    {
        private const float Margin = 176f;
        public static readonly Color Violet = new Color32(123, 82, 217, 255);
        public static readonly Color VioletDark = new Color32(86, 52, 176, 255);
        public static readonly Color Teal = new Color32(22, 140, 122, 255);
        public static readonly Color TealDark = new Color32(14, 98, 86, 255);
        public static readonly Color Muted = new Color32(107, 94, 145, 255);

        private RectTransform logo, hero;
        private readonly List<(RectTransform rt, float phase, float amp)> floaters = new List<(RectTransform, float, float)>();
        private readonly Dictionary<RectTransform, Vector2> home = new Dictionary<RectTransform, Vector2>();
        private TextMeshProUGUI starsText;
        private ModeCard pairCard, match3Card;

        protected override void Build()
        {
            BuildTopBar();
            BuildLogo();
            BuildHero();

            // Section label with a hairline
            var section = UIKit.LocText(Root, "choose_mode", 26, Muted, null, TextAlignmentOptions.Left);
            section.characterSpacing = 14;
            section.enableAutoSizing = false;
            section.textWrappingMode = TextWrappingModes.NoWrap;
            section.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(Margin, -172), new Vector2(520, 40), new Vector2(0, 0.5f));
            Left(section.rectTransform, 0);
            sectionText = section;
            var line = UIKit.Img(Root, Art.Ui("white"), "Hairline", false, new Color(Muted.r, Muted.g, Muted.b, 0.22f));
            line.preserveAspect = false;
            line.rectTransform.anchorMin = new Vector2(0, 0.5f);
            line.rectTransform.anchorMax = new Vector2(1, 0.5f);
            hairline = line.rectTransform;

            match3Card = ModeCard.Create(Root, GameMode.Match3, new Vector2(-400, -330));
            pairCard = ModeCard.Create(Root, GameMode.Pair, new Vector2(400, -330));
            Layout();
            Loc.Changed += RefreshProgress;
        }

        // ------------------------------------------------------------ responsive layout
        // The canvas keeps a fixed height (1080), so only the width changes between screens: wide phones
        // (19.5:9 and up), PCs (16:9) and tablets (4:3). Margins shrink on narrow screens and the hero scene
        // scales down so it never runs into the logo; the mode cards always fill the width between the margins.

        private readonly List<(RectTransform rt, float dx)> leftItems = new List<(RectTransform, float)>();
        private readonly List<(RectTransform rt, float dx)> rightItems = new List<(RectTransform, float)>();
        private RectTransform hairline, subRt;
        private TextMeshProUGUI sectionText;
        private Vector2 lastSize;

        private void Left(RectTransform rt, float dx) => leftItems.Add((rt, dx));
        private void Right(RectTransform rt, float dx) => rightItems.Add((rt, dx));

        private void Layout()
        {
            var size = Root.rect.size;
            lastSize = size;
            float w = size.x > 10 ? size.x : 1920f, h = size.y > 10 ? size.y : 1080f;
            float aspect = w / h;
            float m = aspect >= 1.74f ? Margin : aspect >= 1.5f ? 120f : 80f;
            foreach (var (rt, dx) in leftItems) rt.anchoredPosition = new Vector2(m + dx, rt.anchoredPosition.y);
            foreach (var (rt, dx) in rightItems) rt.anchoredPosition = new Vector2(-m + dx, rt.anchoredPosition.y);

            // Hero: whatever room is left right of the logo column.
            float room = w - 2 * m - 780f;
            float s = Mathf.Clamp(room / 800f, 0.55f, 1f);
            hero.localScale = Vector3.one * s;
            hero.anchoredPosition = new Vector2(-m - 400f * s, hero.anchoredPosition.y);
            subRt.sizeDelta = new Vector2(Mathf.Min(760f, w - 2 * m - 800f * s - 10f), subRt.sizeDelta.y);

            hairline.offsetMin = new Vector2(m + sectionText.preferredWidth + 24, -174);
            hairline.offsetMax = new Vector2(-m, -172);
            Span((RectTransform)match3Card.transform, true, m);
            Span((RectTransform)pairCard.transform, false, m);
        }

        private static void Span(RectTransform rt, bool left, float m)
        {
            rt.anchorMin = new Vector2(left ? 0f : 0.5f, 0.5f);
            rt.anchorMax = new Vector2(left ? 0.5f : 1f, 0.5f);
            rt.offsetMin = new Vector2(left ? m : 16f, -330 - 125);
            rt.offsetMax = new Vector2(left ? -16f : -m, -330 + 125);
        }


        private void BuildTopBar()
        {
            // Small logo mark + total stars on the left
            var mark = UIKit.Rect("Mark", Root).Place(new Vector2(0, 1), new Vector2(Margin, -84), new Vector2(64, 64), new Vector2(0, 0.5f));
            Left(mark, 0);
            var m1 = UIKit.Img(mark, Art.Ui("card_white"), "A", true, new Color32(160, 132, 238, 255));
            m1.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-8, 6), new Vector2(40, 40));
            m1.rectTransform.localEulerAngles = new Vector3(0, 0, 12);
            var m2 = UIKit.Img(mark, Art.Ui("card_white"), "B", true, new Color32(96, 205, 172, 255));
            m2.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(12, -8), new Vector2(40, 40));
            m2.rectTransform.localEulerAngles = new Vector3(0, 0, -10);

            var pillImg = UIKit.Img(Root, Art.Ui("button_white"), "Stars", true);
            pillImg.pixelsPerUnitMultiplier = 1.8f;
            var pill = pillImg.rectTransform;
            pill.Place(new Vector2(0, 1), new Vector2(Margin + 90, -84), new Vector2(190, 86), new Vector2(0, 0.5f));
            Left(pill, 90);
            var star = UIKit.Img(pill, Art.Ui("star_full"), "Star");
            star.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(16, 4), new Vector2(56, 56), new Vector2(0, 0.5f));
            starsText = UIKit.Text(pill, "", 38, UIKit.Ink, null, TextAlignmentOptions.Right);
            starsText.rectTransform.Stretch(80, 26, 0, 12);
            starsText.textWrappingMode = TextWrappingModes.NoWrap;

            // White pill buttons on the right
            float x = -Margin;
            var settings = UIKit.Button(Root, "white", "settings", "gear", new Vector2(250, 96), () => Dialog.Create<SettingsDialog>(), 34);
            ((RectTransform)settings.transform).Place(new Vector2(1, 1), new Vector2(x, -84), new Vector2(250, 96), new Vector2(1, 0.5f));
            Right((RectTransform)settings.transform, 0);
            x -= 266;
            var photos = UIKit.Button(Root, "white", "my_photos", "photo", new Vector2(300, 96), () => App.I.Show(App.I.PhotosPage), 34);
            ((RectTransform)photos.transform).Place(new Vector2(1, 1), new Vector2(x, -84), new Vector2(300, 96), new Vector2(1, 0.5f));
            Right((RectTransform)photos.transform, -266);
            x -= 316;
            var board = UIKit.IconButton(Root, "white", "trophy", 96, () => Dialog.Create<LeaderboardDialog>());
            ((RectTransform)board.transform).Place(new Vector2(1, 1), new Vector2(x, -84), new Vector2(96, 100), new Vector2(1, 0.5f));
            Right((RectTransform)board.transform, -582);
        }

        private void BuildLogo()
        {
            var kicker = UIKit.Rect("Kicker", Root).Place(new Vector2(0, 0.5f), new Vector2(Margin, 250), new Vector2(600, 40), new Vector2(0, 0.5f));
            Left(kicker, 0);
            var dot = UIKit.Img(kicker, Art.Ui("circle"), "Dot", false, Violet);
            dot.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(14, 14), new Vector2(0, 0.5f));
            var k = UIKit.LocText(kicker, "menu_kicker", 26, Muted, null, TextAlignmentOptions.Left);
            k.characterSpacing = 14;
            k.enableAutoSizing = false;
            k.textWrappingMode = TextWrappingModes.NoWrap;
            k.rectTransform.Stretch(28, 0, 0, 0);

            // "Pic" violet + "Pair" teal, chunky letters with a solid darker extrusion.
            logo = UIKit.Rect("Logo", Root).Place(new Vector2(0, 0.5f), new Vector2(Margin - 6, 130), new Vector2(760, 230), new Vector2(0, 0.5f));
            Left(logo, -6);
            float picW = LogoWord("Pic", Violet, VioletDark, 0);
            LogoWord("Pair", Teal, TealDark, picW - 2);

            var sub = UIKit.LocText(Root, "menu_sub", 40, Muted, null, TextAlignmentOptions.Left);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(Margin, -10), new Vector2(760, 56), new Vector2(0, 0.5f));
            Left(sub.rectTransform, 0);
            subRt = sub.rectTransform;
        }

        /// <summary>One logo word: a darker copy a few pixels lower gives the chunky extruded look.</summary>
        private float LogoWord(string word, Color face, Color side, float x)
        {
            float w = 0;
            for (int i = 0; i < 2; i++)
            {
                var t = UIKit.Text(logo, word, 196, i == 0 ? side : face, null, TextAlignmentOptions.Left);
                t.enableAutoSizing = false;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                w = t.GetPreferredValues(word).x;
                t.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(x + (i == 0 ? 4 : 0), i == 0 ? -10 : 0), new Vector2(w + 20, 240), new Vector2(0, 0.5f));
            }
            return w;
        }

        /// <summary>Right side: a tilted lavender board with three friends and a few sparkles.</summary>
        private void BuildHero()
        {
            hero = UIKit.Rect("Hero", Root).Place(new Vector2(1, 0.5f), new Vector2(-Margin - 400, 110), new Vector2(800, 520));
            var board = UIKit.Img(hero, Art.Ui("card_white"), "Board", true, new Color32(204, 188, 248, 255));
            board.pixelsPerUnitMultiplier = 0.7f;
            board.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(40, 0), new Vector2(560, 380));
            board.rectTransform.localEulerAngles = new Vector3(0, 0, 8);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    bool dark = (r * 4 + c) % 5 == 1;
                    var cell = UIKit.Img(board.transform, Art.Ui("white"), "Cell", false,
                        dark ? new Color32(186, 164, 242, 255) : new Color32(232, 224, 253, 255));
                    cell.preserveAspect = false;
                    cell.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-189 + c * 126, 112 - r * 112), new Vector2(108, 96));
                }

            Friend("a00_turtle", new Vector2(-150, -40), 380, -4, 0f);
            Friend("a07_ghost", new Vector2(250, 80), 320, 6, 1.3f);
            Friend("a02_goldfish", new Vector2(210, -170), 240, -8, 2.4f);

            Sparkle(new Vector2(110, 240), 70, new Color32(160, 120, 240, 255), 0f);
            Sparkle(new Vector2(-380, -160), 56, new Color32(240, 110, 170, 255), 1.1f);
            Sparkle(new Vector2(390, -60), 56, new Color32(60, 200, 165, 255), 2.2f);
        }

        private void Friend(string name, Vector2 pos, float size, float tilt, float phase)
        {
            Sprite pic = null;
            foreach (var s in Art.Creatures) if (s.name == name) { pic = s; break; }
            if (pic == null && Art.Creatures.Count > 0) pic = Art.Creatures[0];
            var img = UIKit.Img(hero, pic, "Friend", false, null, true);
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            img.rectTransform.localEulerAngles = new Vector3(0, 0, tilt);
            var poke = img.gameObject.AddComponent<Poke>();
            poke.Target = img.rectTransform;
            floaters.Add((img.rectTransform, phase, 8f));
        }

        private void Sparkle(Vector2 pos, float size, Color col, float phase)
        {
            var s = UIKit.Img(hero, Art.Fx("spark"), "Sparkle", false, col);
            s.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            floaters.Add((s.rectTransform, phase, 5f));
        }

        private void OnDestroy() => Loc.Changed -= RefreshProgress;

        private void RefreshProgress()
        {
            if (starsText == null) return;
            starsText.text = SaveSystem.Data.TotalStars.ToString();
            pairCard.Refresh();
            match3Card.Refresh();
        }

        protected override void OnShown()
        {
            RefreshProgress();
            logo.localScale = Vector3.one * 0.85f;
            logo.ScaleTo(1f, 0.6f, Ease.OutBack, null, 0.05f);
            for (int i = 0; i < floaters.Count; i++)
            {
                var f = floaters[i].rt;
                f.localScale = Vector3.zero;
                f.ScaleTo(1f, 0.5f, Ease.OutBack, null, 0.15f + i * 0.07f);
            }
        }

        private void Update()
        {
            if (Root.rect.size != lastSize) Layout();
            float t = Time.unscaledTime;
            foreach (var (rt, phase, amp) in floaters)
            {
                if (rt == null) continue;
                if (!home.TryGetValue(rt, out var h)) home[rt] = h = rt.anchoredPosition;
                rt.anchoredPosition = h + new Vector2(0, Mathf.Sin(t * 1.6f + phase) * amp);
            }
        }

        /// <summary>Tap a friend to make it jump.</summary>
        private sealed class Poke : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
        {
            public RectTransform Target;

            public void OnPointerClick(PointerEventData e)
            {
                AudioFx.Play(Sfx.Pop, Random.Range(0.9f, 1.3f));
                Haptics.Light();
                Target.Punch(0.2f, 0.5f);
                Game.Fx.Burst(Target, UIKit.Gold, 8, 400f, 36f);
            }

            public void OnPointerEnter(PointerEventData e)
            {
                if (Application.isMobilePlatform) return;
                Target.Punch(0.06f, 0.3f);
            }
        }
    }
}
