using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using PicPair.Core;
using PicPair.Images;
using PicPair.Services;
using PicPair.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>The play screen: HUD, board, power-ups, timer, combos and level flow.</summary>
    public sealed class GameScreen : ScreenBase
    {
        private const int StartHints = 3, StartShuffles = 2, StartFreezes = 1;
        private const float ComboWindow = 4f, MismatchPenalty = 2f, FreezeSeconds = 10f, ReviveSeconds = 30f;

        private BoardView board;
        private RectTransform boardArea;
        private TextMeshProUGUI levelText, scoreText, comboText, loadingText, ruleText;
        private RectTransform ruleIcons;
        private Image timerFill, timerIcon;
        private RectTransform timerFillRt, timerRoot;
        private float timerMaxWidth;
        private PowerCard hintCard, shuffleCard, freezeCard;

        private LevelSpec spec;
        private int level, score, combo, hints, shuffles, freezes, mismatches;
        private float timeLeft, timeTotal, lastMatchTime = -99f, freezeLeft, nextTick;
        private bool running, revived, ending;
        private int buildToken;

        // ------------------------------------------------------------ layout

        protected override void Build()
        {
            // Top bar
            var top = UIKit.Rect("TopBar", Root).Place(new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(0, 130), new Vector2(0.5f, 1f));
            top.anchorMin = new Vector2(0, 1);
            top.anchorMax = new Vector2(1, 1);
            top.offsetMin = new Vector2(30, -150);
            top.offsetMax = new Vector2(-30, -20);

            var pause = UIKit.IconButton(top, "blue", "pause", 116, OpenPause);
            ((RectTransform)pause.transform).Place(new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(116, 122), new Vector2(0, 0.5f));

            var lvPill = UIKit.Img(top, Art.Ui("pill_dark"), "LevelPill", true).rectTransform;
            lvPill.Place(new Vector2(0, 0.5f), new Vector2(140, 0), new Vector2(300, 100), new Vector2(0, 0.5f));
            levelText = UIKit.Text(lvPill, "", 46, Color.white, Art.SoftMaterial);
            levelText.rectTransform.Stretch(10, 10, 0, 6);
            levelText.textWrappingMode = TextWrappingModes.NoWrap;

            // Timer
            timerRoot = UIKit.Rect("Timer", top);
            timerRoot.anchorMin = new Vector2(0, 0.5f);
            timerRoot.anchorMax = new Vector2(1, 0.5f);
            timerRoot.offsetMin = new Vector2(550, -35);
            timerRoot.offsetMax = new Vector2(-380, 35);
            var tbg = UIKit.Img(timerRoot, Art.Ui("bar_bg"), "BG", true);
            tbg.rectTransform.Stretch(0, 0, -6, -6);
            timerFill = UIKit.Img(timerRoot, Art.Ui("bar_fill"), "Fill", true, UIKit.Mint);
            timerFillRt = timerFill.rectTransform;
            timerFillRt.anchorMin = new Vector2(0, 0.5f);
            timerFillRt.anchorMax = new Vector2(0, 0.5f);
            timerFillRt.pivot = new Vector2(0, 0.5f);
            timerFillRt.anchoredPosition = new Vector2(12, 0);
            timerMaxWidth = 736;
            timerFillRt.sizeDelta = new Vector2(timerMaxWidth, 46);
            var clockBg = UIKit.Img(timerRoot, Art.Ui("circle"), "ClockBg", false, Art.Theme.Hud);
            clockBg.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(-30, 0), new Vector2(110, 110));
            timerIcon = UIKit.Img(clockBg.transform, Art.Icon("clock"), "Clock");
            timerIcon.rectTransform.Stretch(18, 18, 16, 20);

            // Score
            var scorePill = UIKit.Img(top, Art.Ui("pill_dark"), "ScorePill", true).rectTransform;
            scorePill.Place(new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(340, 100), new Vector2(1, 0.5f));
            var star = UIKit.Img(scorePill, Art.Ui("star_full"), "Star");
            star.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(10, 4), new Vector2(110, 110));
            scoreText = UIKit.Text(scorePill, "0", 52, Color.white, Art.SoftMaterial, TextAlignmentOptions.Right);
            scoreText.rectTransform.Stretch(110, 30, 0, 6);
            comboText = UIKit.Text(Root, "", 54, UIKit.Gold, Art.TitleMaterial);
            comboText.rectTransform.Place(new Vector2(1, 1), new Vector2(-200, -200), new Vector2(420, 80));
            comboText.textWrappingMode = TextWrappingModes.NoWrap;

            // Left: rule panel
            var rule = UIKit.Panel(Root, "panel_blue", "Rule").rectTransform;
            rule.Place(new Vector2(0, 0.5f), new Vector2(30, -60), new Vector2(200, 340), new Vector2(0, 0.5f));
            ruleIcons = UIKit.Rect("Icons", rule).Place(new Vector2(0.5f, 1f), new Vector2(0, -95), new Vector2(170, 110));
            ruleText = UIKit.Text(rule, "", 30, Color.white, Art.SoftMaterial);
            ruleText.rectTransform.Stretch(16, 16, 160, 50);
            ruleText.enableAutoSizing = true;
            ruleText.fontSizeMin = 18;
            ruleText.fontSizeMax = 30;

            // Right: power-ups
            var powers = UIKit.Rect("Powers", Root).Place(new Vector2(1, 0.5f), new Vector2(-30, -60), new Vector2(180, 640), new Vector2(1, 0.5f));
            hintCard = PowerCard.Create(powers, "hint", "hint", new Color32(255, 216, 77, 255), new Vector2(0, 210), UseHint);
            shuffleCard = PowerCard.Create(powers, "shuffle", "shuffle", new Color32(180, 140, 255, 255), new Vector2(0, 0), UseShuffle);
            freezeCard = PowerCard.Create(powers, "freeze", "freeze", new Color32(91, 192, 248, 255), new Vector2(0, -210), UseFreeze);

            // Board
            boardArea = UIKit.Rect("BoardArea", Root);
            boardArea.anchorMin = Vector2.zero;
            boardArea.anchorMax = Vector2.one;
            boardArea.offsetMin = new Vector2(250, 20);
            boardArea.offsetMax = new Vector2(-230, -170);
            board = BoardView.Create(boardArea);
            board.Matched += OnMatched;
            board.Mismatched += () =>
            {
                combo = 0;
                mismatches++;
                // A wrong pair costs time.
                timeLeft = Mathf.Max(0f, timeLeft - MismatchPenalty);
                Fx.FloatText(timerRoot, Loc.T("time_penalty", (int)MismatchPenalty), UIKit.Coral, 44, new Vector2(300, -40));
                UpdateHud();
            };
            board.Cleared += OnCleared;

            var loadPlate = UIKit.Img(Root, Art.Ui("pill_dark"), "LoadingPlate", true);
            loadPlate.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 110));
            loadingText = UIKit.LocText(loadPlate.transform, "generating", 46, Color.white, Art.SoftMaterial);
            loadingText.rectTransform.Stretch(30, 30, 0, 4);
            loadingText.transform.parent.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ level flow

        public void StartLevel(int lv)
        {
            level = Mathf.Max(1, lv);
            StartCoroutine(BuildLevel(++buildToken));
        }

        private IEnumerator BuildLevel(int token)
        {
            running = false;
            ending = false;
            revived = false;
            board.Clear();
            score = 0;
            combo = 0;
            mismatches = 0;
            hints = StartHints;
            shuffles = StartShuffles;
            freezes = StartFreezes;
            freezeLeft = 0;
            loadingText.transform.parent.gameObject.SetActive(true);
            loadingText.transform.localScale = Vector3.one;

            var (pictures, photoFlags) = BuildPicturePool(out int maxTypes);
            spec = LevelSpec.For(level, maxTypes);
            var task = Task.Run(() => LevelGenerator.Generate(spec));
            while (!task.IsCompleted) yield return null;
            if (token != buildToken) yield break;
            loadingText.transform.parent.gameObject.SetActive(false);
            if (task.IsFaulted)
            {
                Debug.LogException(task.Exception);
                App.I.Toast("Error");
                yield break;
            }

            // Pick this level's pictures: player photos first, then creatures.
            var rng = new System.Random(spec.Seed);
            var order = new List<int>();
            for (int i = 0; i < pictures.Count; i++) order.Add(i);
            int photoCount = 0;
            foreach (var f in photoFlags) if (f) photoCount++;
            ShuffleRange(order, 0, photoCount, rng);
            ShuffleRange(order, photoCount, order.Count, rng);
            var typeSprites = new Sprite[spec.Types];
            var typePhoto = new bool[spec.Types];
            for (int t = 0; t < spec.Types; t++)
            {
                int idx = order[t % order.Count];
                typeSprites[t] = pictures[idx];
                typePhoto[t] = photoFlags[idx];
            }
            // Mix photos among the creature types so they aren't all in one corner of the ID space.
            for (int i = typeSprites.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (typeSprites[i], typeSprites[j]) = (typeSprites[j], typeSprites[i]);
                (typePhoto[i], typePhoto[j]) = (typePhoto[j], typePhoto[i]);
            }

            Canvas.ForceUpdateCanvases();
            board.Build(task.Result, typeSprites, typePhoto, spec.Seed);
            board.InputEnabled = true;
            timeTotal = spec.Seconds;
            timeLeft = timeTotal;
            UpdateRulePanel();
            UpdateHud();
            Banner();
            AudioFx.Play(Sfx.Whoosh);

            if (!ShowPhaseIntro()) running = true;
        }

        private static void ShuffleRange(List<int> list, int from, int to, System.Random rng)
        {
            for (int i = to - 1; i > from; i--)
            {
                int j = rng.Next(from, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static (List<Sprite>, List<bool>) BuildPicturePool(out int maxTypes)
        {
            var sprites = new List<Sprite>();
            var flags = new List<bool>();
            if (SaveSystem.Data.usePhotos)
                foreach (var p in App.I.Photos.Photos)
                {
                    var s = PhotoSprites.Get(p);
                    if (s == null) continue;
                    sprites.Add(s);
                    flags.Add(true);
                }
            foreach (var c in Art.Creatures)
            {
                sprites.Add(c);
                flags.Add(false);
            }
            maxTypes = sprites.Count;
            return (sprites, flags);
        }

        private void Banner()
        {
            var b = UIKit.Rect("Banner", Root).Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 220));
            var rib = UIKit.Img(b, Art.Ui("ribbon"), "Ribbon", true);
            rib.rectTransform.Stretch();
            var t = UIKit.Text(b, Loc.T("level_n", level), 80, Color.white, Art.TitleMaterial);
            t.rectTransform.Stretch(160, 160, 0, 60);
            var cg = b.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            b.localScale = Vector3.zero;
            b.ScaleTo(1f, 0.45f, Ease.OutBack);
            cg.FadeTo(0, 0.3f, Ease.InQuad, () => { if (b) Destroy(b.gameObject); }, 1.1f);
        }

        private bool ShowPhaseIntro()
        {
            var seen = SaveSystem.Data.seenTips;
            int tipId = -1;
            string titleKey = null, descKey = null, tileSprite = "tile_base", arrow = null;
            float rot = 0;
            if ((level == 1 || level == 6 || level == 11 || level == 16 || level == 21) && !seen.Contains(spec.Phase))
            {
                tipId = spec.Phase;
                titleKey = "phase_" + spec.Phase;
                descKey = "phase_desc_" + spec.Phase;
                (arrow, rot) = ShiftArrow(spec.Shift);
                if (spec.Phase == 0) arrow = null;
            }
            else if (spec.Ice > 0 && !seen.Contains(100))
            {
                tipId = 100;
                titleKey = "ice_title";
                descKey = "ice_tip";
                tileSprite = "tile_ice";
            }
            else if (spec.Stones > 0 && !seen.Contains(101))
            {
                tipId = 101;
                titleKey = "stone_title";
                descKey = "stone_tip";
                tileSprite = "tile_stone";
            }
            if (tipId < 0) return false;

            seen.Add(tipId);
            SaveSystem.Save();
            Tween.Delay(0.9f, () =>
            {
                var d = Dialog.Create<PhaseDialog>();
                d.Setup(titleKey, descKey, tileSprite, arrow, rot);
                d.Closed += () => { running = true; };
            });
            return true;
        }

        private static (string icon, float rot) ShiftArrow(ShiftMode m)
        {
            switch (m)
            {
                case ShiftMode.Down: return ("back", 90);
                case ShiftMode.Up: return ("back", -90);
                case ShiftMode.Left: return ("back", 0);
                case ShiftMode.Right: return ("back", 180);
                case ShiftMode.CenterH:
                case ShiftMode.CenterV: return ("shuffle", 0);
                case ShiftMode.OutwardH:
                case ShiftMode.OutwardV: return ("shuffle", 90);
                default: return ("star", 0);
            }
        }

        private void UpdateRulePanel()
        {
            for (int i = ruleIcons.childCount - 1; i >= 0; i--) Destroy(ruleIcons.GetChild(i).gameObject);
            void Arrow(Vector2 pos, float rot, float size = 90)
            {
                var a = UIKit.Img(ruleIcons, Art.Icon("back"), "A", false, UIKit.Gold);
                a.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
                a.rectTransform.localEulerAngles = new Vector3(0, 0, rot);
            }
            switch (spec.Shift)
            {
                case ShiftMode.None:
                    var s = UIKit.Img(ruleIcons, Art.Ui("star_full"), "S");
                    s.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
                    break;
                case ShiftMode.Down: Arrow(Vector2.zero, 90, 110); break;
                case ShiftMode.Up: Arrow(Vector2.zero, -90, 110); break;
                case ShiftMode.Left: Arrow(Vector2.zero, 0, 110); break;
                case ShiftMode.Right: Arrow(Vector2.zero, 180, 110); break;
                case ShiftMode.CenterH: Arrow(new Vector2(-40, 0), 180); Arrow(new Vector2(40, 0), 0); break;
                case ShiftMode.OutwardH: Arrow(new Vector2(-40, 0), 0); Arrow(new Vector2(40, 0), 180); break;
                case ShiftMode.CenterV: Arrow(new Vector2(0, 28), 90, 70); Arrow(new Vector2(0, -28), -90, 70); break;
                case ShiftMode.OutwardV: Arrow(new Vector2(0, 28), -90, 70); Arrow(new Vector2(0, -28), 90, 70); break;
            }
            ruleText.text = "<color=#FFD84D>" + Loc.T("phase_" + spec.Phase) + "</color>\n" + Loc.T("shift_" + spec.Shift);
            ruleIcons.localScale = Vector3.zero;
            ruleIcons.ScaleTo(1f, 0.5f, Ease.OutElastic, null, 0.4f);
        }

        // ------------------------------------------------------------ gameplay events

        private void OnMatched(MatchResult result, TileView a, TileView b)
        {
            bool inCombo = Time.unscaledTime - lastMatchTime <= ComboWindow;
            combo = inCombo ? combo + 1 : 1;
            lastMatchTime = Time.unscaledTime;
            int gained = 100 * combo + (result.Path.Count - 2) * 20;
            score += gained;

            AudioFx.Play(Sfx.Match, 1f + Mathf.Min(combo - 1, 8) * 0.06f);
            Fx.FloatText(a.Rt, "+" + gained, Color.white, 50);

            if (combo >= 2)
            {
                comboText.text = Loc.T("combo", combo);
                comboText.transform.localScale = Vector3.one * 0.5f;
                comboText.transform.ScaleTo(1f, 0.35f, Ease.OutBack);
                comboText.alpha = 1;
                Tween.Run(comboText, "fade", 0.5f, Ease.Linear, p => { if (comboText) comboText.alpha = 1 - p; }, null, 1.6f);
            }
            if (combo > 0 && combo % 5 == 0)
            {
                hints++;
                Fx.FloatText((RectTransform)hintCard.transform, Loc.T("bonus_hint"), UIKit.Gold, 44);
                hintCard.transform.Punch(0.25f);
                AudioFx.Play(Sfx.Star, 1.3f);
            }
            scoreText.transform.Punch(0.12f, 0.25f);
            UpdateHud();
        }

        private void OnCleared()
        {
            if (ending) return;
            ending = true;
            running = false;
            float frac = timeTotal > 0 ? timeLeft / timeTotal : 0;
            int stars = frac >= 0.5f ? 3 : frac >= 0.25f ? 2 : 1;
            score += Mathf.RoundToInt(timeLeft) * 10;
            var data = SaveSystem.Data;
            int rank = data.Record(level, stars, score);
            SaveSystem.Save();

            AudioFx.Play(Sfx.Win);
            Haptics.Heavy();
            Fx.Confetti();
            int best = data.ScoreOf(level);
            Tween.Delay(0.6f, () =>
            {
                var d = Dialog.Create<ResultDialog>();
                d.SetupWin(level, stars, score, best,
                    () => StartLevel(level + 1),
                    () => StartLevel(level),
                    () => App.I.Show(App.I.Levels), rank);
            });
        }

        private void OnTimeUp()
        {
            if (ending) return;
            ending = true;
            running = false;
            board.InputEnabled = false;
            AudioFx.Play(Sfx.Lose);
            Haptics.Heavy();
            Tween.Delay(0.4f, () =>
            {
                var d = Dialog.Create<ResultDialog>();
                d.SetupLose(!revived,
                    () =>
                    {
                        revived = true;
                        ending = false;
                        timeLeft = ReviveSeconds;
                        timeTotal = Mathf.Max(timeTotal, ReviveSeconds);
                        board.InputEnabled = true;
                        running = true;
                        AudioFx.Play(Sfx.Freeze, 1.5f);
                    },
                    () => StartLevel(level),
                    () => App.I.Show(App.I.Levels));
            });
        }

        // ------------------------------------------------------------ power-ups

        private void UseHint()
        {
            if (!running) return;
            if (hints <= 0) { App.I.Toast(Loc.T("no_hints")); AudioFx.Play(Sfx.Error, 1.2f); return; }
            if (board.ShowHint())
            {
                hints--;
                AudioFx.Play(Sfx.Hint);
                UpdateHud();
            }
        }

        private void UseShuffle()
        {
            if (!running || shuffles <= 0) { AudioFx.Play(Sfx.Error, 1.2f); return; }
            shuffles--;
            board.Shuffle();
            UpdateHud();
        }

        private void UseFreeze()
        {
            if (!running || freezes <= 0 || freezeLeft > 0) { AudioFx.Play(Sfx.Error, 1.2f); return; }
            freezes--;
            freezeLeft = FreezeSeconds;
            AudioFx.Play(Sfx.Freeze);
            Haptics.Medium();
            Fx.Burst(timerRoot, UIKit.Sky, 24, 900f, 60f);
            UpdateHud();
        }

        // ------------------------------------------------------------ HUD & timer

        private void UpdateHud()
        {
            levelText.text = Loc.T("level_n", level);
            scoreText.text = score.ToString("N0");
            hintCard.SetCount(hints);
            shuffleCard.SetCount(shuffles);
            freezeCard.SetCount(freezes);
        }

        private void Update()
        {
            if (!running || App.I.HasDialog) return;
            float dt = Time.unscaledDeltaTime;
            if (freezeLeft > 0) freezeLeft -= dt;
            else
            {
                timeLeft -= dt;
                if (timeLeft <= 10f && timeLeft > 0 && Time.unscaledTime >= nextTick)
                {
                    nextTick = Time.unscaledTime + 1f;
                    AudioFx.Play(Sfx.Tick, 1f, 0.7f);
                    timerRoot.Punch(0.06f, 0.3f);
                }
            }
            if (timeLeft <= 0)
            {
                timeLeft = 0;
                OnTimeUp();
            }

            float frac = Mathf.Clamp01(timeLeft / Mathf.Max(1, timeTotal));
            timerMaxWidth = timerRoot.rect.width - 24;
            timerFillRt.sizeDelta = new Vector2(Mathf.Max(46, timerMaxWidth * frac), 46);
            Color c = freezeLeft > 0 ? UIKit.Sky : frac > 0.5f ? UIKit.Mint : frac > 0.25f ? UIKit.Gold : UIKit.Coral;
            timerFill.color = Color.Lerp(timerFill.color, c, dt * 6f);
            timerIcon.sprite = Art.Icon(freezeLeft > 0 ? "freeze" : "clock");
            timerIcon.rectTransform.localEulerAngles = new Vector3(0, 0, freezeLeft > 0 ? Time.unscaledTime * 60 : (frac < 0.25f ? Mathf.Sin(Time.unscaledTime * 20) * 10 : 0));
        }

        // ------------------------------------------------------------ dev helpers (used by the screenshot tour)

        public void DebugPlayOneMatch() => board.DebugMatchAny();
        public void DebugHint() => board.ShowHint();
        public void DebugSelectAny() => board.DebugSelectAny();
        public void DebugWin() { if (board.Model != null) OnCleared(); }
        public void DebugLose() { timeLeft = 0; OnTimeUp(); }
        public void DebugPause() => OpenPause();

        // ------------------------------------------------------------ pause & navigation

        private void OpenPause()
        {
            if (!running && !ending && board.Model == null) return;
            var d = Dialog.Create<PauseDialog>();
            d.OnRestart = () => StartLevel(level);
            d.OnLevels = () => App.I.Show(App.I.Levels);
        }

        public void AutoPause()
        {
            if (running && isActiveAndEnabled && !App.I.HasDialog) OpenPause();
        }

        public override void OnBack() => OpenPause();

        protected override void OnHidden()
        {
            running = false;
            buildToken++;
        }
    }

    /// <summary>Power-up card with icon, label and count badge.</summary>
    public sealed class PowerCard : MonoBehaviour
    {
        private TextMeshProUGUI count;
        private Image badge;
        private PicButton button;

        public static PowerCard Create(RectTransform parent, string icon, string labelKey, Color color, Vector2 pos, System.Action onClick)
        {
            var b = UIKit.Button(parent, "white", null, null, new Vector2(170, 190), onClick);
            var rt = (RectTransform)b.transform;
            rt.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(170, 190));
            var card = b.gameObject.AddComponent<PowerCard>();
            card.button = b;
            var circle = UIKit.Img(b.Visual, Art.Ui("circle"), "Circle", false, color);
            circle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 36), new Vector2(92, 92));
            var ic = UIKit.Img(circle.transform, Art.Icon(icon), "Icon");
            ic.rectTransform.Stretch(14, 14, 12, 16);
            var label = UIKit.LocText(b.Visual, labelKey, 26, UIKit.Ink);
            label.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(136, 62));
            label.lineSpacing = -18f;
            label.fontSizeMin = 17;
            label.fontSizeMax = 26;
            card.badge = UIKit.Img(b.Visual, Art.Ui("circle"), "Badge", false, UIKit.Coral);
            card.badge.rectTransform.Place(new Vector2(1, 1), new Vector2(-14, -10), new Vector2(64, 64));
            card.count = UIKit.Text(card.badge.transform, "0", 40, Color.white, Art.SoftMaterial);
            card.count.rectTransform.Stretch(0, 0, 0, 4);
            return card;
        }

        public void SetCount(int n)
        {
            if (count.text != n.ToString()) badge.transform.Punch(0.3f, 0.3f);
            count.text = n.ToString();
            badge.color = n > 0 ? UIKit.Coral : new Color(0.55f, 0.55f, 0.65f);
            button.Interactable = n > 0;
        }
    }
}
