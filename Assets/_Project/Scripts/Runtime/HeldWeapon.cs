using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Shows the champion's throwable in its hand. It is there while the fighter has at least one ammo, so an
    /// empty hand means "out of ammo" at a glance. During the wind-up it grows to its flying size (the tell the
    /// opponent can read), disappears the moment the shot leaves, and pops back when the next one is ready.
    /// The model is a copy of the projectile's own "spin" visual, so it always matches what gets thrown.
    /// A Fighter adds this to itself; nothing has to be set up in the scene.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class HeldWeapon : MonoBehaviour
    {
        public Fighter fighter;

        [Header("Size")]
        [Tooltip("Size in the hand, as a part of the size it flies at.")]
        [Range(0.3f, 1.2f)] public float heldScale = 0.72f;
        [Tooltip("Extra size while the champion's special bonus is active.")]
        public float powerScale = 1.25f;

        [Header("Timing")]
        [Tooltip("Seconds the next one takes to pop into the hand.")]
        public float popTime = 0.14f;
        [Tooltip("The hand stays empty this long after a throw, even with ammo left.")]
        public float regrabDelay = 0.2f;

        [Header("Placement")]
        [Tooltip("How far past the wrist the middle of the glove is.")]
        public float gripForward = 0.12f;
        [Tooltip("Half the thickness of a glove: round things rest this far above the grip.")]
        public float gloveHalf = 0.27f;
        public float hoverAmount = 0.045f;
        public float hoverSpin = 110f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Quaternion FlatUp = Quaternion.LookRotation(Vector3.left, Vector3.up);

        Transform _body, _handL, _handR, _holder;
        GameObject _model;
        ChampionDef _def;
        Team _team;
        ShotKind _kind;
        float _radius = 0.3f, _halfLength = 0.4f;
        float _show, _hideUntil, _windStart, _windEnd;

        void Awake()
        {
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
            if (fighter == null) return;
            fighter.ThrowAnimStarted -= OnWindup;
            fighter.VolleyFired -= OnRelease;
            fighter.Stunned -= OnInterrupted;
            fighter.Died -= OnInterrupted;
        }

        void OnDestroy()
        {
            if (_holder != null) Destroy(_holder.gameObject);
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
            bool want = fighter.IsAlive && fighter.RenderersVisible && now >= _hideUntil && (winding || fighter.Ammo >= 1f);
            _show = Mathf.MoveTowards(_show, want ? 1f : 0f, Time.deltaTime / (want ? Mathf.Max(0.01f, popTime) : 0.05f));

            bool visible = _show > 0.001f;
            if (_holder.gameObject.activeSelf != visible) _holder.gameObject.SetActive(visible);
            if (!visible) return;

            float wind01 = winding ? Mathf.InverseLerp(_windStart, _windEnd, now) : 0f;
            Place(wind01, _show, fighter.HasBonus(BonusType.Special), now);
        }

        /// <summary>Editor / tooling: build and pose the weapon without a running fighter.</summary>
        public void Preview(ChampionDef def, Team team, float wind01)
        {
            Build(def, team, null);
            if (_model == null) return;
            _holder.gameObject.SetActive(true);
            Place(wind01, 1f, false, 0f);
        }

        // ---------------------------------------------------------------- model

        void Build(ChampionDef def, Team team, Projectile fallback)
        {
            _def = def;
            _team = team;
            if (_model != null) DestroyNow(_model);
            _model = null;

            if (_holder == null)
            {
                _holder = new GameObject("HeldWeapon").transform;
                _holder.gameObject.hideFlags = gameObject.hideFlags;
                _holder.SetParent(_body != null ? _body : transform, false);
            }

            Projectile prefab = def != null ? def.GetProjectile(team, 0) : null;
            if (prefab == null) prefab = fallback;
            if (prefab == null || prefab.spinVisual == null) return;
            _kind = def != null ? def.kind : prefab.kind;

            _model = Instantiate(prefab.spinVisual.gameObject, _holder);
            _model.name = "Model";
            _model.hideFlags = gameObject.hideFlags;
            _model.transform.localPosition = Vector3.zero;
            _model.transform.localRotation = Quaternion.identity;
            _model.transform.localScale = prefab.spinVisual.localScale;

            // only the look is wanted: nothing that moves, collides or leaves particles behind
            foreach (var c in _model.GetComponentsInChildren<Component>(true))
            {
                if (c is Transform || c is MeshFilter || c is MeshRenderer) continue;
                DestroyNow(c);
            }
            foreach (var t in _model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;

            TintLikeProjectile(prefab, team);
            Measure();
        }

        void TintLikeProjectile(Projectile prefab, Team team)
        {
            if (prefab.tintRenderers == null || GameFeel.Instance == null) return;
            Color color = GameFeel.Instance.ColorOf(team);
            var block = new MaterialPropertyBlock();
            foreach (var source in prefab.tintRenderers)
            {
                if (source == null || !source.transform.IsChildOf(prefab.spinVisual)) continue;
                Transform twin = Twin(source.transform, prefab.spinVisual, _model.transform);
                var r = twin != null ? twin.GetComponent<Renderer>() : null;
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>The same child in a copy of a hierarchy.</summary>
        static Transform Twin(Transform source, Transform sourceRoot, Transform copyRoot)
        {
            var path = new List<int>();
            for (Transform t = source; t != null && t != sourceRoot; t = t.parent) path.Add(t.GetSiblingIndex());
            Transform at = copyRoot;
            for (int i = path.Count - 1; i >= 0 && at != null; i--)
                at = path[i] < at.childCount ? at.GetChild(path[i]) : null;
            return at;
        }

        /// <summary>How big the model is at scale 1, so it can rest on a fist or stick out of it.</summary>
        void Measure()
        {
            bool any = false;
            var bounds = new Bounds();
            foreach (var mf in _model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = _holder.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            if (!any) return;
            Vector3 e = bounds.extents;
            _halfLength = Mathf.Max(e.x, e.y, e.z);
            _radius = (e.x + e.y + e.z) / 3f;
        }

        // ---------------------------------------------------------------- placement

        Vector3 ArmDirection(Transform hand)
        {
            Vector3 arm = hand.parent != null ? hand.position - hand.parent.position : Vector3.zero;
            return arm.sqrMagnitude > 0.000001f ? arm.normalized : _body.forward;
        }

        Vector3 Grip(Transform hand) => hand.position + ArmDirection(hand) * gripForward;

        void Place(float wind01, float show, bool power, float time)
        {
            // pop in with a little overshoot
            float pop = show >= 1f ? 1f : 1f + 1.7f * Mathf.Pow(show - 1f, 3f) + 0.7f * Mathf.Pow(show - 1f, 2f);
            float size = Mathf.Lerp(heldScale, 1f, wind01) * (power ? powerScale : 1f);
            float scale = size * Mathf.Max(0f, pop);

            Vector3 position;
            Quaternion rotation;
            switch (_kind)
            {
                case ShotKind.Straight:
                case ShotKind.Boomerang:
                    Bladed(_handR, size, out position, out rotation);
                    break;
                case ShotKind.Frost:
                    Carried(_handL != null ? _handL : _handR, null, size, wind01, time, true, out position, out rotation);
                    break;
                case ShotKind.Lob:
                    Carried(_handR, _handL, size, wind01, time, false, out position, out rotation);
                    break;
                default:
                    Carried(_handR, _handL, size, wind01, time, true, out position, out rotation);
                    break;
            }
            _holder.SetPositionAndRotation(position, rotation);
            float parent = _holder.parent != null ? Mathf.Max(0.0001f, _holder.parent.lossyScale.x) : 1f;
            _holder.localScale = Vector3.one * (scale / parent);
        }

        /// <summary>Gripped at one end, swinging with the arm (cleaver, boomerang).</summary>
        void Bladed(Transform hand, float size, out Vector3 position, out Quaternion rotation)
        {
            Vector3 arm = ArmDirection(hand);
            // "up" for the blade lies in the plane the arm swings in; plain up keeps it steady
            // when the arm points straight out to the side
            Vector3 up = Vector3.Cross(arm, _body.right) + Vector3.up * 0.6f;
            if (up.sqrMagnitude < 0.0001f) up = Vector3.up;
            Quaternion frame = Quaternion.LookRotation(arm, up.normalized);
            // sticking out of the fist along the arm, painted side up so the camera above sees it on both islands
            rotation = frame * FlatUp;
            position = Grip(hand) + frame * new Vector3(0f, 0.04f, _halfLength * size * 0.8f);
        }

        /// <summary>Resting on a fist; with a second hand it moves between both hands during the wind-up.</summary>
        void Carried(Transform hand, Transform other, float size, float wind01, float time, bool magic,
            out Vector3 position, out Quaternion rotation)
        {
            float bob = magic ? Mathf.Sin(time * 3.2f) * hoverAmount : 0f;
            position = Grip(hand) + Vector3.up * (gloveHalf + _radius * size + (magic ? hoverAmount : 0f) + bob);
            if (other != null)
            {
                Vector3 between = (Grip(hand) + Grip(other)) * 0.5f + Vector3.up * 0.08f;
                position = Vector3.Lerp(position, between, Mathf.SmoothStep(0f, 1f, wind01 * 1.6f));
            }
            rotation = magic
                ? _body.rotation * Quaternion.Euler(0f, time * hoverSpin, 0f)
                : _body.rotation * Quaternion.Euler(0f, 0f, -10f);
        }

        static void DestroyNow(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
