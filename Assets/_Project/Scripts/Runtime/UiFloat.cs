using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A slow bob and sway for one special thing on a screen (the season badge, a flame).</summary>
    public class UiFloat : MonoBehaviour
    {
        public float up = 6f, tilt = 2f, speed = 0.5f;
        [Tooltip("Two things side by side shouldn't move as one: 0 to 1.")]
        public float phase;
        Vector2 _rest;
        float _lean;

        void Awake()
        {
            _rest = ((RectTransform)transform).anchoredPosition;
            _lean = Mathf.DeltaAngle(0f, transform.localEulerAngles.z);
        }

        void Update()
        {
            float t = (Time.unscaledTime * speed + phase) * Mathf.PI * 2f;
            var r = (RectTransform)transform;
            r.anchoredPosition = _rest + Vector2.up * (Mathf.Sin(t) * up);
            r.localRotation = Quaternion.Euler(0f, 0f, _lean + Mathf.Sin(t * 0.7f + 1f) * tilt);
        }
    }
}
