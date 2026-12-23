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
        [Tooltip("Aim assist has locked the aim onto a target.")]
        public Color lockedColor = new Color(0.45f, 1f, 0.5f, 0.95f);
        [Tooltip("Colour while the ulti is being aimed.")]
        public Color ultiColor = new Color(0.82f, 0.5f, 1f, 0.95f);
        [Tooltip("How faint the rings of a bomb's hops are, compared to the landing ring.")]
        [Range(0f, 1f)] public float hopAlpha = 0.4f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        MaterialPropertyBlock _mpb;
        Transform _follow;
        Vector3 _flashDir;
        float _flashLength, _flashTimer, _flashDuration;
        float _scroll;
        MeshRenderer[] _hopRings = new MeshRenderer[0];

        // warp gates: the line goes into the gate behind the thrower and on from the one behind the opponent
        /// <summary>Whose aim this is. It decides which gate a shot goes into.</summary>
        [System.NonSerialized] public Team owner;
        MeshRenderer _beyond;
        bool _through, _lobbed;

        void OnEnable()
        {
            _mpb = new MaterialPropertyBlock();
            if (strip != null) strip.enabled = false;
            if (targetRing != null) targetRing.enabled = false;
            HideHops(0);
        }

        bool _ulti;
        float _widthScale = 1f;

        /// <summary>How the next shot is drawn: the ulti has its own colour, and the strip is as wide as the shot.</summary>
        public void SetShot(bool ulti, float widthScale = 1f)
        {
            _ulti = ulti;
            _widthScale = Mathf.Max(0.1f, widthScale);
        }

        Color ColorFor(bool ready, bool locked) => !ready ? notReadyColor : locked ? lockedColor : _ulti ? ultiColor : readyColor;

        public void Show(Vector3 origin, Vector3 direction, float length, bool ready, bool locked = false)
        {
            _flashTimer = 0f;
            if (targetRing != null) targetRing.enabled = false;
            HideHops(0);
            _lobbed = false;
            Place(origin, direction, length, ColorFor(ready, locked));
        }

        /// <summary>Aim line up to the landing point of a lobbed shot, plus a ring the size of the blast.</summary>
        /// <param name="hopDistances">How far each hop of a missed bomb carries it on (first 'hops' entries are used).</param>
        public void ShowLob(Vector3 origin, Vector3 direction, float distance, float blastRadius, bool ready, bool locked = false,
                            float[] hopDistances = null, int hops = 0, float hopRadius = 0f)
        {
            _flashTimer = 0f;
            Color color = ColorFor(ready, locked);
            _lobbed = true;
            Place(origin, direction, distance, color);
            if (targetRing == null) return;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            Vector3 centre = origin + direction * distance;
            if (_through) centre += Arena.Instance.Skip(owner);
            centre.y = groundY + 0.01f;
            PlaceRing(targetRing, centre, blastRadius, color);

            if (hopDistances == null) hops = 0;
            hops = Mathf.Clamp(hops, 0, hopDistances != null ? hopDistances.Length : 0);
            if (hops > _hopRings.Length)
            {
                var rings = new MeshRenderer[hops];
                for (int i = 0; i < hops; i++)
                {
                    if (i < _hopRings.Length) { rings[i] = _hopRings[i]; continue; }
                    rings[i] = Instantiate(targetRing, targetRing.transform.parent);
                    rings[i].name = targetRing.name + "_Hop" + (i + 1);
                }
                _hopRings = rings;
            }
            Color faint = color;
            for (int i = 0; i < hops; i++)
            {
                centre += direction * hopDistances[i];
                faint.a *= hopAlpha;
                if (_hopRings[i] != null) PlaceRing(_hopRings[i], centre, hopRadius, faint);
            }
            HideHops(hops);
        }

        void PlaceRing(MeshRenderer ring, Vector3 centre, float radius, Color color)
        {
            var t = ring.transform;
            t.SetPositionAndRotation(centre, Quaternion.Euler(90f, 0f, 0f));
            t.localScale = Vector3.one * (radius * 2f);
            ring.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetVector(BaseMapStId, new Vector4(1f, 1f, 0f, 0f));
            ring.SetPropertyBlock(_mpb);
            ring.enabled = true;
        }

        void HideHops(int from)
        {
            for (int i = from; i < _hopRings.Length; i++)
                if (_hopRings[i] != null) _hopRings[i].enabled = false;
        }

        public void Hide()
        {
            if (targetRing != null) targetRing.enabled = false;
            HideHops(0);
            if (_flashTimer > 0f) return; // a flash finishes on its own
            HideStrip();
        }

        void HideStrip()
        {
            _through = false;
            if (strip != null) strip.enabled = false;
            if (_beyond != null) _beyond.enabled = false;
        }

        /// <summary>Show briefly (auto-aim shot, enemy telegraph), following a transform.</summary>
        public void Flash(Transform follow, Vector3 direction, float length, float duration)
        {
            _follow = follow;
            if (follow != null && follow.TryGetComponent<Fighter>(out var who)) owner = who.team;
            _lobbed = false;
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
                HideStrip();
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
            direction.Normalize();

            origin.y = groundY;
            var arena = Arena.Instance;
            _through = false;
            if (arena != null && arena.Warps)
            {
                _through = arena.IntoOwnGate(owner, origin, origin + direction * length, out Vector3 gate);
                if (_through)
                {
                    float first = Vector3.Distance(origin, gate), rest = _lobbed ? length - first : arena.WayAfterGate(direction);
                    if (_beyond == null)
                    {
                        _beyond = Instantiate(strip, strip.transform.parent);
                        _beyond.name = strip.name + "_Beyond";
                        // the strip is this very object: its copy must not be a second indicator
                        if (_beyond.TryGetComponent<AimIndicator>(out var twin)) Destroy(twin);
                    }
                    if (rest > 0.05f) Lay(_beyond, gate + arena.Skip(owner), direction, rest, color, first);
                    else _beyond.enabled = false;
                    length = first;
                    if (WarpCourt.Instance != null) WarpCourt.Instance.Aim(owner, gate, color);
                }
                else length = Mathf.Min(length, arena.ToFarGate(owner, origin, direction));
            }
            if (!_through && _beyond != null) _beyond.enabled = false;
            Lay(strip, origin, direction, length, color, 0f);
        }

        /// <summary>'from' = how much of the line is already behind it, so the pattern runs on without a jump.</summary>
        void Lay(MeshRenderer line, Vector3 origin, Vector3 direction, float length, Color color, float from)
        {
            var t = line.transform;
            t.SetPositionAndRotation(origin, Quaternion.LookRotation(direction, Vector3.up));
            float w = width * (_flashTimer > 0f ? 1f : _widthScale);
            t.localScale = new Vector3(w, 1f, length);

            line.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetVector(BaseMapStId, new Vector4(1f, length / (w * 2f), 0f, from / (w * 2f) - _scroll));
            line.SetPropertyBlock(_mpb);
            line.enabled = true;
        }
    }
}
