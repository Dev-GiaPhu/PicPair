using System;
using PicPair.Core;
using PicPair.Services;
using PicPair.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PicPair.Game
{
    /// <summary>One chunky tile on the board: base block, picture, lock overlay and glow.</summary>
    public sealed class TileView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler
    {
        // Tile sprite geometry (see ArtGenerator): 232x264 canvas, face 192 wide centred 20px above canvas centre.
        public const float SpriteW = 232f, SpriteH = 264f, FaceW = 202f, FaceLift = 20f;
        /// <summary>Picture size on the tile face (animal art has ~10% margin built in; photos have none).</summary>
        public const float IconSize = 184f, PhotoSize = 162f;

        public Cell Cell;
        public int Type;
        public bool IsStone;
        public bool Frozen { get; private set; }
        public RectTransform Rt { get; private set; }
        public RectTransform Visual { get; private set; }
        public Action<TileView> Clicked;

        private Image glow, baseImg, icon, lockImg;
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
            t.lockImg = UIKit.Img(t.Visual, Art.Tile("tile_lock"), "Lock");
            t.lockImg.rectTransform.Stretch();
            t.lockImg.gameObject.SetActive(false);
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
            float size = (isPhoto ? PhotoSize : IconSize) * scale;
            icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, FaceLift * scale), new Vector2(size, size));
            baseImg.sprite = Art.Tile(IsStone ? "tile_stone" : (isPhoto ? "tile_face_photo" : "tile_base"));
        }

        /// <summary>Pair mode: a locked tile (padlock and chain, picture still visible) can't be picked until a
        /// pair right next to it is matched.</summary>
        public void SetFrozen(bool frozen, bool animate)
        {
            Frozen = frozen;
            SetLock(frozen ? 1 : 0, animate);
        }

        public int Locks { get; private set; }
        public Image LockImage => lockImg;

        /// <summary>Shows 0, 1 or 2 locks. With animate, losing a lock pops it off with a burst.</summary>
        public void SetLock(int layers, bool animate)
        {
            int was = Locks;
            Locks = Mathf.Max(0, layers);
            Tween.Kill(lockImg.rectTransform);
            Tween.Kill(lockImg);
            if (Locks > 0)
            {
                lockImg.gameObject.SetActive(true);
                lockImg.sprite = Art.Tile(Locks >= 2 ? "tile_lock2" : "tile_lock");
                lockImg.color = Color.white;
                lockImg.rectTransform.localScale = Vector3.one;
                if (animate && was > Locks)
                {
                    // one of two locks breaks: gold sparks and a little jolt
                    AudioFx.Play(Sfx.Pop, 1.5f);
                    Fx.Burst(Rt, new Color(1f, 0.82f, 0.35f), 10, 420f, 30f);
                    lockImg.rectTransform.localScale = Vector3.one * 1.18f;
                    lockImg.rectTransform.ScaleTo(1f, 0.3f, Ease.OutBack);
                }
            }
            else if (was > 0 && animate)
            {
                AudioFx.Play(Sfx.Star, UnityEngine.Random.Range(1.5f, 1.7f), 0.8f);
                Fx.Burst(Rt, new Color(0.85f, 0.88f, 0.95f), 12, 480f, 34f);
                lockImg.rectTransform.ScaleTo(1.3f, 0.25f, Ease.OutQuad);
                lockImg.ColorTo(new Color(1, 1, 1, 0), 0.25f, Ease.OutQuad, () => { if (lockImg) lockImg.gameObject.SetActive(false); });
            }
            else lockImg.gameObject.SetActive(false);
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
        public void PlayRemove(Color burst, Action done, float fxScale = 1f, int fxCount = 16)
        {
            removed = true;
            Clicked = null;
            glow.color = new Color(1, 1, 1, 0.9f);
            Fx.Burst(Rt, burst, fxCount, 750f * Mathf.Sqrt(fxScale), 48f * scale * 4 * fxScale);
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

        // ------------------------------------------------------------ swap-mode specials

        private RectTransform specialUnder, specialOver;
        private Image specialGlow;
        public M3Special Special { get; private set; }

        /// <summary>Marks a swap-mode special piece: line clearer (arrows), bomb (glow + ring) or rainbow (star).</summary>
        public void SetSpecial(M3Special s)
        {
            Special = s;
            if (specialUnder != null) Destroy(specialUnder.gameObject);
            if (specialOver != null) Destroy(specialOver.gameObject);
            specialUnder = specialOver = null;
            specialGlow = null;
            if (s == M3Special.None) return;

            float face = FaceW * scale;
            var centre = new Vector2(0, FaceLift * scale);
            specialUnder = UIKit.Rect("SpecialUnder", Visual).Place(new Vector2(0.5f, 0.5f), centre, new Vector2(face, face));
            specialUnder.SetSiblingIndex(baseImg.transform.GetSiblingIndex() + 1);
            specialOver = UIKit.Rect("SpecialOver", Visual).Place(new Vector2(0.5f, 0.5f), centre, new Vector2(face, face));
            specialOver.SetSiblingIndex(icon.transform.GetSiblingIndex() + 1);

            switch (s)
            {
                case M3Special.LineH:
                case M3Special.LineV:
                {
                    // A bright band across the tile with big arrows at both ends: "clears this whole line".
                    var stripe = UIKit.Img(specialUnder, Art.Ui("white"), "Stripe", false, new Color(1f, 0.66f, 0.12f, 0.85f));
                    stripe.preserveAspect = false;
                    stripe.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(face * 0.98f, face * 0.3f));
                    var core = UIKit.Img(specialUnder, Art.Ui("white"), "Core", false, new Color(1f, 1f, 0.85f, 0.95f));
                    core.preserveAspect = false;
                    core.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(face * 0.98f, face * 0.08f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var arrow = UIKit.Img(specialOver, Art.Icon("back"), side < 0 ? "ArrowL" : "ArrowR", false, new Color(1f, 0.93f, 0.55f));
                        arrow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(side * face * 0.36f, 0), new Vector2(face * 0.4f, face * 0.4f));
                        arrow.rectTransform.localEulerAngles = new Vector3(0, 0, side < 0 ? 0 : 180);
                    }
                    if (s == M3Special.LineV) { specialUnder.localEulerAngles = specialOver.localEulerAngles = new Vector3(0, 0, 90); }
                    break;
                }
                case M3Special.Bomb:
                {
                    // Orange heat glow, a ring and a bomb badge in the corner: "blasts the 3x3 around it".
                    specialGlow = UIKit.Img(specialUnder, Art.Fx("glow"), "Glow", false, new Color(1f, 0.5f, 0.15f, 0.95f));
                    specialGlow.rectTransform.Stretch(-face * 0.12f, -face * 0.12f, -face * 0.12f, -face * 0.12f);
                    var ring = UIKit.Img(specialOver, Art.Ui("ring"), "Ring", false, new Color(1f, 0.62f, 0.2f, 1f));
                    ring.rectTransform.Stretch(face * 0.02f, face * 0.02f, face * 0.02f, face * 0.02f);
                    var bomb = UIKit.Img(specialOver, Art.Icon("bomb"), "Bomb");
                    bomb.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(face * 0.3f, -face * 0.28f), new Vector2(face * 0.52f, face * 0.52f));
                    break;
                }
                case M3Special.Rainbow:
                {
                    // A star with a ring of rainbow dots spinning around it: "clears every tile of one picture".
                    specialGlow = UIKit.Img(specialUnder, Art.Fx("glow"), "Glow", false, Color.white);
                    specialGlow.rectTransform.Stretch(-face * 0.15f, -face * 0.15f, -face * 0.15f, -face * 0.15f);
                    var orbit = UIKit.Rect("Orbit", specialUnder).Stretch();
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i / 7f * Mathf.PI * 2;
                        var dot = UIKit.Img(orbit, Art.Fx("dot"), "Dot", false, Color.HSVToRGB(i / 7f, 0.75f, 1f));
                        dot.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * face * 0.4f, Vector2.one * face * 0.2f);
                    }
                    var star = UIKit.Img(specialOver, Art.Ui("star_full"), "Star");
                    star.rectTransform.Stretch(face * 0.16f, face * 0.16f, face * 0.16f, face * 0.16f);
                    icon.gameObject.SetActive(false);
                    break;
                }
            }
        }

        private void AnimateSpecial(float now)
        {
            if (Special == M3Special.None || specialOver == null) return;
            switch (Special)
            {
                case M3Special.LineH:
                case M3Special.LineV:
                {
                    // arrows keep pushing outwards along the line
                    float face = FaceW * scale;
                    float k = Mathf.Repeat(now * 1.6f + phase, 1f);
                    float off = face * (0.3f + 0.1f * k);
                    for (int i = 0; i < specialOver.childCount; i++)
                    {
                        var a = (RectTransform)specialOver.GetChild(i);
                        float side = a.name == "ArrowL" ? -1f : 1f;
                        a.anchoredPosition = new Vector2(side * off, 0);
                    }
                    break;
                }
                case M3Special.Bomb:
                    if (specialGlow != null) specialGlow.rectTransform.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(now * 7f + phase));
                    break;
                case M3Special.Rainbow:
                    if (specialGlow != null) specialGlow.color = Color.HSVToRGB(Mathf.Repeat(now * 0.5f + phase, 1f), 0.6f, 1f);
                    specialOver.localEulerAngles = new Vector3(0, 0, now * 60f);
                    if (specialUnder != null && specialUnder.childCount > 1) specialUnder.GetChild(1).localEulerAngles = new Vector3(0, 0, -now * 120f);
                    break;
            }
        }

        private void Update()
        {
            if (removed) return;
            float now = Time.unscaledTime;
            AnimateSpecial(now);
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
