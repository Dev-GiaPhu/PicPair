using System.Collections.Generic;
using PicPair.Images;
using PicPair.Services;
using PicPair.UI;
using UnityEngine;

namespace PicPair.Game
{
    /// <summary>
    /// Chooses the pictures for a level, the same way in every mode: photos of the chosen set first (in a random
    /// order), then the built-in animals to fill any remaining types.
    /// </summary>
    public static class Pictures
    {
        public static PhotoSet ActiveSet => App.I.Photos.Find(SaveSystem.Data.photoSet);

        /// <summary>How many different pictures can be used right now.</summary>
        public static int Available
        {
            get
            {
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
            var animals = new List<Sprite>(Art.Creatures);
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
    }
}
