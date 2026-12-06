using System.Collections.Generic;
using UnityEngine;
using static PicPair.EditorTools.Raster;

namespace PicPair.EditorTools
{
    /// <summary>
    /// 30 original chibi creatures built from simple parts (body, ears, crest, back item, face).
    /// Designs are original to PicPair; they are not based on any existing franchise character.
    /// </summary>
    public static class Creatures
    {
        public enum Shape { Round, Egg, Wide, Drop, Square, Ghost, Cloud, StarBody }
        public enum Ears { None, Cat, Round, Long, Floppy, Fins, Horns }
        public enum Top { None, Flame, Sprout, Crystal, Tuft, Antenna, Horn, Leaf, Moon, Mushroom }
        public enum Back { None, Wings, BatWings, Shell, LeafTail, Bubbles, SunRays, Tentacles, Bolt }
        public enum Eyes { Big, Sparkle, Happy, Sleepy, Dot }
        public enum Mouth { Smile, Cat, Open, Fang, Tiny, Beak }
        public enum Pattern { None, Spots, Stripes, Mask }
        public enum Accessory { None, TopHat, Beanie, Bow, Collar, Cap }

        public sealed class Spec
        {
            public string Id;
            public string Body, Belly, Accent = "FFFFFF", EarInner = "FFB3C7", Iris = "2E7FD0", Cheek = "FF8FA3";
            public Shape Shape;
            public Ears Ears;
            public Top Top;
            public Back Back;
            public Eyes Eyes;
            public Mouth Mouth;
            public Pattern Pattern;
            public Accessory Accessory;
        }

