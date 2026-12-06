using System.IO;
using UnityEngine;

namespace PicPair.Images
{
    public static class ImageUtil
    {
        /// <summary>Center-crops any texture to a square and scales it to size x size using the GPU (source need not be readable).</summary>
        public static Texture2D CropSquare(Texture source, int size)
        {
            int w = source.width;
            int h = source.height;
            int s = Mathf.Min(w, h);
            var scale = new Vector2(s / (float)w, s / (float)h);
            var offset = new Vector2((w - s) * 0.5f / w, (h - s) * 0.5f / h);

            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, rt, scale, offset);
                RenderTexture.active = rt;
                var result = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                result.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                result.Apply(false, false);
                return result;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        /// <summary>Makes the corners transparent (anti-aliased) so photos sit nicely on the tile face.</summary>
        public static void RoundCorners(Texture2D tex, float radiusFraction = 0.2f)
        {
            int w = tex.width, h = tex.height;
            float r = Mathf.Min(w, h) * radiusFraction;
            var px = tex.GetPixels32();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - w * 0.5f) - (w * 0.5f - r);
                    float qy = Mathf.Abs(y + 0.5f - h * 0.5f) - (h * 0.5f - r);
                    if (qx <= 0 || qy <= 0) continue;
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    int i = y * w + x;
                    px[i].a = (byte)(px[i].a * a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
        }

        /// <summary>Loads a PNG/JPG file from disk. Returns null when the file is missing or not a supported image.</summary>
        public static Texture2D LoadFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            byte[] bytes;
            try { bytes = File.ReadAllBytes(path); }
            catch (IOException) { return null; }
            catch (System.UnauthorizedAccessException) { return null; }

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            if (!tex.LoadImage(bytes, false))
            {
                Object.Destroy(tex);
                return null;
            }
            return tex;
        }

        public static bool IsSupportedExtension(string path)
        {
            string ext = Path.GetExtension(path)?.ToLowerInvariant();
            return ext == ".png" || ext == ".jpg" || ext == ".jpeg";
        }
    }
}
