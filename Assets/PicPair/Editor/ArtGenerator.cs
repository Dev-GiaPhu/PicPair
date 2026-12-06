using UnityEditor;
using UnityEngine;
using static PicPair.EditorTools.Raster;

namespace PicPair.EditorTools
{
    /// <summary>
    /// Bakes every sprite of the game into Assets/PicPair/Resources/PicPair/Sprites.
    /// Menu: PicPair/Generate Art. Re-run any time; the PNGs are overwritten.
    /// </summary>
    public static class ArtGenerator
    {
        public const string Root = "Assets/PicPair/Resources/PicPair/Sprites/";

        [MenuItem("PicPair/Generate Art")]
        public static void GenerateAll()
        {
            Tiles();
            Ui();
            Icons();
            Fx();
            Background();
            Creatures.GenerateAll(Root + "creatures/");
            AssetDatabase.Refresh();
            Debug.Log("[PicPair] Art generated.");
        }

        // ================================================================ tiles

        private static void Tiles()
        {
            // Tile: 200 wide face + 26 px side. Canvas has room for the shadow.
            DrawTile("tile_base", Hex("FFF8E8"), Hex("F1E2C4"), Hex("D9B98A"));
            DrawTile("tile_face_photo", Hex("FFFFFF"), Hex("FFFFFF"), Hex("D9B98A"));
            DrawStone();
            DrawIce();
            DrawGlow();
        }

        private const int TW = 232, TH = 264;
        private const float Face = 96f, Depth = 24f, Rad = 40f;

        private static void DrawTile(string name, Color top, Color bottom, Color side)
        {
            var r = new Raster(TW, TH);
            float cx = TW / 2f, cy = 112f;
            var faceS = RoundRect(cx, cy, Face, Face, Rad);
            var sideS = RoundRect(cx, cy + Depth, Face, Face, Rad);
            r.Shadow(Union(faceS, sideS), 10, 10, 0.35f);
            r.Part(sideS, VGrad(side, Darken(side, 0.25f), cy, cy + Face + Depth), 5);
            r.Fill(Grow(faceS, 5), Ink);
            r.Fill(faceS, VGrad(top, bottom, cy - Face, cy + Face));
            // bevel highlight along the top edge
            r.Fill(Subtract(Grow(faceS, -4), Offset(Grow(faceS, -4), 0, 7)), new Color(1, 1, 1, 0.9f));
            r.Shine(faceS, cx - 52, cy - 62, 30, 12, 0.45f, -18f);
            r.Save(Root + "tiles/" + name + ".png");
        }

        private static void DrawStone()
        {
            var r = new Raster(TW, TH);
            float cx = TW / 2f, cy = 112f;
            var faceS = RoundRect(cx, cy, Face, Face, Rad + 8);
            var sideS = RoundRect(cx, cy + Depth, Face, Face, Rad + 8);
            r.Shadow(Union(faceS, sideS), 10, 10, 0.35f);
            r.Part(sideS, Hex("5E6475"), 5);
            r.Fill(Grow(faceS, 5), Ink);
            r.Fill(faceS, Lit(Hex("9AA1B4"), cx, cy, Face));
            // pebbles & cracks
            r.Fill(Ellipse(cx - 40, cy + 30, 26, 18), Hex("858CA0"));
            r.Fill(Ellipse(cx + 38, cy - 34, 20, 14), Hex("858CA0"));
            r.Fill(Ellipse(cx + 30, cy + 46, 14, 10), Hex("B4BACB"));
            r.Fill(Capsule(cx - 30, cy - 50, cx - 6, cy - 12, 3.5f), Hex("5E6475"));
            r.Fill(Capsule(cx - 6, cy - 12, cx + 10, cy + 6, 3.5f), Hex("5E6475"));
            r.Fill(Capsule(cx - 6, cy - 12, cx - 26, cy - 2, 3f), Hex("5E6475"));
            r.Fill(Subtract(Grow(faceS, -4), Offset(Grow(faceS, -4), 0, 7)), new Color(1, 1, 1, 0.45f));
            r.Save(Root + "tiles/tile_stone.png");
        }

