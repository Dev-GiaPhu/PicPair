using System;
using PicPair.Core;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>Modal popup with dimmer, chunky panel and pop-in animation.</summary>
    public abstract class Dialog : MonoBehaviour
    {
        protected RectTransform Root;
        protected RectTransform Panel;
        protected RectTransform Body;
        protected CanvasGroup Group;
        public bool Dismissable = true;
        public event Action Closed;
        private bool closing;

        public static T Create<T>() where T : Dialog
        {
            var root = UIKit.Rect(typeof(T).Name, App.I.DialogRoot).Stretch();
            var d = root.gameObject.AddComponent<T>();
            d.Root = root;
            d.Group = root.gameObject.AddComponent<CanvasGroup>();
            var dim = UIKit.Dimmer(root);
            var dimBtn = dim.gameObject.AddComponent<DimmerClick>();
            dimBtn.Owner = d;
            var size = d.Size;
            d.Panel = UIKit.Panel(root).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -10), size);
            d.Body = UIKit.Rect("Body", d.Panel).Stretch(40, 40, 50, 64);
            App.I.Register(d);
            d.Build();
            d.Open();
            return d;
        }

        protected virtual Vector2 Size => new Vector2(900, 620);
        protected abstract void Build();

        protected void Title(string key, params object[] args)
        {
            var rib = UIKit.Img(Panel, Art.Ui("ribbon"), "Ribbon", true).rectTransform;
            rib.Place(new Vector2(0.5f, 1f), new Vector2(0, 6), new Vector2(Mathf.Min(Size.x + 120, 820), 150));
            var t = UIKit.LocText(rib, key, 60, Color.white, Art.TitleMaterial, TextAlignmentOptions.Center, args);
            t.rectTransform.Stretch(150, 150, 16, 40);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMin = 30;
            t.fontSizeMax = 60;
        }

        protected PicButton CloseButton()
        {
            var b = UIKit.IconButton(Panel, "red", "close", 96, Close);
            ((RectTransform)b.transform).Place(new Vector2(1, 1), new Vector2(-10, -10), new Vector2(96, 100));
            return b;
        }

        private void Open()
        {
            Group.alpha = 0;
            Group.FadeTo(1, 0.2f);
            Panel.localScale = Vector3.one * 0.6f;
            Panel.ScaleTo(1f, 0.45f, Ease.OutBack);
            AudioFx.Play(Sfx.Whoosh, 1.2f, 0.6f);
            AudioFx.MusicDuck(true);
        }

        public void Close()
        {
            if (closing) return;
            closing = true;
            Group.blocksRaycasts = false;
            App.I.Unregister(this);
            if (!App.I.HasDialog) AudioFx.MusicDuck(false);
            Panel.ScaleTo(0.7f, 0.18f, Ease.InBack);
            Group.FadeTo(0, 0.2f, Ease.InQuad, () =>
            {
                Closed?.Invoke();
                Destroy(gameObject);
            });
        }

        private sealed class DimmerClick : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
        {
            public Dialog Owner;
            public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { if (Owner.Dismissable) Owner.Close(); }
        }

        protected static RectTransform Row(Transform parent, float height)
        {
            var r = UIKit.Rect("Row", parent);
            var le = r.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.flexibleWidth = 1;
            return r;
        }

        protected static VerticalLayoutGroup Column(RectTransform rt, float spacing = 18)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandHeight = false;
            v.childForceExpandWidth = true;
            return v;
        }
    }

    public sealed class ConfirmDialog : Dialog
    {
        private TextMeshProUGUI message;
        private Action onYes;
        protected override Vector2 Size => new Vector2(860, 480);

        protected override void Build()
        {
            message = UIKit.Text(Body, "", 44, UIKit.Ink).Body();
            message.rectTransform.Stretch(10, 10, 40, 150);
            var yes = UIKit.Button(Body, "green", "yes", "check", new Vector2(300, 130), () => { Close(); onYes?.Invoke(); });
            ((RectTransform)yes.transform).Place(new Vector2(0.5f, 0), new Vector2(170, 70), new Vector2(300, 130));
            var no = UIKit.Button(Body, "red", "no", "close", new Vector2(300, 130), Close);
            ((RectTransform)no.transform).Place(new Vector2(0.5f, 0), new Vector2(-170, 70), new Vector2(300, 130));
        }

        public void Setup(string text, Action yes)
        {
            message.text = text;
            onYes = yes;
        }
    }

    public sealed class SettingsDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(980, 870);

        protected override void Build()
        {
            Title("settings");
            CloseButton();
            var col = Column(Body, 14);
            col.padding = new RectOffset(30, 30, 70, 10);
            var d = SaveSystem.Data;
            ToggleRow(col.transform, "sound", "sound", d.sound, v => { d.sound = v; SaveSystem.Save(); });
            ToggleRow(col.transform, "music", "music", d.music, v => { d.music = v; SaveSystem.Save(); AudioFx.RefreshMusic(); });
            ToggleRow(col.transform, "vibration", "vibrate", d.haptics, v => { d.haptics = v; SaveSystem.Save(); if (v) Haptics.Medium(); });

            var langRow = Row(col.transform, 120);
            LabelWithIcon(langRow, "language", "globe");
            var en = UIKit.Button(langRow, Loc.Current == Lang.En ? "blue" : "white", null, null, new Vector2(170, 110), null);
            var vi = UIKit.Button(langRow, Loc.Current == Lang.Vi ? "blue" : "white", null, null, new Vector2(170, 110), null);
            AddLabel(en, "EN");
            AddLabel(vi, "VI");
            ((RectTransform)en.transform).Place(new Vector2(1, 0.5f), new Vector2(-200, 0), new Vector2(170, 110), new Vector2(1, 0.5f));
            ((RectTransform)vi.transform).Place(new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(170, 110), new Vector2(1, 0.5f));
            void SetLang(Lang l)
            {
                SaveSystem.Data.language = (int)l;
                SaveSystem.Save();
                Loc.Set(l);
                en.Visual.GetComponent<Image>().sprite = Art.Ui(l == Lang.En ? "button_blue" : "button_white");
                vi.Visual.GetComponent<Image>().sprite = Art.Ui(l == Lang.Vi ? "button_blue" : "button_white");
            }
            en.OnClick = () => SetLang(Lang.En);
            vi.OnClick = () => SetLang(Lang.Vi);

            var resetRow = Row(col.transform, 130);
            var style = UIKit.Button(resetRow, "purple", "theme", "palette", new Vector2(390, 116), () => Create<ThemeDialog>(), 40);
            ((RectTransform)style.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(-205, 0), new Vector2(390, 116));
            var reset = UIKit.Button(resetRow, "orange", "reset_progress", "retry", new Vector2(390, 116), () =>
                App.I.Confirm(Loc.T("reset_confirm"), () =>
                {
                    SaveSystem.ResetProgress();
                    App.I.Toast("OK");
                }), 40);
            ((RectTransform)reset.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(205, 0), new Vector2(390, 116));

            var ver = UIKit.Text(Panel, "PicPair v" + Application.version, 26, new Color(0.5f, 0.45f, 0.6f)).Body();
            ver.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(400, 36));
        }

        private static void AddLabel(PicButton b, string text)
        {
            var t = UIKit.Text(b.Visual.Find("Content"), text, 44, Color.white, Art.TitleMaterial);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 100;
            le.preferredHeight = 60;
        }

        private static void LabelWithIcon(RectTransform row, string key, string icon)
        {
            var bubble = UIKit.Img(row, Art.Ui("circle"), "IconBg", false, UIKit.Sky);
            bubble.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(92, 92));
            var ic = UIKit.Img(bubble.transform, Art.Icon(icon), "Icon");
            ic.rectTransform.Stretch(14, 14, 14, 14);
            var t = UIKit.LocText(row, key, 48, UIKit.Ink, null, TextAlignmentOptions.Left);
            t.rectTransform.Stretch(120, 380, 0, 0);
        }

        private static void ToggleRow(Transform parent, string key, string icon, bool value, Action<bool> changed)
        {
            var row = Row(parent, 110);
            LabelWithIcon(row, key, icon);
            var t = ToggleSwitch.Create(row, value, changed);
            ((RectTransform)t.transform).Place(new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(150, 82), new Vector2(1, 0.5f));
        }
    }

    /// <summary>Introduces a new mechanic phase or obstacle.</summary>
    public sealed class PhaseDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(1160, 800);
        private TextMeshProUGUI desc;
        private RectTransform demo;

        protected override void Build()
        {
            Title("new_mechanic");
            demo = UIKit.Rect("Demo", Body).Place(new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(900, 200));
            desc = UIKit.Text(Body, "", 40, UIKit.Ink).Body();
            desc.rectTransform.Stretch(30, 30, 280, 170);
            desc.enableAutoSizing = true;
            desc.fontSizeMin = 24;
            desc.fontSizeMax = 40;
            var ok = UIKit.Button(Body, "green", "got_it", "check", new Vector2(380, 130), Close);
            ((RectTransform)ok.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 64), new Vector2(380, 124));
        }

        /// <param name="tileSprite">tile_base / tile_stone for the plain row of three, or a demo name:
        /// demo_pair_lock, demo_m3_lock, demo_m3_ice, demo_specials (small looping animations of the rule).</param>
        public void Setup(string titleKey, string descKey, string tileSprite, string arrowIcon, float arrowRot)
        {
            desc.text = "<size=54><color=#E04B5B>" + Loc.T(titleKey) + "</color></size>\n" + Loc.T(descKey);
            switch (tileSprite)
            {
                case "demo_pair_lock": PairLockDemo(); return;
                case "demo_m3_lock": M3LockDemo(); return;
                case "demo_m3_ice": M3IceDemo(); return;
                case "demo_specials": SpecialsDemo(); return;
                case "demo_block": BlockDemo(); return;
            }
            // three tiles with an arrow, animated
            for (int i = 0; i < 3; i++)
            {
                bool stone = tileSprite == "tile_stone";
                var tile = UIKit.Img(demo, Art.Tile(stone ? "tile_stone" : "tile_base"), "T" + i);
                tile.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-190 + i * 190, 0), new Vector2(140, 160));
                var cre = Art.Creatures;
                if (cre.Count > 0 && !stone)
                {
                    var ic = UIKit.Img(tile.transform, cre[(i * 7 + 3) % cre.Count], "Icon");
                    ic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(112, 112));
                }
                tile.rectTransform.localScale = Vector3.zero;
                tile.rectTransform.ScaleTo(1f, 0.4f, Ease.OutBack, null, 0.2f + i * 0.1f);
            }
            if (!string.IsNullOrEmpty(arrowIcon))
            {
                var arrow = UIKit.Img(demo, Art.Icon(arrowIcon), "Arrow", false, UIKit.Gold);
                arrow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
                arrow.rectTransform.localEulerAngles = new Vector3(0, 0, arrowRot);
                Tween.Run(arrow, "bob", 100f, Ease.Linear, p =>
                {
                    if (!arrow) return;
                    float s = 1 + 0.12f * Mathf.Sin(Time.unscaledTime * 6);
                    arrow.rectTransform.localScale = Vector3.one * s;
                });
            }
        }

        // ------------------------------------------------------------ rule demos

        private const float DemoW = 150f;

        private PicPair.Game.TileView DemoTile(float x, int creature, int index)
        {
            var t = PicPair.Game.TileView.Create(demo, DemoW / PicPair.Game.TileView.SpriteW);
            var cre = Art.Creatures;
            t.Setup(default, creature, false, false, cre.Count > 0 ? cre[creature % cre.Count] : null, false);
            t.Rt.anchoredPosition = new Vector2(x, 0);
            t.Appear(0.2f + index * 0.08f);
            return t;
        }

        private Image DemoBlock(float x, int index)
        {
            var b = UIKit.Img(demo, Art.Tile("tile_iceblock"), "Block", false);
            b.raycastTarget = false;
            b.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(DemoW, DemoW * PicPair.Game.TileView.SpriteH / PicPair.Game.TileView.SpriteW));
            b.rectTransform.localScale = Vector3.zero;
            b.rectTransform.ScaleTo(1f, 0.4f, Ease.OutBack, null, 0.2f + index * 0.08f);
            return b;
        }

        /// <summary>Runs <paramref name="step"/> every frame with the time inside a repeating cycle.</summary>
        private void Loop(float period, Action<float> step)
        {
            float start = Time.unscaledTime + 0.9f;
            Tween.Run(demo, "demo", 100000f, Ease.Linear, _ =>
            {
                if (!demo) return;
                float t = Time.unscaledTime - start;
                step(t < 0 ? 0 : Mathf.Repeat(t, period));
            });
        }

        private static float Clamp01(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));

        /// <summary>Cleared tiles shrink away at [a, b] and come back at the end of the cycle.</summary>
        private static void Vanish(PicPair.Game.TileView t, float time, float a, float b, float back)
        {
            float s = time < back ? 1f - Clamp01(time, a, b) : Clamp01(time, back, back + 0.3f);
            t.Rt.localScale = Vector3.one * Mathf.Max(0, s);
        }

        /// <summary>A lock pops off at [a, a+0.3] and is back on from <paramref name="back"/>.</summary>
        private static void OpenLock(Image lk, float time, float a, float back)
        {
            if (time < a || time >= back)
            {
                lk.rectTransform.localScale = Vector3.one;
                lk.color = Color.white;
                return;
            }
            float k = Clamp01(time, a, a + 0.3f);
            lk.rectTransform.localScale = Vector3.one * (1f + 0.35f * k);
            lk.color = new Color(1, 1, 1, 1 - k);
        }

        /// <summary>Pair mode: a pair next to the locked tile is matched, then the lock opens.</summary>
        private void PairLockDemo()
        {
            var a1 = DemoTile(-200, 11, 0);
            var a2 = DemoTile(0, 11, 1);
            var locked = DemoTile(200, 24, 2);
            locked.SetLock(1, false);
            var lk = locked.LockImage;
            Loop(3f, t =>
            {
                a1.SetSelected(t > 0.4f && t < 1.1f);
                a2.SetSelected(t > 0.7f && t < 1.1f);
                Vanish(a1, t, 1.1f, 1.35f, 2.6f);
                Vanish(a2, t, 1.1f, 1.35f, 2.6f);
                OpenLock(lk, t, 1.45f, 2.6f);
            });
        }

        /// <summary>Swap 3: a line through the locked tile opens the lock and clears it.</summary>
        private void M3LockDemo()
        {
            var tiles = new[] { DemoTile(-200, 5, 0), DemoTile(0, 5, 1), DemoTile(200, 5, 2) };
            tiles[1].SetLock(1, false);
            var lk = tiles[1].LockImage;
            Loop(3f, t =>
            {
                foreach (var x in tiles) x.SetHint(t > 0.6f && t < 1.3f);
                OpenLock(lk, t, 1.2f, 2.6f);
                foreach (var x in tiles) Vanish(x, t, 1.45f, 1.7f, 2.6f);
            });
        }

        /// <summary>Swap 3: three tiles next to an ice block are cleared and the block cracks.</summary>
        private void M3IceDemo()
        {
            var tiles = new[] { DemoTile(-300, 8, 0), DemoTile(-100, 8, 1), DemoTile(100, 8, 2) };
            var block = DemoBlock(300, 3);
            Loop(3f, t =>
            {
                foreach (var x in tiles) x.SetHint(t > 0.5f && t < 1.1f);
                foreach (var x in tiles) Vanish(x, t, 1.1f, 1.35f, 2.6f);
                if (!block) return;
                // shake on the hit, then shatter
                float shake = t > 1.35f && t < 1.6f ? Mathf.Sin(t * 80f) * 8f * (1.6f - t) * 4f : 0f;
                float k = t < 2.6f ? Clamp01(t, 1.6f, 1.85f) : 0f;
                block.rectTransform.anchoredPosition = new Vector2(300 + shake, 0);
                block.rectTransform.localScale = Vector3.one * (t < 0.01f ? block.rectTransform.localScale.x : 1f + 0.3f * k);
                block.color = new Color(1, 1, 1, 1 - k);
            });
        }

        /// <summary>The four special tiles side by side, each with a short label.</summary>
        private void SpecialsDemo()
        {
            var kinds = new[] { M3Special.LineH, M3Special.LineV, M3Special.Bomb, M3Special.Rainbow };
            var labels = new[] { "sp_lineh", "sp_linev", "sp_bomb", "sp_rainbow" };
            for (int i = 0; i < 4; i++)
            {
                float x = -315 + i * 210;
                var t = DemoTile(x, 3 + i * 9, i);
                t.Rt.anchoredPosition = new Vector2(x, 22);
                t.Rt.localScale = Vector3.one * 1.05f;
                t.SetSpecial(kinds[i]);
                var label = UIKit.LocText(demo, labels[i], 34, UIKit.Ink, null, TextAlignmentOptions.Center).Body();
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, -96), new Vector2(206, 46));
            }
        }

        /// <summary>Block mode: a piece drops into the gap, the row fills up and clears.</summary>
        private void BlockDemo()
        {
            var tiles = new PicPair.Game.TileView[5];
            int[] kinds = { 4, 13, 22, 13, 31 };
            for (int i = 0; i < 5; i++) tiles[i] = DemoTile(-300 + i * 150, kinds[i], i);
            var drop = tiles[3];
            Loop(3.2f, t =>
            {
                // the piece falls into the empty slot
                float k = Ease01(Clamp01(t, 0.3f, 0.75f));
                drop.Rt.anchoredPosition = new Vector2(150, t > 2.9f ? 150 : Mathf.Lerp(150, 0, k));
                foreach (var x in tiles) x.SetHint(t > 0.8f && t < 1.35f);
                for (int i = 0; i < 5; i++)
                {
                    Vanish(tiles[i], t, 1.35f + i * 0.05f, 1.6f + i * 0.05f, i == 3 ? 2.9f : 2.6f);
                }
            });
        }

        private static float Ease01(float x) => 1f - (1f - x) * (1f - x);
    }

    public sealed class PauseDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(820, 880);
        public Action OnResume, OnRestart, OnLevels, OnHome;
        private GameObject levelsButton;

        /// <summary>Endless modes have no level list: drop that button and shorten the panel.</summary>
        public void HideLevels()
        {
            levelsButton.SetActive(false);
            Panel.sizeDelta = new Vector2(Panel.sizeDelta.x, Panel.sizeDelta.y - 138);
        }

        protected override void Build()
        {
            Title("paused");
            var col = Column(Body, 22);
            col.padding = new RectOffset(110, 110, 80, 0);
            Add(col.transform, "green", "resume", "play", () => { Close(); });
            Add(col.transform, "yellow", "restart", "retry", () => { Close(); OnRestart?.Invoke(); });
            levelsButton = Add(col.transform, "blue", "levels", "star", () => { Close(); OnLevels?.Invoke(); });
            Add(col.transform, "purple", "settings", "gear", () => Create<SettingsDialog>());
            Add(col.transform, "red", "main_menu", "home", () =>
            {
                // leaving drops the level in progress, so ask first
                var c = Create<ConfirmDialog>();
                c.Setup(Loc.T("leave_level"), () => { App.I.CloseAllDialogs(); App.I.Show(App.I.Menu); });
            });
            Closed += () => OnResume?.Invoke();
        }

        private static GameObject Add(Transform parent, string style, string key, string icon, Action a)
        {
            var b = UIKit.Button(parent, style, key, icon, new Vector2(560, 116), a, 44);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 116;
            return b.gameObject;
        }
    }

    public sealed class ResultDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(1000, 780);
        private bool built;

        protected override void Build() { Dismissable = false; }

        public void SetupWin(int level, int stars, int score, int best, Action next, Action retry, Action levels, int rank = 0)
        {
            if (built) return;
            built = true;
            Title("win_title");
            var starRow = UIKit.Rect("Stars", Body).Place(new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(700, 220));
            for (int i = 0; i < 3; i++)
            {
                var empty = UIKit.Img(starRow, Art.Ui("star_empty"), "E" + i);
                float x = (i - 1) * 210, y = i == 1 ? 30 : -10;
                float size = i == 1 ? 200 : 160;
                empty.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(size, size));
                if (i < stars)
                {
                    var full = UIKit.Img(starRow, Art.Ui("star_full"), "S" + i);
                    full.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(size, size));
                    full.rectTransform.localScale = Vector3.zero;
                    int idx = i;
                    full.rectTransform.ScaleTo(1f, 0.5f, Ease.OutBack, () =>
                    {
                        AudioFx.Play(Sfx.Star, 1f + idx * 0.15f);
                        Haptics.Light();
                        Game.Fx.Burst(full.rectTransform, UIKit.Gold, 14, 260f);
                    }, 0.45f + i * 0.3f);
                }
            }

            string praise = stars >= 3 ? "perfect" : stars == 2 ? "great" : "nice";
            var praiseT = UIKit.LocText(Body, praise, 58, new Color32(224, 75, 91, 255), Art.DarkOutlineMaterial);
            praiseT.color = UIKit.Gold;
            praiseT.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -305), new Vector2(800, 80));

            var scoreT = UIKit.Text(Body, Loc.T("score") + ": <color=#E04B5B>" + score + "</color>   " + Loc.T("best") + ": " + best, 44, UIKit.Ink);
            scoreT.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -385), new Vector2(860, 70));
            CountUp(scoreT, score, best);
            if (rank > 0 && rank <= 10)
            {
                var pill = UIKit.Img(Panel, Art.Ui("pill_dark"), "Rank", true, new Color(0.85f, 0.3f, 0.35f, 1f));
                pill.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-30, -110), new Vector2(250, 64), new Vector2(1f, 1f));
                var rt = UIKit.Text(pill.transform, Loc.T("lb_rank", rank), 34, Color.white, Art.SoftMaterial);
                rt.rectTransform.Stretch(14, 14, 0, 4);
                pill.rectTransform.localEulerAngles = new Vector3(0, 0, -8);
                pill.rectTransform.localScale = Vector3.zero;
                pill.rectTransform.ScaleTo(1f, 0.5f, Ease.OutBack, null, 1.4f);
            }

            var nextB = UIKit.Button(Body, "green", "next", "next", new Vector2(360, 140), () => { Close(); next(); });
            ((RectTransform)nextB.transform).Place(new Vector2(0.5f, 0), new Vector2(190, 80), new Vector2(360, 140));
            var retryB = UIKit.IconButton(Body, "yellow", "retry", 130, () => { Close(); retry(); });
            ((RectTransform)retryB.transform).Place(new Vector2(0.5f, 0), new Vector2(-90, 80), new Vector2(130, 136));
            var lvB = UIKit.IconButton(Body, "blue", "home", 130, () => { Close(); levels(); });
            ((RectTransform)lvB.transform).Place(new Vector2(0.5f, 0), new Vector2(-250, 80), new Vector2(130, 136));
            nextB.transform.Punch(0.08f, 0.6f);
        }

        private static void CountUp(TextMeshProUGUI t, int score, int best)
        {
            Tween.Run(t, "count", 1.0f, Ease.OutCubic, p =>
            {
                if (!t) return;
                t.text = Loc.T("score") + ": <color=#E04B5B>" + Mathf.RoundToInt(score * p) + "</color>   " + Loc.T("best") + ": " + best;
            }, null, 0.3f);
        }

        public void SetupLose(bool canRevive, Action revive, Action retry, Action levels,
            string titleKey = "lose_title", string bodyKey = "lose_body", string reviveKey = "revive", string icon = "clock")
        {
            if (built) return;
            built = true;
            Title(titleKey);
            var clock = UIKit.Img(Body, Art.Icon(icon), "Clock", false, UIKit.Coral);
            clock.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(180, 180));
            Tween.Run(clock, "wiggle", 100f, Ease.Linear, p =>
            {
                if (clock) clock.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 10) * 8);
            });
            var msg = UIKit.LocText(Body, canRevive ? bodyKey : "retry", 46, UIKit.Ink).Body();
            msg.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -320), new Vector2(860, 110));

            if (canRevive)
            {
                var rev = UIKit.Button(Body, "green", reviveKey, icon, new Vector2(360, 140), () => { Close(); revive(); });
                ((RectTransform)rev.transform).Place(new Vector2(0.5f, 0), new Vector2(190, 80), new Vector2(360, 140));
                rev.transform.Punch(0.08f, 0.6f);
            }
            var retryB = UIKit.Button(Body, canRevive ? "yellow" : "green", canRevive ? null : "retry", "retry",
                canRevive ? new Vector2(130, 136) : new Vector2(360, 140), () => { Close(); retry(); });
            ((RectTransform)retryB.transform).Place(new Vector2(0.5f, 0), canRevive ? new Vector2(-90, 80) : new Vector2(120, 80),
                canRevive ? new Vector2(130, 136) : new Vector2(360, 140));
            var lvB = UIKit.IconButton(Body, "blue", "home", 130, () => { Close(); levels(); });
            ((RectTransform)lvB.transform).Place(new Vector2(0.5f, 0), canRevive ? new Vector2(-250, 80) : new Vector2(-170, 80), new Vector2(130, 136));
        }
    }
}

