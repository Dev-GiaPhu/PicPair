using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static PicPair.EditorTools.Raster;

namespace PicPair.EditorTools
{
    /// <summary>
    /// Bakes every sprite of the game into Assets/PicPair/Resources/PicPair/Sprites.
    /// Menu: PicPair/Generate Art. Re-run any time; the PNGs are overwritten.
    /// The first style writes to the root folders; the others to Sprites/themes/&lt;id&gt;/ (only tiles, ui and the
    /// background differ, everything else is shared).
    /// </summary>
    public static class ArtGenerator
    {
        public const string Root = "Assets/PicPair/Resources/PicPair/Sprites/";

        /// <summary>Everything that differs between visual styles. Ids must match Art.Themes at runtime.</summary>
        private sealed class Style
        {
            public string Id;
            public Color Ink = Hex("2A2340");
            public float Outline = 6f, TileOutline = 5f;
            public float Gloss = 1f;          // 0 = matte
            public bool Gradient = true;      // false = flat fills
            public Color? Halo;               // neon glow instead of a drop shadow
            public Color TileTop, TileBottom, TileSide, PhotoFace = Color.white;
            public Action<Raster, Sdf, float, float> TileDecor;
            public Action<Raster, Sdf> PanelDecor;
            public (Color top, Color side)[] Buttons; // green, blue, yellow, red, purple, orange, white
            public Color PanelTop, PanelBottom, PanelSide;
            public Color Panel2Top, Panel2Bottom, Panel2Side;
            public Color PillDark, BarBg, CardTop, CardSide;
            public Color NodeTop, NodeBottom, NodeSide;
            public Color StarEmptyTop, StarEmptyBottom;
            public Color RibbonTop, RibbonBottom, RibbonTail;
            public Color Bg, Pat1, Pat2;
            public int Pattern;               // 0 candy, 1 leaves, 2 hearts, 3 neon, 4 doodles
            public bool Relief;               // soft 3D lighting (toy styles)
            public float ShadowMul = 1f;      // softer drop shadows on light styles
            public bool Blobs;                // full-screen pastel blob backdrop (ui/bg_soft)
            public float ButtonDepth = 16f;   // height of the 3D lip under buttons
            public bool ToneEdge;             // outline buttons with a darker shade of their own colour (chunky game look)
            public string Dir => Id == "candy" ? Root : Root + "themes/" + Id + "/";
        }

        private static Style S;

        [MenuItem("PicPair/Generate Art")]
        public static void GenerateAll()
        {
            foreach (var style in Styles())
            {
                S = style;
                Raster.Ink = S.Ink;
                Tiles();
                Ui();
                Background();
            }
            Raster.Ink = Hex("2A2340");
            S = Array.Find(Styles(), s => s.Id == "candy");
            SharedTiles();
            Icons();
            Fx();
            Vignette();
            SheetSlicer.SliceAll(Root + "creatures/");
            AssetDatabase.Refresh();
            Debug.Log("[PicPair] Art generated.");
        }

        /// <summary>Batch: only the creatures (fast preview).</summary>
        public static void BatchCreatures() => SheetSlicer.SliceAll(Root + "creatures/");

        /// <summary>Only the style sprites (fast; used when tweaking styles).</summary>
        [MenuItem("PicPair/Generate Styles + Icons")]
        public static void GenerateStyles()
        {
            foreach (var style in Styles())
            {
                S = style;
                Raster.Ink = S.Ink;
                Tiles();
                Ui();
                Background();
            }
            Raster.Ink = Hex("2A2340");
            S = Array.Find(Styles(), s => s.Id == "candy");
            SharedTiles();
            Icons();
            AssetDatabase.Refresh();
        }

