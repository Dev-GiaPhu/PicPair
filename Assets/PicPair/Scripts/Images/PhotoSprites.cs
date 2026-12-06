using System.Collections.Generic;
using UnityEngine;

namespace PicPair.Images
{
    /// <summary>Sprite wrappers for player photos (created once per photo).</summary>
    public static class PhotoSprites
    {
        private static readonly Dictionary<Photo, Sprite> Cache = new Dictionary<Photo, Sprite>();

        public static Sprite Get(Photo photo)
        {
            if (photo == null) return null;
            if (Cache.TryGetValue(photo, out var s) && s != null) return s;
            var t = photo.Texture;
            if (t == null) return null;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            s.name = "photo_" + t.name;
            Cache[photo] = s;
            return s;
        }

        public static void Forget(Photo photo)
        {
            if (photo == null) return;
            if (Cache.TryGetValue(photo, out var s))
            {
                if (s != null) Object.Destroy(s);
                Cache.Remove(photo);
            }
        }
    }
}
