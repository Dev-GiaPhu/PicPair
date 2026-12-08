using System;
using System.Collections.Generic;
using PicPair.Images;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>Before playing: pick the pictures (the built-in animals or one of the player's photo sets).</summary>
    public sealed class SetPickerDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(1560, 900);
        private GameMode mode;
        private RectTransform grid;
        private string chosen;
        private readonly Dictionary<string, Image> cards = new Dictionary<string, Image>();

        public static void Open(GameMode mode)
        {
            var d = Create<SetPickerDialog>();
            d.mode = mode;
            d.Fill();
        }

        protected override void Build()
        {
            Title("choose_set");
            CloseButton();
            var view = UIKit.Rect("Viewport", Body);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(0, 170);
            view.offsetMax = new Vector2(0, -70);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            grid = UIKit.Rect("Grid", view);
            grid.anchorMin = new Vector2(0, 1);
            grid.anchorMax = new Vector2(1, 1);
            grid.pivot = new Vector2(0.5f, 1);
            grid.offsetMin = grid.offsetMax = Vector2.zero;
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(330, 320);
            gl.spacing = new Vector2(28, 28);
            gl.padding = new RectOffset(16, 16, 14, 14);
            gl.childAlignment = TextAnchor.UpperCenter;
            var fit = grid.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.viewport = view;
            sr.content = grid;
            sr.horizontal = false;
            sr.scrollSensitivity = 40;

            var manage = UIKit.Button(Body, "purple", "manage_sets", "photo", new Vector2(460, 130), () =>
            {
                Close();
                App.I.Show(App.I.PhotosPage);
            }, 40);
            ((RectTransform)manage.transform).Place(new Vector2(0.5f, 0), new Vector2(-260, 20), new Vector2(460, 130), new Vector2(0.5f, 0));
            var play = UIKit.Button(Body, "green", "play", "play", new Vector2(460, 130), Play, 56);
            ((RectTransform)play.transform).Place(new Vector2(0.5f, 0), new Vector2(260, 20), new Vector2(460, 130), new Vector2(0.5f, 0));
            play.transform.Punch(0.08f, 0.6f);
        }

        private void Fill()
        {
            chosen = SaveSystem.Data.photoSet ?? "";
            if (chosen != "" && App.I.Photos.Find(chosen) == null) chosen = "";
            AddCard("", Loc.T("animals"), Loc.T("n_pictures", Art.Creatures.Count), null);
            foreach (var set in App.I.Photos.Sets)
                AddCard(set.Id, set.Name, set.Photos.Count == 0 ? Loc.T("set_empty") : Loc.T("n_photos", set.Photos.Count), set);
            Highlight();
        }

        private void AddCard(string id, string name, string sub, PhotoSet set)
        {
            var root = UIKit.Rect("Card", grid);
            var bg = UIKit.Img(root, Art.Ui("card_white"), "BG", true, null, true);
            bg.rectTransform.Stretch();
            bg.pixelsPerUnitMultiplier = 1.4f;
            cards[id] = bg;

            // 2x2 thumbnails
            var thumbs = new List<Sprite>();
            if (set == null) for (int i = 0; i < 4 && i < Art.Creatures.Count; i++) thumbs.Add(Art.Creatures[i * 9 % Art.Creatures.Count]);
            else for (int i = 0; i < 4 && i < set.Photos.Count; i++) thumbs.Add(PhotoSprites.Get(set.Photos[i]));
            for (int i = 0; i < 4; i++)
            {
                var pos = new Vector2(-56 + (i % 2) * 112, 96 - (i / 2) * 100);
                if (i < thumbs.Count && thumbs[i] != null)
                {
                    var tile = UIKit.Img(root, Art.Tile(set == null ? "tile_base" : "tile_face_photo"), "T");
                    tile.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(96, 108));
                    var ic = UIKit.Img(tile.transform, thumbs[i], "Pic");
                    ic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 7), set == null ? new Vector2(90, 90) : new Vector2(78, 78));
                }
                else
                {
                    var slot = UIKit.Img(root, Art.Ui("circle"), "Empty", false, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.12f));
                    slot.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(70, 70));
                }
            }
            var title = UIKit.Text(root, name, 36, UIKit.Ink, null, TextAlignmentOptions.Center);
            title.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 48));
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            var subT = UIKit.Text(root, sub, 26, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.6f)).Body();
            subT.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(300, 36));

            var btn = root.gameObject.AddComponent<PicButton>();
            btn.Visual = bg.rectTransform;
            btn.OnClick = () =>
            {
                chosen = id;
                Highlight();
            };
        }

        private void Highlight()
        {
            foreach (var kv in cards)
            {
                bool on = kv.Key == chosen;
                kv.Value.color = on ? new Color(1f, 0.93f, 0.55f) : Color.white;
                var check = kv.Value.transform.parent.Find("Check");
                if (on && check == null)
                {
                    var c = UIKit.Img(kv.Value.transform.parent, Art.Ui("circle"), "Check", false, UIKit.Mint);
                    c.rectTransform.Place(new Vector2(1, 1), new Vector2(-8, -8), new Vector2(64, 64), new Vector2(1, 1));
                    var ic = UIKit.Img(c.transform, Art.Icon("check"), "Icon");
                    ic.rectTransform.Stretch(10, 10, 10, 12);
                    c.transform.localScale = Vector3.zero;
                    c.transform.ScaleTo(1f, 0.3f, Ease.OutBack);
                }
                else if (!on && check != null) Destroy(check.gameObject);
            }
        }

        private void Play()
        {
            SaveSystem.Data.photoSet = chosen;
            SaveSystem.Save();
            Close();
            App.I.OpenLevel(mode, Mathf.Max(1, SaveSystem.Data.Of(mode).unlocked));
        }
    }

    /// <summary>Type a name (new photo set or rename).</summary>
    public sealed class NameDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(980, 560);
        private TMP_InputField input;
        private Action<string> onDone;
        private TextMeshProUGUI titleText;

        public static NameDialog Open(string titleKey, string initial, Action<string> done)
        {
            var d = Create<NameDialog>();
            d.Title(titleKey);
            d.input.text = initial ?? "";
            d.onDone = done;
            d.input.Select();
            d.input.ActivateInputField();
            return d;
        }

        protected override void Build()
        {
            var field = UIKit.Img(Body, Art.Ui("card_white"), "Field", true, new Color(0.95f, 0.95f, 1f), true);
            field.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(760, 120), new Vector2(0.5f, 1));
            var area = UIKit.Rect("TextArea", field.transform).Stretch(30, 30, 10, 22);
            area.gameObject.AddComponent<RectMask2D>();
            var text = UIKit.Text(area, "", 50, UIKit.Ink, null, TextAlignmentOptions.Left);
            text.rectTransform.Stretch();
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var placeholder = UIKit.LocText(area, "name_hint", 46, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.35f), null, TextAlignmentOptions.Left);
            placeholder.rectTransform.Stretch();
            placeholder.enableAutoSizing = false;

            input = field.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 24;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.fontAsset = Art.Font;
            input.pointSize = 50;
            input.caretColor = UIKit.Ink;
            input.customCaretColor = true;
            input.caretWidth = 4;
            input.onSubmit.AddListener(_ => Done());

            var cancel = UIKit.Button(Body, "red", "no", "close", new Vector2(320, 120), Close, 44);
            ((RectTransform)cancel.transform).Place(new Vector2(0.5f, 0), new Vector2(-180, 40), new Vector2(320, 120), new Vector2(0.5f, 0));
            var ok = UIKit.Button(Body, "green", "ok", "check", new Vector2(320, 120), Done, 44);
            ((RectTransform)ok.transform).Place(new Vector2(0.5f, 0), new Vector2(180, 40), new Vector2(320, 120), new Vector2(0.5f, 0));
        }

        private void Done()
        {
            var name = PhotoStore.CleanName(input.text);
            if (name == "?") { input.transform.Punch(0.08f, 0.3f); AudioFx.Play(Sfx.Error, 1.2f); return; }
            var cb = onDone;
            onDone = null;
            Close();
            cb?.Invoke(name);
        }
    }
}
