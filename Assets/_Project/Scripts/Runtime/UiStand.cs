using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A round stand for a hero on a card, seen a little from above: top, side and a ring of light on it.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiStand : MaskableGraphic
    {
        [Tooltip("The side of the stand, the ring on its top, and the line around everything.")]
        public Color side = new Color(0.3f, 0.1f, 0.5f), ring = new Color(1f, 1f, 1f, 0.55f), line = new Color(0.05f, 0.04f, 0.14f);
        [Tooltip("How thick the stand is, as a part of its width.")]
        public float thick = 0.07f;
        public float outline = 5f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            Vector2 half = r.size * 0.5f, low = Vector2.down * (r.width * thick);
            Pill(mesh, r.center, low, half + Vector2.one * outline, line);
            Pill(mesh, r.center, low, half, side);
            Pill(mesh, r.center, Vector2.zero, half, color);
            Pill(mesh, r.center, Vector2.zero, half * 0.84f, ring);
            Pill(mesh, r.center, Vector2.zero, half * 0.78f, color);
        }

        /// <summary>An ellipse, drawn out downwards.</summary>
        static void Pill(VertexHelper mesh, Vector2 at, Vector2 low, Vector2 half, Color tint)
        {
            const int n = 40;
            int first = mesh.currentVertCount;
            mesh.AddVert(at + low * 0.5f, tint, Vector2.zero);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var p = new Vector2(Mathf.Cos(a) * half.x, Mathf.Sin(a) * half.y);
                mesh.AddVert(at + p + (p.y < 0f || (Mathf.Abs(p.y) < 0.01f && i > 0) ? low : Vector2.zero), tint, Vector2.zero);
            }
            for (int i = 0; i < n; i++) mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % n);
        }
    }
}
