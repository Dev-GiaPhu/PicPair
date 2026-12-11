using System;
using System.Collections.Generic;
using System.IO;
using PicPair.Images;
using PicPair.Services;
using PicPair.UI;
using UnityEngine;

namespace PicPair.Game
{
    [Serializable]
    public sealed class PicturePackAudioFiles
    {
        public string match;
        public string mismatch;
        public string select;
    }

    [Serializable]
    public sealed class PicturePackManifest
    {
        public string id;
        public string nameEn;
        public string nameVi;
        public string version;
        public string descriptionEn;
        public string descriptionVi;
        public string previewImage;
        public string[] imageFiles;
        public PicturePackAudioFiles audio;
    }

    [Serializable]
    public sealed class RemotePicturePackEntry
    {
        public string id;
        public string nameEn;
        public string nameVi;
        public string descriptionEn;
        public string descriptionVi;
        public string version;
        public string manifestUrl;
    }

    [Serializable]
    public sealed class RemotePicturePackCatalog
    {
        public RemotePicturePackEntry[] packs;
    }

    public sealed class InstalledPicturePack
    {
        public PicturePackManifest Manifest;
        public readonly List<Sprite> Sprites = new List<Sprite>();
        public readonly Dictionary<Sfx, AudioClip> Sounds = new Dictionary<Sfx, AudioClip>();
        internal readonly List<Texture2D> Textures = new List<Texture2D>();

        public string Id => Manifest.id;
        public string Name => Loc.Current == Lang.Vi ? Manifest.nameVi : Manifest.nameEn;
    }

    /// <summary>
    /// Chooses a level's pictures from one selected built-in pack, or from a player's photo set plus the original
    /// creatures as fallback. The same selection is shared by every game mode.
    /// </summary>
    public static class Pictures
    {
        public const string PokemonSetId = "builtin:pokemon";
        public const string StorybookSetId = "builtin:storybook";
        public const string FoodPixelSetId = "builtin:food-pixel";
        public const string PokemonPackSoundFolder = "PicPair/Audio/Packs/pokemon";
        public static bool UsesPokemon => SaveSystem.Data.photoSet == PokemonSetId;
        public static bool UsesStorybook => SaveSystem.Data.photoSet == StorybookSetId;
        public static bool UsesFoodPixel => SaveSystem.Data.photoSet == FoodPixelSetId;
        public static PhotoSet ActiveSet => UsesPokemon || UsesStorybook || UsesFoodPixel || FindInstalled(SaveSystem.Data.photoSet) != null ? null : App.I.Photos.Find(SaveSystem.Data.photoSet);

        private static readonly List<InstalledPicturePack> installedPacks = new List<InstalledPicturePack>();
        private static readonly Dictionary<string, InstalledPicturePack> installedById = new Dictionary<string, InstalledPicturePack>();
        private static readonly Dictionary<Sfx, AudioClip> pokemonSounds = new Dictionary<Sfx, AudioClip>();
        private static readonly string[][] PokemonEvolutionLines =
        {
            new[] { "bulbasaur", "ivysaur", "venusaur" },
            new[] { "charmander", "charmeleon", "charizard" },
            new[] { "squirtle", "wartortle", "blastoise" },
            new[] { "caterpie", "butterfree" },
            new[] { "pidgey", "pidgeotto", "pidgeot" },
            new[] { "pichu", "pikachu", "raichu" },
            new[] { "dratini", "dragonite" },
        };
        public static IReadOnlyList<InstalledPicturePack> InstalledPacks => installedPacks;
        public static event Action InstalledPacksChanged;
        public static string PacksFolder => Path.Combine(PhotoStore.BaseFolder, "packs");
        public static bool HasInstalledPack(string id) => FindInstalled(id) != null;
        public static InstalledPicturePack GetInstalledPack(string id) => FindInstalled(id);

