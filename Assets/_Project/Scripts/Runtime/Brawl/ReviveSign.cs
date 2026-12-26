using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Arena mode: a heart with x2 at the end of a health bar, for as long as this hero still has his REVIVE. So everybody knows before the
    /// fight that he has to be beaten twice (the user's wish, 26 Dec 2026). When he comes back it breaks away, and he has one life like the others.
    /// </summary>
    public class ReviveSign : MonoBehaviour
    {
        Fighter _of;
        RectTransform _heart;
        CanvasGroup _group;
        bool _had;
        float _age;

        /// <summary>Hangs one onto this bar. It goes and comes with it.</summary>
        public static ReviveSign On(FighterHud bar, Fighter of, BrawlKit kit)
        {
            var go = new GameObject("Revive", typeof(RectTransform));
            go.layer = bar.gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(bar.transform, false);
            r.anchorMin = r.anchorMax = new Vector2(1f, 0.5f);
            r.anchoredPosition = new Vector2(20f, 1f);
            r.sizeDelta = Vector2.zero;
            var sign = go.AddComponent<ReviveSign>();
            sign._of = of;
            sign._group = go.AddComponent<CanvasGroup>();
            sign._group.blocksRaycasts = false;
            sign._group.alpha = 0f;

            sign._heart = Part(r, "Heart", 58f);
            var picture = sign._heart.gameObject.AddComponent<Image>();
            picture.sprite = kit.heart;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            var text = Part(sign._heart, "x2", 70f).gameObject.AddComponent<TextMeshProUGUI>();
            if (kit.skin.fonts.Length > 0) text.font = kit.skin.fonts[0];
            text.text = "x2";
            text.fontSize = 30f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = Color.white;
            text.raycastTarget = false;
            text.rectTransform.anchoredPosition = new Vector2(1f, 1f);
            return sign;
        }

        static RectTransform Part(Transform parent, string name, float size)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.gameObject.layer = parent.gameObject.layer;
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(size, size);
            return r;
        }

        void LateUpdate()
        {
            if (_of == null) return;
            bool has = _of.secondWind > 0f && !_of.safe;
            if (has != _had) { _had = has; _age = 0f; }
            _age += Time.unscaledDeltaTime;
            if (has)
            {
                // it pops up, then beats like a heart
                float pop = Mathf.Clamp01(_age / 0.3f) - 1f, beat = Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 6f));
                _group.alpha = 1f;
                _heart.localScale = Vector3.one * (Mathf.Max(0.01f, 1f + 2.7f * pop * pop * pop + 1.7f * pop * pop) * (1f + 0.07f * beat));
                _heart.anchoredPosition = Vector2.zero;
            }
            else if (_group.alpha > 0f)
            {
                // used up: it swells and flies off
                float t = Mathf.Clamp01(_age / 0.6f);
                _group.alpha = 1f - t * t;
                _heart.localScale = Vector3.one * (1f + 1.1f * t);
                _heart.anchoredPosition = new Vector2(0f, 60f * t);
            }
        }
    }
}
