using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SkiSafe.EditorTools
{
    /// <summary>
    /// Pip's red striped scarf (user's reference picture; it also covers the seam under the head): a soft band round the
    /// neck and one fringed end hanging on the viewer's right, both laid over the cleaned body's own surface.
    /// Rides on an upper spine bone, so the head can nod above it.
    /// </summary>
    static class PipScarf
    {
        const string Bone = "Spine3";
        const int Around = 72, Ring = 14;

        class Builder
        {
            public readonly List<Vector3> pos = new List<Vector3>(), nor = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> tris = new List<int>();

            /// <summary>A tube through the rings (each: middle, two half axes, texture u), ends closed.</summary>
            public void Tube(IList<(Vector3 mid, Vector3 a, Vector3 b, float u)> rings, bool loop)
            {
                int first = pos.Count;
                foreach (var r in rings)
                    for (int k = 0; k <= Ring; k++)
                    {
                        float f = k * Mathf.PI * 2 / Ring, c = Mathf.Cos(f), s = Mathf.Sin(f);
                        // a squarish oval: flat cloth with round edges
                        float ca = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.75f), sb = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.75f);
                        pos.Add(r.mid + r.a * ca + r.b * sb);
                        nor.Add((r.a.normalized * (c / r.a.magnitude) + r.b.normalized * (s / r.b.magnitude)).normalized);
                        uv.Add(new Vector2(r.u, 0.5f));
                    }
                for (int i = 0; i + 1 < rings.Count; i++)
                    for (int k = 0; k < Ring; k++)
                    {
                        int p = first + i * (Ring + 1) + k, q = p + Ring + 1;
                        Tri(p, q, q + 1); Tri(p, q + 1, p + 1);
                    }
                if (loop) return;
                Cap(first, rings[0].mid, (rings[0].mid - rings[1].mid).normalized, rings[0].u);
                int last = rings.Count - 1;
                Cap(first + last * (Ring + 1), rings[last].mid, (rings[last].mid - rings[last - 1].mid).normalized, rings[last].u);
            }

            void Cap(int ring, Vector3 mid, Vector3 way, float u)
            {
                int m = pos.Count;
                pos.Add(mid + way * 0.01f); nor.Add(way); uv.Add(new Vector2(u, 0.5f));
                for (int k = 0; k < Ring; k++) Tri(m, ring + k, ring + k + 1);
            }

            /// <summary>Wound so that the face looks the way its corners' normals do.</summary>
            void Tri(int a, int b, int c)
            {
                bool flip = Vector3.Dot(Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]), nor[a] + nor[b] + nor[c]) < 0;
                tris.Add(a); tris.Add(flip ? c : b); tris.Add(flip ? b : c);
            }
        }

        public static void Add(Transform model, PipMeshData body, Transform[] bones, Material mat, string outDir)
        {
            var solid = body.points.Where(q => q.w.Where(k => bones[k.Key].name.Contains("Arm") || bones[k.Key].name.Contains("Front")).Sum(k => k.Value) < 0.3f)
                .Select(q => q.p).ToList();

            // how far out the body reaches that way (degrees from the front) at that height
            float Reach(float angle, float y)
            {
                float best = 0;
                foreach (var p in solid)
                    if (Mathf.Abs(p.y - y) < 0.06f && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, angle)) < 12f)
                        best = Mathf.Max(best, new Vector2(p.x, p.z).magnitude);
                return best;
            }
            Vector3 Out(float angle) => new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0, Mathf.Cos(angle * Mathf.Deg2Rad));

            // the band: a little higher at the back, its radius smoothed round but never inside the body
            var height = new float[Around];
            var radius = new float[Around];
            for (int i = 0; i < Around; i++)
            {
                float angle = i * 360f / Around;
                height[i] = 0.93f + 0.05f * (1f - Mathf.Cos(angle * Mathf.Deg2Rad)) * 0.5f;
                radius[i] = Mathf.Min(0.56f, Reach(angle, height[i]));
            }
            for (int pass = 0; pass < 12; pass++)
            {
                var next = new float[Around];
                for (int i = 0; i < Around; i++) next[i] = Mathf.Max(radius[i] - 0.004f, (radius[(i + Around - 1) % Around] + radius[i] * 2 + radius[(i + 1) % Around]) / 4f);
                radius = next;
            }
            var mesh = new Builder();
            var band = new List<(Vector3, Vector3, Vector3, float)>();
            float along = 0;
            var before = Vector3.zero;
            for (int i = 0; i <= Around; i++)
            {
                int j = i % Around;
                float angle = j * 360f / Around;
                var mid = Out(angle) * (radius[j] + 0.015f) + Vector3.up * height[j];
                if (i > 0) along += Vector3.Distance(before, mid);
                before = mid;
                band.Add((mid, Out(angle) * 0.062f, Vector3.up * 0.092f, along / 0.3f));
            }
            mesh.Tube(band, true);

            // the hanging end
            const int Steps = 14;
            const float Top = 0.93f, Bottom = 0.55f;
            var end = new List<(Vector3, Vector3, Vector3, float)>();
            float out_ = 0;
            Vector3 low = Vector3.zero, across = Vector3.right, front = Vector3.forward;
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps, angle = -30f - 10f * t, y = Mathf.Lerp(Top, Bottom, t);
                out_ = Mathf.Max(out_ - 0.012f, Reach(angle, y) + Mathf.Lerp(0.085f, 0.04f, Mathf.Sqrt(t)));   // over the band at the top
                front = Out(angle);
                across = Vector3.Cross(Vector3.up, front);
                low = front * out_ + Vector3.up * y;
                end.Add((low, across * Mathf.Lerp(0.085f, 0.11f, t), front * 0.028f, 0.35f + t * 1.5f));
            }
            mesh.Tube(end, false);
            for (int i = 0; i < 5; i++)
            {
                var root = low + across * ((i - 2) * 0.043f);
                mesh.Tube(new List<(Vector3, Vector3, Vector3, float)>
                {
                    (root + Vector3.up * 0.01f, across * 0.019f, front * 0.019f, 0f),
                    (root + Vector3.down * 0.045f, across * 0.02f, front * 0.02f, 0f),
                    (root + Vector3.down * 0.068f, across * 0.012f, front * 0.012f, 0f),
                }, false);
            }

            var bone = InstructorArmIK.FindDeep(model, Bone);
            if (bone == null) throw new System.Exception("bone missing: " + Bone);
            var go = new GameObject("Scarf");
            go.transform.SetParent(bone, false);
            var into = go.transform.worldToLocalMatrix;
            var m = new Mesh { name = "Pip Scarf" };
            m.SetVertices(mesh.pos.Select(p => into.MultiplyPoint3x4(p)).ToList());
            m.SetNormals(mesh.nor.Select(n => go.transform.InverseTransformDirection(n)).ToList());
            m.SetUVs(0, mesh.uv);
            m.SetTriangles(mesh.tris, 0);
            m.RecalculateBounds();
            var path = outDir + "/Pip Scarf.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) AssetDatabase.CreateAsset(m, path);
            else { EditorUtility.CopySerialized(m, old); Object.DestroyImmediate(m); m = old; }
            go.AddComponent<MeshFilter>().sharedMesh = m;
            mat.SetTexture("_BaseMap", Stripes(outDir + "/pip_scarf.png"));
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>Light red with a darker stripe, repeating along the cloth.</summary>
        static Texture2D Stripes(string path)
        {
            var t = new Texture2D(64, 4, TextureFormat.RGB24, false);
            for (int x = 0; x < 64; x++)
                for (int y = 0; y < 4; y++) t.SetPixel(x, y, x < 40 ? new Color(0.96f, 0.23f, 0.21f) : new Color(0.79f, 0.11f, 0.14f));
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