        private static void DrawIce()
        {
            var r = new Raster(TW, TH);
            float cx = TW / 2f, cy = 112f;
            var faceS = RoundRect(cx, cy, Face + 2, Face + 2, Rad);
            r.Fill(faceS, new Color(0.62f, 0.86f, 1f, 0.42f));
            r.Fill(Subtract(faceS, Grow(faceS, -10)), new Color(0.85f, 0.96f, 1f, 0.95f));
            // sheen bands
            var band1 = Rotate(RoundRect(cx - 30, cy - 10, 12, 140, 12), cx, cy, 35);
            var band2 = Rotate(RoundRect(cx + 4, cy - 10, 5, 140, 5), cx, cy, 35);
            r.Fill(Intersect(band1, faceS), new Color(1, 1, 1, 0.55f));
            r.Fill(Intersect(band2, faceS), new Color(1, 1, 1, 0.45f));
            // cracks
            var crack = Hex("FFFFFF", 0.85f);
            r.Fill(Capsule(cx + 50, cy + 60, cx + 30, cy + 30, 2.5f), crack);
            r.Fill(Capsule(cx + 30, cy + 30, cx + 46, cy + 10, 2.5f), crack);
            r.Fill(Capsule(cx + 30, cy + 30, cx + 8, cy + 36, 2f), crack);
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

        private static void Ui()
        {
            Button("button_green", Hex("7ED957"), Hex("3FA33A"));
            Button("button_blue", Hex("5BC0F8"), Hex("2E7FD0"));
            Button("button_yellow", Hex("FFD84D"), Hex("E09B1E"));
            Button("button_red", Hex("FF6B6B"), Hex("C83B4B"));
            Button("button_purple", Hex("B48CFF"), Hex("7550D0"));
            Button("button_orange", Hex("FFA24C"), Hex("D96A1E"));
            Button("button_white", Hex("FFFFFF"), Hex("C9C3DA"));

            Panel("panel", Hex("FFF8E8"), Hex("F3E3C3"), Hex("D2AE7C"));
            Panel("panel_blue", Hex("4FA7F0"), Hex("3A86DA"), Hex("2A5DA8"));
            Pill("pill_dark", new Color(0.09f, 0.12f, 0.28f, 0.72f));
            Pill("bar_bg", Hex("1E2A55"));
            PillPlain("bar_fill", Color.white);
            Card("card_white", Hex("FFFFFF"), Hex("C9C3DA"));

            var w = new Raster(16, 16);
            w.Fill((x, y) => -10, Color.white);
            w.Save(Root + "ui/white.png");

            var c = new Raster(128, 128);
            c.Fill(Circle(64, 64, 60), Color.white);
            c.Save(Root + "ui/circle.png");

            var ringR = new Raster(128, 128);
            ringR.Fill(Subtract(Circle(64, 64, 60), Circle(64, 64, 48)), Color.white);
            ringR.Save(Root + "ui/ring.png");

            var nodeR = new Raster(160, 176);
            var node = Circle(80, 76, 64);
            nodeR.Shadow(Offset(node, 0, 12), 6, 8, 0.35f);
            nodeR.Part(Offset(node, 0, 14), Hex("C9C3DA"), 6);
            nodeR.Fill(Grow(node, 6), Ink);
            nodeR.Fill(node, VGrad(Hex("FFFFFF"), Hex("E9E4F5"), 12, 140));
            nodeR.Shine(node, 56, 40, 24, 10, 0.8f, -25);
            nodeR.Save(Root + "ui/level_node.png");

            StarSprite("star_full", Hex("FFD84D"), Hex("F2A516"));
            StarSprite("star_empty", Hex("3B4775"), Hex("2B3560"));

            // toggle
            var tb = new Raster(176, 96);
            var trk = RoundRect(88, 46, 80, 38, 38);
            tb.Part(trk, Color.white, 6);
            tb.Save(Root + "ui/toggle_track.png");
            var knob = new Raster(96, 104);
            var kc = Circle(48, 46, 34);
            knob.Shadow(kc, 6, 6, 0.35f);
            knob.Part(kc, VGrad(Hex("FFFFFF"), Hex("E2DDF0"), 10, 80), 6);
            knob.Shine(kc, 36, 30, 14, 7, 0.9f);
            knob.Save(Root + "ui/toggle_knob.png");

            // ribbon title
            var rib = new Raster(512, 160);
            var tailL = Poly(60, 50, 120, 50, 120, 130, 60, 130, 84, 90);
            var tailR = Poly(452, 50, 392, 50, 392, 130, 452, 130, 428, 90);
            rib.Part(tailL, Hex("C83B4B"), 6);
            rib.Part(tailR, Hex("C83B4B"), 6);
            var body = RoundRect(256, 76, 170, 50, 22);
            rib.Shadow(body, 8, 8, 0.3f);
            rib.Part(body, VGrad(Hex("FF7B7B"), Hex("E04B5B"), 26, 126), 6);
            rib.Fill(Subtract(Grow(body, -4), Offset(Grow(body, -4), 0, 6)), new Color(1, 1, 1, 0.6f));
            rib.Save(Root + "ui/ribbon.png");
        }

        private static void Button(string name, Color top, Color side)
        {
            const int w = 160, h = 168;
            var r = new Raster(w, h);
            var face = RoundRect(80, 72, 70, 62, 34);
            var under = Offset(face, 0, 16);
            r.Shadow(Union(face, under), 8, 8, 0.3f);
            r.Part(under, side, 6);
            r.Fill(Grow(face, 6), Ink);
            r.Fill(face, VGrad(Lighten(top, 0.12f), top, 10, 134));
            r.Fill(Subtract(Grow(face, -5), Offset(Grow(face, -5), 0, 8)), new Color(1, 1, 1, 0.65f));
            r.Shine(face, 44, 34, 20, 8, 0.6f, -20);
            r.Save(Root + "ui/" + name + ".png");
        }

        private static void Panel(string name, Color top, Color bottom, Color side)
        {
            const int s = 200;
            var r = new Raster(s, s + 20);
            var face = RoundRect(100, 96, 88, 84, 44);
            var under = Offset(face, 0, 14);
            r.Shadow(Union(face, under), 10, 10, 0.35f);
            r.Part(under, side, 6);
            r.Fill(Grow(face, 6), Ink);
            r.Fill(face, VGrad(top, bottom, 12, 180));
            r.Fill(Subtract(Grow(face, -6), Offset(Grow(face, -6), 0, 8)), new Color(1, 1, 1, 0.7f));
            r.Save(Root + "ui/" + name + ".png");
        }

        private static void Card(string name, Color top, Color side)
        {
            var r = new Raster(160, 176);
            var face = RoundRect(80, 76, 66, 66, 28);
            var under = Offset(face, 0, 14);
            r.Shadow(Union(face, under), 8, 8, 0.3f);
            r.Part(under, side, 6);
            r.Fill(Grow(face, 6), Ink);
            r.Fill(face, top);
            r.Save(Root + "ui/" + name + ".png");
        }

        private static void Pill(string name, Color c)
        {
            var r = new Raster(128, 96);
            r.Fill(RoundRect(64, 48, 60, 40, 40), c);
            r.Save(Root + "ui/" + name + ".png");
        }

        private static void PillPlain(string name, Color c)
        {
            var r = new Raster(96, 64);
            var s = RoundRect(48, 32, 44, 26, 26);
            r.Fill(s, c);
            r.Fill(Intersect(s, RoundRect(48, 20, 36, 6, 6)), new Color(1, 1, 1, 0.6f));
            r.Save(Root + "ui/" + name + ".png");
        }

        private static void StarSprite(string name, Color top, Color bottom)
        {
            var r = new Raster(160, 160);
            var s = Star(80, 84, 70, 34, 5);
            var rounded = Grow(Star(80, 84, 62, 30, 5), 6);
            r.Shadow(rounded, 6, 6, 0.3f);
            r.Fill(Grow(rounded, 6), Ink);
            r.Fill(rounded, VGrad(Lighten(top, 0.2f), bottom, 20, 150));
            r.Shine(rounded, 62, 60, 16, 8, 0.7f);
            r.Save(Root + "ui/" + name + ".png");
            _ = s;
        }

        // ================================================================ icons (white glyphs)

        private static void Icons()
        {
            Icon("pause", Union(RoundRect(46, 64, 12, 36, 6), RoundRect(82, 64, 12, 36, 6)));
            Icon("play", Grow(Poly(46, 28, 46, 100, 100, 64), 4));
            Icon("next", Grow(Union(Poly(36, 30, 36, 98, 76, 64), Poly(66, 30, 66, 98, 106, 64)), 3));
            Icon("back", Union(Grow(Poly(28, 64, 64, 30, 64, 98), 4), RoundRect(78, 64, 26, 12, 6)));
            Icon("close", Union(Rotate(RoundRect(64, 64, 42, 11, 8), 64, 64, 45), Rotate(RoundRect(64, 64, 42, 11, 8), 64, 64, -45)));
            Icon("plus", Union(RoundRect(64, 64, 40, 11, 8), RoundRect(64, 64, 11, 40, 8)));
            Icon("check", Union(Capsule(30, 66, 54, 90, 10), Capsule(54, 90, 98, 40, 10)));
            Icon("home", Union(Grow(Poly(64, 22, 20, 60, 108, 60), 4), Subtract(RoundRect(64, 80, 32, 26, 6), RoundRect(64, 92, 9, 16, 4))));
            Icon("retry", Union(Subtract(Subtract(Circle(64, 66, 38), Circle(64, 66, 24)), Poly(64, 66, 120, 20, 120, 66)), Grow(Poly(92, 18, 104, 56, 66, 46), 3)));
            Icon("gear", Gear());
            Icon("hint", Union(Circle(64, 50, 32), RoundRect(64, 88, 16, 10, 4), RoundRect(64, 106, 12, 6, 4)), (r) =>
            {
                r.Fill(Capsule(46, 46, 54, 34, 4), new Color(1, 0.9f, 0.4f, 1));
            });
            Icon("shuffle", Union(
                Capsule(22, 40, 50, 40, 8), Capsule(50, 40, 78, 88, 8), Capsule(78, 88, 92, 88, 8),
                Capsule(22, 88, 50, 88, 8), Capsule(50, 88, 78, 40, 8), Capsule(78, 40, 92, 40, 8),
                Grow(Poly(92, 24, 112, 40, 92, 56), 3), Grow(Poly(92, 72, 112, 88, 92, 104), 3)));
            Icon("freeze", Snowflake());
            Sdf rightHalf = (x, y) => 78 - x;
            Icon("sound", Union(RoundRect(34, 64, 14, 18, 4), Grow(Poly(40, 50, 70, 26, 70, 102, 40, 78), 2),
                Intersect(Subtract(Circle(72, 64, 28), Circle(72, 64, 19)), rightHalf),
                Intersect(Subtract(Circle(72, 64, 46), Circle(72, 64, 37)), rightHalf)));
            Icon("mute", Union(RoundRect(34, 64, 14, 18, 4), Grow(Poly(40, 50, 70, 26, 70, 102, 40, 78), 2),
                Rotate(RoundRect(94, 64, 20, 6, 5), 94, 64, 45), Rotate(RoundRect(94, 64, 20, 6, 5), 94, 64, -45)));
            Icon("music", Union(Ellipse(44, 92, 18, 14), Ellipse(92, 82, 18, 14), RoundRect(58, 56, 6, 38, 3), RoundRect(106, 46, 6, 38, 3),
                Rotate(RoundRect(82, 26, 26, 8, 4), 82, 26, -12)));
            Icon("vibrate", Union(Subtract(RoundRect(64, 64, 24, 40, 8), RoundRect(64, 62, 15, 28, 3)), Circle(64, 96, 4),
                Capsule(22, 46, 22, 82, 5), Capsule(106, 46, 106, 82, 5), Capsule(10, 54, 10, 74, 4), Capsule(118, 54, 118, 74, 4)));
            Icon("globe", Union(Subtract(Circle(64, 64, 44), Circle(64, 64, 35)),
                Subtract(Ellipse(64, 64, 20, 44), Ellipse(64, 64, 12, 36)), RoundRect(64, 64, 40, 4, 2),
                Intersect(RoundRect(64, 44, 40, 3, 2), Circle(64, 64, 40)), Intersect(RoundRect(64, 84, 40, 3, 2), Circle(64, 64, 40))));
            Icon("photo", Union(Subtract(RoundRect(64, 64, 46, 38, 10), RoundRect(64, 64, 36, 28, 4)),
                Intersect(Poly(28, 92, 56, 58, 76, 80, 88, 68, 104, 92), RoundRect(64, 64, 36, 28, 4)), Circle(84, 48, 8)));
            Icon("trash", Union(Subtract(Poly(34, 42, 94, 42, 88, 108, 40, 108), Union(RoundRect(54, 76, 3, 22, 2), RoundRect(74, 76, 3, 22, 2))),
                RoundRect(64, 32, 38, 6, 3), RoundRect(64, 22, 12, 6, 3)));
            Icon("lock", Union(RoundRect(64, 80, 34, 28, 8), Subtract(Subtract(Circle(64, 50, 26), Circle(64, 50, 15)), RoundRect(64, 70, 30, 14, 0))));
            Icon("star", Grow(Star(64, 68, 50, 24, 5), 3));
            Icon("clock", Union(Subtract(Circle(64, 66, 42), Circle(64, 66, 32)), Capsule(64, 66, 64, 44, 5), Capsule(64, 66, 80, 74, 5), RoundRect(64, 18, 14, 6, 3)));
            Icon("info", Union(Circle(64, 34, 10), RoundRect(64, 78, 10, 30, 6)));
            Icon("trophy", Union(Subtract(Poly(32, 26, 96, 26, 90, 62, 64, 80, 38, 62), Circle(64, 10, 1)), RoundRect(64, 92, 8, 12, 2), RoundRect(64, 108, 26, 7, 4),
                Subtract(Circle(30, 44, 16), Circle(30, 44, 8)), Subtract(Circle(98, 44, 16), Circle(98, 44, 8))));
        }

        private static Sdf Gear()
        {
            Sdf teeth = (x, y) =>
            {
                float a = Mathf.Atan2(y - 64, x - 64);
                float d = Mathf.Sqrt((x - 64) * (x - 64) + (y - 64) * (y - 64));
                float wave = Mathf.Clamp(Mathf.Cos(a * 8) * 3f, -1f, 1f);
                return d - (38 + wave * 9);
            };
            return Subtract(teeth, Circle(64, 64, 15));
        }

        private static Sdf Snowflake()
        {
            var arms = new Sdf[9];
            for (int i = 0; i < 3; i++)
            {
                float deg = i * 60;
                arms[i] = Rotate(RoundRect(64, 64, 46, 6, 5), 64, 64, deg);
                arms[3 + i] = Rotate(Union(Capsule(98, 64, 108, 52, 5), Capsule(98, 64, 108, 76, 5)), 64, 64, deg);
                arms[6 + i] = Rotate(Union(Capsule(30, 64, 20, 52, 5), Capsule(30, 64, 20, 76, 5)), 64, 64, deg);
            }
            return Union(arms);
        }

        private static void Icon(string name, Sdf glyph, System.Action<Raster> extra = null)
        {
            var r = new Raster(128, 128);
            r.Fill(Offset(Grow(glyph, 1), 0, 5), new Color(0.05f, 0.05f, 0.2f, 0.35f), 2);
            r.Fill(glyph, Color.white);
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
            var r = new Raster(s, s);
            r.Fill((x, y) => -10, Hex("2F57B8"));
            var rng = new System.Random(42);
            var light = Hex("3A66C8");
            var lighter = Hex("4473D3");
            for (int i = 0; i < 26; i++)
            {
                float x = (float)rng.NextDouble() * s, y = (float)rng.NextDouble() * s;
                int kind = rng.Next(4);
                float rot = (float)rng.NextDouble() * 360f;
                var col = rng.Next(2) == 0 ? light : lighter;
                for (int ox = -1; ox <= 1; ox++)
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        float px = x + ox * s, py = y + oy * s;
                        if (px < -80 || px > s + 80 || py < -80 || py > s + 80) continue;
                        Sdf shape = kind switch
                        {
                            0 => Rotate(Union(Capsule(px, py, px, py - 40, 5), Ellipse(px - 14, py - 26, 14, 6), Ellipse(px + 14, py - 34, 14, 6), Ellipse(px - 12, py - 44, 12, 5)), px, py, rot),
                            1 => Circle(px, py, 10 + (float)rng.NextDouble() * 8),
                            2 => Rotate(Ellipse(px, py, 26, 10), px, py, rot),
                            _ => Grow(Star(px, py, 16, 7, 5, rot), 3),
                        };
                        r.Fill(shape, col);
                    }
            }
            r.Save(Root + "ui/bg_pattern.png");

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
