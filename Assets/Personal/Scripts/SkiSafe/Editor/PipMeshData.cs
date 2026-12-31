using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace SkiSafe.EditorTools
{
    /// <summary>
    /// Pip's mesh while <see cref="PipModelBuilder"/> cleans it up: welded points (position in Pip's root space, bone weights)
    /// and triangles whose corners carry their own UV, so smoothing and subdividing never tear a UV seam.
    /// (User: "fix up the rest of the mesh too": the source is ~2000 triangles with creases and corners in every outline.)
    /// </summary>
    public class PipMeshData
    {
        public class Point
        {
            public Vector3 p;
            public Dictionary<int, float> w;
            /// <summary>Normal of the smooth surface round the eyes, and how much of it to use.</summary>
            public Vector3 smooth; public float share;
            /// <summary>Keeps its place in smoothing and subdividing (1 = fully): the beak, whose thin parts would swap places.</summary>
            public float hold;
            public float Stay => Mathf.Max(share, hold);

            public static Point Mix(Point a, Point b, float t)
            {
                var w = new Dictionary<int, float>();
                Add(w, a.w, 1 - t); Add(w, b.w, t);
                return new Point { p = Vector3.Lerp(a.p, b.p, t), w = w, smooth = Vector3.Lerp(a.smooth, b.smooth, t), share = Mathf.Lerp(a.share, b.share, t), hold = Mathf.Lerp(a.hold, b.hold, t) };
            }

            public static void Add(Dictionary<int, float> to, Dictionary<int, float> from, float k)
            {
                foreach (var kv in from) { to.TryGetValue(kv.Key, out var o); to[kv.Key] = o + kv.Value * k; }
            }
        }

        public struct Corner
        {
            public int i; public Vector2 uv;
            /// <summary>Part of the beak or mouth (by its colour): keeps its own shading.</summary>
            public bool beak;
            public Corner(int i, Vector2 uv) { this.i = i; this.uv = uv; beak = false; }
        }

        public List<Point> points = new List<Point>();
        public List<Corner> tris = new List<Corner>();     // three per triangle

        readonly Mesh src;
        readonly Matrix4x4[] skin;

        public PipMeshData(SkinnedMeshRenderer smr)
        {
            src = smr.sharedMesh;
            var bind = src.bindposes;
            skin = smr.bones.Select((b, i) => b.localToWorldMatrix * bind[i]).ToArray();
            var v = src.vertices; var uv = src.uv;
            var per = src.GetBonesPerVertex(); var all = src.GetAllBoneWeights();
            var at = new Dictionary<Vector3Int, int>();
            var index = new int[v.Length];
            for (int i = 0, k = 0; i < v.Length; i++)
            {
                var w = new Dictionary<int, float>();
                for (int j = 0; j < per[i]; j++, k++) { w.TryGetValue(all[k].boneIndex, out var o); w[all[k].boneIndex] = o + all[k].weight; }
                var p = Blend(w).MultiplyPoint3x4(v[i]);
                var key = Vector3Int.RoundToInt(p * 5000f);
                if (!at.TryGetValue(key, out index[i])) { at[key] = index[i] = points.Count; points.Add(new Point { p = p, w = w }); }
            }
            var t = src.triangles;
            for (int i = 0; i < t.Length; i++) tris.Add(new Corner(index[t[i]], uv[t[i]]));
            DropCollapsed();
        }

        Matrix4x4 Blend(Dictionary<int, float> w)
        {
            var m = Matrix4x4.zero;
            foreach (var kv in w) for (int e = 0; e < 16; e++) m[e] += skin[kv.Key][e] * kv.Value;
            return m;
        }

        public static long Edge(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

        public void DropCollapsed()
        {
            var kept = new List<Corner>();
            for (int i = 0; i < tris.Count; i += 3)
                if (tris[i].i != tris[i + 1].i && tris[i + 1].i != tris[i + 2].i && tris[i].i != tris[i + 2].i) { kept.Add(tris[i]); kept.Add(tris[i + 1]); kept.Add(tris[i + 2]); }
            tris = kept;
        }

        public HashSet<int>[] Neighbours()
        {
            var n = new HashSet<int>[points.Count];
            for (int i = 0; i < n.Length; i++) n[i] = new HashSet<int>();
            for (int i = 0; i < tris.Count; i += 3)
                for (int j = 0; j < 3; j++) { int a = tris[i + j].i, b = tris[i + (j + 1) % 3].i; n[a].Add(b); n[b].Add(a); }
            return n;
        }

        /// <summary>Irons out creases and dents without shrinking him (Taubin: a smoothing step, then a slightly bigger step back). <paramref name="amount"/> 0..1 per point; no point moves more than <paramref name="most"/>, and only in or out of the surface: sideways would drag the painting along.</summary>
        public void Smooth(int passes, System.Func<Point, float> amount, float most)
        {
            var n = Neighbours();
            var start = points.Select(q => q.p).ToArray();
            var k = points.Select(q => amount(q) * (1f - q.Stay)).ToArray();
            var normal = Normals();
            for (int pass = 0; pass < passes * 2; pass++)
            {
                float step = pass % 2 == 0 ? 0.5f : -0.53f;
                var next = new Vector3[points.Count];
                for (int i = 0; i < next.Length; i++)
                {
                    next[i] = points[i].p;
                    if (n[i].Count == 0) continue;
                    var mid = Vector3.zero;
                    foreach (int j in n[i]) mid += points[j].p;
                    next[i] += Vector3.Project(mid / n[i].Count - points[i].p, normal[i]) * step * k[i];
                }
                for (int i = 0; i < next.Length; i++) points[i].p = start[i] + Vector3.ClampMagnitude(next[i] - start[i], most);
            }
        }

        /// <summary>Every triangle into four, points moved onto a round surface (Loop). Points round the eyes stay where they are by their share.</summary>
        public void Subdivide()
        {
            var n = Neighbours();
            int old = points.Count;
            var normal = Normals();
            var facing = new Dictionary<long, List<int>>();       // edge → the points across it
            for (int i = 0; i < tris.Count; i += 3)
                for (int j = 0; j < 3; j++)
                {
                    long e = Edge(tris[i + j].i, tris[i + (j + 1) % 3].i);
                    if (!facing.TryGetValue(e, out var l)) facing[e] = l = new List<int>();
                    l.Add(tris[i + (j + 2) % 3].i);
                }
            var mid = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long e = Edge(a, b);
                if (mid.TryGetValue(e, out int m)) return m;
                var q = Point.Mix(points[a], points[b], 0.5f);
                var f = facing[e];
                if (f.Count == 2)
                {
                    var round = (points[a].p + points[b].p) * 0.375f + (points[f[0]].p + points[f[1]].p) * 0.125f;
                    q.p += Vector3.Project(round - q.p, normal[a] + normal[b]) * (1f - q.Stay);
                }
                points.Add(q);
                return mid[e] = points.Count - 1;
            }
            var next = new List<Corner>(tris.Count * 4);
            for (int i = 0; i < tris.Count; i += 3)
            {
                Corner a = tris[i], b = tris[i + 1], c = tris[i + 2];
                var ab = new Corner(Mid(a.i, b.i), (a.uv + b.uv) / 2); var bc = new Corner(Mid(b.i, c.i), (b.uv + c.uv) / 2); var ca = new Corner(Mid(c.i, a.i), (c.uv + a.uv) / 2);
                next.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }
            var moved = new Vector3[old];
            for (int i = 0; i < old; i++)
            {
                moved[i] = points[i].p;
                int c = n[i].Count;
                if (c < 3) continue;
                float cos = 0.375f + 0.25f * Mathf.Cos(2 * Mathf.PI / c), beta = (0.625f - cos * cos) / c;
                var sum = Vector3.zero;
                foreach (int j in n[i]) sum += points[j].p;
                moved[i] += Vector3.Project(sum * beta - points[i].p * (c * beta), normal[i]) * (1f - points[i].Stay);
            }
            for (int i = 0; i < old; i++) points[i].p = moved[i];
            tris = next;
        }

        /// <summary>Edges with only one triangle (a hole or a crack).</summary>
        public int OpenEdges()
        {
            var count = new Dictionary<long, int>();
            for (int i = 0; i < tris.Count; i += 3)
                for (int j = 0; j < 3; j++) { long e = Edge(tris[i + j].i, tris[i + (j + 1) % 3].i); count.TryGetValue(e, out int o); count[e] = o + 1; }
            return count.Values.Count(k => k == 1);
        }

        Vector3[] Normals()
        {
            var sum = new Vector3[points.Count];
            for (int i = 0; i < tris.Count; i += 3)
                for (int j = 0; j < 3; j++)
                {
                    int at = tris[i + j].i;
                    Vector3 a = points[tris[i + (j + 1) % 3].i].p - points[at].p, b = points[tris[i + (j + 2) % 3].i].p - points[at].p;
                    sum[at] += Vector3.Cross(a, b).normalized * Vector3.Angle(a, b);
                }
            for (int i = 0; i < sum.Length; i++) sum[i] = points[i].share > 0 ? Vector3.Slerp(sum[i].normalized, points[i].smooth.normalized, points[i].share) : sum[i].normalized;
            return sum;
        }

        Vector3[] shading, skinShading;

        /// <summary>Marks the triangles whose colour in <paramref name="t"/> is orange or red.</summary>
        public void FindBeak(Texture2D t)
        {
            for (int i = 0; i < tris.Count; i += 3)
            {
                var uv = (tris[i].uv + tris[i + 1].uv + tris[i + 2].uv) / 3f;
                var c = t.GetPixelBilinear(uv.x, uv.y);
                for (int j = 0; j < 3; j++) { var k = tris[i + j]; k.beak = c.r > c.b + 0.2f && points[k.i].hold > 0.3f; tris[i + j] = k; }
            }
        }

        /// <summary>
        /// Normals for the cel shading, which turns every small dent into a hard-edged shadow: averaged with their neighbours
        /// <paramref name="passes"/> times (the beak less), then, except on the beak, taken from an ideal shape where <paramref name="ideal"/> gives one (normal, share).
        /// </summary>
        public void SmoothShading(int passes, System.Func<Point, (Vector3 normal, float share)> ideal)
        {
            var n = Neighbours();
            shading = Normals();
            for (int pass = 0; pass < passes; pass++)
            {
                var next = new Vector3[shading.Length];
                for (int i = 0; i < next.Length; i++)
                {
                    var sum = shading[i];
                    foreach (int j in n[i]) if (Vector3.Dot(shading[i], shading[j]) > 0.3f) sum += shading[j] * (1f - points[i].hold);   // not across real edges
                    next[i] = sum.normalized;
                }
                shading = next;
            }
            skinShading = (Vector3[])shading.Clone();
            for (int i = 0; i < shading.Length; i++)
            {
                var (normal, share) = ideal(points[i]);
                if (share > 0) skinShading[i] = Vector3.Slerp(shading[i], normal.normalized, share);
            }
        }

        public Mesh Save(string path)
        {
            var normals = shading ?? Normals();
            var outward = Normals();                     // the real surface, for the ink outline (SkiSafe/Pip Outline)
            var map = new Dictionary<(int, Vector2, bool), int>();
            var from = new List<Corner>();
            var index = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++)
            {
                var key = (tris[i].i, tris[i].uv, tris[i].beak);
                if (!map.TryGetValue(key, out index[i])) { index[i] = map[key] = from.Count; from.Add(tris[i]); }
            }
            var pos = new Vector3[from.Count]; var nor = new Vector3[from.Count]; var tan = new Vector4[from.Count];
            var per = new byte[from.Count]; var all = new List<BoneWeight1>();
            for (int i = 0; i < from.Count; i++)
            {
                var q = points[from[i].i];
                var top = q.w.Where(k => k.Value > 1e-4f).OrderByDescending(k => k.Value).ToList();
                float sum = top.Sum(k => k.Value);
                per[i] = (byte)top.Count;
                foreach (var k in top) all.Add(new BoneWeight1 { boneIndex = k.Key, weight = k.Value / sum });
                var inv = Blend(q.w).inverse;
                pos[i] = inv.MultiplyPoint3x4(q.p);
                nor[i] = inv.MultiplyVector((from[i].beak || skinShading == null ? normals : skinShading)[from[i].i]).normalized;       // uniform scale + rotation: no transpose needed
                var o = inv.MultiplyVector(outward[from[i].i]).normalized;
                tan[i] = new Vector4(o.x, o.y, o.z, 1);
            }
            var mesh = new Mesh { name = "Pip Clean" };
            mesh.SetVertices(pos);
            mesh.SetNormals(nor);
            mesh.SetTangents(tan);
            mesh.SetUVs(0, from.Select(c => c.uv).ToList());
            mesh.SetTriangles(index, 0);
            using (var a = new NativeArray<byte>(per, Allocator.Temp))
            using (var b = new NativeArray<BoneWeight1>(all.ToArray(), Allocator.Temp)) mesh.SetBoneWeights(a, b);
            mesh.bindposes = src.bindposes;
            mesh.RecalculateBounds();
            Debug.Log($"PIP_BUILDER clean mesh: {src.vertexCount} → {mesh.vertexCount} verts, {src.triangles.Length / 3} → {index.Length / 3} tris, open edges {OpenEdges()}");
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, old);     // same asset: the prefab's reference stays
            Object.DestroyImmediate(mesh);
            return old;
        }
    }
}
