using System;
using System.IO;
using UnityEngine;

namespace PicPair.EditorTools
{
    public delegate float Sdf(float x, float y);
    public delegate Color Paint(float x, float y);

    /// <summary>
    /// Tiny signed-distance-field rasteriser used to bake the game's sprites. Coordinates are pixels,
    /// y grows downwards. Every shape is anti-aliased from its distance field.
    /// </summary>
    public sealed class Raster
    {
        public readonly int W;
        public readonly int H;
        private readonly Color[] px;

        /// <summary>Outline colour used by Part(); styles change it while baking.</summary>
        public static Color Ink = Hex("2A2340");

        public Raster(int w, int h)
        {
            W = w;
            H = h;
            px = new Color[w * h];
        }

        // ------------------------------------------------------------ colour helpers

        public static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a = a;
            return c;
        }

        public static Color Lighten(Color c, float f) => new Color(c.r + (1 - c.r) * f, c.g + (1 - c.g) * f, c.b + (1 - c.b) * f, c.a);
        public static Color Darken(Color c, float f) => new Color(c.r * (1 - f), c.g * (1 - f), c.b * (1 - f), c.a);
        public static Color WithA(Color c, float a) { c.a = a; return c; }

        public static Paint Solid(Color c) => (x, y) => c;

        /// <summary>Soft "toy plastic" lighting: lighter top-left, darker bottom-right.</summary>
        public static Paint Lit(Color c, float cx, float cy, float r, float strength = 1f)
        {
            var hi = Lighten(c, 0.30f * strength);
            var lo = Darken(c, 0.22f * strength);
            return (x, y) =>
            {
                float t = Mathf.Clamp01(((y - cy) * 0.8f + (x - cx) * 0.35f) / (2f * r) + 0.5f);
                return Color.Lerp(hi, lo, t * t * (3 - 2 * t));
            };
        }

        public static Paint VGrad(Color top, Color bottom, float y0, float y1) =>
            (x, y) => Color.Lerp(top, bottom, Mathf.Clamp01((y - y0) / Mathf.Max(1f, y1 - y0)));

        // ------------------------------------------------------------ SDF primitives

        public static Sdf Circle(float cx, float cy, float r) => (x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        };

        public static Sdf Ellipse(float cx, float cy, float rx, float ry) => (x, y) =>
        {
            float px = (x - cx), py = (y - cy);
            float k0 = Mathf.Sqrt(px * px / (rx * rx) + py * py / (ry * ry));
            float k1 = Mathf.Sqrt(px * px / (rx * rx * rx * rx) + py * py / (ry * ry * ry * ry));
            if (k1 < 1e-5f) return -Mathf.Min(rx, ry);
            return k0 * (k0 - 1f) / k1;
        };

        public static Sdf RoundRect(float cx, float cy, float hw, float hh, float rad) => (x, y) =>
        {
            float qx = Mathf.Abs(x - cx) - hw + rad;
            float qy = Mathf.Abs(y - cy) - hh + rad;
            float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - rad;
        };

