using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Dust in the light of a page: a few small stars that rise slowly, light up and go out. Everything follows from the clock,
    /// nothing is simulated.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiMotes : MaskableGraphic
    {
        public int count = 18;
        public float life = 7f, size = 17f, rise = 260f, sway = 26f;

        void Update() => SetVerticesDirty();

        static float Random01(int seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.5453f, 1f);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float t = Application.isPlaying ? Time.unscaledTime : 0.4f;
            for (int i = 0; i < count; i++)
            {
                float mine = life * (0.7f + 0.6f * Random01(i + 61)), at = t / mine + Random01(i + 7);
                int turn = Mathf.FloorToInt(at) * count + i;
                float age = at - Mathf.Floor(at);
                var p = new Vector2(Mathf.Lerp(r.xMin, r.xMax, Random01(turn + 3)) + Mathf.Sin(age * 6f + i) * sway,
                    Mathf.Lerp(r.yMin - rise * 0.5f, r.yMax - rise * 0.3f, Random01(turn + 11)) + age * rise);
                float s = size * (0.4f + 0.6f * Random01(turn + 23));
                Color c = color;
                c.a *= Mathf.Sin(age * Mathf.PI) * (0.4f + 0.6f * Random01(turn + 29));
                Star(mesh, p, s, age * 1.4f + i, c);
            }
        }

        /// <summary>A four-pointed star.</summary>
        internal static void Star(VertexHelper mesh, Vector2 at, float s, float turn, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(at, tint, Vector2.zero);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f + turn;
                mesh.AddVert(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (k % 2 == 0 ? s : s * 0.3f), tint, Vector2.zero);
            }
            for (int k = 0; k < 8; k++) mesh.AddTriangle(first, first + 1 + k, first + 1 + (k + 1) % 8);
        }
    }
}
