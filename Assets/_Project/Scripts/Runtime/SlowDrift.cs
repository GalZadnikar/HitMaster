using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Something that floats in space: it rises and sinks a little and sways, never turning far (its light is painted on).</summary>
    public class SlowDrift : MonoBehaviour
    {
        public float up = 0.22f, sway = 7f, seconds = 6f, phase;
        Vector3 _rest;
        Quaternion _turn;

        void Awake()
        {
            _rest = transform.localPosition;
            _turn = transform.localRotation;
        }

        void Update()
        {
            float t = (Time.time / seconds + phase) * Mathf.PI * 2f;
            transform.localPosition = _rest + Vector3.up * (Mathf.Sin(t) * up);
            transform.localRotation = _turn * Quaternion.Euler(Mathf.Sin(t * 0.7f + 1f) * sway * 0.6f, Mathf.Sin(t * 0.5f) * sway, Mathf.Cos(t * 0.8f) * sway * 0.6f);
        }
    }
}
