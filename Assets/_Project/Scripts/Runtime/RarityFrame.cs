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
        [Tooltip("The card itself if it is a CardShape: then the word stands on its blade, and there is no plate.")]
        public CardShape card;
        public CardPart blade;
        [Tooltip("The frame means something else (blue and red teams): only the blade has the colour of the rarity.")]
        public bool bladeOnly;
        [Tooltip("Small cuts on the blade behind the word. Off where something else stands there.")]
        public bool cuts = true;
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

        /// <summary>A hero the player does not have: everything grey, only the word still has the colour of the rarity.</summary>
        public static void Grey(Transform card, int hero)
        {
            var look = card != null ? card.GetComponentInChildren<RarityFrame>(true) : null;
            if (look == null || look.card == null) return;
            var info = Rarities.Of(hero);
            look.card.Paint(CardInk.Grey, CardInk.Grey, 0);
            look.Word(info.name);
            if (look.label != null) look.label.color = Color.Lerp(info.color, Color.white, 0.25f);
            look.Light(false);
        }

        /// <summary>No rarity at all: a plain frame without the plate.</summary>
        public void Plain(Sprite plain)
        {
            if (card != null)
            {
                card.Paint(CardInk.Silver, CardInk.Silver, 0);
                Word("");
            }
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
            if (card != null)
            {
                var ink = CardInk.Step(step);
                card.Paint(bladeOnly ? card.frame : ink, ink, step);
                Word(word);
            }
            else if (label != null) label.text = word;
            Light(special);
        }

        /// <summary>The word on the blade, and the small cuts right after it.</summary>
        void Word(string word)
        {
            if (label != null)
            {
                label.text = word;
                label.color = Color.white;
            }
            if (blade == null || !cuts) return;
            float k = card.Scale, wide = 0f;
            if (label != null && word.Length > 0)
            {
                wide = Mathf.Min(label.GetPreferredValues(word, 2000f, 200f).x, label.rectTransform.rect.width);
                if (wide <= 1f) wide = word.Length * label.fontSize * 0.56f;
            }
            blade.cuts = card.Edge + (word.Length > 0 ? 24f * k + wide + 26f * k : 26f * k);
            blade.SetVerticesDirty();
        }

        void Light(bool on)
        {
            foreach (var part in legendary)
                if (part != null && part.activeSelf != on) part.SetActive(on);
        }
    }
}