        public static readonly List<Spec> All = new List<Spec>
        {
            new Spec { Id = "emberpup", Body = "FF7A45", Belly = "FFE0B8", Shape = Shape.Round, Ears = Ears.Round, EarInner = "FFB38A", Top = Top.Flame, Accent = "FFD23F", Eyes = Eyes.Big, Mouth = Mouth.Smile, Cheek = "FF4D6D" },
            new Spec { Id = "bubblefin", Body = "5BC8FF", Belly = "E4F7FF", Shape = Shape.Drop, Ears = Ears.Fins, Accent = "2E9BE0", Back = Back.Bubbles, Eyes = Eyes.Sparkle, Iris = "2E7FD0", Mouth = Mouth.Tiny, Cheek = "FF9EC4" },
            new Spec { Id = "sproutle", Body = "8BDB5E", Belly = "F0FFD8", Shape = Shape.Round, Top = Top.Sprout, Accent = "4FAF3C", Eyes = Eyes.Big, Mouth = Mouth.Smile },
            new Spec { Id = "zippit", Body = "3FD1C1", Belly = "E0FFF9", Shape = Shape.Square, Top = Top.Antenna, Accent = "FFE14D", Back = Back.Bolt, Eyes = Eyes.Dot, Mouth = Mouth.Cat, Cheek = "FFB347" },
            new Spec { Id = "frostbun", Body = "EAF6FF", Shape = Shape.Egg, Ears = Ears.Long, EarInner = "BFE3FF", Top = Top.Crystal, Accent = "8FD3FF", Eyes = Eyes.Sparkle, Iris = "4AA8FF", Mouth = Mouth.Tiny, Cheek = "A8D8FF" },
            new Spec { Id = "pebbo", Body = "A3A8B8", Shape = Shape.Square, Top = Top.Tuft, Accent = "7CC45A", Pattern = Pattern.Spots, Eyes = Eyes.Sleepy, Mouth = Mouth.Smile, Cheek = "FFA3B5" },
            new Spec { Id = "wispy", Body = "C9B6FF", Shape = Shape.Ghost, Eyes = Eyes.Big, Mouth = Mouth.Open, Cheek = "FF9ED2" },
            new Spec { Id = "nimbo", Body = "FFFFFF", Shape = Shape.Cloud, Back = Back.Wings, Accent = "D6ECFF", Eyes = Eyes.Happy, Mouth = Mouth.Smile, Cheek = "FFB3C7" },
            new Spec { Id = "mossbear", Body = "A9744F", Belly = "E8C8A0", Shape = Shape.Round, Ears = Ears.Round, EarInner = "E8C8A0", Top = Top.Leaf, Accent = "6CC24A", Eyes = Eyes.Dot, Mouth = Mouth.Smile },
            new Spec { Id = "coralie", Body = "FF8FB1", Shape = Shape.Round, Back = Back.Tentacles, Top = Top.Crystal, Accent = "FFD1E0", Eyes = Eyes.Sparkle, Iris = "D9467A", Mouth = Mouth.Smile, Cheek = "FF5C8A" },
            new Spec { Id = "lumoth", Body = "FFE680", Shape = Shape.Egg, Back = Back.Wings, Accent = "FFF6CC", Top = Top.Antenna, Pattern = Pattern.Stripes, Eyes = Eyes.Big, Mouth = Mouth.Tiny },
            new Spec { Id = "shelly", Body = "9EE6C4", Shape = Shape.Wide, Back = Back.Shell, Accent = "F5A65B", Eyes = Eyes.Dot, Mouth = Mouth.Smile, Cheek = "FF9EB0" },
            new Spec { Id = "blazecat", Body = "D94CA8", Shape = Shape.Round, Ears = Ears.Cat, EarInner = "FFB3E1", Top = Top.Flame, Accent = "6FD3FF", Eyes = Eyes.Sparkle, Iris = "E0A800", Mouth = Mouth.Cat, Cheek = "FF8FD0" },
            new Spec { Id = "splashpup", Body = "4A6FE3", Belly = "C9D9FF", Shape = Shape.Round, Ears = Ears.Floppy, Accent = "2F4FB8", Back = Back.Bubbles, Eyes = Eyes.Big, Mouth = Mouth.Open },
            new Spec { Id = "thistlo", Body = "6DBF73", Belly = "E6FFD9", Shape = Shape.Round, Top = Top.Crystal, Accent = "B07CFF", Eyes = Eyes.Happy, Mouth = Mouth.Smile },
            new Spec { Id = "mochi", Body = "FFE9D6", Shape = Shape.Wide, Ears = Ears.Horns, Accent = "FFB37A", Eyes = Eyes.Dot, Mouth = Mouth.Cat, Cheek = "FF9EB0" },
            new Spec { Id = "buzzlet", Body = "FFC93D", Shape = Shape.Round, Pattern = Pattern.Stripes, Back = Back.Wings, Top = Top.Antenna, Accent = "DFF4FF", Eyes = Eyes.Big, Mouth = Mouth.Smile },
            new Spec { Id = "glacio", Body = "7FD0FF", Shape = Shape.Square, Top = Top.Crystal, Accent = "DDF5FF", Eyes = Eyes.Sparkle, Iris = "1E6FD0", Mouth = Mouth.Fang, Cheek = "B5E2FF" },
            new Spec { Id = "dusky", Body = "3C3F8F", Shape = Shape.Round, Ears = Ears.Cat, EarInner = "8F7CFF", Top = Top.Moon, Accent = "FFE680", Eyes = Eyes.Sparkle, Iris = "E0A800", Mouth = Mouth.Cat, Cheek = "8F7CFF" },
            new Spec { Id = "sunbo", Body = "FFB347", Shape = Shape.Round, Back = Back.SunRays, Accent = "FFE14D", Eyes = Eyes.Happy, Mouth = Mouth.Open, Cheek = "FF6B6B" },
            new Spec { Id = "leafox", Body = "5FC46A", Belly = "FFF6D8", Shape = Shape.Egg, Ears = Ears.Cat, EarInner = "D9FFC8", Back = Back.LeafTail, Accent = "3FA34D", Eyes = Eyes.Big, Mouth = Mouth.Cat },
            new Spec { Id = "magmo", Body = "8C5A3C", Shape = Shape.Wide, Pattern = Pattern.Spots, Top = Top.Horn, Accent = "FF8A3D", Eyes = Eyes.Dot, Mouth = Mouth.Fang },
            new Spec { Id = "puffbo", Body = "39406A", Belly = "FFFFFF", Shape = Shape.Egg, Back = Back.Wings, Accent = "4C5590", Eyes = Eyes.Big, Mouth = Mouth.Beak },
            new Spec { Id = "jellyb", Body = "B8F06A", Shape = Shape.Drop, Back = Back.Bubbles, Accent = "E8FFC2", Eyes = Eyes.Dot, Mouth = Mouth.Smile },
            new Spec { Id = "starly", Body = "FFD84D", Shape = Shape.StarBody, Eyes = Eyes.Happy, Mouth = Mouth.Smile, Cheek = "FF8F6B" },
            new Spec { Id = "batbit", Body = "9B6BD6", Shape = Shape.Round, Back = Back.BatWings, Accent = "6E45B0", Ears = Ears.Cat, EarInner = "D6B8FF", Eyes = Eyes.Big, Mouth = Mouth.Fang },
            new Spec { Id = "rhinoo", Body = "8E9BB5", Shape = Shape.Square, Top = Top.Horn, Accent = "FFF3D6", Ears = Ears.Round, EarInner = "C9D2E6", Eyes = Eyes.Dot, Mouth = Mouth.Smile },
            new Spec { Id = "mushi", Body = "FFF1DC", Shape = Shape.Round, Top = Top.Mushroom, Accent = "E8433F", Eyes = Eyes.Big, Mouth = Mouth.Tiny, Cheek = "FF9EB0" },
            new Spec { Id = "snowpup", Body = "FFFFFF", Shape = Shape.Round, Ears = Ears.Floppy, Accent = "8FD3FF", Pattern = Pattern.Mask, Eyes = Eyes.Big, Mouth = Mouth.Open },
            new Spec { Id = "honeycub", Body = "FFB020", Belly = "FFE9A8", Shape = Shape.Round, Ears = Ears.Round, EarInner = "FFE08A", Top = Top.Tuft, Accent = "FFD45E", Eyes = Eyes.Dot, Mouth = Mouth.Smile },
        };

