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
        private const int StartHints = 2, StartShuffles = 2, StartFreezes = 1;
        private const float ComboWindow = 4f, FreezeSeconds = 10f, ReviveSeconds = 30f;

        private BoardView board;
        private RectTransform boardArea;
        private TextMeshProUGUI levelText, scoreText, comboText, loadingText, ruleText;
        private RectTransform ruleIcons;
        private Image timerFill, timerIcon;
        private RectTransform timerFillRt, timerRoot;
        private float timerMaxHeight;
        private PowerCard hintCard, shuffleCard, freezeCard;

        private LevelSpec spec;
        private int level, score, combo, hints, shuffles, freezes, mismatches;
        private float timeLeft, timeTotal, lastMatchTime = -99f, freezeLeft, nextTick;
        private bool running, revived, ending;
        private int buildToken;
        private float nextCheckpointAt;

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

            // Vertical timer beside the board. Keep it in the open gutter before the power-ups.
            timerRoot = UIKit.Rect("Timer", Root);
            // The x offset is the right edge of the bar; -205 centres it in the gutter at 16:9
            // and keeps the full 72 px bar between the board and the power-up cards.
            timerRoot.Place(new Vector2(1, 0.5f), new Vector2(-205, -60), new Vector2(72, 620), new Vector2(1, 0.5f));
            var tbg = UIKit.Img(timerRoot, Art.Ui("bar_bg"), "BG", true);
            tbg.rectTransform.Stretch(0, 0, -6, -6);
            timerFill = UIKit.Img(timerRoot, Art.Ui("bar_fill"), "Fill", true, UIKit.Mint);
            timerFillRt = timerFill.rectTransform;
            timerFillRt.anchorMin = new Vector2(0.5f, 0);
            timerFillRt.anchorMax = new Vector2(0.5f, 0);
            timerFillRt.pivot = new Vector2(0.5f, 0);
            timerFillRt.anchoredPosition = new Vector2(0, 12);
            timerMaxHeight = 500;
            timerFillRt.sizeDelta = new Vector2(42, timerMaxHeight);
            var clockBg = UIKit.Img(timerRoot, Art.Ui("circle"), "ClockBg", false, Art.Theme.Hud);
            clockBg.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(78, 78));
            timerIcon = UIKit.Img(clockBg.transform, Art.Icon("clock"), "Clock");
            timerIcon.rectTransform.Stretch(16, 16, 14, 18);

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
            boardArea.offsetMin = new Vector2(235, 12);
            boardArea.offsetMax = new Vector2(-215, -130);
            board = BoardView.Create(boardArea);
            board.Matched += OnMatched;
            board.Mismatched += () =>
            {
                combo = 0;
                mismatches++;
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
            SaveSystem.Data.activePairRun = null;
            SaveSystem.Save();
            level = Mathf.Max(1, lv);
            StartCoroutine(BuildLevel(++buildToken, null));
        }

        public void ResumeSavedRun()
        {
            var saved = SaveSystem.Data.activePairRun;
            if (saved == null || saved.rows <= 0 || saved.cols <= 0 || saved.tiles == null || saved.frozen == null ||
                saved.tiles.Length != saved.rows * saved.cols || saved.frozen.Length != saved.tiles.Length)
            {
                SaveSystem.ClearPairRun();
                return;
            }
            SaveSystem.Data.photoSet = saved.photoSet ?? "";
            SaveSystem.Save();
            level = Mathf.Max(1, saved.level);
            StartCoroutine(BuildLevel(++buildToken, saved));
        }

        private IEnumerator BuildLevel(int token, PairRunSave resume)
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

            spec = LevelSpec.For(level, Pictures.Available);
            Board levelBoard;
            if (resume != null)
            {
                spec.Seed = resume.seed;
                spec.Shift = (ShiftMode)resume.shift;
                var layout = new int[resume.rows, resume.cols];
                var frozen = new bool[resume.rows, resume.cols];
                for (int i = 0; i < resume.tiles.Length; i++)
                {
                    layout[i / resume.cols, i % resume.cols] = resume.tiles[i];
                    frozen[i / resume.cols, i % resume.cols] = resume.frozen[i];
                }
                levelBoard = new Board(resume.rows, resume.cols) { Shift = spec.Shift };
                levelBoard.SetLayout(layout, frozen);
            }
            else
            {
                // A new layout and new pictures every time, even when replaying the same level.
                spec.Seed = Pictures.NewSeed(level);
                var task = Task.Run(() => LevelGenerator.Generate(spec));
                while (!task.IsCompleted) yield return null;
                if (token != buildToken) yield break;
                if (task.IsFaulted)
                {
                    Debug.LogException(task.Exception);
                    App.I.Toast("Error");
                    yield break;
                }
                levelBoard = task.Result;
            }
            if (token != buildToken) yield break;
            loadingText.transform.parent.gameObject.SetActive(false);

            // Pick this level's pictures: photos of the chosen set first, then animals.
            var (typeSprites, typePhoto) = Pictures.Pick(spec.Types, spec.Seed);

            Canvas.ForceUpdateCanvases();
            board.Build(levelBoard, typeSprites, typePhoto, spec.Seed);
            board.InputEnabled = true;
            timeTotal = resume != null ? Mathf.Max(1f, resume.timeTotal) : 300f;
            timeLeft = resume != null ? Mathf.Clamp(resume.timeLeft, 0f, timeTotal) : timeTotal;
            freezeLeft = resume != null ? Mathf.Max(0f, resume.freezeLeft) : 0f;
            if (resume != null)
            {
                score = resume.score;
                mismatches = resume.mismatches;
                hints = resume.hints;
                shuffles = resume.shuffles;
                freezes = resume.freezes;
                revived = resume.revived;
            }
            UpdateRulePanel();
            UpdateHud();
            if (resume == null)
            {
                Banner();
                AudioFx.Play(Sfx.Whoosh);
                if (!ShowPhaseIntro()) running = true;
            }
            else running = timeLeft > 0f && levelBoard.Remaining > 0;
            SaveCheckpoint();
        }

        public void SaveCheckpoint()
        {
            if (board == null || board.Model == null || ending || board.Model.Remaining <= 0 || timeLeft <= 0f) return;
            var model = board.Model;
            var saved = new PairRunSave
            {
                level = level, score = score, mismatches = mismatches, hints = hints, shuffles = shuffles, freezes = freezes,
                seed = spec != null ? spec.Seed : 0, rows = model.Rows, cols = model.Cols, shift = (int)model.Shift,
                timeLeft = timeLeft, timeTotal = timeTotal, freezeLeft = freezeLeft, photoSet = SaveSystem.Data.photoSet,
                tiles = new int[model.Rows * model.Cols], frozen = new bool[model.Rows * model.Cols], revived = revived
            };
            for (int r = 1; r <= model.Rows; r++)
                for (int c = 1; c <= model.Cols; c++)
                {
                    int i = (r - 1) * model.Cols + c - 1;
                    var cell = new Cell(r, c);
                    saved.tiles[i] = model.Get(cell);
                    saved.frozen[i] = model.IsFrozen(cell);
                }
            SaveSystem.Data.activePairRun = saved;
            SaveSystem.Save();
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
            else if (spec.Ice > 0 && !seen.Contains(102))
            {
                tipId = 102;
                titleKey = "ice_title";
                descKey = "ice_tip";
                tileSprite = "demo_pair_lock";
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
            // Phases 1-3 are named after their shift rule, so only the rule is shown there (no repeated words).
            bool showPhase = spec.Phase == 0 || spec.Phase >= 4;
            ruleText.text = (showPhase ? "<color=#FFD84D>" + Loc.T("phase_" + spec.Phase) + "</color>\n" : "") + Loc.T("shift_" + spec.Shift);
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
            SaveCheckpoint();

        AudioFx.PlayForSelectedPack(Sfx.Match, 1f + Mathf.Min(combo - 1, 8) * 0.06f);
            Fx.FloatText(a.Rt, "+" + gained, Color.white, 50);

            if (combo >= 2)
            {
                comboText.text = Loc.T("combo", combo);
                comboText.transform.localScale = Vector3.one * 0.5f;
                comboText.transform.ScaleTo(1f, 0.35f, Ease.OutBack);
                comboText.alpha = 1;
                Tween.Run(comboText, "fade", 0.5f, Ease.Linear, p => { if (comboText) comboText.alpha = 1 - p; }, null, 1.6f);
            }
            scoreText.transform.Punch(0.12f, 0.25f);
            UpdateHud();
        }

        /// <summary>True when every tile is gone (stones don't count). The one test every end path uses.</summary>
        private bool BoardCleared => board.Model != null && board.Model.Remaining == 0;

        private void OnCleared() => CheckEnd();

        /// <summary>
        /// The single place that decides how a round ends. An empty board always wins,
        /// even when the clock reached 0 on the same frame or the player is on revive time.
        /// </summary>
        private void CheckEnd()
        {
            if (ending || board.Model == null) return;
            if (BoardCleared) Win();
            else if (timeLeft <= 0) Lose();
        }

        private void Win()
        {
            if (ending) return;
            ending = true;
            running = false;
            // Stars reward clean play, not speed (the timer already decides win or lose):
            // 3 = no power-ups and at most 2 wrong picks, 2 = at most one power-up and 5 wrong picks.
            int helps = (StartHints - hints) + (StartShuffles - shuffles) + (StartFreezes - freezes);
            int stars = helps == 0 && mismatches <= 2 ? 3 : helps <= 1 && mismatches <= 5 ? 2 : 1;
            score += Mathf.RoundToInt(timeLeft) * 10;
            var data = SaveSystem.Data;
            data.activePairRun = null;
            int rank = data.Record(GameMode.Pair, level, stars, score);
            SaveSystem.Save();

            AudioFx.Play(Sfx.Win);
            Haptics.Heavy();
            Fx.Confetti();
            int best = data.pair.ScoreOf(level);
            Tween.Delay(0.6f, () =>
            {
                var d = Dialog.Create<ResultDialog>();
                d.SetupWin(level, stars, score, best,
                    () => StartLevel(level + 1),
                    () => StartLevel(level),
                    () => App.I.ShowLevels(GameMode.Pair), rank);
            });
        }

        private void Lose()
        {
            if (ending) return;
            ending = true;
            running = false;
            SaveSystem.ClearPairRun();
            board.InputEnabled = false;
            AudioFx.Play(Sfx.Lose);
            Haptics.Heavy();
            Tween.Delay(0.4f, () =>
            {
                // Safety net: never show "time's up" over an empty board.
                if (BoardCleared) { ending = false; Win(); return; }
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
                        // Board may already be empty (cleared on the last frame): finish as a win now.
                        CheckEnd();
                    },
                    () => StartLevel(level),
                    () => App.I.ShowLevels(GameMode.Pair));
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
                SaveCheckpoint();
            }
        }

        private void UseShuffle()
        {
            if (!running || shuffles <= 0) { AudioFx.Play(Sfx.Error, 1.2f); return; }
            shuffles--;
            board.Shuffle();
            UpdateHud();
            SaveCheckpoint();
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
            SaveCheckpoint();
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
            if (Time.unscaledTime >= nextCheckpointAt)
            {
                nextCheckpointAt = Time.unscaledTime + 2f;
                SaveCheckpoint();
            }
            // Last pair is gone: stop the clock so it can't run out while the
            // clear animation plays, and let the win go through.
            if (BoardCleared) { CheckEnd(); return; }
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
                CheckEnd();
            }

            float frac = Mathf.Clamp01(timeLeft / Mathf.Max(1, timeTotal));
            timerMaxHeight = Mathf.Max(1, timerRoot.rect.height - 120);
            timerFillRt.sizeDelta = new Vector2(42, timerMaxHeight * frac);
            Color c = freezeLeft > 0 ? UIKit.Sky : frac > 0.5f ? UIKit.Mint : frac > 0.25f ? UIKit.Gold : UIKit.Coral;
            timerFill.color = Color.Lerp(timerFill.color, c, dt * 6f);
            timerIcon.sprite = Art.Icon(freezeLeft > 0 ? "freeze" : "clock");
            timerIcon.rectTransform.localEulerAngles = new Vector3(0, 0, freezeLeft > 0 ? Time.unscaledTime * 60 : (frac < 0.25f ? Mathf.Sin(Time.unscaledTime * 20) * 10 : 0));
        }

        // ------------------------------------------------------------ dev helpers (used by the screenshot tour)

        public void DebugPlayOneMatch() => board.DebugMatchAny();
        public void DebugHint() => board.ShowHint();
        public void DebugSelectAny() => board.DebugSelectAny();
        public void DebugWin() { if (board.Model != null) Win(); }
        public void DebugLose() { timeLeft = 0; Lose(); }
        public void DebugPause() => OpenPause();

        // ------------------------------------------------------------ pause & navigation

        private void OpenPause()
        {
            if (!running && !ending && board.Model == null) return;
            SaveCheckpoint();
            var d = Dialog.Create<PauseDialog>();
            d.OnRestart = () => StartLevel(level);
            d.OnLevels = () => App.I.ShowLevels(GameMode.Pair);
        }

        public void AutoPause()
        {
            if (running && isActiveAndEnabled && !App.I.HasDialog) OpenPause();
        }

        public override void OnBack() => OpenPause();

        protected override void OnHidden()
        {
            SaveCheckpoint();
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