        public static Sdf Capsule(float ax, float ay, float bx, float by, float r) => (x, y) =>
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-6f));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        };

        /// <summary>Exact SDF of a (possibly concave) polygon given as x0,y0,x1,y1,...</summary>
        public static Sdf Poly(params float[] v)
        {
            int n = v.Length / 2;
            return (x, y) =>
            {
                float d = float.MaxValue;
                float s = 1f;
                for (int i = 0, j = n - 1; i < n; j = i, i++)
                {
                    float vix = v[i * 2], viy = v[i * 2 + 1], vjx = v[j * 2], vjy = v[j * 2 + 1];
                    float ex = vjx - vix, ey = vjy - viy;
                    float wx = x - vix, wy = y - viy;
                    float h = Mathf.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey + 1e-6f));
                    float bx = wx - ex * h, by = wy - ey * h;
                    d = Mathf.Min(d, bx * bx + by * by);
                    bool c1 = y >= viy, c2 = y < vjy, c3 = ex * wy > ey * wx;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * Mathf.Sqrt(d);
            };
        }

        public static Sdf Star(float cx, float cy, float rOuter, float rInner, int points, float rotDeg = -90f)
        {
            var v = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float a = (rotDeg + i * 180f / points) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? rOuter : rInner;
                v[i * 2] = cx + Mathf.Cos(a) * r;
                v[i * 2 + 1] = cy + Mathf.Sin(a) * r;
            }
            return Poly(v);
        }

        public static Sdf Union(params Sdf[] s) => (x, y) =>
        {
            float d = float.MaxValue;
            foreach (var f in s) d = Mathf.Min(d, f(x, y));
            return d;
        };

        public static Sdf SmoothUnion(Sdf a, Sdf b, float k) => (x, y) =>
        {
            float da = a(x, y), db = b(x, y);
            float h = Mathf.Clamp01(0.5f + 0.5f * (db - da) / k);
            return Mathf.Lerp(db, da, h) - k * h * (1 - h);
        };

        public static Sdf Subtract(Sdf a, Sdf b) => (x, y) => Mathf.Max(a(x, y), -b(x, y));
        public static Sdf Intersect(Sdf a, Sdf b) => (x, y) => Mathf.Max(a(x, y), b(x, y));
        public static Sdf Offset(Sdf a, float dx, float dy) => (x, y) => a(x - dx, y - dy);
        public static Sdf Grow(Sdf a, float r) => (x, y) => a(x, y) - r;

        public static Sdf Rotate(Sdf a, float cx, float cy, float deg)
        {
            float rad = -deg * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            return (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                return a(cx + dx * cs - dy * sn, cy + dx * sn + dy * cs);
            };
        }

        public static Sdf MirrorX(Sdf a, float cx) => (x, y) => a(cx - Mathf.Abs(x - cx), y);

        // ------------------------------------------------------------ drawing

        /// <summary>Zoom &lt; 1 shrinks the drawing around the canvas centre (to fit tall parts).</summary>
        public float Zoom = 1f;

        public void Fill(Sdf sdf, Paint paint, float soft = 0f, float alpha = 1f)
        {
            float edge = Mathf.Max(0.5f, soft);
            float inv = 1f / Zoom, hw = W * 0.5f, hh = H * 0.5f;
            for (int y = 0; y < H; y++)
            {
                float fy = (y + 0.5f - hh) * inv + hh;
                for (int x = 0; x < W; x++)
                {
                    float fx = (x + 0.5f - hw) * inv + hw;
                    float d = sdf(fx, fy) * Zoom;
                    if (d >= edge) continue;
                    float cov = soft > 0 ? Mathf.Clamp01(0.5f - d / (2f * edge)) : Mathf.Clamp01(0.5f - d);
                    if (cov <= 0) continue;
                    var c = paint(fx, fy);
                    Blend(x, y, c, c.a * cov * alpha);
                }
            }
        }

        public void Fill(Sdf sdf, Color c, float soft = 0f) => Fill(sdf, Solid(c), soft);

        /// <summary>Outline (ink) then fill: the classic sticker look. In Relief mode the part also gets a
        /// soft contact shadow, a thin outline in a darker shade of its own colour and a rounded height
        /// profile that is lit in 3D when the raster is saved.</summary>
        public void Part(Sdf sdf, Paint paint, float outline = 6f, Color? ink = null)
        {
            if (!Relief)
            {
                if (outline > 0) Fill(Grow(sdf, outline), ink ?? Ink);
                Fill(sdf, paint);
                return;
            }
            float ow = outline > 0 ? Mathf.Max(2f, outline * ReliefOutline) : 0f;
            Fill(Offset(Grow(sdf, ow), 0, 5), new Color(0.02f, 0.02f, 0.1f, 0.22f), 7f);
            if (ow > 0) Fill(Grow(sdf, ow), (x, y) => { var c = paint(x, y); return new Color(c.r * ReliefInk, c.g * ReliefInk * 0.95f, c.b * Mathf.Min(1f, ReliefInk * 1.12f), c.a); });
            Raise(Grow(sdf, ow), ReliefRadius);
            Fill(sdf, paint);
        }

        // ------------------------------------------------------------ relief (pseudo 3D lighting)

        /// <summary>When true, Part() builds a height map that Save() lights like a soft plastic/clay toy.</summary>
        public bool Relief;
        public float ReliefRadius = 26f, ReliefOutline = 0.5f, ReliefInk = 0.45f, Gloss = 0.7f, SpecPower = 40f, Ambient = 0.56f;
        private float[] height;

        /// <summary>Adds a rounded bump shaped like the SDF to the height map.</summary>
        public void Raise(Sdf sdf, float radius, float onTop = 0.4f)
        {
            if (height == null) height = new float[W * H];
            float inv = 1f / Zoom, hw = W * 0.5f, hh = H * 0.5f, rad = radius * Zoom;
            for (int y = 0; y < H; y++)
            {
                float fy = (y + 0.5f - hh) * inv + hh;
                for (int x = 0; x < W; x++)
                {
                    float fx = (x + 0.5f - hw) * inv + hw;
                    float d = sdf(fx, fy) * Zoom;
                    if (d >= 0.5f) continue;
                    float cov = Mathf.Clamp01(0.5f - d);
                    float t = Mathf.Clamp01(-d / rad), u = 1f - t;
                    float dome = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) * rad;
                    int i = y * W + x;
                    float target = height[i] * onTop + dome + 0.01f;
                    height[i] = Mathf.Lerp(height[i], target, cov);
                }
            }
        }

        private void LightRelief()
        {
            if (height == null) return;
            var l = new Vector3(-0.45f, -0.65f, 0.85f).normalized;
            var hv = (l + Vector3.forward).normalized;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (height[i] <= 0f || px[i].a <= 0f) continue;
                    float hl = height[y * W + Mathf.Max(0, x - 1)], hr = height[y * W + Mathf.Min(W - 1, x + 1)];
                    float hu = height[Mathf.Max(0, y - 1) * W + x], hd = height[Mathf.Min(H - 1, y + 1) * W + x];
                    var n = new Vector3(-(hr - hl) * 0.5f, -(hd - hu) * 0.5f, 1f).normalized;
                    float diff = Mathf.Max(0f, Vector3.Dot(n, l));
                    float spec = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, hv)), SpecPower) * Gloss;
                    float rim = Mathf.Pow(1f - n.z, 3f) * 0.35f * Mathf.Max(0f, n.y); // warm bounce from below
                    float k = Ambient + 0.65f * diff;
                    var c = px[i];
                    px[i] = new Color(
                        Mathf.Clamp01(c.r * k + spec + rim * 0.6f),
                        Mathf.Clamp01(c.g * k + spec + rim * 0.5f),
                        Mathf.Clamp01(c.b * k + spec + rim * 0.4f),
                        c.a);
                }
        }

        public void Part(Sdf sdf, Color c, float outline = 6f) => Part(sdf, Solid(c), outline);

        /// <summary>Soft drop shadow under a shape.</summary>
        public void Shadow(Sdf sdf, float dy, float soft, float alpha)
        {
            Fill(Offset(sdf, 0, dy), new Color(0.05f, 0.04f, 0.12f, alpha), soft);
        }

        /// <summary>Glossy highlight: white crescent clipped to the shape.</summary>
        public void Shine(Sdf shape, float cx, float cy, float rx, float ry, float alpha = 0.55f, float rotDeg = -25f)
        {
            if (Relief) return; // the 3D lighting makes its own highlights
            var spot = Rotate(Ellipse(cx, cy, rx, ry), cx, cy, rotDeg);
            Fill(Intersect(spot, Grow(shape, -2f)), new Color(1, 1, 1, alpha));
        }

        private void Blend(int x, int y, Color c, float a)
        {
            int i = y * W + x;
            var d = px[i];
            float outA = a + d.a * (1 - a);
            if (outA <= 1e-6f) { px[i] = Color.clear; return; }
            px[i] = new Color(
                (c.r * a + d.r * d.a * (1 - a)) / outA,
                (c.g * a + d.g * d.a * (1 - a)) / outA,
                (c.b * a + d.b * d.a * (1 - a)) / outA,
                outA);
        }

        public void Save(string assetPath)
        {
            if (Relief) LightRelief();
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var flipped = new Color[px.Length];
            for (int y = 0; y < H; y++)
                Array.Copy(px, y * W, flipped, (H - 1 - y) * W, W);
            tex.SetPixels(flipped);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