        private static Style[] Styles() => new[]
        {
            new Style
            {
                // Light, airy pastel look: soft lavender borders instead of dark ink, gentle shadows.
                Id = "soft", Ink = Hex("DCD0F4"), Outline = 3f, TileOutline = 3f, Gloss = 0.5f, ShadowMul = 0.7f, Blobs = true, ButtonDepth = 24f, ToneEdge = true,
                TileTop = Hex("FFFFFF"), TileBottom = Hex("F5F0FD"), TileSide = Hex("D6C8F2"),
                Buttons = new[]
                {
                    (Hex("34C79A"), Hex("1F9C77")), (Hex("6AA8F7"), Hex("4782D8")), (Hex("FFC54D"), Hex("E39B22")),
                    (Hex("FF7C8E"), Hex("DA5169")), (Hex("8E6CF2"), Hex("6648CF")), (Hex("FF9E6A"), Hex("DD7546")),
                    (Hex("FFFFFF"), Hex("DCD2F2")),
                },
                PanelTop = Hex("FFFFFF"), PanelBottom = Hex("FAF7FF"), PanelSide = Hex("E2D8F7"),
                Panel2Top = Hex("A98FF6"), Panel2Bottom = Hex("8F72EC"), Panel2Side = Hex("6F55CF"),
                PillDark = new Color(0.33f, 0.25f, 0.60f, 0.94f), BarBg = Hex("4A3C8A"),
                CardTop = Hex("FFFFFF"), CardSide = Hex("E2D8F7"),
                NodeTop = Hex("FFFFFF"), NodeBottom = Hex("F2EDFF"), NodeSide = Hex("D6C8F2"),
                StarEmptyTop = Hex("DCD3F1"), StarEmptyBottom = Hex("C8BCE6"),
                RibbonTop = Hex("9F80F7"), RibbonBottom = Hex("7D5DE2"), RibbonTail = Hex("6045C4"),
                Bg = Hex("F7F3FD"), Pat1 = Hex("EEE7FB"), Pat2 = Hex("F1ECFC"), Pattern = 2,
            },
            new Style
            {
                Id = "candy",
                TileTop = Hex("FFF8E8"), TileBottom = Hex("F1E2C4"), TileSide = Hex("D9B98A"),
                Buttons = new[]
                {
                    (Hex("7ED957"), Hex("3FA33A")), (Hex("5BC0F8"), Hex("2E7FD0")), (Hex("FFD84D"), Hex("E09B1E")),
                    (Hex("FF6B6B"), Hex("C83B4B")), (Hex("B48CFF"), Hex("7550D0")), (Hex("FFA24C"), Hex("D96A1E")),
                    (Hex("FFFFFF"), Hex("C9C3DA")),
                },
                PanelTop = Hex("FFF8E8"), PanelBottom = Hex("F3E3C3"), PanelSide = Hex("D2AE7C"),
                Panel2Top = Hex("4FA7F0"), Panel2Bottom = Hex("3A86DA"), Panel2Side = Hex("2A5DA8"),
                PillDark = new Color(0.09f, 0.12f, 0.28f, 0.9f), BarBg = Hex("1E2A55"),
                CardTop = Hex("FFFFFF"), CardSide = Hex("C9C3DA"),
                NodeTop = Hex("FFFFFF"), NodeBottom = Hex("E9E4F5"), NodeSide = Hex("C9C3DA"),
                StarEmptyTop = Hex("3B4775"), StarEmptyBottom = Hex("2B3560"),
                RibbonTop = Hex("FF7B7B"), RibbonBottom = Hex("E04B5B"), RibbonTail = Hex("C83B4B"),
                Bg = Hex("2F57B8"), Pat1 = Hex("3A66C8"), Pat2 = Hex("4473D3"), Pattern = 0,
            },
            new Style
            {
                Id = "forest", Ink = Hex("4A2E1A"), Gloss = 0.45f,
                TileTop = Hex("F7DFAE"), TileBottom = Hex("E8C287"), TileSide = Hex("A86F3C"), PhotoFace = Hex("FFF6E2"),
                TileDecor = WoodGrain,
                Buttons = new[]
                {
                    (Hex("8BD05A"), Hex("4E8F2E")), (Hex("6EC3E8"), Hex("3A86B0")), (Hex("F7C948"), Hex("C48A1E")),
                    (Hex("E86A5A"), Hex("A63E33")), (Hex("B48ACF"), Hex("7D5598")), (Hex("F29B4C"), Hex("B8642A")),
                    (Hex("FFF4DD"), Hex("CDB48A")),
                },
                PanelTop = Hex("FBF0D6"), PanelBottom = Hex("F0DBAE"), PanelSide = Hex("B98A52"),
                Panel2Top = Hex("6DB650"), Panel2Bottom = Hex("4F9A3C"), Panel2Side = Hex("2F6B25"),
                PillDark = new Color(0.10f, 0.18f, 0.07f, 0.9f), BarBg = Hex("1F3A1C"),
                CardTop = Hex("FFF4DD"), CardSide = Hex("CDB48A"),
                NodeTop = Hex("FFF6E2"), NodeBottom = Hex("F0DBAE"), NodeSide = Hex("B98A52"),
                StarEmptyTop = Hex("2E5A2C"), StarEmptyBottom = Hex("244A22"),
                RibbonTop = Hex("86CC5C"), RibbonBottom = Hex("4C9A35"), RibbonTail = Hex("3B7A2A"),
                Bg = Hex("3C7A3A"), Pat1 = Hex("448541"), Pat2 = Hex("4D9049"), Pattern = 1,
            },
            new Style
            {
                Id = "pastel", Ink = Hex("8B7BA8"), Outline = 4f, TileOutline = 4f, Gloss = 0.5f,
                TileTop = Hex("FFFFFF"), TileBottom = Hex("FDEEF5"), TileSide = Hex("F2C2D8"),
                Buttons = new[]
                {
                    (Hex("8EDDB0"), Hex("5FBF8A")), (Hex("9CCFFA"), Hex("6EA9E0")), (Hex("FFD98A"), Hex("EDB65A")),
                    (Hex("FFA3B1"), Hex("E37C8E")), (Hex("C9B3FF"), Hex("9E86E6")), (Hex("FFBE91"), Hex("E89764")),
                    (Hex("FFFFFF"), Hex("E6C9DD")),
                },
                PanelTop = Hex("FFFFFF"), PanelBottom = Hex("FFF2F8"), PanelSide = Hex("E6C9DD"),
                Panel2Top = Hex("B9A6F2"), Panel2Bottom = Hex("9C88E2"), Panel2Side = Hex("7A66C2"),
                PillDark = new Color(0.30f, 0.20f, 0.48f, 0.9f), BarBg = Hex("6A57A8"),
                CardTop = Hex("FFFFFF"), CardSide = Hex("E6C9DD"),
                NodeTop = Hex("FFFFFF"), NodeBottom = Hex("FBEAF3"), NodeSide = Hex("E6C9DD"),
                StarEmptyTop = Hex("8371C4"), StarEmptyBottom = Hex("7462B5"),
                RibbonTop = Hex("FFAACB"), RibbonBottom = Hex("F27AA8"), RibbonTail = Hex("D45F8C"),
                Bg = Hex("9A86D6"), Pat1 = Hex("A491DC"), Pat2 = Hex("AF9DE2"), Pattern = 2,
            },
            new Style
            {
                Id = "neon", Ink = Hex("07071A"), Gloss = 0.35f, Halo = Hex("3EF2FF"),
                TileTop = Hex("30346E"), TileBottom = Hex("1D1F4A"), TileSide = Hex("121334"), PhotoFace = Hex("23265A"),
                TileDecor = NeonRim,
                PanelDecor = (r, face) => r.Fill(Subtract(Grow(face, -8), Grow(face, -12)), Hex("3EF2FF", 0.8f)),
                Buttons = new[]
                {
                    (Hex("2EE88C"), Hex("0E9A5C")), (Hex("3EC8FF"), Hex("1A7FC0")), (Hex("FFD43B"), Hex("C99400")),
                    (Hex("FF4F8B"), Hex("B81F5A")), (Hex("B35CFF"), Hex("7426C4")), (Hex("FF8A3D"), Hex("C2541A")),
                    (Hex("2E3170"), Hex("16183F")),
                },
                PanelTop = Hex("272B5E"), PanelBottom = Hex("1C1F4A"), PanelSide = Hex("0F1130"),
                Panel2Top = Hex("3A1F6E"), Panel2Bottom = Hex("2A1652"), Panel2Side = Hex("160A30"),
                PillDark = new Color(0.02f, 0.02f, 0.10f, 0.9f), BarBg = Hex("0B0B26"),
                CardTop = Hex("2E3170"), CardSide = Hex("16183F"),
                NodeTop = Hex("3A3E86"), NodeBottom = Hex("23265A"), NodeSide = Hex("121334"),
                StarEmptyTop = Hex("2A2D5E"), StarEmptyBottom = Hex("1E2048"),
                RibbonTop = Hex("FF5C96"), RibbonBottom = Hex("D12E6C"), RibbonTail = Hex("8F1A49"),
                Bg = Hex("15123A"), Pat1 = Hex("1F1A4E"), Pat2 = Hex("2A2163"), Pattern = 3,
            },
            new Style
            {
                Id = "paper", Ink = Hex("3A3532"), Outline = 4f, TileOutline = 4f, Gloss = 0f, Gradient = false,
                TileTop = Hex("FFFDF6"), TileBottom = Hex("FFFDF6"), TileSide = Hex("D8CEBD"), PhotoFace = Hex("FFFDF6"),
                TileDecor = DashedBorder,
                Buttons = new[]
                {
                    (Hex("7CC576"), Hex("4E9A49")), (Hex("6AAEE6"), Hex("3F7FB8")), (Hex("F5C84C"), Hex("C6962A")),
                    (Hex("EC6F5E"), Hex("B24A3D")), (Hex("A98AD6"), Hex("7A5EAB")), (Hex("F39A55"), Hex("BE6C31")),
                    (Hex("FFFDF6"), Hex("D8CEBD")),
                },
                PanelTop = Hex("FFFDF6"), PanelBottom = Hex("FFFDF6"), PanelSide = Hex("D8CEBD"),
                Panel2Top = Hex("6AAEE6"), Panel2Bottom = Hex("6AAEE6"), Panel2Side = Hex("3F7FB8"),
                PillDark = new Color(0.20f, 0.15f, 0.10f, 0.9f), BarBg = Hex("5A4330"),
                CardTop = Hex("FFFDF6"), CardSide = Hex("D8CEBD"),
                NodeTop = Hex("FFFDF6"), NodeBottom = Hex("FFFDF6"), NodeSide = Hex("D8CEBD"),
                StarEmptyTop = Hex("8E6B48"), StarEmptyBottom = Hex("7D5D3D"),
                RibbonTop = Hex("EC6F5E"), RibbonBottom = Hex("EC6F5E"), RibbonTail = Hex("B24A3D"),
                Bg = Hex("B98D60"), Pat1 = Hex("A87D52"), Pat2 = Hex("C79C70"), Pattern = 4,
            },
        };

        private static Raster NewR(int w, int h) => new Raster(w, h)
        {
            Relief = S.Relief, Gloss = S.Gloss * 0.6f, SpecPower = 22f, Ambient = 0.64f, ReliefInk = 0.62f, ReliefRadius = 20f,
        };

