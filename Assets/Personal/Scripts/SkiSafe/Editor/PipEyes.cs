using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SkiSafe.EditorTools
{
    /// <summary>
    /// Gives Pip clean eyes (user: "fix his eyes textures and the mesh around it"): the source model's eye sockets are
    /// crumpled craters painted across dozens of torn scraps. Around each eye an ellipse is cut out, the skin around the cut
    /// is eased onto a smooth curved surface, and the hole is closed, point to point, with an evenly meshed piece of that
    /// same surface, which shows an eye painted by <see cref="PipEyePaint"/>. Pip stands at the origin, facing +Z.
    /// </summary>
    public static class PipEyes
    {
        // measured on pip_rigged.fbx at PipBuilder.ModelHeight 2.16
        static readonly Vector2 Center = new Vector2(0.288f, 1.4457f);       // x is ± for the two eyes
        static readonly Vector2 Cut = new Vector2(0.150f, 0.170f);           // half axes of the hole: the drawn eye + a white margin
        const float FrontZ = 0.12f;            // only the face, not the back of the head
        const float BlendTo = 2f;              // the skin is fully smooth at the cut, untouched from here (in cut radii)
        const float MaxShift = 0.055f;         // further off the smooth surface = another part (beak): left alone
        const int Sides = 24, Rings = 4;

        public static void Fix(PipMeshData d)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var c = new Vector2(Center.x * side, Center.y);
                var f = Fit(d, c);
                CutHole(d, c);
                Ease(d, c, f);
                Fill(d, c, f, side);
            }
        }

        static float Radius(Vector3 p, Vector2 c) => new Vector2((p.x - c.x) / Cut.x, (p.y - c.y) / Cut.y).magnitude;

        // ---- the smooth surface: depth z as a quadratic in (x, y), fitted to the skin around the eye, outliers (beak, folds) dropped

        static float[] Terms(float x, float y) => new[] { 1f, x, y, x * x, x * y, y * y };

        static System.Func<float, float, float> Fit(PipMeshData d, Vector2 c)
        {
            var ring = d.points.Where(v => v.p.z > FrontZ && Radius(v.p, c) > 1.02f && Radius(v.p, c) < 1.9f).Select(v => v.p).ToList();
            var k = new double[6];
            for (int pass = 0; pass < 4; pass++)
            {
                k = Solve(ring, c);
                var kk = k;
                float limit = pass == 0 ? 0.05f : 0.025f;
                var kept = ring.Where(p => Mathf.Abs(p.z - Eval(kk, p.x - c.x, p.y - c.y)) < limit).ToList();
                if (kept.Count < 10) break;
                ring = kept;
            }
            k = Solve(ring, c);
            Debug.Log($"PIP_BUILDER eye surface at {c:F2}: {ring.Count} points, off by at most {ring.Max(p => Mathf.Abs(p.z - Eval(k, p.x - c.x, p.y - c.y))):F3}");
            return (x, y) => Eval(k, x - c.x, y - c.y);
        }

        static float Eval(double[] k, float x, float y) { var t = Terms(x, y); double s = 0; for (int i = 0; i < 6; i++) s += k[i] * t[i]; return (float)s; }

        static double[] Solve(List<Vector3> pts, Vector2 c)
        {
            var a = new double[6, 7];
            foreach (var p in pts)
            {
                var t = Terms(p.x - c.x, p.y - c.y);
                for (int i = 0; i < 6; i++) { for (int j = 0; j < 6; j++) a[i, j] += t[i] * t[j]; a[i, 6] += t[i] * p.z; }
            }
            for (int i = 3; i < 6; i++) a[i, i] += 1e-5;         // a touch of flatness where the ring says little
            for (int i = 0; i < 6; i++)
            {
                int best = i;
                for (int r = i + 1; r < 6; r++) if (System.Math.Abs(a[r, i]) > System.Math.Abs(a[best, i])) best = r;
                for (int j = 0; j < 7; j++) (a[i, j], a[best, j]) = (a[best, j], a[i, j]);
                for (int r = 0; r < 6; r++)
                {
                    if (r == i) continue;
                    double m = a[r, i] / a[i, i];
                    for (int j = i; j < 7; j++) a[r, j] -= m * a[i, j];
                }
            }
            return Enumerable.Range(0, 6).Select(i => a[i, 6] / a[i, i]).ToArray();
        }

        // ---- cutting

        static Vector2 Corner(Vector2 c, int i, float r = 1f)
        {
            float a = i * Mathf.PI * 2 / Sides;
            return c + new Vector2(Mathf.Cos(a) * Cut.x, Mathf.Sin(a) * Cut.y) * r;
        }

        /// <summary>
        /// Removes what lies inside the ellipse (seen from the front); triangles across its edge are split along it. Every cut
        /// on an edge is remembered, so the triangle on the other side gets the same point: no cracks.
        /// </summary>
        static void CutHole(PipMeshData d, Vector2 c)
        {
            var cuts = new Dictionary<long, (int from, int at, float t)>();
            var kept = new List<PipMeshData.Corner>();
            var tris = d.tris;
            for (int i = 0; i < tris.Count; i += 3)
            {
                var whole = new List<PipMeshData.Corner> { tris[i], tris[i + 1], tris[i + 2] };
                var poly = whole;
                Vector3 P(PipMeshData.Corner k) => d.points[k.i].p;
                if (poly.Any(k => P(k).z < FrontZ) || poly.All(k => P(k).x > c.x + Cut.x) || poly.All(k => P(k).x < c.x - Cut.x)
                    || poly.All(k => P(k).y > c.y + Cut.y) || poly.All(k => P(k).y < c.y - Cut.y)) { kept.AddRange(poly); continue; }
                var outside = new List<List<PipMeshData.Corner>>();
                for (int s = 0; s < Sides && poly.Count > 2; s++)
                {
                    Vector2 a = Corner(c, s), b = Corner(c, s + 1), n = new Vector2(b.y - a.y, a.x - b.x).normalized;
                    Split(d, cuts, poly, a, n, out var inner, out var outer);
                    if (outer.Count > 2) outside.Add(outer);
                    poly = inner;
                }
                if (poly.Count < 3) { kept.AddRange(whole); continue; }        // never reached the hole
                foreach (var o in outside)
                    for (int k = 1; k + 1 < o.Count; k++) { kept.Add(o[0]); kept.Add(o[k]); kept.Add(o[k + 1]); }
            }
            // the neighbours of a cut edge get its points too
            var todo = new Stack<(PipMeshData.Corner a, PipMeshData.Corner b, PipMeshData.Corner c)>();
            for (int i = 0; i < kept.Count; i += 3) todo.Push((kept[i], kept[i + 1], kept[i + 2]));
            d.tris = new List<PipMeshData.Corner>();
            while (todo.Count > 0)
            {
                var t = todo.Pop();
                bool split = false;
                for (int r = 0; r < 3 && !split; r++)
                {
                    if (cuts.TryGetValue(PipMeshData.Edge(t.a.i, t.b.i), out var m) && m.at != t.c.i)
                    {
                        var mid = new PipMeshData.Corner(m.at, Vector2.Lerp(t.a.uv, t.b.uv, m.from == t.a.i ? m.t : 1 - m.t));
                        todo.Push((t.a, mid, t.c)); todo.Push((mid, t.b, t.c));
                        split = true;
                    }
                    t = (t.b, t.c, t.a);
                }
                if (!split) { d.tris.Add(t.a); d.tris.Add(t.b); d.tris.Add(t.c); }
            }
            d.DropCollapsed();
        }

        static void Split(PipMeshData d, Dictionary<long, (int from, int at, float t)> cuts, List<PipMeshData.Corner> poly, Vector2 a, Vector2 n,
            out List<PipMeshData.Corner> inner, out List<PipMeshData.Corner> outer)
        {
            inner = new List<PipMeshData.Corner>(); outer = new List<PipMeshData.Corner>();
            float Off(PipMeshData.Corner k) { float o = Vector2.Dot((Vector2)d.points[k.i].p - a, n); return Mathf.Abs(o) < 5e-4f ? 0f : o; }
            for (int i = 0; i < poly.Count; i++)
            {
                PipMeshData.Corner p = poly[i], q = poly[(i + 1) % poly.Count];
                float dp = Off(p), dq = Off(q);
                if (dp <= 0) inner.Add(p);
                if (dp >= 0) outer.Add(p);
                if (dp * dq >= 0) continue;
                long e = PipMeshData.Edge(p.i, q.i);
                if (!cuts.TryGetValue(e, out var m))
                {
                    float t = dp / (dp - dq);
                    d.points.Add(PipMeshData.Point.Mix(d.points[p.i], d.points[q.i], t));
                    cuts[e] = m = (p.i, d.points.Count - 1, t);
                }
                var mid = new PipMeshData.Corner(m.at, Vector2.Lerp(p.uv, q.uv, m.from == p.i ? m.t : 1 - m.t));
                inner.Add(mid); outer.Add(mid);
            }
            // only touching the line: nothing on that side
            if (inner.All(k => Off(k) == 0f)) inner.Clear();
            if (outer.All(k => Off(k) == 0f)) outer.Clear();
        }

        // ---- smoothing and filling

        static Vector3 Normal(System.Func<float, float, float> f, float x, float y)
        {
            const float e = 0.004f;
            return new Vector3(f(x - e, y) - f(x + e, y), f(x, y - e) - f(x, y + e), 2 * e).normalized;
        }

        static void Ease(PipMeshData d, Vector2 c, System.Func<float, float, float> f)
        {
            foreach (var v in d.points)
            {
                float r = Radius(v.p, c);
                if (v.p.z < FrontZ || r > BlendTo) continue;
                float to = f(v.p.x, v.p.y);
                if (r > 1.02f && Mathf.Abs(to - v.p.z) > MaxShift) continue;
                v.share = 1f - Mathf.SmoothStep(0, 1, (r - 1.02f) / (BlendTo - 1.02f));
                // the source skin is folded over itself in places: a trace of its relief keeps the layers apart, or they flicker
                to += (v.p.z - to) * 0.2f * Mathf.Clamp01((r - 1.02f) / 0.25f);
                v.p.z = Mathf.Lerp(v.p.z, to, v.share);
                v.smooth = Normal(f, v.p.x, v.p.y);
            }
        }

        /// <summary>The open edges round the hole, joined into loops, in the order a new surface facing the same way needs.</summary>
        static List<List<int>> Loops(PipMeshData d)
        {
            var directed = new HashSet<(int, int)>();
            for (int i = 0; i < d.tris.Count; i += 3)
                for (int j = 0; j < 3; j++) directed.Add((d.tris[i + j].i, d.tris[i + (j + 1) % 3].i));
            var next = new Dictionary<int, List<int>>();
            foreach (var (a, b) in directed)
                if (!directed.Contains((b, a))) { if (!next.TryGetValue(b, out var l)) next[b] = l = new List<int>(); l.Add(a); }
            var loops = new List<List<int>>();
            while (next.Count > 0)
            {
                int start = next.Keys.First(), at = start;
                var loop = new List<int>();
                while (next.TryGetValue(at, out var l))
                {
                    loop.Add(at);
                    int to = l[l.Count - 1];
                    l.RemoveAt(l.Count - 1);
                    if (l.Count == 0) next.Remove(at);
                    at = to;
                }
                if (loop.Count > 2) loops.Add(loop);
            }
            return loops;
        }

        static void Fill(PipMeshData d, Vector2 c, System.Func<float, float, float> f, float side)
        {
            var loops = Loops(d);
            var edge = loops.OrderByDescending(l => Mathf.Abs(Turn(d, l, c))).First();
            Debug.Log($"PIP_BUILDER eye at {c:F2}: {loops.Count} loops, edge of {edge.Count} points, turn {Turn(d, edge, c):F0}");
            var w = new Dictionary<int, float>();                  // weights like the skin around the hole
            foreach (int i in edge) PipMeshData.Point.Add(w, d.points[i].w, 1f / edge.Count);

            PipMeshData.Corner At(int i) => new PipMeshData.Corner(i, PipEyePaint.Uv(side, (Vector2)d.points[i].p - c));
            void Tri(int a, int b, int e) { d.tris.Add(At(a)); d.tris.Add(At(b)); d.tris.Add(At(e)); }
            int New(Vector2 p) { d.points.Add(new PipMeshData.Point { p = new Vector3(p.x, p.y, f(p.x, p.y)), w = w, smooth = Normal(f, p.x, p.y), share = 1f }); return d.points.Count - 1; }

            foreach (var l in loops)
                if (l != edge) for (int k = 1; k + 1 < l.Count; k++) Tri(l[0], l[k], l[k + 1]);      // stray scraps: just closed
            bool ccw = Turn(d, edge, c) > 0;
            int middle = New(c);
            var rings = new List<int[]>();
            for (int r = 1; r <= Rings; r++) rings.Add(Enumerable.Range(0, Sides).Select(s => New(Corner(c, ccw ? s : -s, r / (Rings + 0.8f)))).ToArray());
            for (int s = 0; s < Sides; s++)
            {
                int n = (s + 1) % Sides;
                Tri(rings[0][s], rings[0][n], middle);
                for (int r = 0; r + 1 < Rings; r++) { Tri(rings[r + 1][s], rings[r + 1][n], rings[r][s]); Tri(rings[r][s], rings[r + 1][n], rings[r][n]); }
            }
            // zip the outermost ring to the edge, walking both round together
            var ring = rings[Rings - 1];
            float Angle(int i) { var q = (Vector2)d.points[i].p - c; float a = Mathf.Atan2(q.y / Cut.y, q.x / Cut.x) * Mathf.Rad2Deg; return ccw ? a : -a; }
            int first = Enumerable.Range(0, edge.Count).OrderBy(k => Mathf.Abs(Mathf.DeltaAngle(Angle(ring[0]), Angle(edge[k])))).First();
            float ea = Mathf.DeltaAngle(Angle(ring[0]), Angle(edge[first]));
            int o = 0, u = 0;
            while (o < edge.Count || u < Sides)
            {
                int e0 = edge[(first + o) % edge.Count], e1 = edge[(first + o + 1) % edge.Count], r0 = ring[u % Sides], r1 = ring[(u + 1) % Sides];
                float nextEdge = ea + Mathf.DeltaAngle(Angle(e0), Angle(e1)), nextRing = (u + 1) * 360f / Sides;
                if (u >= Sides || (o < edge.Count && nextEdge <= nextRing)) { Tri(e0, e1, r0); ea = nextEdge; o++; }
                else { Tri(e0, r1, r0); u++; }
            }
        }

        /// <summary>Degrees a loop goes round the eye's middle (± 360 = once).</summary>
        static float Turn(PipMeshData d, List<int> loop, Vector2 c)
        {
            float sum = 0;
            for (int i = 0; i < loop.Count; i++)
                sum += Vector2.SignedAngle((Vector2)d.points[loop[i]].p - c, (Vector2)d.points[loop[(i + 1) % loop.Count]].p - c);
            return sum;
        }
    }
}
