using System;
using System.Collections.Generic;
using PicPair.Images;
using PicPair.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PicPair.UI
{
    /// <summary>
    /// The player's photo sets: create, name, rename and delete sets, and add or remove photos in each.
    /// Everything stays on the device.
    /// </summary>
    public sealed class PhotosScreen : ScreenBase
    {
        private RectTransform setList, grid, rightSide, emptyRight;
        private TextMeshProUGUI setName, countText, emptyText;
        private PhotoSet current;
        private Action backAction;

        protected override void Build()
        {
            var back = UIKit.IconButton(Root, "red", "back", 116, GoBack);
            ((RectTransform)back.transform).Place(new Vector2(0, 1), new Vector2(40, -30), new Vector2(116, 122), new Vector2(0, 1));

            var title = UIKit.Img(Root, Art.Ui("ribbon"), "Ribbon", true).rectTransform;
            title.Place(new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(760, 160), new Vector2(0.5f, 1));
            var tt = UIKit.LocText(title, "photos_title", 64, Color.white, Art.TitleMaterial);
            tt.rectTransform.Stretch(150, 150, 16, 44);

            // Left: the list of sets
            var side = UIKit.Panel(Root, "panel", "Sets").rectTransform;
            side.Place(new Vector2(0, 0.5f), new Vector2(40, -80), new Vector2(520, 800), new Vector2(0, 0.5f));
            var head = UIKit.LocText(side, "photo_sets", 44, UIKit.Ink, null, TextAlignmentOptions.Center);
            head.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(440, 60), new Vector2(0.5f, 1));

            var view = UIKit.Rect("ListView", side);
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(30, 230);
            view.offsetMax = new Vector2(-30, -104);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            setList = UIKit.Rect("List", view);
            setList.anchorMin = new Vector2(0, 1);
            setList.anchorMax = new Vector2(1, 1);
            setList.pivot = new Vector2(0.5f, 1);
            setList.offsetMin = setList.offsetMax = Vector2.zero;
            var vl = setList.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 12;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandHeight = false;
            vl.padding = new RectOffset(4, 4, 4, 4);
            setList.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.viewport = view;
            sr.content = setList;
            sr.horizontal = false;
            sr.scrollSensitivity = 40;

            var newSet = UIKit.Button(side, "green", "new_set", "plus", new Vector2(440, 120), NewSet, 44);
            ((RectTransform)newSet.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(440, 120), new Vector2(0.5f, 0));
            var note = UIKit.LocText(side, "photos_info", 26, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.6f)).Body();
            note.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(440, 50), new Vector2(0.5f, 0));

            // Right: the chosen set
            rightSide = UIKit.Rect("Right", Root);
            rightSide.anchorMin = Vector2.zero;
            rightSide.anchorMax = Vector2.one;
            rightSide.offsetMin = new Vector2(600, 40);
            rightSide.offsetMax = new Vector2(-40, -180);

            var namePlate = UIKit.Img(rightSide, Art.Ui("pill_dark"), "NamePlate", true).rectTransform;
            namePlate.anchorMin = new Vector2(0, 1);
            namePlate.anchorMax = new Vector2(1, 1);
            namePlate.pivot = new Vector2(0.5f, 1);
            namePlate.offsetMin = new Vector2(0, -110);
            namePlate.offsetMax = new Vector2(0, 0);
            // Name on top, photo count under it: both fit left of the buttons even on narrow (4:3) screens.
            setName = UIKit.Text(namePlate, "", 46, Color.white, Art.SoftMaterial, TextAlignmentOptions.BottomLeft);
            setName.rectTransform.Stretch(36, 560, 4, 46);
            setName.textWrappingMode = TextWrappingModes.NoWrap;
            setName.overflowMode = TextOverflowModes.Ellipsis;
            countText = UIKit.Text(namePlate, "", 28, UIKit.Gold, Art.SoftMaterial, TextAlignmentOptions.TopLeft);
            countText.rectTransform.Stretch(38, 560, 62, 6);
            var add = UIKit.Button(namePlate, "green", "add_photo", "plus", new Vector2(270, 96), AddPhotos, 34);
            ((RectTransform)add.transform).Place(new Vector2(1, 0.5f), new Vector2(-270, 0), new Vector2(270, 96), new Vector2(1, 0.5f));
            var rename = UIKit.Button(namePlate, "yellow", "rename", null, new Vector2(150, 96), Rename, 32);
            ((RectTransform)rename.transform).Place(new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(150, 96), new Vector2(1, 0.5f));
            var del = UIKit.IconButton(namePlate, "red", "trash", 92, DeleteSet);
            ((RectTransform)del.transform).Place(new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(92, 96), new Vector2(1, 0.5f));

            float gridTop = 130;
            if (!ImagePicker.CanPick && ImagePicker.SupportsImportFolder)
            {
                // Desktop fallback: drop images in a folder, then scan it.
                var open = UIKit.Button(rightSide, "blue", "open_folder", "photo", new Vector2(300, 96), ImagePicker.OpenImportFolder, 30);
                ((RectTransform)open.transform).Place(new Vector2(0, 1), new Vector2(0, -126), new Vector2(300, 96), new Vector2(0, 1));
                var scan = UIKit.Button(rightSide, "yellow", "scan_folder", "retry", new Vector2(300, 96), ScanFolder, 30);
                ((RectTransform)scan.transform).Place(new Vector2(0, 1), new Vector2(316, -126), new Vector2(300, 96), new Vector2(0, 1));
                gridTop = 236;
            }

            var gview = UIKit.Rect("Viewport", rightSide);
            gview.anchorMin = Vector2.zero;
            gview.anchorMax = Vector2.one;
            gview.offsetMin = Vector2.zero;
            gview.offsetMax = new Vector2(0, -gridTop);
            gview.gameObject.AddComponent<RectMask2D>();
            var ghit = gview.gameObject.AddComponent<Image>();
            ghit.color = Color.clear;
            grid = UIKit.Rect("Grid", gview);
            grid.anchorMin = new Vector2(0, 1);
            grid.anchorMax = new Vector2(1, 1);
            grid.pivot = new Vector2(0.5f, 1);
            grid.offsetMin = grid.offsetMax = Vector2.zero;
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(190, 214);
            gl.spacing = new Vector2(22, 22);
            gl.padding = new RectOffset(10, 10, 12, 12);
            gl.childAlignment = TextAnchor.UpperLeft;
            grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var gsr = gview.gameObject.AddComponent<ScrollRect>();
            gsr.viewport = gview;
            gsr.content = grid;
            gsr.horizontal = false;
            gsr.scrollSensitivity = 40;

            var emptyPlate = UIKit.Img(gview, Art.Ui("pill_dark"), "EmptyPlate", true);
            emptyPlate.rectTransform.Place(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(900, 120));
            emptyText = UIKit.LocText(emptyPlate.transform, "photos_empty", 40, Color.white, Art.SoftMaterial);
            emptyText.rectTransform.Stretch(40, 40, 0, 4);

            // Shown instead of the right side when there are no sets yet.
            emptyRight = UIKit.Rect("NoSets", Root);
            emptyRight.anchorMin = Vector2.zero;
            emptyRight.anchorMax = Vector2.one;
            emptyRight.offsetMin = new Vector2(600, 40);
            emptyRight.offsetMax = new Vector2(-40, -180);
            var np = UIKit.Img(emptyRight, Art.Ui("pill_dark"), "Plate", true);
            np.rectTransform.Place(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1000, 120));
            var nt = UIKit.LocText(np.transform, "no_sets", 40, Color.white, Art.SoftMaterial);
            nt.rectTransform.Stretch(40, 40, 0, 4);
            var first = UIKit.Button(emptyRight, "green", "new_set", "plus", new Vector2(480, 140), NewSet, 48);
            ((RectTransform)first.transform).Place(new Vector2(0.5f, 0.6f), new Vector2(0, -170), new Vector2(480, 140));
        }

        protected override void OnShown()
        {
            if (current == null || App.I.Photos.Find(current.Id) == null)
            {
                current = App.I.Photos.Find(SaveSystem.Data.photoSet);
                if (current == null && App.I.Photos.Sets.Count > 0) current = App.I.Photos.Sets[0];
            }
            Refresh();
        }

        public void SetBackAction(Action action) => backAction = action;

        private void GoBack()
        {
            var action = backAction;
            backAction = null;
            if (action != null) action();
            else App.I.Show(App.I.Menu);
        }

        public override void OnBack() => GoBack();

        private void Refresh()
        {
            RefreshList();
            bool has = current != null;
            rightSide.gameObject.SetActive(has);
            emptyRight.gameObject.SetActive(!has);
            for (int i = grid.childCount - 1; i >= 0; i--) Destroy(grid.GetChild(i).gameObject);
            if (!has) return;
            App.I.Photos.ReleaseExcept(current, Game.Pictures.ActiveSet);
            setName.text = current.Name;
            countText.text = Loc.T("photos_count", current.Photos.Count, PhotoStore.MaxPhotos);
            emptyText.transform.parent.gameObject.SetActive(current.Photos.Count == 0);
            for (int i = current.Photos.Count - 1; i >= 0; i--) AddCell(current.Photos[i], current.Photos.Count - 1 - i);
        }

        private void RefreshList()
        {
            for (int i = setList.childCount - 1; i >= 0; i--) Destroy(setList.GetChild(i).gameObject);
            foreach (var set in App.I.Photos.Sets)
            {
                var s = set;
                bool on = s == current;
                var row = UIKit.Button(setList, on ? "yellow" : "white", null, null, new Vector2(440, 100), () =>
                {
                    current = s;
                    Refresh();
                });
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 100;
                var content = row.Visual;
                var n = UIKit.Text(content, s.Name, 36, on ? Color.white : UIKit.Ink, on ? Art.SoftMaterial : null, TextAlignmentOptions.Left);
                n.rectTransform.Stretch(30, 110, 0, 14);
                n.textWrappingMode = TextWrappingModes.NoWrap;
                n.overflowMode = TextOverflowModes.Ellipsis;
                var c = UIKit.Text(content, s.Photos.Count.ToString(), 34, on ? Color.white : new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.6f),
                    on ? Art.SoftMaterial : null, TextAlignmentOptions.Right);
                c.rectTransform.Stretch(0, 30, 0, 14);
                c.rectTransform.anchorMin = new Vector2(1, 0);
                c.rectTransform.offsetMin = new Vector2(-100, 0);
            }
        }

        private void AddCell(Photo photo, int index)
        {
            var cell = UIKit.Rect("Photo", grid);
            var tile = UIKit.Img(cell, Art.Tile("tile_face_photo"), "Tile");
            tile.rectTransform.Stretch();
            var pic = UIKit.Img(cell, PhotoSprites.Get(photo), "Pic");
            pic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 15), new Vector2(150, 150));
            var del = UIKit.IconButton(cell, "red", "trash", 70, () =>
                App.I.Confirm(Loc.T("delete_photo"), () =>
                {
                    App.I.Photos.Delete(photo);
                    Refresh();
                }));
            ((RectTransform)del.transform).Place(new Vector2(1, 1), new Vector2(6, 6), new Vector2(70, 74), new Vector2(1, 1));
            cell.localScale = Vector3.zero;
            cell.ScaleTo(1f, 0.35f, Ease.OutBack, null, Mathf.Min(index, 20) * 0.03f);
        }

        // ------------------------------------------------------------ set actions

        private void NewSet()
        {
            if (!App.I.Photos.CanAddSet) { App.I.Toast(Loc.T("too_many_sets", PhotoStore.MaxSets), UIKit.Coral); return; }
            NameDialog.Open("new_set", Loc.T("photo_set_n", App.I.Photos.Sets.Count + 1), name =>
            {
                current = App.I.Photos.CreateSet(name);
                AudioFx.Play(Sfx.Star);
                Refresh();
            });
        }

        private void Rename()
        {
            if (current == null) return;
            var set = current;
            NameDialog.Open("rename", set.Name, name =>
            {
                App.I.Photos.Rename(set, name);
                Refresh();
            });
        }

        private void DeleteSet()
        {
            if (current == null) return;
            var set = current;
            App.I.Confirm(Loc.T("delete_set", set.Name), () =>
            {
                if (SaveSystem.Data.photoSet == set.Id) { SaveSystem.Data.photoSet = ""; SaveSystem.Save(); }
                App.I.Photos.DeleteSet(set);
                current = App.I.Photos.Sets.Count > 0 ? App.I.Photos.Sets[0] : null;
                Refresh();
            });
        }

        private void AddPhotos()
        {
            if (current == null) return;
            if (!ImagePicker.CanPick)
            {
                App.I.Toast(Loc.T("picker_unavailable"));
                return;
            }
            var set = current;
            ImagePicker.Pick(paths => ImportPaths(set, paths));
        }

        private void ImportPaths(PhotoSet set, List<string> paths)
        {
            if (paths == null || paths.Count == 0) return;
            int added = 0, failed = 0;
            foreach (var p in paths)
            {
                if (set.IsFull) break;
                var tex = ImagePicker.Load(p);
                if (tex == null) { failed++; continue; }
                if (App.I.Photos.Add(set, tex, out _)) added++;
                else failed++;
                Destroy(tex);
            }
            if (added > 0)
            {
                AudioFx.Play(Sfx.Star);
                Haptics.Medium();
                App.I.Toast(Loc.T("photo_added", added));
            }
            if (failed > 0) App.I.Toast(Loc.T("photo_failed"), UIKit.Coral);
            Refresh();
        }

        private void ScanFolder()
        {
            if (current == null) return;
            int added = App.I.Photos.ImportFromFolder(current, ImageUtil.LoadFile, out int failed);
            App.I.Toast(Loc.T("photo_added", added));
            if (failed > 0) App.I.Toast(Loc.T("photo_failed"), UIKit.Coral);
            Refresh();
        }

        /// <summary>Screenshot tour: show a given set.</summary>
        public void DebugShow(PhotoSet set) { current = set; if (isActiveAndEnabled) Refresh(); }
    }
}
