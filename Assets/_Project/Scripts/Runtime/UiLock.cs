using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The padlock on the card of a hero the player does not have yet, at the left end of his bar like the arrow and the star.
    /// It rattles now and then once he can be bought.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiLock : MaskableGraphic
    {
        [Tooltip("He can be bought: it rattles.")]
        [SerializeField] bool ready;
        public float outline = 3f;
        [Tooltip("Seconds from one rattle to the next, and how far it turns.")]
        public float every = 2.8f, degrees = 10f;

        static readonly Color Light = Ink(0xf6f8fd), Steel = Ink(0xcdd5e4), Shade = Ink(0x8b97b0), Lip = Ink(0x5b667f), Hole = Ink(0x1d2437);
        static readonly List<Vector2> P = new List<Vector2>(32); // scratch paper, emptied before every use
        static readonly Vector2[] Four = new Vector2[4];

        float _time;

        static Color Ink(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);

        public bool Ready
        {
            get => ready;
            set
            {
                if (ready == value) return;
                ready = value;
                transform.localRotation = Quaternion.identity;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            // several on one page don't rattle at the same time
            var bar = transform.parent;
            _time = bar != null && bar.parent != null ? bar.parent.GetSiblingIndex() * 0.37f : 0f;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            transform.localRotation = Quaternion.identity;
        }

        void Update()
        {
            if (!ready) return;
            _time = Mathf.Repeat(_time + Mathf.Min(Time.unscaledDeltaTime, 0.05f), every);
            float t = _time / 0.5f;
            transform.localRotation = Quaternion.Euler(0f, 0f, t < 1f ? Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * degrees : 0f);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float w = r.width, h = r.height, fade = color.a, top = r.yMin + h * 0.6f, lip = h * 0.065f;

            // ---- the bow goes into the body, so it comes first
            float half = w * 0.092f, radius = w * 0.29f;
            var middle = new Vector2(r.center.x, r.yMax - radius - half);
            Bow(mesh, middle, radius, half + outline, top - outline, CardInk.Line, CardInk.Line, fade);
            Body(r.yMin, top);
            CardPath.Ring(mesh, P, -1f, outline, CardPath.Tint.Plain(CardInk.Line), 1.2f, fade);
            Bow(mesh, middle, radius, half, top - outline, Light, Shade, fade);

            // ---- the body: a dark lower lip, the face, and light along its upper edge
            CardPath.Fill(mesh, P, CardPath.Tint.Plain(Lip), 1.2f, fade);
            Body(r.yMin + lip, top);
            CardPath.Fill(mesh, P, CardPath.Tint.Down(Steel, Shade, top, r.yMin + lip), 1.2f, fade);
            CardPath.Clip(P, Vector2.up, top - h * 0.075f);
            CardPath.Fill(mesh, P, CardPath.Tint.Plain(Light), 1.2f, fade);

            // ---- the keyhole
            var hole = CardPath.Tint.Plain(Hole);
            var eye = new Vector2(r.center.x, r.yMin + h * 0.37f);
            float dot = w * 0.125f;
            P.Clear();
            for (int i = 0; i < 14; i++)
            {
                float turn = i * Mathf.PI * 2f / 14f;
                P.Add(eye + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * dot);
            }
            CardPath.Fill(mesh, P, hole, 1.2f, fade);
            P.Clear();
            P.Add(eye + new Vector2(-dot * 0.42f, 0f));
            P.Add(eye + new Vector2(dot * 0.42f, 0f));
            P.Add(new Vector2(eye.x + dot * 0.85f, r.yMin + h * 0.165f));
            P.Add(new Vector2(eye.x - dot * 0.85f, r.yMin + h * 0.165f));
            CardPath.Fill(mesh, P, hole, 1.2f, fade);

            void Body(float low, float high)
            {
                Four[0] = new Vector2(r.xMin, high);
                Four[1] = new Vector2(r.xMax, high);
                Four[2] = new Vector2(r.xMax, low);
                Four[3] = new Vector2(r.xMin, low);
                CardPath.Round(Four, w * 0.22f, 4, P);
            }
        }

        /// <summary>The bow: up from 'low', half a circle, and down again, 'half' to both sides of its middle line.</summary>
        static void Bow(VertexHelper mesh, Vector2 middle, float radius, float half, float low, Color high, Color deep, float alpha)
        {
            const int arc = 14, count = arc + 3;
            const float soft = 1.2f;
            int first = mesh.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                float turn = Mathf.PI * (1f - Mathf.Clamp01((i - 1f) / arc));
                var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                var p = middle + way * radius;
                if (i == 0 || i == count - 1) p.y = low;
                Color c = Color.Lerp(deep, high, Mathf.InverseLerp(middle.y - radius * 0.6f, middle.y + radius, p.y));
                c.a *= alpha;
                Color clear = c;
                clear.a = 0f;
                mesh.AddVert(p + way * (half + soft * 0.5f), clear, Vector4.zero);
                mesh.AddVert(p + way * (half - soft * 0.5f), c, Vector4.zero);
                mesh.AddVert(p - way * (half - soft * 0.5f), c, Vector4.zero);
                mesh.AddVert(p - way * (half + soft * 0.5f), clear, Vector4.zero);
                for (int k = 0; i > 0 && k < 3; k++)
                {
                    int q = first + (i - 1) * 4 + k;
                    mesh.AddTriangle(q, q + 4, q + 5);
                    mesh.AddTriangle(q, q + 5, q + 1);
                }
            }
        }
    }
}
