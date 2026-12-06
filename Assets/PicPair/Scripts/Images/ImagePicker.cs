using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PicPair.Images
{
    /// <summary>
    /// Platform image picking:
    ///  - Editor: EditorUtility file panel.
    ///  - Windows build: native comdlg32 dialog (multi-select).
    ///  - Android / iOS: NativeGallery plugin (define PICPAIR_NATIVEGALLERY is set automatically by the asmdef when installed).
    ///  - macOS / Linux build: no native dialog; players drop images into the import folder and press "Quét thư mục".
    /// </summary>
    public static class ImagePicker
    {
        public static bool CanPick
        {
            get
            {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
                return true;
#elif (UNITY_ANDROID || UNITY_IOS) && PICPAIR_NATIVEGALLERY
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>Desktop platforms also support importing from a folder.</summary>
        public static bool SupportsImportFolder
        {
            get
            {
#if UNITY_EDITOR || UNITY_STANDALONE
                return true;
#else
                return false;
#endif
            }
        }

        public static string UnavailableReason
        {
            get
            {
#if (UNITY_ANDROID || UNITY_IOS) && !PICPAIR_NATIVEGALLERY
                return "Bản build này thiếu plugin NativeGallery nên chưa chọn được ảnh từ thư viện. Xem README.";
#else
                return "Máy này không có hộp thoại chọn ảnh. Hãy bấm \"Thư mục nhập\", chép ảnh vào đó rồi bấm \"Quét thư mục\".";
#endif
            }
        }

        /// <summary>Opens the platform picker. <paramref name="onDone"/> always runs on the main thread (empty list if cancelled).</summary>
        public static void Pick(Action<List<string>> onDone)
        {
            if (onDone == null) throw new ArgumentNullException(nameof(onDone));
#if UNITY_EDITOR
            string path = UnityEditor.EditorUtility.OpenFilePanelWithFilters(
                "Chọn ảnh", "", new[] { "Ảnh", "png,jpg,jpeg" });
            onDone(string.IsNullOrEmpty(path) ? new List<string>() : new List<string> { path });
#elif UNITY_STANDALONE_WIN
            onDone(WindowsFileDialog.OpenImages("Chọn ảnh làm ô hình"));
#elif (UNITY_ANDROID || UNITY_IOS) && PICPAIR_NATIVEGALLERY
            if (NativeGallery.IsMediaPickerBusy()) return;
            if (NativeGallery.CanSelectMultipleFilesFromGallery())
            {
                NativeGallery.GetImagesFromGallery(paths =>
                    onDone(paths == null ? new List<string>() : new List<string>(paths)), "Chọn ảnh");
            }
            else
            {
                NativeGallery.GetImageFromGallery(p =>
                    onDone(string.IsNullOrEmpty(p) ? new List<string>() : new List<string> { p }), "Chọn ảnh");
            }
#else
            onDone(new List<string>());
#endif
        }

        /// <summary>Loads a picked file. On mobile NativeGallery handles HEIC and EXIF rotation.</summary>
        public static Texture2D Load(string path)
        {
#if (UNITY_ANDROID || UNITY_IOS) && PICPAIR_NATIVEGALLERY && !UNITY_EDITOR
            try
            {
                return NativeGallery.LoadImageAtPath(path, 1024, false, false);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return null;
            }
#else
            return ImageUtil.LoadFile(path);
#endif
        }

        public static void OpenImportFolder()
        {
            Directory.CreateDirectory(PhotoStore.ImportFolder);
            Application.OpenURL(new Uri(PhotoStore.ImportFolder).AbsoluteUri);
        }
    }
}
