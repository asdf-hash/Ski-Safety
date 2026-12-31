using UnityEngine;

namespace SkiSafe
{
    /// <summary>Makes and recognises materials of the cartoony world look (SkiSafe/World Toon[ Outlined]).</summary>
    public static class ToonMaterials
    {
        public const string ShaderName = "SkiSafe/World Toon";
        public const string OutlinedShaderName = "SkiSafe/World Toon Outlined";
        public const string SkyShaderName = "SkiSafe/Sky Gradient";

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public static Shader Toon(bool outlined)
        {
            var s = ToonLook.Settings;
            var sh = s != null ? (outlined ? s.worldToonOutlined : s.worldToon) : null;
            return sh != null ? sh : Shader.Find(outlined ? OutlinedShaderName : ShaderName);
        }

        public const string LensShaderName = "SkiSafe/Goggle Lens";

        /// <summary>See-through goggle lens showing the painted <paramref name="paint"/>. The kid prefabs keep the shader in builds.</summary>
        public static Material Lens(Texture paint) => new Material(Shader.Find(LensShaderName)) { mainTexture = paint };

        public static bool IsToon(Material m) => m != null && m.shader != null && m.shader.name.StartsWith("SkiSafe/World Toon");

        /// <summary>Outline groups (stencil): a line is never drawn over its own group. Same values as ToonConvert's.</summary>
        public const float CharacterGroup = 6f;

        /// <summary>
        /// Makes <paramref name="m"/> part of a character: outlined, in the characters' outline group (gear in another group
        /// gets broken lines where it meets the kid), with the characters' light gradient.
        /// </summary>
        public static Material OnCharacter(Material m)
        {
            var sh = Toon(true);
            if (sh == null || !IsToon(m)) return m;
            m.shader = sh;
            m.SetFloat("_StencilRef", CharacterGroup);
            m.SetFloat("_Gradient", 0f);   // it runs from the object's own pivot: a dark rim on a helmet
            return m;
        }

        /// <summary>The mesh carries welded normals in its tangents (ToonMeshPostprocessor): its outline has no gaps at hard edges.</summary>
        public static void WeldedOutline(Material m) { if (m.HasProperty("_SmoothTangent")) m.SetFloat("_SmoothTangent", 1f); }

        /// <summary>A plain coloured toon material. <paramref name="gradient"/>: 0 = flat colour, 1 = darker base to lighter top.</summary>
        public static Material Flat(Color c, bool outlined = false, float gradient = 0f)
        {
            var sh = Toon(outlined);
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(sh) { name = "Toon " + ColorUtility.ToHtmlStringRGB(c) };
            if (m.HasProperty(BaseColor)) m.SetColor(BaseColor, c);
            m.color = c;
            if (m.HasProperty("_Gradient")) m.SetFloat("_Gradient", gradient);
            return m;
        }
    }
}
