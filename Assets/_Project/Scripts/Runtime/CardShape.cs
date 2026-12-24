using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A hero card (24 Dec 2026, "C2" on the board, the user's pick): a thick frame in the colour of the rarity with two cut corners,
    /// a window for the hero, and below a blade that climbs to the right a field for his name in the same colour.
    /// Drawn from numbers, so it is sharp at any size and can have any colour. This is the card itself; what lies over the hero is a
    /// CardPart, the picture behind him a HeroBackdrop, HeroCut cuts him along the blade and CardShine is the light that runs over it.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardShape : MaskableGraphic
    {
        /// <summary>Something that lies on the blade or runs along with it: its place, from the blade's upper left end.</summary>
        [Serializable]
        public struct Rider
        {
            public RectTransform what;
            public float along, down;
        }

        [Tooltip("The colours of the frame and the field, and of the blade.")]
        public CardInk frame = CardInk.Step(0), slash = CardInk.Step(0);
        [Header("Outline")]
        public float cut = 64f;
        public float round = 26f, line = 8f, rim = 22f, gap = 8f, lip = 10f, foot = 14f;
        [Header("Blade: height over the lower edge at the left and at the right, and how broad it is")]
        public float left = 240f;
        public float right = 326f, blade = 62f;
        [Header("More for rarer ones")]
        [Range(0, 4)] public int stripes;
        public bool gems;
        [Tooltip("Width of the soft edges. For a card that is shown smaller than it is drawn: 1.2 divided by that scale.")]
        public float soft = 1.2f;
        public Rider[] riders = new Rider[0];

        // scratch paper, emptied before every use
        static readonly List<Vector2> P = new List<Vector2>(64), Q = new List<Vector2>(64);
        static readonly Vector2[] Corners = new Vector2[6];

        /// <summary>From the card's edge to the window.</summary>
        public float Edge => line + rim + gap;
        /// <summary>Everything on the blade was measured on a blade of 62.</summary>
        public float Scale => blade / 62f;
        /// <summary>How far the blade is turned, in degrees.</summary>
        public float Turn => Mathf.Atan2(right - left, Mathf.Max(1f, rectTransform.rect.width)) * Mathf.Rad2Deg;

        public void Paint(CardInk forFrame, CardInk forBlade, int step)
        {
            frame = forFrame;
            slash = forBlade;
            stripes = step <= 0 ? 0 : step == 1 ? 2 : 4;
            gems = step >= 2;
            SetVerticesDirty();
            foreach (var part in GetComponentsInChildren<CardPart>(true)) part.SetVerticesDirty();
        }

        /// <summary>The card's outline, 'd' further inside and moved down by 'down'. Always the same number of points.</summary>
        public void Outline(float d, float down, List<Vector2> into, int steps = 4)
        {
            var r = rectTransform.rect;
            float q = Mathf.Max(1f, cut - d * 0.42f), bend = Mathf.Max(Mathf.Min(4f, round), round - d * 0.5f);
            float l = r.xMin + d, e = r.xMax - d, t = r.yMax - d - down, b = r.yMin + d - down;
            Corners[0] = new Vector2(l + q, t);
            Corners[1] = new Vector2(e, t);
            Corners[2] = new Vector2(e, b + q);
            Corners[3] = new Vector2(e - q, b);
            Corners[4] = new Vector2(l, b);
            Corners[5] = new Vector2(l, t - q);
            CardPath.Round(Corners, bend, steps, into);
        }

        /// <summary>The upper edge of the blade: a point on it, and which way is up from it.</summary>
        void Ridge(out Vector2 start, out Vector2 up)
        {
            var r = rectTransform.rect;
            start = new Vector2(r.xMin, r.yMin + left);
            up = new Vector2(left - right, r.width).normalized;
        }

        /// <summary>Keeps what is more than 'down' under the blade's upper edge.</summary>
        public void Below(List<Vector2> p, float down)
        {
            Ridge(out var start, out var up);
            start.y -= down;
            CardPath.Clip(p, -up, -Vector2.Dot(up, start));
        }

        /// <summary>Keeps what is higher than 'down' under the blade's upper edge.</summary>
        public void Above(List<Vector2> p, float down)
        {
            Ridge(out var start, out var up);
            start.y -= down;
            CardPath.Clip(p, up, Vector2.Dot(up, start));
        }

        /// <summary>A place on the card, measured along the blade and down from it.</summary>
        public Vector2 On(float along, float down)
        {
            Ridge(out var start, out var up);
            return start + new Vector2(up.y, -up.x) * along - up * down;
        }

        /// <summary>The window behind the hero. It reaches under the blade.</summary>
        public void Window(List<Vector2> into)
        {
            Outline(Edge, 0f, into);
            if (left > 0f) Above(into, blade * 0.5f);
        }

        /// <summary>Puts everything that rides on the blade in its place.</summary>
        public void Settle()
        {
            var middle = rectTransform.rect.center;
            foreach (var rider in riders)
            {
                if (rider.what == null) continue;
                rider.what.anchorMin = rider.what.anchorMax = Vector2.one * 0.5f;
                rider.what.anchoredPosition = On(rider.along, rider.down) - middle;
                rider.what.localEulerAngles = new Vector3(0f, 0f, Turn);
            }
        }

        float _width, _height;
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            var r = rectTransform.rect;
            if (Mathf.Approximately(r.width, _width) && Mathf.Approximately(r.height, _height)) return;
            _width = r.width;
            _height = r.height;
            if (riders.Length > 0) Settle();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float fade = color.a, thick = rim / 22f;
            var dark = CardPath.Tint.Plain(CardInk.Line);
            Outline(0f, foot, P);
            CardPath.Fill(mesh, P, dark, soft, fade);
            Outline(0f, 0f, P);
            CardPath.Fill(mesh, P, dark, soft, fade);
            Outline(line, lip, P);
            CardPath.Fill(mesh, P, CardPath.Tint.Plain(frame.lip), soft, fade);

            // ---- the frame: light along its upper edge, darker from a little above the blade on
            Outline(line, 0f, P);
            CardPath.Fill(mesh, P, CardPath.Tint.Plain(frame.a), soft, fade);
            float top = r.yMax - line, glow = 70f * thick;
            Color clear = frame.hi;
            clear.a = 0f;
            Copy(P, Q);
            CardPath.Clip(Q, Vector2.up, top - glow);
            CardPath.Fill(mesh, Q, CardPath.Tint.Down(frame.hi, clear, top, top - glow), 0f, fade);
            if (left > 0f)
            {
                Copy(P, Q);
                Below(Q, -90f * thick);
                CardPath.Fill(mesh, Q, CardPath.Tint.Plain(frame.b), soft, fade);
            }
            // light on the frame of the better ones
            var lean = new Vector2(0.829f, -0.559f);
            float s = r.width / 620f;
            for (int i = 0; i < stripes; i++)
            {
                float at = stripes == 2 ? (i == 0 ? 256f : 318f) : i == 0 ? 216f : i == 1 ? 278f : i == 2 ? 666f : 742f;
                float wide = stripes == 2 ? (i == 0 ? 46f : 14f) : i == 0 ? 46f : i == 1 ? 14f : i == 2 ? 60f : 18f;
                float from = Vector2.Dot(lean, new Vector2(r.xMin + at * s, r.yMax)), to = from + wide * s * lean.x;
                Copy(P, Q);
                CardPath.Clip(Q, lean, from);
                CardPath.Clip(Q, -lean, -to);
                CardPath.Fill(mesh, Q, CardPath.Tint.Plain(new Color(1f, 1f, 1f, 0.3f)), soft, fade);
            }
            Outline(line + 4f * thick, 0f, P);
            CardPath.Ring(mesh, P, -2f * thick, 2f * thick, CardPath.Tint.Plain(new Color(1f, 1f, 1f, 0.42f)), Mathf.Min(soft, 3f * thick), fade);

            // ---- the hole for the window, and the field under the blade
            Outline(line + rim, 0f, P);
            CardPath.Fill(mesh, P, dark, soft, fade);
            if (left <= 0f) return;
            Outline(Edge, 0f, P);
            Below(P, blade * 0.5f);
            CardPath.Fill(mesh, P, CardPath.Tint.Down(frame.deep2, frame.deep, r.yMin + (left + right) * 0.5f, r.yMin + Edge), soft, fade);
        }

        static void Copy(List<Vector2> from, List<Vector2> to)
        {
            to.Clear();
            to.AddRange(from);
        }
    }
}
