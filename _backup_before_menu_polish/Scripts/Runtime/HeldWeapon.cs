using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Shows the champion's throwable in its hand. It is there while the fighter has at least one ammo, so an
    /// empty hand means "out of ammo" at a glance. During the wind-up it grows slightly (the tell the
    /// opponent can read), disappears the moment the shot leaves, and pops back when the next one is ready.
    /// Prop pivots sit in the fist. Spells use local-space particle systems above the casting palm.
    /// A Fighter adds this to itself; nothing has to be set up in the scene.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class HeldWeapon : MonoBehaviour
    {
        public Fighter fighter;

        [Header("Size")]
        [Tooltip("Size of the held prop.")]
        [Range(0.3f, 1.2f)] public float heldScale = 0.93f;
        [Tooltip("Extra size while the champion's special bonus is active.")]
        public float powerScale = 1.1f;

        [Header("Timing")]
        [Tooltip("Seconds the next one takes to pop into the hand.")]
        public float popTime = 0.14f;
        [Tooltip("The hand stays empty this long after a throw, even with ammo left.")]
        public float regrabDelay = 0.2f;

        [Header("Placement")]
        [Tooltip("How far past the wrist the middle of the glove is.")]
        public float gripForward = 0.12f;
        MatchManager _match;
        bool _showcase;

        Transform _body, _handL, _handR, _holder;
        GameObject _model;
        ChampionDef _def;
        Team _team;
        ShotKind _kind;
        float _show, _hideUntil, _windStart, _windEnd;

        void Awake()
        {
            _match = FindFirstObjectByType<MatchManager>();
            if (fighter == null) fighter = GetComponent<Fighter>();
            if (fighter != null) Bind(fighter.transform, fighter.visual != null ? fighter.visual : fighter.transform);
        }

        void OnEnable()
        {
            if (fighter == null) return;
            fighter.ThrowAnimStarted += OnWindup;
            fighter.VolleyFired += OnRelease;
            fighter.Stunned += OnInterrupted;
            fighter.Died += OnInterrupted;
        }

        void OnDisable()
        {
            if (_holder != null) _holder.gameObject.SetActive(false);
            if (fighter == null) return;
            fighter.ThrowAnimStarted -= OnWindup;
            fighter.VolleyFired -= OnRelease;
            fighter.Stunned -= OnInterrupted;
            fighter.Died -= OnInterrupted;
        }

        void OnDestroy()
        {
            if (_holder != null) DestroyNow(_holder.gameObject);
        }

        /// <summary>Where the hands are looked up (the character model) and what "forward / right" means (the body).</summary>
        public void Bind(Transform body, Transform visual)
        {
            _body = body;
            _handL = _handR = null;
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "hand_l") _handL = t;
                else if (t.name == "hand_r") _handR = t;
            }
        }

        void OnWindup(float wait)
        {
            _windStart = Time.time;
            _windEnd = Time.time + Mathf.Max(0.02f, wait);
            _hideUntil = 0f;
        }

        public Vector3 ReleasePoint(Vector3 fallback)
        {
            if (!_model || !_model.activeInHierarchy || _def != fighter.Champion) return fallback;
            return _kind == ShotKind.Boomerang ? _holder.TransformPoint(Vector3.up * .32f) : _model.transform.position;
        }

        void OnRelease(Fighter f)
        {
            // it is the projectile now
            _windEnd = 0f;
            _show = 0f;
            _hideUntil = Time.time + regrabDelay;
        }

        void OnInterrupted(Fighter f) => _windEnd = 0f;

        void LateUpdate()
        {
            if (fighter == null || _handR == null) return;
            if (fighter.Champion != _def || fighter.team != _team || (_model == null && fighter.Champion != null))
                Build(fighter.Champion, fighter.team, fighter.projectilePrefab);
            if (_model == null) return;

            float now = Time.time;
            bool winding = now < _windEnd;
            bool want = fighter.IsAlive && !fighter.IsStunned && fighter.RenderersVisible && now >= _hideUntil && (winding || fighter.Ammo >= 1f);
            _show = Mathf.MoveTowards(_show, want ? 1f : 0f, Time.deltaTime / (want ? Mathf.Max(0.01f, popTime) : 0.05f));

            bool visible = fighter.RenderersVisible && fighter.IsAlive && _show > 0.001f;
            if (_holder.gameObject.activeSelf != visible) _holder.gameObject.SetActive(visible);
            if (!visible) return;

            float wind01 = winding ? Mathf.InverseLerp(_windStart, _windEnd, now) : 0f;
            _showcase = _match != null && !_match.InMatch;
            Place(wind01, _show, fighter.HasBonus(BonusType.Special), now);
        }

        /// <summary>Editor / tooling: build and pose the weapon without a running fighter.</summary>
        public void Preview(ChampionDef def, Team team, float wind01, float time = 0f, bool showcase = true)
        {
            if (_def != def || _team != team || !_model) Build(def, team, null);
            if (_model == null) return;
            _holder.gameObject.SetActive(true);
            _showcase = showcase;
            Place(wind01, 1f, false, time);
        }

        // ---------------------------------------------------------------- model

        void Build(ChampionDef def, Team team, Projectile fallback)
        {
            _def = def;
            _team = team;
            if (_model != null)
            {
                _model.SetActive(false);
                DestroyNow(_model);
            }
            _model = null;

            if (_holder == null)
            {
                _holder = new GameObject("HeldWeapon").transform;
                _holder.gameObject.hideFlags = gameObject.hideFlags;
                _holder.SetParent(_body != null ? _body : transform, false);
            }

            if (def == null && fallback == null) return;
            _kind = def != null ? def.kind : fallback.kind;
            if (_kind == ShotKind.Straight)
            {
                var shot = def?.GetProjectile(team, 0) ?? fallback;
                if (shot == null || shot.spinVisual == null) return;
                _model = Instantiate(shot.spinVisual.gameObject, _holder, false);
                // Both Breakwater cleavers use the same local handle centre.
                _model.transform.localScale = Vector3.one;
                _model.transform.localRotation = Quaternion.identity;
                _model.transform.localPosition = new Vector3(.38f, 0, .08f);
            }
            else if (_kind == ShotKind.Lob || _kind == ShotKind.Boomerang)
            {
                _model = Part(_kind == ShotKind.Lob ? "Bombo" : "Boomer", _holder, Resources.Load<Material>("HeroDesign/Matte"));
            }
            else
            {
                var spell = Resources.Load<GameObject>("HeroDesign/Cast" + _kind);
                if (spell == null) return;
                _model = Instantiate(spell, _holder, false);
            }
            foreach (var t in _model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = gameObject.layer;
        }

        GameObject Part(string key, Transform parent, Material material)
        {
            var part = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            part.layer = gameObject.layer;
            part.hideFlags = gameObject.hideFlags;
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("HeroDesign/" + key);
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }

        Vector3 Grip(Transform hand)
        {
            Vector3 axis = (hand.position - hand.parent.position).normalized;
            return hand.position + axis * gripForward;
        }

        void Place(float wind01, float show, bool power, float time)
        {
            var up = _body.up;
            var right = _body.right;
            var forward = _body.forward;
            var hand = _kind == ShotKind.Frost && _handL != null ? _handL : _handR;
            var grip = Grip(hand);
            var size = heldScale * (1f + .15f * wind01) * (power ? powerScale : 1f);
            var rotation = _body.rotation;
            Vector3 position;
            if (_kind == ShotKind.Straight)
            {
                // +X runs down the blade and +Y is the painted face. Present the face to
                // the front in the roster, and towards the overhead camera on either team.
                var arm = (hand.position - hand.parent.position).normalized;
                var axis = _showcase ? right * .46f + up : right + forward * .69f;
                axis = Vector3.Slerp(axis.normalized, (arm + right * .45f + up * .45f).normalized, .17f + .55f * wind01);
                var normal = _showcase ? forward : up;
                var edge = Vector3.Cross(axis, normal);
                rotation = Quaternion.LookRotation(edge.sqrMagnitude > .001f ? edge : Vector3.Cross(right, normal), normal);
                size *= _showcase ? .91f : 1.08f;
                position = grip;
            }
            else if (_kind == ShotKind.Boomerang)
            {
                var axis = (right * .75f + up * .84f + (hand.position - hand.parent.position)).normalized;
                if (!_showcase) axis = (right + forward * .7f + (hand.position - hand.parent.position)).normalized;
                var face = _showcase ? forward : up;
                rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(face, axis), axis)
                    * Quaternion.Euler(0, 180, 0);
                position = grip - axis * .045f;
            }
            else if (_kind == ShotKind.Lob)
            {
                // The hands are a metre apart overhead. Keep contact with the throwing
                // glove instead of sending the bomb through the head or floating it in the gap.
                var carry = right * .035f + up * .28f + forward * .055f;
                var lob = -right * .14f + up * .22f + forward * .15f;
                position = grip + Vector3.Slerp(carry, lob, Mathf.SmoothStep(0, 1, wind01 * 1.65f)) * size;
                rotation *= Quaternion.Euler(0, 0, -14);
            }
            else
            {
                // Keep the particle core directly over the palm, including during a cast.
                position = grip + up * (.31f + .024f * Mathf.Sin(time * 4)) * size;
                size *= 1f + .24f * wind01;
            }
            _holder.SetPositionAndRotation(position, rotation);
            _holder.localScale = Vector3.one * (size * (1f - Mathf.Pow(1f - show, 3f)) /
                Mathf.Max(.0001f, _holder.parent.lossyScale.x));
        }

        static void DestroyNow(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
