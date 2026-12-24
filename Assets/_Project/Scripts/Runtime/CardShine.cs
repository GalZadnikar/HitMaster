using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The light on a CardShape: a band that slides over the whole card once in a while, and on legendary cards two sparks that
    /// chase each other around the frame. It follows the card's outline by itself, no mask needed.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardShine : MaskableGraphic
    {
        public CardShape card;
        [Tooltip("Seconds between two bands (0 = none) and how long one takes.")]
        public float every = 2.6f;
        public float duration = 0.8f;
        [Tooltip("Width of the band and how far its top leans to the right, as a part of the card's height.")]
        public float width = 0.24f, lean = 0.35f;
        [Header("Around the frame")]
        [Tooltip("Seconds for one round (0 = nothing runs).")]
        public float round;
        public Color spark = new Color(1f, 0.98f, 0.82f, 1f);
        [Tooltip("Length of a spark's tail, as a part of the way around.")]
        public float tail = 0.17f;

        const int Pieces = 18;
        static readonly List<Vector2> P = new List<Vector2>(64);
        static readonly List<float> Way = new List<float>(64);
        float _time, _at = -1f;

        protected override void OnEnable()
        {
            base.OnEnable();
            _time = Mathf.Max(0f, every - 0.6f);
            _at = -1f;
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            float at = -1f;
            if (every > 0f)
            {
                if (_time >= every + duration) _time = 0f;
                if (_time >= every) at = (_time - every) / duration;
            }
            if (round <= 0f && at == _at) return;
            _at = at;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (card == null) return;
            if (_at >= 0f) Band(mesh);
            if (round > 0f)
            {
                float t = (Application.isPlaying ? Time.unscaledTime : 0.3f) / round;
                Spark(mesh, t);
                Spark(mesh, t + 0.5f);
            }
        }

        void Band(VertexHelper mesh)
        {
            var r = card.rectTransform.rect;
            float half = width * r.height * 0.5f, slant = lean * r.height;
            var across = new Vector2(r.height, -slant).normalized;
            float first = Vector2.Dot(across, new Vector2(r.xMin, r.yMax)), last = Vector2.Dot(across, new Vector2(r.xMax, r.yMin));
            float at = Mathf.Lerp(first - half, last + half, Mathf.SmoothStep(0f, 1f, _at));
            Color clear = color;
            clear.a = 0f;
            for (int i = 0; i < 3; i++)
            {
                float a = at + half * (i == 0 ? -1f : i == 1 ? -0.35f : 0.35f), b = at + half * (i == 0 ? -0.35f : i == 1 ? 0.35f : 1f);
                card.Outline(card.line, 0f, P);
                CardPath.Clip(P, across, a);
                CardPath.Clip(P, -across, -b);
                CardPath.Fill(mesh, P, CardPath.Tint.Along(i == 0 ? clear : color, i == 2 ? clear : color, across, a, b), 0f);
            }
        }

        /// <summary>A bright head with a tail that fades, on the middle of the frame. 't' = how many rounds it has made.</summary>
        void Spark(VertexHelper mesh, float t)
        {
            card.Outline(card.line + card.rim * 0.5f, 0f, P);
            int n = P.Count;
            Way.Clear();
            float all = 0f;
            for (int i = 0; i < n; i++)
            {
                Way.Add(all);
                all += (P[(i + 1) % n] - P[i]).magnitude;
            }
            float head = Mathf.Repeat(t, 1f) * all, step = tail * all / Pieces, half = card.rim * 0.5f;
            for (int layer = 0; layer < 2; layer++)
            {
                // a wide faint light under a narrow bright one
                float wide = half * (layer == 0 ? 2.1f : 0.86f), strong = layer == 0 ? 0.34f : 1f;
                int first = mesh.currentVertCount;
                for (int i = 0; i <= Pieces; i++)
                {
                    Place(Mathf.Repeat(head - i * step, all), all, out var p, out var side);
                    float left = 1f - i / (float)Pieces, light = left * left * strong * (i == 0 ? 0f : 1f);
                    Color c = spark, edge = spark;
                    c.a *= light;
                    edge.a = 0f;
                    float w = wide * (0.45f + 0.55f * left);
                    mesh.AddVert(p - side * w, edge, Vector4.zero);
                    mesh.AddVert(p - side * (w * 0.55f), c, Vector4.zero);
                    mesh.AddVert(p + side * (w * 0.55f), c, Vector4.zero);
                    mesh.AddVert(p + side * w, edge, Vector4.zero);
                    if (i == 0) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        int a = first + (i - 1) * 4 + k;
                        mesh.AddTriangle(a, a + 1, a + 5);
                        mesh.AddTriangle(a, a + 5, a + 4);
                    }
                }
            }
        }

        /// <summary>The point this far along the way, and the direction out of the card there.</summary>
        static void Place(float far, float all, out Vector2 p, out Vector2 side)
        {
            int n = P.Count, i = n - 1;
            for (int k = 1; k < n; k++) if (Way[k] > far) { i = k - 1; break; }
            int j = (i + 1) % n;
            float length = (j == 0 ? all : Way[j]) - Way[i], t = length > 0.001f ? (far - Way[i]) / length : 0f;
            p = Vector2.Lerp(P[i], P[j], t);
            Vector2 a = CardPath.Out(P[(i + n - 1) % n], P[i], P[j]), b = CardPath.Out(P[i], P[j], P[(j + 1) % n]);
            side = Vector2.Lerp(a, b, t).normalized;
        }
    }
}
