using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Gives a hero card the colour of its rarity: the frame, a plate with the word, and for legendary heroes a light that
    /// slides over it and stars along its edge. Sits on the card itself; screens call RarityFrame.On(card, hero).
    /// </summary>
    public class RarityFrame : MonoBehaviour
    {
        [Tooltip("The card's own picture. Leave empty where the frame means something else (blue and red teams).")]
        public Image frame;
        [Tooltip("One per rarity, common first.")]
        public Sprite[] frames = new Sprite[0];
        public UiShape plate;
        public TMP_Text label;
        [Tooltip("Only on for legendary heroes.")]
        public GameObject[] legendary = new GameObject[0];

        public static void On(Transform card, int hero)
        {
            var look = card != null ? card.GetComponentInChildren<RarityFrame>(true) : null;
            if (look != null) look.Show(Champions.Get(hero) != null ? Champions.Get(hero).rarity : Rarity.Common);
        }

        public void Show(Rarity rarity)
        {
            var info = Rarities.Of(rarity);
            if (frame != null && (int)rarity < frames.Length && frames[(int)rarity] != null) frame.sprite = frames[(int)rarity];
            if (plate != null)
            {
                plate.color = info.color;
                plate.bottom = Color.Lerp(info.color, info.dark, 0.55f);
                plate.SetVerticesDirty();
            }
            if (label != null) label.text = info.name;
            foreach (var part in legendary)
                if (part != null && part.activeSelf != (rarity == Rarity.Legendary)) part.SetActive(rarity == Rarity.Legendary);
        }
    }
}
