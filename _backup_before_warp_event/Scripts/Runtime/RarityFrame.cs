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
            Paint((int)rarity, info.name, info.color, info.dark, rarity == Rarity.Legendary);
        }

        /// <summary>The kind of a skin, in the same four colours.</summary>
        public void Show(SkinTier tier)
        {
            var info = SkinTiers.Of(tier);
            Paint((int)tier, info.name, info.color, info.dark, tier == SkinTier.Ultra);
        }

        /// <summary>No rarity at all: a plain frame without the plate.</summary>
        public void Plain(Sprite plain)
        {
            if (frame != null && plain != null) frame.sprite = plain;
            if (plate != null) plate.gameObject.SetActive(false);
            Light(false);
        }

        void Paint(int step, string word, Color color, Color dark, bool special)
        {
            if (frame != null && step < frames.Length && frames[step] != null) frame.sprite = frames[step];
            if (plate != null)
            {
                plate.gameObject.SetActive(true);
                plate.color = color;
                plate.bottom = Color.Lerp(color, dark, 0.55f);
                plate.SetVerticesDirty();
            }
            if (label != null) label.text = word;
            Light(special);
        }

        void Light(bool on)
        {
            foreach (var part in legendary)
                if (part != null && part.activeSelf != on) part.SetActive(on);
        }
    }
}
