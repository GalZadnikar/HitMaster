using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A slow bob and sway for one special thing on a screen (the season badge, a flame).</summary>
    public class UiFloat : MonoBehaviour
    {
        public float up = 6f, tilt = 2f, speed = 0.5f;
        Vector2 _rest;

        void Awake() => _rest = ((RectTransform)transform).anchoredPosition;

        void Update()
        {
            float t = Time.unscaledTime * speed * Mathf.PI * 2f;
            var r = (RectTransform)transform;
            r.anchoredPosition = _rest + Vector2.up * (Mathf.Sin(t) * up);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f + 1f) * tilt);
        }
    }
}
