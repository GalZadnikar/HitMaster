using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>The parts of a page pop up one after the other whenever the page opens. After that it does nothing.</summary>
    public class UiEnter : MonoBehaviour
    {
        [Tooltip("In the order they come in.")]
        public RectTransform[] parts = new RectTransform[0];
        public float each = 0.045f, time = 0.32f;
        [Range(0f, 1f)] public float from = 0.72f;
        float _time;

        void OnEnable()
        {
            _time = 0f;
            Place();
        }

        void OnDisable()
        {
            _time = 1000f;
            Place();
        }

        void Update()
        {
            if (_time > parts.Length * each + time) return;
            _time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);  // building the page takes a moment: that isn't part of it
            Place();
        }

        void Place()
        {
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                float t = Mathf.Clamp01((_time - i * each) / time), k = t - 1f;
                parts[i].localScale = Vector3.one * (t <= 0f ? 0f : Mathf.LerpUnclamped(from, 1f, 1f + 2.4f * k * k * k + 1.4f * k * k));
            }
        }
    }
}
