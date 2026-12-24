using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Broad rays of light from the middle of its rectangle, bright inside and gone at the end. They turn slowly.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiSunburst : MaskableGraphic
    {
        public int rays = 11;
        [Range(0.1f, 0.9f)] public float width = 0.5f;
        [Tooltip("Degrees per second.")]
        public float speed = 9f;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float far = Mathf.Max(r.width, r.height) * 0.5f, turn = (Application.isPlaying ? Time.unscaledTime : 0f) * speed * Mathf.Deg2Rad;
            Color end = color;
            end.a = 0f;
            float step = Mathf.PI * 2f / Mathf.Max(3, rays);
            for (int i = 0; i < rays; i++)
            {
                float a = i * step + turn, half = step * width * 0.5f;
                int v = mesh.currentVertCount;
                mesh.AddVert(r.center, color, Vector2.zero);
                mesh.AddVert(r.center + new Vector2(Mathf.Cos(a - half), Mathf.Sin(a - half)) * far, end, Vector2.zero);
                mesh.AddVert(r.center + new Vector2(Mathf.Cos(a + half), Mathf.Sin(a + half)) * far, end, Vector2.zero);
                mesh.AddTriangle(v, v + 1, v + 2);
            }
        }
    }
}
