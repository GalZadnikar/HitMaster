using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Makes a button ask to be tapped while there is something to claim: it breathes, gives a little shake now and then,
    /// and its glow pulses. Switched on and off by code; off means perfectly still.
    /// </summary>
    public class UiAlive : MonoBehaviour
    {
        public float breathe = 0.022f, shakeEvery = 2.6f, shakeDegrees = 2.6f;
        [Tooltip("Optional: fades in and out behind the button.")]
        public CanvasGroup glow;
        [Tooltip("Optional: hops during the shake (the reward's picture).")]
        public RectTransform hop;
        public bool on = true;
        float _time;
        Vector2 _hopRest;
        bool _was;

        void Awake()
        {
            if (hop != null) _hopRest = hop.anchoredPosition;
        }

        void OnDisable() => Rest();

        void Rest()
        {
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            if (hop != null) hop.anchoredPosition = _hopRest;
            if (glow != null) glow.alpha = 0f;
        }

        void Update()
        {
            if (!on)
            {
                if (_was) Rest();
                _was = false;
                return;
            }
            _was = true;
            _time += Time.unscaledDeltaTime;
            float wave = 0.5f + 0.5f * Mathf.Sin(_time * 4.2f);
            transform.localScale = Vector3.one * (1f + breathe * wave);
            if (glow != null) glow.alpha = 0.45f + 0.55f * wave;
            float t = Mathf.Repeat(_time, shakeEvery) / 0.55f;
            float shake = t < 1f ? Mathf.Sin(t * Mathf.PI * 5f) * (1f - t) : 0f;
            transform.localRotation = Quaternion.Euler(0f, 0f, shake * shakeDegrees);
            if (hop != null) hop.anchoredPosition = _hopRest + Vector2.up * (t < 1f ? 16f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * (1f - t * 0.5f) : 0f);
        }
    }
}
