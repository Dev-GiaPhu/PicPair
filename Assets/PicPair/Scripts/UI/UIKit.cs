using System;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>Factory helpers that build the chunky, toy-like UI entirely from code.</summary>
    public static class UIKit
    {
        /// <summary>Text colour on panels/cards (depends on the theme).</summary>
        public static Color Ink => Art.Theme.Ink;
        public static readonly Color Cream = new Color32(255, 248, 232, 255);
        public static readonly Color Gold = new Color32(255, 216, 77, 255);
        public static readonly Color Sky = new Color32(91, 192, 248, 255);
        public static readonly Color Mint = new Color32(126, 217, 87, 255);
        public static readonly Color Coral = new Color32(255, 107, 107, 255);

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Img(Transform parent, Sprite sprite, string name = "Image", bool sliced = false, Color? color = null, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color ?? Color.white;
            img.raycastTarget = raycast;
            if (!sliced) img.preserveAspect = true;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color? color = null, Material mat = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "Text")
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Art.Font;
            t.fontSharedMaterial = mat != null ? mat : Art.PlainMaterial;
            t.text = text;
            t.fontSize = size;
            t.color = color ?? Color.white;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            // Shrink (never grow) to stay inside the box, e.g. for longer Vietnamese strings.
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Round(size * 0.6f);
            return t;
        }

        /// <summary>Switches a label to the lighter body weight (descriptions, long sentences).</summary>
        public static TextMeshProUGUI Body(this TextMeshProUGUI t)
        {
            t.font = Art.BodyFont;
            t.fontSharedMaterial = Art.BodyFont.material;
            return t;
        }

        /// <summary>Text bound to a localisation key (updates when the language changes).</summary>
        public static TextMeshProUGUI LocText(Transform parent, string key, float size, Color? color = null, Material mat = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center, params object[] args)
        {
            var t = Text(parent, Loc.T(key, args), size, color, mat, align, key);
            var lt = t.gameObject.AddComponent<LocLabel>();
            lt.Key = key;
            lt.Args = args;
            return t;
        }

        public static PicButton Button(Transform parent, string style, string labelKey, string icon, Vector2 size, Action onClick,
            float fontSize = 46f)
        {
            var root = Rect("Btn_" + (labelKey ?? icon), parent);
            root.sizeDelta = size;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var visual = Rect("Visual", root).Stretch();
            var bg = visual.gameObject.AddComponent<Image>();
            bg.sprite = Art.Ui("button_" + style);
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;
            bg.pixelsPerUnitMultiplier = size.y < 120 ? 1.6f : 1.15f;

            var content = Rect("Content", visual).Stretch(16, 16, 6, 22);
            var layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 12;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            float iconW = 0;
            if (!string.IsNullOrEmpty(icon))
            {
                var ic = Img(content, Art.Icon(icon), "Icon");
                var le = ic.gameObject.AddComponent<LayoutElement>();
                float s = Mathf.Min(size.y * 0.52f, 72f);
                le.preferredWidth = s;
                le.preferredHeight = s;
                iconW = s + layout.spacing;
            }
            if (!string.IsNullOrEmpty(labelKey))
            {
                // White buttons get dark ink text; coloured buttons white text with an outline.
                bool light = style == "white";
                var label = LocText(content, labelKey, fontSize, light ? Ink : Color.white, light ? Art.PlainMaterial : Art.TitleMaterial);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = false;
                var le = label.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = size.y * 0.6f;
                var fit = label.gameObject.AddComponent<LabelFit>();
                fit.MaxSize = fontSize;
                fit.MaxWidth = size.x - 32 - 28 - iconW;
                fit.Apply();
            }

            var b = root.gameObject.AddComponent<PicButton>();
            b.Visual = visual;
            b.OnClick = onClick;
            return b;
        }

        /// <summary>Square icon button (pause, settings, close...).</summary>
        public static PicButton IconButton(Transform parent, string style, string icon, float size, Action onClick)
        {
            var b = Button(parent, style, null, icon, new Vector2(size, size * 1.05f), onClick);
            var ic = b.Visual.Find("Content/Icon");
            if (ic != null)
            {
                var le = ic.GetComponent<LayoutElement>();
                le.preferredWidth = le.preferredHeight = size * 0.56f;
            }
            return b;
        }

        public static Image Panel(Transform parent, string sprite = "panel", string name = "Panel")
        {
            var img = Img(parent, Art.Ui(sprite), name, true, null, true);
            return img;
        }

        /// <summary>Full-screen dimmer that blocks input.</summary>
        public static Image Dimmer(Transform parent, float alpha = 0.6f)
        {
            var img = Img(parent, Art.Ui("white"), "Dimmer", false, new Color(0.04f, 0.05f, 0.16f, alpha), true);
            img.preserveAspect = false;
            img.rectTransform.Stretch(-20, -20, -20, -20);
            return img;
        }
    }

    /// <summary>
    /// Keeps a one-line label (inside a layout group) no wider than MaxWidth by lowering its font size,
    /// so button captions never spill out of the button in any language.
    /// </summary>
    public sealed class LabelFit : MonoBehaviour
    {
        public float MaxSize = 46f, MaxWidth = 300f;
        private TextMeshProUGUI text;
        private LayoutElement le;
        private string last;

        public void Apply()
        {
            if (text == null) text = GetComponent<TextMeshProUGUI>();
            if (le == null) le = GetComponent<LayoutElement>();
            last = text.text;
            text.fontSize = MaxSize;
            float w = text.GetPreferredValues(text.text, 99999f, 99999f).x;
            if (w > MaxWidth)
            {
                text.fontSize = Mathf.Floor(MaxSize * MaxWidth / w);
                w = MaxWidth;
            }
            le.preferredWidth = w + 4f;
        }

        private void LateUpdate()
        {
            if (text != null && text.text != last) Apply();
        }
    }

    /// <summary>Re-reads its text when the language changes.</summary>
    public sealed class LocLabel : MonoBehaviour
    {
        public string Key;
        public object[] Args;
        private TextMeshProUGUI text;

        private void Awake() => text = GetComponent<TextMeshProUGUI>();
        private void OnEnable() { Loc.Changed += Refresh; Refresh(); }
        private void OnDisable() => Loc.Changed -= Refresh;

        public void Set(string key, params object[] args)
        {
            Key = key;
            Args = args;
            Refresh();
        }

        public void Refresh()
        {
            if (text == null) text = GetComponent<TextMeshProUGUI>();
            if (text != null && Key != null) text.text = Loc.T(Key, Args ?? Array.Empty<object>());
        }
    }

    /// <summary>
    /// Juicy button: hover wobble on desktop, squash on press, bounce on release, sound + haptic.
    /// </summary>
    public sealed class PicButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public RectTransform Visual;
        public Action OnClick;
        public Sfx ClickSound = Sfx.Click;
        private bool interactable = true;
        private bool pressed;
        private bool hovered;

        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                // TryGetComponent, not "??": in the Editor a missing component is a fake-null object that "??" treats as real
                if (!TryGetComponent<CanvasGroup>(out var cg)) cg = gameObject.AddComponent<CanvasGroup>();
                cg.alpha = value ? 1f : 0.5f;
            }
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!interactable) return;
            hovered = true;
            if (!Application.isMobilePlatform && !pressed)
            {
                Visual.ScaleTo(1.06f, 0.18f, Ease.OutBack);
                Visual.RotateTo(UnityEngine.Random.Range(-2.5f, 2.5f), 0.18f);
                AudioFx.Play(Sfx.Hover, 1f, 0.5f);
            }
        }

        public void OnPointerExit(PointerEventData e)
        {
            hovered = false;
            if (!pressed)
            {
                Visual.ScaleTo(1f, 0.2f, Ease.OutBack);
                Visual.RotateTo(0, 0.2f);
            }
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!interactable) return;
            pressed = true;
            // Press depth: the button sinks onto its 3D lip and squashes a little.
            float depth = Mathf.Clamp(((RectTransform)transform).rect.height * 0.07f, 4f, 9f);
            Tween.Run(Visual, "scale", 0.07f, Ease.OutQuad, p => { if (Visual) Visual.localScale = Vector3.Lerp(Visual.localScale, new Vector3(1.04f, 0.94f, 1f), p); });
            Tween.Run(Visual, "press", 0.07f, Ease.OutQuad, p => { if (Visual) Visual.anchoredPosition = new Vector2(0, -depth * p); });
            Haptics.Light();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!pressed) return;
            pressed = false;
            Visual.ScaleTo(hovered ? 1.06f : 1f, 0.35f, Ease.OutElastic);
            float from = Visual.anchoredPosition.y;
            Tween.Run(Visual, "press", 0.3f, Ease.OutBack, p => { if (Visual) Visual.anchoredPosition = new Vector2(0, Mathf.LerpUnclamped(from, 0, p)); });
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!interactable) return;
            AudioFx.Play(ClickSound);
            OnClick?.Invoke();
        }

        private void OnDisable()
        {
            pressed = hovered = false;
            if (Visual != null)
            {
                Tween.Kill(Visual);
                Visual.localScale = Vector3.one;
                Visual.localEulerAngles = Vector3.zero;
                Visual.anchoredPosition = Vector2.zero;
            }
        }
    }

    /// <summary>Chunky on/off switch.</summary>
    public sealed class ToggleSwitch : MonoBehaviour, IPointerClickHandler
    {
        public Image Track;
        public RectTransform Knob;
        public Action<bool> Changed;
        private bool on;

        public bool On
        {
            get => on;
            set { on = value; Apply(true); }
        }

        public static ToggleSwitch Create(Transform parent, bool initial, Action<bool> changed)
        {
            var root = UIKit.Rect("Toggle", parent);
            root.sizeDelta = new Vector2(150, 82);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var t = root.gameObject.AddComponent<ToggleSwitch>();
            t.Track = UIKit.Img(root, Art.Ui("toggle_track"), "Track", true);
            t.Track.rectTransform.Stretch();
            t.Knob = UIKit.Img(root, Art.Ui("toggle_knob"), "Knob").rectTransform;
            t.Knob.sizeDelta = new Vector2(78, 84);
            t.on = initial;
            t.Changed = changed;
            t.Apply(false);
            return t;
        }

        private void Apply(bool animate)
        {
            var target = new Vector2(on ? 34 : -34, 4);
            var col = on ? UIKit.Mint : new Color(0.75f, 0.73f, 0.85f);
            if (animate)
            {
                Knob.MoveTo(target, 0.25f, Ease.OutBack);
                Track.ColorTo(col, 0.2f);
            }
            else
            {
                Knob.anchoredPosition = target;
                Track.color = col;
            }
        }

        public void OnPointerClick(PointerEventData e)
        {
            on = !on;
            Apply(true);
            AudioFx.Play(Sfx.Click, on ? 1.2f : 0.9f);
            Haptics.Light();
            Changed?.Invoke(on);
        }
    }
}