        private static void Lift(Raster r, Sdf shape, float radius)
        {
            if (r.Relief) r.Raise(shape, radius);
        }

        private static Paint Grad(Color top, Color bottom, float y0, float y1) =>
            S.Gradient ? VGrad(top, bottom, y0, y1) : Solid(top);

        private static Sdf Lines(float spacing, float halfWidth) => (x, y) =>
        {
            float m = Mathf.Repeat(y, spacing) - spacing * 0.5f;
            return Mathf.Abs(m) - halfWidth;
        };

        private static void ShadowOrHalo(Raster r, Sdf shape, float dy, float soft, float alpha)
        {
            if (S.Halo is Color h) r.Fill(Grow(shape, 4), WithA(h, 0.45f), soft + 4);
            else r.Shadow(shape, dy, soft, alpha * S.ShadowMul);
        }

        // ================================================================ tiles

        private static void Tiles()
        {
            // Tile: 192 wide face + 24 px side. Canvas has room for the shadow. Geometry is the same in every style.
            DrawTile("tile_base", S.TileTop, S.TileBottom, S.TileSide, true);
            DrawTile("tile_face_photo", S.PhotoFace, S.PhotoFace, S.TileSide, false);
            DrawStone();
        }

        private static void SharedTiles()
        {
            DrawIce();
            DrawIceBlocks();
            DrawLocks();
            DrawGlow();
        }

        /// <summary>Swap-mode ice block: a solid cube of ice that takes a whole cell (no picture under it).
        /// Squarer than a picture tile so it never reads as a card. The thick block is deeper blue with snow on top.</summary>
        private static void DrawIceBlocks()
        {
            for (int n = 1; n <= 2; n++)
            {
                bool thick = n == 2;
                var r = new Raster(TW, TH);
                float cx = TW / 2f, cy = 112f, rad = 22f;
                var faceS = RoundRect(cx, cy, Face, Face, rad);
                var sideS = RoundRect(cx, cy + Depth, Face, Face, rad);
                var ink = thick ? Hex("1F4F8F") : Hex("3A78B8");
                r.Shadow(Union(faceS, sideS), 10, 10, 0.3f);
                var side = thick ? Hex("3B7FCC") : Hex("78BBEE");
                r.Part(sideS, Grad(side, Darken(side, 0.2f), cy, cy + Face + Depth), 6f, ink);
                r.Fill(Grow(faceS, 6), ink);
                r.Fill(faceS, VGrad(thick ? Hex("9FD2F7") : Hex("E4F6FF"), thick ? Hex("5DA4E6") : Hex("A6DBFA"), cy - Face, cy + Face));
                // bevelled top: an inner square with corner facets, like the top of a cube
                var inner = RoundRect(cx, cy, Face - 26, Face - 26, 10);
                r.Fill(inner, VGrad(thick ? Hex("B7DEFA") : Hex("F2FBFF"), thick ? Hex("7DB9EE") : Hex("C4E8FC"), cy - Face, cy + Face));
                var facet = new Color(1, 1, 1, 0.55f);
                foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                    r.Fill(Capsule(cx + sx * (Face - 14), cy + sy * (Face - 14), cx + sx * (Face - 30), cy + sy * (Face - 30), 2.2f), facet);
                r.Fill(Subtract(Grow(inner, 2), inner), new Color(1, 1, 1, 0.7f));
                // sheen and cracks
                var band = Rotate(RoundRect(cx - 30, cy - 6, 11, 140, 11), cx, cy, 35);
                r.Fill(Intersect(band, inner), new Color(1, 1, 1, 0.6f));
                var band2 = Rotate(RoundRect(cx + 4, cy - 6, 5, 140, 5), cx, cy, 35);
                r.Fill(Intersect(band2, inner), new Color(1, 1, 1, 0.5f));
                var crack = thick ? Hex("2F6FBF", 0.7f) : Hex("6FB0E8", 0.8f);
                r.Fill(Capsule(cx + 30, cy + 20, cx + 46, cy + 46, 2.2f), crack);
                r.Fill(Capsule(cx + 30, cy + 20, cx + 54, cy + 14, 2f), crack);
                r.Fill(Capsule(cx - 52, cy + 44, cx - 30, cy + 30, 2f), crack);
                // snowflake in the middle
                var flake = Snowflake();
                float fs = 1.9f;
                r.Fill((x, y) => flake((x - cx) * fs + 64, (y - cy) * fs + 64) / fs - 3f, new Color(1, 1, 1, 0.9f));
                r.Fill((x, y) => flake((x - cx) * fs + 64, (y - cy) * fs + 64) / fs, thick ? Hex("2F6FBF") : Hex("5AA6EA"));
                if (thick)
                {
                    // snow piled on the top edge and frost in a corner: the extra layer
                    r.Fill(Union(Ellipse(cx - 50, cy - Face + 4, 46, 16), Ellipse(cx + 6, cy - Face + 2, 50, 18), Ellipse(cx + 60, cy - Face + 6, 38, 14)), Hex("2A5C9A"));
                    r.Fill(Union(Ellipse(cx - 50, cy - Face + 2, 42, 12), Ellipse(cx + 6, cy - Face, 46, 14), Ellipse(cx + 60, cy - Face + 4, 34, 10)), Color.white);
                    var frost = Hex("FFFFFF", 0.85f);
                    float fx = cx - Face + 14, fy = cy + Face - 14;
                    r.Fill(Capsule(fx, fy, fx + 34, fy - 30, 3.5f), frost);
                    r.Fill(Capsule(fx + 14, fy - 12, fx + 30, fy - 4, 2.5f), frost);
                    r.Fill(Capsule(fx + 14, fy - 12, fx + 8, fy - 30, 2.5f), frost);
                }
                r.Save(Root + "tiles/tile_iceblock" + (thick ? "2" : "") + ".png");
            }
        }

        /// <summary>Overlay for a locked picture: a chain across the tile (two gold ones for a double lock) and a
        /// padlock in the corner. Links are hollow so the picture stays easy to see.</summary>
        private static void DrawLocks()
        {
            for (int n = 1; n <= 2; n++)
            {
                bool dbl = n == 2;
                var r = new Raster(TW, TH);
                float cx = TW / 2f, cy = 112f;
                var faceS = RoundRect(cx, cy, Face, Face, Rad);
                var metal = dbl ? Hex("FFD66B") : Hex("E9EEF7");
                var metalDark = dbl ? Hex("D7952B") : Hex("98A3B8");
                var ink = Hex("2A2340");
                // a dark frame so a locked tile stands out from free ones at a glance
                r.Fill(Subtract(Grow(faceS, 3), Grow(faceS, -9)), new Color(0.18f, 0.15f, 0.3f, 0.55f));
                Chain(r, faceS, cx, cy + 10, dbl ? 32f : 0f, metal, metalDark, ink);
                if (dbl) Chain(r, faceS, cx, cy + 10, -32f, metal, metalDark, ink);
                Padlock(r, cx + Face - 30, cy + Face - 18, metal, metalDark, ink);
                r.Save(Root + "tiles/tile_lock" + (dbl ? "2" : "") + ".png");
            }
        }

