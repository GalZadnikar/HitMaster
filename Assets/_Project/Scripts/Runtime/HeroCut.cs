using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Fits the hero's picture into a CardShape: the blade cuts him off below and the window at one side or at both; over the top edge, and
    /// at the side of his weapon, he stands out of the card. He throws a shadow on the picture behind him. Sits on his Image.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class HeroCut : BaseMeshEffect
    {
        public CardShape card;
        [Tooltip("Cut off by the window's left and right edge.")]
        public bool atLeft = true, atRight = true;
        [Tooltip("Where he is not cut by the window: how far he may stand out over the card's own edge.")]
        public float over = 60f;
        [Tooltip("The shadow behind him, for a card 620 wide.")]
        public Vector2 shadow = new Vector2(14f, -12f);
        [Range(0f, 1f)] public float dark = 0.6f;

        struct Corner { public Vector2 p, uv; }
        // scratch paper, emptied before every use
        static readonly List<Corner> A = new List<Corner>(16), B = new List<Corner>(16), Quad = new List<Corner>(4);
        static readonly List<Vector2> Pane = new List<Vector2>(64);

        /// <summary>He moved on the card: cut him again.</summary>
        public void Again() { if (graphic != null) graphic.SetVerticesDirty(); }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || card == null || mesh.currentVertCount != 4) return;
            // from the picture's own place to the card's, whatever turns and grows between them
            var toCard = Matrix4x4.identity;
            for (var t = transform; t != null && t != card.transform; t = t.parent) toCard = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * toCard;
            var back = toCard.inverse;
            if (!back.ValidTRS()) return;
            Quad.Clear();
            var v = UIVertex.simpleVert;
            Color32 tint = Color.white;
            for (int i = 0; i < 4; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                tint = v.color;
                Quad.Add(new Corner { p = toCard.MultiplyPoint3x4(v.position), uv = v.uv0 });
            }
            mesh.Clear();
            var r = card.rectTransform.rect;
            float edge = card.Edge;
            if (dark > 0f)
            {
                A.Clear();
                Vector2 fall = shadow * (r.width / 620f);
                foreach (var c in Quad) A.Add(new Corner { p = c.p + fall, uv = c.uv });
                // the shadow stays in the window
                card.Window(Pane);
                for (int i = 0; i < Pane.Count && A.Count > 0; i++)
                {
                    Vector2 a = Pane[i], b = Pane[(i + 1) % Pane.Count], along = b - a;
                    if (along.sqrMagnitude < 0.01f) continue;
                    var inside = new Vector2(along.y, -along.x).normalized;
                    Clip(inside, Vector2.Dot(inside, a));
                }
                Emit(mesh, back, new Color32(22, 10, 46, (byte)(tint.a * dark)));
            }
            A.Clear();
            A.AddRange(Quad);
            if (card.left > 0f)
            {
                Vector2 foot = card.On(0f, card.blade * 0.4f), up = (card.On(0f, 0f) - card.On(0f, 1f)).normalized;
                Clip(up, Vector2.Dot(up, foot));
            }
            else Clip(Vector2.up, r.yMin + edge); // no blade: the window goes down to the frame
            Clip(Vector2.right, atLeft ? r.xMin + edge : r.xMin - over);
            Clip(Vector2.left, atRight ? -(r.xMax - edge) : -(r.xMax + over));
            Emit(mesh, back, tint);
        }

        static void Clip(Vector2 normal, float at)
        {
            B.Clear();
            for (int i = 0; i < A.Count; i++)
            {
                Corner a = A[i], b = A[(i + 1) % A.Count];
                float da = Vector2.Dot(normal, a.p) - at, db = Vector2.Dot(normal, b.p) - at;
                if (da >= 0f) B.Add(a);
                if (da >= 0f == db >= 0f) continue;
                float t = da / (da - db);
                B.Add(new Corner { p = Vector2.Lerp(a.p, b.p, t), uv = Vector2.Lerp(a.uv, b.uv, t) });
            }
            A.Clear();
            A.AddRange(B);
        }

        static void Emit(VertexHelper mesh, Matrix4x4 back, Color32 tint)
        {
            int first = mesh.currentVertCount;
            if (A.Count < 3) return;
            foreach (var c in A) mesh.AddVert(back.MultiplyPoint3x4(c.p), tint, c.uv);
            for (int i = 1; i < A.Count - 1; i++) mesh.AddTriangle(first, first + i, first + i + 1);
        }
    }
}
