using System.Collections.Generic;
using PicPair.Images;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>Manage the player's own photos that become tiles. Everything stays on the device.</summary>
    public sealed class PhotosScreen : ScreenBase
    {
        private RectTransform grid;
        private TextMeshProUGUI countText, emptyText;
        private ToggleSwitch useToggle;

        protected override void Build()
        {
            var back = UIKit.IconButton(Root, "red", "back", 116, () => App.I.Show(App.I.Menu));
            ((RectTransform)back.transform).Place(new Vector2(0, 1), new Vector2(40, -30), new Vector2(116, 122), new Vector2(0, 1));

            var title = UIKit.Img(Root, Art.Ui("ribbon"), "Ribbon", true).rectTransform;
            title.Place(new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(760, 160), new Vector2(0.5f, 1));
            var tt = UIKit.LocText(title, "photos_title", 64, Color.white, Art.TitleMaterial);
            tt.rectTransform.Stretch(150, 150, 16, 44);

            // Left column: info + actions
            var side = UIKit.Panel(Root, "panel", "Side").rectTransform;
            side.Place(new Vector2(0, 0.5f), new Vector2(40, -80), new Vector2(560, 780), new Vector2(0, 0.5f));
            var info = UIKit.LocText(side, "photos_info", 38, UIKit.Ink);
            info.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(480, 200), new Vector2(0.5f, 1));
            countText = UIKit.Text(side, "", 40, new Color32(224, 75, 91, 255), Art.PlainMaterial);
            countText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(480, 60), new Vector2(0.5f, 1));

            var add = UIKit.Button(side, "green", "add_photo", "plus", new Vector2(460, 140), AddPhotos, 48);
            ((RectTransform)add.transform).Place(new Vector2(0.5f, 1), new Vector2(0, -350), new Vector2(460, 140), new Vector2(0.5f, 1));

            if (!ImagePicker.CanPick && ImagePicker.SupportsImportFolder)
            {
                var open = UIKit.Button(side, "blue", "open_folder", "photo", new Vector2(220, 110), ImagePicker.OpenImportFolder, 30);
                ((RectTransform)open.transform).Place(new Vector2(0.5f, 1), new Vector2(-115, -510), new Vector2(220, 110), new Vector2(0.5f, 1));
                var scan = UIKit.Button(side, "yellow", "scan_folder", "retry", new Vector2(220, 110), ScanFolder, 30);
                ((RectTransform)scan.transform).Place(new Vector2(0.5f, 1), new Vector2(115, -510), new Vector2(220, 110), new Vector2(0.5f, 1));
            }

            var useRow = UIKit.Rect("UseRow", side).Place(new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(480, 110));
            var useLabel = UIKit.LocText(useRow, "use_photos", 36, UIKit.Ink, null, TextAlignmentOptions.Left);
            useLabel.rectTransform.Stretch(0, 170, 0, 0);
            useToggle = ToggleSwitch.Create(useRow, SaveSystem.Data.usePhotos, v => { SaveSystem.Data.usePhotos = v; SaveSystem.Save(); });
            ((RectTransform)useToggle.transform).Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(150, 82), new Vector2(1, 0.5f));

            // Right: grid of photos
            var view = UIKit.Rect("Viewport", Root);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(640, 40);
            view.offsetMax = new Vector2(-40, -190);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            grid = UIKit.Rect("Grid", view);
            grid.anchorMin = new Vector2(0, 1);
            grid.anchorMax = new Vector2(1, 1);
            grid.pivot = new Vector2(0.5f, 1);
            grid.offsetMin = grid.offsetMax = Vector2.zero;
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(210, 236);
            gl.spacing = new Vector2(24, 24);
            gl.padding = new RectOffset(20, 20, 20, 20);
            gl.childAlignment = TextAnchor.UpperLeft;
            var fitter = grid.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.viewport = view;
            sr.content = grid;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 40;

            var emptyPlate = UIKit.Img(view, Art.Ui("pill_dark"), "EmptyPlate", true);
            emptyPlate.rectTransform.Place(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(900, 120));
            emptyText = UIKit.LocText(emptyPlate.transform, "photos_empty", 40, Color.white, Art.SoftMaterial);
            emptyText.rectTransform.Stretch(40, 40, 0, 4);
        }

        protected override void OnShown()
        {
            useToggle.On = SaveSystem.Data.usePhotos;
            Refresh();
        }

        public override void OnBack() => App.I.Show(App.I.Menu);

        private void Refresh()
        {
            for (int i = grid.childCount - 1; i >= 0; i--) Destroy(grid.GetChild(i).gameObject);
            var photos = App.I.Photos.Photos;
            countText.text = Loc.T("photos_count", photos.Count, PhotoStore.MaxPhotos);
            emptyText.transform.parent.gameObject.SetActive(photos.Count == 0);
            for (int i = photos.Count - 1; i >= 0; i--) AddCell(photos[i], photos.Count - 1 - i);
        }

        private void AddCell(Photo photo, int index)
        {
            var cell = UIKit.Rect("Photo", grid);
            var tile = UIKit.Img(cell, Art.Tile("tile_face_photo"), "Tile");
            tile.rectTransform.Stretch();
            var pic = UIKit.Img(cell, PhotoSprites.Get(photo), "Pic");
            pic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 17), new Vector2(166, 166));
            var del = UIKit.IconButton(cell, "red", "trash", 76, () =>
                App.I.Confirm(Loc.T("delete_photo"), () =>
                {
                    App.I.Photos.Delete(photo);
                    Refresh();
                }));
            ((RectTransform)del.transform).Place(new Vector2(1, 1), new Vector2(6, 6), new Vector2(76, 80), new Vector2(1, 1));
            cell.localScale = Vector3.zero;
            cell.ScaleTo(1f, 0.35f, Ease.OutBack, null, Mathf.Min(index, 20) * 0.03f);
        }

        private void AddPhotos()
        {
            if (!ImagePicker.CanPick)
            {
                App.I.Toast(Loc.T("picker_unavailable"));
                return;
            }
            ImagePicker.Pick(paths => ImportPaths(paths));
        }

        private void ImportPaths(List<string> paths)
        {
            if (paths == null || paths.Count == 0) return;
            int added = 0, failed = 0;
            foreach (var p in paths)
            {
                if (App.I.Photos.IsFull) break;
                var tex = ImagePicker.Load(p);
                if (tex == null) { failed++; continue; }
                if (App.I.Photos.Add(tex, out _)) added++;
                else failed++;
                Destroy(tex);
            }
            if (added > 0)
            {
                AudioFx.Play(Sfx.Star);
                Haptics.Medium();
                App.I.Toast(Loc.T("photo_added", added));
                if (!SaveSystem.Data.usePhotos)
                {
                    SaveSystem.Data.usePhotos = true;
                    SaveSystem.Save();
                    useToggle.On = true;
                }
            }
            if (failed > 0) App.I.Toast(Loc.T("photo_failed"), UIKit.Coral);
            Refresh();
        }

        private void ScanFolder()
        {
            int added = App.I.Photos.ImportFromFolder(ImageUtil.LoadFile, out int failed);
            App.I.Toast(Loc.T("photo_added", added));
            if (failed > 0) App.I.Toast(Loc.T("photo_failed"), UIKit.Coral);
            Refresh();
        }
    }
}