        private static void Chain(Raster r, Sdf clip, float cx, float cy, float angle, Color metal, Color dark, Color ink)
        {
            var links = new List<Sdf>();
            var flats = new List<Sdf>();
            for (int i = -6; i <= 6; i++)
            {
                float x = cx + i * 23f;
                if (i % 2 == 0) links.Add(Rotate(Subtract(Ellipse(x, cy, 17, 11), Ellipse(x, cy, 9.5f, 4f)), cx, cy, angle));
                else flats.Add(Rotate(RoundRect(x, cy, 14, 4f, 4f), cx, cy, angle));
            }
            var area = Grow(clip, 4);
            var a = Intersect(Union(links.ToArray()), area);
            var b = Intersect(Union(flats.ToArray()), area);
            r.Fill(Grow(b, 3.5f), ink);
            r.Fill(b, VGrad(metal, dark, cy - 6, cy + 6));
            r.Fill(Grow(a, 3.5f), ink);
            r.Fill(a, VGrad(metal, dark, cy - 12, cy + 12));
        }

        private static void Padlock(Raster r, float px, float py, Color metal, Color dark, Color ink)
        {
            var shackle = Subtract(Subtract(Circle(px, py - 14, 20), Circle(px, py - 14, 11)), RoundRect(px, py + 4, 24, 16, 0));
            var body = RoundRect(px, py + 10, 27, 22, 8);
            var all = Union(shackle, body);
            r.Fill(Offset(Grow(all, 6), 0, 4), new Color(0.05f, 0.05f, 0.2f, 0.35f), 2);
            r.Fill(Grow(all, 5), ink);
            r.Fill(shackle, VGrad(Hex("F4F6FB"), Hex("A9B2C6"), py - 36, py));
            r.Fill(body, VGrad(metal, dark, py - 12, py + 32));
            r.Fill(Union(Circle(px, py + 6, 6), RoundRect(px, py + 16, 2.5f, 8, 2)), ink);
        }

        private const int TW = 232, TH = 264;
        private const float Face = 96f, Depth = 24f, Rad = 40f;

        private static void DrawTile(string name, Color top, Color bottom, Color side, bool decor)
        {
            var r = NewR(TW, TH);
            float cx = TW / 2f, cy = 112f;
            var faceS = RoundRect(cx, cy, Face, Face, Rad);
            var sideS = RoundRect(cx, cy + Depth, Face, Face, Rad);
            ShadowOrHalo(r, Union(faceS, sideS), 10, 10, 0.35f);
            r.Part(sideS, Grad(side, Darken(side, 0.25f), cy, cy + Face + Depth), S.TileOutline);
            r.Fill(Grow(faceS, S.TileOutline), S.Ink);
            r.Fill(faceS, Grad(top, bottom, cy - Face, cy + Face));
            Lift(r, sideS, 10); Lift(r, faceS, 22);
            if (decor) S.TileDecor?.Invoke(r, faceS, cx, cy);
            // bevel highlight along the top edge
            if (S.Gloss > 0)
            {
                r.Fill(Subtract(Grow(faceS, -4), Offset(Grow(faceS, -4), 0, 7)), new Color(1, 1, 1, 0.9f * Mathf.Min(1, S.Gloss + 0.3f)));
                r.Shine(faceS, cx - 52, cy - 62, 30, 12, 0.45f * S.Gloss, -18f);
            }
            r.Save(S.Dir + "tiles/" + name + ".png");
        }

        private static void WoodGrain(Raster r, Sdf face, float cx, float cy)
        {
            var grain = Hex("C9954F", 0.35f);
            for (int i = 0; i < 6; i++)
            {
                float y0 = cy - 74 + i * 30;
                float amp = 4 + (i % 3) * 2, ph = i * 1.7f;
                Sdf wave = (x, y) => Mathf.Abs(y - (y0 + Mathf.Sin(x * 0.045f + ph) * amp)) - 1.6f;
                r.Fill(Intersect(wave, Grow(face, -10)), grain);
            }
            r.Fill(Subtract(Ellipse(cx + 46, cy + 38, 12, 7), Ellipse(cx + 46, cy + 38, 6, 3)), Hex("B7803F", 0.4f));
        }

        private static void NeonRim(Raster r, Sdf face, float cx, float cy)
        {
            var rim = Subtract(Grow(face, -7), Grow(face, -11));
            r.Fill(rim, Hex("3EF2FF", 0.35f), 5f);
            r.Fill(rim, Hex("7FF7FF", 0.95f));
        }

        private static void DashedBorder(Raster r, Sdf face, float cx, float cy)
        {
            var ring = Subtract(Grow(face, -9), Grow(face, -12));
            Sdf dashes = (x, y) =>
            {
                float a = Mathf.Atan2(y - cy, x - cx);
                return Mathf.Sin(a * 36f) * 6f;
            };
            r.Fill(Intersect(ring, dashes), Hex("B8AD9A"));
        }

        private static void DrawStone()
        {
            var r = NewR(TW, TH);
            float cx = TW / 2f, cy = 112f;
            var faceS = RoundRect(cx, cy, Face, Face, Rad + 8);
            var sideS = RoundRect(cx, cy + Depth, Face, Face, Rad + 8);
            r.Shadow(Union(faceS, sideS), 10, 10, 0.35f);
            r.Part(sideS, Hex("5E6475"), S.TileOutline);
            r.Fill(Grow(faceS, S.TileOutline), S.Ink);
            r.Fill(faceS, S.Gradient ? Lit(Hex("9AA1B4"), cx, cy, Face) : Solid(Hex("9AA1B4")));
            // pebbles & cracks
            r.Fill(Ellipse(cx - 40, cy + 30, 26, 18), Hex("858CA0"));
            r.Fill(Ellipse(cx + 38, cy - 34, 20, 14), Hex("858CA0"));
            r.Fill(Ellipse(cx + 30, cy + 46, 14, 10), Hex("B4BACB"));
            r.Fill(Capsule(cx - 30, cy - 50, cx - 6, cy - 12, 3.5f), Hex("5E6475"));
            r.Fill(Capsule(cx - 6, cy - 12, cx + 10, cy + 6, 3.5f), Hex("5E6475"));
            r.Fill(Capsule(cx - 6, cy - 12, cx - 26, cy - 2, 3f), Hex("5E6475"));
            if (S.Gloss > 0) r.Fill(Subtract(Grow(faceS, -4), Offset(Grow(faceS, -4), 0, 7)), new Color(1, 1, 1, 0.45f));
            r.Save(S.Dir + "tiles/tile_stone.png");
        }

