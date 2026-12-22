using UnityEngine;
using UnityEngine.EventSystems;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A button that gives way a little under the finger.</summary>
    public class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Range(0.8f, 1f)] public float pressed = 0.95f;
        float _target = 1f;

        void OnDisable()
        {
            _target = 1f;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData e) => _target = pressed;
        public void OnPointerUp(PointerEventData e) => _target = 1f;
        public void OnPointerExit(PointerEventData e) => _target = 1f;

        void Update()
        {
            float now = transform.localScale.x;
            if (Mathf.Approximately(now, _target)) return;
            transform.localScale = Vector3.one * Mathf.MoveTowards(now, _target, Time.unscaledDeltaTime * 0.9f);
        }
    }
}
