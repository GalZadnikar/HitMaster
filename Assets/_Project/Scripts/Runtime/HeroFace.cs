using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A hero's small picture in a round frame. The round field cuts it, so nothing of him lies over the circle, and he is drawn as large
    /// as his head allows: a hero without tall hair doesn't look lost in it. Built by ProMeta (Avatar): the field with its mask, the
    /// picture in it with its pivot at the lower edge, and the ring over the cut.
    /// </summary>
    public class HeroFace : MonoBehaviour
    {
        public Image picture;
        [Tooltip("How high the head reaches in the circle (1 = its upper edge).")]
        public float reach = 0.95f;
        [Tooltip("At most this much larger than the picture is made for.")]
        public float largest = 1.2f;

        /// <summary>Without a hero the circle is empty.</summary>
        public static void On(Transform frame, ChampionDef def)
        {
            if (frame != null && frame.TryGetComponent<HeroFace>(out var face)) face.Show(def);
        }

        public void Show(ChampionDef def)
        {
            if (picture == null) return;
            var sprite = def != null ? def.portrait : null;
            picture.sprite = sprite;
            picture.enabled = sprite != null;
            if (sprite == null) return;
            picture.rectTransform.localScale = Vector3.one * Mathf.Clamp(reach / Mathf.Clamp(def.faceHead, 0.5f, 1f), 1f, largest);
        }
    }
}