        private static void DrawIce()
        {
            // A frosted block over the whole tile: icy blue body, thick frosty rim, frost crystals in the
            // corners and a snowflake, so frozen cells read clearly even over busy pictures.
            var r = new Raster(TW, TH);
            float cx = TW / 2f, cy = 112f + Depth / 2f;
            var block = RoundRect(cx, cy, Face + 6, Face + Depth / 2 + 6, Rad + 4);
            r.Fill(Grow(block, 4), new Color(0.35f, 0.62f, 0.95f, 0.55f), 3);
            r.Fill(block, VGrad(new Color(0.80f, 0.93f, 1f, 0.62f), new Color(0.55f, 0.80f, 1f, 0.72f), cy - Face, cy + Face));
            // frosty rim
            r.Fill(Subtract(block, Grow(block, -13)), new Color(0.93f, 0.98f, 1f, 0.97f));
            r.Fill(Subtract(Grow(block, -13), Grow(block, -17)), new Color(0.55f, 0.78f, 1f, 0.6f));
            // frost crystals growing from two corners
            var frost = Hex("FFFFFF", 0.9f);
            foreach (var (fx, fy, s) in new[] { (cx - Face + 10, cy - Face + 6, 1f), (cx + Face - 10, cy + Face + 2, -1f) })
            {
                r.Fill(Capsule(fx, fy, fx + 46 * s, fy + 40 * s, 4f), frost);
                r.Fill(Capsule(fx + 18 * s, fy + 16 * s, fx + 40 * s, fy + 6 * s, 3f), frost);
                r.Fill(Capsule(fx + 18 * s, fy + 16 * s, fx + 12 * s, fy + 40 * s, 3f), frost);
                r.Fill(Capsule(fx + 34 * s, fy + 30 * s, fx + 52 * s, fy + 24 * s, 2.5f), frost);
            }
            // sheen bands
            var band1 = Rotate(RoundRect(cx - 34, cy - 10, 13, 150, 13), cx, cy, 35);
            var band2 = Rotate(RoundRect(cx + 2, cy - 10, 6, 150, 6), cx, cy, 35);
            r.Fill(Intersect(band1, Grow(block, -13)), new Color(1, 1, 1, 0.55f));
            r.Fill(Intersect(band2, Grow(block, -13)), new Color(1, 1, 1, 0.45f));
            // snowflake badge in the top-right corner
            float bx = cx + Face - 20, by = cy - Face + 6;
            r.Fill(Circle(bx, by, 25), Hex("4FA3F5"));
            r.Fill(Circle(bx, by, 21), Hex("FFFFFF"));
            var flake = Snowflake();
            r.Fill((x, y) => flake((x - bx) * 3.4f + 64, (y - by) * 3.4f + 64) / 3.4f, Hex("4FA3F5"));
            r.Save(Root + "tiles/tile_ice.png");
        }

        private static void DrawGlow()
        {
            var r = new Raster(TW, TH);
            float cx = TW / 2f, cy = 112f;
            var faceS = RoundRect(cx, cy + Depth / 2, Face, Face + Depth / 2, Rad);
            var ring = Subtract(Grow(faceS, 14), Grow(faceS, 2));
            r.Fill(ring, new Color(1, 1, 1, 0.55f), 6f);
            r.Fill(Subtract(Grow(faceS, 8), Grow(faceS, 3)), Color.white);
            r.Save(Root + "tiles/tile_glow.png");
        }

        // ================================================================ UI

        private static readonly string[] ButtonNames = { "green", "blue", "yellow", "red", "purple", "orange", "white" };

        private static void Ui()
        {
            for (int i = 0; i < ButtonNames.Length; i++) Button("button_" + ButtonNames[i], S.Buttons[i].top, S.Buttons[i].side);

            Panel("panel", S.PanelTop, S.PanelBottom, S.PanelSide);
            Panel("panel_blue", S.Panel2Top, S.Panel2Bottom, S.Panel2Side);
            Pill("pill_dark", S.PillDark);
            Pill("bar_bg", S.BarBg);
            PillPlain("bar_fill", Color.white);
            Card("card_white", S.CardTop, S.CardSide);

            var w = new Raster(16, 16);
            w.Fill((x, y) => -10, Color.white);
            w.Save(S.Dir + "ui/white.png");

            var c = new Raster(128, 128);
            c.Fill(Circle(64, 64, 60), Color.white);
            c.Save(S.Dir + "ui/circle.png");

            var ringR = new Raster(128, 128);
            ringR.Fill(Subtract(Circle(64, 64, 60), Circle(64, 64, 48)), Color.white);
            ringR.Save(S.Dir + "ui/ring.png");

            var nodeR = NewR(160, 176);
            var node = Circle(80, 76, 64);
            ShadowOrHalo(nodeR, Offset(node, 0, 12), 6, 8, 0.35f);
            nodeR.Part(Offset(node, 0, 14), S.NodeSide, S.Outline);
            nodeR.Fill(Grow(node, S.Outline), S.Ink);
            nodeR.Fill(node, Grad(S.NodeTop, S.NodeBottom, 12, 140));
            Lift(nodeR, node, 30);
            if (S.Halo is Color halo) nodeR.Fill(Subtract(Grow(node, -6), Grow(node, -10)), WithA(halo, 0.9f));
            if (S.Gloss > 0) nodeR.Shine(node, 56, 40, 24, 10, 0.8f * S.Gloss, -25);
            nodeR.Save(S.Dir + "ui/level_node.png");

            StarSprite("star_full", Hex("FFD84D"), Hex("F2A516"));
            StarSprite("star_empty", S.StarEmptyTop, S.StarEmptyBottom);

            // toggle
            var tb = new Raster(176, 96);
            var trk = RoundRect(88, 46, 80, 38, 38);
            tb.Part(trk, Color.white, S.Outline);
            tb.Save(S.Dir + "ui/toggle_track.png");
            var knob = NewR(96, 104);
            var kc = Circle(48, 46, 34);
            knob.Shadow(kc, 6, 6, 0.35f);
            knob.Part(kc, Grad(Hex("FFFFFF"), Hex("E2DDF0"), 10, 80), S.Outline);
            if (S.Gloss > 0) knob.Shine(kc, 36, 30, 14, 7, 0.9f);
            knob.Save(S.Dir + "ui/toggle_knob.png");

            // ribbon title
            var rib = NewR(512, 160);
            var tailL = Poly(60, 50, 120, 50, 120, 130, 60, 130, 84, 90);
            var tailR = Poly(452, 50, 392, 50, 392, 130, 452, 130, 428, 90);
            rib.Part(tailL, S.RibbonTail, S.Outline);
            rib.Part(tailR, S.RibbonTail, S.Outline);
            var body = RoundRect(256, 76, 170, 50, 22);
            ShadowOrHalo(rib, body, 8, 8, 0.3f);
            rib.Part(body, Grad(S.RibbonTop, S.RibbonBottom, 26, 126), S.Outline);
            if (S.Gloss > 0) rib.Fill(Subtract(Grow(body, -4), Offset(Grow(body, -4), 0, 6)), new Color(1, 1, 1, 0.6f * S.Gloss + 0.1f));
            rib.Save(S.Dir + "ui/ribbon.png");
        }

        private static void Button(string name, Color top, Color side)
        {
            int w = 160, h = 168 + (int)(S.ButtonDepth - 16f);
            var r = NewR(w, h);
            var face = RoundRect(80, 72, 70, 62, 34);
            var under = Offset(face, 0, S.ButtonDepth);
            Color edge = S.ToneEdge ? Darken(side, name.EndsWith("white") ? 0.12f : 0.28f) : S.Ink;
            float ow = S.ToneEdge ? 5f : S.Outline;
            if (S.Halo != null) r.Fill(Grow(Union(face, under), 4), WithA(top, 0.5f), 9f);
            else r.Shadow(Union(face, under), 8, 10, 0.3f * S.ShadowMul);
            r.Fill(Grow(Union(face, under), ow), edge);
            r.Fill(under, Grad(side, Darken(side, 0.12f), 72, 134 + S.ButtonDepth));
            r.Fill(Grow(face, S.ToneEdge ? 2f : S.Outline), S.ToneEdge ? WithA(edge, 0.55f) : S.Ink);
            r.Fill(face, Grad(Lighten(top, 0.14f), top, 10, 130));
            Lift(r, under, 10); Lift(r, face, 18);
            if (S.Gloss > 0)
            {
                r.Fill(Subtract(Grow(face, -5), Offset(Grow(face, -5), 0, 8)), new Color(1, 1, 1, 0.65f * S.Gloss));
                r.Shine(face, 44, 34, 20, 8, 0.6f * S.Gloss, -20);
            }
            r.Save(S.Dir + "ui/" + name + ".png");
        }

