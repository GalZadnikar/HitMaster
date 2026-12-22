using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A chat message that follows a fighter for a moment (pops in, then disappears).</summary>
    public class EmoteBubble : MonoBehaviour
    {
        public Text label;
        public TMPro.TMP_Text text;
        [Tooltip("The little arrow under the bubble.")]
        public Graphic arrow;
        public Image icon;
        [Tooltip("Optional: plays animated emotes (they are shown without the bubble background).")]
        public EmoteSheetPlayer animated;
        public Graphic background;
        public Color mineColor = new Color(0.25f, 0.65f, 1f, 0.95f);
        public Color othersColor = new Color(1f, 1f, 1f, 0.95f);
        public float popTime = 0.18f;

        Transform _target;
        Vector3 _offset;
        Camera _cam;
        RectTransform _rect, _layer;
        float _shownAt, _until;

        public void Show(ChatMessage message, Vector3 offset, float seconds, Camera cam, RectTransform layer)
        {
            _rect = (RectTransform)transform;
            _layer = layer;
            _target = message.from.transform;
            _offset = offset;
            _cam = cam;
            _shownAt = Time.unscaledTime;
            _until = _shownAt + seconds;

            bool moving = animated != null && message.emote != null && message.emote.Animated;
            bool picture = !moving && icon != null && message.sprite != null;
            if (icon != null)
            {
                icon.sprite = message.sprite;
                icon.enabled = picture;
            }
            if (label != null)
            {
                label.text = message.text;
                label.enabled = !picture && !moving;
            }
            if (text != null)
            {
                text.text = message.text;
                text.enabled = !picture && !moving;
            }
            if (background != null)
            {
                background.color = message.mine || message.from.team == Team.Player ? mineColor : othersColor;
                background.enabled = !moving;
                if (arrow != null)
                {
                    arrow.color = background.color;
                    arrow.enabled = !moving;
                }
            }
            gameObject.SetActive(true);
            if (animated != null)
            {
                if (moving) animated.Play(message.emote);
                else animated.Stop();
            }
            transform.SetAsLastSibling();
            LateUpdate();
        }

        public void HideNow() => gameObject.SetActive(false);

        void LateUpdate()
        {
            if (_target == null || Time.unscaledTime >= _until)
            {
                HideNow();
                return;
            }
            float t = popTime > 0f ? Mathf.Clamp01((Time.unscaledTime - _shownAt) / popTime) : 1f;
            // overshoots a little, then settles
            float scale = t < 1f ? Mathf.LerpUnclamped(0.4f, 1f, 1f + 1.7f * Mathf.Pow(t - 1f, 3f) + 0.7f * Mathf.Pow(t - 1f, 2f)) : 1f;
            _rect.localScale = Vector3.one * scale;
            if (UiUtil.WorldToOverlay(_cam, _layer, _target.position + _offset, out Vector2 pos))
                _rect.anchoredPosition = pos;
        }
    }
}
