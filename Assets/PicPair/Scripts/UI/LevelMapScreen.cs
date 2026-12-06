using System.Collections.Generic;
using PicPair.Core;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>Endless horizontal level map. Nodes are added in chunks as the player scrolls.</summary>
    public sealed class LevelMapScreen : ScreenBase
    {
        private const float Spacing = 230f, StartX = 220f;
        private static readonly Color[] PhaseColors =
        {
            new Color32(126, 217, 87, 255), new Color32(91, 192, 248, 255), new Color32(255, 162, 76, 255),
            new Color32(180, 140, 255, 255), new Color32(255, 107, 107, 255)
        };

        public GameMode Mode = GameMode.Pair;
        private TextMeshProUGUI titleText;
        private ScrollRect scroll;
        private RectTransform content;
        private TextMeshProUGUI starsText;
        private int built;
        private readonly List<GameObject> nodes = new List<GameObject>();
        private RectTransform currentNode;

        protected override void Build()
        {
            var back = UIKit.IconButton(Root, "red", "back", 116, () => App.I.Show(App.I.Menu));
            ((RectTransform)back.transform).Place(new Vector2(0, 1), new Vector2(40, -30), new Vector2(116, 122), new Vector2(0, 1));

            var title = UIKit.Img(Root, Art.Ui("ribbon"), "Ribbon", true).rectTransform;
            title.Place(new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(720, 160), new Vector2(0.5f, 1));
            titleText = UIKit.Text(title, "", 64, Color.white, Art.TitleMaterial);
            var tt = titleText;
            tt.rectTransform.Stretch(150, 150, 16, 44);

            var pill = UIKit.Img(Root, Art.Ui("pill_dark"), "Stars", true).rectTransform;
            pill.Place(new Vector2(1, 1), new Vector2(-40, -40), new Vector2(300, 100), new Vector2(1, 1));
            var star = UIKit.Img(pill, Art.Ui("star_full"), "Star");
            star.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(10, 4), new Vector2(100, 100));
            starsText = UIKit.Text(pill, "0", 48, Color.white, Art.SoftMaterial, TextAlignmentOptions.Right);
            starsText.rectTransform.Stretch(110, 30, 0, 6);

            var view = UIKit.Rect("Viewport", Root);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(0, 40);
            view.offsetMax = new Vector2(0, -190);
            var mask = view.gameObject.AddComponent<RectMask2D>();
            mask.softness = new Vector2Int(80, 0);
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            content = UIKit.Rect("Content", view);
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 0.5f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = 40;
            scroll.onValueChanged.AddListener(_ => MaybeExtend());
        }

        protected override void OnShown() => Refresh();

        public void Refresh()
        {
            titleText.text = Loc.T(Mode == GameMode.Match3 ? "mode_match3" : "mode_pair");
            Rebuild();
            Canvas.ForceUpdateCanvases();
            ScrollToCurrent();
        }

        public override void OnBack() => App.I.Show(App.I.Menu);

        private void Rebuild()
        {
            foreach (var n in nodes) Destroy(n);
            nodes.Clear();
            built = 0;
            currentNode = null;
            var prog = SaveSystem.Data.Of(Mode);
            starsText.text = prog.TotalStars.ToString();
            Extend(Mathf.Max(40, prog.unlocked + 25));
        }

        private void MaybeExtend()
        {
            float viewRight = -content.anchoredPosition.x + ((RectTransform)scroll.viewport).rect.width;
            if (viewRight > content.sizeDelta.x - Spacing * 6) Extend(built + 20);
        }

        private Vector2 NodePos(int level) => new Vector2(StartX + (level - 1) * Spacing, Mathf.Sin(level * 0.85f) * 150f - 20f);

        private void Extend(int upTo)
        {
            var d = SaveSystem.Data.Of(Mode);
            for (int lv = built + 1; lv <= upTo; lv++)
            {
                int phase = Mode == GameMode.Match3 ? GoalColour(lv) : LevelSpec.PhaseOf(lv);
                var pos = NodePos(lv);

                // path dots to the previous node
                if (lv > 1)
                {
                    var prev = NodePos(lv - 1);
                    for (int k = 1; k <= 3; k++)
                    {
                        var dot = UIKit.Img(content, Art.Ui("circle"), "Dot", false, new Color(1, 1, 1, lv <= d.unlocked ? 0.85f : 0.3f));
                        dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0, 0.5f);
                        dot.rectTransform.anchoredPosition = Vector2.Lerp(prev, pos, k / 4f);
                        dot.rectTransform.sizeDelta = new Vector2(22, 22);
                        dot.transform.SetAsFirstSibling();
                        nodes.Add(dot.gameObject);
                    }
                }

                // phase banner
                if (Mode == GameMode.Pair && (lv == 1 || lv == 6 || lv == 11 || lv == 16 || lv == 21))
                {
                    var banner = UIKit.Img(content, Art.Ui("pill_dark"), "Phase", true).rectTransform;
                    banner.anchorMin = banner.anchorMax = new Vector2(0, 0.5f);
                    banner.anchoredPosition = new Vector2(pos.x + Spacing * 1.5f, 330);
                    banner.sizeDelta = new Vector2(Spacing * 4.2f, 84);
                    var bt = UIKit.LocText(banner, "phase_" + phase, 40, PhaseColors[phase], Art.SoftMaterial);
                    bt.rectTransform.Stretch(10, 10, 0, 6);
                    nodes.Add(banner.gameObject);
                }

                nodes.Add(MakeNode(lv, pos, phase, d));
            }
            built = upTo;
            content.sizeDelta = new Vector2(StartX * 2 + (built - 1) * Spacing, 0);
        }

        private static int GoalColour(int lv) => lv % 3 == 1 ? 2 : lv % 3 == 2 ? 3 : 1;

        private GameObject MakeNode(int lv, Vector2 pos, int phase, ModeProgress d)
        {
            bool locked = lv > d.unlocked;
            bool current = lv == d.unlocked;
            var root = UIKit.Rect("Node" + lv, content);
            root.anchorMin = root.anchorMax = new Vector2(0, 0.5f);
            root.anchoredPosition = pos;
            root.sizeDelta = new Vector2(170, 186);
            var hitImg = root.gameObject.AddComponent<Image>();
            hitImg.color = Color.clear;

            var visual = UIKit.Rect("Visual", root).Stretch();
            var img = UIKit.Img(visual, Art.Ui("level_node"), "Node", false, locked ? new Color(0.62f, 0.64f, 0.75f) : PhaseColors[phase]);
            img.rectTransform.Stretch();

            if (locked)
            {
                var lk = UIKit.Img(visual, Art.Icon("lock"), "Lock", false, Color.white);
                lk.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(80, 80));
            }
            else
            {
                var t = UIKit.Text(visual, lv.ToString(), lv >= 100 ? 52 : 64, Color.white, Art.TitleMaterial);
                t.rectTransform.Stretch(0, 0, 10, 40);
                int stars = d.StarsOf(lv);
                for (int s = 0; s < 3; s++)
                {
                    var st = UIKit.Img(visual, Art.Ui(s < stars ? "star_full" : "star_empty"), "S");
                    st.rectTransform.Place(new Vector2(0.5f, 0), new Vector2((s - 1) * 50, s == 1 ? -14 : -4), new Vector2(56, 56));
                }
            }

            var btn = root.gameObject.AddComponent<PicButton>();
            btn.Visual = visual;
            btn.OnClick = () =>
            {
                if (locked)
                {
                    visual.Shake(10f, 0.3f);
                    AudioFx.Play(Sfx.Error, 1.2f, 0.6f);
                    App.I.Toast(Loc.T("locked"));
                    return;
                }
                App.I.OpenLevel(Mode, lv);
            };

            if (current)
            {
                currentNode = root;
                var ring = UIKit.Img(root, Art.Fx("glow"), "Glow", false, new Color(1f, 0.9f, 0.4f, 0.8f));
                ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(300, 300));
                ring.transform.SetAsFirstSibling();
                Tween.Run(ring, "pulse", 100000f, Ease.Linear, p =>
                {
                    if (!ring) return;
                    float s = 1 + 0.12f * Mathf.Sin(Time.unscaledTime * 4);
                    ring.rectTransform.localScale = Vector3.one * s;
                });
                Tween.Run(root, "bounce", 100000f, Ease.Linear, p =>
                {
                    if (!visual) return;
                    visual.anchoredPosition = new Vector2(0, Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3)) * 14);
                });
            }
            return root.gameObject;
        }

        private void ScrollToCurrent()
        {
            if (currentNode == null) return;
            float viewW = ((RectTransform)scroll.viewport).rect.width;
            float target = Mathf.Clamp(currentNode.anchoredPosition.x - viewW * 0.4f, 0, Mathf.Max(0, content.sizeDelta.x - viewW));
            content.anchoredPosition = new Vector2(-target, 0);
        }
    }
}