        private static void Panel(string name, Color top, Color bottom, Color side)
        {
            const int s = 200;
            var r = NewR(s, s + 20);
            var face = RoundRect(100, 96, 88, 84, 44);
            var under = Offset(face, 0, 14);
            ShadowOrHalo(r, Union(face, under), 10, 10, 0.35f);
            r.Part(under, side, S.Outline);
            r.Fill(Grow(face, S.Outline), S.Ink);
            r.Fill(face, Grad(top, bottom, 12, 180));
            Lift(r, under, 10); Lift(r, face, 24);
            S.PanelDecor?.Invoke(r, face);
            if (S.Gloss > 0) r.Fill(Subtract(Grow(face, -6), Offset(Grow(face, -6), 0, 8)), new Color(1, 1, 1, 0.7f * S.Gloss));
            r.Save(S.Dir + "ui/" + name + ".png");
        }

        private static void Card(string name, Color top, Color side)
        {
            var r = NewR(160, 176);
            var face = RoundRect(80, 76, 66, 66, 28);
            var under = Offset(face, 0, 14);
            ShadowOrHalo(r, Union(face, under), 8, 8, 0.3f);
            r.Part(under, side, S.Outline);
            r.Fill(Grow(face, S.Outline), S.Ink);
            r.Fill(face, top);
            Lift(r, under, 10); Lift(r, face, 18);
            r.Save(S.Dir + "ui/" + name + ".png");
        }

        private static void Pill(string name, Color c)
        {
            var r = new Raster(128, 96);
            if (S.ToneEdge && name == "pill_dark")
            {
                // Chunky HUD plate: a darker lip underneath and a soft highlight along the top.
                var face = RoundRect(64, 45, 60, 37, 37);
                r.Fill(Offset(face, 0, 6), Darken(c, 0.35f));
                r.Fill(face, c);
                r.Fill(Subtract(Grow(face, -4), Offset(Grow(face, -4), 0, 5)), new Color(1, 1, 1, 0.22f));
                r.Save(S.Dir + "ui/" + name + ".png");
                return;
            }
            r.Fill(RoundRect(64, 48, 60, 40, 40), c);
            if (S.Halo is Color h && name == "pill_dark") r.Fill(Subtract(RoundRect(64, 48, 60, 40, 40), RoundRect(64, 48, 57, 37, 37)), WithA(h, 0.6f));
            r.Save(S.Dir + "ui/" + name + ".png");
        }

        private static void PillPlain(string name, Color c)
        {
            var r = new Raster(96, 64);
            var s = RoundRect(48, 32, 44, 26, 26);
            r.Fill(s, c);
            r.Fill(Intersect(s, RoundRect(48, 20, 36, 6, 6)), new Color(1, 1, 1, 0.6f));
            r.Save(S.Dir + "ui/" + name + ".png");
        }

        private static void StarSprite(string name, Color top, Color bottom)
        {
            var r = NewR(160, 160);
            var rounded = Grow(Star(80, 84, 62, 30, 5), 6);
            r.Shadow(rounded, 6, 6, 0.3f);
            r.Fill(Grow(rounded, S.Outline), S.Ink);
            r.Fill(rounded, Grad(Lighten(top, 0.2f), bottom, 20, 150));
            Lift(r, rounded, 20);
            if (S.Gloss > 0) r.Shine(rounded, 62, 60, 16, 8, 0.7f);
            r.Save(S.Dir + "ui/" + name + ".png");
        }

        /// <summary>Soft 3D cloud-shaped plate that sits behind the PicPair logo on the menu.</summary>
        private static void LogoPlate()
        {
            var r = new Raster(1024, 400) { Relief = true, ReliefRadius = 60f, Gloss = 0.45f, SpecPower = 18f, Ambient = 0.66f, ReliefInk = 0.7f };
            var bumps = new Sdf[7];
            for (int i = 0; i < bumps.Length; i++) bumps[i] = Circle(152 + i * 120, 112 + (i % 2) * 14, 74 - (i % 2) * 8);
            var plate = SmoothUnion(RoundRect(512, 214, 450, 120, 110), Union(bumps), 34);
            r.Fill(Offset(plate, 0, 18), new Color(0.05f, 0.04f, 0.2f, 0.3f), 16);
            r.Part(plate, VGrad(Hex("FFFFFF"), Hex("FFE6F1"), 40, 340), 8);
            r.Fill(Subtract(Grow(plate, -16), Grow(plate, -22)), Hex("FFC2DA", 0.9f));
            r.Save(Root + "ui/logo_plate.png");
        }

        // ================================================================ icons
        // White glyphs with a dark sticker outline and a soft gradient. They can still be tinted.

