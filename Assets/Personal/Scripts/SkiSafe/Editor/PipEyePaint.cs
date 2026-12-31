using System.IO;
using UnityEditor;
using UnityEngine;

namespace SkiSafe.EditorTools
{
    /// <summary>
    /// Paints Pip's two eyes (same look as the source art: black outline, white, big dark iris with a blue glow below, white
    /// glints, looking a little inward) into two unused squares of a copy of his texture. <see cref="PipEyes"/> maps the
    /// new eye surfaces onto them. Shapes are in eye units: 1 = half the drawn eye's height.
    /// </summary>
    public static class PipEyePaint
    {
        const int Size = 2048;
        // free squares of pip_diffuse.png (pixels from the bottom left): Pip's −X eye, +X eye
        static readonly RectInt[] Squares = { new RectInt(1024, 980, 256, 256), new RectInt(1792, 412, 244, 244) };
        const float Unit = 0.139f;             // metres (Pip space) of half the eye's height
        const float Half = 1.3f;              // eye units from the middle to the square's edge
        static readonly Color White = new Color32(235, 231, 232, 255), Ink = new Color32(6, 8, 16, 255), Blue = new Color32(46, 124, 196, 255);

        /// <summary>UV of a point <paramref name="d"/> (metres from the eye's middle, x along Pip's X). The picture's right is the viewer's right = −X.</summary>
        public static Vector2 Uv(float side, Vector2 d)
        {
            var r = Squares[side < 0 ? 0 : 1];
            float u = Mathf.Clamp(-d.x / Unit / Half, -0.97f, 0.97f), v = Mathf.Clamp(d.y / Unit / Half, -0.97f, 0.97f);
            return new Vector2(r.x + (u * 0.5f + 0.5f) * r.width, r.y + (v * 0.5f + 0.5f) * r.height) / Size;
        }

        /// <summary>The texture copy: eyes painted in, and the space between the pieces refilled for <paramref name="mesh"/>'s UVs.</summary>
        public static Texture2D Build(string source, string path, Mesh mesh)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(source));
            if (t.width != Size || t.height != Size) throw new System.Exception(source + " is not " + Size + " px: re-measure the free squares");
            for (int e = 0; e < 2; e++)
            {
                var r = Squares[e];
                float inward = e == 0 ? -1f : 1f;                       // −X eye is on the viewer's right: it looks left
                for (int y = 0; y < r.height; y++)
                    for (int x = 0; x < r.width; x++)
                    {
                        Color sum = Color.clear;
                        const int n = 4;                                  // supersampling
                        for (int a = 0; a < n; a++)
                            for (int b = 0; b < n; b++)
                                sum += Eye(((x + (a + 0.5f) / n) / r.width * 2 - 1) * Half, ((y + (b + 0.5f) / n) / r.height * 2 - 1) * Half, inward);
                        t.SetPixel(r.x + x, r.y + y, sum / (n * n));
                    }
            }
            PipTexturePadding.Refill(t, mesh.uv, mesh.triangles);
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.maxTextureSize != Size || ti.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                ti.maxTextureSize = Size;                                 // the eyes are small on it: keep every pixel
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static bool In(float x, float y, float cx, float cy, float rx, float ry)
        {
            float a = (x - cx) / rx, b = (y - cy) / ry;
            return a * a + b * b < 1f;
        }

        static Color Eye(float x, float y, float inward)
        {
            if (!In(x, y, 0, 0, 0.84f, 1f)) return White;
            if (!In(x, y, 0, -0.035f, 0.775f, 0.925f)) return Ink;       // outline, heavier on top like a lash
            float ix = x - 0.17f * inward;                                // the iris sits a little toward the beak
            if (In(ix, y, -0.13f, 0.33f, 0.19f, 0.23f) || In(ix, y, 0.2f, -0.4f, 0.075f, 0.09f)) return Color.white;
            if (!In(ix, y, 0, -0.02f, 0.58f, 0.83f)) return Color.white;
            if (!In(ix, y, 0, -0.02f, 0.52f, 0.77f) || In(ix, y, 0, 0.1f, 0.33f, 0.5f)) return Ink;
            return Color.Lerp(Ink, Blue, Mathf.SmoothStep(0, 1, (0.2f - y) / 0.75f));
        }
    }
}
