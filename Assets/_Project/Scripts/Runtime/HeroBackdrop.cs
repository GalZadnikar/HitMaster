using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // One procedural backdrop for the lobby, champion tray and mid-match picker.
    // Behind every hero on a card it looks like a comic (light, dots, streaks; shader UI Comic), a legendary one has a living sky (UI Cosmic).
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HeroBackdrop : MaskableGraphic
    {
        static readonly Color32[] Palette = {
            new(255,132,34,255), new(17,183,211,255), new(175,77,244,255),
            new(33,201,138,255), new(254,70,119,255), new(64,106,244,255),
            new(255,186,38,255),
            // Quill, Rollo, Buzzy, Volt
            new(126,200,52,255), new(255,118,74,255), new(196,84,240,255), new(104,74,255,255)
        };
        static Material _cosmic, _comic, _grey;
        static readonly List<Vector2> Pane = new List<Vector2>(64); // scratch paper, emptied before every use

        [Tooltip("Light, dots and streaks like in a comic, as on every hero card. Off: the plain rays of the pages.")]
        public bool comic;
        [Tooltip("Always the living sky, not only behind a legendary hero: for the one prize that is worth it.")]
        public bool sky;
        [Tooltip("The window of this card gives the outline. Empty: the whole rectangle.")]
        public CardShape card;
        [Tooltip("Moves the picture inside its outline (1 = half of the shorter side).")]
        public Vector2 shift;

        public override Material defaultMaterial
        {
            get
            {
                if (!comic) return base.defaultMaterial;
                if (_comic == null) _comic = Resources.Load<Material>("HeroDesign/ComicCard");
                return _comic != null ? _comic : base.defaultMaterial;
            }
        }

        /// <summary>The colour of the hero or of its skin (a look, see Skins), and for a legendary hero the turning galaxy instead of plain rays.</summary>
        public void Show(int hero)
        {
            color = ColorOf(hero);
            var def = Champions.Get(hero);
            bool special = sky || (def != null && def.rarity == Rarity.Legendary);
            if (special && _cosmic == null) _cosmic = Resources.Load<Material>("HeroDesign/CosmicCard");
            var wanted = special ? _cosmic : null;
            if (m_Material != wanted) material = wanted;
        }

        /// <summary>Behind a hero the player does not have: the same picture without any colour, and no living sky.</summary>
        public static void Grey(Transform rays)
        {
            if (rays == null || !rays.TryGetComponent<HeroBackdrop>(out var back)) return;
            back.color = new Color32(76, 83, 97, 255);     // much darker than he is: he stands out of it
            if (back.m_Material != null) back.material = null;
        }

        /// <summary>For pictures without their colours (shader UI Gray).</summary>
        public static Material GreyPicture => _grey != null ? _grey : _grey = Resources.Load<Material>("HeroDesign/GrayCard");

        public static void On(Transform rays, int hero)
        {
            if (rays != null && rays.TryGetComponent<HeroBackdrop>(out var back)) back.Show(hero);
        }

        public static Color ColorOf(int look)
        {
            var skin = Skins.Get(look);
            return skin != null ? skin.color : (Color)Palette[Skins.HeroIn(look) % Palette.Length];
        }

        public static void Style(Button card, int index)
        {
            if (!card) return;
            var badge = card.transform.Find("Badge");
            if (!badge || !badge.Find("Portrait")) return;
            var face = badge.Find("Portrait").GetComponent<Image>();
            if (!face || !face.sprite) return;
            badge.GetComponent<Image>().color = new Color(.06f,.045f,.18f);
            var frame = Add(badge, index, new Vector2(142,112));
            frame.gameObject.AddComponent<RectMask2D>();
            face.transform.SetParent(frame,false);
            face.rectTransform.sizeDelta = new Vector2(141,141);
            face.rectTransform.anchoredPosition = new Vector2(0,-10);
            OutlineFace(face);
        }

        static void OutlineFace(Image face)
        {
            var edge = face.gameObject.AddComponent<Outline>();
            edge.effectDistance = new Vector2(1.7f,-2.1f);
            edge.effectColor = new Color(.045f,.022f,.14f,.88f);
        }

        static RectTransform Add(Transform parent,int index,Vector2 size)
        {
            var art = new GameObject("Hero rays",typeof(RectTransform)).AddComponent<HeroBackdrop>();
            art.transform.SetParent(parent,false);
            art.rectTransform.sizeDelta = size;
            art.raycastTarget = false;
            art.color = Palette[index % Palette.Length];
            return art.rectTransform;
        }

        /// <summary>One flat piece in the window's form; the shader paints the picture on it.</summary>
        void Flat(VertexHelper mesh)
        {
            var rect = rectTransform.rect;
            Pane.Clear();
            float soft = 0f;
            if (card != null)
            {
                card.Window(Pane);
                Vector2 off = Vector2.zero;
                for (var t = transform; t != null && t != card.transform; t = t.parent) off += (Vector2)t.localPosition;
                float left = float.MaxValue, right = float.MinValue, low = float.MaxValue, high = float.MinValue;
                for (int i = 0; i < Pane.Count; i++)
                {
                    var p = Pane[i] - off;
                    Pane[i] = p;
                    left = Mathf.Min(left, p.x);
                    right = Mathf.Max(right, p.x);
                    low = Mathf.Min(low, p.y);
                    high = Mathf.Max(high, p.y);
                }
                // the middle of what the blade leaves free
                low += Mathf.Abs(card.right - card.left) * .5f;
                rect = Rect.MinMaxRect(left, low, right, Mathf.Max(low + 1f, high));
                soft = card.soft * .5f;
            }
            else
            {
                Pane.Add(new Vector2(rect.xMin, rect.yMin));
                Pane.Add(new Vector2(rect.xMin, rect.yMax));
                Pane.Add(new Vector2(rect.xMax, rect.yMax));
                Pane.Add(new Vector2(rect.xMax, rect.yMin));
            }
            float half = Mathf.Max(.5f, Mathf.Min(rect.width, rect.height) * .5f), dots = Mathf.Clamp(half * .1f, 9f, 26f) / half;
            int n = Pane.Count, step = soft > 0f ? 2 : 1, first = mesh.currentVertCount;
            if (n < 3) return;
            void Add(Vector2 p, Color c)
            {
                Vector2 q = (p - rect.center) / half + shift;
                mesh.AddVert(p, c, new Vector4(q.x, q.y, dots, 0f));
            }
            Color clear = color;
            clear.a = 0f;
            for (int i = 0; i < n; i++)
            {
                if (step == 1) { Add(Pane[i], color); continue; }
                Vector2 o = CardPath.Out(Pane[(i + n - 1) % n], Pane[i], Pane[(i + 1) % n]) * soft;
                Add(Pane[i] - o, color);
                Add(Pane[i] + o, clear);
            }
            for (int i = 1; i < n - 1; i++) mesh.AddTriangle(first, first + i * step, first + (i + 1) * step);
            if (step == 1) return;
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                mesh.AddTriangle(a, a + 1, b + 1);
                mesh.AddTriangle(a, b + 1, b);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (comic) { Flat(mesh); return; }
            var rect = rectTransform.rect;
            Color dark = Color.Lerp(color,new Color(.06f,.02f,.23f),.65f);
            Color light = Color.Lerp(color,Color.white,.58f);
            float unit = 2f / Mathf.Max(1f,Mathf.Min(rect.width,rect.height));
            mesh.AddVert(rect.center,light,Vector2.zero);
            // Split each edge into wedges, with a bright centre behind the silhouette.
            for (int side=0;side<4;side++)
            {
                Vector2 Corner(int k) => new Vector2((k==1 || k==2)?rect.xMax:rect.xMin,
                    (k==2 || k==3)?rect.yMax:rect.yMin);
                for (int i=0;i<8;i++)
                {
                    int start = mesh.currentVertCount;
                    for (int j=0;j<2;j++)
                    {
                        Vector2 p = Vector2.Lerp(Corner(side),Corner((side+1)%4),(i+j)/8f);
                        Color tint = Color.Lerp(dark,color,Mathf.InverseLerp(rect.yMin,rect.yMax,p.y));
                        mesh.AddVert(p,i%2==0?tint:Color.Lerp(tint,light,.22f),(p-rect.center)*unit);
                    }
                    mesh.AddTriangle(0,start,start+1);
                }
            }
        }
    }
}
