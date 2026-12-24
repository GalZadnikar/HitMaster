using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // One procedural backdrop for the lobby, champion tray and mid-match picker.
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
        static Material _cosmic;

        /// <summary>The colour of the hero or of its skin (a look, see Skins), and for a legendary hero the turning galaxy instead of plain rays.</summary>
        public void Show(int hero)
        {
            color = ColorOf(hero);
            var def = Champions.Get(hero);
            bool special = def != null && def.rarity == Rarity.Legendary;
            if (special && _cosmic == null) _cosmic = Resources.Load<Material>("HeroDesign/CosmicCard");
            var wanted = special ? _cosmic : null;
            if (m_Material != wanted) material = wanted;
        }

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

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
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
