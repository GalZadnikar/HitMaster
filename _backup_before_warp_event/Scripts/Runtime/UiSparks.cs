using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A few drawn particles for a screen, without a particle system: sparks that shoot out and fall (a burning fuse),
    /// or puffs of dust that grow and fade (running feet). Everything follows from the clock, nothing is simulated.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiSparks : MaskableGraphic
    {
        public bool dust;
        public int count = 16;
        public float life = 0.55f, reach = 120f, size = 12f;
        public Color end = new Color(1f, 0.45f, 0.1f, 0f);

        void Update() => SetVerticesDirty();

        static float Random01(int seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.5453f, 1f);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float t = Application.isPlaying ? Time.unscaledTime : 0.3f;
            for (int i = 0; i < count; i++)
            {
                float at = t / life + Random01(i + 7);
                int turn = Mathf.FloorToInt(at) * count + i;
                float age = at - Mathf.Floor(at), speed = 0.45f + 0.55f * Random01(turn + 31);
                float angle = dust ? Mathf.Lerp(0.05f, 0.95f, Random01(turn)) * Mathf.PI : Mathf.Lerp(-0.15f, 1.15f, Random01(turn)) * Mathf.PI;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * (dust ? 0.45f : 1f));
                float far = 1f - (1f - age) * (1f - age);
                var p = way * (reach * speed * far) + Vector2.down * (dust ? 0f : reach * 0.9f * age * age);
                float r = size * (0.6f + 0.6f * Random01(turn + 11)) * (dust ? 0.5f + age : 1f - age);
                Disc(mesh, p, r, Color.Lerp(color, end, dust ? age : age * age), dust ? 9 : 4);
            }
        }

        static void Disc(VertexHelper mesh, Vector2 at, float radius, Color tint, int sides)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(at, tint, Vector2.zero);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                mesh.AddVert(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, tint, Vector2.zero);
                if (i > 0) mesh.AddTriangle(first, first + i, first + i + 1);
            }
        }
    }
}
