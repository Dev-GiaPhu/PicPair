using System.Collections.Generic;
using UnityEngine;

namespace PicPair.Images
{
    /// <summary>Sprite wrappers for player photos (created once per photo texture).</summary>
    public static class PhotoSprites
    {
        private static readonly Dictionary<Texture2D, Sprite> Cache = new Dictionary<Texture2D, Sprite>();

        public static Sprite Get(Photo photo)
        {
            if (photo?.Texture == null) return null;
            if (Cache.TryGetValue(photo.Texture, out var s) && s != null) return s;
            var t = photo.Texture;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            s.name = "photo_" + t.name;
            Cache[t] = s;
            return s;
        }

        public static void Forget(Photo photo)
        {
            if (photo?.Texture == null) return;
            if (Cache.TryGetValue(photo.Texture, out var s))
            {
                if (s != null) Object.Destroy(s);
                Cache.Remove(photo.Texture);
            }
        }
    }
}