        static Creatures()
        {
            var acc = new Dictionary<string, Accessory>
            {
                ["puffbo"] = Accessory.TopHat, ["shelly"] = Accessory.Beanie, ["wispy"] = Accessory.Bow, ["starly"] = Accessory.Bow,
                ["jellyb"] = Accessory.Cap, ["snowpup"] = Accessory.Collar, ["dusky"] = Accessory.Collar, ["mochi"] = Accessory.Collar,
                ["blazecat"] = Accessory.Collar, ["zippit"] = Accessory.Cap, ["sunbo"] = Accessory.Collar, ["splashpup"] = Accessory.Beanie,
            };
            foreach (var s in All) if (acc.TryGetValue(s.Id, out var a)) s.Accessory = a;
        }

        private const float Cx = 128f, Cy = 150f;

        public static void GenerateAll(string folder)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var r = Draw(All[i]);
                r.Save(folder + "c" + i.ToString("00") + "_" + All[i].Id + ".png");
            }
        }

        public static Raster Draw(Spec s)
        {
            var r = new Raster(256, 256) { Zoom = 0.8f, Relief = true, ReliefRadius = 58f, ReliefInk = 0.58f, Gloss = 0.32f, SpecPower = 22f, Ambient = 0.6f };
            var body = Hex(s.Body);
            var accent = Hex(s.Accent);
            var bodyS = BodyShape(s.Shape);

            // ground shadow
            r.Fill(Ellipse(Cx, 236, 70, 10), new Color(0.05f, 0.04f, 0.15f, 0.28f), 6);

            DrawBack(r, s, body, accent);
            DrawEars(r, s, body);

            r.Part(bodyS, Lit(body, Cx, Cy, 84f), 7);
            if (!string.IsNullOrEmpty(s.Belly))
                r.Fill(Intersect(Ellipse(Cx, Cy + 44, 52, 40), Grow(bodyS, -1)), Lit(Hex(s.Belly), Cx, Cy + 44, 50, 0.6f));
            DrawPattern(r, s, bodyS, body, accent);
            DrawStitch(r, s, bodyS, body);
            DrawTop(r, s, body, accent);
            DrawFace(r, s);
            DrawAccessory(r, s, bodyS);
            r.Shine(bodyS, Cx - 44, Cy - 46, 24, 11, 0.55f, -30f);
            if (s.Back == Back.Bubbles)
            {
                foreach (var (x, y, rad) in new[] { (34f, 70f, 12f), (220f, 58f, 9f), (226f, 120f, 6f), (22f, 120f, 7f) })
                {
                    r.Fill(Subtract(Circle(x, y, rad), Circle(x, y, rad - 3)), new Color(1, 1, 1, 0.9f));
                    r.Fill(Circle(x, y, rad - 3), new Color(0.7f, 0.9f, 1f, 0.35f));
                    r.Fill(Circle(x - rad * 0.35f, y - rad * 0.35f, rad * 0.25f), Color.white);
                }
            }
            return r;
        }

        private static Sdf BodyShape(Shape shape)
        {
            switch (shape)
            {
                case Shape.Egg: return Ellipse(Cx, Cy, 72, 84);
                case Shape.Wide: return Ellipse(Cx, Cy + 12, 94, 70);
                case Shape.Square: return RoundRect(Cx, Cy, 80, 76, 38);
                case Shape.Drop: return SmoothUnion(Circle(Cx, Cy + 14, 76), Poly(Cx, Cy - 112, Cx - 46, Cy - 30, Cx + 46, Cy - 30), 26);
                case Shape.Ghost:
                {
                    Sdf top = Union(Circle(Cx, Cy - 20, 76), RoundRect(Cx, Cy + 26, 76, 50, 10));
                    Sdf lobes = Union(Circle(Cx - 52, Cy + 72, 24), Circle(Cx, Cy + 76, 26), Circle(Cx + 52, Cy + 72, 24));
                    return Subtract(SmoothUnion(top, lobes, 6), Union(Circle(Cx - 26, Cy + 96, 14), Circle(Cx + 26, Cy + 96, 14)));
                }
                case Shape.Cloud:
                    return Union(Circle(Cx, Cy - 20, 58), Circle(Cx - 56, Cy + 8, 44), Circle(Cx + 56, Cy + 8, 44), RoundRect(Cx, Cy + 30, 92, 44, 44));
                case Shape.StarBody:
                    return Grow(Star(Cx, Cy + 4, 92, 50, 5), 14);
                default: return Circle(Cx, Cy, 82);
            }
        }

        private static void DrawEars(Raster r, Spec s, Color body)
        {
            var inner = Hex(s.EarInner);
            var lit = Lit(body, Cx, Cy - 60, 60);
            switch (s.Ears)
            {
                case Ears.Cat:
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = Cx + side * 50;
                        var ear = Grow(Poly(x - side * 34, Cy - 40, x + side * 18, Cy - 112, x + side * 30, Cy - 30), 6);
                        r.Part(ear, lit, 7);
                        r.Fill(Grow(Poly(x - side * 14, Cy - 50, x + side * 14, Cy - 94, x + side * 20, Cy - 46), 3), inner);
                    }
                    break;
                case Ears.Round:
                    foreach (int side in new[] { -1, 1 })
                    {
                        r.Part(Circle(Cx + side * 58, Cy - 64, 28), lit, 7);
                        r.Fill(Circle(Cx + side * 58, Cy - 62, 15), inner);
                    }
                    break;
                case Ears.Long:
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = Cx + side * 32;
                        r.Part(Rotate(Ellipse(x, Cy - 106, 20, 50), x, Cy - 70, side * 12), lit, 7);
                        r.Fill(Rotate(Ellipse(x, Cy - 104, 10, 36), x, Cy - 70, side * 12), inner);
                    }
                    break;
                case Ears.Floppy:
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = Cx + side * 78;
                        r.Part(Rotate(Ellipse(x, Cy - 6, 24, 46), x, Cy - 40, side * -22), Lit(Hex(s.Accent), x, Cy, 40), 7);
                    }
                    break;
                case Ears.Fins:
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = Cx + side * 70;
                        r.Part(Grow(Poly(x, Cy - 6, x + side * 46, Cy - 30, x + side * 40, Cy + 30), 5), Lit(Hex(s.Accent), x, Cy, 40), 7);
                    }
                    break;
                case Ears.Horns:
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = Cx + side * 46;
                        r.Part(Grow(Poly(x - 14, Cy - 52, x + side * 10, Cy - 96, x + 14, Cy - 52), 6), Lit(Hex(s.Accent), x, Cy - 70, 30), 7);
                    }
                    break;
            }
        }

        private static void DrawBack(Raster r, Spec s, Color body, Color accent)
        {
            switch (s.Back)
            {
                case Back.Wings:
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = Cx + side * 84;
                        var w = Union(Rotate(Ellipse(x, Cy - 20, 34, 22), x, Cy - 20, side * -30), Rotate(Ellipse(x + side * 6, Cy + 10, 26, 16), x, Cy + 10, side * -10));
                        r.Part(w, Lit(accent, x, Cy, 40, 0.6f), 7);
                    }
                    break;
                case Back.BatWings:
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = Cx + side * 60;
                        var w = Subtract(Grow(Poly(x, Cy - 40, x + side * 64, Cy - 70, x + side * 62, Cy + 30), 4),
                            Union(Circle(x + side * 30, Cy + 26, 16), Circle(x + side * 58, Cy + 40, 14)));
                        r.Part(w, Lit(accent, x, Cy, 50), 7);
                    }
                    break;
                case Back.Shell:
                {
                    var shell = Circle(Cx + 40, Cy - 30, 70);
                    r.Part(shell, Lit(accent, Cx + 40, Cy - 30, 70), 7);
                    for (int i = 0; i < 3; i++)
                    {
                        float rad = 52 - i * 17;
                        r.Fill(Subtract(Circle(Cx + 40 + i * 6, Cy - 30 - i * 4, rad), Circle(Cx + 40 + i * 6, Cy - 30 - i * 4, rad - 5)), Darken(accent, 0.25f));
                    }
                    break;
                }
                case Back.LeafTail:
                {
                    var leaf = Rotate(Ellipse(Cx + 92, Cy - 10, 26, 58), Cx + 92, Cy - 10, 35);
                    r.Part(leaf, Lit(accent, Cx + 92, Cy, 50), 7);
                    r.Fill(Rotate(RoundRect(Cx + 92, Cy - 10, 3, 48, 2), Cx + 92, Cy - 10, 35), Darken(accent, 0.3f));
                    break;
                }
                case Back.SunRays:
                    r.Part(Grow(Star(Cx, Cy, 120, 86, 12, -90), 4), Lit(accent, Cx, Cy, 110, 0.5f), 7);
                    break;
                case Back.Tentacles:
                    for (int i = 0; i < 4; i++)
                    {
                        float x = Cx - 54 + i * 36;
                        r.Part(Capsule(x, Cy + 40, x + (i < 2 ? -10 : 10), Cy + 92, 17), Lit(Darken(body, 0.08f), x, Cy + 70, 30), 7);
                    }
                    break;
                case Back.Bolt:
                    r.Part(Grow(Poly(Cx + 70, Cy - 10, Cx + 120, Cy - 40, Cx + 104, Cy - 10, Cx + 126, Cy + 4, Cx + 76, Cy + 34, Cx + 92, Cy + 4), 3), Lit(accent, Cx + 100, Cy, 40, 0.5f), 7);
                    break;
            }
        }

        private static void DrawPattern(Raster r, Spec s, Sdf bodyS, Color body, Color accent)
        {
            var clip = Grow(bodyS, -1);
            switch (s.Pattern)
            {
                case Pattern.Spots:
                {
                    var c = s.Id == "magmo" ? accent : Darken(body, 0.18f);
                    r.Fill(Intersect(Union(Circle(Cx - 60, Cy - 30, 14), Circle(Cx + 62, Cy - 10, 12), Circle(Cx + 40, Cy + 52, 10), Circle(Cx - 46, Cy + 46, 9), Circle(Cx + 20, Cy - 70, 8)), clip), c);
                    break;
                }
                case Pattern.Stripes:
                {
                    var stripe = s.Id == "buzzlet" ? Hex("3A3150") : Darken(body, 0.15f);
                    r.Fill(Intersect(Union(RoundRect(Cx, Cy + 40, 120, 10, 5), RoundRect(Cx, Cy + 70, 120, 10, 5), RoundRect(Cx, Cy - 64, 120, 8, 4)), clip), stripe);
                    break;
                }
                case Pattern.Mask:
                    r.Fill(Intersect(Union(Ellipse(Cx - 34, Cy - 2, 32, 26), Ellipse(Cx + 34, Cy - 2, 32, 26)), clip), accent);
                    break;
            }
        }

        private static void DrawTop(Raster r, Spec s, Color body, Color accent)
        {
            float topY = s.Shape == Shape.Wide ? Cy - 52 : (s.Shape == Shape.Egg ? Cy - 80 : Cy - 76);
            switch (s.Top)
            {
                case Top.Flame:
                {
                    var outer = SmoothUnion(Circle(Cx, topY - 8, 26), Poly(Cx - 8, topY - 78, Cx - 24, topY - 12, Cx + 24, topY - 12), 14);
                    var side1 = SmoothUnion(Circle(Cx - 24, topY, 14), Poly(Cx - 40, topY - 44, Cx - 34, topY, Cx - 12, topY), 8);
                    var side2 = SmoothUnion(Circle(Cx + 24, topY, 14), Poly(Cx + 42, topY - 40, Cx + 12, topY, Cx + 34, topY), 8);
                    var flame = Union(outer, side1, side2);
                    var flameCol = s.Id == "blazecat" ? Hex("4FB8FF") : Hex("FF5A3C");
                    r.Part(flame, VGrad(Lighten(flameCol, 0.2f), flameCol, topY - 80, topY + 10), 7);
                    r.Fill(SmoothUnion(Circle(Cx, topY - 2, 13), Poly(Cx - 4, topY - 44, Cx - 12, topY - 4, Cx + 12, topY - 4), 8), accent);
                    break;
                }
                case Top.Sprout:
                    r.Part(Capsule(Cx, topY + 6, Cx + 2, topY - 30, 5), Hex("4FAF3C"), 6);
                    r.Part(Rotate(Ellipse(Cx - 26, topY - 36, 26, 13), Cx - 26, topY - 36, -25), Lit(accent, Cx - 26, topY - 36, 26), 6);
                    r.Part(Rotate(Ellipse(Cx + 28, topY - 42, 28, 14), Cx + 28, topY - 42, 25), Lit(Lighten(accent, 0.2f), Cx + 28, topY - 42, 26), 6);
                    break;
                case Top.Crystal:
                    foreach (var (dx, h, w) in new[] { (-30f, 40f, 14f), (30f, 40f, 14f), (0f, 62f, 18f) })
                    {
                        var gem = Poly(Cx + dx, topY - h, Cx + dx - w, topY - h * 0.45f, Cx + dx, topY + 14, Cx + dx + w, topY - h * 0.45f);
                        r.Part(Grow(gem, 2), Lit(accent, Cx + dx, topY - h / 2, h), 6);
                        r.Fill(Poly(Cx + dx - 3, topY - h + 10, Cx + dx - w + 6, topY - h * 0.45f, Cx + dx - 3, topY), new Color(1, 1, 1, 0.55f));
                    }
                    break;
                case Top.Tuft:
                    foreach (var (dx, rot) in new[] { (-18f, -30f), (0f, 0f), (18f, 30f) })
                        r.Part(Rotate(Ellipse(Cx + dx, topY - 14, 12, 24), Cx + dx, topY + 4, rot), Lit(accent, Cx + dx, topY - 14, 20), 6);
                    break;
                case Top.Antenna:
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = Cx + side * 26;
                        r.Part(Capsule(x, topY + 8, x + side * 18, topY - 40, 4), Hex("3A3150"), 5);
                        var ballCol = s.Id == "buzzlet" ? Hex("3A3150") : accent;
                        r.Part(Circle(x + side * 18, topY - 46, 13), Lit(ballCol, x + side * 18, topY - 46, 12), 6);
                    }
                    break;
                case Top.Horn:
                {
                    var horn = Grow(Poly(Cx - 18, topY + 18, Cx + 4, topY - 38, Cx + 18, topY + 18), 5);
                    r.Part(horn, Lit(accent, Cx, topY, 30), 7);
                    r.Fill(Intersect(RoundRect(Cx, topY + 2, 30, 3, 2), horn), Darken(accent, 0.2f));
                    break;
                }
                case Top.Leaf:
                {
                    var leaf = Rotate(Ellipse(Cx + 20, topY - 18, 36, 18), Cx + 20, topY - 18, -20);
                    r.Part(leaf, Lit(accent, Cx + 20, topY - 18, 30), 6);
                    r.Fill(Rotate(RoundRect(Cx + 20, topY - 18, 28, 2.5f, 2), Cx + 20, topY - 18, -20), Darken(accent, 0.3f));
                    break;
                }
                case Top.Moon:
                {
                    var moon = Subtract(Circle(Cx, Cy - 48, 18), Circle(Cx + 10, Cy - 54, 15));
                    r.Fill(moon, accent);
                    break;
                }
                case Top.Mushroom:
                {
                    var cap = Union(Intersect(Ellipse(Cx, topY + 10, 112, 74), RoundRect(Cx, topY - 40, 130, 64, 0)), RoundRect(Cx, topY + 16, 112, 12, 12));
                    r.Part(cap, Lit(accent, Cx, topY - 10, 80), 7);
                    r.Fill(Intersect(Union(Circle(Cx - 50, topY - 14, 14), Circle(Cx + 2, topY - 40, 16), Circle(Cx + 54, topY - 10, 12), Circle(Cx - 12, topY + 6, 8)), cap), Hex("FFF6E6"));
                    r.Shine(cap, Cx - 50, topY - 40, 24, 9, 0.5f, -20);
                    break;
                }
            }
        }

        private static void DrawFace(Raster r, Spec s)
        {
            float ey = s.Shape == Shape.Wide ? Cy + 8 : (s.Shape == Shape.StarBody ? Cy + 6 : Cy - 2);
            if (s.Shape == Shape.Ghost) ey = Cy - 18;
            if (s.Shape == Shape.Drop) ey = Cy + 12;
            float ex = s.Shape == Shape.Wide ? 38 : 32;
            var ink = Ink;

            foreach (int side in new[] { -1, 1 })
            {
                float x = Cx + side * ex;
                switch (s.Eyes)
                {
                    case Eyes.Big:
                        r.Fill(Ellipse(x, ey, 12, 16), ink);
                        r.Fill(Circle(x - 4, ey - 6, 5), Color.white);
                        r.Fill(Circle(x + 4, ey + 6, 2.5f), Color.white);
                        break;
                    case Eyes.Sparkle:
                        r.Fill(Ellipse(x, ey, 14, 18), ink);
                        r.Fill(Intersect(Ellipse(x, ey + 2, 10, 14), (px, py) => (ey - 2) - py), Hex(s.Iris));
                        r.Fill(Circle(x - 5, ey - 7, 6), Color.white);
                        r.Fill(Circle(x + 5, ey + 7, 3), Color.white);
                        break;
                    case Eyes.Happy:
                        r.Fill(Intersect(Subtract(Circle(x, ey + 6, 14), Circle(x, ey + 6, 8)), (px, py) => py - (ey + 6)), ink);
                        break;
                    case Eyes.Sleepy:
                        r.Fill(Intersect(Subtract(Circle(x, ey - 6, 13), Circle(x, ey - 6, 7)), (px, py) => (ey - 6) - py), ink);
                        break;
                    case Eyes.Dot:
                        r.Fill(Circle(x, ey, 10), ink);
                        r.Fill(Circle(x - 3, ey - 4, 3.5f), Color.white);
                        break;
                }
                r.Fill(Ellipse(Cx + side * (ex + 22), ey + 22, 14, 9), WithA(Hex(s.Cheek), 0.65f));
            }

            float my = ey + 28;
            switch (s.Mouth)
            {
                case Mouth.Smile:
                    r.Fill(Intersect(Subtract(Circle(Cx, my - 8, 12), Circle(Cx, my - 8, 7)), (px, py) => (my - 6) - py), ink);
                    break;
                case Mouth.Cat:
                    foreach (int side in new[] { -1, 1 })
                        r.Fill(Intersect(Subtract(Circle(Cx + side * 8, my - 4, 9), Circle(Cx + side * 8, my - 4, 4.5f)), (px, py) => (my - 4) - py), ink);
                    break;
                case Mouth.Open:
                {
                    var m = Intersect(Circle(Cx, my - 8, 15), (px, py) => (my - 8) - py);
                    r.Fill(Grow(m, 2), ink);
                    r.Fill(Intersect(Circle(Cx, my + 8, 9), Grow(m, -2)), Hex("FF6B8B"));
                    break;
                }
                case Mouth.Fang:
                    r.Fill(Intersect(Subtract(Circle(Cx, my - 10, 14), Circle(Cx, my - 10, 9)), (px, py) => (my - 8) - py), ink);
                    r.Fill(Grow(Poly(Cx + 6, my - 1, Cx + 14, my - 3, Cx + 11, my + 8), 1), Color.white);
                    break;
                case Mouth.Tiny:
                    r.Fill(Ellipse(Cx, my - 2, 6, 5), ink);
                    break;
                case Mouth.Beak:
                    r.Part(Grow(Poly(Cx - 16, my - 10, Cx + 16, my - 10, Cx, my + 8), 4), Lit(Hex("FFA24C"), Cx, my, 16), 5);
                    break;
            }
        }
        /// <summary>Plush-toy seam: a dashed stitch down the belly.</summary>
        private static void DrawStitch(Raster r, Spec s, Sdf bodyS, Color body)
        {
            if (s.Shape == Shape.Cloud || s.Shape == Shape.StarBody || s.Back == Back.Shell) return;
            float y0 = (s.Shape == Shape.Wide ? Cy + 8 : (s.Shape == Shape.Ghost ? Cy - 18 : (s.Shape == Shape.Drop ? Cy + 12 : Cy - 2))) + 48;
            Sdf seam = (x, y) =>
            {
                float line = Mathf.Abs(x - Cx) - 2.6f;
                float dash = Mathf.Abs(Mathf.Repeat(y - y0, 15f) - 7.5f) - 4.5f;
                return Mathf.Max(Mathf.Max(line, dash), y0 - y);
            };
            r.Fill(Intersect(seam, Grow(bodyS, -12)), WithA(Darken(body, 0.35f), 0.85f));
        }

        private static void DrawAccessory(Raster r, Spec s, Sdf bodyS)
        {
            float topY = s.Shape == Shape.Wide ? Cy - 52 : (s.Shape == Shape.Egg ? Cy - 80 : Cy - 76);
            if (s.Shape == Shape.Ghost) topY = Cy - 92;
            if (s.Shape == Shape.StarBody) topY = Cy - 70;
            switch (s.Accessory)
            {
                case Accessory.TopHat:
                    r.Part(RoundRect(Cx, topY + 6, 56, 9, 8), Hex("33384F"), 6);
                    r.Part(RoundRect(Cx, topY - 30, 36, 36, 8), Hex("3B415C"), 6);
                    r.Fill(RoundRect(Cx, topY - 4, 36, 7, 2), Hex("E8504A"));
                    break;
                case Accessory.Beanie:
                {
                    var dome = Intersect(Circle(Cx, topY + 30, 62), (x, y) => y - (topY + 22));
                    r.Part(dome, Hex("FF6F61"), 6);
                    r.Part(RoundRect(Cx, topY + 22, 64, 11, 10), Hex("FFD1C7"), 6);
                    r.Part(Circle(Cx, topY - 36, 13), Hex("FFF1E8"), 6);
                    break;
                }
                case Accessory.Cap:
                {
                    var crown = Intersect(Circle(Cx, topY + 26, 56), (x, y) => y - (topY + 22));
                    r.Part(crown, Hex("4C8DF6"), 6);
                    r.Part(RoundRect(Cx + 48, topY + 20, 34, 8, 8), Hex("2F6AD0"), 6);
                    r.Fill(Circle(Cx, topY - 28, 6), Hex("FFD84D"));
                    break;
                }
                case Accessory.Bow:
                {
                    float bx = Cx + 46, by = topY + 18;
                    var wings = Union(Grow(Poly(bx, by, bx - 32, by - 20, bx - 32, by + 20), 5), Grow(Poly(bx, by, bx + 32, by - 20, bx + 32, by + 20), 5));
                    r.Part(wings, Hex("FF7BAC"), 6);
                    r.Part(Circle(bx, by, 10), Hex("FF4F8B"), 5);
                    break;
                }
                case Accessory.Collar:
                {
                    float cy = s.Shape == Shape.Wide ? Cy + 42 : Cy + 50;
                    var band = Intersect(Subtract(Ellipse(Cx, cy - 22, 90, 40), Ellipse(Cx, cy - 32, 92, 40)), Grow(bodyS, -2));
                    r.Fill(band, Hex("E8504A"));
                    r.Part(Circle(Cx, cy + 14, 11), Hex("FFC83D"), 5);
                    r.Fill(RoundRect(Cx, cy + 18, 6, 2, 1), Hex("8A5A00"));
                    break;
                }
            }
        }
    }
}
