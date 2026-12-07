using System.Collections.Generic;
using PicPair.Core;
using PicPair.Services;
using PicPair.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>
    /// "Ghép 3": swap neighbouring pieces to line up three or more of the same picture, within a move limit.
    /// Endless levels with three kinds of goal (score, collect pictures, break ice).
    /// </summary>
    public sealed class Match3Screen : ScreenBase
    {
        private const int StartHints = 2, StartShuffles = 1, StartExtra = 1, ExtraMoves = 3, ReviveMoves = 5, BonusPerMove = 150;

        private Match3View board;
        private RectTransform boardArea, goalList, scoreBarRt;
        private TextMeshProUGUI levelText, movesText, scoreText, comboText, goalTitle;
        private Image scoreFill;
        private readonly List<RectTransform> starMarks = new List<RectTransform>();
        private PowerCard hintCard, shuffleCard, extraCard;
        private readonly List<(int type, TextMeshProUGUI text, Image check)> goalRows = new List<(int, TextMeshProUGUI, Image)>();

        private M3Spec spec;
        private int level, score, moves, hints, shuffles, extras;
        private bool running, revived, ending;
        private Sprite[] pictures;

        protected override void Build()
        {
            var top = UIKit.Rect("TopBar", Root);
            top.anchorMin = new Vector2(0, 1);
            top.anchorMax = new Vector2(1, 1);
            top.offsetMin = new Vector2(30, -150);
            top.offsetMax = new Vector2(-30, -20);

            var pause = UIKit.IconButton(top, "blue", "pause", 116, OpenPause);
            ((RectTransform)pause.transform).Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(116, 122), new Vector2(0, 0.5f));

            var lvPill = UIKit.Img(top, Art.Ui("pill_dark"), "LevelPill", true).rectTransform;
            lvPill.Place(new Vector2(0, 0.5f), new Vector2(140, 0), new Vector2(300, 100), new Vector2(0, 0.5f));
            levelText = UIKit.Text(lvPill, "", 46, Color.white, Art.SoftMaterial);
            levelText.rectTransform.Stretch(10, 10, 0, 6);
            levelText.textWrappingMode = TextWrappingModes.NoWrap;

            // Moves left: the main resource in this mode, so it sits in the middle and is big.
            var movesPill = UIKit.Img(top, Art.Ui("pill_dark"), "Moves", true).rectTransform;
            movesPill.Place(new Vector2(0.5f, 0.5f), new Vector2(-20, 0), new Vector2(310, 120));
            var ml = UIKit.LocText(movesPill, "moves", 32, new Color(1, 1, 1, 0.8f), Art.SoftMaterial, TextAlignmentOptions.Left);
            ml.rectTransform.Stretch(30, 150, 0, 6);
            movesText = UIKit.Text(movesPill, "0", 72, UIKit.Gold, Art.TitleMaterial, TextAlignmentOptions.Right);
            movesText.rectTransform.Stretch(140, 30, 0, 8);
            movesText.textWrappingMode = TextWrappingModes.NoWrap;

            // Score with a star bar
            var scorePill = UIKit.Img(top, Art.Ui("pill_dark"), "ScorePill", true).rectTransform;
            scorePill.Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(520, 110), new Vector2(1, 0.5f));
            scoreText = UIKit.Text(scorePill, "0", 46, Color.white, Art.SoftMaterial, TextAlignmentOptions.Right);
            scoreText.rectTransform.Place(new Vector2(1, 1), new Vector2(-30, -6), new Vector2(260, 56), new Vector2(1, 1));
            var bar = UIKit.Img(scorePill, Art.Ui("bar_bg"), "Bar", true).rectTransform;
            bar.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(440, 36), new Vector2(0.5f, 0));
            scoreBarRt = bar;
            scoreFill = UIKit.Img(bar, Art.Ui("bar_fill"), "Fill", true, UIKit.Gold);
            var fr = scoreFill.rectTransform;
            fr.anchorMin = new Vector2(0, 0.5f);
            fr.anchorMax = new Vector2(0, 0.5f);
            fr.pivot = new Vector2(0, 0.5f);
            fr.anchoredPosition = new Vector2(6, 0);
            fr.sizeDelta = new Vector2(30, 26);
            var sl = UIKit.LocText(scorePill, "score", 30, new Color(1, 1, 1, 0.8f), Art.SoftMaterial, TextAlignmentOptions.Left);
            sl.rectTransform.Place(new Vector2(0, 1), new Vector2(40, -8), new Vector2(200, 50), new Vector2(0, 1));
            for (int i = 0; i < 3; i++)
            {
                var s = UIKit.Img(bar, Art.Ui("star_empty"), "Mark" + i);
                s.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(48, 48));
                starMarks.Add(s.rectTransform);
            }

            comboText = UIKit.Text(Root, "", 64, UIKit.Gold, Art.TitleMaterial);
            comboText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(700, 100));
            comboText.textWrappingMode = TextWrappingModes.NoWrap;
            comboText.alpha = 0;

            // Goal panel (left)
            var goal = UIKit.Panel(Root, "panel_blue", "Goal").rectTransform;
            goal.Place(new Vector2(0, 0.5f), new Vector2(30, -70), new Vector2(300, 560), new Vector2(0, 0.5f));
            goalTitle = UIKit.LocText(goal, "goal", 40, UIKit.Gold, Art.SoftMaterial);
            goalTitle.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(260, 60), new Vector2(0.5f, 1));
            goalList = UIKit.Rect("List", goal);
            goalList.anchorMin = Vector2.zero;
            goalList.anchorMax = Vector2.one;
            goalList.offsetMin = new Vector2(20, 50);
            goalList.offsetMax = new Vector2(-20, -100);

            // Boosters (right)
            var powers = UIKit.Rect("Powers", Root).Place(new Vector2(1, 0.5f), new Vector2(-30, -70), new Vector2(180, 640), new Vector2(1, 0.5f));
            hintCard = PowerCard.Create(powers, "hint", "hint", new Color32(255, 216, 77, 255), new Vector2(0, 210), UseHint);
            shuffleCard = PowerCard.Create(powers, "shuffle", "shuffle", new Color32(180, 140, 255, 255), new Vector2(0, 0), UseShuffle);
            extraCard = PowerCard.Create(powers, "plus", "extra_moves", new Color32(126, 217, 87, 255), new Vector2(0, -210), UseExtra);

            boardArea = UIKit.Rect("BoardArea", Root);
            boardArea.anchorMin = Vector2.zero;
            boardArea.anchorMax = Vector2.one;
            boardArea.offsetMin = new Vector2(350, 20);
            boardArea.offsetMax = new Vector2(-230, -170);
            board = Match3View.Create(boardArea);
            board.WavePlayed += OnWave;
            board.MoveFinished += OnMoveFinished;
        }

        // ------------------------------------------------------------ level flow

        public void StartLevel(int lv)
        {
            level = Mathf.Max(1, lv);
            running = false;
            ending = false;
            revived = false;
            score = 0;
            hints = StartHints;
            shuffles = StartShuffles;
            extras = StartExtra;

            spec = M3Spec.For(level, Pictures.Available);
            // A new layout and new pictures every time, even when replaying the same level.
            spec.Seed = Pictures.NewSeed(level);
            var model = new M3Board(spec.Rows, spec.Cols, spec.Types, spec.Seed);
            model.Fill();
            if (spec.Goal == M3Goal.Ice) model.AddIce(spec.IceCount, spec.IceDouble);
            if (spec.Goal == M3Goal.Lock) model.AddLocks(spec.LockCount, spec.LockDouble);
            moves = spec.Moves;
            bool[] photo;
            (pictures, photo) = Pictures.Pick(spec.Types, spec.Seed);

            Canvas.ForceUpdateCanvases();
            board.Build(model, pictures, photo);
            board.InputEnabled = true;
            BuildGoal();
            PlaceStarMarks();
            UpdateHud();
            Banner();
            AudioFx.Play(Sfx.Whoosh);
            if (!ShowTip()) running = true;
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

        private bool ShowTip()
        {
            var seen = SaveSystem.Data.seenTips;
            int id = -1;
            string title = null, desc = null, tile = "tile_base";
            if (!seen.Contains(200)) { id = 200; title = "m3_title"; desc = "m3_tip"; }
            else if (spec.Goal == M3Goal.Collect && !seen.Contains(201)) { id = 201; title = "goal_collect"; desc = "m3_collect_tip"; }
            else if (spec.Goal == M3Goal.Ice && !seen.Contains(204)) { id = 204; title = "goal_ice"; desc = "m3_block_tip"; tile = "demo_m3_ice"; }
            else if (spec.Goal == M3Goal.Lock && !seen.Contains(205)) { id = 205; title = "goal_lock"; desc = "m3_lock_tip"; tile = "demo_m3_lock"; }
            else if (level >= 4 && !seen.Contains(206)) { id = 206; title = "m3_specials"; desc = "m3_specials_tip"; tile = "demo_specials"; }
            if (id < 0) return false;
            seen.Add(id);
            SaveSystem.Save();
            Tween.Delay(0.9f, () =>
            {
                var d = Dialog.Create<PhaseDialog>();
                d.Setup(title, desc, tile, id == 200 ? "shuffle" : null, 0);
                d.Closed += () => running = true;
            });
            return true;
        }

        // ------------------------------------------------------------ goal panel

        private void BuildGoal()
        {
            for (int i = goalList.childCount - 1; i >= 0; i--) Destroy(goalList.GetChild(i).gameObject);
            goalRows.Clear();
            int rows = spec.Goal == M3Goal.Collect ? spec.CollectTypes.Length : 1;
            float h = Mathf.Min(140, goalList.rect.height / Mathf.Max(1, rows));
            for (int i = 0; i < rows; i++)
            {
                var row = UIKit.Rect("Row", goalList).Place(new Vector2(0.5f, 1), new Vector2(0, -h * (i + 0.5f)), new Vector2(260, h - 10));
                Image pic;
                int type = -1;
                if (spec.Goal == M3Goal.Collect)
                {
                    type = spec.CollectTypes[i];
                    var tile = UIKit.Img(row, Art.Tile("tile_base"), "Tile");
                    tile.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(100, 114));
                    pic = UIKit.Img(tile.transform, pictures[type], "Pic");
                    pic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 9), new Vector2(80, 80));
                }
                else
                {
                    string icon = spec.Goal == M3Goal.Ice ? "tile_iceblock" : spec.Goal == M3Goal.Lock ? "tile_base" : null;
                    pic = UIKit.Img(row, icon != null ? Art.Tile(icon) : Art.Ui("star_full"), "Icon");
                    pic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(100, 114));
                    if (spec.Goal == M3Goal.Lock)
                    {
                        // a locked picture tile: the first picture of the level under a padlock
                        var face = UIKit.Img(pic.transform, pictures[0], "Pic");
                        face.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 9), new Vector2(80, 80));
                        var lk = UIKit.Img(pic.transform, Art.Tile("tile_lock"), "Lock");
                        lk.rectTransform.Stretch();
                    }
                }
                var text = UIKit.Text(row, "", spec.Goal == M3Goal.Score ? 36 : 52, Color.white, Art.TitleMaterial, TextAlignmentOptions.Right);
                text.rectTransform.Stretch(110, 6, 0, 4);
                text.textWrappingMode = TextWrappingModes.NoWrap;
                var check = UIKit.Img(row, Art.Icon("check"), "Check", false, UIKit.Mint);
                check.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(100, -30), new Vector2(56, 56));
                check.gameObject.SetActive(false);
                goalRows.Add((type, text, check));
            }
            goalTitle.text = Loc.T(spec.Goal == M3Goal.Score ? "goal_score" : spec.Goal == M3Goal.Ice ? "goal_ice" : spec.Goal == M3Goal.Lock ? "goal_lock" : "goal_collect");
        }

        private int Remaining(int index)
        {
            switch (spec.Goal)
            {
                case M3Goal.Score: return Mathf.Max(0, spec.TargetScore - score);
                case M3Goal.Ice: return board.Model != null ? board.Model.IceLeft : 0;
                case M3Goal.Lock: return board.Model != null ? board.Model.LockLeft : 0;
                default:
                    int t = spec.CollectTypes[index];
                    int got = board.Collected != null && t < board.Collected.Length ? board.Collected[t] : 0;
                    return Mathf.Max(0, spec.CollectCounts[index] - got);
            }
        }

        private bool GoalDone
        {
            get
            {
                for (int i = 0; i < goalRows.Count; i++) if (Remaining(i) > 0) return false;
                return true;
            }
        }

        private void UpdateGoal()
        {
            for (int i = 0; i < goalRows.Count; i++)
            {
                var (_, text, check) = goalRows[i];
                int left = Remaining(i);
                string s = spec.Goal == M3Goal.Score ? score.ToString("N0") + "\n<size=70%>/ " + spec.TargetScore.ToString("N0") + "</size>" : left.ToString();
                if (text.text != s && spec.Goal != M3Goal.Score) text.transform.Punch(0.2f, 0.25f);
                text.text = s;
                bool done = left <= 0;
                if (done && !check.gameObject.activeSelf)
                {
                    check.gameObject.SetActive(true);
                    check.transform.localScale = Vector3.zero;
                    check.transform.ScaleTo(1f, 0.4f, Ease.OutBack);
                    AudioFx.Play(Sfx.Star, 1.4f);
                }
                if (done && spec.Goal != M3Goal.Score) text.text = "";
            }
        }

        // ------------------------------------------------------------ events

        private void OnWave(M3Cascade wave, int index)
        {
            score += wave.Score;
            if (wave.Cleared.Count > 0)
            {
                var (p, _) = wave.Cleared[wave.Cleared.Count / 2];
                var at = UIKit.Rect("At", board.Rt);
                at.anchoredPosition = board.Centre(p.R, p.C);
                Fx.FloatText(at, "+" + wave.Score, Color.white, 46);
                Destroy(at.gameObject, 2f);
            }
            if (index >= 2)
            {
                string key = index >= 5 ? "praise_3" : index >= 3 ? "praise_2" : "praise_1";
                comboText.text = Loc.T(key);
                comboText.transform.localScale = Vector3.one * 0.5f;
                comboText.transform.ScaleTo(1f, 0.35f, Ease.OutBack);
                comboText.alpha = 1;
                Tween.Run(comboText, "fade", 0.5f, Ease.Linear, p2 => { if (comboText) comboText.alpha = 1 - p2; }, null, 0.8f);
            }
            scoreText.transform.Punch(0.1f, 0.2f);
            UpdateHud();
        }

        private void OnMoveFinished(M3Result result, bool booster)
        {
            if (!result.Valid || ending) return;
            if (!booster) moves = Mathf.Max(0, moves - 1);
            UpdateHud();
            if (GoalDone) OnWin();
            else if (moves <= 0) OnOutOfMoves();
            else if (moves == 3) { App.I.Toast(Loc.T("moves_left", moves), UIKit.Coral); movesText.transform.Punch(0.3f, 0.4f); }
        }

        private void OnWin()
        {
            ending = true;
            running = false;
            board.InputEnabled = false;
            int bonus = moves * BonusPerMove;
            if (bonus > 0)
            {
                score += bonus;
                Fx.FloatText((RectTransform)movesText.transform.parent, Loc.T("bonus_moves", bonus), UIKit.Gold, 50, new Vector2(0, -90));
            }
            int stars = 1 + (score >= spec.Star2 ? 1 : 0) + (score >= spec.Star3 ? 1 : 0);
            var data = SaveSystem.Data;
            int rank = data.Record(GameMode.Match3, level, stars, score);
            SaveSystem.Save();
            UpdateHud();
            AudioFx.Play(Sfx.Win);
            Haptics.Heavy();
            Fx.Confetti();
            int best = data.match3.ScoreOf(level);
            Tween.Delay(1.0f, () =>
            {
                var d = Dialog.Create<ResultDialog>();
                d.SetupWin(level, stars, score, best, () => StartLevel(level + 1), () => StartLevel(level),
                    () => App.I.ShowLevels(GameMode.Match3), rank);
            });
        }

        private void OnOutOfMoves()
        {
            ending = true;
            running = false;
            board.InputEnabled = false;
            AudioFx.Play(Sfx.Lose);
            Haptics.Heavy();
            Tween.Delay(0.5f, () =>
            {
                var d = Dialog.Create<ResultDialog>();
                d.SetupLose(!revived,
                    () =>
                    {
                        revived = true;
                        ending = false;
                        moves += ReviveMoves;
                        board.InputEnabled = true;
                        running = true;
                        UpdateHud();
                        movesText.transform.Punch(0.4f, 0.5f);
                        AudioFx.Play(Sfx.Star, 1.2f);
                    },
                    () => StartLevel(level),
                    () => App.I.ShowLevels(GameMode.Match3),
                    "out_of_moves", "m3_lose_body", "revive_moves", "plus");
            });
        }

        // ------------------------------------------------------------ boosters

        private void UseHint()
        {
            if (!running || board.Busy) return;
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
            if (!running || board.Busy || shuffles <= 0) { AudioFx.Play(Sfx.Error, 1.2f); return; }
            shuffles--;
            board.Shuffle();
            UpdateHud();
        }

        private void UseExtra()
        {
            if (!running || board.Busy || extras <= 0) { AudioFx.Play(Sfx.Error, 1.2f); return; }
            extras--;
            moves += ExtraMoves;
            AudioFx.Play(Sfx.Star, 1.3f);
            Haptics.Medium();
            Fx.Burst((RectTransform)movesText.transform, UIKit.Mint, 16, 600f, 46f);
            movesText.transform.Punch(0.3f, 0.4f);
            UpdateHud();
        }

        // ------------------------------------------------------------ HUD

        private float BarMax => spec.Star3 * 1.08f;

        private void PlaceStarMarks()
        {
            float w = scoreBarRt.rect.width - 12;
            int[] marks = { spec.Goal == M3Goal.Score ? spec.TargetScore : spec.Star2 / 2, spec.Star2, spec.Star3 };
            for (int i = 0; i < 3; i++)
            {
                starMarks[i].anchoredPosition = new Vector2(6 + w * Mathf.Clamp01(marks[i] / BarMax), 0);
                starMarks[i].GetComponent<Image>().sprite = Art.Ui("star_empty");
            }
        }

        private void UpdateHud()
        {
            levelText.text = Loc.T("level_n", level);
            movesText.text = moves.ToString();
            movesText.color = moves <= 3 ? UIKit.Coral : UIKit.Gold;
            scoreText.text = score.ToString("N0");
            float w = scoreBarRt.rect.width - 12;
            scoreFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(26, w * Mathf.Clamp01(score / BarMax)), 26);
            int[] marks = { spec.Goal == M3Goal.Score ? spec.TargetScore : spec.Star2 / 2, spec.Star2, spec.Star3 };
            for (int i = 0; i < 3; i++)
            {
                var img = starMarks[i].GetComponent<Image>();
                bool on = score >= marks[i] && (i > 0 || GoalDone || spec.Goal == M3Goal.Score);
                var sprite = Art.Ui(on ? "star_full" : "star_empty");
                if (img.sprite != sprite) { img.sprite = sprite; if (on) starMarks[i].Punch(0.4f, 0.4f); }
            }
            hintCard.SetCount(hints);
            shuffleCard.SetCount(shuffles);
            extraCard.SetCount(extras);
            UpdateGoal();
        }

        // ------------------------------------------------------------ pause & navigation

        private void OpenPause()
        {
            if (board.Model == null) return;
            var d = Dialog.Create<PauseDialog>();
            d.OnRestart = () => StartLevel(level);
            d.OnLevels = () => App.I.ShowLevels(GameMode.Match3);
        }

        public void AutoPause()
        {
            if (running && isActiveAndEnabled && !App.I.HasDialog) OpenPause();
        }

        public override void OnBack() => OpenPause();

        protected override void OnHidden()
        {
            running = false;
        }

        // ------------------------------------------------------------ dev helpers (screenshot tour)

        public void DebugPlayMove() => board.DebugPlayAnyMove();
        public void DebugHint() => board.ShowHint();
        public void DebugSpecials() => board.DebugSpecials();
        public bool DebugBusy => board.Busy;
        public void DebugBlast(M3Special kind) => board.DebugBlast(kind);
        public void DebugWin() { if (board.Model != null && !ending) OnWin(); }
    }
}
