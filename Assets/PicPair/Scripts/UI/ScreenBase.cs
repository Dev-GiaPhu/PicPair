using UnityEngine;

namespace PicPair.UI
{
    /// <summary>A full-screen page. Built once, shown/hidden with a slide + fade.</summary>
    public abstract class ScreenBase : MonoBehaviour
    {
        public RectTransform Root { get; private set; }
        protected CanvasGroup Group { get; private set; }

        public static T Create<T>(RectTransform parent) where T : ScreenBase
        {
            var rt = UIKit.Rect(typeof(T).Name, parent).Stretch();
            var s = rt.gameObject.AddComponent<T>();
            s.Root = rt;
            s.Group = rt.gameObject.AddComponent<CanvasGroup>();
            s.Build();
            rt.gameObject.SetActive(false);
            return s;
        }

        protected abstract void Build();
        protected virtual void OnShown() { }
        protected virtual void OnHidden() { }
        public virtual void OnBack() { }

        public void Show(bool animate)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Group.blocksRaycasts = true;
            Tween.Kill(Group);
            Tween.Kill(Root);
            if (animate)
            {
                Group.alpha = 0;
                Root.localScale = Vector3.one * 1.04f;
                Group.FadeTo(1, 0.3f);
                Root.ScaleTo(1f, 0.35f, Ease.OutCubic);
            }
            else
            {
                Group.alpha = 1;
                Root.localScale = Vector3.one;
            }
            OnShown();
        }

        public void Hide(bool animate)
        {
            Group.blocksRaycasts = false;
            OnHidden();
            if (!animate) { gameObject.SetActive(false); return; }
            Root.ScaleTo(0.96f, 0.25f, Ease.OutQuad);
            Group.FadeTo(0, 0.22f, Ease.OutQuad, () => { if (!Group.blocksRaycasts) gameObject.SetActive(false); });
        }
    }

    /// <summary>Keeps content inside the device safe area (notches, rounded corners).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect last;
        private Vector2Int lastSize;

        private void Update()
        {
            var sa = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (sa == last && size == lastSize) return;
            last = sa;
            lastSize = size;
            if (size.x <= 0 || size.y <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / size.x, sa.yMin / size.y);
            rt.anchorMax = new Vector2(sa.xMax / size.x, sa.yMax / size.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
