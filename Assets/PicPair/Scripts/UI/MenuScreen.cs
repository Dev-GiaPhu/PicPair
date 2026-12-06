using System.Collections.Generic;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>
    /// Home page, game style: a big bouncy sticker logo on the left, a little "board with friends" scene on the
    /// right, the two modes as chunky cards with a big PLAY button, and a HUD-like top bar. Sparkles drift
    /// slowly in the background and the friends hop in place.
    /// </summary>
    public sealed class MenuScreen : ScreenBase
    {
        private const float Margin = 150f;
        private const float LogoSize = 250f;
        private const float CardY = -320f, CardH = 330f;
        public static readonly Color Violet = new Color32(123, 82, 217, 255);
        public static readonly Color VioletDark = new Color32(76, 44, 160, 255);
        public static readonly Color Teal = new Color32(26, 160, 136, 255);
        public static readonly Color TealDark = new Color32(12, 98, 84, 255);
        public static readonly Color Muted = new Color32(98, 84, 140, 255);

        private RectTransform logo, logoInner, hero, topBar;
        private float logoW;
        private readonly List<Friendly> friends = new List<Friendly>();
        private readonly List<Drifter> drifters = new List<Drifter>();
        private TextMeshProUGUI starsText;
        private ModeCard pairCard, match3Card;

        private sealed class Friendly { public RectTransform Rt; public Vector2 Home; public float Phase, Tilt; public bool Hop; }
        private sealed class Drifter { public RectTransform Rt; public Image Img; public float X, Speed, Phase, Size, Alpha; public float Y; }

        protected override void Build()
        {
            BuildDrifters();
            BuildTopBar();
            BuildLogo();
            BuildHero();
            match3Card = ModeCard.Create(Root, GameMode.Match3, new Vector2(-400, CardY));
            pairCard = ModeCard.Create(Root, GameMode.Pair, new Vector2(400, CardY));
            Layout();
            Loc.Changed += RefreshProgress;
        }

        // ------------------------------------------------------------ responsive layout
        // The canvas keeps a fixed height (1080) and is at least 1440 wide, so only the width changes between
        // screens: wide phones (19.5:9 and up), PCs (16:9) and tablets (4:3). Margins shrink on narrow screens,
        // the hero scene and the logo scale down so they never collide, and the cards always fill the width.

        private readonly List<(RectTransform rt, float dx)> leftItems = new List<(RectTransform, float)>();
        private readonly List<(RectTransform rt, float dx)> rightItems = new List<(RectTransform, float)>();
        private RectTransform subRt;
        private Vector2 lastSize;

        private void Left(RectTransform rt, float dx) => leftItems.Add((rt, dx));
        private void Right(RectTransform rt, float dx) => rightItems.Add((rt, dx));

        private float margin = Margin;

        private void Layout()
        {
            var size = Root.rect.size;
            lastSize = size;
            float w = size.x > 10 ? size.x : 1920f, h = size.y > 10 ? size.y : 1080f;
            float aspect = w / h;
            float m = margin = aspect >= 1.74f ? Margin : aspect >= 1.5f ? 110f : 72f;
            foreach (var (rt, dx) in leftItems) rt.anchoredPosition = new Vector2(m + dx, rt.anchoredPosition.y);
            foreach (var (rt, dx) in rightItems) rt.anchoredPosition = new Vector2(-m + dx, rt.anchoredPosition.y);

            // Hero gets what is left right of the logo column; the logo shrinks a little on narrow screens.
            float s = Mathf.Clamp((w - 2 * m - 820f) / 760f, 0.55f, 1f);
            hero.localScale = Vector3.one * s;
            hero.anchoredPosition = new Vector2(-m - 380f * s, hero.anchoredPosition.y);
            float col = w - 2 * m - 700f * s;
            float ls = Mathf.Clamp(col / (logoW + 30f), 0.6f, 1f);
            logo.localScale = Vector3.one * ls;
            subRt.sizeDelta = new Vector2(Mathf.Max(420f, col), subRt.sizeDelta.y);
            Span((RectTransform)match3Card.transform, true, m);
            Span((RectTransform)pairCard.transform, false, m);
        }

        private static void Span(RectTransform rt, bool left, float m)
        {
            rt.anchorMin = new Vector2(left ? 0f : 0.5f, 0.5f);
            rt.anchorMax = new Vector2(left ? 0.5f : 1f, 0.5f);
            rt.offsetMin = new Vector2(left ? m : 18f, CardY - CardH / 2);
            rt.offsetMax = new Vector2(left ? -18f : -m, CardY + CardH / 2);
        }

        // ------------------------------------------------------------ top bar (HUD)

        private void BuildTopBar()
        {
            topBar = UIKit.Rect("TopBar", Root).Stretch();

            // Star counter: a chunky white pill with a big star overlapping its left end.
            var pillImg = UIKit.Img(topBar, Art.Ui("button_white"), "Stars", true);
            pillImg.pixelsPerUnitMultiplier = 1.5f;
            var pill = pillImg.rectTransform;
            pill.Place(new Vector2(0, 1), new Vector2(Margin + 40, -90), new Vector2(230, 96), new Vector2(0, 0.5f));
            Left(pill, 40);
            var star = UIKit.Img(pill, Art.Ui("star_full"), "Star");
            star.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(-46, 6), new Vector2(104, 104), new Vector2(0, 0.5f));
            Tween.Run(star.rectTransform, "spin", 100000f, Ease.Linear, p =>
            {
                if (star) star.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 1.4f) * 8f);
            });
            starsText = UIKit.Text(pill, "", 50, UIKit.Ink, null, TextAlignmentOptions.Center);
            starsText.rectTransform.Stretch(60, 18, 0, 14);
            starsText.textWrappingMode = TextWrappingModes.NoWrap;

            // Right: chunky square buttons, the photo button keeps its label because it is the special feature.
            const float bs = 112f;
            var settings = UIKit.IconButton(topBar, "white", "gear", bs, () => Dialog.Create<SettingsDialog>());
            ((RectTransform)settings.transform).Place(new Vector2(1, 1), new Vector2(-Margin, -90), new Vector2(bs, bs * 1.05f), new Vector2(1, 0.5f));
            Right((RectTransform)settings.transform, 0);
            var board = UIKit.IconButton(topBar, "white", "trophy", bs, () => Dialog.Create<LeaderboardDialog>());
            ((RectTransform)board.transform).Place(new Vector2(1, 1), new Vector2(-Margin - 130, -90), new Vector2(bs, bs * 1.05f), new Vector2(1, 0.5f));
            Right((RectTransform)board.transform, -130);
            var photos = UIKit.Button(topBar, "yellow", "my_photos", "photo", new Vector2(330, bs * 1.05f), () => App.I.Show(App.I.PhotosPage), 40);
            ((RectTransform)photos.transform).Place(new Vector2(1, 1), new Vector2(-Margin - 260, -90), new Vector2(330, bs * 1.05f), new Vector2(1, 0.5f));
            Right((RectTransform)photos.transform, -260);
        }

        // ------------------------------------------------------------ logo

        private void BuildLogo()
        {
            // "Pic" violet + "Pair" teal: sticker letters with a thick white outline and a solid dark extrusion.
            logo = UIKit.Rect("Logo", Root).Place(new Vector2(0, 0.5f), new Vector2(Margin - 10, 175), new Vector2(900, 300), new Vector2(0, 0.5f));
            Left(logo, -10);
            logoInner = UIKit.Rect("Inner", logo).Stretch();
            float picW = LogoWord("Pic", Violet, VioletDark, 0, -4f);
            float pairW = LogoWord("Pair", Teal, TealDark, picW - 6, 3f);
            logoW = picW + pairW;

            var sub = UIKit.LocText(Root, "menu_sub", 42, Muted, null, TextAlignmentOptions.Left).Body();
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(Margin, -12), new Vector2(800, 60), new Vector2(0, 0.5f));
            Left(sub.rectTransform, 0);
            subRt = sub.rectTransform;
        }

        /// <summary>One logo word, slightly tilted: a dark copy below (the extrusion) and the coloured face on top.</summary>
        private float LogoWord(string word, Color face, Color side, float x, float tilt)
        {
            var white = Color.white;
            var holder = UIKit.Rect(word, logoInner);
            float w = 0;
            for (int i = 0; i < 2; i++)
            {
                var mat = Art.Outlined(white, 0.22f, i == 0 ? (Color?)new Color(0.2f, 0.12f, 0.4f, 0.35f) : null);
                var t = UIKit.Text(holder, word, LogoSize, i == 0 ? side : face, mat, TextAlignmentOptions.Left);
                t.enableAutoSizing = false;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                w = t.GetPreferredValues(word).x;
                t.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(i == 0 ? 5 : 0, i == 0 ? -16 : 0), new Vector2(w + 40, 320), new Vector2(0, 0.5f));
            }
            holder.Place(new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(w + 40, 320), new Vector2(0, 0.5f));
            holder.localEulerAngles = new Vector3(0, 0, tilt);
            return w;
        }

        // ------------------------------------------------------------ hero scene

        /// <summary>Right side: a tilted lavender board with three friends and a few sparkles.</summary>
        private void BuildHero()
        {
            hero = UIKit.Rect("Hero", Root).Place(new Vector2(1, 0.5f), new Vector2(-Margin - 380, 130), new Vector2(760, 500));
            var board = UIKit.Img(hero, Art.Ui("panel_blue"), "Board", true, new Color32(232, 222, 255, 255));
            board.pixelsPerUnitMultiplier = 0.8f;
            board.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(40, 0), new Vector2(560, 390));
            board.rectTransform.localEulerAngles = new Vector3(0, 0, 7);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    var cell = UIKit.Img(board.transform, Art.Tile("tile_base"), "Cell", false, new Color(1, 1, 1, 0.9f));
                    cell.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-189 + c * 126, 106 - r * 112), new Vector2(108, 112));
                }

            Friend("a00_turtle", new Vector2(-150, -40), 380, -4, 0f, true);
            Friend("a07_ghost", new Vector2(250, 80), 320, 6, 1.3f, false);
            Friend("a02_goldfish", new Vector2(210, -170), 240, -8, 2.4f, true);

            Sparkle(new Vector2(110, 240), 74, new Color32(160, 120, 240, 255), 0f);
            Sparkle(new Vector2(-380, -160), 58, new Color32(240, 110, 170, 255), 1.1f);
            Sparkle(new Vector2(390, -60), 58, new Color32(60, 200, 165, 255), 2.2f);
        }

        private void Friend(string name, Vector2 pos, float size, float tilt, float phase, bool hop)
        {
            Sprite pic = null;
            foreach (var s in Art.Creatures) if (s.name == name) { pic = s; break; }
            if (pic == null && Art.Creatures.Count > 0) pic = Art.Creatures[0];
            var img = UIKit.Img(hero, pic, "Friend", false, null, true);
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), new Vector2(0.5f, 0.1f));
            img.rectTransform.anchoredPosition = pos - new Vector2(0, size * 0.4f);
            img.rectTransform.localEulerAngles = new Vector3(0, 0, tilt);
            var poke = img.gameObject.AddComponent<Poke>();
            poke.Target = img.rectTransform;
            friends.Add(new Friendly { Rt = img.rectTransform, Home = img.rectTransform.anchoredPosition, Phase = phase, Tilt = tilt, Hop = hop });
        }

        private void Sparkle(Vector2 pos, float size, Color col, float phase)
        {
            var s = UIKit.Img(hero, Art.Fx("spark"), "Sparkle", false, col);
            s.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            friends.Add(new Friendly { Rt = s.rectTransform, Home = pos, Phase = phase, Tilt = 0, Hop = false });
        }

        /// <summary>Soft sparkles and dots that drift up slowly behind everything.</summary>
        private void BuildDrifters()
        {
            var layer = UIKit.Rect("Drift", Root).Stretch();
            Color[] cols = { new Color32(170, 140, 245, 255), new Color32(120, 210, 185, 255), new Color32(255, 170, 200, 255), new Color32(255, 214, 120, 255) };
            for (int i = 0; i < 18; i++)
            {
                bool spark = i % 3 == 0;
                var img = UIKit.Img(layer, Art.Fx(spark ? "spark" : "dot"), "D", false, cols[i % cols.Length]);
                var d = new Drifter
                {
                    Rt = img.rectTransform, Img = img,
                    X = Random.value, Y = Random.value, Speed = Random.Range(0.015f, 0.04f),
                    Phase = Random.value * 6.28f, Size = spark ? Random.Range(30f, 52f) : Random.Range(14f, 26f),
                    Alpha = Random.Range(0.35f, 0.7f),
                };
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
                img.rectTransform.sizeDelta = new Vector2(d.Size, d.Size);
                drifters.Add(d);
            }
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
            // Bouncy entrance: logo pops, friends pop one by one, cards rise, top bar drops in.
            logoInner.localScale = Vector3.one * 0.5f;
            logoInner.ScaleTo(1f, 0.7f, Ease.OutElastic, null, 0.05f);
            for (int i = 0; i < friends.Count; i++)
            {
                var f = friends[i].Rt;
                f.localScale = Vector3.zero;
                f.ScaleTo(1f, 0.5f, Ease.OutBack, null, 0.2f + i * 0.07f);
            }
            Rise((RectTransform)match3Card.transform, 0.15f);
            Rise((RectTransform)pairCard.transform, 0.25f);
            topBar.anchoredPosition = new Vector2(0, 160);
            topBar.MoveTo(Vector2.zero, 0.5f, Ease.OutBack, null, 0.1f);
        }

        private static void Rise(RectTransform card, float delay)
        {
            var v = card.Find("Visual") as RectTransform;
            if (v == null) return;
            v.anchoredPosition = new Vector2(0, -260);
            v.MoveTo(Vector2.zero, 0.55f, Ease.OutBack, null, delay);
        }

        private void Update()
        {
            if (Root.rect.size != lastSize) Layout();
            float t = Time.unscaledTime;

            // Logo: gentle breathing + a slow wobble.
            logo.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 0.9f) * 1.2f);

            // Friends hop: a short jump with squash on landing; sparkles just float and twinkle.
            foreach (var f in friends)
            {
                if (f.Rt == null) continue;
                if (f.Hop)
                {
                    float cyc = Mathf.Repeat(t * 0.55f + f.Phase * 0.3f, 1f);
                    float jump = cyc < 0.35f ? Mathf.Sin(cyc / 0.35f * Mathf.PI) : 0f;
                    float land = cyc >= 0.35f && cyc < 0.5f ? Mathf.Sin((cyc - 0.35f) / 0.15f * Mathf.PI) : 0f;
                    f.Rt.anchoredPosition = f.Home + new Vector2(0, jump * 26f);
                    if (!Tween.IsRunning(f.Rt, "scale") && !Tween.IsRunning(f.Rt, "punch"))
                        f.Rt.localScale = new Vector3(1f + land * 0.07f - jump * 0.03f, 1f - land * 0.08f + jump * 0.04f, 1f);
                }
                else
                {
                    f.Rt.anchoredPosition = f.Home + new Vector2(0, Mathf.Sin(t * 1.6f + f.Phase) * 9f);
                    f.Rt.localEulerAngles = new Vector3(0, 0, f.Tilt + Mathf.Sin(t * 1.1f + f.Phase) * 3f);
                }
            }

            var size = Root.rect.size;
            foreach (var d in drifters)
            {
                d.Y += d.Speed * Time.unscaledDeltaTime;
                if (d.Y > 1.05f) { d.Y = -0.05f; d.X = Random.value; }
                d.Rt.anchoredPosition = new Vector2(d.X * size.x + Mathf.Sin(t * 0.7f + d.Phase) * 24f, d.Y * size.y);
                var c = d.Img.color;
                c.a = d.Alpha * (0.6f + 0.4f * Mathf.Sin(t * 2f + d.Phase));
                d.Img.color = c;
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
