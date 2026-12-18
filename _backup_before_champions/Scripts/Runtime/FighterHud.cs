using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Health bar that floats over a fighter. The coloured bar drops instantly; a white "chip" bar
    /// behind it catches up a moment later so every hit reads as a chunk taken off.
    /// </summary>
    public class FighterHud : MonoBehaviour
    {
        public Fighter fighter;
        public RectTransform fill;
        public RectTransform chip;
        [Tooltip("On = floats over the fighter. Off = stays where it is placed (top HUD bar).")]
        public bool followFighter = true;
        [Tooltip("The bar is anchored on its right side and empties from the left.")]
        public bool fillFromRight;
        public Vector3 worldOffset = new Vector3(0f, 2.05f, 0f);
        public float chipDelay = 0.35f;
        public float chipSpeed = 1.4f;
        public float hitShake = 14f;

        Camera _cam;
        RectTransform _rect, _layer;
        float _chip = 1f, _chipWait, _shake;
        Vector2 _home;

        void Awake()
        {
            _rect = (RectTransform)transform;
            _layer = (RectTransform)transform.parent;
            _home = _rect.anchoredPosition;
        }

        void OnEnable()
        {
            if (fighter != null) fighter.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            if (fighter != null) fighter.Damaged -= OnDamaged;
        }

        void OnDamaged(Fighter f, float amount)
        {
            _chipWait = chipDelay;
            _shake = 1f;
        }

        void LateUpdate()
        {
            if (fighter == null) return;
            if (_cam == null) _cam = Camera.main;

            float health = fighter.maxHealth > 0f ? fighter.Health / fighter.maxHealth : 0f;
            float dt = Time.unscaledDeltaTime;

            if (health >= _chip) _chip = health;               // healed / new round: snap
            else if (_chipWait > 0f) _chipWait -= dt;
            else _chip = Mathf.MoveTowards(_chip, health, chipSpeed * dt);

            if (fillFromRight)
            {
                fill.anchorMin = new Vector2(1f - health, 0f);
                chip.anchorMin = new Vector2(1f - _chip, 0f);
            }
            else
            {
                fill.anchorMax = new Vector2(health, 1f);
                chip.anchorMax = new Vector2(_chip, 1f);
            }

            _shake = Mathf.MoveTowards(_shake, 0f, dt * 5f);
            Vector2 jitter = Random.insideUnitCircle * (hitShake * _shake * _shake);
            if (!followFighter)
            {
                _rect.anchoredPosition = _home + jitter;
            }
            else if (UiUtil.WorldToOverlay(_cam, _layer, fighter.transform.position + worldOffset, out Vector2 pos))
            {
                _rect.anchoredPosition = pos + jitter;
            }
        }
    }
}
