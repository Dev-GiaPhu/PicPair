using System;
using System.Collections;
using System.Collections.Generic;
using PicPair.Game;
using PicPair.Images;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>Before playing: pick an independent built-in art pack or one of the player's photo sets.</summary>
    public sealed class SetPickerDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(1560, 900);
        private GameMode mode;
        private RectTransform grid;
        private string chosen;
        private readonly Dictionary<string, Image> cards = new Dictionary<string, Image>();

        public static void Open(GameMode mode, string preferredSet = null)
        {
            var d = Create<SetPickerDialog>();
            d.mode = mode;
            d.Fill(preferredSet);
        }

        private void OnEnable() => Pictures.InstalledPacksChanged += RefreshInstalledPacks;
        private void OnDisable() => Pictures.InstalledPacksChanged -= RefreshInstalledPacks;

        private void RefreshInstalledPacks()
        {
            if (grid == null || !isActiveAndEnabled) return;
            string keep = chosen;
            for (int i = grid.childCount - 1; i >= 0; i--) Destroy(grid.GetChild(i).gameObject);
            cards.Clear();
            Fill(keep);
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
                GameMode returnMode = mode;
                string returnSet = chosen;
                ScreenBase returnScreen = App.I.CurrentScreen;
                App.I.PhotosPage.SetBackAction(() =>
                {
                    App.I.Show(returnScreen ?? App.I.Menu);
                    SetPickerDialog.Open(returnMode, returnSet);
                });
                Close();
                App.I.Show(App.I.PhotosPage);
            }, 40);
            ((RectTransform)manage.transform).Place(new Vector2(0.5f, 0), new Vector2(-260, 20), new Vector2(460, 130), new Vector2(0.5f, 0));
            var play = UIKit.Button(Body, "green", "play", "play", new Vector2(460, 130), Play, 56);
            ((RectTransform)play.transform).Place(new Vector2(0.5f, 0), new Vector2(260, 20), new Vector2(460, 130), new Vector2(0.5f, 0));
            play.transform.Punch(0.08f, 0.6f);
        }

        private void Fill(string preferredSet = null)
        {
            chosen = preferredSet ?? SaveSystem.Data.photoSet ?? "";
            if (chosen != "" && chosen != Pictures.PokemonSetId && chosen != Pictures.StorybookSetId && chosen != Pictures.FoodPixelSetId && !Pictures.HasInstalledPack(chosen) && App.I.Photos.Find(chosen) == null) chosen = "";
            AddCard("", Loc.T("animals"), Loc.T("n_pictures", Art.Creatures.Count), null);
            AddCard(Pictures.PokemonSetId, Loc.T("pokemon_classic"), Loc.T("n_pictures", Art.Pokemon.Count), null);
            AddCard(Pictures.StorybookSetId, Loc.T("storybook_illustrated"), Loc.T("n_pictures", Art.Storybook.Count), null);
            AddCard(Pictures.FoodPixelSetId, Loc.T("food_pixel"), Loc.T("n_pictures", Art.FoodPixel.Count), null);
            foreach (var pack in Pictures.InstalledPacks)
                AddCard(pack.Id, pack.Name, Loc.T("n_pictures", pack.Sprites.Count), null, pack.Sprites);
            foreach (var set in App.I.Photos.Sets)
                AddCard(set.Id, set.Name, set.Photos.Count == 0 ? Loc.T("set_empty") : Loc.T("n_photos", set.Photos.Count), set);
            AddExpansionPackCard();
            Highlight();
        }

        private void AddCard(string id, string name, string sub, PhotoSet set, IReadOnlyList<Sprite> packPreview = null)
        {
            var root = UIKit.Rect("Card", grid);
            var bg = UIKit.Img(root, Art.Ui("card_white"), "BG", true, null, true);
            bg.rectTransform.Stretch();
            bg.pixelsPerUnitMultiplier = 1.4f;
            cards[id] = bg;

            // 2x2 thumbnails
            var thumbs = new List<Sprite>();
            if (set == null)
            {
                var builtIn = packPreview ?? (id == Pictures.PokemonSetId ? Art.Pokemon : id == Pictures.StorybookSetId ? Art.Storybook : id == Pictures.FoodPixelSetId ? Art.FoodPixel : Art.Creatures);
                for (int i = 0; i < 4 && i < builtIn.Count; i++) thumbs.Add(builtIn[i * 9 % builtIn.Count]);
            }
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

        private void AddExpansionPackCard()
        {
            var root = UIKit.Rect("ExpansionPacks", grid);
            var bg = UIKit.Img(root, Art.Ui("card_white"), "BG", true, new Color32(235, 244, 255, 255), true);
            bg.rectTransform.Stretch();
            bg.pixelsPerUnitMultiplier = 1.4f;
            var circle = UIKit.Img(root, Art.Ui("circle"), "IconCircle", false, new Color32(207, 225, 255, 255));
            circle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(112, 112));
            var plus = UIKit.Img(circle.transform, Art.Icon("plus"), "Plus");
            plus.rectTransform.Stretch(14, 14, 14, 14);
            var title = UIKit.LocText(root, "expansion_packs", 32, UIKit.Ink, null, TextAlignmentOptions.Center);
            title.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 88), new Vector2(300, 46));
            title.textWrappingMode = TextWrappingModes.NoWrap;
            var sub = UIKit.LocText(root, "browse_expansion_packs", 20, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.62f), null, TextAlignmentOptions.Center).Body();
            sub.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(300, 38));
            var button = root.gameObject.AddComponent<PicButton>();
            button.Visual = bg.rectTransform;
            var selectedMode = mode;
            var selectedSet = chosen;
            button.OnClick = () => DownloadPacksDialog.Open(() =>
            {
                Close();
                Tween.Delay(0.22f, () => SetPickerDialog.Open(selectedMode, selectedSet));
            });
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

    /// <summary>Browses optional image expansion packs from the repository catalog.</summary>
    public sealed class DownloadPacksDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(1280, 900);
        private RectTransform grid;
        private ScrollRect packScroll;
        private TextMeshProUGUI status;
        private Action returnToPicker;
        private readonly List<Texture2D> previewTextures = new List<Texture2D>();
        private readonly Dictionary<string, PackCardView> packCards = new Dictionary<string, PackCardView>(StringComparer.OrdinalIgnoreCase);
        private GameObject retryButton;
        private int catalogRequestId;

        private sealed class PackCardView
        {
            public RemotePicturePackEntry Pack;
            public PicButton Button;
            public Image ButtonBackground, ButtonIcon;
            public TextMeshProUGUI ButtonLabel;
            public Coroutine Spinner;
        }

        public static void Open(Action onReturnToPicker)
        {
            var dialog = Create<DownloadPacksDialog>();
            dialog.returnToPicker = onReturnToPicker;
            dialog.LoadCatalog();
        }

        private void OnEnable()
        {
            if (App.I != null) App.I.PicturePackDownloadStateChanged += OnPicturePackDownloadStateChanged;
        }

        private void OnDisable()
        {
            if (App.I != null) App.I.PicturePackDownloadStateChanged -= OnPicturePackDownloadStateChanged;
        }

        private void OnPicturePackDownloadStateChanged(string id)
        {
            // Refresh only this card. Re-fetching the catalog here reset the ScrollRect to the
            // top whenever any download started or finished, making packs appear to jump.
            if (this != null && isActiveAndEnabled && packCards.TryGetValue(id, out var card))
            {
                float scrollPosition = packScroll != null ? packScroll.verticalNormalizedPosition : 1f;
                RefreshPackCard(card);
                // Keep the reader on the same row even if Unity recalculates the masked
                // content after the button label/icon changes.
                StartCoroutine(RestorePackListPosition(scrollPosition));
            }
        }

        private IEnumerator RestorePackListPosition(float position)
        {
            yield return null;
            if (packScroll == null || !isActiveAndEnabled) yield break;
            Canvas.ForceUpdateCanvases();
            packScroll.verticalNormalizedPosition = position;
        }

        protected override void Build()
        {
            Title("expansion_packs");
            CloseButton();
            status = UIKit.LocText(Body, "expansion_packs_loading", 34, UIKit.Ink, null, TextAlignmentOptions.Center).Body();
            status.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -35), new Vector2(900, 52), new Vector2(0.5f, 1));
            var retry = UIKit.Button(Body, "yellow", "pack_retry", "retry", new Vector2(300, 84), LoadCatalog, 34);
            ((RectTransform)retry.transform).Place(new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(300, 84), new Vector2(0.5f, 1));
            retry.gameObject.SetActive(false);
            retryButton = retry.gameObject;
            var view = UIKit.Rect("Viewport", Body);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(0, 12);
            view.offsetMax = new Vector2(0, -100);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            grid = UIKit.Rect("Grid", view);
            grid.anchorMin = new Vector2(0, 1);
            grid.anchorMax = new Vector2(1, 1);
            grid.pivot = new Vector2(0.5f, 1);
            grid.offsetMin = grid.offsetMax = Vector2.zero;
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(1180, 300);
            layout.spacing = new Vector2(16, 16);
            layout.padding = new RectOffset(4, 4, 8, 8);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 1;
            grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            packScroll = view.gameObject.AddComponent<ScrollRect>();
            packScroll.viewport = view;
            packScroll.content = grid;
            packScroll.horizontal = false;
            packScroll.scrollSensitivity = 40;
        }

        private void LoadCatalog()
        {
            int requestId = ++catalogRequestId;
            if (retryButton != null) retryButton.SetActive(false);
            status.text = Loc.T("expansion_packs_loading");
            packCards.Clear();
            for (int i = grid.childCount - 1; i >= 0; i--) Destroy(grid.GetChild(i).gameObject);
            foreach (var texture in previewTextures) if (texture != null) Destroy(texture);
            previewTextures.Clear();
            App.I.FetchPicturePackCatalog((catalog, error) =>
            {
                if (this == null || requestId != catalogRequestId) return;
                if (!string.IsNullOrEmpty(error))
                {
                    status.text = Loc.T("expansion_packs_error");
                    if (retryButton != null) retryButton.SetActive(true);
                    Debug.LogWarning("[PicPair] Could not load expansion pack catalog: " + error);
                    return;
                }
                if (catalog.packs.Length == 0)
                {
                    status.text = Loc.T("expansion_packs_empty");
                    return;
                }
                status.text = "";
                foreach (var pack in catalog.packs) AddPackCard(pack);
            });
        }

        private void AddPackCard(RemotePicturePackEntry pack)
        {
            var root = UIKit.Rect("Pack_" + pack.id, grid);
            var bg = UIKit.Img(root, Art.Ui("card_white"), "BG", true, null, true);
            bg.rectTransform.Stretch();
            bg.pixelsPerUnitMultiplier = 1.4f;
            var previewFrame = UIKit.Img(root, Art.Ui("card_white"), "PreviewFrame", true, new Color32(218, 231, 250, 255), true);
            previewFrame.rectTransform.Place(new Vector2(0, 1), new Vector2(20, -20), new Vector2(260, 260), new Vector2(0, 1));
            previewFrame.pixelsPerUnitMultiplier = 1.4f;
            var previewViewport = UIKit.Rect("PreviewViewport", previewFrame.transform).Stretch(18, 18, 18, 18);
            previewViewport.gameObject.AddComponent<RectMask2D>();
            var previewImage = UIKit.Rect("PreviewImage", previewViewport).Stretch().gameObject.AddComponent<RawImage>();
            previewImage.color = Color.white;
            previewImage.raycastTarget = false;
            var aspect = previewImage.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;

            var previewMark = UIKit.Img(root, Art.Icon("photo"), "PreviewPlaceholder", false, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.28f));
            previewMark.rectTransform.Place(new Vector2(0, 1), new Vector2(82, -82), new Vector2(136, 136), new Vector2(0, 1));
            string name = Loc.Current == Lang.Vi ? pack.nameVi : pack.nameEn;
            string description = Loc.Current == Lang.Vi ? pack.descriptionVi : pack.descriptionEn;
            var title = UIKit.Text(root, string.IsNullOrWhiteSpace(name) ? pack.id : name, 48, UIKit.Ink, null, TextAlignmentOptions.Left);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(310, -24), new Vector2(780, 68), new Vector2(0, 1));
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            var descriptionText = UIKit.Text(root, string.IsNullOrWhiteSpace(description) ? "" : description, 30, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.72f), null, TextAlignmentOptions.TopLeft).Body();
            descriptionText.rectTransform.Place(new Vector2(0, 1), new Vector2(310, -110), new Vector2(810, 112), new Vector2(0, 1));
            descriptionText.textWrappingMode = TextWrappingModes.Normal;
            var version = UIKit.Text(root, string.IsNullOrWhiteSpace(pack.version) ? "" : "v" + pack.version, 24, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.62f), null, TextAlignmentOptions.Left);
            version.rectTransform.Place(new Vector2(0, 0), new Vector2(310, 22), new Vector2(200, 34), new Vector2(0, 0));
            bool isInstalled = Pictures.HasInstalledPack(pack.id);
            var button = UIKit.Button(root, isInstalled ? "red" : "green", isInstalled ? "pack_remove" : "pack_download", isInstalled ? "trash" : "plus", new Vector2(250, 88), null, 32);
            ((RectTransform)button.transform).Place(new Vector2(1, 0), new Vector2(-18, 18), new Vector2(250, 88), new Vector2(1, 0));
            var card = new PackCardView
            {
                Pack = pack,
                Button = button,
                ButtonBackground = button.Visual.GetComponent<Image>(),
                ButtonIcon = button.Visual.Find("Content/Icon")?.GetComponent<Image>(),
                ButtonLabel = button.GetComponentInChildren<TextMeshProUGUI>()
            };
            packCards[pack.id] = card;
            RefreshPackCard(card);

            App.I.FetchPicturePackPreview(pack, texture =>
            {
                if (this == null || previewImage == null || texture == null)
                {
                    if (texture != null) Destroy(texture);
                    return;
                }
                previewTextures.Add(texture);
                previewImage.texture = texture;
                aspect.aspectRatio = texture.height == 0 ? 1f : (float)texture.width / texture.height;
                previewMark.gameObject.SetActive(false);
            });
        }

        private void RefreshPackCard(PackCardView card)
        {
            if (card == null || card.Button == null) return;
            string id = card.Pack.id;
            bool isInstalled = Pictures.HasInstalledPack(id);
            bool isDownloading = App.I.IsPicturePackDownloading(id);
            string style = isInstalled ? "red" : isDownloading ? "yellow" : "green";
            string key = isInstalled ? "pack_remove" : isDownloading ? "pack_downloading" : "pack_download";
            if (card.ButtonBackground != null) card.ButtonBackground.sprite = Art.Ui("button_" + style);
            if (card.ButtonIcon != null)
            {
                card.ButtonIcon.sprite = Art.Icon(isInstalled ? "trash" : isDownloading ? "retry" : "plus");
                card.ButtonIcon.rectTransform.localEulerAngles = Vector3.zero;
            }
            if (card.Spinner != null)
            {
                StopCoroutine(card.Spinner);
                card.Spinner = null;
            }
            if (isDownloading && card.ButtonIcon != null) card.Spinner = StartCoroutine(SpinDownloadIcon(card.ButtonIcon.rectTransform));
            if (card.ButtonLabel != null)
            {
                var locLabel = card.ButtonLabel.GetComponent<LocLabel>();
                if (locLabel != null) locLabel.Key = key;
                card.ButtonLabel.text = Loc.T(key);
            }
            card.Button.Interactable = !isDownloading;
            if (isDownloading)
            {
                card.Button.OnClick = null;
                // PicButton dims disabled controls. Keep the animated retry glyph and
                // "Downloading…" label at full contrast while still rejecting clicks.
                var canvasGroup = card.Button.GetComponent<CanvasGroup>();
                if (canvasGroup != null) canvasGroup.alpha = 1f;
            }
            else if (isInstalled)
            {
                card.Button.OnClick = () => App.I.Confirm(Loc.T("remove_pack_confirm", LocalizedPackName(card.Pack)), () =>
                {
                    if (!Pictures.RemoveInstalledPack(id))
                    {
                        status.text = Loc.T("pack_remove_error");
                        return;
                    }
                    Close();
                    Tween.Delay(0.22f, () => returnToPicker?.Invoke());
                });
            }
            else card.Button.OnClick = () => StartPackDownload(card);
        }

        private static string LocalizedPackName(RemotePicturePackEntry pack) =>
            Loc.Current == Lang.Vi ? (string.IsNullOrWhiteSpace(pack.nameVi) ? pack.id : pack.nameVi) :
            (string.IsNullOrWhiteSpace(pack.nameEn) ? pack.id : pack.nameEn);

        private void StartPackDownload(PackCardView card)
        {
            if (App.I.IsPicturePackDownloading(card.Pack.id)) return;
            App.I.DownloadPicturePack(card.Pack, error =>
            {
                if (this == null || string.IsNullOrEmpty(error)) return;
                Debug.LogWarning("[PicPair] Expansion pack download failed: " + error);
                status.text = Loc.T("pack_download_error");
            });
        }

        private IEnumerator SpinDownloadIcon(RectTransform icon)
        {
            while (icon != null)
            {
                icon.Rotate(0, 0, -260f * Time.unscaledDeltaTime);
                yield return null;
            }
        }

        private void OnDestroy()
        {
            foreach (var texture in previewTextures) if (texture != null) Destroy(texture);
            previewTextures.Clear();
        }
    }

    /// <summary>Ask what to do with an unfinished Pair game immediately after choosing that mode.</summary>
    public sealed class ContinueRunDialog : Dialog
    {
        protected override Vector2 Size => new Vector2(1040, 600);
        private GameMode mode;

        public static void Open(GameMode mode)
        {
            var dialog = Create<ContinueRunDialog>();
            dialog.mode = mode;
            dialog.Dismissable = false;
        }

        protected override void Build()
        {
            Title("continue_question");
            var message = UIKit.LocText(Body, "continue_prompt", 42, UIKit.Ink, null, TextAlignmentOptions.Center);
            message.rectTransform.Stretch(20, 20, 90, 210);
            message.Body();

            var resume = UIKit.Button(Body, "green", "resume", "play", new Vector2(340, 120), Continue, 38);
            ((RectTransform)resume.transform).Place(new Vector2(0.5f, 0), new Vector2(205, 52), new Vector2(340, 120));
            var fresh = UIKit.Button(Body, "purple", "new_game", "shuffle", new Vector2(340, 120), NewGame, 38);
            ((RectTransform)fresh.transform).Place(new Vector2(0.5f, 0), new Vector2(-205, 52), new Vector2(340, 120));
        }

        private void Continue()
        {
            Close();
            App.I.ResumePairRun();
        }

        private void NewGame()
        {
            Close();
            SetPickerDialog.Open(mode);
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
