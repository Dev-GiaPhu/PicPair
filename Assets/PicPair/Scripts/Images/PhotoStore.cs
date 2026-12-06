using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PicPair.Images
{
    /// <summary>A saved player photo (square PNG). The texture is loaded only when first needed.</summary>
    public sealed class Photo
    {
        public string Path { get; }
        public PhotoSet Set { get; internal set; }
        private Texture2D texture;

        public Photo(string path, Texture2D texture = null)
        {
            Path = path;
            this.texture = texture;
        }

        public Texture2D Texture
        {
            get
            {
                if (texture == null && File.Exists(Path))
                {
                    texture = ImageUtil.LoadFile(Path);
                    if (texture != null) texture.name = System.IO.Path.GetFileNameWithoutExtension(Path);
                    else Debug.LogWarning("[PicPair] Unreadable photo: " + Path);
                }
                return texture;
            }
        }

        internal void Release()
        {
            if (texture == null) return;
            PhotoSprites.Forget(this);
            UnityEngine.Object.Destroy(texture);
            texture = null;
        }
    }

    /// <summary>A named group of photos, kept in its own folder (photos/&lt;id&gt;/ with a name.txt).</summary>
    public sealed class PhotoSet
    {
        public string Id { get; }
        public string Name { get; internal set; }
        public string Folder { get; }
        internal readonly List<Photo> photos = new List<Photo>();
        public IReadOnlyList<Photo> Photos => photos;
        public bool IsFull => photos.Count >= PhotoStore.MaxPhotos;

        public PhotoSet(string id, string name, string folder)
        {
            Id = id;
            Name = name;
            Folder = folder;
        }
    }

    /// <summary>
    /// The player's photo sets. Everything stays on this device under Application.persistentDataPath, already
    /// cropped to square PNGs, so loading is fast and the originals are never modified.
    /// </summary>
    public sealed class PhotoStore
    {
        public const int MaxPhotos = 60;
        public const int MaxSets = 12;
        public const int TileSize = 256;

        private readonly List<PhotoSet> sets = new List<PhotoSet>();
        public IReadOnlyList<PhotoSet> Sets => sets;
        public bool CanAddSet => sets.Count < MaxSets;

        public static string BaseFolder => System.IO.Path.Combine(Application.persistentDataPath, "PicPair");
        public static string PhotoFolder => System.IO.Path.Combine(BaseFolder, "photos");

        /// <summary>Desktop fallback: images dropped in this folder are imported by "Quét thư mục".</summary>
        public static string ImportFolder => System.IO.Path.Combine(BaseFolder, "import");

        /// <summary>Name given to the set that receives photos saved before sets existed.</summary>
        public string LegacySetName = "Photos 1";

        public void Load()
        {
            foreach (var s in sets) foreach (var p in s.photos) p.Release();
            sets.Clear();
            Directory.CreateDirectory(PhotoFolder);
            MigrateLooseFiles();
            var dirs = Directory.GetDirectories(PhotoFolder);
            Array.Sort(dirs, StringComparer.Ordinal); // ids start with a timestamp => oldest first
            foreach (var dir in dirs)
            {
                string id = System.IO.Path.GetFileName(dir);
                string nameFile = System.IO.Path.Combine(dir, "name.txt");
                string name = File.Exists(nameFile) ? File.ReadAllText(nameFile).Trim() : id;
                var set = new PhotoSet(id, string.IsNullOrEmpty(name) ? id : name, dir);
                var files = Directory.GetFiles(dir, "*.png");
                Array.Sort(files, StringComparer.Ordinal);
                foreach (var f in files) set.photos.Add(new Photo(f) { Set = set });
                sets.Add(set);
            }
        }

        /// <summary>Photos saved directly in photos/ (before sets existed) move into a first set.</summary>
        private void MigrateLooseFiles()
        {
            var loose = Directory.GetFiles(PhotoFolder, "*.png");
            if (loose.Length == 0) return;
            string dir = NewSetFolder(out _);
            File.WriteAllText(System.IO.Path.Combine(dir, "name.txt"), LegacySetName);
            foreach (var f in loose)
            {
                try { File.Move(f, System.IO.Path.Combine(dir, System.IO.Path.GetFileName(f))); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        private static string NewSetFolder(out string id)
        {
            id = "set_" + DateTime.UtcNow.Ticks.ToString("D19");
            string dir = System.IO.Path.Combine(PhotoFolder, id);
            Directory.CreateDirectory(dir);
            return dir;
        }

        public PhotoSet Find(string id) => string.IsNullOrEmpty(id) ? null : sets.Find(s => s.Id == id);

        public PhotoSet CreateSet(string name)
        {
            if (!CanAddSet) return null;
            string dir = NewSetFolder(out string id);
            name = CleanName(name);
            File.WriteAllText(System.IO.Path.Combine(dir, "name.txt"), name);
            var set = new PhotoSet(id, name, dir);
            sets.Add(set);
            return set;
        }

        public void Rename(PhotoSet set, string name)
        {
            if (set == null) return;
            set.Name = CleanName(name);
            try { File.WriteAllText(System.IO.Path.Combine(set.Folder, "name.txt"), set.Name); }
            catch (Exception e) { Debug.LogException(e); }
        }

        public void DeleteSet(PhotoSet set)
        {
            if (set == null || !sets.Remove(set)) return;
            foreach (var p in set.photos) p.Release();
            try { if (Directory.Exists(set.Folder)) Directory.Delete(set.Folder, true); }
            catch (Exception e) { Debug.LogException(e); }
        }

        public static string CleanName(string name)
        {
            name = (name ?? "").Replace("\n", " ").Replace("\r", " ").Trim();
            if (name.Length > 24) name = name.Substring(0, 24).Trim();
            return name.Length == 0 ? "?" : name;
        }

        /// <summary>Crops, resizes and saves a copy of <paramref name="source"/> into <paramref name="set"/>. Does not destroy the source.</summary>
        public bool Add(PhotoSet set, Texture source, out string error)
        {
            error = null;
            if (set == null) { error = "No set"; return false; }
            if (source == null) { error = "Ảnh không hợp lệ."; return false; }
            if (set.IsFull) { error = "Đã đạt tối đa " + MaxPhotos + " ảnh."; return false; }

            Texture2D tile = null;
            try
            {
                tile = ImageUtil.CropSquare(source, TileSize);
                ImageUtil.RoundCorners(tile, 0.18f);
                byte[] png = tile.EncodeToPNG();
                Directory.CreateDirectory(set.Folder);
                string name = DateTime.UtcNow.Ticks.ToString("D19") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                string path = System.IO.Path.Combine(set.Folder, name + ".png");
                File.WriteAllBytes(path, png);
                tile.name = name;
                set.photos.Add(new Photo(path, tile) { Set = set });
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
            if (photo?.Set == null || !photo.Set.photos.Remove(photo)) return;
            photo.Release();
            try { if (File.Exists(photo.Path)) File.Delete(photo.Path); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Frees the textures of every set except <paramref name="keep"/> (memory on phones).</summary>
        public void ReleaseExcept(params PhotoSet[] keep)
        {
            foreach (var s in sets)
            {
                if (Array.IndexOf(keep, s) >= 0) continue;
                foreach (var p in s.photos) p.Release();
            }
        }

        /// <summary>
        /// Imports every PNG/JPG in <see cref="ImportFolder"/> into <paramref name="set"/>. Imported originals are
        /// moved into import/imported so they are not imported twice (they are never deleted).
        /// </summary>
        public int ImportFromFolder(PhotoSet set, Func<string, Texture2D> loader, out int failed)
        {
            failed = 0;
            Directory.CreateDirectory(ImportFolder);
            string done = System.IO.Path.Combine(ImportFolder, "imported");
            int added = 0;
            foreach (var file in Directory.GetFiles(ImportFolder))
            {
                if (!ImageUtil.IsSupportedExtension(file)) continue;
                if (set.IsFull) break;
                var tex = loader(file);
                if (tex == null) { failed++; continue; }
                bool ok = Add(set, tex, out _);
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
    }
}