namespace PicPair.UI
{
    /// <summary>Pick a visual style. Each card previews the style's tile, buttons and background.</summary>
    public sealed class ThemeDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(1760, 780);

        protected override void Build()
        {
            Title("theme_title");
            CloseButton();
            var themes = Art.Themes;
            float gap = 16, cardW = Mathf.Min(290f, (Size.x - 100 - gap * (themes.Length - 1)) / themes.Length);
            float x0 = -(themes.Length - 1) * (cardW + gap) / 2f;
            for (int i = 0; i < themes.Length; i++)
                Card(themes[i], new Vector2(x0 + i * (cardW + gap), -30), new Vector2(cardW, 540), i);
        }

        private void Card(ThemeInfo t, Vector2 pos, Vector2 size, int index)
        {
            bool current = t == Art.Theme;
            var b = UIKit.Button(Body, "white", null, null, size, null);
            var rt = (RectTransform)b.transform;
            rt.Place(new Vector2(0.5f, 0.5f), pos, size);
            b.OnClick = () =>
            {
                if (current) { Close(); return; }
                App.I.ApplyTheme(t.Id);
                App.I.Toast(Loc.T("theme_applied"));
            };

            // Background swatch with the theme's own pattern.
            var sw = UIKit.Img(b.Visual, Art.Ui("white"), "Swatch", false, t.Background);
            sw.preserveAspect = false;
            sw.rectTransform.Stretch(20, 20, 18, 176);
            var pat = Art.OfTheme(t, "ui/bg_pattern");
            if (pat != null)
            {
                var raw = UIKit.Rect("Pattern", sw.transform).Stretch().gameObject.AddComponent<RawImage>();
                raw.texture = pat.texture;
                raw.uvRect = new Rect(0, 0, 0.5f, 0.66f);
                raw.raycastTarget = false;
            }

            // Two tiles with creatures.
            var cre = Art.Creatures;
            for (int k = 0; k < 2; k++)
            {
                var tile = UIKit.Img(sw.transform, Art.OfTheme(t, "tiles/tile_base"), "Tile" + k);
                float ts = Mathf.Min(116f, (size.x - 44) / 2f);
                tile.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2((k - 0.5f) * ts, -26), new Vector2(ts, ts * 1.14f), new Vector2(0.5f, 1f));
                if (cre.Count > 0)
                {
                    var ic = UIKit.Img(tile.transform, cre[(index * 5 + k * 11 + 2) % cre.Count], "Icon");
                    ic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, ts * 0.07f), new Vector2(ts * 0.78f, ts * 0.78f));
                }
            }
            // Mini buttons.
            string[] styles = { "green", "blue", "yellow" };
            for (int k = 0; k < styles.Length; k++)
            {
                var mb = UIKit.Img(sw.transform, Art.OfTheme(t, "ui/button_" + styles[k]), "Btn" + k, true);
                mb.pixelsPerUnitMultiplier = 2f;
                float bw = Mathf.Min(70f, (size.x - 60) / 3f);
                mb.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2((k - 1) * (bw + 6), 22), new Vector2(bw, bw * 1.03f), new Vector2(0.5f, 0f));
            }
            var panel = UIKit.Img(sw.transform, Art.OfTheme(t, "ui/panel"), "Panel", true);
            panel.pixelsPerUnitMultiplier = 2.4f;
            panel.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 108), new Vector2(size.x - 80, 64), new Vector2(0.5f, 0f));

            var name = UIKit.Text(b.Visual, t.Name, 40, UIKit.Ink);
            name.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 128), new Vector2(size.x - 40, 54));
            name.textWrappingMode = TextWrappingModes.NoWrap;
            if (current)
            {
                var tag = UIKit.Img(b.Visual, Art.Ui("pill_dark"), "Current", true, new Color(0.2f, 0.65f, 0.3f, 1f));
                tag.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 72), new Vector2(190, 50));
                var tt = UIKit.LocText(tag.transform, "current", 30, Color.white, Art.SoftMaterial);
                tt.rectTransform.Stretch(10, 10, 0, 4);
                rt.Punch(0.05f, 0.4f);
            }
            rt.localScale = Vector3.zero;
            rt.ScaleTo(1f, 0.35f, Ease.OutBack, null, 0.1f + index * 0.06f);
        }
    }
}

