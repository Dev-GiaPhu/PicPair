using System.Collections;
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
        private TextMeshProUGUI levelText, scoreText, comboText, loadingText, ruleTitleText, ruleText, timerText;
        private RectTransform ruleIcons;
        private Image timerFill, timerIcon;
        private RectTransform timerFillRt, timerRoot;
        private float timerMaxHeight, timerFillWidth = 50f, timerFillBottomInset = 40f, timerFillTopInset;
        private GameUILayoutProfile layoutProfile;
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
            layoutProfile = GameUILayoutProfile.Load();
            // Compact controls on the left and compact run information on the right.
            var top = UIKit.Rect("TopBar", Root).Place(new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(0, 130), new Vector2(0.5f, 1f));
            top.anchorMin = new Vector2(0, 1);
            top.anchorMax = new Vector2(1, 1);
            top.offsetMin = new Vector2(30, -125);
            top.offsetMax = new Vector2(-30, -10);

            var pause = UIKit.IconButton(top, "blue", "pause", 116, OpenPause);
            ((RectTransform)pause.transform).Place(new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(116, 122), new Vector2(0, 0.5f));

            var infoPill = UIKit.Img(top, Art.Ui("pill_dark"), "RunInfo", true).rectTransform;
            infoPill.Place(new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(230, 120), new Vector2(1, 0.5f));
            levelText = UIKit.Text(infoPill, "", 32, Color.white, Art.SoftMaterial, TextAlignmentOptions.Center);
            levelText.rectTransform.anchorMin = new Vector2(0, 1);
            levelText.rectTransform.anchorMax = new Vector2(1, 1);
            levelText.rectTransform.pivot = new Vector2(0.5f, 1);
            levelText.rectTransform.anchoredPosition = new Vector2(0, -15);
            levelText.rectTransform.sizeDelta = new Vector2(-30, 38);
            levelText.textWrappingMode = TextWrappingModes.NoWrap;
            levelText.enableAutoSizing = true;
            levelText.fontSizeMin = 23;
            levelText.fontSizeMax = 32;

            // The vertical timer owns the right gutter, under the compact level/score strip.
            timerRoot = UIKit.Rect("Timer", Root);
            timerRoot.Place(new Vector2(1, 0.5f), new Vector2(-50, -100), new Vector2(80, 690), new Vector2(1, 0.5f));
            var tbg = UIKit.Img(timerRoot, Art.Ui("bar_bg"), "BG", true);
            tbg.rectTransform.anchorMin = new Vector2(0.5f, 0);
            tbg.rectTransform.anchorMax = new Vector2(0.5f, 1);
            tbg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tbg.rectTransform.anchoredPosition = Vector2.zero;
            tbg.rectTransform.sizeDelta = new Vector2(80, 0);
            timerFill = UIKit.Img(timerRoot, Art.Ui("bar_fill"), "Fill", true, UIKit.Mint);
            timerFillRt = timerFill.rectTransform;
            timerFillRt.anchorMin = new Vector2(0.5f, 0);
            timerFillRt.anchorMax = new Vector2(0.5f, 1);
            timerFillRt.pivot = new Vector2(0.5f, 0.5f);
            timerFillRt.anchoredPosition = new Vector2(0, 20);
            timerFillRt.sizeDelta = new Vector2(50, -40);
            var timerReadout = UIKit.Img(timerRoot, Art.Ui("pill_dark"), "TimerReadout", true);
            timerReadout.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 50), new Vector2(90, 95), new Vector2(0.5f, 0.5f));
            timerIcon = UIKit.Img(timerReadout.transform, Art.Icon("clock"), "Clock");
            timerIcon.rectTransform.Stretch(20, 20, 9.45f, 9.45f);
            timerText = UIKit.Text(timerReadout.transform, "5:00", 28, Color.white, Art.SoftMaterial, TextAlignmentOptions.Center);
            timerText.rectTransform.Stretch(10, 10, 22.5f, 22.5f);
            timerText.textWrappingMode = TextWrappingModes.NoWrap;

            // The right-side HUD is stacked vertically: level above, score below.
            var star = UIKit.Img(infoPill, Art.Ui("star_full"), "Star");
            star.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(-70, 20), new Vector2(38, 38));
            scoreText = UIKit.Text(infoPill, "0", 32, Color.white, Art.SoftMaterial, TextAlignmentOptions.Center);
            scoreText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(30, 20), new Vector2(130, 40));
            scoreText.enableAutoSizing = true;
            scoreText.fontSizeMin = 20;
            scoreText.fontSizeMax = 32;
            comboText = UIKit.Text(Root, "", 54, UIKit.Gold, Art.TitleMaterial);
            comboText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(500, 64));
            comboText.textWrappingMode = TextWrappingModes.NoWrap;

            // Left: stage rule and all three support actions, grouped together for thumb reach.
            var rule = UIKit.Panel(Root, "panel_blue", "Rule").rectTransform;
            rule.Place(new Vector2(0, 0.5f), new Vector2(30, 218), new Vector2(200, 240), new Vector2(0, 0.5f));
            ruleIcons = UIKit.Rect("Icons", rule).Place(new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(130, 72));
            ruleTitleText = UIKit.Text(rule, "", 24, UIKit.Gold, Art.SoftMaterial);
            ruleTitleText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(176, 32));
            ruleTitleText.textWrappingMode = TextWrappingModes.NoWrap;
            ruleTitleText.enableAutoSizing = true;
            ruleTitleText.fontSizeMin = 18;
            ruleTitleText.fontSizeMax = 24;
            ruleText = UIKit.Text(rule, "", 23, Color.white, Art.SoftMaterial);
            // Keep the rule caption well inside the card's lower bevel. The extra
            // bottom inset is especially important on compact mobile viewports.
            ruleText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(176, 46));
            ruleText.enableAutoSizing = true;
            ruleText.fontSizeMin = 16;
            ruleText.fontSizeMax = 22;

            var powers = UIKit.Rect("Powers", Root).Place(new Vector2(0, 0.5f), new Vector2(50, -190), new Vector2(150, 240), new Vector2(0, 0.5f));
            hintCard = PowerCard.Create(powers, "hint", "hint", new Color32(255, 216, 77, 255), new Vector2(0, 195), UseHint);
            shuffleCard = PowerCard.Create(powers, "shuffle", "shuffle", new Color32(180, 140, 255, 255), new Vector2(0, 0), UseShuffle);
            freezeCard = PowerCard.Create(powers, "freeze", "freeze", new Color32(91, 192, 248, 255), new Vector2(0, -195), UseFreeze);

            // Board
            boardArea = UIKit.Rect("BoardArea", Root);
            // Match the user's edited PicPair prefab: board area is inset equally
            // from the left/right and slightly from the top/bottom. BoardView then
            // fits the 9x16 grid into this exact rectangle at every resolution.
            boardArea.anchorMin = Vector2.zero;
            boardArea.anchorMax = Vector2.one;
            boardArea.offsetMin = new Vector2(260, 50);
            boardArea.offsetMax = new Vector2(-260, -50);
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

            // Saved GameUILayout is the source for live positions, anchors and sizes.
            if (layoutProfile != null) layoutProfile.Apply((RectTransform)Root);
            Canvas.ForceUpdateCanvases();
            ConfigureTimerFill();
        }

        private void ConfigureTimerFill()
        {
            if (timerFillRt == null || timerRoot == null) return;
            timerFillBottomInset = Mathf.Max(0, timerFillRt.offsetMin.y);
            timerFillTopInset = Mathf.Max(0, -timerFillRt.offsetMax.y);
            timerFillWidth = Mathf.Max(1, timerFillRt.rect.width);
            timerFillRt.anchorMin = new Vector2(0.5f, 0);
            timerFillRt.anchorMax = new Vector2(0.5f, 0);
            timerFillRt.pivot = new Vector2(0.5f, 0);
            timerFillRt.anchoredPosition = new Vector2(0, timerFillBottomInset);
            timerMaxHeight = Mathf.Max(1, timerRoot.rect.height - timerFillBottomInset - timerFillTopInset);
            timerFillRt.sizeDelta = new Vector2(timerFillWidth, timerMaxHeight);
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
            if (saved == null) return;

            level = Mathf.Clamp(saved.level, 1, 100000);
            string savedSet = saved.photoSet ?? "";
            bool knownSet = savedSet == "" || savedSet == Pictures.PokemonSetId || savedSet == Pictures.StorybookSetId ||
                savedSet == Pictures.FoodPixelSetId || Pictures.HasInstalledPack(savedSet) || App.I.Photos.Find(savedSet) != null;
            if (!knownSet) savedSet = "";
            SaveSystem.Data.photoSet = savedSet;

            spec = LevelSpec.For(level, Pictures.Available);
            if (!saved.IsRestorable(spec))
            {
                Debug.LogWarning("[PicPair] The saved pair run is invalid; starting a fresh board for the same level.");
                SaveSystem.ClearPairRun();
                App.I.Toast(Loc.T("continue_recovered"));
                StartCoroutine(BuildLevel(++buildToken, null));
                return;
            }
            SaveSystem.Save();
            StartCoroutine(BuildLevel(++buildToken, saved));
        }

        private IEnumerator BuildLevel(int token, PairRunSave resume)
        {
            running = false;
            ending = false;
            revived = false;
            board.Clear();
            board.InputEnabled = false;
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
                if (task.IsFaulted || task.IsCanceled)
                {
                    HandleLevelBuildFailure(token, resume, task.Exception ?? new System.Exception("Level generation was cancelled."));
                    yield break;
                }
                levelBoard = task.Result;
            }
            if (token != buildToken) yield break;
            try
            {
                // Pick this level's pictures: photos of the chosen set first, then animals.
                var (typeSprites, typePhoto) = Pictures.Pick(spec.Types, spec.Seed);
                if (typeSprites == null || typePhoto == null || typeSprites.Length == 0 || typePhoto.Length != typeSprites.Length)
                    throw new System.InvalidOperationException("No usable pictures are available for this level.");

                Canvas.ForceUpdateCanvases();
                board.Build(levelBoard, typeSprites, typePhoto, spec.Seed);
                if (levelBoard.Remaining <= 0) throw new System.InvalidOperationException("The restored board is empty.");
                board.InputEnabled = true;
                loadingText.transform.parent.gameObject.SetActive(false);
                timeTotal = resume != null ? Mathf.Max(1f, resume.timeTotal) : 300f;
                timeLeft = resume != null ? Mathf.Clamp(resume.timeLeft, 0f, timeTotal) : timeTotal;
                freezeLeft = resume != null ? Mathf.Max(0f, resume.freezeLeft) : 0f;
                if (resume != null)
                {
                    score = resume.score;
                    mismatches = resume.mismatches;
                    hints = Mathf.Clamp(resume.hints, 0, StartHints);
                    shuffles = Mathf.Clamp(resume.shuffles, 0, StartShuffles);
                    freezes = Mathf.Clamp(resume.freezes, 0, StartFreezes);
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
            catch (System.Exception e)
            {
                HandleLevelBuildFailure(token, resume, e);
            }
        }

        private void HandleLevelBuildFailure(int token, PairRunSave resume, System.Exception error)
        {
            if (token != buildToken) return;
            if (error != null) Debug.LogWarning("[PicPair] Could not build pair level: " + error);
            running = false;
            ending = false;
            board.Clear();
            board.InputEnabled = false;
            loadingText.transform.parent.gameObject.SetActive(false);
            if (resume != null)
            {
                SaveSystem.ClearPairRun();
                App.I.Toast(Loc.T("continue_recovered"));
                StartCoroutine(BuildLevel(++buildToken, null));
                return;
            }
            SaveSystem.ClearPairRun();
            App.I.Toast(Loc.T("pair_build_error"));
            App.I.ShowLevels(GameMode.Pair);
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
                    s.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
                    if (layoutProfile != null) layoutProfile.ApplyOne((RectTransform)Root, s.rectTransform);
                    break;
                case ShiftMode.Down: Arrow(Vector2.zero, 90, 96); break;
                case ShiftMode.Up: Arrow(Vector2.zero, -90, 96); break;
                case ShiftMode.Left: Arrow(Vector2.zero, 0, 96); break;
                case ShiftMode.Right: Arrow(Vector2.zero, 180, 96); break;
                case ShiftMode.CenterH: Arrow(new Vector2(-34, 0), 180, 78); Arrow(new Vector2(34, 0), 0, 78); break;
                case ShiftMode.OutwardH: Arrow(new Vector2(-34, 0), 0, 78); Arrow(new Vector2(34, 0), 180, 78); break;
                case ShiftMode.CenterV: Arrow(new Vector2(0, 24), 90, 68); Arrow(new Vector2(0, -24), -90, 68); break;
                case ShiftMode.OutwardV: Arrow(new Vector2(0, 24), -90, 68); Arrow(new Vector2(0, -24), 90, 68); break;
            }
            // Phases 1-3 are named after their shift rule, so only the rule is shown there (no repeated words).
            bool showPhase = spec.Phase == 0 || spec.Phase >= 4;
            ruleTitleText.gameObject.SetActive(showPhase);
            ruleTitleText.text = showPhase ? Loc.T("phase_" + spec.Phase) : "";
            ruleText.text = Loc.T("shift_" + spec.Shift);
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
            timerText.text = FormatTime(timeLeft);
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
            timerText.text = FormatTime(timeLeft);
            // BG inset is -6 at each end; keep a small visual margin instead of
            // leaving the old 120px gap above a full timer at the start of a run.
            timerMaxHeight = Mathf.Max(1, timerRoot.rect.height - timerFillBottomInset - timerFillTopInset);
            timerFillRt.sizeDelta = new Vector2(timerFillWidth, timerMaxHeight * frac);
            Color c = freezeLeft > 0 ? UIKit.Sky : frac > 0.5f ? UIKit.Mint : frac > 0.25f ? UIKit.Gold : UIKit.Coral;
            timerFill.color = Color.Lerp(timerFill.color, c, dt * 6f);
            timerIcon.sprite = Art.Icon(freezeLeft > 0 ? "freeze" : "clock");
            timerIcon.rectTransform.localEulerAngles = new Vector3(0, 0, freezeLeft > 0 ? Time.unscaledTime * 60 : (frac < 0.25f ? Mathf.Sin(Time.unscaledTime * 20) * 10 : 0));
        }

        private static string FormatTime(float seconds)
        {
            int remaining = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (remaining / 60) + ":" + (remaining % 60).ToString("00");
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
