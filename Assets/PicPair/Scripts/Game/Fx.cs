using System.Collections.Generic;
using PicPair.Services;
using PicPair.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>Lightweight UI particle system: sparks, confetti, floating text. Pooled Images.</summary>
    public sealed class Fx : MonoBehaviour
    {
        private sealed class P
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 Vel;
            public float Life, Age, Spin, Gravity, Size, Drag;
            public Color Color;
            public bool Shrink;
        }

        private static Fx instance, topInstance;
        private readonly List<P> live = new List<P>();
        private readonly Stack<P> pool = new Stack<P>();
        private RectTransform layer;
        private bool top;

        /// <summary>Gameplay effects: drawn below dialogs and frozen while gameplay is paused.</summary>
        private static Fx I => instance != null ? instance : instance = Make(App.I.FxRoot, false);

        /// <summary>Celebration effects (confetti) that should play over the result dialog.</summary>
        private static Fx Top => topInstance != null ? topInstance : topInstance = Make(App.I.OverlayRoot, true);

        private static Fx Make(RectTransform parent, bool top)
        {
            var rt = UIKit.Rect(top ? "FxTop" : "FxLayer", parent).Stretch();
            var fx = rt.gameObject.AddComponent<Fx>();
            fx.layer = rt;
            fx.top = top;
            return fx;
        }

        private Vector2 ToLocal(RectTransform target, Vector2 offset)
        {
            var world = target.TransformPoint((Vector3)(target.rect.center + offset));
            return layer.InverseTransformPoint(world);
        }

        private P Spawn(Sprite sprite)
        {
            var p = pool.Count > 0 ? pool.Pop() : null;
            if (p == null)
            {
                var img = UIKit.Img(layer, sprite, "p");
                img.preserveAspect = false;
                p = new P { Img = img, Rt = img.rectTransform };
            }
            p.Img.sprite = sprite;
            p.Rt.gameObject.SetActive(true);
            p.Rt.SetAsLastSibling();
            p.Age = 0;
            p.Drag = 0.9f;
            p.Shrink = true;
            live.Add(p);
            return p;
        }

        /// <summary>Radial burst of sparks + dots around a UI element.</summary>
        public static void Burst(RectTransform at, Color color, int count = 16, float speed = 700f, float size = 46f)
        {
            if (at == null || App.I == null) return;
            var fx = I;
            var origin = fx.ToLocal(at, Vector2.zero);
            for (int i = 0; i < count; i++)
            {
                bool spark = i % 3 == 0;
                var p = fx.Spawn(Art.Fx(spark ? "spark" : "dot"));
                float a = Random.value * Mathf.PI * 2;
                float s = speed * Random.Range(0.45f, 1f);
                p.Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s;
                p.Rt.anchoredPosition = origin;
                p.Rt.anchorMin = p.Rt.anchorMax = new Vector2(0.5f, 0.5f);
                p.Size = spark ? size * Random.Range(0.9f, 1.4f) : size * Random.Range(0.3f, 0.6f);
                p.Life = Random.Range(0.45f, 0.8f);
                p.Spin = Random.Range(-360f, 360f);
                p.Gravity = -900f;
                p.Color = spark ? Color.white : Color.Lerp(color, Color.white, Random.value * 0.4f);
                p.Rt.localEulerAngles = new Vector3(0, 0, Random.value * 360);
            }
            // flash ring
            var ring = fx.Spawn(Art.Fx("glow"));
            ring.Rt.anchoredPosition = origin;
            ring.Vel = Vector2.zero;
            ring.Size = size * 2.2f;
            ring.Life = 0.3f;
            ring.Spin = 0;
            ring.Gravity = 0;
            ring.Color = new Color(1, 1, 1, 0.9f);
            ring.Shrink = false;
        }

        /// <summary>Full-screen confetti rain from the top.</summary>
        public static void Confetti(int count = 90)
        {
            if (App.I == null) return;
            var fx = Top;
            var rect = fx.layer.rect;
            Color[] colors = { UIKit.Gold, UIKit.Coral, UIKit.Sky, UIKit.Mint, new Color32(180, 140, 255, 255), Color.white };
            for (int i = 0; i < count; i++)
            {
                var p = fx.Spawn(Art.Fx(i % 4 == 0 ? "spark" : "confetti"));
                p.Rt.anchoredPosition = new Vector2(Random.Range(rect.xMin, rect.xMax), rect.yMax + Random.Range(20, 400));
                p.Vel = new Vector2(Random.Range(-160f, 160f), Random.Range(-300f, -60f));
                p.Size = Random.Range(22f, 40f);
                p.Life = Random.Range(2.2f, 3.4f);
                p.Spin = Random.Range(-540f, 540f);
                p.Gravity = -380f;
                p.Drag = 0.99f;
                p.Shrink = false;
                p.Color = colors[i % colors.Length];
            }
        }

        /// <summary>Floating label ("+200", "Combo x3") that rises and fades.</summary>
        public static void FloatText(RectTransform at, string text, Color color, float size = 56f, Vector2 offset = default)
        {
            if (at == null || App.I == null) return;
            var fx = I;
            var t = UIKit.Text(fx.layer, text, size, color, Art.TitleMaterial);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = false;
            var rt = t.rectTransform;
            rt.sizeDelta = new Vector2(600, 100);
            rt.anchoredPosition = fx.ToLocal(at, offset);
            rt.localScale = Vector3.one * 0.3f;
            rt.ScaleTo(1f, 0.35f, Ease.OutBack);
            var start = rt.anchoredPosition;
            Tween.Run(t, "rise", 1.0f, Ease.OutCubic, p =>
            {
                if (!t) return;
                rt.anchoredPosition = start + new Vector2(0, 120 * p);
                t.alpha = p < 0.6f ? 1 : 1 - (p - 0.6f) / 0.4f;
            }, () => { if (t) Destroy(t.gameObject); });
        }

        private void Update()
        {
            if (!top && App.I != null && App.I.GameplayPaused) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    p.Rt.gameObject.SetActive(false);
                    live.RemoveAt(i);
                    pool.Push(p);
                    continue;
                }
                float k = p.Age / p.Life;
                p.Vel.y += p.Gravity * dt;
                p.Vel *= Mathf.Pow(p.Drag, dt * 60f);
                p.Rt.anchoredPosition += p.Vel * dt;
                p.Rt.localEulerAngles += new Vector3(0, 0, p.Spin * dt);
                float s = p.Shrink ? p.Size * (1 - k * k) : p.Size * (p.Spin == 0 && p.Gravity == 0 ? (0.6f + k) : 1f);
                p.Rt.sizeDelta = new Vector2(s, p.Img.sprite != null && p.Img.sprite.name == "confetti" ? s * 1.5f : s);
                var c = p.Color;
                c.a *= p.Shrink ? 1 - k * 0.3f : (k > 0.7f ? (1 - k) / 0.3f : 1f);
                p.Img.color = c;
            }
        }
    }
}