namespace PicPair.UI
{
    /// <summary>Best runs on this device (no account needed).</summary>
    public sealed class LeaderboardDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(1180, 960);
        private static readonly Color[] Medal = { new Color32(255, 200, 60, 255), new Color32(190, 200, 220, 255), new Color32(222, 140, 80, 255) };

        public static GameMode LastMode = GameMode.Pair;
        private RectTransform content;
        private static readonly string[] TabKeys = { "mode_pair", "mode_match3", "mode_block" };
        private readonly PicButton[] tabs = new PicButton[3];

        protected override void Build()
        {
            Title("leaderboard");
            CloseButton();
            // One tab per game mode.
            for (int i = 0; i < tabs.Length; i++)
            {
                var mode = (GameMode)i;
                var tab = UIKit.Button(Body, "white", TabKeys[i], null, new Vector2(330, 86), () => Show(mode), 36);
                ((RectTransform)tab.transform).Place(new Vector2(0.5f, 1f), new Vector2((i - 1) * 350, -40), new Vector2(330, 86));
                tabs[i] = tab;
            }
            content = UIKit.Rect("Content", Body).Stretch(0, 0, 90, 0);
            Show(LastMode);
        }

        private void Show(GameMode mode)
        {
            LastMode = mode;
            for (int i = 0; i < tabs.Length; i++)
            {
                var img = tabs[i].Visual.GetComponent<Image>();
                img.sprite = Art.Ui(i == (int)mode ? "button_yellow" : "button_white");
            }
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            // Summary chips
            if (mode == GameMode.Block)
            {
                Chip(new Vector2(-260, -70), "best", SaveSystem.Data.blockBest.ToString("N0"), "star_full");
                Chip(new Vector2(260, -70), "lb_games", SaveSystem.Data.blockGames.ToString(), null);
            }
            else
            {
                var d = SaveSystem.Data.Of(mode);
                Chip(new Vector2(-260, -70), "lb_total_stars", d.TotalStars.ToString(), "star_full");
                Chip(new Vector2(260, -70), "lb_best_level", d.BestLevel.ToString(), null);
            }

            var list = UIKit.Rect("List", content);
            list.anchorMin = new Vector2(0, 0);
            list.anchorMax = new Vector2(1, 1);
            list.offsetMin = new Vector2(20, 60);
            list.offsetMax = new Vector2(-20, -150);
            var col = Column(list, 10);
            col.childForceExpandHeight = false;

            var recs = SaveSystem.Data.RecordsOf(mode);
            if (recs.Count == 0)
            {
                var empty = UIKit.LocText(list, "lb_empty", 44, UIKit.Ink);
                Destroy(col);
                empty.rectTransform.Stretch(20, 20, 40, 40);
            }
            for (int i = 0; i < Mathf.Min(8, recs.Count); i++) Row(col.transform, i, recs[i]);

            var note = UIKit.LocText(content, "lb_note", 28, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.6f)).Body();
            note.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(700, 40));
        }

        private void Chip(Vector2 pos, string labelKey, string value, string icon)
        {
            var chip = UIKit.Img(content, Art.Ui("pill_dark"), "Chip", true);
            chip.rectTransform.Place(new Vector2(0.5f, 1f), pos, new Vector2(460, 96));
            var label = UIKit.LocText(chip.transform, labelKey, 32, Color.white, Art.SoftMaterial, TextAlignmentOptions.Left);
            label.rectTransform.Stretch(icon != null ? 100 : 34, 130, 0, 4);
            var v = UIKit.Text(chip.transform, value, 50, UIKit.Gold, Art.SoftMaterial, TextAlignmentOptions.Right);
            v.rectTransform.Stretch(300, 30, 0, 6);
            if (icon != null)
            {
                var ic = UIKit.Img(chip.transform, Art.Ui(icon), "Icon");
                ic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(50, 4), new Vector2(84, 84));
            }
        }

        private static void Row(Transform parent, int index, RunRecord r)
        {
            var row = UIKit.Img(parent, Art.Ui("card_white"), "Row", true).rectTransform;
            row.GetComponent<Image>().pixelsPerUnitMultiplier = 2.2f;
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 72;

            var badge = UIKit.Img(row, Art.Ui("circle"), "Badge", false, index < 3 ? Medal[index] : new Color(0.55f, 0.58f, 0.75f));
            badge.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(46, 4), new Vector2(56, 56));
            var num = UIKit.Text(badge.transform, (index + 1).ToString(), 32, Color.white, Art.SoftMaterial);
            num.rectTransform.Stretch(0, 0, 0, 4);

            bool block = r.mode == (int)GameMode.Block;
            var lv = UIKit.Text(row, Loc.T(block ? "lines_n" : "level_n", r.level), 36, UIKit.Ink, null, TextAlignmentOptions.Left);
            lv.rectTransform.Stretch(96, 0, 0, 8);
            lv.rectTransform.anchorMax = new Vector2(0.4f, 1);

            for (int s = 0; s < (block ? 0 : 3); s++)
            {
                var st = UIKit.Img(row, Art.Ui(s < r.stars ? "star_full" : "star_empty"), "S" + s);
                st.rectTransform.Place(new Vector2(0.42f, 0.5f), new Vector2(s * 46, 4), new Vector2(46, 46));
            }

            var date = UIKit.Text(row, new System.DateTime(r.ticks).ToString("dd/MM"), 28, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.55f));
            date.rectTransform.Place(new Vector2(0.62f, 0.5f), new Vector2(0, 4), new Vector2(140, 50));

            var sc = UIKit.Text(row, r.score.ToString("N0"), 40, new Color32(224, 75, 91, 255), null, TextAlignmentOptions.Right);
            sc.rectTransform.Stretch(0, 34, 0, 8);
            sc.rectTransform.anchorMin = new Vector2(0.7f, 0);

            row.localScale = Vector3.zero;
            row.ScaleTo(1f, 0.35f, Ease.OutBack, null, 0.05f * index);
        }
    }

    /// <summary>"A new version is ready": downloads the APK with a progress bar, then the phone's installer opens.</summary>
    public sealed class UpdateDialog : Dialog
    {
        private Updater.Release release;
        private TextMeshProUGUI message;
        private RectTransform bar;
        private Image fill;
        private PicButton yes, later;
        protected override Vector2 Size => new Vector2(900, 580);

        protected override void Build()
        {
            Title("update_title");
            message = UIKit.Text(Body, "", 40, UIKit.Ink).Body();
            message.rectTransform.Stretch(10, 10, 50, 190);

            bar = UIKit.Img(Body, Art.Ui("panel"), "Bar", true, new Color(0, 0, 0, 0.15f)).rectTransform;
            bar.Place(new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(680, 56));
            fill = UIKit.Img(bar, null, "Fill", false, UIKit.Mint);
            fill.rectTransform.anchorMin = new Vector2(0, 0);
            fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.pivot = new Vector2(0, 0.5f);
            fill.rectTransform.offsetMin = new Vector2(8, 8);
            fill.rectTransform.offsetMax = new Vector2(8, -8);
            bar.gameObject.SetActive(false);

            yes = UIKit.Button(Body, "green", "update_now", "check", new Vector2(330, 130), Begin);
            ((RectTransform)yes.transform).Place(new Vector2(0.5f, 0), new Vector2(185, 70), new Vector2(330, 130));
            later = UIKit.Button(Body, "red", "later", "close", new Vector2(300, 130), Close);
            ((RectTransform)later.transform).Place(new Vector2(0.5f, 0), new Vector2(-185, 70), new Vector2(300, 130));
        }

        public void Setup(Updater.Release rel)
        {
            release = rel;
            var notes = rel.Notes;
            message.text = Loc.T("update_body", rel.version) + (string.IsNullOrEmpty(notes) ? "" : "\n<size=80%>" + notes + "</size>");
        }

        private void Begin()
        {
            Dismissable = false;
            yes.gameObject.SetActive(false);
            later.gameObject.SetActive(false);
            bar.gameObject.SetActive(true);
            message.text = Loc.T("update_downloading");
            StartCoroutine(Updater.Download(release, Progress, ok =>
            {
                if (ok) { Close(); return; }
                message.text = Loc.T("update_failed");
                Dismissable = true;
                bar.gameObject.SetActive(false);
                later.gameObject.SetActive(true);
            }));
        }

        private void Progress(float p)
        {
            float w = bar.rect.width - 16;
            fill.rectTransform.sizeDelta = new Vector2(w * Mathf.Clamp01(p), fill.rectTransform.sizeDelta.y);
        }
    }
}
