using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PicPair.Images
{
    public sealed class Photo
    {
        public string Path { get; }
        public Texture2D Texture { get; }

        public Photo(string path, Texture2D texture)
        {
            Path = path;
            Texture = texture;
        }
    }

    /// <summary>
    /// Player photos used as tiles. Stored only on this device under Application.persistentDataPath,
    /// already cropped to a square PNG, so loading is fast and the originals are never modified.
    /// </summary>
    public sealed class PhotoStore
    {
        public const int MaxPhotos = 60;
        public const int TileSize = 256;

        private readonly List<Photo> photos = new List<Photo>();

        public IReadOnlyList<Photo> Photos => photos;
        public bool IsFull => photos.Count >= MaxPhotos;

        public static string BaseFolder => System.IO.Path.Combine(Application.persistentDataPath, "PicPair");
        public static string PhotoFolder => System.IO.Path.Combine(BaseFolder, "photos");

        /// <summary>Desktop fallback: images dropped in this folder are imported by "Quét thư mục".</summary>
        public static string ImportFolder => System.IO.Path.Combine(BaseFolder, "import");

        public void Load()
        {
            Unload();
            Directory.CreateDirectory(PhotoFolder);
            var files = Directory.GetFiles(PhotoFolder, "*.png");
            Array.Sort(files, StringComparer.Ordinal); // names start with a timestamp => oldest first
            foreach (var file in files)
            {
                var tex = ImageUtil.LoadFile(file);
                if (tex == null)
                {
                    Debug.LogWarning("[PicPair] Skipping unreadable photo: " + file);
                    continue;
                }
                tex.name = System.IO.Path.GetFileNameWithoutExtension(file);
                photos.Add(new Photo(file, tex));
            }
        }

        /// <summary>Crops, resizes and saves a copy of <paramref name="source"/>. Does not destroy the source.</summary>
        public bool Add(Texture source, out string error)
        {
            error = null;
            if (source == null) { error = "Ảnh không hợp lệ."; return false; }
            if (IsFull) { error = "Đã đạt tối đa " + MaxPhotos + " ảnh."; return false; }

            Texture2D tile = null;
            try
            {
                tile = ImageUtil.CropSquare(source, TileSize);
                ImageUtil.RoundCorners(tile, 0.18f);
                byte[] png = tile.EncodeToPNG();
                Directory.CreateDirectory(PhotoFolder);
                string name = DateTime.UtcNow.Ticks.ToString("D19") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                string path = System.IO.Path.Combine(PhotoFolder, name + ".png");
                File.WriteAllBytes(path, png);
                tile.name = name;
                photos.Add(new Photo(path, tile));
                return true;
            }
            catch (Exception e)
            {
                if (tile != null) UnityEngine.Object.Destroy(tile);
                Debug.LogException(e);
                error = "Không lưu được ảnh: " + e.Message;
                return false;
            }
        }

        public void Delete(Photo photo)
        {
            if (photo == null || !photos.Remove(photo)) return;
            PhotoSprites.Forget(photo);
            try { if (File.Exists(photo.Path)) File.Delete(photo.Path); }
            catch (Exception e) { Debug.LogException(e); }
            if (photo.Texture != null) UnityEngine.Object.Destroy(photo.Texture);
        }

        /// <summary>
        /// Imports every PNG/JPG in <see cref="ImportFolder"/>. Imported originals are moved into
        /// import/imported so they are not imported twice (they are never deleted).
        /// </summary>
        public int ImportFromFolder(Func<string, Texture2D> loader, out int failed)
        {
            failed = 0;
            Directory.CreateDirectory(ImportFolder);
            string done = System.IO.Path.Combine(ImportFolder, "imported");
            int added = 0;
            foreach (var file in Directory.GetFiles(ImportFolder))
            {
                if (!ImageUtil.IsSupportedExtension(file)) continue;
                if (IsFull) break;
                var tex = loader(file);
                if (tex == null) { failed++; continue; }
                bool ok = Add(tex, out _);
                UnityEngine.Object.Destroy(tex);
                if (!ok) { failed++; continue; }
                added++;
                try
                {
                    Directory.CreateDirectory(done);
                    string target = System.IO.Path.Combine(done, System.IO.Path.GetFileName(file));
                    if (File.Exists(target))
                        target = System.IO.Path.Combine(done, Guid.NewGuid().ToString("N").Substring(0, 6) + "_" + System.IO.Path.GetFileName(file));
                    File.Move(file, target);
                }
                catch (Exception e) { Debug.LogException(e); }
            }
            return added;
        }

        private void Unload()
        {
            foreach (var p in photos)
                if (p.Texture != null) UnityEngine.Object.Destroy(p.Texture);
            photos.Clear();
        }
    }
}