        private static void Icons()
        {
            Icon("pause", Union(RoundRect(46, 64, 13, 36, 7), RoundRect(82, 64, 13, 36, 7)));
            Icon("play", Grow(Poly(46, 28, 46, 100, 102, 64), 6));
            Icon("next", Grow(Union(Poly(32, 32, 32, 96, 70, 64), Poly(64, 32, 64, 96, 102, 64)), 5));
            Icon("back", Union(Grow(Poly(22, 64, 60, 28, 60, 100), 5), RoundRect(78, 64, 30, 13, 7)));
            Icon("close", Union(Rotate(RoundRect(64, 64, 44, 12, 9), 64, 64, 45), Rotate(RoundRect(64, 64, 44, 12, 9), 64, 64, -45)));
            Icon("plus", Union(RoundRect(64, 64, 42, 12, 9), RoundRect(64, 64, 12, 42, 9)));
            Icon("check", Union(Capsule(28, 66, 54, 92, 11), Capsule(54, 92, 100, 38, 11)));
            Icon("home", Union(
                    Grow(Poly(64, 20, 14, 62, 114, 62), 5),
                    Subtract(RoundRect(64, 84, 36, 28, 7), RoundRect(64, 98, 10, 18, 5)),
                    RoundRect(92, 36, 7, 14, 2)));
            Icon("retry", Union(
                    Subtract(Subtract(Circle(64, 66, 40), Circle(64, 66, 25)), Poly(64, 66, 124, 16, 124, 66)),
                    Grow(Poly(90, 14, 108, 56, 64, 48), 4)));
            Icon("gear", Gear());
            Icon("hint", Union(Circle(64, 48, 32), Poly(46, 66, 82, 66, 76, 86, 52, 86), RoundRect(64, 94, 15, 5, 4), RoundRect(64, 107, 10, 5, 4)), r =>
            {
                r.Fill(Circle(64, 48, 25), Hex("FFE680"));
                r.Fill(Subtract(Circle(57, 41, 13), Circle(61, 45, 13)), Color.white);
                r.Fill(Union(RoundRect(64, 94, 15, 5, 4), RoundRect(64, 107, 10, 5, 4)), Hex("B9BED3"));
            });
            Icon("shuffle", Union(
                Capsule(20, 40, 48, 40, 9), Capsule(48, 40, 76, 88, 9), Capsule(76, 88, 92, 88, 9),
                Capsule(20, 88, 48, 88, 9), Capsule(48, 88, 76, 40, 9), Capsule(76, 40, 92, 40, 9),
                Grow(Poly(90, 22, 112, 40, 90, 58), 4), Grow(Poly(90, 70, 112, 88, 90, 106), 4)));
            Icon("freeze", Snowflake());
            Sdf rightHalf = (x, y) => 78 - x;
            Icon("sound", Union(RoundRect(32, 64, 14, 18, 5), Grow(Poly(38, 50, 68, 24, 68, 104, 38, 78), 3),
                Intersect(Subtract(Circle(70, 64, 30), Circle(70, 64, 20)), rightHalf),
                Intersect(Subtract(Circle(70, 64, 50), Circle(70, 64, 40)), rightHalf)));
            Icon("mute", Union(RoundRect(32, 64, 14, 18, 5), Grow(Poly(38, 50, 68, 24, 68, 104, 38, 78), 3),
                Rotate(RoundRect(96, 64, 20, 7, 6), 96, 64, 45), Rotate(RoundRect(96, 64, 20, 7, 6), 96, 64, -45)));
            Icon("music", Union(Ellipse(42, 94, 19, 15), Ellipse(92, 82, 19, 15), RoundRect(56, 58, 7, 38, 4), RoundRect(106, 46, 7, 38, 4),
                Rotate(RoundRect(81, 26, 28, 9, 5), 81, 26, -12)));
            Icon("vibrate", Union(Subtract(RoundRect(64, 64, 25, 42, 9), RoundRect(64, 60, 15, 28, 3)), Circle(64, 96, 4),
                Capsule(24, 46, 24, 82, 6), Capsule(104, 46, 104, 82, 6), Capsule(10, 56, 10, 72, 5), Capsule(118, 56, 118, 72, 5)));
            Icon("globe", Union(Subtract(Circle(64, 64, 46), Circle(64, 64, 36)),
                Subtract(Ellipse(64, 64, 21, 46), Ellipse(64, 64, 12, 37)), RoundRect(64, 64, 42, 5, 2),
                Intersect(RoundRect(64, 42, 42, 4, 2), Circle(64, 64, 42)), Intersect(RoundRect(64, 86, 42, 4, 2), Circle(64, 64, 42))));
            Icon("photo", Union(Subtract(RoundRect(64, 64, 48, 40, 11), RoundRect(64, 64, 36, 28, 4)),
                Intersect(Poly(26, 94, 56, 56, 76, 80, 88, 68, 106, 94), RoundRect(64, 64, 36, 28, 4)), Circle(84, 46, 9)));
            Icon("trash", Union(Subtract(Poly(32, 42, 96, 42, 89, 110, 39, 110), Union(RoundRect(54, 76, 4, 22, 2), RoundRect(74, 76, 4, 22, 2))),
                RoundRect(64, 32, 40, 7, 3), RoundRect(64, 21, 13, 7, 3)));
            Icon("lock", Union(RoundRect(64, 80, 36, 30, 9), Subtract(Subtract(Circle(64, 50, 27), Circle(64, 50, 15)), RoundRect(64, 72, 30, 16, 0))), r =>
            {
                r.Fill(Union(Circle(64, 76, 7), RoundRect(64, 88, 3, 9, 2)), Hex("7D7896"));
            });
            Icon("bomb", Union(Circle(56, 76, 38), Rotate(RoundRect(84, 44, 13, 10, 3), 84, 44, 40), Capsule(90, 36, 102, 22, 4)), r =>
            {
                r.Fill(Circle(56, 76, 38), VGrad(Hex("5A5373"), Hex("2E2944"), 38, 114));
                r.Fill(Rotate(RoundRect(84, 44, 13, 10, 3), 84, 44, 40), Hex("7D7896"));
                r.Fill(Ellipse(42, 60, 10, 7), new Color(1, 1, 1, 0.6f));
                r.Fill(Grow(Star(106, 18, 17, 7, 8), 1.5f), Hex("FF8A2E"));
                r.Fill(Star(106, 18, 10, 4, 8), Hex("FFF3A0"));
            });
            Icon("star", Grow(Star(64, 68, 50, 24, 5), 4));
            Icon("clock", Union(Subtract(Circle(64, 68, 44), Circle(64, 68, 33)), Capsule(64, 68, 64, 46, 5), Capsule(64, 68, 80, 76, 5),
                RoundRect(64, 16, 15, 7, 3), Rotate(RoundRect(100, 32, 8, 5, 2), 100, 32, 45)));
            Icon("info", Union(Circle(64, 32, 11), RoundRect(64, 80, 11, 32, 7)));
            Icon("trophy", Union(Poly(32, 24, 96, 24, 90, 62, 64, 82, 38, 62), RoundRect(64, 92, 8, 12, 2), RoundRect(64, 108, 28, 8, 4),
                Subtract(Circle(30, 44, 17), Circle(30, 44, 8)), Subtract(Circle(98, 44, 17), Circle(98, 44, 8))));
            Icon("palette", Subtract(Ellipse(64, 66, 52, 44), Union(Circle(86, 88, 10), Circle(42, 52, 8), Circle(64, 38, 8), Circle(88, 52, 8), Circle(40, 78, 8))), r =>
            {
                r.Fill(Circle(42, 52, 8), Hex("FF6B6B"));
                r.Fill(Circle(64, 38, 8), Hex("FFD84D"));
                r.Fill(Circle(88, 52, 8), Hex("5BC0F8"));
                r.Fill(Circle(40, 78, 8), Hex("7ED957"));
            });
        }

        private static Sdf Gear()
        {
            var parts = new Sdf[9];
            parts[0] = Circle(64, 64, 32);
            for (int i = 0; i < 8; i++)
                parts[i + 1] = Rotate(RoundRect(64, 24, 10, 12, 4), 64, 64, i * 45f);
            return Subtract(Union(parts), Circle(64, 64, 13));
        }

        private static Sdf Snowflake()
        {
            var arms = new Sdf[9];
            for (int i = 0; i < 3; i++)
            {
                float deg = i * 60;
                arms[i] = Rotate(RoundRect(64, 64, 46, 7, 6), 64, 64, deg);
                arms[3 + i] = Rotate(Union(Capsule(96, 64, 108, 50, 6), Capsule(96, 64, 108, 78, 6)), 64, 64, deg);
                arms[6 + i] = Rotate(Union(Capsule(32, 64, 20, 50, 6), Capsule(32, 64, 20, 78, 6)), 64, 64, deg);
            }
            return Union(arms);
        }

        private static void Icon(string name, Sdf glyph, Action<Raster> extra = null)
        {
            var r = new Raster(128, 128) { Zoom = 0.84f };
            var ink = Hex("2A2340");
            r.Fill(Offset(Grow(glyph, 7), 0, 6), new Color(0.05f, 0.05f, 0.2f, 0.35f), 2);
            r.Fill(Grow(glyph, 7), ink);
            r.Fill(glyph, VGrad(Hex("FFFFFF"), Hex("DDE3F4"), 20, 112));
            // tiny top highlight
            r.Fill(Intersect(glyph, Subtract(glyph, Offset(glyph, 0, 4))), new Color(1, 1, 1, 0.9f));
            extra?.Invoke(r);
            r.Save(Root + "icons/" + name + ".png");
        }

        // ================================================================ fx

