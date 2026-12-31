using System.Collections.Generic;
using UnityEngine;

namespace SkiSafe.EditorTools
{
    /// <summary>
    /// Refills the space between the pieces of a texture. Pip's source texture has coarse, wrong-coloured blocks there and dirty
    /// pixels along the pieces' edges, which show as specks along the seams, most when he is small on screen (mip levels).
    /// Every pixel outside a piece, and the outermost <see cref="Rim"/> pixels of it, takes the colour of the nearest clean pixel inside.
    /// </summary>
    public static class PipTexturePadding
    {
        const int Rim = 0;                 // more eats into drawings that cross a seam (eyebrows)

        public static void Refill(Texture2D t, Vector2[] uv, int[] tris)
        {
            int w = t.width, h = t.height, n = w * h;
            var px = t.GetPixels32();
            var covered = new bool[n];
            for (int i = 0; i < tris.Length; i += 3) Draw(covered, w, h, uv[tris[i]], uv[tris[i + 1]], uv[tris[i + 2]]);

            // distance of covered pixels from the edge of their piece
            var depth = new int[n];
            var queue = new Queue<int>();
            for (int i = 0; i < n; i++) if (!covered[i]) queue.Enqueue(i); else depth[i] = int.MaxValue;
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (depth[i] > Rim) continue;
                foreach (int j in Around(i, w, h)) if (depth[j] == int.MaxValue) { depth[j] = depth[i] + 1; queue.Enqueue(j); }
            }
            // clean = deeper than the rim; a piece too thin to have any keeps all its pixels
            var clean = new bool[n];
            var seen = new bool[n];
            var piece = new List<int>();
            for (int s = 0; s < n; s++)
            {
                if (!covered[s] || seen[s]) continue;
                piece.Clear(); piece.Add(s); seen[s] = true;
                bool any = false;
                for (int k = 0; k < piece.Count; k++)
                {
                    any |= depth[piece[k]] > Rim;
                    foreach (int j in Around(piece[k], w, h)) if (covered[j] && !seen[j]) { seen[j] = true; piece.Add(j); }
                }
                foreach (int i in piece) clean[i] = !any || depth[i] > Rim;
            }
            // inside a piece first (a rim pixel never takes a neighbour piece's colour), then the space between
            for (int round = 0; round < 2; round++)
            {
                queue.Clear();
                for (int i = 0; i < n; i++) if (clean[i]) queue.Enqueue(i);
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    foreach (int j in Around(i, w, h))
                        if (!clean[j] && (round == 1 || covered[j])) { clean[j] = true; px[j] = px[i]; queue.Enqueue(j); }
                }
            }
            t.SetPixels32(px);
            t.Apply();
        }

        static IEnumerable<int> Around(int i, int w, int h)
        {
            int x = i % w, y = i / w;
            if (x > 0) yield return i - 1;
            if (x < w - 1) yield return i + 1;
            if (y > 0) yield return i - w;
            if (y < h - 1) yield return i + w;
        }

        static void Draw(bool[] to, int w, int h, Vector2 a, Vector2 b, Vector2 c)
        {
            var size = new Vector2(w, h);
            a *= size; b *= size; c *= size;
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (Mathf.Abs(area) < 1e-6f) return;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x))), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y))), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float qx = x + 0.5f, qy = y + 0.5f;
                    float u = ((b.x - qx) * (c.y - qy) - (b.y - qy) * (c.x - qx)) / area, v = ((c.x - qx) * (a.y - qy) - (c.y - qy) * (a.x - qx)) / area;
                    if (u >= -1e-3f && v >= -1e-3f && u + v <= 1.001f) to[y * w + x] = true;
                }
        }
    }
}
