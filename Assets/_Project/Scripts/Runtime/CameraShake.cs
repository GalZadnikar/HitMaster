using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Trauma-based shake, a directional kick and a gentle sideways follow. Sits on the Cinemachine camera (which has no
    /// tracking target, so its own transform is the camera pose) and runs on unscaled time so it
    /// keeps moving during the hit-stop freeze.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class CameraShake : MonoBehaviour
    {
        public float maxOffset = 0.3f;
        public float maxRoll = 1.6f;
        public float frequency = 26f;
        [Tooltip("Trauma lost per second.")]
        public float decay = 2.4f;
        public float kickReturn = 14f;

        [Header("Side follow")]
        [Tooltip("The camera slides sideways with this target (the player).")]
        public Transform follow;
        [Tooltip("Fraction of the target's sideways position the camera moves by. 0 = fixed camera.")]
        [Range(0f, 1f)] public float followFactor = 0.25f;
        public float followSmoothTime = 0.18f;

        [Header("2v2 framing")]
        public float teamPitch = 56f;
        public float teamDistance = 30.8f;
        public float teamCentreZ = -1.65f;
        public bool TeamView { get; set; }
        float _teamZoom, _zoomVelocity;
        Unity.Cinemachine.CinemachineCamera _lens;
        float _trauma;
        Vector3 _kick;
        Vector3 _basePosition;
        Quaternion _baseRotation;
        float _seed;
        float _followX, _followVelocity;

        void OnEnable()
        {
            _lens = GetComponent<Unity.Cinemachine.CinemachineCamera>();
            _basePosition = transform.position;
            _baseRotation = transform.rotation;
            _seed = Random.value * 100f;
        }

        void OnDisable()
        {
            transform.SetPositionAndRotation(_basePosition, _baseRotation);
        }

        public void AddTrauma(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

        /// <summary>Push the camera along a world direction; it springs back.</summary>
        public void Kick(Vector3 worldDirection, float amount)
        {
            if (worldDirection.sqrMagnitude < 0.0001f) return;
            _kick += worldDirection.normalized * amount;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _trauma = Mathf.Max(0f, _trauma - decay * dt);
            _kick = Vector3.Lerp(_kick, Vector3.zero, 1f - Mathf.Exp(-kickReturn * dt));

            float shake = _trauma * _trauma;
            float t = Time.unscaledTime * frequency;
            float x = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(_seed + 17f, t) - 0.5f) * 2f;
            float r = (Mathf.PerlinNoise(_seed + 43f, t) - 0.5f) * 2f;

            float targetX = follow ? (follow.position.x - _basePosition.x) * followFactor : 0f;
            var rotation = TeamView ? Quaternion.Euler(teamPitch,0,0) : _baseRotation;
            var centre = _basePosition;
            if (TeamView)
            {
                float distance = FitTeams(rotation,ref targetX,dt);
                centre = rotation * Vector3.back * distance + Vector3.forward * teamCentreZ;
            }
            else _teamZoom = _zoomVelocity = 0;
            _followX = Mathf.SmoothDamp(_followX, targetX, ref _followVelocity, followSmoothTime, Mathf.Infinity, dt);
            Vector3 offset = rotation * new Vector3(x,y,0f) * (maxOffset * shake) + _kick + Vector3.right * _followX;
            transform.SetPositionAndRotation(centre + offset,
                rotation * Quaternion.Euler(0f, 0f, r * maxRoll * shake));
        }
    
        // Intersect the horizontal camera positions that keep each live fighter in view.
        // Pan towards the player inside that interval. Pull back only when it collapses.
        float FitTeams(Quaternion rotation, ref float focus, float dt)
        {
            float aspect = (float)Screen.width / Mathf.Max(1,Screen.height);
            float slope = Mathf.Tan((_lens ? _lens.Lens.FieldOfView : 45f) * .5f * Mathf.Deg2Rad) * aspect;
            float distance = teamDistance * Mathf.Max(1f, .52f / Mathf.Max(.1f,aspect));
            float left = -1.6f, right = 1.6f;
            var forward = rotation * Vector3.forward;
            foreach (var f in Fighter.All)
            {
                if (!f.IsAlive) continue;
                var p = f.transform.position;
                float depth = distance + (p.z - teamCentreZ) * forward.z + forward.y;
                float span = depth * slope - 1.22f;
                left = Mathf.Max(left,p.x - span);
                right = Mathf.Min(right,p.x + span);
            }
            float extra = Mathf.Max(0,left-right) * .5f / Mathf.Max(.01f,slope);
            focus = left <= right ? Mathf.Clamp(focus,left,right) : (left+right)*.5f;
            _teamZoom = Mathf.SmoothDamp(_teamZoom,extra,ref _zoomVelocity,
                extra > _teamZoom ? .14f : .65f,Mathf.Infinity,dt);
            return distance + _teamZoom;
        }
    }
}