        public static bool RemoveInstalledPack(string id)
        {
            if (!IsValidPackId(id) || !HasInstalledPack(id)) return false;
            string root = Path.GetFullPath(PacksFolder);
            string folder = Path.GetFullPath(Path.Combine(root, id));
            if (!folder.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return false;
            try { Directory.Delete(folder, true); }
            catch (Exception e)
            {
                Debug.LogWarning("[PicPair] Could not remove expansion pack: " + e.Message);
                return false;
            }

            if (SaveSystem.Data.photoSet == id) SaveSystem.Data.photoSet = "";
            if (SaveSystem.Data.activePairRun != null && SaveSystem.Data.activePairRun.photoSet == id)
                SaveSystem.Data.activePairRun.photoSet = "";
            SaveSystem.Save();
            LoadInstalledPacks();
            return !HasInstalledPack(id);
        }

        public static void LoadInstalledPacks()
        {
            foreach (var pack in installedPacks)
            {
                foreach (var sprite in pack.Sprites) if (sprite != null) UnityEngine.Object.Destroy(sprite);
                foreach (var texture in pack.Textures) if (texture != null) UnityEngine.Object.Destroy(texture);
                foreach (var clip in pack.Sounds.Values) if (clip != null) UnityEngine.Object.Destroy(clip);
            }
            installedPacks.Clear();
            installedById.Clear();
            pokemonSounds.Clear();
            pokemonSounds[Sfx.Match] = Resources.Load<AudioClip>(PokemonPackSoundFolder + "/match");
            pokemonSounds[Sfx.OhNo] = Resources.Load<AudioClip>(PokemonPackSoundFolder + "/ohno");
            pokemonSounds[Sfx.Select] = Resources.Load<AudioClip>(PokemonPackSoundFolder + "/select");

            Directory.CreateDirectory(PacksFolder);
            var folders = Directory.GetDirectories(PacksFolder);
            Array.Sort(folders, StringComparer.Ordinal);
            foreach (var folder in folders)
            {
                try { LoadPack(folder); }
                catch (Exception e) { Debug.LogWarning("[PicPair] Skipped an invalid image pack: " + e.Message); }
            }
            var listeners = InstalledPacksChanged;
            if (listeners == null) return;
            foreach (Action listener in listeners.GetInvocationList())
            {
                try { listener(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        public static bool IsValidPackId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Length > 48) return false;
            foreach (char c in id)
                if (!(char.IsLetterOrDigit(c) || c == '-' || c == '_')) return false;
            return true;
        }

        public static bool IsSafeAssetPath(string relativePath, string expectedExtension = null)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath)) return false;
            string normalized = relativePath.Replace('\\', '/');
            foreach (string part in normalized.Split('/')) if (part == ".." || part == "." || part.Length == 0) return false;
            if (expectedExtension == null) return true;
            string extension = Path.GetExtension(normalized).ToLowerInvariant();
            return expectedExtension == "image"
                ? extension == ".png" || extension == ".jpg" || extension == ".jpeg"
                : extension == ".wav";
        }

        private static InstalledPicturePack FindInstalled(string id) => string.IsNullOrEmpty(id) ? null : (installedById.TryGetValue(id, out var pack) ? pack : null);

