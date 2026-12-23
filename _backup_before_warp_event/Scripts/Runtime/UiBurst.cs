using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// One big burst of stars and confetti from the middle of its own rectangle, whenever Fire is called: a level up, a new
    /// power-up. Everything follows from the clock, nothing is simulated, and it draws nothing while it rests.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiBurst : MaskableGraphic
    {
        public int count = 46;
        public float life = 1.1f, reach = 720f, size = 30f, fall = 620f;
        Color _a = Color.white, _b = Color.white;
        float _from = -100f;
        int _seed;
        bool _drawn;

        public void Fire(Color a, Color b)
        {
            _a = a;
            _b = b;
            _from = Time.unscaledTime;
            _seed += 101;
            SetVerticesDirty();
        }

        void Update()
        {
            bool on = Time.unscaledTime - _from < life;
            if (on || _drawn) SetVerticesDirty();
            _drawn = on;
        }

        static float Random01(int seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.5453f, 1f);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float t = Time.unscaledTime - _from;
            if (t < 0f || t >= life) return;
            for (int i = 0; i < count; i++)
            {
                int s = _seed + i * 7;
                float mine = life * (0.6f + 0.4f * Random01(s + 1)), age = t / mine;
                if (age >= 1f) continue;
                float angle = (i + Random01(s + 2)) / count * Mathf.PI * 2f, far = reach * (0.35f + 0.65f * Random01(s + 3));
                float out01 = 1f - Mathf.Pow(1f - age, 3f);
                var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (far * out01) + Vector2.down * (fall * age * age);
                float r = size * (0.5f + 0.8f * Random01(s + 4)) * Mathf.Min(1f, (1f - age) * 2.2f);
                Color tint = i % 5 == 0 ? Color.white : Color.Lerp(_a, _b, Random01(s + 5));
                tint.a *= color.a;
                float turn = (Random01(s + 6) - 0.5f) * 14f * age + angle;
                if (i % 2 == 0) Star(mesh, p, r, turn, tint);
                else Strip(mesh, p, r, turn, Mathf.Cos(t * 9f + i), tint);
            }
        }

        static void Star(VertexHelper mesh, Vector2 at, float r, float turn, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(at, tint, Vector2.zero);
            for (int k = 0; k < 10; k++)
            {
                float a = k * Mathf.PI / 5f + turn, far = k % 2 == 0 ? r : r * 0.46f;
                mesh.AddVert(at + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * far, tint, Vector2.zero);
            }
            for (int k = 0; k < 10; k++) mesh.AddTriangle(first, first + 1 + k, first + 1 + (k + 1) % 10);
        }

        /// <summary>A piece of paper that turns over while it falls.</summary>
        static void Strip(VertexHelper mesh, Vector2 at, float r, float turn, float flip, Color tint)
        {
            var along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (r * 0.75f);
            var across = new Vector2(-along.y, along.x) * (0.55f * flip);
            int v = mesh.currentVertCount;
            mesh.AddVert(at - along - across, tint, Vector2.zero);
            mesh.AddVert(at - along + across, tint, Vector2.zero);
            mesh.AddVert(at + along + across, tint, Vector2.zero);
            mesh.AddVert(at + along - across, tint, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2);
            mesh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