        private static void Fx()
        {
            var glow = new Raster(128, 128);
            glow.Fill((x, y) =>
            {
                float d = Mathf.Sqrt((x - 64) * (x - 64) + (y - 64) * (y - 64));
                return d - 20;
            }, Color.white, 44);
            glow.Save(Root + "fx/glow.png");

            var spark = new Raster(96, 96);
            spark.Fill(Star(48, 48, 46, 9, 4, 0), Color.white, 1.5f);
            spark.Fill(Circle(48, 48, 10), Color.white, 6);
            spark.Save(Root + "fx/spark.png");

            var dot = new Raster(48, 48);
            dot.Fill(Circle(24, 24, 20), Color.white);
            dot.Save(Root + "fx/dot.png");

            var line = new Raster(64, 32);
            line.Fill(RoundRect(32, 16, 30, 6, 6), Color.white, 6);
            line.Fill(RoundRect(32, 16, 30, 3, 3), Color.white);
            line.Save(Root + "fx/line.png");

            var heart = new Raster(96, 96);
            heart.Fill(Grow(Union(Circle(34, 38, 20), Circle(62, 38, 20), Poly(16, 46, 80, 46, 48, 84)), 2), Color.white);
            heart.Save(Root + "fx/heart.png");

            var confetti = new Raster(32, 48);
            confetti.Fill(RoundRect(16, 24, 12, 20, 4), Color.white);
            confetti.Save(Root + "fx/confetti.png");
        }

        // ================================================================ background

        private static void Background()
        {
            const int s = 512;
            var r = NewR(s, s);
            r.Fill((x, y) => -10, S.Bg);
            var rng = new System.Random(42);
            int count = S.Pattern == 3 ? 34 : 26;
            for (int i = 0; i < count; i++)
            {
                float x = (float)rng.NextDouble() * s, y = (float)rng.NextDouble() * s;
                int kind = rng.Next(4);
                float rot = (float)rng.NextDouble() * 360f;
                float size = 10 + (float)rng.NextDouble() * 8;
                var col = rng.Next(2) == 0 ? S.Pat1 : S.Pat2;
                for (int ox = -1; ox <= 1; ox++)
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        float px = x + ox * s, py = y + oy * s;
                        if (px < -80 || px > s + 80 || py < -80 || py > s + 80) continue;
                        r.Fill(PatternShape(kind, px, py, rot, size), col);
                        Lift(r, PatternShape(kind, px, py, rot, size), 9);
                    }
            }
            r.Save(S.Dir + "ui/bg_pattern.png");
            if (S.Blobs) SoftBackdrop();
        }

        /// <summary>Full-screen pastel backdrop: big soft blobs in the corners (stretched to the screen).</summary>
        private static void SoftBackdrop()
        {
            var r = new Raster(960, 540);
            r.Fill((x, y) => -10, VGrad(Hex("FBF8FF"), Hex("F6F1FD"), 0, 540));
            r.Fill(Ellipse(110, 40, 330, 250), Hex("E9DEFC"), 3);
            r.Fill(Ellipse(990, 300, 300, 230), Hex("FCE6F0"), 3);
            r.Fill(Ellipse(740, 600, 330, 190), Hex("DDF3EC"), 3);
            r.Fill(Ellipse(40, 600, 300, 190), Hex("FDEDE0"), 3);
            r.Save(S.Dir + "ui/bg_soft.png");
        }

        private static Sdf PatternShape(int kind, float px, float py, float rot, float size)
        {
            switch (S.Pattern)
            {
                case 1: // leaves & acorns
                    return kind switch
                    {
                        0 => Rotate(Union(Ellipse(px, py, 26, 12), Capsule(px - 30, py, px - 22, py, 2.5f)), px, py, rot),
                        1 => Rotate(Union(Ellipse(px, py, 16, 8), Ellipse(px + 18, py - 8, 14, 7)), px, py, rot),
                        2 => Union(Ellipse(px, py + 4, 10, 12), RoundRect(px, py - 8, 12, 5, 4)),
                        _ => Circle(px, py, size * 0.6f),
                    };
                case 2: // hearts, dots & sparkles
                    return kind switch
                    {
                        0 => Rotate(Grow(Union(Circle(px - 8, py - 4, 9), Circle(px + 8, py - 4, 9), Poly(px - 16, py, px + 16, py, px, py + 18)), 1), px, py, rot * 0.1f - 18),
                        1 => Circle(px, py, size * 0.7f),
                        2 => Star(px, py, 16, 5, 4, rot),
                        _ => Subtract(Circle(px, py, 14), Circle(px, py, 8)),
                    };
                case 3: // neon: rings, plus signs, tiny stars
                    return kind switch
                    {
                        0 => Subtract(Circle(px, py, 16), Circle(px, py, 11)),
                        1 => Rotate(Union(RoundRect(px, py, 14, 3, 2), RoundRect(px, py, 3, 14, 2)), px, py, rot),
                        2 => Star(px, py, 14, 4, 4, rot),
                        _ => Rotate(Subtract(RoundRect(px, py, 14, 14, 3), RoundRect(px, py, 9, 9, 1)), px, py, rot),
                    };
                case 5: // toy: clouds, balls, little stars
                    return kind switch
                    {
                        0 => Union(Circle(px - 16, py, 14), Circle(px + 2, py - 8, 18), Circle(px + 20, py, 13), RoundRect(px + 2, py + 6, 32, 8, 8)),
                        1 => Circle(px, py, size * 0.9f),
                        2 => Grow(Star(px, py, 14, 7, 5, rot), 3),
                        _ => Circle(px, py, size * 0.5f),
                    };
                case 6: // candyland: wrapped candies, lollipops, hearts
                    return kind switch
                    {
                        0 => Rotate(Union(Ellipse(px, py, 15, 11), Grow(Poly(px - 14, py, px - 28, py - 10, px - 28, py + 10), 2), Grow(Poly(px + 14, py, px + 28, py - 10, px + 28, py + 10), 2)), px, py, rot),
                        1 => Union(Circle(px, py - 10, 14), RoundRect(px, py + 16, 2.5f, 14, 2)),
                        2 => Grow(Union(Circle(px - 7, py - 3, 8), Circle(px + 7, py - 3, 8), Poly(px - 14, py, px + 14, py, px, py + 15)), 1),
                        _ => Circle(px, py, size * 0.6f),
                    };
                case 4: // paper doodles: swirls, crosses, outlined stars
                    return kind switch
                    {
                        0 => Subtract(Grow(Star(px, py, 18, 8, 5, rot), 2), Star(px, py, 12, 5, 5, rot)),
                        1 => Rotate(Union(RoundRect(px, py, 12, 2.5f, 2), RoundRect(px, py, 2.5f, 12, 2)), px, py, 45 + rot * 0.1f),
                        2 => Subtract(Circle(px, py, 13), Circle(px, py, 9)),
                        _ => Rotate(Union(Capsule(px - 18, py, px - 6, py - 8, 2.5f), Capsule(px - 6, py - 8, px + 6, py, 2.5f), Capsule(px + 6, py, px + 18, py - 8, 2.5f)), px, py, rot),
                    };
                default: // candy: sprouts, dots, beans, stars
                    return kind switch
                    {
                        0 => Rotate(Union(Capsule(px, py, px, py - 40, 5), Ellipse(px - 14, py - 26, 14, 6), Ellipse(px + 14, py - 34, 14, 6), Ellipse(px - 12, py - 44, 12, 5)), px, py, rot),
                        1 => Circle(px, py, size),
                        2 => Rotate(Ellipse(px, py, 26, 10), px, py, rot),
                        _ => Grow(Star(px, py, 16, 7, 5, rot), 3),
                    };
            }
        }

        private static void Vignette()
        {
            var vignette = new Raster(256, 256);
            vignette.Fill((x, y) => -10, (x, y) =>
            {
                float dx = (x - 128) / 128f, dy = (y - 128) / 128f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return new Color(0.04f, 0.06f, 0.2f, Mathf.Clamp01((d - 0.55f) * 1.2f));
            });
            vignette.Save(Root + "ui/vignette.png");
        }
    }
}
