using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>The green arrow at the left end of a hero's bar: enough cards, he can be upgraded.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiArrow : MaskableGraphic
    {
        [Tooltip("Colour of its lower half; the graphic's own colour is the upper one.")]
        public Color low = new Color(0.16f, 0.72f, 0.12f);
        [Tooltip("As thick as the dark line around the bar it stands on.")]
        public float outline = 3f;
        [Tooltip("Width of the shaft and height of the point, as a part of the whole.")]
        [Range(0.2f, 1f)] public float shaft = 0.5f, point = 0.56f;

        static readonly List<Vector2> P = new List<Vector2>(32); // scratch paper, emptied before every use
        static readonly Vector2[] Three = new Vector2[3], Four = new Vector2[4];

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float neck = r.yMax - r.height * point, half = r.width * shaft * 0.5f, bend = r.width * 0.07f;
            var ink = CardPath.Tint.Plain(CardInk.Line);
            void Point() { Three[0] = new Vector2(r.center.x, r.yMax); Three[1] = new Vector2(r.xMax, neck); Three[2] = new Vector2(r.xMin, neck); CardPath.Round(Three, bend, 3, P); }
            void Shaft() { Four[0] = new Vector2(r.center.x - half, neck + 2f); Four[1] = new Vector2(r.center.x + half, neck + 2f); Four[2] = new Vector2(r.center.x + half, r.yMin); Four[3] = new Vector2(r.center.x - half, r.yMin); CardPath.Round(Four, bend * 0.7f, 3, P); }
            Shaft();
            CardPath.Ring(mesh, P, -1f, outline, ink, 1.2f, color.a);
            Point();
            CardPath.Ring(mesh, P, -1f, outline, ink, 1.2f, color.a);
            Shaft();
            CardPath.Fill(mesh, P, CardPath.Tint.Down(Color.Lerp(color, low, 0.62f), low, neck, r.yMin), 1.2f, color.a);
            Point();
            CardPath.Fill(mesh, P, CardPath.Tint.Down(Color.Lerp(color, Color.white, 0.35f), Color.Lerp(color, low, 0.55f), r.yMax, neck), 1.2f, color.a);
        }
    }
}
