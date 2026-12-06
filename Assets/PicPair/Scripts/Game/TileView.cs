using System;
using PicPair.Core;
using PicPair.Services;
using PicPair.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>One chunky tile on the board: base block, picture, ice overlay and glow.</summary>
    public sealed class TileView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler
    {
        // Tile sprite geometry (see ArtGenerator): 232x264 canvas, face 192 wide centred 20px above canvas centre.
        public const float SpriteW = 232f, SpriteH = 264f, FaceW = 202f, FaceLift = 20f;

        public Cell Cell;
        public int Type;
        public bool IsStone;
        public bool Frozen { get; private set; }
        public RectTransform Rt { get; private set; }
        public RectTransform Visual { get; private set; }
        public Action<TileView> Clicked;

        private Image glow, baseImg, icon, ice;
        private float scale;
        private bool selected, hinted, hovered, removed;
        private float phase;
        // Pose is driven every frame from state (selected / hovered / shaking), so no tween can leave a tile tilted or lifted.
        private float shakeStart = -10f, fxUntil;
        private const float ShakeDur = 0.35f;

        public static TileView Create(Transform parent, float scale)
        {
            var rt = UIKit.Rect("Tile", parent);
            rt.sizeDelta = new Vector2(SpriteW * scale, SpriteH * scale);
            var t = rt.gameObject.AddComponent<TileView>();
            t.Rt = rt;
            t.scale = scale;
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            t.Visual = UIKit.Rect("Visual", rt).Stretch();
            t.glow = UIKit.Img(t.Visual, Art.Tile("tile_glow"), "Glow");
            t.glow.rectTransform.Stretch();
            t.glow.color = new Color(1, 1, 1, 0);
            t.baseImg = UIKit.Img(t.Visual, Art.Tile("tile_base"), "Base");
            t.baseImg.rectTransform.Stretch();
            t.icon = UIKit.Img(t.Visual, null, "Icon");
            t.ice = UIKit.Img(t.Visual, Art.Tile("tile_ice"), "Ice");
            t.ice.rectTransform.Stretch();
            t.ice.gameObject.SetActive(false);
            t.phase = UnityEngine.Random.value * 10f;
            return t;
        }

        public void Setup(Cell cell, int type, bool stone, bool frozen, Sprite picture, bool isPhoto)
        {
            Cell = cell;
            Type = type;
            IsStone = stone;
            removed = false;
            baseImg.sprite = Art.Tile(stone ? "tile_stone" : (isPhoto ? "tile_face_photo" : "tile_base"));
            SetPicture(picture, isPhoto);
            SetFrozen(frozen, false);
        }

        public void SetPicture(Sprite picture, bool isPhoto)
        {
            icon.gameObject.SetActive(!IsStone && picture != null);
            icon.sprite = picture;
            float size = (isPhoto ? 186f : 214f) * scale; // creature art has ~10% margin built in
            icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, FaceLift * scale), new Vector2(size, size));
            baseImg.sprite = Art.Tile(IsStone ? "tile_stone" : (isPhoto ? "tile_face_photo" : "tile_base"));
        }

        public void SetFrozen(bool frozen, bool animate)
        {
            bool was = Frozen;
            Frozen = frozen;
            if (frozen)
            {
                ice.gameObject.SetActive(true);
                ice.color = Color.white;
                ice.rectTransform.localScale = Vector3.one;
            }
            else if (was && animate)
            {
                AudioFx.Play(Sfx.Ice, UnityEngine.Random.Range(0.9f, 1.2f));
                Fx.Burst(Rt, new Color(0.75f, 0.92f, 1f), 10, 450f, 34f);
                ice.rectTransform.ScaleTo(1.25f, 0.25f, Ease.OutQuad);
                ice.ColorTo(new Color(1, 1, 1, 0), 0.25f, Ease.OutQuad, () => { if (ice) ice.gameObject.SetActive(false); });
            }
            else ice.gameObject.SetActive(false);
        }

        public void SetSelected(bool on)
        {
            selected = on;
            if (on) glow.color = new Color(1f, 0.85f, 0.25f, 1f);
            else if (!hinted) glow.color = new Color(1, 1, 1, 0);
        }

        public void SetHint(bool on)
        {
            hinted = on;
            if (on) glow.color = new Color(0.4f, 0.95f, 1f, 1f);
            else if (!selected) glow.color = new Color(1, 1, 1, 0);
        }

        public void ErrorShake()
        {
            shakeStart = Time.unscaledTime;
            baseImg.color = new Color(1f, 0.6f, 0.6f);
            baseImg.ColorTo(Color.white, 0.4f);
        }

        /// <summary>Pop and vanish.</summary>
        public void PlayRemove(Color burst, Action done)
        {
            removed = true;
            Clicked = null;
            glow.color = new Color(1, 1, 1, 0.9f);
            Fx.Burst(Rt, burst, 16, 750f, 48f * scale * 4);
            Tween.Run(Visual, "scale", 0.32f, Ease.Linear, p =>
            {
                if (!Visual) return;
                float s = p < 0.3f ? Mathf.Lerp(1.1f, 1.3f, p / 0.3f) : Mathf.Lerp(1.3f, 0f, Tween.Evaluate(Ease.InBack, (p - 0.3f) / 0.7f));
                Visual.localScale = Vector3.one * Mathf.Max(0, s);
                Visual.localEulerAngles = new Vector3(0, 0, p * 40f);
            }, () =>
            {
                done?.Invoke();
                if (this) Destroy(gameObject);
            });
        }

        public void MoveTo(Vector2 pos, float delay)
        {
            Rt.MoveTo(pos, 0.32f, Ease.OutBounce, null, delay);
        }

        public void SpinSwap(Sprite picture, bool isPhoto, bool frozen, float delay)
        {
            fxUntil = Time.unscaledTime + delay + 0.5f;
            Tween.Run(Visual, "scale", 0.5f, Ease.Linear, p =>
            {
                if (!Visual) return;
                float s = p < 0.5f ? Mathf.Lerp(1f, 0.2f, Tween.Evaluate(Ease.InQuad, p * 2)) : Mathf.Lerp(0.2f, 1f, Tween.Evaluate(Ease.OutBack, (p - 0.5f) * 2));
                Visual.localScale = Vector3.one * s;
                Visual.localEulerAngles = new Vector3(0, 0, p * 360f);
            }, () => { if (Visual) { Visual.localEulerAngles = Vector3.zero; Visual.localScale = Vector3.one; } }, delay);
            Tween.Delay(delay + 0.25f, () =>
            {
                if (!this) return;
                SetPicture(picture, isPhoto);
                SetFrozen(frozen, false);
            });
        }

        public void Appear(float delay)
        {
            fxUntil = Time.unscaledTime + delay + 0.4f;
            Visual.anchoredPosition = Vector2.zero;
            Visual.localEulerAngles = Vector3.zero;
            Visual.localScale = Vector3.zero;
            Visual.ScaleTo(1f, 0.4f, Ease.OutBack, null, delay);
        }

        private void Update()
        {
            if (removed) return;
            float now = Time.unscaledTime;
            if (selected || hinted)
            {
                var c = glow.color;
                c.a = 0.6f + 0.4f * Mathf.Sin(now * 8f + phase);
                glow.color = c;
            }
            if (now < fxUntil) return;

            bool lift = selected || (hovered && !IsStone);
            float targetY = selected ? 40f * scale : lift ? 24f * scale : 0f;
            float targetS = selected ? 1.1f : lift ? 1.05f : 1f;
            float targetR = selected ? Mathf.Sin(now * 6f) * 2.5f : 0f;
            float shakeX = 0f;
            float sp = (now - shakeStart) / ShakeDur;
            if (sp >= 0f && sp < 1f) shakeX = 56f * scale * (1 - sp) * Mathf.Sin(sp * Mathf.PI * 8);

            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f);
            var pos = Visual.anchoredPosition;
            float y = Mathf.Lerp(pos.y, targetY, k);
            if (Mathf.Abs(y - targetY) < 0.05f) y = targetY;
            Visual.anchoredPosition = new Vector2(shakeX, y);
            float s = Mathf.Lerp(Visual.localScale.x, targetS, k);
            if (Mathf.Abs(s - targetS) < 0.001f) s = targetS;
            Visual.localScale = new Vector3(s, s, 1f);
            float r = Visual.localEulerAngles.z; if (r > 180f) r -= 360f;
            r = Mathf.Lerp(r, targetR, selected ? 1f : k);
            if (Mathf.Abs(r) < 0.02f && !selected) r = 0f;
            Visual.localEulerAngles = new Vector3(0, 0, r);
        }

        // ------------------------------------------------------------ input

        public void OnPointerEnter(PointerEventData e)
        {
            if (IsStone || removed || Application.isMobilePlatform) return;
            hovered = true;
            if (!selected) AudioFx.Play(Sfx.Hover, 1f + UnityEngine.Random.Range(-0.05f, 0.1f), 0.35f);
        }

        public void OnPointerExit(PointerEventData e)
        {
            hovered = false;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (IsStone || removed) return;
            Haptics.Light();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (removed) return;
            Clicked?.Invoke(this);
        }
    }
}
