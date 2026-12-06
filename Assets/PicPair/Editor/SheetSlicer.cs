using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PicPair.EditorTools
{
    /// <summary>
    /// Cuts the animal sprite sheets in ArtSource/ (5x4 grids on a transparent background) into one
    /// 256x256 sprite per animal. Each animal is found by its pixels (not by a fixed grid crop), so parts that
    /// reach past the grid lines stay whole, then scaled to fit and centred on its bounding box so every animal
    /// sits in the middle of the tile.
    /// </summary>
    public static class SheetSlicer
    {
        private const int Out = 256;
        private const float Fill = 0.86f; // content fits in 86% of the sprite: same margin as the tile art expects

        private static readonly string[][] Names =
        {
            new[]
            {
                "turtle", "axolotl", "goldfish", "berryhog", "moth",
                "droplet", "crab", "ghost", "bat", "snail",
                "pangolin", "owl", "dino", "ray", "otter",
                "mushroom", "jelly", "shrimp", "chick", "bison",
            },
            new[]
            {
                "fox", "spider", "hippo", "octopus", "sunflower",
                "scorpion", "panda", "seahorse", "kiwi", "frog",
                "beetle", "flamingo", "lion", "seal", "capybara",
                "caterpillar", "hummingbird", "camel", "puffer", "chameleon",
            },
        };

        [MenuItem("PicPair/Slice Animal Sheets")]
        public static void SliceAll() => SliceAll("Assets/PicPair/Resources/PicPair/Sprites/creatures/");

        public static void SliceAll(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (var old in Directory.GetFiles(folder, "*.png")) { File.Delete(old); if (File.Exists(old + ".meta")) File.Delete(old + ".meta"); }
            int index = 0;
            for (int s = 0; s < Names.Length; s++)
            {
                string path = "ArtSource/animals_sheet" + (s + 1) + ".png";
                if (!File.Exists(path)) { Debug.LogError("[PicPair] Missing sheet " + path); continue; }
                var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                sheet.LoadImage(File.ReadAllBytes(path));
                var cells = Slice(sheet, 5, 4);
                for (int i = 0; i < cells.Count; i++)
                {
                    string name = $"a{index:D2}_{Names[s][i]}";
                    File.WriteAllBytes(folder + name + ".png", cells[i].EncodeToPNG());
                    Object.DestroyImmediate(cells[i]);
                    index++;
                }
                Object.DestroyImmediate(sheet);
            }
            AssetDatabase.Refresh();
            Debug.Log("[PicPair] Sliced " + index + " animals.");
        }

        private static List<Texture2D> Slice(Texture2D sheet, int cols, int rows)
        {
            int w = sheet.width, h = sheet.height;
            var px = sheet.GetPixels32();
            var label = new int[w * h];
            for (int i = 0; i < label.Length; i++) label[i] = -1;
            float cw = w / (float)cols, ch = h / (float)rows;
            int cellCount = cols * rows;
            var minX = new int[cellCount]; var minY = new int[cellCount]; var maxX = new int[cellCount]; var maxY = new int[cellCount];
            for (int c = 0; c < cellCount; c++) { minX[c] = minY[c] = int.MaxValue; maxX[c] = maxY[c] = int.MinValue; }

            // Flood-fill each opaque component and give it to the grid cell that holds its centre of mass.
            var stack = new Stack<int>();
            var comp = new List<int>();
            for (int start = 0; start < px.Length; start++)
            {
                if (label[start] != -1 || px[start].a < 12) continue;
                comp.Clear();
                stack.Push(start);
                label[start] = -2;
                long sx = 0, sy = 0;
                while (stack.Count > 0)
                {
                    int p = stack.Pop();
                    comp.Add(p);
                    int x = p % w, y = p / w;
                    sx += x; sy += y;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int q = ny * w + nx;
                        if (label[q] != -1 || px[q].a < 12) continue;
                        label[q] = -2;
                        stack.Push(q);
                    }
                }
                float mx = sx / (float)comp.Count, my = sy / (float)comp.Count;
                int cx = Mathf.Clamp((int)(mx / cw), 0, cols - 1);
                int cyTop = Mathf.Clamp((int)((h - 1 - my) / ch), 0, rows - 1); // texture rows start at the bottom
                int cell = cyTop * cols + cx;
                if (comp.Count < 6) cell = -3; // stray specks
                foreach (int p in comp)
                {
                    label[p] = cell;
                    if (cell < 0) continue;
                    int x = p % w, y = p / w;
                    if (x < minX[cell]) minX[cell] = x;
                    if (x > maxX[cell]) maxX[cell] = x;
                    if (y < minY[cell]) minY[cell] = y;
                    if (y > maxY[cell]) maxY[cell] = y;
                }
            }

            var result = new List<Texture2D>();
            for (int c = 0; c < cellCount; c++)
            {
                var tex = new Texture2D(Out, Out, TextureFormat.RGBA32, false);
                var outPx = new Color[Out * Out];
                if (maxX[c] >= minX[c])
                {
                    float bw = maxX[c] - minX[c] + 1, bh = maxY[c] - minY[c] + 1;
                    float scale = Mathf.Min(1.2f, Out * Fill / Mathf.Max(bw, bh)); // source pixels -> output pixels
                    float centreX = (minX[c] + maxX[c] + 1) * 0.5f, centreY = (minY[c] + maxY[c] + 1) * 0.5f;
                    const int ss = 4; // supersampling per axis
                    for (int oy = 0; oy < Out; oy++)
                    for (int ox = 0; ox < Out; ox++)
                    {
                        float r = 0, g = 0, b = 0, a = 0;
                        for (int j = 0; j < ss; j++)
                        for (int i = 0; i < ss; i++)
                        {
                            float fx = centreX + ((ox + (i + 0.5f) / ss) - Out * 0.5f) / scale;
                            float fy = centreY + ((oy + (j + 0.5f) / ss) - Out * 0.5f) / scale;
                            int x = Mathf.FloorToInt(fx), y = Mathf.FloorToInt(fy);
                            if (x < 0 || y < 0 || x >= w || y >= h) continue;
                            int p = y * w + x;
                            if (label[p] != c) continue; // pixels of a neighbour never bleed in
                            var col = px[p];
                            float al = col.a / 255f;
                            r += col.r / 255f * al; g += col.g / 255f * al; b += col.b / 255f * al; a += al;
                        }
                        float n = ss * ss;
                        outPx[oy * Out + ox] = a > 0 ? new Color(r / a, g / a, b / a, a / n) : new Color(0, 0, 0, 0);
                    }
                }
                tex.SetPixels(outPx);
                tex.Apply();
                result.Add(tex);
            }
            return result;
        }
    }
}
