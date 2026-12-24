using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Four-pointed stars that light up here and there along the edge of a card. Everything follows from the clock,
    /// nothing is simulated. Used on legendary cards.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiTwinkle : MaskableGraphic
    {
        public int count = 7;
        public float life = 1.5f, size = 26f;
        [Tooltip("How far from the edge they may be, inwards and outwards.")]
        public float band = 16f;
        [Tooltip("Not along the edge but anywhere inside, most of them near the middle (glints on a pile of coins).")]
        public bool inside;

        void Update() => SetVerticesDirty();

        static float Random01(int seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.5453f, 1f);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float t = Application.isPlaying ? Time.unscaledTime : 0.4f;
            for (int i = 0; i < count; i++)
            {
                float at = t / life + Random01(i + 7);
                int turn = Mathf.FloorToInt(at) * count + i;
                float age = at - Mathf.Floor(at), big = Mathf.Sin(age * Mathf.PI);
                // somewhere on the outline: two long sides, two short ones
                float along = Random01(turn + 3) * (r.width + r.height) * 2f, off = (Random01(turn + 11) - 0.5f) * 2f * band;
                Vector2 p = along < r.width ? new Vector2(r.xMin + along, r.yMax + off)
                    : along < r.width + r.height ? new Vector2(r.xMax + off, r.yMax - (along - r.width))
                    : along < 2f * r.width + r.height ? new Vector2(r.xMax - (along - r.width - r.height), r.yMin + off)
                    : new Vector2(r.xMin + off, r.yMin + (along - 2f * r.width - r.height));
                if (inside)
                {
                    float a = Random01(turn + 3) * Mathf.PI * 2f, far = Random01(turn + 11);
                    p = r.center + new Vector2(Mathf.Cos(a) * r.width, Mathf.Sin(a) * r.height) * (far * 0.5f);
                }
                float s = size * big * (0.55f + 0.45f * Random01(turn + 23)), thin = s * 0.2f;
                int first = mesh.currentVertCount;
                mesh.AddVert(p, color, Vector2.zero);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f + age * 0.6f;
                    mesh.AddVert(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (k % 2 == 0 ? s : thin), color, Vector2.zero);
                }
                for (int k = 0; k < 8; k++) mesh.AddTriangle(first, first + 1 + k, first + 1 + (k + 1) % 8);
            }
        }
    }
}
