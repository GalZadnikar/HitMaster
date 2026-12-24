using TMPro;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Floating number / word that pops over a world position and drifts up. In the same lettering as every other word of the
    /// game (made by HitMaster > Build Match Controls). When it is over it waits, out of sight, for its next number (GameFeel).
    /// </summary>
    public class DamagePopup : MonoBehaviour
    {
        public TMP_Text label;
        public float lifetime = 0.8f;
        public float riseDistance = 150f;
        public float sideJitter = 45f;

        Vector3 _world;
        Camera _cam;
        RectTransform _rect, _layer;
        Vector2 _drift;
        float _age, _scale = 1f;
        Color _color;
        bool _callout;
        /// <summary>It is over.</summary>
        [System.NonSerialized] public System.Action<DamagePopup> done;

        public void Show(string text, Vector3 world, Color color, float scale, Camera cam, bool callout = false)
        {
            _rect = (RectTransform)transform;
            _layer = (RectTransform)transform.parent;
            _world = world;
            _cam = cam;
            _scale = scale;
            _callout = callout;
            _color = color;
            _age = 0f;
            enabled = true;
            _drift = new Vector2(Random.Range(-sideJitter, sideJitter), riseDistance);
            label.text = text;
            label.color = color;
            Apply(0f);
        }

        void Update()
        {
            _age += Time.unscaledDeltaTime;
            float n = _age / lifetime;
            if (n >= 1f) { Rest(); return; }
            Apply(n);
        }

        /// <summary>Out of sight at once. No SetActive: letters that are switched on again are built again.</summary>
        public void Rest()
        {
            if (!enabled) return;
            enabled = false;
            transform.localScale = Vector3.zero;
            done?.Invoke(this);
        }

        void Apply(float n)
        {
            if (UiUtil.WorldToOverlay(_cam, _layer, _world, out Vector2 pos))
            {
                float ease = 1f - (1f - n) * (1f - n);
                pos += _drift * ease;
                if (_callout)
                {
                    float inset = label.preferredWidth * .6f * _scale + 18;
                    pos.x = Mathf.Clamp(pos.x, _layer.rect.xMin + inset, _layer.rect.xMax - inset);
                    pos.y = Mathf.Min(pos.y + 55, _layer.rect.yMax - 215);
                }
                _rect.anchoredPosition = pos;
            }
            // pop big, settle, then shrink away
            float pop = n < 0.1f ? Mathf.Lerp(0.4f, 1.45f, n / 0.1f)
                      : n < 0.22f ? Mathf.Lerp(1.45f, 1f, (n - 0.1f) / 0.12f)
                      : n < 0.75f ? 1f
                      : Mathf.Lerp(1f, 0.6f, (n - 0.75f) / 0.25f);
            if (_callout) pop = Mathf.Min(1.14f, pop);
            _rect.localScale = Vector3.one * (pop * _scale);
            _color.a = n < 0.7f ? 1f : 1f - (n - 0.7f) / 0.3f;
            label.color = _color;
        }
    }
}
