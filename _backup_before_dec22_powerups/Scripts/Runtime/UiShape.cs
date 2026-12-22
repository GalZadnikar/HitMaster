using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A four-cornered plate with slanted sides, a dark outline and a top-to-bottom gradient, for tabs, name plates and
    /// badges. Each corner can be moved inwards (positive) or outwards (negative) sideways.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiShape : MaskableGraphic
    {
        public float topLeft, topRight, bottomLeft, bottomRight;
        [Tooltip("Colour at the bottom edge; the graphic's own colour is the top edge.")]
        public Color bottom = Color.white;
        public float outline = 6f;
        public Color outlineColor = new Color(0.02f, 0.03f, 0.09f, 1f);
        const float Soft = 1.6f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            var p = new[]
            {
                new Vector2(r.xMin + bottomLeft, r.yMin), new Vector2(r.xMin + topLeft, r.yMax),
                new Vector2(r.xMax - topRight, r.yMax), new Vector2(r.xMax - bottomRight, r.yMin),
            };
            Color low = bottom * new Color(1f, 1f, 1f, color.a), edge = outlineColor;
            edge.a *= color.a;
            for (int i = 0; i < 4; i++) mesh.AddVert(p[i], i == 0 || i == 3 ? low : color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
            // the soft edge of a plate without an outline follows its gradient: with one colour all around, two plates on top
            // of each other had a line between them
            Color high = outline > 0f ? edge : color, deep = outline > 0f ? edge : low;
            if (outline > 0f) Ring(mesh, Grow(p, 0f), Grow(p, outline), edge, edge, 1f);
            Ring(mesh, Grow(p, outline), Grow(p, outline + Soft), high, deep, 0f);
        }

        /// <summary>The corners moved out so that every side is 'by' further away.</summary>
        static Vector2[] Grow(Vector2[] p, float by)
        {
            var grown = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                Vector2 before = (p[i] - p[(i + 3) % 4]).normalized, after = (p[(i + 1) % 4] - p[i]).normalized;
                Vector2 a = new Vector2(-before.y, before.x), b = new Vector2(-after.y, after.x);
                Vector2 middle = (a + b).normalized;
                grown[i] = p[i] + middle * (by / Mathf.Max(0.35f, Vector2.Dot(middle, a)));
            }
            return grown;
        }

        static void Ring(VertexHelper mesh, Vector2[] inner, Vector2[] outer, Color high, Color deep, float outside)
        {
            int first = mesh.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                var tint = i == 0 || i == 3 ? deep : high;
                mesh.AddVert(inner[i], tint, Vector2.zero);
                tint.a *= outside;
                mesh.AddVert(outer[i], tint, Vector2.zero);
            }
            for (int i = 0; i < 4; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % 4 * 2;
                mesh.AddTriangle(a, a + 1, b + 1);
                mesh.AddTriangle(a, b + 1, b);
            }
        }
    }
}
