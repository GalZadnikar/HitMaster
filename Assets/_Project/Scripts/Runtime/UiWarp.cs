using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Flying through a warp gate: streaks of light around a bright middle (shader HitMaster/UI Warp). It is the background of
    /// the event's card and bar, and the whole screen for a moment when the event is chosen.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiWarp : MaskableGraphic
    {
        [Tooltip("Where the light comes from, as a part of the rectangle (0.5, 0.5 = its middle).")]
        public Vector2 centre = new Vector2(0.5f, 0.5f);
        [Tooltip("How many units of the pattern fit into half of the shorter side.")]
        public float zoom = 1f;
        [Tooltip("How strong the middle and the streaks are; a card with text on it needs less.")]
        [Range(0f, 1f)] public float strength = 1f;
        [Tooltip("The hole it opens with: 0 = closed, 1 = the whole rectangle.")]
        [Range(0f, 1f)][SerializeField] float open = 1f;

        /// <summary>0 = nothing there, 1 = all of it.</summary>
        public float Open { get => open; set { if (open == value) return; open = value; SetVerticesDirty(); } }
        public float Alpha { get => color.a; set { var c = color; c.a = value; color = c; } }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            var middle = new Vector2(Mathf.Lerp(r.xMin, r.xMax, centre.x), Mathf.Lerp(r.yMin, r.yMax, centre.y));
            float unit = 2f * zoom / Mathf.Max(1f, Mathf.Min(r.width, r.height));
            // far enough for the corner that is furthest away
            float far = 0f;
            var corners = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin) };
            foreach (var c in corners) far = Mathf.Max(far, (c - middle).magnitude * unit);
            foreach (var c in corners)
            {
                var p = (c - middle) * unit;
                var v = UIVertex.simpleVert;
                v.position = c;
                v.color = color;
                v.uv0 = new Vector4(p.x, p.y, open >= 1f ? 1000f : open * (far + 0.4f), strength);
                mesh.AddVert(v);
            }
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }
}