        private static void LoadPack(string folder)
        {
            string json = File.ReadAllText(Path.Combine(folder, "pack.json"));
            var manifest = JsonUtility.FromJson<PicturePackManifest>(json);
            if (manifest == null || !IsValidPackId(manifest.id) || manifest.id != Path.GetFileName(folder)) return;
            if (manifest.imageFiles == null || manifest.imageFiles.Length < 2 || manifest.imageFiles.Length > 60) return;

            var pack = new InstalledPicturePack { Manifest = manifest };
            foreach (string relative in manifest.imageFiles)
            {
                if (!IsSafeAssetPath(relative, "image")) continue;
                string path = Path.GetFullPath(Path.Combine(folder, relative));
                if (!path.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) continue;
                byte[] bytes = File.ReadAllBytes(path);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, bytes)) { UnityEngine.Object.Destroy(texture); continue; }
                texture.name = Path.GetFileNameWithoutExtension(path);
                pack.Textures.Add(texture);
                pack.Sprites.Add(Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100));
            }
            if (pack.Sprites.Count < 2)
            {
                foreach (var sprite in pack.Sprites) if (sprite != null) UnityEngine.Object.Destroy(sprite);
                foreach (var texture in pack.Textures) if (texture != null) UnityEngine.Object.Destroy(texture);
                return;
            }

            AddPackSound(pack, manifest.audio?.match, Sfx.Match, folder);
            AddPackSound(pack, manifest.audio?.mismatch, Sfx.OhNo, folder);
            AddPackSound(pack, manifest.audio?.select, Sfx.Select, folder);
            installedPacks.Add(pack);
            installedById[pack.Id] = pack;
        }

        private static void AddPackSound(InstalledPicturePack pack, string relative, Sfx effect, string folder)
        {
            if (!IsSafeAssetPath(relative, "audio")) return;
            string path = Path.GetFullPath(Path.Combine(folder, relative));
            if (!path.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return;
            var clip = WavAudioClip.Load(File.ReadAllBytes(path), pack.Id + "_" + effect);
            if (clip != null) pack.Sounds[effect] = clip;
        }

        public static AudioClip PackSound(string id, Sfx effect)
        {
            if (id == PokemonSetId) return pokemonSounds.TryGetValue(effect, out var clip) ? clip : null;
            var pack = FindInstalled(id);
            return pack != null && pack.Sounds.TryGetValue(effect, out var custom) ? custom : null;
        }

        public static IReadOnlyList<Sprite> PackSprites(string id) => FindInstalled(id)?.Sprites;

        /// <summary>How many different pictures can be used right now.</summary>
        public static int Available
        {
            get
            {
                if (UsesPokemon) return PokemonFamilyCount(Art.Pokemon);
                if (UsesStorybook) return Art.Storybook.Count;
                if (UsesFoodPixel) return Art.FoodPixel.Count;
                var pack = FindInstalled(SaveSystem.Data.photoSet);
                if (pack != null) return pack.Sprites.Count;
                var set = ActiveSet;
                return Art.Creatures.Count + (set != null ? set.Photos.Count : 0);
            }
        }

        /// <summary>A fresh seed for one play of a level (never the same twice in a row).</summary>
        public static int NewSeed(int level)
        {
            lastSeed = unchecked(lastSeed * 1103515245 + System.Environment.TickCount + level * 7919 + 12345);
            return lastSeed & 0x7fffffff;
        }

        private static int lastSeed = System.Environment.TickCount;

        public static (Sprite[] sprites, bool[] isPhoto) Pick(int count, int seed)
        {
            var rng = new System.Random(seed);
            var photos = new List<Sprite>();
            var set = ActiveSet;
            if (set != null)
            {
                App.I.Photos.ReleaseExcept(set);
                foreach (var p in set.Photos)
                {
                    var s = PhotoSprites.Get(p);
                    if (s != null) photos.Add(s);
                }
            }
            IReadOnlyList<Sprite> dynamicPack = PackSprites(SaveSystem.Data.photoSet);
            IReadOnlyList<Sprite> builtIn = dynamicPack ?? (UsesPokemon ? Art.Pokemon : UsesStorybook ? Art.Storybook : UsesFoodPixel ? Art.FoodPixel : Art.Creatures);
            var animals = UsesPokemon ? PokemonSpritesByEvolutionLine(Art.Pokemon, rng) : new List<Sprite>(builtIn);
            Shuffle(photos, rng);
            Shuffle(animals, rng);

            var sprites = new Sprite[count];
            var flags = new bool[count];
            for (int i = 0; i < count; i++)
            {
                if (i < photos.Count) { sprites[i] = photos[i]; flags[i] = true; }
                else if (animals.Count > 0) { sprites[i] = animals[(i - photos.Count) % animals.Count]; flags[i] = false; }
            }
            // Mix photos among the animal types so they aren't all in one corner of the type ids.
            for (int i = count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (sprites[i], sprites[j]) = (sprites[j], sprites[i]);
                (flags[i], flags[j]) = (flags[j], flags[i]);
            }
            return (sprites, flags);
        }

        private static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static int PokemonFamilyCount(IReadOnlyList<Sprite> sprites)
        {
            var families = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var sprite in sprites) families.Add(PokemonFamily(sprite));
            return families.Count;
        }

        private static List<Sprite> PokemonSpritesByEvolutionLine(IReadOnlyList<Sprite> sprites, System.Random rng)
        {
            var groups = new Dictionary<string, List<Sprite>>(StringComparer.OrdinalIgnoreCase);
            foreach (var sprite in sprites)
            {
                string family = PokemonFamily(sprite);
                if (!groups.TryGetValue(family, out var members)) groups[family] = members = new List<Sprite>();
                members.Add(sprite);
            }

            var chosen = new List<Sprite>(groups.Count);
            foreach (var members in groups.Values) chosen.Add(members[rng.Next(members.Count)]);
            Shuffle(chosen, rng);
            return chosen;
        }

        private static string PokemonFamily(Sprite sprite)
        {
            string name = sprite != null ? sprite.name.ToLowerInvariant() : "";
            foreach (var line in PokemonEvolutionLines)
                foreach (string species in line)
                    if (name.Contains("pokemon_" + species)) return line[0];
            return name;
        }
    }

    internal static class WavAudioClip
    {
        public static AudioClip Load(byte[] wav, string name)
        {
            if (wav == null || wav.Length < 44 || System.Text.Encoding.ASCII.GetString(wav, 0, 4) != "RIFF" || System.Text.Encoding.ASCII.GetString(wav, 8, 4) != "WAVE") return null;
            int format = 0, channels = 0, rate = 0, bits = 0, dataOffset = -1, dataLength = 0;
            int offset = 12;
            while (offset + 8 <= wav.Length)
            {
                string chunk = System.Text.Encoding.ASCII.GetString(wav, offset, 4);
                int size = BitConverter.ToInt32(wav, offset + 4);
                int start = offset + 8;
                if (size < 0 || start + (long)size > wav.Length) return null;
                if (chunk == "fmt " && size >= 16)
                {
                    format = BitConverter.ToUInt16(wav, start);
                    channels = BitConverter.ToUInt16(wav, start + 2);
                    rate = BitConverter.ToInt32(wav, start + 4);
                    bits = BitConverter.ToUInt16(wav, start + 14);
                }
                else if (chunk == "data") { dataOffset = start; dataLength = size; }
                offset = start + size + (size & 1);
            }
            if (dataOffset < 0 || channels < 1 || channels > 2 || rate < 8000 || rate > 192000 || (format != 1 && format != 3)) return null;
            if (format == 1 && bits != 8 && bits != 16 && bits != 24 && bits != 32) return null;
            if (format == 3 && bits != 32) return null;

            int bytesPerSample = bits / 8;
            int sampleCount = dataLength / bytesPerSample;
            var samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                int p = dataOffset + i * bytesPerSample;
                if (format == 3) samples[i] = BitConverter.ToSingle(wav, p);
                else if (bits == 8) samples[i] = (wav[p] - 128) / 128f;
                else if (bits == 16) samples[i] = BitConverter.ToInt16(wav, p) / 32768f;
                else if (bits == 24)
                {
                    int value = wav[p] | (wav[p + 1] << 8) | (wav[p + 2] << 16);
                    if ((value & 0x800000) != 0) value |= unchecked((int)0xff000000);
                    samples[i] = value / 8388608f;
                }
                else samples[i] = BitConverter.ToInt32(wav, p) / 2147483648f;
            }
            int frames = sampleCount / channels;
            if (frames <= 0) return null;
            var clip = AudioClip.Create(name, frames, channels, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
