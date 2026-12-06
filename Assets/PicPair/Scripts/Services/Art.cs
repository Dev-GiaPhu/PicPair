using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace PicPair.Services
{
    /// <summary>Loads generated sprites and the UI font from Resources.</summary>
    public static class Art
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static List<Sprite> creatures;
        private static TMP_FontAsset font;
        private static Material titleMat, softMat, plainMat, darkOutlineMat;

        public static Sprite Get(string path)
        {
            if (Cache.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>("PicPair/Sprites/" + path);
            if (s == null) Debug.LogWarning("[PicPair] Missing sprite: " + path);
            Cache[path] = s;
            return s;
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
                    creatures = new List<Sprite>(Resources.LoadAll<Sprite>("PicPair/Sprites/creatures"));
                    creatures.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                }
                return creatures;
            }
        }

        public static TMP_FontAsset Font
        {
            get
            {
                if (font == null) font = Resources.Load<TMP_FontAsset>("PicPair/Fonts/SNPro SDF");
                if (font == null) font = TMP_Settings.defaultFontAsset;
                return font;
            }
        }

        /// <summary>Thick dark outline + drop shadow: titles and button labels.</summary>
        public static Material TitleMaterial => titleMat != null ? titleMat : (titleMat = MakeMat("title", 0.28f, new Color(0.16f, 0.13f, 0.25f), true));

        /// <summary>Thin outline + soft shadow: HUD numbers on dark backgrounds.</summary>
        public static Material SoftMaterial => softMat != null ? softMat : (softMat = MakeMat("soft", 0.16f, new Color(0.1f, 0.1f, 0.25f), true));

        public static Material PlainMaterial => plainMat != null ? plainMat : (plainMat = MakeMat("plain", 0f, Color.clear, false));

        public static Material DarkOutlineMaterial => darkOutlineMat != null ? darkOutlineMat : (darkOutlineMat = MakeMat("dark", 0.2f, new Color(0.16f, 0.13f, 0.25f), false));

        private static Material MakeMat(string name, float outline, Color outlineColor, bool underlay)
        {
            var mat = new Material(Font.material) { name = "PicPair " + name };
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
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, outline > 0 ? 0.3f : 0f);
            }
            return mat;
        }
    }
}
