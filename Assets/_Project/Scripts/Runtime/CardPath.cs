using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Flat shapes for the hero cards, as plain triangles with soft edges (the interface is drawn without anti-aliasing).
    /// Every shape is a list of corners, clockwise and without dents, so it can be cut along straight lines again and again.
    /// </summary>
    public static class CardPath
    {
        /// <summary>One colour, or a run from one to another along a direction.</summary>
        public struct Tint
        {
            public Color from, to;
            public Vector2 along;
            public float start, end;

            public static Tint Plain(Color c) => new Tint { from = c, to = c };
            public static Tint Down(Color top, Color bottom, float yTop, float yBottom) => new Tint { from = bottom, to = top, along = Vector2.up, start = yBottom, end = yTop };
            public static Tint Along(Color a, Color b, Vector2 direction, float start, float end) => new Tint { from = a, to = b, along = direction, start = start, end = end };

            public Color At(Vector2 p) => start == end ? from : Color.LerpUnclamped(from, to, Mathf.Clamp01((Vector2.Dot(p, along) - start) / (end - start)));
        }

        // scratch paper, emptied before every use
        static readonly List<Vector2> _cut = new List<Vector2>(64);

        /// <summary>The corners in 'c' with a curve of about 'bend' at each of them, 'steps' pieces per curve. Always the same number of points.</summary>
        public static void Round(Vector2[] c, float bend, int steps, List<Vector2> into)
        {
            into.Clear();
            for (int i = 0; i < c.Length; i++)
            {
                Vector2 p = c[i], before = c[(i + c.Length - 1) % c.Length] - p, after = c[(i + 1) % c.Length] - p;
                float r = Mathf.Min(bend, Mathf.Min(before.magnitude, after.magnitude) * 0.49f);
                Vector2 a = p + before.normalized * r, b = p + after.normalized * r;
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps, s = 1f - t;
                    into.Add(s * s * a + 2f * s * t * p + t * t * b);
                }
            }
        }

        /// <summary>Keeps what lies on the side 'normal' points to: dot(normal, p) >= at.</summary>
        public static void Clip(List<Vector2> p, Vector2 normal, float at)
        {
            _cut.Clear();
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                float da = Vector2.Dot(normal, a) - at, db = Vector2.Dot(normal, b) - at;
                if (da >= 0f) _cut.Add(a);
                if (da >= 0f != db >= 0f) _cut.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
            p.Clear();
            p.AddRange(_cut);
        }

        /// <summary>How a corner moves when every side goes out by one.</summary>
        public static Vector2 Out(Vector2 before, Vector2 p, Vector2 after)
        {
            Vector2 a = (p - before).normalized, b = (after - p).normalized;
            if (a == Vector2.zero) a = b;
            if (b == Vector2.zero) b = a;
            var n = new Vector2(-a.y - b.y, a.x + b.x);
            return n / Mathf.Max(0.35f, 1f + Vector2.Dot(a, b));
        }

        static Vector2 OutAt(List<Vector2> p, int i) => Out(p[(i + p.Count - 1) % p.Count], p[i], p[(i + 1) % p.Count]);

        /// <summary>Fills the shape. 'soft' = width of its fading edge (0 = none), half inside and half outside.</summary>
        public static void Fill(VertexHelper mesh, List<Vector2> p, Tint tint, float soft, float alpha = 1f)
        {
            int n = p.Count, first = mesh.currentVertCount, step = soft > 0f ? 2 : 1;
            if (n < 3) return;
            for (int i = 0; i < n; i++)
            {
                Color c = tint.At(p[i]);
                c.a *= alpha;
                if (step == 1) { mesh.AddVert(p[i], c, Vector4.zero); continue; }
                Vector2 o = OutAt(p, i) * (soft * 0.5f);
                mesh.AddVert(p[i] - o, c, Vector4.zero);
                c.a = 0f;
                mesh.AddVert(p[i] + o, c, Vector4.zero);
            }
            for (int i = 1; i < n - 1; i++) mesh.AddTriangle(first, first + i * step, first + (i + 1) * step);
            if (step == 2) Band(mesh, first, n, 2, 0);
        }

        /// <summary>A line of the shape's own form: from 'inside' to 'outside' of its edge, with soft edges.</summary>
        public static void Ring(VertexHelper mesh, List<Vector2> p, float inside, float outside, Tint tint, float soft, float alpha = 1f)
        {
            int n = p.Count, first = mesh.currentVertCount;
            if (n < 3) return;
            for (int i = 0; i < n; i++)
            {
                Vector2 o = OutAt(p, i);
                Color c = tint.At(p[i]), clear = c;
                c.a *= alpha;
                clear.a = 0f;
                mesh.AddVert(p[i] + o * (inside - soft * 0.5f), clear, Vector4.zero);
                mesh.AddVert(p[i] + o * (inside + soft * 0.5f), c, Vector4.zero);
                mesh.AddVert(p[i] + o * (outside - soft * 0.5f), c, Vector4.zero);
                mesh.AddVert(p[i] + o * (outside + soft * 0.5f), clear, Vector4.zero);
            }
            for (int k = 0; k < 3; k++) Band(mesh, first, n, 4, k);
        }

        /// <summary>Two neighbouring rows of points all the way round.</summary>
        static void Band(VertexHelper mesh, int first, int n, int stride, int row)
        {
            for (int i = 0; i < n; i++)
            {
                int a = first + i * stride + row, b = first + (i + 1) % n * stride + row;
                mesh.AddTriangle(a, a + 1, b + 1);
                mesh.AddTriangle(a, b + 1, b);
            }
        }
    }
}
