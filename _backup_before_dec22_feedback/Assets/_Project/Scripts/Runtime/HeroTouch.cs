using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// An invisible area over the hero in the menu: drag sideways to turn the hero, tap to open something.
    /// Left alone, the hero turns back to face the player.
    /// </summary>
    public class HeroTouch : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Tooltip("Degrees for a drag across the whole screen.")]
        public float degreesPerScreen = 420f;
        public float returnDelay = 2.5f;

        public event Action Tapped;
        /// <summary>Degrees away from facing the player.</summary>
        public float Heading { get; private set; }

        float _spin, _idle, _moved;
        bool _held;

        void OnDisable()
        {
            Heading = _spin = 0f;
            _held = false;
        }

        public void OnPointerDown(PointerEventData e)
        {
            _held = true;
            _moved = _spin = 0f;
        }

        public void OnDrag(PointerEventData e)
        {
            float turn = -e.delta.x / Mathf.Max(1, Screen.width) * degreesPerScreen;
            _moved += e.delta.magnitude;
            Heading += turn;
            _spin = Mathf.Lerp(_spin, turn / Mathf.Max(0.001f, Time.unscaledDeltaTime), 0.5f);
        }

        public void OnPointerUp(PointerEventData e)
        {
            _held = false;
            _idle = 0f;
            if (_moved < Screen.width * 0.02f) Tapped?.Invoke();
        }

        void Update()
        {
            if (_held) return;
            float dt = Time.unscaledDeltaTime;
            // keeps turning for a moment, then comes back the short way round
            Heading += _spin * dt;
            _spin = Mathf.MoveTowards(_spin, 0f, 900f * dt) * Mathf.Exp(-3f * dt);
            _idle += dt;
            if (_idle > returnDelay) Heading = Mathf.LerpAngle(Heading, 0f, 1f - Mathf.Exp(-4f * dt));
        }
    }
}
