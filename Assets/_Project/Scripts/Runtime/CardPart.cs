using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A piece of a CardShape with a place of its own between the other things on the card. It is as large as the card.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardPart : MaskableGraphic
    {
        public enum Kind
        {
            [Tooltip("The blade across the card, over the hero.")] Blade,
            [Tooltip("Two stones on the whole corners, if the card has them.")] Gems,
            [Tooltip("The field under the blade, for a mask.")] Field,
            [Tooltip("The light around a chosen card.")] Focus,
            [Tooltip("The shade at the hero's feet that a name can stand on.")] Fade,
        }

        public Kind kind;
        public CardShape card;
        [Tooltip("Blade: where the small cuts begin, along it (0 = none).")]
        public float cuts;
        [Tooltip("Fade: from the card's lower edge, how high it is quite dark, and where it ends.")]
        public float solid = 50f, high = 120f;

        static readonly List<Vector2> P = new List<Vector2>(64), Q = new List<Vector2>(64);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (card == null) return;
            if (kind == Kind.Blade) Blade(mesh);
            else if (kind == Kind.Gems) { if (card.gems) Gems(mesh); }
            else if (kind == Kind.Focus) Focus(mesh);
            else if (kind == Kind.Fade) Fade(mesh);
            else
            {
                card.Outline(card.Edge, 0f, P);
                card.Below(P, card.blade);
                CardPath.Fill(mesh, P, CardPath.Tint.Plain(color), 0f);
            }
        }

        void Blade(VertexHelper mesh)
        {
            float k = card.Scale, h = card.blade, soft = card.soft, fade = color.a;
            var ink = card.slash;
            card.Outline(card.Edge - card.gap * 0.5f, 0f, P);
            void Strip(float from, float to, Color c)
            {
                Q.Clear();
                Q.AddRange(P);
                card.Below(Q, from);
                card.Above(Q, to);
                CardPath.Fill(mesh, Q, CardPath.Tint.Plain(c), soft, fade);
            }
            Color shadow = CardInk.Line;
            shadow.a = 0.34f;
            Strip(h, h + 20f * k, shadow);
            Strip(-7f * k, h + 9f * k, CardInk.Line);
            Strip(2f * k, h, ink.a);
            Strip(h * 0.53f, h, ink.b);
            Strip(2f * k, 9f * k, ink.hi);
            if (cuts <= 0f) return;
            float end = card.rectTransform.rect.xMax - card.Edge + card.gap * 0.5f;
            for (float u = cuts; card.On(u, 0f).x < end; u += 32f * k)
            {
                float light = 0.72f - (u - cuts) / (420f * k);
                if (light <= 0.02f) break;
                Q.Clear();
                Q.Add(card.On(u + 12f * k, 15f * k));
                Q.Add(card.On(u + 27f * k, 15f * k));
                Q.Add(card.On(u + 15f * k, 50f * k));
                Q.Add(card.On(u, 50f * k));
                CardPath.Clip(Q, Vector2.left, -end);
                CardPath.Fill(mesh, Q, CardPath.Tint.Plain(new Color(1f, 1f, 1f, light * light)), soft, fade);
            }
        }

        void Gems(VertexHelper mesh)
        {
            var r = card.rectTransform.rect;
            float k = card.rim / 22f;
            Stone(mesh, new Vector2(r.xMax - card.line - 18f * k, r.yMax - card.line - 18f * k), 27f * k);
            Stone(mesh, new Vector2(r.xMin + card.line + 18f * k, r.yMin + card.line + 12f * k), 27f * k);
        }

        void Stone(VertexHelper mesh, Vector2 at, float a)
        {
            float soft = card.soft, fade = color.a, edge = a * 0.31f;
            var ink = card.slash;
            void Shape(Color c, params Vector2[] points)
            {
                Q.Clear();
                foreach (var p in points) Q.Add(at + p);
                CardPath.Fill(mesh, Q, CardPath.Tint.Plain(c), soft, fade);
            }
            Vector2 n = Vector2.up, e = Vector2.right;
            Shape(CardInk.Line, n * (a + edge), e * (a + edge), -n * (a + edge), -e * (a + edge));
            Shape(ink.b, n * a, e * a, -n * a, -e * a);
            Shape(ink.a, -e * a, e * a, -n * a);
            Shape(Color.Lerp(ink.hi, ink.a, 0.35f), n * a, e * a, -e * a);
            Shape(new Color(1f, 1f, 1f, 0.92f), new Vector2(-0.10f, 0.72f) * a, new Vector2(-0.34f, 0.06f) * a, new Vector2(-0.66f, 0.06f) * a);
            Shape(ink.b, e * a, -n * a, new Vector2(0.1f, 0f) * a);
        }

        void Fade(VertexHelper mesh)
        {
            float ground = card.rectTransform.rect.yMin;
            Color c = card.frame.deep, clear = c;
            c.a = 0.95f * color.a;
            clear.a = 0f;
            card.Outline(card.Edge, 0f, P);
            CardPath.Clip(P, Vector2.down, -(ground + solid));
            CardPath.Fill(mesh, P, CardPath.Tint.Plain(c), 0f);
            card.Outline(card.Edge, 0f, P);
            CardPath.Clip(P, Vector2.up, ground + solid);
            CardPath.Clip(P, Vector2.down, -(ground + high));
            CardPath.Fill(mesh, P, CardPath.Tint.Down(clear, c, ground + high, ground + solid), 0f);
        }

        void Focus(VertexHelper mesh)
        {
            float half = card.foot * 0.5f, k = Mathf.Max(0.6f, card.rim / 14f);
            card.Outline(-half, half, P);
            Color c = color, glow = color, clear = color;
            glow.a *= 0.5f;
            clear.a = 0f;
            // a wide soft light, and a bright line on it
            CardPath.Ring(mesh, P, 4f * k, 11f * k, CardPath.Tint.Plain(glow), 14f * k);
            CardPath.Ring(mesh, P, -2f, 6f * k, CardPath.Tint.Plain(c), card.soft);
            CardPath.Ring(mesh, P, 0.5f * k, 3.5f * k, CardPath.Tint.Plain(Color.Lerp(c, Color.white, 0.8f)), card.soft);
        }
    }
}
