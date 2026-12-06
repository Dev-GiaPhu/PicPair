using System;
using System.Collections.Generic;
using UnityEngine;

namespace PicPair.UI
{
    public enum Ease { Linear, OutQuad, InQuad, InOutQuad, OutCubic, OutBack, InBack, OutElastic, OutBounce }

    /// <summary>
    /// Minimal tween engine (no third-party dependency). Tweens are keyed by (target, channel) so a new
    /// tween on the same channel replaces the old one. Uses unscaled time so dialogs animate while paused.
    /// </summary>
    public sealed class Tween : MonoBehaviour
    {
        private sealed class Item
        {
            public object Target;
            public string Channel;
            public float Delay, Duration, Time;
            public Ease Ease;
            public Action<float> Step;
            public Action Done;
            public bool Killed;
            public bool Unscaled = true;
        }

        /// <summary>Optional check that holds a tween in place (used to freeze gameplay while a dialog is open).</summary>
        public static Func<object, bool> PauseWhen;

        private static Tween instance;
        private readonly List<Item> items = new List<Item>();
        private readonly List<Item> adding = new List<Item>();

        private static Tween Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[Tween]");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<Tween>();
                }
                return instance;
            }
        }

        public static void Run(object target, string channel, float duration, Ease ease, Action<float> step, Action done = null, float delay = 0f)
        {
            var t = Instance;
            if (target != null && channel != null) Kill(target, channel);
            t.adding.Add(new Item { Target = target, Channel = channel, Duration = Mathf.Max(0.0001f, duration), Ease = ease, Step = step, Done = done, Delay = delay });
        }

        public static void Delay(float seconds, Action done) => Run(null, null, seconds, Ease.Linear, null, done);

        public static bool IsRunning(object target, string channel)
        {
            if (instance == null) return false;
            foreach (var i in instance.items)
                if (!i.Killed && i.Target == target && i.Channel == channel) return true;
            foreach (var i in instance.adding)
                if (!i.Killed && i.Target == target && i.Channel == channel) return true;
            return false;
        }

        public static void Kill(object target, string channel = null)
        {
            if (instance == null) return;
            foreach (var i in instance.items)
                if (i.Target == target && (channel == null || i.Channel == channel)) i.Killed = true;
            foreach (var i in instance.adding)
                if (i.Target == target && (channel == null || i.Channel == channel)) i.Killed = true;
        }

        private void Update()
        {
            if (adding.Count > 0)
            {
                items.AddRange(adding);
                adding.Clear();
            }
            float dt = Time.unscaledDeltaTime;
            for (int k = 0; k < items.Count; k++)
            {
                var i = items[k];
                if (i.Killed) continue;
                if (i.Target is UnityEngine.Object uo && uo == null) { i.Killed = true; continue; }
                if (PauseWhen != null && i.Target != null && PauseWhen(i.Target)) continue;
                if (i.Delay > 0) { i.Delay -= dt; if (i.Delay > 0) continue; }
                i.Time += dt;
                float p = Mathf.Clamp01(i.Time / i.Duration);
                try { i.Step?.Invoke(Evaluate(i.Ease, p)); }
                catch (Exception e) { Debug.LogException(e); i.Killed = true; continue; }
                if (p >= 1f)
                {
                    i.Killed = true;
                    try { i.Done?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                }
            }
            items.RemoveAll(i => i.Killed);
        }

        public static float Evaluate(Ease ease, float t)
        {
            switch (ease)
            {
                case Ease.OutQuad: return 1 - (1 - t) * (1 - t);
                case Ease.InQuad: return t * t;
                case Ease.InOutQuad: return t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
                case Ease.OutCubic: return 1 - Mathf.Pow(1 - t, 3);
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }
                case Ease.InBack: { const float c1 = 1.70158f, c3 = c1 + 1; return c3 * t * t * t - c1 * t * t; }
                case Ease.OutElastic:
                    if (t <= 0 || t >= 1) return t;
                    return Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
                case Ease.OutBounce:
                {
                    const float n1 = 7.5625f, d1 = 2.75f;
                    if (t < 1 / d1) return n1 * t * t;
                    if (t < 2 / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
                    if (t < 2.5 / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
                    t -= 2.625f / d1; return n1 * t * t + 0.984375f;
                }
                default: return t;
            }
        }
    }

    public static class TweenExt
    {
        public static void ScaleTo(this Transform t, Vector3 to, float dur, Ease ease = Ease.OutBack, Action done = null, float delay = 0)
        {
            var from = t.localScale;
            Tween.Run(t, "scale", dur, ease, p => { if (t) t.localScale = Vector3.LerpUnclamped(from, to, p); }, done, delay);
        }

        public static void ScaleTo(this Transform t, float to, float dur, Ease ease = Ease.OutBack, Action done = null, float delay = 0)
            => ScaleTo(t, Vector3.one * to, dur, ease, done, delay);

        public static void MoveTo(this RectTransform t, Vector2 to, float dur, Ease ease = Ease.OutCubic, Action done = null, float delay = 0)
        {
            var from = t.anchoredPosition;
            Tween.Run(t, "move", dur, ease, p => { if (t) t.anchoredPosition = Vector2.LerpUnclamped(from, to, p); }, done, delay);
        }

        public static void RotateTo(this Transform t, float z, float dur, Ease ease = Ease.OutCubic, Action done = null, float delay = 0)
        {
            float from = t.localEulerAngles.z;
            if (from > 180) from -= 360;
            Tween.Run(t, "rot", dur, ease, p => { if (t) t.localEulerAngles = new Vector3(0, 0, Mathf.LerpUnclamped(from, z, p)); }, done, delay);
        }

        public static void FadeTo(this CanvasGroup g, float to, float dur, Ease ease = Ease.OutQuad, Action done = null, float delay = 0)
        {
            float from = g.alpha;
            Tween.Run(g, "fade", dur, ease, p => { if (g) g.alpha = Mathf.LerpUnclamped(from, to, p); }, done, delay);
        }

        public static void ColorTo(this UnityEngine.UI.Graphic g, Color to, float dur, Ease ease = Ease.OutQuad, Action done = null, float delay = 0)
        {
            var from = g.color;
            Tween.Run(g, "color", dur, ease, p => { if (g) g.color = Color.LerpUnclamped(from, to, p); }, done, delay);
        }

        /// <summary>Quick punch: scale up then settle.</summary>
        public static void Punch(this Transform t, float amount = 0.15f, float dur = 0.35f)
        {
            Tween.Run(t, "scale", dur, Ease.Linear, p =>
            {
                if (!t) return;
                float s = 1 + amount * Mathf.Sin(p * Mathf.PI) * (1 - p * 0.5f);
                t.localScale = Vector3.one * s;
            }, () => { if (t) t.localScale = Vector3.one; });
        }

        /// <summary>Horizontal shake around the current anchored position.</summary>
        public static void Shake(this RectTransform t, float strength = 12f, float dur = 0.35f)
        {
            var origin = t.anchoredPosition;
            Tween.Run(t, "shake", dur, Ease.Linear, p =>
            {
                if (!t) return;
                float s = strength * (1 - p) * Mathf.Sin(p * Mathf.PI * 8);
                t.anchoredPosition = origin + new Vector2(s, 0);
            }, () => { if (t) t.anchoredPosition = origin; });
        }
    }
}
