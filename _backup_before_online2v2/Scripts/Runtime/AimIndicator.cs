using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Ground strip that shows where a skillshot will fly: starts at the fighter, as long as the range,
    /// as wide as the projectile. Used for the player's manual aim and as the enemy's wind-up telegraph.
    /// </summary>
    public class AimIndicator : MonoBehaviour
    {
        public MeshRenderer strip;
        [Tooltip("Optional ring shown where a lobbed shot will land (a separate object, not a child of the strip).")]
        public MeshRenderer targetRing;
        public float width = 0.8f;
        public float groundY = 0.06f;
        public float scrollSpeed = 2.2f;
        public Color readyColor = new Color(1f, 1f, 1f, 0.9f);
        public Color notReadyColor = new Color(1f, 1f, 1f, 0.3f);

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        MaterialPropertyBlock _mpb;
        Transform _follow;
        Vector3 _flashDir;
        float _flashLength, _flashTimer, _flashDuration;
        float _scroll;

        void OnEnable()
        {
            _mpb = new MaterialPropertyBlock();
            if (strip != null) strip.enabled = false;
            if (targetRing != null) targetRing.enabled = false;
        }

        public void Show(Vector3 origin, Vector3 direction, float length, bool ready)
        {
            _flashTimer = 0f;
            if (targetRing != null) targetRing.enabled = false;
            Place(origin, direction, length, ready ? readyColor : notReadyColor);
        }

        /// <summary>Aim line up to the landing point of a lobbed shot, plus a ring the size of the blast.</summary>
        public void ShowLob(Vector3 origin, Vector3 direction, float distance, float blastRadius, bool ready)
        {
            _flashTimer = 0f;
            Color color = ready ? readyColor : notReadyColor;
            Place(origin, direction, distance, color);
            if (targetRing == null) return;
            direction.y = 0f;
            Vector3 centre = origin + direction.normalized * distance;
            centre.y = groundY + 0.01f;
            var t = targetRing.transform;
            t.SetPositionAndRotation(centre, Quaternion.Euler(90f, 0f, 0f));
            t.localScale = Vector3.one * (blastRadius * 2f);
            targetRing.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetVector(BaseMapStId, new Vector4(1f, 1f, 0f, 0f));
            targetRing.SetPropertyBlock(_mpb);
            targetRing.enabled = true;
        }

        public void Hide()
        {
            if (targetRing != null) targetRing.enabled = false;
            if (_flashTimer > 0f) return; // a flash finishes on its own
            if (strip != null) strip.enabled = false;
        }

        /// <summary>Show briefly (auto-aim shot, enemy telegraph), following a transform.</summary>
        public void Flash(Transform follow, Vector3 direction, float length, float duration)
        {
            _follow = follow;
            _flashDir = direction;
            _flashLength = length;
            _flashDuration = _flashTimer = Mathf.Max(0.01f, duration);
        }

        void LateUpdate()
        {
            _scroll += Time.unscaledDeltaTime * scrollSpeed;
            if (_flashTimer <= 0f) return;

            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f || _follow == null)
            {
                _flashTimer = 0f;
                if (strip != null) strip.enabled = false;
                return;
            }
            // grows out from the fighter, then holds
            float grow = Mathf.Clamp01((1f - _flashTimer / _flashDuration) * 3f);
            Place(_follow.position, _flashDir, _flashLength * Mathf.Lerp(0.35f, 1f, grow), readyColor);
        }

        void Place(Vector3 origin, Vector3 direction, float length, Color color)
        {
            if (strip == null) return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;

            origin.y = groundY;
            var t = strip.transform;
            t.SetPositionAndRotation(origin, Quaternion.LookRotation(direction.normalized, Vector3.up));
            t.localScale = new Vector3(width, 1f, length);

            strip.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetVector(BaseMapStId, new Vector4(1f, length / (width * 2f), 0f, -_scroll));
            strip.SetPropertyBlock(_mpb);
            strip.enabled = true;
        }
    }
}
