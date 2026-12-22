using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Everything needed to create one projectile (also what is sent to the other phone).</summary>
    public struct ShotSpec
    {
        /// <summary>0 = the champion's main shot, 1 = a splitter shard.</summary>
        public byte slot;
        public Vector3 origin;
        public Vector3 direction;
        /// <summary>Lobbed shots: where it lands.</summary>
        public Vector3 target;
        public float speed;
        public float range;
        public float damage;
        /// <summary>Thrown with the champion's special bonus active.</summary>
        public bool power;
        /// <summary>Thrown as the ulti (always a power shot; the thrower's ulti charge is used up).</summary>
        public bool ulti;
        /// <summary>First projectile of a throw (plays the throw feedback once).</summary>
        public bool volleyStart;
        public bool iceTrail;
        public int localVolley;
    }

    /// <summary>
    /// One duelist. Moves inside its island, throws its champion's shot (with ammo), reacts to hits,
    /// can be stunned by a trap, carries timed bonuses, and comes back blinking after a K.O.
    /// It is driven from outside (PlayerController, EnemyAI or the network) through MoveInput / AimOverride / TryThrow.
    /// </summary>
    public class Fighter : MonoBehaviour
    {
        public static readonly List<Fighter> All = new List<Fighter>();

        [Header("Setup")]
        public Team team;
        public Fighter opponent;
        public Animator animator;
        [Tooltip("The character model. Flash, squash and the champion look are applied here.")]
        public Transform visual;
        [Tooltip("Used when there is no champion roster in the scene.")]
        public Projectile projectilePrefab;
        public Material flashMaterial;
        [Tooltip("Shown over the head while stunned.")]
        public GameObject stunEffect;

        [Header("Champion look (team materials for parts that get switched on)")]
        public Material bodyMaterial;
        public Material detailMaterial;
        public Material earAndHornMaterial;

        [Header("Movement")]
        public float moveSpeed = 4.6f;
        public float acceleration = 45f;
        public float turnSpeed = 900f;
        public float hitRadius = 0.6f;
        [Tooltip("How close the body can get to a bonus box.")]
        public float bodyRadius = 0.45f;

        [Header("Throw (set by the champion)")]
        public float damage = 25f;
        public float projectileSpeed = 15.5f;
        public float range = 14.5f;
        [Tooltip("Delay between pressing fire and the projectile leaving the hand. This is the 'tell' the opponent can read.")]
        public float windup = 0.12f;
        [Tooltip("Added to the wind-up (the bot gets a little extra so its throws can be read).")]
        public float extraWindup;
        public float throwHeight = 1f;
        [Range(0f, 1f)] public float windupMoveMultiplier = 0.55f;

        [Header("Ammo (set by the champion)")]
        public int maxAmmo = 3;
        [Tooltip("Seconds to refill one ammo.")]
        public float reloadTime = 1.2f;
        [Tooltip("Shortest time between two throws.")]
        public float fireInterval = 0.3f;

        [Header("Ulti (fills up as this fighter's hits land)")]
        [Tooltip("Damage this fighter has to deal to fill the ulti.")]
        public float ultiChargeDamage = 75f;
        [Tooltip("The ulti is the champion's power shot with this much more damage. It costs no ammo.")]
        public float ultiDamageMultiplier = 1.5f;

        [Header("Health / hit reaction")]
        public float maxHealth = 100f;
        public float knockback = 6f;
        public float knockbackDamping = 9f;
        public float hitSlowTime = 0.25f;
        [Range(0f, 1f)] public float hitSlowMultiplier = 0.35f;
        public float flashTime = 0.09f;
        public float squashAmount = 0.28f;
        [Tooltip("Blinks per second while invulnerable after a respawn.")]
        public float blinkRate = 9f;

        [Header("Bonuses (from boxes) - all timed")]
        public float doubleThrowDuration = 8f;
        [Tooltip("Gap between the first throw and the one that follows it.")]
        public float doubleThrowDelay = 0.16f;
        public float rapidFireDuration = 6f;
        [Tooltip("Reload time is multiplied by this while rapid fire is active.")]
        [Range(0.1f, 1f)] public float rapidFireCooldownMultiplier = 0.35f;
        [Tooltip("Heal box: health back at once for every point of damage your hits do to your own box (a whole box has 50), and when it breaks.")]
        public float healPerBoxDamage = 0.4f, healOnBreak = 25f;
        public float speedDuration = 8f;
        public float speedMultiplier = 1.5f;
        public float tripleShotDuration = 8f;
        [Tooltip("Angle of the two extra projectiles, left and right of the aim direction.")]
        public float tripleShotAngle = 18f;
        public float specialDuration = 8f;
        public float damageBonusDuration = 8f;
        [Tooltip("Damage multiplier while the damage bonus is active.")]
        public float damageBonusMultiplier = 1.5f;

        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        public bool IsWindingUp { get; private set; }
        public bool IsStunned => _stunTimer > 0f;
        /// <summary>The last stun came from a trap (not from a box falling on the head).</summary>
        public bool StunnedByTrap { get; private set; }
        /// <summary>Coming back after a K.O.: the shadow is on the ground, the hero still in the air.</summary>
        public bool IsDropping => _dropTimer > 0f;
        const float DropShadowTime = 0.4f, DropFallTime = 0.32f;
        /// <summary>Just respawned: blinking, can't be hit, stunned or burned.</summary>
        public bool IsInvulnerable => _invulnTimer > 0f;
        /// <summary>False during the 'off' part of the respawn blink.</summary>
        public bool RenderersVisible => _renderersVisible;
        public Vector3 Velocity { get; private set; }
        public bool IceReady => Kind == ShotKind.Frost && Ammo >= maxAmmo;
        /// <summary>0..maxAmmo, with the fraction showing how far the next one has reloaded.</summary>
        public float Ammo { get; private set; }
        /// <summary>Reload progress of the next shot when empty: 1 = just emptied, 0 = can throw.</summary>
        public float Cooldown01 => Ammo >= 1f ? 0f : 1f - Mathf.Clamp01(Ammo);
        /// <summary>Before the fight starts everyone may move but nobody may attack (see MatchIntro, version C).</summary>
        public static bool HoldFire;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => HoldFire = false;

        public bool CanThrow => !HoldFire && !IsDropping && IsAlive && !controlLocked && !IsWindingUp && !IsStunned && _fireTimer <= 0f && Ammo >= 1f;
        /// <summary>0..1; at 1 the ulti can be thrown. Kept through a K.O., emptied when a match starts.</summary>
        public float UltiCharge { get; private set; }
        public bool UltiReady => ultiUnlocked && UltiCharge >= 1f;
        public bool CanUlti => !HoldFire && !IsDropping && IsAlive && !controlLocked && !IsWindingUp && !IsStunned && UltiReady;
        /// <summary>Hero level for this match (set by the MatchManager before the champion is applied): scales health and damage.</summary>
        [NonSerialized] public int powerLevel = 1;
        /// <summary>False while the hero's level is too low for the ulti: nothing charges and the button is hidden.</summary>
        [NonSerialized] public bool ultiUnlocked = true;
        float _baseMaxHealth;
        public ChampionDef Champion { get; private set; }
        public int ChampionIndex { get; private set; }
        public ShotKind Kind => Champion != null ? Champion.kind : ShotKind.Straight;
        /// <summary>Splitter bolts of this fighter that are still flying and can be split.</summary>
        public IReadOnlyList<Projectile> ActiveBolts => _bolts;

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

        /// <summary>Fighter, amount, direct hit (false = burn tick).</summary>
        public event Action<Fighter, float, bool> Damaged;
        public event Action<Fighter> Died;
        public event Action<Fighter> Stunned;
        /// <summary>A throw wind-up started (direction).</summary>
        public event Action<Vector3> ThrowStarted;
        /// <summary>A throw animation started (seconds until the shot leaves the hand). Also raised for the other phone's fighter.</summary>
        public event Action<float> ThrowAnimStarted;
        /// <summary>A throw left the hand (counted once per volley).</summary>
        public event Action<Fighter> VolleyFired;
        /// <summary>The ulti just filled up.</summary>
        public event Action<Fighter> UltiCharged;
        /// <summary>The ulti left the hand.</summary>
        public event Action<Fighter> UltiFired;
        /// <summary>This fighter created a projectile on this phone.</summary>
        public event Action<Projectile, ShotSpec> ProjectileFired;
        /// <summary>A splitter bolt of this fighter split (the shards were already announced).</summary>
        public event Action<Projectile> ShotEnded;

        static readonly int MoveXId = Animator.StringToHash("MoveX");
        static readonly int MoveZId = Animator.StringToHash("MoveZ");
        static readonly int ThrowSpeedId = Animator.StringToHash("ThrowSpeed");
        static readonly HashSet<string> LookGroups = new HashSet<string>
            { "Bodies", "Bodyparts", "Gloves", "Eyes", "MouthandNoses", "Tails", "Headparts", "head" };

        Vector3 _moveVelocity;
        Vector3 _knockVelocity;
        Vector3 _drag;
        float _fireTimer;
        float _slowTimer;
        float _chillTimer, _chillMultiplier = 1f;
        float _stunTimer;
        float _invulnTimer;
        float _burnTimer;
        float _dropTimer;
        Vector3 _visualRest;
        float _throwFaceTimer;
        Vector3 _throwDir;
        int _throwId;
        int _projectileCounter;
        Vector3 _netPos, _netVel;
        float _netYaw, _netTime;
        bool _hasNetState;
        Vector3 _visualBaseScale = Vector3.one;
        Renderer[] _renderers = new Renderer[0];
        Material[][] _originalMaterials;
        Material[][] _flashMaterials;
        bool _renderersVisible = true;
        readonly Dictionary<Renderer, Material> _stockMaterials = new Dictionary<Renderer, Material>();
        readonly List<Projectile> _bolts = new List<Projectile>();
        Coroutine _throwRoutine, _flashRoutine, _punchRoutine;
        readonly float[] _bonusLeft = new float[Bonus.Count];
        readonly float[] _bonusTotal = new float[Bonus.Count];

        HeldWeapon _heldWeapon;
        Vector3 ReleasePoint(Vector3 origin) => _heldWeapon != null ? _heldWeapon.ReleasePoint(origin) : origin;

        void Awake()
        {
            Health = maxHealth;
            Ammo = maxAmmo;
            if (stunEffect != null) stunEffect.SetActive(false);
            if (visual != null)
            {
                _visualBaseScale = visual.localScale;
                _visualRest = visual.localPosition;
                // the parts that are on in the scene keep the materials they were given there
                foreach (var r in visual.GetComponentsInChildren<Renderer>(false))
                    if (r.transform.parent != null && LookGroups.Contains(r.transform.parent.name))
                        _stockMaterials[r] = r.sharedMaterial;
            }
            CacheRenderers();
            if (!TryGetComponent(out _heldWeapon)) _heldWeapon = gameObject.AddComponent<HeldWeapon>();
        }

        void OnEnable()
        {
            All.Add(this);
            // Unity can restore the renderers after a script reload but not the jagged material arrays.
            if (_originalMaterials == null || _flashMaterials == null) CacheRenderers();
        }
        void OnDisable() => All.Remove(this);

        // ---------------------------------------------------------------- champion

        /// <summary>Switches look, shot and numbers to a champion from the roster. Clears bonuses, refills ammo.</summary>
        public void SetChampion(int index)
        {
            var def = Champions.Get(index);
            if (def == null) return;
            ChampionIndex = Mathf.Clamp(index, 0, Champions.Count - 1);
            Champion = def;
            if (animator != null && def.animations != null && animator.runtimeAnimatorController != def.animations)
                animator.runtimeAnimatorController = def.animations;

            if (_baseMaxHealth <= 0f) _baseMaxHealth = maxHealth;
            float power = PlayerProfile.StatScale(powerLevel);
            damage = def.damage * power;
            maxHealth = _baseMaxHealth * power;
            projectileSpeed = def.projectileSpeed;
            range = def.range;
            windup = def.windup;
            maxAmmo = Mathf.Max(1, def.maxAmmo);
            reloadTime = def.reloadTime * (PlayerProfile.HasBoost(powerLevel, BoostKind.QuickHands) ? PlayerProfile.QuickHandsReload : 1f);
            fireInterval = def.fireInterval;
            moveSpeed = def.moveSpeed * (PlayerProfile.HasBoost(powerLevel, BoostKind.LightFeet) ? PlayerProfile.LightFeetSpeed : 1f);

            Ammo = maxAmmo;
            for (int i = 0; i < Bonus.Count; i++) _bonusLeft[i] = 0f;
            ApplyLook(def.lookParts);
        }

        void ApplyLook(string[] parts)
        {
            if (visual == null || parts == null || parts.Length == 0) return;
            var wanted = new HashSet<string>(parts);
            var all = visual.GetComponentsInChildren<Renderer>(true);

            bool any = false;
            foreach (var r in all)
                if (r.transform.parent != null && LookGroups.Contains(r.transform.parent.name) && wanted.Contains(r.name)) { any = true; break; }
            if (!any) return; // a model without these parts: leave it as it is

            SetFlash(false);
            SetRenderersVisible(true);
            HeroExtras.Remove(visual);
            var own = Champion;
            foreach (var r in all)
            {
                if (r == null || r.GetComponentInParent<HeroExtra>(true) != null) continue;
                Transform parent = r.transform.parent;
                if (parent == null || !LookGroups.Contains(parent.name)) continue;
                bool on = wanted.Contains(r.name);
                if (on)
                {
                    if (r is SkinnedMeshRenderer skin)
                    {
                        var shape = Resources.Load<Mesh>("HeroDesign/" + r.name);
                        if (own != null && own.ownBodyMesh != null && parent.name == "Bodies") shape = own.ownBodyMesh;
                        if (shape != null) skin.sharedMesh = shape;
                    }
                    bool horns = r.name.StartsWith("Ear") || r.name.StartsWith("Horn");
                    Material special = own == null ? null : horns ? own.ownHorns : parent.name == "Bodies" ? own.ownBody : own.ownDetail;
                    if (special != null) r.sharedMaterial = special;
                    else if (earAndHornMaterial != null && horns) r.sharedMaterial = earAndHornMaterial;
                    else if (_stockMaterials.TryGetValue(r, out Material stock)) r.sharedMaterial = stock;
                    else
                    {
                        Material m = parent.name == "Bodies" || parent.name == "Tails" ? bodyMaterial : detailMaterial;
                        if (m != null) r.sharedMaterial = m;
                    }
                }
                if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on);
            }
            if (own != null && own.extras != null) own.extras.Wear(visual, gameObject.layer);
            CacheRenderers();
        }

        void CacheRenderers()
        {
            _renderers = visual != null ? visual.GetComponentsInChildren<Renderer>(false) : new Renderer[0];
            _originalMaterials = new Material[_renderers.Length][];
            _flashMaterials = new Material[_renderers.Length][];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _originalMaterials[i] = _renderers[i].sharedMaterials;
                var flash = new Material[_originalMaterials[i].Length];
                bool plain = _renderers[i].GetComponentInParent<HeroExtra>(true) == null;
                for (int m = 0; m < flash.Length; m++) flash[m] = plain ? flashMaterial : _originalMaterials[i][m];
                _flashMaterials[i] = flash;
            }
            _renderersVisible = true;
        }

        // ---------------------------------------------------------------- update

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_fireTimer > 0f) _fireTimer -= dt;
            if (_slowTimer > 0f) _slowTimer -= dt;
            if (_chillTimer > 0f) _chillTimer -= dt;
            if (_burnTimer > 0f) _burnTimer -= dt;
            if (_throwFaceTimer > 0f) _throwFaceTimer -= dt;
            TickBonuses(dt);

            if (IsAlive && Ammo < maxAmmo)
            {
                float reload = reloadTime * (HasBonus(BonusType.RapidFire) ? rapidFireCooldownMultiplier : 1f);
                Ammo = Mathf.Min(maxAmmo, Ammo + dt / Mathf.Max(0.05f, reload));
            }
            if (_stunTimer > 0f)
            {
                _stunTimer -= dt;
                if (_stunTimer <= 0f) EndStun();
            }
            if (_invulnTimer > 0f)
            {
                _invulnTimer -= dt;
                SetRenderersVisible(_invulnTimer <= 0f || IsDropping || Mathf.Repeat(Time.time * blinkRate, 1f) < 0.6f);
            }

            if (_dropTimer > 0f) TickDrop(dt);

            if (isRemote)
            {
                UpdateRemote(dt);
                return;
            }

            // --- movement
            Vector3 desired = Vector3.zero;
            if (IsAlive && !controlLocked && !IsStunned && !IsDropping)
            {
                var input = Vector2.ClampMagnitude(MoveInput, 1f);
                float speed = moveSpeed;
                if (HasBonus(BonusType.Speed)) speed *= speedMultiplier;
                if (_slowTimer > 0f) speed *= hitSlowMultiplier;
                else if (IsWindingUp) speed *= windupMoveMultiplier;
                if (_chillTimer > 0f) speed *= _chillMultiplier;
                desired = new Vector3(input.x, 0f, input.y) * speed;
            }
            _moveVelocity = Vector3.MoveTowards(_moveVelocity, desired, acceleration * dt);
            _knockVelocity = Vector3.Lerp(_knockVelocity, Vector3.zero, 1f - Mathf.Exp(-knockbackDamping * dt));

            Vector3 before = transform.position;
            Vector3 after = before + (_moveVelocity + _knockVelocity + _drag) * dt;
            _drag = Vector3.zero;
            after.y = 0f;
            if (Arena.Instance && Arena.Instance.Shape == CourtShape.Rectangle)
            {
                foreach (var mate in All)
                {
                    if (mate == this || mate.team != team || !mate.IsAlive) continue;
                    Vector3 delta = after - mate.transform.position;
                    if (delta.sqrMagnitude < 1.69f)
                        after += (delta.sqrMagnitude > .0001f ? delta.normalized : Vector3.right)
                            * Mathf.Min(6f * dt, 1.3f - delta.magnitude);
                }
            }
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
            if (_hasNetState && IsAlive)
            {
                // follow the latest snapshot, nudged forward by its velocity to hide network gaps
                float age = Mathf.Min(Time.unscaledTime - _netTime, 0.15f);
                Vector3 target = _netPos + _netVel * age;
                target.y = 0f;
                if (Arena.Instance != null) target = Arena.Instance.Clamp(team, target);
                float k = 1f - Mathf.Exp(-remoteSmoothing * dt);
                transform.position = (target - before).sqrMagnitude > 9f ? target : Vector3.Lerp(before, target, k);
                if (!controlLocked)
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
                if (!box.Solid) continue;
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

        /// <summary>
        /// Throws in a direction (costs one ammo). 'distance' is only used by lobbed shots (where to land);
        /// leave it out to land on the opponent. A splitter champion with a bolt in the air splits it instead.
        /// </summary>
        public bool TryThrow(Vector3 direction, float distance = -1f)
        {
            if (Projectile.TwoTap(Kind) && _bolts.Count > 0)
            {
                TriggerSplit();
                return true;
            }
            if (!CanThrow) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Arena.Forward(team);
            _throwRoutine = StartCoroutine(ThrowRoutine(direction.normalized, distance));
            return true;
        }

        /// <summary>
        /// Throws the ulti: the champion's power shot, harder hitting, no ammo needed. Only when the ulti is full;
        /// the charge is used up when the shot leaves the hand (a stun during the wind-up keeps it).
        /// </summary>
        public bool TryUlti(Vector3 direction, float distance = -1f)
        {
            if (!CanUlti) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Arena.Forward(team);
            _throwRoutine = StartCoroutine(ThrowRoutine(direction.normalized, distance, true));
            return true;
        }

        /// <summary>Damage this fighter dealt with a direct hit: fills the ulti.</summary>
        public void AddUltiCharge(float damageDealt)
        {
            if (!ultiUnlocked || ultiChargeDamage <= 0f || damageDealt <= 0f || UltiReady) return;
            float need = ultiChargeDamage * (PlayerProfile.HasBoost(powerLevel, BoostKind.Supercharge) ? PlayerProfile.SuperchargeNeed : 1f);
            UltiCharge = Mathf.Clamp01(UltiCharge + damageDealt / need);
            if (!UltiReady) return;
            UltiCharged?.Invoke(this);
            if (GameFeel.Instance != null && GameFeel.Instance.IsLocal(this)) Haptics.Play(HapticKind.Success);
        }

        public void ResetUlti() => UltiCharge = 0f;

        /// <summary>Splits every splitter bolt of this fighter that is far enough out. True when at least one split.</summary>
        public bool TriggerSplit()
        {
            bool any = false;
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                if (i >= _bolts.Count) continue;
                var bolt = _bolts[i];
                if (bolt == null) { _bolts.RemoveAt(i); continue; }
                if (bolt.TriggerSplit()) any = true;
            }
            return any;
        }

        IEnumerator ThrowRoutine(Vector3 dir, float distance, bool ulti = false)
        {
            int id = ++_throwId;
            bool ice = IceReady || (ulti && Kind == ShotKind.Frost);
            float wait = windup + extraWindup;
            IsWindingUp = true;
            _throwDir = dir;
            _throwFaceTimer = wait + 0.2f;
            ThrowStarted?.Invoke(dir);
            PlayThrowAnimation(wait);

            yield return new WaitForSeconds(wait);

            IsWindingUp = false;
            if (IsAlive)
            {
                FireVolley(dir, distance, ice, ulti);
                if (ulti)
                {
                    UltiCharge = 0f;
                    UltiFired?.Invoke(this);
                }
                else Ammo = Mathf.Max(0f, Ammo - 1f);
                _fireTimer = fireInterval;

                if (!ulti && HasBonus(BonusType.DoubleThrow))
                {
                    yield return new WaitForSeconds(doubleThrowDelay);
                    if (IsAlive && !IsStunned) FireVolley(dir, distance);
                }
            }
            if (_throwId == id) _throwRoutine = null;
        }

        void PlayThrowAnimation(float wait)
        {
            ThrowAnimStarted?.Invoke(wait);
            if (animator == null) return;
            animator.SetFloat(ThrowSpeedId, Mathf.Clamp(0.25f / Mathf.Max(0.05f, wait), 0.8f, 2.5f));
            animator.CrossFadeInFixedTime("Throw", 0.04f, 1, 0f);
        }

        /// <summary>One throw: a single projectile, or a three-way spread with the triple shot bonus.</summary>
        void FireVolley(Vector3 dir, float distance, bool ice = false, bool ulti = false)
        {
            bool power = ulti || HasBonus(BonusType.Special);
            var first = MakeSpec(dir, distance, power, true, ulti);
            first.iceTrail = ice;
            SpawnLocal(first);
            if (HasBonus(BonusType.TripleShot))
            {
                SpawnLocal(MakeSpec(Quaternion.Euler(0f, -tripleShotAngle, 0f) * dir, distance, power, false, ulti));
                SpawnLocal(MakeSpec(Quaternion.Euler(0f, tripleShotAngle, 0f) * dir, distance, power, false, ulti));
            }
            Punch(-0.1f, 0.2f);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayThrow(this, ReleasePoint(first.origin), dir);
            VolleyFired?.Invoke(this);
        }

        ShotSpec MakeSpec(Vector3 dir, float distance, bool power, bool volleyStart, bool ulti = false)
        {
            var spec = new ShotSpec
            {
                slot = 0,
                direction = dir,
                origin = transform.position + dir * 0.6f + Vector3.up * throwHeight,
                speed = projectileSpeed,
                range = range,
                damage = Mathf.Round(damage * DamageScale * (ulti ? ultiDamageMultiplier : 1f)),
                power = power,
                ulti = ulti,
                volleyStart = volleyStart,
                localVolley = _throwId,
            };
            if (Kind == ShotKind.Lob)
            {
                float min = Champion != null ? Champion.lobMinRange : 4f;
                if (distance <= 0f)
                {
                    Vector3 to = opponent != null ? opponent.transform.position - transform.position : Vector3.forward * range * 0.7f;
                    to.y = 0f;
                    distance = to.magnitude;
                }
                Vector3 target = transform.position + dir * Mathf.Clamp(distance, min, Mathf.Max(min, range));
                target.y = 0f;
                spec.target = target;
            }
            return spec;
        }

        void SpawnLocal(ShotSpec spec)
        {
            var p = SpawnShot(spec, ++_projectileCounter, 0f);
            if (p == null) return;
            if (Projectile.TwoTap(p.kind) && spec.slot == 0) _bolts.Add(p);
            ProjectileFired?.Invoke(p, spec);
        }

        /// <summary>Creates a projectile of this fighter's champion. 'advance' moves it forward to make up for network delay.</summary>
        public Projectile SpawnShot(ShotSpec spec, int netId, float advance)
        {
            Projectile prefab = Champion != null ? Champion.GetProjectile(team, spec.slot) : null;
            if (prefab == null) prefab = projectilePrefab;
            if (prefab == null) return null;

            spec.direction.y = 0f;
            if (spec.direction.sqrMagnitude < 0.0001f) spec.direction = Arena.Forward(team);
            var projectile = Instantiate(prefab, spec.origin, Quaternion.LookRotation(spec.direction),
                GameFeel.Instance != null ? GameFeel.Instance.dynamicRoot : null);
            projectile.NetId = netId;
            projectile.Launch(this, spec);
            if (advance > 0f) projectile.Advance(advance);
            else if (spec.slot == 0 && spec.volleyStart) projectile.StartAtHand(ReleasePoint(spec.origin));
            return projectile;
        }

        /// <summary>Called by a splitter bolt of this fighter: create the shards and tell everyone the bolt is gone.</summary>
        public void SpawnSplitChildren(Projectile bolt, Vector3 point, bool power)
        {
            float[] angles = power ? bolt.powerSplitAngles : bolt.splitAngles;
            float childDamage = Mathf.Round((Champion != null ? Champion.childDamage : damage) * DamageScale);
            float childSpeed = Champion != null ? Champion.childSpeed : projectileSpeed;
            float childRange = Champion != null ? Champion.childRange : range * 0.5f;
            foreach (float angle in angles)
            {
                SpawnLocal(new ShotSpec
                {
                    slot = 1,
                    localVolley = bolt.Volley,
                    origin = point,
                    direction = Quaternion.Euler(0f, angle, 0f) * bolt.Direction,
                    speed = childSpeed,
                    range = childRange,
                    damage = childDamage,
                });
            }
            ShotEnded?.Invoke(bolt);
        }

        /// <summary>What a black hole of this fighter does when it closes (its own second number, grown with the hero's level).</summary>
        public float SecondDamage => Mathf.Round((Champion != null ? Champion.childDamage : damage) * PlayerProfile.StatScale(powerLevel) * DamageScale);

        /// <summary>A Void shot of this fighter turned into its black hole: the other phones open it at the same place.</summary>
        public void AnnounceShotEnd(Projectile p) => ShotEnded?.Invoke(p);

        /// <summary>A strong black hole gives back the shots it swallowed, in a fan at the opponent.</summary>
        public void SpitShots(Vector3 from, int count)
        {
            if (Champion == null || Champion.childProjectile == null) return;
            Vector3 to = Arena.Forward(team);
            float nearest = float.MaxValue;
            foreach (var f in All)
            {
                if (f.team == team || !f.IsAlive) continue;
                Vector3 o = f.transform.position - from;
                o.y = 0f;
                if (o.sqrMagnitude >= nearest || o.sqrMagnitude < 0.01f) continue;
                nearest = o.sqrMagnitude;
                to = o.normalized;
            }
            for (int i = 0; i < count; i++)
                SpawnLocal(new ShotSpec
                {
                    slot = 1,
                    localVolley = _throwId,
                    origin = new Vector3(from.x, throwHeight, from.z),
                    direction = Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * 22f, 0f) * to,
                    speed = Champion.childSpeed,
                    range = Champion.childRange,
                    damage = SecondDamage,
                });
        }

        /// <summary>Called by a projectile of this fighter when it is removed.</summary>
        public void OnShotGone(Projectile p) => _bolts.Remove(p);

        void CancelThrow()
        {
            if (_throwRoutine != null) StopCoroutine(_throwRoutine);
            _throwRoutine = null;
            IsWindingUp = false;
        }

        // ---------------------------------------------------------------- remote fighter (multiplayer)

        /// <summary>The other player started a throw: play the wind-up.</summary>
        public void PlayRemoteThrowStart(Vector3 dir)
        {
            if (IsAlive) PlayThrowAnimation(windup);
        }

        /// <summary>A copy of a projectile the other player created.</summary>
        public Projectile SpawnRemoteShot(ShotSpec spec, int netId, float advance)
        {
            var projectile = SpawnShot(spec, netId, advance);
            if (projectile != null && spec.volleyStart)
            {
                if (spec.ulti)
                {
                    UltiCharge = 0f;
                    UltiFired?.Invoke(this);
                }
                Punch(-0.1f, 0.2f);
                if (GameFeel.Instance != null) GameFeel.Instance.PlayThrow(this, ReleasePoint(spec.origin), spec.direction);
                VolleyFired?.Invoke(this);
            }
            return projectile;
        }

        /// <summary>The other phone says its fighter took damage. Health comes from that phone.</summary>
        public void ApplyNetworkHit(float amount, Vector3 direction, float healthAfter, bool light)
        {
            if (!IsAlive) return;
            // a finishing blow only counts for the health that was left
            if (healthAfter <= 0f) amount = Mathf.Min(amount, Health);
            Health = Mathf.Clamp(healthAfter, 0f, maxHealth);
            Flash();
            if (!light) Punch(squashAmount, 0.35f);
            Damaged?.Invoke(this, amount, !light);
            if (Health <= 0f) Die();
            else if (!light && animator != null && !IsStunned) animator.CrossFadeInFixedTime("GetHit", 0.04f, 0, 0f);
        }

        /// <summary>Ammo reported by the other phone (it keeps reloading here between reports).</summary>
        public void SetNetworkAmmo(float value)
        {
            if (IsAlive) Ammo = Mathf.Clamp(value, 0f, maxAmmo);
        }

        /// <summary>Health reported by the other phone (healing etc.). Never kills: deaths come as hits.</summary>
        public void SetNetworkHealth(float value)
        {
            if (IsAlive && value > 0f) Health = Mathf.Min(maxHealth, value);
        }

        // ---------------------------------------------------------------- damage / stun

        public void TakeHit(float amount, Vector3 direction, Fighter attacker)
        {
            if (!IsAlive || IsInvulnerable) return;
            amount = Mathf.Min(amount, Health);   // a finishing blow only counts for the health that was left
            Health = Mathf.Max(0f, Health - amount);
            HurtByGround = false;

            direction.y = 0f;
            _knockVelocity = direction.normalized * knockback;
            _slowTimer = hitSlowTime;
            Flash();
            Punch(squashAmount, 0.35f);
            if (attacker != null && attacker != this) attacker.AddUltiCharge(amount);
            Damaged?.Invoke(this, amount, true);

            if (Health <= 0f) Die();
            else if (animator != null && !IsStunned) animator.CrossFadeInFixedTime("GetHit", 0.04f, 0, 0f);
        }

        /// <summary>A small tick of damage with no knockback (burning ground). False while on cooldown / invulnerable.</summary>
        public bool TryBurn(float amount, float interval, Fighter attacker)
        {
            if (!IsAlive || IsInvulnerable || _burnTimer > 0f) return false;
            _burnTimer = interval;
            HurtByGround = attacker == null;
            amount = Mathf.Min(amount, Health);
            Health = Mathf.Max(0f, Health - amount);
            Flash();
            Damaged?.Invoke(this, amount, false);
            if (Health <= 0f) Die();
            return true;
        }

        public bool IsChilled => _chillTimer > 0f;

        /// <summary>The last damage came from the arena (lava), not from the other team.</summary>
        [NonSerialized] public bool HurtByGround;

        /// <summary>Slows movement for a while (icy ground). True when the fighter was not slowed already.</summary>
        public bool Chill(float multiplier, float seconds)
        {
            if (!IsAlive || IsInvulnerable) return false;
            bool fresh = _chillTimer <= 0f;
            _chillMultiplier = Mathf.Clamp(multiplier, 0.2f, 1f);
            _chillTimer = Mathf.Max(_chillTimer, seconds);
            return fresh;
        }

        /// <summary>Pushes the fighter: metres per second that die away quickly. Works while stunned.</summary>
        public void Shove(Vector3 speed)
        {
            speed.y = 0f;
            if (IsAlive) _knockVelocity = speed;
        }

        /// <summary>Pulls the fighter along this frame, on top of its own steps (black hole). Works while stunned.</summary>
        public void Drag(Vector3 velocity)
        {
            velocity.y = 0f;
            _drag += velocity;
        }

        /// <summary>Freezes the fighter in place: no moving, no throwing (traps, and boxes that land on them).</summary>
        public void Stun(float seconds, bool trap = true)
        {
            if (!IsAlive || controlLocked || IsInvulnerable) return;
            StunnedByTrap = trap;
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
            Stunned?.Invoke(this);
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
            _invulnTimer = 0f;
            SetRenderersVisible(true);
            for (int i = 0; i < Bonus.Count; i++) _bonusLeft[i] = 0f;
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
            if (animator != null && IsAlive)
            {
                animator.CrossFadeInFixedTime("Victory", 0.15f, 0, 0f);
                animator.CrossFadeInFixedTime("Empty", 0.1f, 1, 0f);
            }
        }

        /// <summary>Full reset at a position: full health and ammo, no bonuses, no stun.</summary>
        public void ResetForRound(Vector3 position)
        {
            StopAllCoroutines();
            _throwRoutine = _flashRoutine = _punchRoutine = null;
            SetFlash(false);
            SetRenderersVisible(true);
            _dropTimer = 0f;
            if (visual != null)
            {
                visual.localScale = _visualBaseScale;
                visual.localPosition = _visualRest;
            }
            if (stunEffect != null) stunEffect.SetActive(false);

            Health = maxHealth;
            Ammo = maxAmmo;
            IsWindingUp = false;
            controlLocked = false;
            MoveInput = Vector2.zero;
            AimOverride = null;
            _moveVelocity = _knockVelocity = _drag = Vector3.zero;
            Velocity = Vector3.zero;
            _fireTimer = _slowTimer = _throwFaceTimer = _stunTimer = _invulnTimer = _burnTimer = _chillTimer = 0f;
            _hasNetState = false;
            _bolts.Clear();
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

        /// <summary>
        /// Back after a K.O.: full reset, maybe as another champion. The hero drops in from the sky onto a shadow, like at the
        /// start of a match, and then blinks, untouchable for a moment.
        /// </summary>
        public void Respawn(Vector3 position, int championIndex, float invulnerableSeconds)
        {
            ResetForRound(position);
            if (Champions.Count > 0)
            {
                SetChampion(championIndex); // also applies the level of the hero that comes back
                Health = maxHealth;
            }
            _dropTimer = DropShadowTime + DropFallTime;
            _invulnTimer = invulnerableSeconds + _dropTimer;
            if (visual != null) visual.localPosition = _visualRest + Vector3.up * 90f;
            if (GameFeel.Instance != null) SkyShadow.Show(position, 2.4f, GameFeel.Instance.ColorOf(team), _dropTimer);
        }

        void TickDrop(float dt)
        {
            _dropTimer -= dt;
            float fall = Mathf.Clamp01(1f - _dropTimer / DropFallTime);
            // out of sight while only the shadow is there, then straight down
            if (visual != null) visual.localPosition = _visualRest + Vector3.up * (_dropTimer > DropFallTime ? 90f : 12f * (1f - fall * fall));
            if (_dropTimer > 0f) return;
            _dropTimer = 0f;
            if (visual != null) visual.localPosition = _visualRest;
            Punch(0.38f, 0.45f);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayComeback(this);
        }

        // ---------------------------------------------------------------- bonuses

        public float BonusSecondsLeft(BonusType type) => Mathf.Max(0f, _bonusLeft[(int)type]);
        public bool HasBonus(BonusType type) => BonusSecondsLeft(type) > 0f;

        /// <summary>1 = just picked up, 0 = expired.</summary>
        public float BonusRemaining01(BonusType type)
        {
            int i = (int)type;
            return _bonusTotal[i] <= 0f ? 0f : Mathf.Clamp01(_bonusLeft[i] / _bonusTotal[i]);
        }

        float DamageScale => HasBonus(BonusType.Damage) ? damageBonusMultiplier : 1f;

        public float BonusDuration(BonusType type)
        {
            switch (type)
            {
                case BonusType.DoubleThrow: return doubleThrowDuration;
                case BonusType.RapidFire: return rapidFireDuration;
                case BonusType.Heal: return 0f; // at once, see Heal
                case BonusType.TripleShot: return tripleShotDuration;
                case BonusType.Special: return specialDuration;
                case BonusType.Damage: return damageBonusDuration;
                default: return speedDuration;
            }
        }

        /// <summary>Starts (or restarts) a timed bonus.</summary>
        public void ApplyBonus(BonusType type)
        {
            if (!IsAlive) return;
            if (type == BonusType.Heal) { Heal(healOnBreak); return; }
            int i = (int)type;
            _bonusLeft[i] = _bonusTotal[i] = BonusDuration(type);
        }

        void TickBonuses(float dt)
        {
            for (int i = 0; i < Bonus.Count; i++)
                if (_bonusLeft[i] > 0f) _bonusLeft[i] -= dt;
        }

        /// <summary>Health back at once. Returns how much there was room for (another phone's fighter gets it from there).</summary>
        public float Heal(float amount)
        {
            if (!IsAlive) return 0f;
            float got = Mathf.Min(amount, maxHealth - Health);
            if (got <= 0f) return 0f;
            if (!isRemote) Health += got;
            Punch(0.12f, 0.25f);
            return got;
        }

        // ---------------------------------------------------------------- feedback on the body

        void Flash()
        {
            if (flashMaterial == null || _renderers.Length == 0) return;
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
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].sharedMaterials = on && flashMaterial != null ? _flashMaterials[i] : _originalMaterials[i];
            }
        }

        void SetRenderersVisible(bool visible)
        {
            if (_renderersVisible == visible) return;
            _renderersVisible = visible;
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].enabled = visible;
        }

        /// <summary>Squash and stretch. Positive = squashed flat first (impact), negative = stretched tall first (throw).</summary>
        public void Punch(float amount, float duration)
        {
            if (visual == null || !isActiveAndEnabled) return;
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
