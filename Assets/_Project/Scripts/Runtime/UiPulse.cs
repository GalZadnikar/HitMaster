using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A gentle breathing scale for the one thing on a screen that should ask to be pressed (the PLAY button).</summary>
    public class UiPulse : MonoBehaviour
    {
        [Tooltip("How much bigger it gets at the peak (0.04 = 4%).")]
        public float amount = 0.04f;
        [Tooltip("Pulses per second.")]
        public float speed = 0.9f;

        Vector3 _base = Vector3.one;

        void OnEnable() => _base = transform.localScale;
        void OnDisable() => transform.localScale = _base;

        void Update()
        {
            float s = 1f + amount * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed * Mathf.PI * 2f));
            transform.localScale = _base * s;
        }
    }
}
