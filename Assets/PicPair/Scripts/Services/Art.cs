using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace PicPair.Services
{
    /// <summary>A visual style. Sprites live in Resources/PicPair/Sprites/themes/&lt;Id&gt;/ (the first theme uses the root folders).</summary>
    public sealed class ThemeInfo
    {
        public string Id, NameEn, NameVi;
        public Color Background;
        /// <summary>Text colour on panels and cards.</summary>
        public Color Ink;
        /// <summary>Dark HUD accent (timer clock badge).</summary>
        public Color Hud;
        /// <summary>Light backdrop (pastel blobs instead of a dark pattern).</summary>
        public bool Light;
        public string Name => Loc.Current == Lang.Vi ? NameVi : NameEn;
    }

    /// <summary>Loads generated sprites and the UI font from Resources.</summary>
    public static class Art
    {
        public static readonly ThemeInfo[] Themes =
        {
            new ThemeInfo { Id = "soft",   NameEn = "Soft", NameVi = "Nhẹ nhàng", Background = Hex("F7F3FD"), Ink = Hex("3B2F6E"), Hud = Hex("4A3C8A"), Light = true },
            new ThemeInfo { Id = "candy",  NameEn = "Candy",      NameVi = "Kẹo ngọt",   Background = Hex("2F57B8"), Ink = Hex("2A2340"), Hud = Hex("1E2A55") },
            new ThemeInfo { Id = "forest", NameEn = "Forest",     NameVi = "Rừng gỗ",    Background = Hex("3C7A3A"), Ink = Hex("4A2E1A"), Hud = Hex("1F3A1C") },
            new ThemeInfo { Id = "pastel", NameEn = "Pastel",     NameVi = "Pastel",     Background = Hex("9A86D6"), Ink = Hex("5B4A7A"), Hud = Hex("6A57A8") },
            new ThemeInfo { Id = "neon",   NameEn = "Neon Night", NameVi = "Đêm neon",   Background = Hex("15123A"), Ink = Hex("EAF0FF"), Hud = Hex("0B0B26") },
            new ThemeInfo { Id = "paper",  NameEn = "Paper Craft",NameVi = "Giấy thủ công", Background = Hex("B98D60"), Ink = Hex("3A3532"), Hud = Hex("5A4330") },
        };

        public const string DefaultTheme = "soft";
        public static ThemeInfo Theme { get; private set; } = Themes[0];

        public static void SetTheme(string id)
        {
            var t = System.Array.Find(Themes, x => x.Id == id) ?? Themes[0];
            if (t == Theme) return;
            Theme = t;
            titleMat = softMat = darkOutlineMat = null;
            extrude.Clear();
            outlined.Clear();
            Cache.Clear();
        }

        private static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static List<Sprite> creatures;
        private static List<Sprite> pokemon;
        private static List<Sprite> storybook;
        private static List<Sprite> foodPixel;
        private static TMP_FontAsset font;
        private static Material titleMat, softMat, plainMat, darkOutlineMat;

        public static Sprite Get(string path)
        {
            if (Cache.TryGetValue(path, out var s)) return s;
            if (Theme.Id != "candy" && (path.StartsWith("ui/") || path.StartsWith("tiles/")))
                s = Resources.Load<Sprite>("PicPair/Sprites/themes/" + Theme.Id + "/" + path);
            if (s == null) s = Resources.Load<Sprite>("PicPair/Sprites/" + path);
            if (s == null) Debug.LogWarning("[PicPair] Missing sprite: " + path);
            Cache[path] = s;
            return s;
        }

        /// <summary>A sprite of a specific theme (for previews), without changing the current one.</summary>
        public static Sprite OfTheme(ThemeInfo t, string path)
        {
            Sprite s = null;
            if (t.Id != "candy") s = Resources.Load<Sprite>("PicPair/Sprites/themes/" + t.Id + "/" + path);
            return s != null ? s : Resources.Load<Sprite>("PicPair/Sprites/" + path);
        }

        public static Sprite Ui(string name) => Get("ui/" + name);
        public static Sprite Icon(string name) => Get("icons/" + name);
        public static Sprite Tile(string name) => Get("tiles/" + name);
        public static Sprite Fx(string name) => Get("fx/" + name);

        public static IReadOnlyList<Sprite> Creatures
        {
            get
            {
                if (creatures == null)
                {
                    creatures = new List<Sprite>();
                    var names = new HashSet<string>();
                    foreach (var sprite in Resources.LoadAll<Sprite>("PicPair/Sprites/creatures"))
                        if (!sprite.name.Contains("_pokemon_") && !sprite.name.Contains("_storybook_") && !sprite.name.StartsWith("food_") && names.Add(sprite.name)) creatures.Add(sprite);
                    // Added originals live outside the generated root so ArtGenerator's slicer preserves them.
                    foreach (var sprite in Resources.LoadAll<Sprite>("PicPair/Sprites/creatures/extra"))
                        if (names.Add(sprite.name)) creatures.Add(sprite);
                    creatures.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                }
                return creatures;
            }
        }

        /// <summary>The separate classic Pokémon picture pack.</summary>
        public static IReadOnlyList<Sprite> Pokemon
        {
            get
            {
                if (pokemon == null)
                {
                    pokemon = new List<Sprite>(Resources.LoadAll<Sprite>("PicPair/Sprites/creatures/pokemon"));
                    pokemon.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                }
                return pokemon;
            }
        }

        /// <summary>The separate 2D storybook illustration pack.</summary>
        public static IReadOnlyList<Sprite> Storybook
        {
            get
            {
                if (storybook == null)
                {
                    storybook = new List<Sprite>(Resources.LoadAll<Sprite>("PicPair/Sprites/creatures/storybook"));
                    storybook.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                }
                return storybook;
            }
        }

        /// <summary>The separate retro pixel-art food and drink pack.</summary>
        public static IReadOnlyList<Sprite> FoodPixel
        {
            get
            {
                if (foodPixel == null)
                {
                    foodPixel = new List<Sprite>(Resources.LoadAll<Sprite>("PicPair/Sprites/creatures/foodpixel"));
                    foodPixel.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                }
                return foodPixel;
            }
        }

        /// <summary>Main game font: Baloo 2 ExtraBold (rounded, chunky, full Vietnamese). SN Pro stays as a fallback for rare symbols.</summary>
        public static TMP_FontAsset Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.Load<TMP_FontAsset>("PicPair/Fonts/Baloo2 SDF");
                    var sn = Resources.Load<TMP_FontAsset>("PicPair/Fonts/SNPro SDF");
                    if (font == null) font = sn;
                    else if (sn != null)
                    {
                        if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                        if (!font.fallbackFontAssetTable.Contains(sn)) font.fallbackFontAssetTable.Add(sn);
                    }
                }
                if (font == null) font = TMP_Settings.defaultFontAsset;
                return font;
            }
        }

        private static TMP_FontAsset bodyFont;

        /// <summary>Lighter weight of the same family for longer descriptions (uses its own default material).</summary>
        public static TMP_FontAsset BodyFont
        {
            get
            {
                if (bodyFont == null) bodyFont = Resources.Load<TMP_FontAsset>("PicPair/Fonts/Baloo2 Body SDF");
                return bodyFont != null ? bodyFont : Font;
            }
        }

        /// <summary>Thick dark outline + drop shadow: titles and button labels.</summary>
        public static Material TitleMaterial => titleMat != null ? titleMat : (titleMat = Theme.Light
            ? MakeMat("title", 0.2f, new Color(0.24f, 0.17f, 0.45f), true)
            : MakeMat("title", 0.28f, new Color(0.16f, 0.13f, 0.25f), true));

        /// <summary>Thin outline + soft shadow: HUD numbers on dark backgrounds.</summary>
        public static Material SoftMaterial => softMat != null ? softMat : (softMat = MakeMat("soft", 0.16f, new Color(0.1f, 0.1f, 0.25f), true));

        public static Material PlainMaterial => plainMat != null ? plainMat : (plainMat = MakeMat("plain", 0f, Color.clear, false));

        public static Material DarkOutlineMaterial => darkOutlineMat != null ? darkOutlineMat : (darkOutlineMat = MakeMat("dark", 0.2f, new Color(0.16f, 0.13f, 0.25f), false));

        private static readonly Dictionary<Color, Material> extrude = new Dictionary<Color, Material>();

        /// <summary>Chunky "3D" letters: a solid darker copy just below the text (no outline). For logos and big headings.</summary>
        public static Material Extrude(Color dark, float depth = 1.1f)
        {
            if (extrude.TryGetValue(dark, out var m) && m != null) return m;
            m = new Material(Font.material) { name = "PicPair extrude" };
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor(ShaderUtilities.ID_UnderlayColor, dark);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -Mathf.Min(1f, depth * 0.8f));
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.25f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f);
            m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            extrude[dark] = m;
            return m;
        }

        private static readonly Dictionary<string, Material> outlined = new Dictionary<string, Material>();

        /// <summary>Sticker-style text: a thick outline in any colour (e.g. white around the logo), optional hard drop.</summary>
        public static Material Outlined(Color outline, float width, Color? drop = null)
        {
            string key = ColorUtility.ToHtmlStringRGBA(outline) + width + (drop.HasValue ? ColorUtility.ToHtmlStringRGBA(drop.Value) : "");
            if (outlined.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Font.material) { name = "PicPair outlined" };
            m.EnableKeyword("OUTLINE_ON");
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            m.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            m.SetFloat(ShaderUtilities.ID_FaceDilate, width * 0.7f);
            if (drop is Color d)
            {
                m.EnableKeyword("UNDERLAY_ON");
                m.SetColor(ShaderUtilities.ID_UnderlayColor, d);
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
                m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
                m.SetFloat(ShaderUtilities.ID_UnderlayDilate, width + 0.1f);
            }
            outlined[key] = m;
            return m;
        }

        /// <summary>The main font has a wider SDF spread (padding 18 at 90) so thick sticker outlines work; regular
        /// outlines are scaled down to keep the same look as before.</summary>
        private const float PadScale = 0.6f;

        private static Material MakeMat(string name, float outline, Color outlineColor, bool underlay)
        {
            var mat = new Material(Font.material) { name = "PicPair " + name };
            outline *= PadScale;
            if (outline > 0)
            {
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
                mat.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
                mat.SetFloat(ShaderUtilities.ID_FaceDilate, outline * 0.6f);
            }
            if (underlay)
            {
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.08f, 0.06f, 0.18f, 0.6f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f * PadScale);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, outline > 0 ? 0.3f * PadScale : 0f);
            }
            return mat;
        }
    }
}
