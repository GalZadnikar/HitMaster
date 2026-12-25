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
        [Tooltip("The closer cameras can lose an opponent at the side: his face waits at the edge (EdgeFaces). Arrow, field and ring of it.")]
        public Sprite edgeArrow, edgeField, edgeRing;
        public bool TeamView { get; set; }

        /// <summary>
        /// One way to film a 2v2: how steep and from how far, what stands in the middle, how much the camera goes along with the player, how far
        /// it may slide sideways, and how many metres it may pull back to keep everybody in the picture. 'bars' = size of the bars over the heads.
        /// </summary>
        public class TeamShot { public string name; public float pitch, distance, centreZ, follow, pan, pull, bars, barsUp; }

        /// <summary>
        /// CLOSER is the camera of the game. The others can be picked with DEBUG > MATCH > 2v2 CAMERA: WIDE (its numbers come from the
        /// Inspector) always has the whole arena in the picture.
        /// </summary>
        public static readonly TeamShot[] TeamShots =
        {
            new TeamShot { name = "WIDE", pan = 1.6f, pull = 100f, bars = 0.84f, barsUp = 0.5f },
            new TeamShot { name = "CLOSER", pitch = 50f, distance = 27.6f, centreZ = -2.1f, follow = 0.42f, pan = 2.9f, pull = 2f, bars = 0.92f, barsUp = 0.3f },
            new TeamShot { name = "LIKE 1v1", pitch = 44f, distance = 24.75f, centreZ = -2.7f, follow = 0.5f, pan = 3.8f, pull = 1f, bars = 1f, barsUp = 0f },
        };
        // (a new key: what testers had picked while the wide one was the standard doesn't count any more)
        const string TeamShotKey = "hm.teamCamera2";
        const int Closer = 1;
        static int _teamShot = -1;

        /// <summary>Which of them is used on this phone. Without the debug panel always CLOSER.</summary>
        public static int TeamShotIndex
        {
            get
            {
                if (_teamShot < 0) _teamShot = DebugMenu.Here ? Mathf.Clamp(PlayerPrefs.GetInt(TeamShotKey, Closer), 0, TeamShots.Length - 1) : Closer;
                return _teamShot;
            }
            set
            {
                _teamShot = Mathf.Clamp(value, 0, TeamShots.Length - 1);
                PlayerPrefs.SetInt(TeamShotKey, _teamShot);
            }
        }
        public static TeamShot Shot => TeamShots[TeamShotIndex];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => _teamShot = -1;

        float _pitch, _distance, _centreZ;
        bool _filming;

        /// <summary>The numbers of the chosen 2v2 camera; when somebody picks another one it glides over.</summary>
        void Film(float dt)
        {
            var shot = Shot;
            bool own = TeamShotIndex == 0;
            float k = _filming ? 1f - Mathf.Exp(-6f * dt) : 1f;
            _filming = true;
            _pitch = Mathf.Lerp(_pitch, own ? teamPitch : shot.pitch, k);
            _distance = Mathf.Lerp(_distance, own ? teamDistance : shot.distance, k);
            _centreZ = Mathf.Lerp(_centreZ, own ? teamCentreZ : shot.centreZ, k);
        }

        /// <summary>The middle of what the camera looks at (metres from the arena everybody knows). Arena mode only.</summary>
        [System.NonSerialized] public Vector3 focus;
        /// <summary>
        /// A picture of its own instead of the match view: how far from 'focus' the camera looks (z = away from the player), how steep, and how
        /// many metres have to fit side by side. 'lift' = how far above the middle of the screen the focus stands, as a share of its height.
        /// </summary>
        public struct Look { public float z, pitch, wide, lift; }
        [System.NonSerialized] public Look? look;
        Look _look;
        float _lookBlend;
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

            if (TeamView) Film(dt);
            else _filming = false;
            if (TeamView && TeamShotIndex > 0) EdgeFaces.Want(this);
            float targetX = follow ? (follow.position.x - focus.x - _basePosition.x) * (TeamView && TeamShotIndex > 0 ? Shot.follow : followFactor) : 0f;
            if (Mathf.Abs(targetX) > 8f) targetX = 0f;  // whoever it follows is somewhere else
            var rotation = TeamView ? Quaternion.Euler(_pitch,0,0) : _baseRotation;
            var centre = _basePosition;
            if (look.HasValue)
            {
                // glides from one view of the base to the other
                var to = look.Value;
                float k = _lookBlend <= 0f ? 1f : 1f - Mathf.Exp(-7f * dt);
                _lookBlend = 1f;
                _look.z = Mathf.Lerp(_look.z, to.z, k);
                _look.pitch = Mathf.Lerp(_look.pitch, to.pitch, k);
                _look.wide = Mathf.Lerp(_look.wide, to.wide, k);
                _look.lift = Mathf.Lerp(_look.lift, to.lift, k);
                rotation = Quaternion.Euler(_look.pitch, 0f, 0f);
                float aspect = (float)Screen.width / Mathf.Max(1, Screen.height), half = Mathf.Tan((_lens ? _lens.Lens.FieldOfView : 45f) * .5f * Mathf.Deg2Rad);
                float far = _look.wide * .5f / (half * Mathf.Min(aspect, .68f));
                centre = Vector3.forward * _look.z + rotation * new Vector3(0f, -2f * half * far * _look.lift, -far);
                targetX = 0f;
                _teamZoom = _zoomVelocity = 0;
            }
            else if (TeamView)
            {
                float distance = FitTeams(rotation,ref targetX,dt);
                centre = rotation * Vector3.back * distance + Vector3.forward * _centreZ;
            }
            else _teamZoom = _zoomVelocity = 0;
            if (!look.HasValue) _lookBlend = 0f;
            _followX = Mathf.SmoothDamp(_followX, targetX, ref _followVelocity, followSmoothTime, Mathf.Infinity, dt);
            Vector3 offset = rotation * new Vector3(x,y,0f) * (maxOffset * shake) + _kick + Vector3.right * _followX;
            transform.SetPositionAndRotation(centre + focus + offset,
                rotation * Quaternion.Euler(0f, 0f, r * maxRoll * shake));
        }
    
        // Intersect the horizontal camera positions that keep each live fighter in view.
        // Pan towards the player inside that interval. Pull back only when it collapses, and only as far as this camera may:
        // the closer ones rather lose somebody on the other side than the player himself.
        float FitTeams(Quaternion rotation, ref float focus, float dt)
        {
            var shot = Shot;
            float aspect = (float)Screen.width / Mathf.Max(1,Screen.height);
            float slope = Mathf.Tan((_lens ? _lens.Lens.FieldOfView : 45f) * .5f * Mathf.Deg2Rad) * aspect;
            float distance = _distance * Mathf.Max(1f, .52f / Mathf.Max(.1f,aspect));
            float left = -shot.pan, right = shot.pan, least = float.MinValue, most = float.MaxValue;
            var forward = rotation * Vector3.forward;
            foreach (var f in Fighter.All)
            {
                if (!f.IsAlive) continue;
                var p = f.transform.position - this.focus;
                if (p.x * p.x > 900f) continue;     // in the other battle
                float depth = distance + (p.z - _centreZ) * forward.z + forward.y;
                float span = depth * slope - 1.22f;
                left = Mathf.Max(left,p.x - span);
                right = Mathf.Min(right,p.x + span);
                if (f.transform == follow) { least = p.x - span + 0.9f; most = p.x + span - 0.9f; }
            }
            float extra = Mathf.Min(shot.pull, Mathf.Max(0,left-right) * .5f / Mathf.Max(.01f,slope));
            focus = left <= right ? Mathf.Clamp(focus,left,right) : (left+right)*.5f;
            if (TeamShotIndex > 0 && least < most) focus = Mathf.Clamp(focus,least,most);
            _teamZoom = Mathf.SmoothDamp(_teamZoom,extra,ref _zoomVelocity,
                extra > _teamZoom ? .14f : .65f,Mathf.Infinity,dt);
            return distance + _teamZoom;
        }
    }
}
