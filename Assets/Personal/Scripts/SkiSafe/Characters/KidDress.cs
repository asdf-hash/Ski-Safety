using System.Collections.Generic;
using UnityEngine;

namespace SkiSafe
{
    /// <summary>
    /// Paints a kid in the profile's gear colours (<see cref="KidColors"/>). Added by <see cref="KidLife"/> to every kid
    /// that is spawned; materials are copied only for slots with a choice, so an untouched kid is left as built.
    /// </summary>
    public class KidDress : MonoBehaviour
    {
        class Part
        {
            public Renderer renderer;
            public int slot;               // index into the renderer's materials
            public Material original, own;
            public string region;
            public float shade = 1f;       // keeps the darker parts of a garment darker
            public Texture2D painted;
        }

        readonly List<Part> parts = new List<Part>();
        KidLife life;

        public void Apply(ProfileData profile)
        {
            if (life == null) Collect();
            foreach (var p in parts) Paint(p, KidColors.TryGet(profile, p.region, out var c), c);
        }

        static string RegionOf(string name)
        {
            // material assets are "<character> <model material>"
            if (name.EndsWith("Jacket") || name.EndsWith("Jacket Dark") || name.EndsWith("Jacket Cuff") || name.EndsWith("Jacket Band")) return KidColors.Jacket;
            if (name.EndsWith("Pants")) return KidColors.Pants;
            if (name.EndsWith("Boots") || name.EndsWith("Boots Dark")) return KidColors.Boots;
            if (name.EndsWith("Gloves")) return KidColors.Gloves;
            if (name.EndsWith("Worn Helmet")) return KidColors.Helmet;
            if (name.EndsWith("Worn Goggles") || name.EndsWith("Worn Goggles Lens")) return KidColors.Goggles;
            if (name.EndsWith(" Ski")) return KidColors.Skis;
            return null;
        }

        void Collect()
        {
            life = GetComponent<KidLife>();
            var main = new Dictionary<string, float>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string region = RegionOf(m.name);
                    if (region == null) continue;
                    parts.Add(new Part { renderer = r, slot = i, original = m, region = region });
                    if (m.name.EndsWith("Jacket") || m.name.EndsWith("Boots")) main[region] = Light(m);
                }
            }
            foreach (var p in parts)
                if (main.TryGetValue(p.region, out var light) && light > 0.01f) p.shade = Mathf.Clamp(Light(p.original) / light, 0.5f, 1.2f);
        }

        static float Light(Material m) => m.GetColor("_BaseColor").maxColorComponent;

        void Paint(Part p, bool chosen, Color c)
        {
            if (p.renderer == null || (!chosen && p.own == null)) return;
            var mats = p.renderer.sharedMaterials;
            if (p.own == null) p.own = new Material(p.original) { name = p.original.name + " (mine)" };
            mats[p.slot] = chosen ? p.own : p.original;
            p.renderer.sharedMaterials = mats;
            if (!chosen) return;
            if (p.region == KidColors.Goggles) { PaintGoggles(p, c); return; }
            p.own.SetColor("_BaseColor", new Color(c.r * p.shade, c.g * p.shade, c.b * p.shade, 1f));
        }

        /// <summary>The goggles are a painted picture: repainted from their paint map, stripes and lens kept.</summary>
        void PaintGoggles(Part p, Color c)
        {
            var map = life != null ? life.gogglePaint : null;
            if (map == null || !map.isReadable) { p.own.SetColor("_BaseColor", c); return; }
            if (p.painted == null)
                p.painted = new Texture2D(map.width, map.height, TextureFormat.RGBA32, map.height > 64)
                    { name = map.name + " mine", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            var px = map.GetPixels32();
            for (int i = 0; i < px.Length; i++) px[i] = Mix(px[i], c);
            p.painted.SetPixels32(px);
            p.painted.Apply(true);
            p.own.SetTexture("_BaseMap", p.painted);
        }

        /// <summary>Paint map (Tools/gear/make_gear.py): R = shade, G = keeps its own grey, B = lightened (lens).</summary>
        public static Color Mix(Color map, Color tint)
        {
            var c = Color.Lerp(Color.Lerp(tint, Color.white, map.b), Color.white, map.g) * map.r;
            c.a = 1f;
            return c;
        }

        void OnDestroy()
        {
            foreach (var p in parts)
            {
                if (p.own != null) Destroy(p.own);
                if (p.painted != null) Destroy(p.painted);
            }
        }
    }
}
