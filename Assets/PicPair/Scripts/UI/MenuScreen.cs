using System.Collections.Generic;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PicPair.UI
{
    public sealed class MenuScreen : ScreenBase
    {
        private readonly List<RectTransform> letters = new List<RectTransform>();
        private readonly List<(RectTransform rt, float phase, float speed)> floaters = new List<(RectTransform, float, float)>();
        private TextMeshProUGUI starsText, levelText;

        protected override void Build()
        {
            // Floating creatures in the background
            var cre = Art.Creatures;
            var spots = new[]
            {
                new Vector2(-760, 300), new Vector2(-560, -330), new Vector2(-820, -40), new Vector2(760, 320),
                new Vector2(600, -340), new Vector2(840, 0), new Vector2(-330, 400), new Vector2(330, 410),
            };
            for (int i = 0; i < spots.Length && cre.Count > 0; i++)
            {
                var c = UIKit.Img(Root, cre[(i * 4 + 1) % cre.Count], "Floater", false, null, true);
                float size = i % 3 == 0 ? 210 : 170;
                c.rectTransform.Place(new Vector2(0.5f, 0.5f), spots[i], new Vector2(size, size));
                var poke = c.gameObject.AddComponent<Poke>();
                poke.Target = c.rectTransform;
                floaters.Add((c.rectTransform, i * 1.3f, 1.2f + (i % 3) * 0.3f));
            }

            // Title
            var title = UIKit.Rect("Title", Root).Place(new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1000, 240));
            string word = "PicPair";
            Color[] cols = { UIKit.Gold, UIKit.Coral, UIKit.Sky, UIKit.Mint, new Color32(180, 140, 255, 255), new Color32(255, 162, 76, 255), UIKit.Gold };
            var widths = new float[word.Length];
            float total = 0;
            var made = new List<TextMeshProUGUI>();
            for (int i = 0; i < word.Length; i++)
            {
                var t = UIKit.Text(title, word[i].ToString(), 200, cols[i % cols.Length], Art.TitleMaterial);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.enableAutoSizing = false;
                widths[i] = t.GetPreferredValues(word[i].ToString()).x + 6f;
                total += widths[i];
                made.Add(t);
            }
            float x = -total / 2f;
            for (int i = 0; i < word.Length; i++)
            {
                made[i].rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x + widths[i] / 2f, 0), new Vector2(widths[i] + 40, 240));
                x += widths[i];
                letters.Add(made[i].rectTransform);
            }
            // Tagline on its own plate so it never sits on the patterned background.
            var tagPlate = UIKit.Img(Root, Art.Ui("pill_dark"), "TagPlate", true);
            tagPlate.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(1060, 80));
            var tag = UIKit.LocText(tagPlate.transform, "tagline", 42, Color.white, Art.SoftMaterial);
            tag.rectTransform.Stretch(40, 40, 0, 4);
            tag.textWrappingMode = TextWrappingModes.NoWrap;

            // Buttons
            var play = UIKit.Button(Root, "green", "play", "play", new Vector2(560, 180), () =>
            {
                App.I.OpenLevel(Mathf.Max(1, SaveSystem.Data.unlocked));
            }, 70);
            ((RectTransform)play.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(560, 180));
            Tween.Run(play, "breathe", 100000f, Ease.Linear, p =>
            {
                if (!play) return;
                float s = 1 + 0.035f * Mathf.Sin(Time.unscaledTime * 3.2f);
                play.transform.localScale = new Vector3(s, s, 1);
            });

            var row = UIKit.Rect("Row", Root).Place(new Vector2(0.5f, 0.5f), new Vector2(0, -290), new Vector2(1100, 140));
            var levels = UIKit.Button(row, "blue", "levels", "star", new Vector2(400, 130), () => App.I.Show(App.I.Levels), 44);
            ((RectTransform)levels.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(-330, 0), new Vector2(400, 130));
            var photos = UIKit.Button(row, "purple", "my_photos", "photo", new Vector2(440, 130), () => App.I.Show(App.I.PhotosPage), 44);
            ((RectTransform)photos.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(110, 0), new Vector2(440, 130));
            var settings = UIKit.IconButton(row, "orange", "gear", 130, () => Dialog.Create<SettingsDialog>());
            ((RectTransform)settings.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(460, 0), new Vector2(130, 136));
            var board = UIKit.IconButton(Root, "yellow", "trophy", 116, () => Dialog.Create<LeaderboardDialog>());
            ((RectTransform)board.transform).Place(new Vector2(1, 1), new Vector2(-40, -36), new Vector2(116, 122), new Vector2(1, 1));

            // Progress pill
            var pill = UIKit.Img(Root, Art.Ui("pill_dark"), "Progress", true).rectTransform;
            pill.Place(new Vector2(0, 1), new Vector2(40, -40), new Vector2(500, 100), new Vector2(0, 1));
            var star = UIKit.Img(pill, Art.Ui("star_full"), "Star");
            star.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(10, 4), new Vector2(100, 100));
            starsText = UIKit.Text(pill, "", 44, Color.white, Art.SoftMaterial, TextAlignmentOptions.Left);
            starsText.rectTransform.Stretch(116, 300, 0, 6);
            starsText.textWrappingMode = TextWrappingModes.NoWrap;
            var sep = UIKit.Img(pill, Art.Ui("white"), "Sep", false, new Color(1, 1, 1, 0.25f));
            sep.preserveAspect = false;
            sep.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-290, 0), new Vector2(4, 56));
            levelText = UIKit.Text(pill, "", 44, UIKit.Gold, Art.SoftMaterial);
            levelText.rectTransform.Stretch(220, 20, 0, 6);
            levelText.textWrappingMode = TextWrappingModes.NoWrap;
            Loc.Changed += RefreshProgress;
        }

        private void OnDestroy() => Loc.Changed -= RefreshProgress;

        private void RefreshProgress()
        {
            if (starsText == null) return;
            var d = SaveSystem.Data;
            starsText.text = d.TotalStars.ToString();
            levelText.text = Loc.T("level_n", Mathf.Max(1, d.unlocked));
        }

        protected override void OnShown()
        {
            RefreshProgress();
            for (int i = 0; i < letters.Count; i++)
            {
                letters[i].localScale = Vector3.zero;
                letters[i].ScaleTo(1f, 0.6f, Ease.OutElastic, null, 0.1f + i * 0.07f);
            }
            foreach (var f in floaters)
            {
                f.rt.localScale = Vector3.zero;
                f.rt.ScaleTo(1f, 0.5f, Ease.OutBack, null, 0.3f + f.phase * 0.1f);
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < letters.Count; i++)
            {
                var p = letters[i].anchoredPosition;
                p.y = Mathf.Sin(t * 2.5f + i * 0.6f) * 12f;
                letters[i].anchoredPosition = p;
                letters[i].localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 2f + i) * 4f);
            }
            foreach (var (rt, phase, speed) in floaters)
            {
                if (rt == null) continue;
                var pos = rt.anchoredPosition;
                pos.y += Mathf.Sin(t * speed + phase) * 0.35f;
                rt.anchoredPosition = pos;
                rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * speed * 0.8f + phase) * 6f);
            }
        }

        /// <summary>Tap a floating creature to make it jump.</summary>
        private sealed class Poke : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
        {
            public RectTransform Target;

            public void OnPointerClick(PointerEventData e)
            {
                AudioFx.Play(Sfx.Pop, Random.Range(0.9f, 1.3f));
                Haptics.Light();
                Target.Punch(0.3f, 0.5f);
                Game.Fx.Burst(Target, UIKit.Gold, 8, 400f, 36f);
            }

            public void OnPointerEnter(PointerEventData e)
            {
                if (Application.isMobilePlatform) return;
                Target.Punch(0.08f, 0.3f);
            }
        }
    }
}
