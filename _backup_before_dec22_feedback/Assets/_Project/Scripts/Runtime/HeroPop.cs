using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The hero's picture on a card: its sides and feet are cut by the window, but the head stands out over the frame.
    /// Every hero stands out by the same amount, whatever its height (ChampionDef.cardHead says where the head ends).
    /// Sits on a mask in the place of the window that is open to the top; the picture is its child "Face".
    /// </summary>
    [RequireComponent(typeof(Mask))]
    public class HeroPop : MonoBehaviour
    {
        public RectTransform window;
        [Tooltip("How far the head reaches over the window's top edge.")]
        public float above = 40f;
        [Tooltip("Smallest and largest width of the picture, as a part of the window's width.")]
        public float smallest = 1.03f, largest = 1.35f;

        /// <summary>Dresses the card (or panel) that has one of these somewhere in it.</summary>
        public static void On(Transform card, ChampionDef def)
        {
            var pop = card != null ? card.GetComponentInChildren<HeroPop>(true) : null;
            if (pop != null) pop.Show(def);
        }

        public void Show(ChampionDef def)
        {
            var face = transform.Find("Face");
            if (face == null || !face.TryGetComponent<Image>(out var image)) return;
            var art = def == null ? null : def.cardArt != null ? def.cardArt : def.portrait;
            image.sprite = art;
            image.enabled = art != null;
            if (art == null || window == null) return;
            // wide enough to fill the window, tall enough for the head to reach over it; a tall hero just stands lower
            float w = window.rect.width, reach = window.rect.height + above, head = Mathf.Clamp(def.cardHead, 0.5f, 1f);
            float size = Mathf.Clamp(reach / head, w * smallest, w * largest);
            var r = (RectTransform)face;
            r.sizeDelta = new Vector2(size, size);
            r.anchoredPosition = new Vector2(0f, Mathf.Min(0f, reach - head * size));
        }
    }
}
