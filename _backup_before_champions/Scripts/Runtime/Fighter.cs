using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// One duelist. Knows how to move inside its island, throw a skillshot, react to a hit,
    /// be stunned by a trap and carry timed bonuses from boxes.
    /// It is driven from outside (PlayerController or EnemyAI) through MoveInput / AimOverride / TryThrow.
    /// </summary>
    public class Fighter : MonoBehaviour
    {
        public static readonly List<Fighter> All = new List<Fighter>();

        [Header("Setup")]
        public Team team;
        public Fighter opponent;
        public Animator animator;
        [Tooltip("The character model. Flash and squash are applied here.")]
        public Transform visual;
        public Projectile projectilePrefab;
        public Material flashMaterial;
        [Tooltip("Shown over the head while stunned.")]
        public GameObject stunEffect;

        [Header("Movement")]
        public float moveSpeed = 4.6f;
        public float acceleration = 45f;
        public float turnSpeed = 900f;
        public float hitRadius = 0.6f;
        [Tooltip("How close the body can get to a bonus box.")]
        public float bodyRadius = 0.45f;

        [Header("Throw")]
        public float damage = 25f;
        public float projectileSpeed = 15.5f;
        public float range = 14.5f;
        public float cooldown = 0.9f;
        [Tooltip("Delay between pressing fire and the projectile leaving the hand. This is the 'tell' the opponent can read.")]
        public float windup = 0.12f;
        public float throwHeight = 1f;
        [Range(0f, 1f)] public float windupMoveMultiplier = 0.55f;

        [Header("Health / hit reaction")]
        public float maxHealth = 100f;
        public float knockback = 6f;
        public float knockbackDamping = 9f;
        public float hitSlowTime = 0.25f;
        [Range(0f, 1f)] public float hitSlowMultiplier = 0.35f;
        public float flashTime = 0.09f;
        public float squashAmount = 0.28f;

        [Header("Bonuses (from boxes) - all timed")]
        public float doubleThrowDuration = 8f;
        [Tooltip("Gap between the first projectile and the one that follows it.")]
        public float doubleThrowDelay = 0.16f;
        public float rapidFireDuration = 6f;
        [Range(0.1f, 1f)] public float rapidFireCooldownMultiplier = 0.35f;
        public float healDuration = 4f;
        [Tooltip("Total health restored over the heal duration.")]
        public float healAmount = 40f;
        public float speedDuration = 8f;
        public float speedMultiplier = 1.5f;
        public float tripleShotDuration = 8f;
        [Tooltip("Angle of the two extra projectiles, left and right of the aim direction.")]
        public float tripleShotAngle = 18f;

        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        public bool IsWindingUp { get; private set; }
        public bool IsStunned => _stunTimer > 0f;
        public Vector3 Velocity { get; private set; }
        public float Cooldown01 => _cooldownTotal <= 0f ? 0f : Mathf.Clamp01(_cooldownTimer / _cooldownTotal);
        public bool CanThrow => IsAlive && !controlLocked && !IsWindingUp && !IsStunned && _cooldownTimer <= 0f;

        /// <summary>Desired movement on the ground, x = world X, y = world Z, length 0..1.</summary>
        [NonSerialized] public Vector2 MoveInput;
        /// <summary>While set, the fighter faces this direction (manual aiming).</summary>
        [NonSerialized] public Vector3? AimOverride;
        [NonSerialized] public bool controlLocked;
        /// <summary>The other phone's fighter in a multiplayer match: position comes from the network, not from input.</summary>
        [NonSerialized] public bool isRemote;

        [Header("Multiplayer (remote fighter only)")]
        [Tooltip("How quickly the remote fighter slides to the latest position received from the other phone.")]
        public float remoteSmoothing = 18f;

        public event Action<Fighter, float> Damaged;
        public event Action<Fighter> Died;
        /// <summary>A throw wind-up started (direction).</summary>
        public event Action<Vector3> ThrowStarted;
        /// <summary>A projectile left the hand. Bool = first projectile of a volley.</summary>
        public event Action<Projectile, bool> ProjectileFired;

        static readonly int MoveXId = Animator.StringToHash("MoveX");
        static readonly int MoveZId = Animator.StringToHash("MoveZ");
        static readonly int ThrowSpeedId = Animator.StringToHash("ThrowSpeed");

        Vector3 _moveVelocity;
        Vector3 _knockVelocity;
        float _cooldownTimer, _cooldownTotal = 1f;
        float _slowTimer;
        float _stunTimer;
        float _throwFaceTimer;
        Vector3 _throwDir;
        int _throwId;
        Vector3 _visualBaseScale = Vector3.one;
        Renderer[] _renderers;
        Material[][] _originalMaterials;
        Material[][] _flashMaterials;
        Coroutine _throwRoutine, _flashRoutine, _punchRoutine;
        int _projectileCounter;
        Vector3 _netPos, _netVel;
        float _netYaw, _netTime;
        bool _hasNetState;
        readonly float[] _bonusLeft = new float[Bonus.Count];
        readonly float[] _bonusTotal = new float[Bonus.Count];

        void Awake()
        {
            Health = maxHealth;
            if (stunEffect != null) stunEffect.SetActive(false);
            if (visual != null)
            {
                _visualBaseScale = visual.localScale;
                _renderers = visual.GetComponentsInChildren<Renderer>(false);
                _originalMaterials = new Material[_renderers.Length][];
                _flashMaterials = new Material[_renderers.Length][];
                for (int i = 0; i < _renderers.Length; i++)
                {
                    _originalMaterials[i] = _renderers[i].sharedMaterials;
                    var flash = new Material[_originalMaterials[i].Length];
                    for (int m = 0; m < flash.Length; m++) flash[m] = flashMaterial;
                    _flashMaterials[i] = flash;
                }
            }
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_cooldownTimer > 0f) _cooldownTimer -= dt;
            if (_slowTimer > 0f) _slowTimer -= dt;
            if (_throwFaceTimer > 0f) _throwFaceTimer -= dt;
            TickBonuses(dt);
            if (_stunTimer > 0f)
            {
                _stunTimer -= dt;
                if (_stunTimer <= 0f) EndStun();
            }

            if (isRemote)
            {
                UpdateRemote(dt);
                return;
            }

            // --- movement
            Vector3 desired = Vector3.zero;
            if (IsAlive && !controlLocked && !IsStunned)
            {
                var input = Vector2.ClampMagnitude(MoveInput, 1f);
                float speed = moveSpeed;
                if (HasBonus(BonusType.Speed)) speed *= speedMultiplier;
                if (_slowTimer > 0f) speed *= hitSlowMultiplier;
                else if (IsWindingUp) speed *= windupMoveMultiplier;
                desired = new Vector3(input.x, 0f, input.y) * speed;
            }
            _moveVelocity = Vector3.MoveTowards(_moveVelocity, desired, acceleration * dt);
            _knockVelocity = Vector3.Lerp(_knockVelocity, Vector3.zero, 1f - Mathf.Exp(-knockbackDamping * dt));

            Vector3 before = transform.position;
            Vector3 after = before + (_moveVelocity + _knockVelocity) * dt;
            after.y = 0f;
            after = PushOutOfBoxes(after);
            if (Arena.Instance != null) after = Arena.Instance.Clamp(team, after);
            transform.position = after;
            Velocity = (after - before) / dt;

            // --- facing: throw direction > manual aim > opponent
            Vector3 face;
            if (_throwFaceTimer > 0f) face = _throwDir;
            else if (AimOverride.HasValue) face = AimOverride.Value;
            else if (opponent != null) face = opponent.transform.position - transform.position;
            else face = Arena.Forward(team);
            face.y = 0f;
            if (IsAlive && !IsStunned && face.sqrMagnitude > 0.0001f)
            {
                var target = Quaternion.LookRotation(face.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * dt);
            }

            // --- animation (strafe blend tree in local space)
            if (animator != null)
            {
                Vector3 local = transform.InverseTransformDirection(_moveVelocity) / Mathf.Max(0.01f, moveSpeed);
                animator.SetFloat(MoveXId, Mathf.Clamp(local.x, -1f, 1f), 0.08f, dt);
                animator.SetFloat(MoveZId, Mathf.Clamp(local.z, -1f, 1f), 0.08f, dt);
            }
        }

        void UpdateRemote(float dt)
        {
            Vector3 before = transform.position;
            if (_hasNetState)
            {
                // follow the latest snapshot, nudged forward by its velocity to hide network gaps
                float age = Mathf.Min(Time.unscaledTime - _netTime, 0.15f);
                Vector3 target = _netPos + _netVel * age;
                target.y = 0f;
                if (Arena.Instance != null) target = Arena.Instance.Clamp(team, target);
                float k = 1f - Mathf.Exp(-remoteSmoothing * dt);
                transform.position = (target - before).sqrMagnitude > 9f ? target : Vector3.Lerp(before, target, k);
                if (IsAlive && !controlLocked)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _netYaw, 0f), k);
            }
            Velocity = (transform.position - before) / dt;
            _moveVelocity = Velocity;

            if (animator != null)
            {
                Vector3 local = transform.InverseTransformDirection(Velocity) / Mathf.Max(0.01f, moveSpeed);
                animator.SetFloat(MoveXId, Mathf.Clamp(local.x, -1f, 1f), 0.1f, dt);
                animator.SetFloat(MoveZId, Mathf.Clamp(local.z, -1f, 1f), 0.1f, dt);
            }
        }

        /// <summary>Latest position / facing / velocity of the remote fighter, already in this phone's world.</summary>
        public void SetRemoteState(Vector3 position, float yaw, Vector3 velocity)
        {
            _netPos = position;
            _netYaw = yaw;
            _netVel = velocity;
            _netTime = Time.unscaledTime;
            if (_hasNetState) return;
            _hasNetState = true;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        Vector3 PushOutOfBoxes(Vector3 p)
        {
            for (int i = 0; i < BonusBox.All.Count; i++)
            {
                var box = BonusBox.All[i];
                Vector3 o = p - box.transform.position;
                o.y = 0f;
                float min = box.radius + bodyRadius;
                if (o.sqrMagnitude < min * min && o.sqrMagnitude > 0.0001f)
                    p = box.transform.position + o.normalized * min;
            }
            p.y = 0f;
            return p;
        }

        // ---------------------------------------------------------------- throwing

        public bool TryThrow(Vector3 direction)
        {
            if (!CanThrow) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Arena.Forward(team);
            _throwRoutine = StartCoroutine(ThrowRoutine(direction.normalized));
            return true;
        }

        IEnumerator ThrowRoutine(Vector3 dir)
        {
            int id = ++_throwId;
            IsWindingUp = true;
            _throwDir = dir;
            ThrowStarted?.Invoke(dir);
            _throwFaceTimer = windup + 0.2f;
            if (animator != null)
            {
                animator.SetFloat(ThrowSpeedId, Mathf.Clamp(0.25f / Mathf.Max(0.05f, windup), 0.8f, 2.5f));
                animator.CrossFadeInFixedTime("Throw", 0.04f, 1, 0f);
            }

            yield return new WaitForSeconds(windup);

            IsWindingUp = false;
            if (IsAlive && projectilePrefab != null)
            {
                FireVolley(dir);
                _cooldownTotal = cooldown * (HasBonus(BonusType.RapidFire) ? rapidFireCooldownMultiplier : 1f);
                _cooldownTimer = _cooldownTotal;

                if (HasBonus(BonusType.DoubleThrow))
                {
                    yield return new WaitForSeconds(doubleThrowDelay);
                    if (IsAlive && !IsStunned) FireVolley(dir);
                }
            }
            if (_throwId == id) _throwRoutine = null;
        }

        /// <summary>One throw: a single projectile, or a three-way spread with the triple shot bonus.</summary>
        void FireVolley(Vector3 dir)
        {
            Vector3 origin = SpawnProjectile(dir, true);
            if (HasBonus(BonusType.TripleShot))
            {
                SpawnProjectile(Quaternion.Euler(0f, -tripleShotAngle, 0f) * dir, false);
                SpawnProjectile(Quaternion.Euler(0f, tripleShotAngle, 0f) * dir, false);
            }
            Punch(-0.1f, 0.2f);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayThrow(this, origin, dir);
        }

        Vector3 SpawnProjectile(Vector3 dir, bool volleyStart)
        {
            Vector3 origin = transform.position + dir * 0.6f + Vector3.up * throwHeight;
            var projectile = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(dir),
                GameFeel.Instance != null ? GameFeel.Instance.dynamicRoot : null);
            projectile.Launch(this, dir, projectileSpeed, range, damage);
            projectile.NetId = ++_projectileCounter;
            ProjectileFired?.Invoke(projectile, volleyStart);
            return origin;
        }

        // ---------------------------------------------------------------- remote fighter (multiplayer)

        /// <summary>The other player started a throw: play the wind-up.</summary>
        public void PlayRemoteThrowStart(Vector3 dir)
        {
            if (!IsAlive || animator == null) return;
            animator.SetFloat(ThrowSpeedId, Mathf.Clamp(0.25f / Mathf.Max(0.05f, windup), 0.8f, 2.5f));
            animator.CrossFadeInFixedTime("Throw", 0.04f, 1, 0f);
        }

        /// <summary>A copy of a projectile the other player threw. 'advance' moves it forward to make up for network delay.</summary>
        public Projectile SpawnRemoteProjectile(int id, Vector3 origin, Vector3 dir, float speed, float projectileRange,
            float projectileDamage, float advance, bool volleyStart)
        {
            if (projectilePrefab == null) return null;
            dir.y = 0f;
            var projectile = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(dir),
                GameFeel.Instance != null ? GameFeel.Instance.dynamicRoot : null);
            projectile.Launch(this, dir, speed, projectileRange, projectileDamage);
            projectile.NetId = id;
            projectile.Advance(advance);
            if (volleyStart)
            {
                Punch(-0.1f, 0.2f);
                if (GameFeel.Instance != null) GameFeel.Instance.PlayThrow(this, origin, dir);
            }
            return projectile;
        }

        /// <summary>The other phone says its fighter was hit. Health comes from that phone.</summary>
        public void ApplyNetworkHit(float amount, Vector3 direction, float healthAfter)
        {
            if (!IsAlive) return;
            Health = Mathf.Clamp(healthAfter, 0f, maxHealth);
            Flash();
            Punch(squashAmount, 0.35f);
            Damaged?.Invoke(this, amount);
            if (Health <= 0f) Die();
            else if (animator != null && !IsStunned) animator.CrossFadeInFixedTime("GetHit", 0.04f, 0, 0f);
        }

        /// <summary>Health reported by the other phone (healing etc.). Never kills: deaths come as hits.</summary>
        public void SetNetworkHealth(float value)
        {
            if (IsAlive && value > 0f) Health = Mathf.Min(maxHealth, value);
        }

        /// <summary>Ends this fighter's round (used when the host says it lost).</summary>
        public void Kill()
        {
            if (!IsAlive) return;
            Health = 0f;
            Die();
        }

        void CancelThrow()
        {
            if (_throwRoutine != null) StopCoroutine(_throwRoutine);
            _throwRoutine = null;
            IsWindingUp = false;
        }

        // ---------------------------------------------------------------- damage / stun

        public void TakeHit(float amount, Vector3 direction, Fighter attacker)
        {
            if (!IsAlive) return;
            Health = Mathf.Max(0f, Health - amount);

            direction.y = 0f;
            _knockVelocity = direction.normalized * knockback;
            _slowTimer = hitSlowTime;
            Flash();
            Punch(squashAmount, 0.35f);
            Damaged?.Invoke(this, amount);

            if (Health <= 0f) Die();
            else if (animator != null && !IsStunned) animator.CrossFadeInFixedTime("GetHit", 0.04f, 0, 0f);
        }

        /// <summary>Freezes the fighter in place: no moving, no throwing (traps).</summary>
        public void Stun(float seconds)
        {
            if (!IsAlive || controlLocked) return;
            _stunTimer = Mathf.Max(_stunTimer, seconds);
            CancelThrow();
            _moveVelocity = Vector3.zero;
            if (stunEffect != null) stunEffect.SetActive(true);
            if (animator != null)
            {
                animator.CrossFadeInFixedTime("Dizzy", 0.08f, 0, 0f);
                animator.CrossFadeInFixedTime("Empty", 0.05f, 1, 0f);
            }
            Punch(0.22f, 0.3f);
        }

        void EndStun()
        {
            _stunTimer = 0f;
            if (stunEffect != null) stunEffect.SetActive(false);
            if (IsAlive && animator != null) animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
        }

        void Die()
        {
            CancelThrow();
            _stunTimer = 0f;
            if (stunEffect != null) stunEffect.SetActive(false);
            if (animator != null)
            {
                animator.CrossFadeInFixedTime("Die", 0.05f, 0, 0f);
                animator.CrossFadeInFixedTime("Empty", 0.05f, 1, 0f);
            }
            Died?.Invoke(this);
        }

        public void Celebrate()
        {
            controlLocked = true;
            CancelThrow();
            if (_stunTimer > 0f) EndStun();
            if (animator != null)
            {
                animator.CrossFadeInFixedTime("Victory", 0.15f, 0, 0f);
                animator.CrossFadeInFixedTime("Empty", 0.1f, 1, 0f);
            }
        }

        public void ResetForRound(Vector3 position)
        {
            StopAllCoroutines();
            _throwRoutine = _flashRoutine = _punchRoutine = null;
            SetFlash(false);
            if (visual != null) visual.localScale = _visualBaseScale;
            if (stunEffect != null) stunEffect.SetActive(false);

            Health = maxHealth;
            IsWindingUp = false;
            controlLocked = false;
            MoveInput = Vector2.zero;
            AimOverride = null;
            _moveVelocity = _knockVelocity = Vector3.zero;
            Velocity = Vector3.zero;
            _cooldownTimer = _slowTimer = _throwFaceTimer = _stunTimer = 0f;
            _hasNetState = false;
            for (int i = 0; i < Bonus.Count; i++) _bonusLeft[i] = 0f;

            position.y = 0f;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(Arena.Forward(team)));
            if (animator != null)
            {
                animator.Play("Locomotion", 0, 0f);
                animator.Play("Empty", 1, 0f);
                animator.SetFloat(MoveXId, 0f);
                animator.SetFloat(MoveZId, 0f);
            }
        }

        // ---------------------------------------------------------------- bonuses

        public bool HasBonus(BonusType type) => _bonusLeft[(int)type] > 0f;

        /// <summary>1 = just picked up, 0 = expired.</summary>
        public float BonusRemaining01(BonusType type)
        {
            int i = (int)type;
            return _bonusTotal[i] <= 0f ? 0f : Mathf.Clamp01(_bonusLeft[i] / _bonusTotal[i]);
        }

        public float BonusDuration(BonusType type)
        {
            switch (type)
            {
                case BonusType.DoubleThrow: return doubleThrowDuration;
                case BonusType.RapidFire: return rapidFireDuration;
                case BonusType.Heal: return healDuration;
                case BonusType.TripleShot: return tripleShotDuration;
                default: return speedDuration;
            }
        }

        /// <summary>Starts (or restarts) a timed bonus.</summary>
        public void ApplyBonus(BonusType type)
        {
            if (!IsAlive) return;
            int i = (int)type;
            _bonusLeft[i] = _bonusTotal[i] = BonusDuration(type);
            if (type == BonusType.RapidFire)
            {
                // the cooldown already running gets shortened too, so the bonus is felt at once
                float shortCooldown = cooldown * rapidFireCooldownMultiplier;
                if (_cooldownTimer > shortCooldown) _cooldownTimer = _cooldownTotal = shortCooldown;
            }
        }

        void TickBonuses(float dt)
        {
            for (int i = 0; i < Bonus.Count; i++)
                if (_bonusLeft[i] > 0f) _bonusLeft[i] -= dt;

            if (IsAlive && HasBonus(BonusType.Heal) && Health < maxHealth)
                Health = Mathf.Min(maxHealth, Health + healAmount / Mathf.Max(0.1f, healDuration) * dt);
        }

        // ---------------------------------------------------------------- feedback on the body

        void Flash()
        {
            if (flashMaterial == null || _renderers == null) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        IEnumerator FlashRoutine()
        {
            SetFlash(true);
            yield return new WaitForSecondsRealtime(flashTime);
            SetFlash(false);
            _flashRoutine = null;
        }

        void SetFlash(bool on)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].sharedMaterials = on && flashMaterial != null ? _flashMaterials[i] : _originalMaterials[i];
            }
        }

        /// <summary>Squash and stretch. Positive = squashed flat first (impact), negative = stretched tall first (throw).</summary>
        public void Punch(float amount, float duration)
        {
            if (visual == null) return;
            if (_punchRoutine != null) StopCoroutine(_punchRoutine);
            _punchRoutine = StartCoroutine(PunchRoutine(amount, duration));
        }

        IEnumerator PunchRoutine(float amount, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float n = Mathf.Clamp01(t / duration);
                float s = Mathf.Sin(n * Mathf.PI * 3f) * (1f - n) * amount;
                visual.localScale = Vector3.Scale(_visualBaseScale, new Vector3(1f + s, 1f - s, 1f + s));
                yield return null;
            }
            visual.localScale = _visualBaseScale;
            _punchRoutine = null;
        }
    }
}
