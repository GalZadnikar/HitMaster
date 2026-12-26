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
        /// <summary>It leaves its mark on the ground: a line of ice (Frost) or a burning pool (Blaze).</summary>
        public bool marksGround;
        public int localVolley;
    }

    /// <summary>Where a fighter may walk when that is not one side of an arena: its team's part of the base (Arena mode).</summary>
    public interface IGround
    {
        Vector3 Clamp(Vector3 p);
        Vector3 AnyPoint();
        Vector3 Middle { get; }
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
        /// <summary>A shot starts this far in front of the middle of its thrower.</summary>
        public const float ShotAhead = 0.6f;
        [Range(0f, 1f)] public float windupMoveMultiplier = 0.55f;

        [Header("Ammo (set by the champion)")]
        public int maxAmmo = 3;
        [Tooltip("Seconds to refill one ammo.")]
        public float reloadTime = 1.2f;
        [Tooltip("Shortest time between two throws.")]
        public float fireInterval = 0.3f;

        [Header("Ulti (fills up as this fighter's hits land)")]
        [Tooltip("Damage this fighter has to deal to fill the ulti.")]
        public float ultiChargeDamage = 70f;
        [Tooltip("The ulti is the champion's power shot with this much more damage. It costs no ammo.")]
        public float ultiDamageMultiplier = 2f;

        [Header("Health / hit reaction")]
        public float maxHealth = 100f;
        public float knockback = 6f;
        public float knockbackDamping = 9f;
        public float hitSlowTime = 0.25f;
        [Range(0f, 1f)] public float hitSlowMultiplier = 0.35f;
        public float flashTime = 0.09f;
        public float squashAmount = 0.28f;
        [Tooltip("From this much damage on a hit shakes the hero with full force; weaker ones much less. Several from one throw count as one.")]
        public float heavyHit = 10f;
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
        public float damageBonusDuration = 6f;
        [Tooltip("Damage multiplier while the damage bonus is active.")]
        public float damageBonusMultiplier = 2f;
        [Tooltip("Giant: how big, and how much of every hit still gets through.")]
        public float giantDuration = 8f, giantSize = 1.3f;
        [Range(0.1f, 1f)] public float giantToughness = 0.5f;
        [Tooltip("Tiny: how small, and how much faster.")]
        public float tinyDuration = 8f, tinySize = 0.65f, tinySpeed = 1.3f;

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
        public bool IsInvulnerable => _invulnTimer > 0f || safe;
        /// <summary>False during the 'off' part of the respawn blink.</summary>
        public bool RenderersVisible => _renderersVisible;
        public Vector3 Velocity { get; private set; }
        public bool IceReady => Kind == ShotKind.Frost && (Ammo >= maxAmmo || (Mods.alwaysIce && Ammo >= 1f));
        /// <summary>The next fireball sets the ground on fire: only the first one from a full hand does (and the ulti).</summary>
        public bool FireReady => Kind == ShotKind.Fire && (HandFull || (Mods.alwaysFire && Ammo >= 1f));
        /// <summary>0..maxAmmo, with the fraction showing how far the next one has reloaded.</summary>
        public float Ammo { get; private set; }
        /// <summary>Reload progress of the next shot when empty: 1 = just emptied, 0 = can throw.</summary>
        public float Cooldown01 => Ammo >= 1f ? 0f : 1f - Mathf.Clamp01(Ammo);
        /// <summary>Before the fight starts everyone may move but nobody may attack (see MatchIntro, version C).</summary>
        public static bool HoldFire;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => HoldFire = false;

        public bool CanThrow => !HoldFire && !chained && !IsDropping && IsAlive && !controlLocked && !IsWindingUp && !IsCharging && !IsRooted && !IsStunned && _fireTimer <= 0f && Ammo >= 1f;
        /// <summary>Stands still while one shot of the ulti follows the other.</summary>
        public bool IsRooted { get; private set; }
        /// <summary>Nothing was thrown lately: some heroes throw more with a full hand.</summary>
        public bool HandFull => Ammo >= maxAmmo - 0.001f;
        /// <summary>0..1; at 1 the ulti can be thrown. Kept through a K.O., emptied when a match starts.</summary>
        public float UltiCharge { get; private set; }
        public bool UltiReady => HasUlti && UltiCharge >= 1f;
        public bool CanUlti => !HoldFire && !chained && !IsDropping && IsAlive && !controlLocked && !IsWindingUp && !IsRooted && !IsStunned && UltiReady;
        /// <summary>This hero has an ulti, and is far enough to use it.</summary>
        public bool HasUlti => ultiUnlocked && (Champion == null || !Champion.noUlti);
        /// <summary>The ulti comes back by itself every few seconds.</summary>
        public bool UltiByTime => Champion != null && Champion.ultiCooldown > 0f;
        // ---- set by the Arena mode (Brawl). Everywhere else they stay as they are and change nothing.

        /// <summary>Where this fighter walks instead of its side of an arena.</summary>
        [NonSerialized] public IGround ground;
        /// <summary>What it picked and bought, on top of the hero's own boosts. Read by SetChampion.</summary>
        [NonSerialized] public BoostOption.Tweak perks;
        /// <summary>Nothing can hurt it.</summary>
        [NonSerialized] public bool safe;
        /// <summary>Its shots end after this many metres, so nobody throws into the next team's part of the base. 0 = they fly as far as they can.</summary>
        [NonSerialized] public float leash;
        /// <summary>How far something really flies that could fly this far.</summary>
        public float Reach(float far) => leash > 0f ? Mathf.Min(leash, far) : far;
        /// <summary>It can be hit, but it can't walk, throw or be pushed.</summary>
        [NonSerialized] public bool chained;
        /// <summary>For this fight only: how big it is, how hard it hits, how much of a hit gets through.</summary>
        [NonSerialized] public float swell = 1f, might = 1f, armour = 1f;
        /// <summary>The training dummy: it falls and is back at once with full health.</summary>
        [NonSerialized] public bool rises;
        /// <summary>Once a fight: it falls and is back with this share of its health.</summary>
        [NonSerialized] public float secondWind;
        /// <summary>His team is out already and fights once more as ghosts: his body is drawn with this, only the face stays as it is. Read by SetChampion.</summary>
        [NonSerialized] public Material ghost;
        /// <summary>So many hits of this fight do nothing at all.</summary>
        [NonSerialized] public int bubbles;
        float _bubbleAt = -10f;
        public event Action<Fighter> Blocked;

        /// <summary>A bubble takes the hit. Five quills of one throw are one hit.</summary>
        bool InBubble()
        {
            if (Time.time - _bubbleAt < 0.2f) return true;
            if (bubbles <= 0) return false;
            bubbles--;
            _bubbleAt = Time.time;
            Punch(0.15f, 0.3f);
            Blocked?.Invoke(this);
            return true;
        }
        /// <summary>A hit right now would do nothing.</summary>
        public bool WouldBlock => bubbles > 0 || Time.time - _bubbleAt < 0.2f;
        /// <summary>The phone that plays him says that his bubble took a hit.</summary>
        public void PopBubble() => InBubble();
        /// <summary>One of the two above happened.</summary>
        public event Action<Fighter> Rose;
        /// <summary>Who hit it last, and what its own hits did altogether.</summary>
        [NonSerialized] public Fighter lastHitBy;
        [NonSerialized] public float dealt;

        /// <summary>The nearest place this fighter may stand on.</summary>
        public Vector3 Keep(Vector3 p)
        {
            if (ground != null) return ground.Clamp(p);
            var arena = Arena.At(transform.position);
            return arena != null ? arena.Clamp(team, p) : p;
        }
        /// <summary>Somewhere it could go.</summary>
        public Vector3 AnyPoint()
        {
            if (ground != null) return ground.AnyPoint();
            var arena = Arena.At(transform.position);
            return arena != null ? arena.RandomPointInZone(team) : transform.position;
        }
        /// <summary>The middle of where it lives.</summary>
        public Vector3 Home
        {
            get
            {
                if (ground != null) return ground.Middle;
                var arena = Arena.At(transform.position);
                return arena != null ? arena.ZoneCenter(team) : transform.position;
            }
        }

        /// <summary>Hero level and boosts for this match. Set before the champion is applied (see SetChampion).</summary>
        [NonSerialized] public Loadout loadout = Loadout.Basic;
        public int powerLevel => loadout.level;
        /// <summary>What the boosts change on this champion.</summary>
        public BoostMods Mods { get; private set; } = BoostMods.None;
        /// <summary>Growth with the hero's level: health, every kind of damage and healing grow by the same share.</summary>
        public float PowerScale => PlayerProfile.StatScale(loadout.level);
        /// <summary>False while the hero's level is too low for the ulti: nothing charges and the button is hidden.</summary>
        [NonSerialized] public bool ultiUnlocked = true;
        int _throwsMade;
        public ChampionDef Champion { get; private set; }
        public int ChampionIndex { get; private set; }
        /// <summary>The hero and the skin it wears, in one number (see Skins).</summary>
        public int Look { get; private set; }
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
        /// <summary>A direct hit of his landed, for this much. On every phone, whoever plays him.</summary>
        public event Action<Fighter, float> Landed;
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
        Vector3 _visualBaseScale = Vector3.one, _modelScale = Vector3.one;
        float _baseHitRadius;
        Renderer[] _renderers = new Renderer[0];
        Material[][] _originalMaterials;
        Material[][] _flashMaterials;
        /// <summary>What a ghost wears, null for everybody else.</summary>
        Material[][] _ghostMaterials;
        bool _renderersVisible = true;
        /// <summary>By the part's name: the materials it had in the scene, before any hero or skin was put on.</summary>
        readonly Dictionary<string, Material> _stockMaterials = new Dictionary<string, Material>();
        readonly List<Projectile> _bolts = new List<Projectile>();
        Coroutine _throwRoutine, _flashRoutine, _punchRoutine;
        readonly float[] _bonusLeft = new float[Bonus.Count];
        readonly float[] _bonusTotal = new float[Bonus.Count];

        HeldWeapon _heldWeapon;
        /// <summary>Where the thing in the hand is right now ('origin' when there is nothing in it).</summary>
        public Vector3 ReleasePoint(Vector3 origin) => _heldWeapon != null ? _heldWeapon.ReleasePoint(origin) : origin;

        void Awake()
        {
            Health = maxHealth;
            Ammo = maxAmmo;
            if (stunEffect != null) stunEffect.SetActive(false);
            if (visual != null)
            {
                KnowModel();
                _visualRest = visual.localPosition;
            }
            CacheRenderers();
            if (!TryGetComponent(out _heldWeapon)) _heldWeapon = gameObject.AddComponent<HeldWeapon>();
            if (!GetComponent<ChargeSight>()) gameObject.AddComponent<ChargeSight>().fighter = this;
        }

        bool _modelKnown;

        /// <summary>
        /// Reads the model's own size and materials once, before a boost makes it bigger or smaller and before a hero or skin
        /// puts other materials on it (the menu may do that before Awake).
        /// </summary>
        void KnowModel()
        {
            if (_modelKnown || visual == null) return;
            _modelKnown = true;
            _visualBaseScale = _modelScale = visual.localScale;
            // the parts that are on in the scene keep the materials they were given there
            foreach (var r in visual.GetComponentsInChildren<Renderer>(false))
                if (r.transform.parent != null && LookGroups.Contains(r.transform.parent.name))
                    _stockMaterials[r.name] = r.sharedMaterial;
        }

        /// <summary>For a copy of a fighter that is dressed already: what the model was like before comes from the original.</summary>
        public void KnowModelFrom(Fighter original)
        {
            original.KnowModel();
            _modelKnown = true;
            _visualBaseScale = _modelScale = original._modelScale;
            _stockMaterials.Clear();
            foreach (var pair in original._stockMaterials) _stockMaterials[pair.Key] = pair.Value;
        }

        void OnEnable()
        {
            All.Add(this);
            // Unity can restore the renderers after a script reload but not the jagged material arrays.
            if (_originalMaterials == null || _flashMaterials == null) CacheRenderers();
        }
        void OnDisable() => All.Remove(this);

        // ---------------------------------------------------------------- champion

        /// <summary>
        /// Switches look, shot and numbers to a champion from the roster, as strong as 'loadout' says. Clears bonuses, refills ammo and health.
        /// 'look' is a hero index, or a hero with a skin (Skins.Look).
        /// </summary>
        public void SetChampion(int look)
        {
            var def = Skins.Dress(look);
            if (def == null) return;
            ChampionIndex = Mathf.Clamp(Skins.HeroIn(look), 0, Champions.Count - 1);
            Look = def.look;
            Champion = def;
            if (animator != null && def.animations != null && animator.runtimeAnimatorController != def.animations)
                animator.runtimeAnimatorController = def.animations;

            StopCharge();
            var mods = Boosts.Mods(def, loadout);
            perks?.Invoke(ref mods);
            Mods = mods;
            SecondUlti = def.ultiSecond != null && Boosts.Chosen(def, loadout, Boosts.UltiStep) == 2;
            damage = def.damage * PowerScale * Mods.damage;
            maxHealth = def.health * PowerScale * Mods.health;
            projectileSpeed = def.projectileSpeed * Mods.shotSpeed;
            range = def.range;
            windup = def.windup;
            maxAmmo = Mathf.Max(1, def.maxAmmo + Mods.ammo);
            reloadTime = def.reloadTime * Mods.reload;
            fireInterval = def.fireInterval;
            moveSpeed = def.moveSpeed * Mods.speed;
            if (_baseHitRadius <= 0f) _baseHitRadius = hitRadius;
            _grown = 1f;
            hitRadius = _baseHitRadius * Mods.size;
            KnowModel();
            _visualBaseScale = _modelScale * Mods.size;
            if (visual != null && _punchRoutine == null) visual.localScale = _visualBaseScale;

            Ammo = maxAmmo;
            if (IsAlive) Health = maxHealth;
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

            _ghostMaterials = null;
            SetFlash(false);
            SetRenderersVisible(true);
            HeroExtras.Remove(visual);
            var own = Champion;
            foreach (var r in all)
            {
                if (r == null || r.GetComponentInParent<HeroExtra>(true) != null) continue;
                Transform parent = r.transform.parent;
                if (parent != null && r.name.EndsWith(" Scarf"))
                {
                    r.gameObject.SetActive(own != null && own.scarf);
                    continue;
                }
                if (parent == null || !LookGroups.Contains(parent.name)) continue;
                bool on = wanted.Contains(r.name);
                if (on)
                {
                    if (r is SkinnedMeshRenderer skin)
                    {
                        var shape = Resources.Load<Mesh>("HeroDesign/" + r.name);
                        if (own != null && own.ownBodyMesh != null && parent.name == "Bodies") shape = own.ownBodyMesh;
                        if (own != null && own.ownMeshes != null)
                            foreach (var mesh in own.ownMeshes) if (mesh != null && mesh.name == r.name) shape = mesh;
                        if (shape != null) skin.sharedMesh = shape;
                    }
                    bool horns = r.name.StartsWith("Ear") || r.name.StartsWith("Horn");
                    Material special = own == null ? null : horns ? own.ownHorns : parent.name == "Bodies" ? own.ownBody : own.ownDetail;
                    if (special != null) r.sharedMaterial = special;
                    else if (earAndHornMaterial != null && horns) r.sharedMaterial = earAndHornMaterial;
                    else if (_stockMaterials.TryGetValue(r.name, out Material stock)) r.sharedMaterial = stock;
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
                var extra = _renderers[i].GetComponentInParent<HeroExtra>(true);
                bool plain = extra == null || extra.flashes;
                for (int m = 0; m < flash.Length; m++) flash[m] = plain ? flashMaterial : _originalMaterials[i][m];
                _flashMaterials[i] = flash;
            }
            _renderersVisible = true;
            _ghostMaterials = null;
            if (ghost == null) return;
            _ghostMaterials = new Material[_renderers.Length][];
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                var extra = r.GetComponentInParent<HeroExtra>(true);
                string group = r.transform.parent != null ? r.transform.parent.name : "";
                bool face = group == "Eyes" || group.StartsWith("Mouth");
                var worn = (Material[])_originalMaterials[i].Clone();
                if (!face && (r is SkinnedMeshRenderer || r is MeshRenderer) && (extra == null || extra.flashes)) for (int m = 0; m < worn.Length; m++) worn[m] = ghost;
                _ghostMaterials[i] = worn;
            }
            SetFlash(false);
        }

        /// <summary>A ghost looks like himself again.</summary>
        public void Unghost()
        {
            ghost = null;
            if (_ghostMaterials == null) return;
            _ghostMaterials = null;
            SetFlash(false);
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
                // the blow still shakes him, then he is a statue
                if (_frozen && animator != null) animator.speed = Time.time - _frozenAt < 0.08f ? 1f : 0f;
                if (_stunTimer <= 0f) EndStun();
            }
            if (_invulnTimer > 0f)
            {
                _invulnTimer -= dt;
                SetRenderersVisible(_invulnTimer <= 0f || IsDropping || Mathf.Repeat(Time.time * blinkRate, 1f) < 0.6f);
            }

            Grow(dt);
            if (_dropTimer > 0f) TickDrop(dt);
            if (IsCharging) TickCharge(dt);
            if (!isRemote && UltiByTime && HasUlti && IsAlive && !HoldFire && UltiCharge < 1f)
            {
                // (what makes an ulti charge faster makes this clock run faster, too)
                UltiCharge = Mathf.Min(1f, UltiCharge + dt * Mathf.Max(0.1f, Mods.ultiCharge) / Champion.ultiCooldown);
                if (UltiReady) UltiCharged?.Invoke(this);
            }

            if (isRemote)
            {
                UpdateRemote(dt);
                return;
            }

            // --- movement
            Vector3 desired = Vector3.zero;
            if (chained) _knockVelocity = _drag = Vector3.zero;
            if (IsAlive && !controlLocked && !IsStunned && !IsDropping && !IsRooted && !chained)
            {
                var input = Vector2.ClampMagnitude(MoveInput, 1f);
                float speed = moveSpeed;
                if (HasBonus(BonusType.Speed)) speed *= speedMultiplier;
                if (HasBonus(BonusType.Tiny)) speed *= tinySpeed;
                if (_slowTimer > 0f) speed *= hitSlowMultiplier;
                else if (IsWindingUp) speed *= windupMoveMultiplier;
                else if (IsCharging) speed *= Mods.chargeWalk;
                if (_chillTimer > 0f) speed *= _chillMultiplier;
                desired = new Vector3(input.x, 0f, input.y) * speed;
            }
            _moveVelocity = Vector3.MoveTowards(_moveVelocity, desired, acceleration * dt);
            _knockVelocity = Vector3.Lerp(_knockVelocity, Vector3.zero, 1f - Mathf.Exp(-knockbackDamping * dt));

            Vector3 before = transform.position;
            Vector3 after = before + (_moveVelocity + _knockVelocity + _drag) * dt;
            _drag = Vector3.zero;
            after.y = 0f;
            var court = Arena.At(before);
            if (ground != null || (court && court.Shape == CourtShape.Rectangle))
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
            after = Keep(after);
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
                if (_animDue > 0f && Time.time >= _animDue) { _animDue = 0f; animator.SetFloat(ThrowSpeedId, 1f); }   // the beam is out: the arm swings through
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
                target = Keep(target);
                float k = 1f - Mathf.Exp(-remoteSmoothing * dt);
                transform.position = (target - before).sqrMagnitude > 9f ? target : Vector3.Lerp(before, target, k);
                if (!controlLocked)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _netYaw, 0f), k);
            }
            Velocity = (transform.position - before) / dt;
            _moveVelocity = Velocity;

            if (animator != null)
            {
                if (_animDue > 0f && Time.time >= _animDue) { _animDue = 0f; animator.SetFloat(ThrowSpeedId, 1f); }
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
            if (Charges && IsCharging) return ReleaseCharge(direction, distance);
            if (!CanThrow) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Arena.Forward(team);
            if (Charges) BeginCharge(direction.normalized, true, distance);
            else _throwRoutine = StartCoroutine(ThrowRoutine(direction.normalized, distance));
            return true;
        }

        /// <summary>
        /// Throws the ulti: the champion's power shot, harder hitting, no ammo needed. Only when the ulti is full;
        /// the charge is used up when the shot leaves the hand (a stun during the wind-up keeps it).
        /// </summary>
        public bool TryUlti(Vector3 direction, float distance = -1f)
        {
            if (!CanUlti) return false;
            StopCharge();   // the ammo that was being charged stays in the hand
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Arena.Forward(team);
            _throwRoutine = StartCoroutine(ThrowRoutine(direction.normalized, distance, true));
            return true;
        }

        /// <summary>
        /// A direct hit of this fighter landed: it fills the ulti, and heals with the right boost. What the ulti itself hits (its shards and
        /// its black hole, too) doesn't fill the next one: it does twice the damage, so one hit gave back almost the whole charge.
        /// </summary>
        public void LandedHit(float damageDealt, bool byUlti = false)
        {
            dealt += damageDealt;
            // (what hits in the same moment is one blow: five quills don't make him five times as hot)
            if (damageDealt > 0f && Heat < MostHeat && Time.time - _heatAt > 0.2f)
            {
                Heat++;
                _heatAt = Time.time;
            }
            if (Mods.healOnHit > 0f && damageDealt > 0f)
            {
                float got = Heal(Mods.healOnHit * PowerScale);
                if (got > 0f && GameFeel.Instance != null) GameFeel.Instance.PlayHeal(this, got, false, transform.position);
            }
            if (Mods.lifeSteal > 0f && damageDealt > 0f)
            {
                float got = Heal(damageDealt * Mods.lifeSteal);
                if (got >= 1f && GameFeel.Instance != null) GameFeel.Instance.PlayHeal(this, got, false, transform.position);
            }
            if (!byUlti) AddUltiCharge(damageDealt);
            if (damageDealt > 0f) Landed?.Invoke(this, damageDealt);
        }

        public void AddUltiCharge(float damageDealt)
        {
            if (!HasUlti || ultiChargeDamage <= 0f || damageDealt <= 0f || UltiReady) return;
            if (UltiByTime && damageDealt < 1000f) return;  // only its clock counts (and the debug panel)
            float need = ultiChargeDamage * PowerScale; // stronger heroes hit harder, but don't fill it with fewer hits
            UltiCharge = Mathf.Clamp01(UltiCharge + damageDealt * Mods.ultiCharge / need);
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
            bool marks = IceReady || FireReady || (ulti && (Kind == ShotKind.Frost || Kind == ShotKind.Fire));
            bool row = ulti && InARow, beam = Charges && !(ulti && OwnUlti);
            float wait = (ulti && Champion != null && Champion.ultiWindup > 0f ? Champion.ultiWindup : windup) + extraWindup;
            float reach = beam ? BeamReach(ulti) : 0f, power = beam && !ulti ? BeamPower : 1f;
            IsWindingUp = true;
            IsRooted = row;
            _throwDir = dir;
            _throwFaceTimer = wait + 0.2f;
            if (beam) LockBeam(wait, reach, ulti);
            // twice as long = the ulti (a beam looks different then, see PlayRemoteThrowStart, and most lines on the ground are wider), three times = three at once
            ThrowStarted?.Invoke(ulti ? dir * 2f : NextIsThree && !beam ? dir * 3f : dir);
            PlayThrowAnimation(wait, beam);

            yield return new WaitForSeconds(wait);

            IsWindingUp = false;
            if (IsAlive)
            {
                _beamReach = reach;
                _beamPower = power;
                if (row)
                {
                    // one after the other. (Not a routine of its own: a stun has to stop all of it.)
                    UltiCharge = 0f;
                    UltiFired?.Invoke(this);
                    int n = Mathf.Max(1, Champion.ultiPellets);
                    float gap = Champion.ultiInterval;
                    for (int i = 0; i < n && IsAlive; i++)
                    {
                        FireOfRow(dir, distance, i, n);
                        if (i == n - 1) break;
                        _throwFaceTimer = gap + 0.2f;
                        PlayThrowAnimation(gap);
                        yield return new WaitForSeconds(gap);
                    }
                    IsRooted = false;
                    _fireTimer = fireInterval;
                    if (_throwId == id) _throwRoutine = null;
                    yield break;
                }
                FireVolley(dir, distance, marks, ulti, !ulti && NextIsThree);
                if (ulti)
                {
                    UltiCharge = 0f;
                    UltiFired?.Invoke(this);
                }
                else Ammo = Mathf.Max(0f, Ammo - 1f);
                _fireTimer = fireInterval;

                if (!ulti)
                {
                    _throwsMade++;
                    bool whole = HasBonus(BonusType.DoubleThrow) || (Mods.freeThrowEvery > 0 && _throwsMade % Mods.freeThrowEvery == 0);
                    if (whole || (Mods.again > 0f && !beam))
                    {
                        yield return new WaitForSeconds(doubleThrowDelay);
                        if (IsAlive && !IsStunned) FireVolley(dir, distance, false, false, false, whole ? 1f : Mods.again);
                    }
                }
                if (beam && !ulti && Mods.echo > 0f)
                {
                    // the same beam once more, from where it was fired
                    var again = _lastBeam;
                    again.damage = Tenth(again.damage * Mods.echo);
                    again.volleyStart = false;
                    again.localVolley = ++_throwId;
                    id = _throwId;
                    yield return new WaitForSeconds(EchoDelay);
                    if (IsAlive && !IsStunned) SpawnLocal(again);
                }
            }
            IsRooted = false;
            if (_throwId == id) _throwRoutine = null;
        }

        /// <summary>The player picked the hero's other ulti (the second option of the third power-up).</summary>
        public bool SecondUlti { get; private set; }
        /// <summary>The ulti is a row of shots.</summary>
        public bool InARow => Champion != null && Champion.ultiInterval > 0f && !SecondUlti;
        /// <summary>The ulti is not simply a stronger normal shot.</summary>
        public bool OwnUlti => Champion != null && (SecondUlti || Champion.ultiProjectile != null);

        /// <summary>
        /// One shot of a row. In a fan they go from left to right around the aim; shots that land on a spot go where the
        /// opponent is now (only the first one goes exactly where it was aimed).
        /// </summary>
        void FireOfRow(Vector3 dir, float distance, int i, int count)
        {
            if (!Lobs(true)) dir = Quaternion.Euler(0f, RowAngle(i, count), 0f) * dir;
            else if (i > 0 && opponent != null && opponent.IsAlive)
            {
                Vector3 to = opponent.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) { dir = to.normalized; distance = to.magnitude; }
            }
            _throwDir = dir;
            _throwFaceTimer = 0.25f;
            var spec = MakeSpec(dir, distance, true, true, true);
            SpawnLocal(spec);
            Punch(-0.08f, 0.16f);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayThrow(this, ReleasePoint(spec.origin), dir);
            VolleyFired?.Invoke(this);
        }

        /// <summary>Degrees to the side of each shot in a row: the first one far left, the last one far right.</summary>
        public float RowAngle(int i, int count) => Champion == null ? 0f : (i - (count - 1) * 0.5f) * Champion.ultiAngle;

        /// <summary>The shot leaves the hand 0.25 s into the clip. 'drawn' = the arm is back already (a charged beam).</summary>
        void PlayThrowAnimation(float wait, bool drawn = false)
        {
            ThrowAnimStarted?.Invoke(wait);
            if (animator == null) return;
            float from = drawn ? 0.12f : 0f;
            animator.SetFloat(ThrowSpeedId, Mathf.Clamp((0.25f - from) / Mathf.Max(0.05f, wait), drawn ? 0.25f : 0.8f, 2.5f));
            animator.CrossFadeInFixedTime("Throw", 0.04f, 1, from);
            _animDue = drawn ? Time.time + wait : 0f;
        }

        // ---------------------------------------------------------------- charging a beam

        const float EchoDelay = 0.42f, QuickRelease = 0.2f;

        /// <summary>This hero holds to charge and lets go to fire.</summary>
        public bool Charges => Kind == ShotKind.Beam;
        public bool IsCharging { get; private set; }
        /// <summary>Let go: the beam goes off in a moment, and its line doesn't move any more.</summary>
        public bool IsBeamLocked => Charges && Time.time < _lockUntil;
        /// <summary>0..1: how far the beam is charged.</summary>
        public float Charge01 { get; private set; }
        /// <summary>1 just after it was let go, 0 when it goes off.</summary>
        public float Lock01 => _lockTime <= 0f ? 0f : Mathf.Clamp01((_lockUntil - Time.time) / _lockTime);
        /// <summary>Counts every beam that was let go (a bot looks at each one once).</summary>
        public int LockCount { get; private set; }
        public bool BeamIsUlti { get; private set; }
        /// <summary>The line of the beam that is being charged or about to go off.</summary>
        public Vector3 BeamDirection => _throwDir;
        public float BeamLength => Reach(IsBeamLocked ? _lockReach : BeamReach(false));
        /// <summary>Half as wide as the beam.</summary>
        public float BeamRadius(bool ulti) => ShotRadius(ulti);

        bool _autoCharge, _tracks, _goWhenFree;
        float _autoAngle, _autoReach, _chargeHeld, _lockUntil, _lockTime, _lockReach, _beamReach, _beamPower = 1f, _animDue;
        ShotSpec _lastBeam;

        float BeamReach(bool ulti) => ulti || Champion == null ? range : Mathf.Lerp(Champion.tapRange, range, Charge01);
        float BeamPower => Champion == null ? 1f : Mathf.Lerp(Champion.tapDamage, 1f, Charge01);

        /// <summary>The thumb aims a beam: starts the charge as soon as it can, and turns the line along.</summary>
        public void HoldCharge(Vector3 direction)
        {
            if (!Charges) return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            if (!IsCharging)
            {
                if (CanThrow) BeginCharge(direction.normalized, false, -1f);
                return;
            }
            _autoCharge = false;
            _throwDir = direction.normalized;
        }

        /// <summary>Charged by a thumb that is still down (not by a tap, which fires on its own).</summary>
        public bool HeldByHand => IsCharging && !_autoCharge;

        /// <param name="auto">It fires by itself as soon as it reaches: a tap, or a bot.</param>
        void BeginCharge(Vector3 direction, bool auto, float distance)
        {
            IsCharging = true;
            Charge01 = _chargeHeld = 0f;
            _goWhenFree = false;
            _throwDir = direction;
            _autoCharge = auto;
            if (auto) AimCharge(direction, distance);
            ThrowStarted?.Invoke(direction);
            PlayThrowAnimation(0.25f);
        }

        /// <summary>Aimed about at the opponent it follows them while it charges; aimed at something else (a box) it stays.</summary>
        void AimCharge(Vector3 direction, float distance)
        {
            _autoReach = distance > 0f ? distance + 0.6f : range;
            _tracks = false;
            if (opponent == null || !opponent.IsAlive) return;
            Vector3 to = opponent.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            _autoAngle = Vector3.SignedAngle(to, direction, Vector3.up);
            _tracks = Mathf.Abs(_autoAngle) < 14f;
            if (distance <= 0f) _autoReach = to.magnitude + 0.9f;
        }

        /// <summary>Let go. After a very short hold it goes on by itself until it reaches the opponent, so a quick flick is not wasted.</summary>
        bool ReleaseCharge(Vector3 direction, float distance)
        {
            if (IsStunned) { _goWhenFree = true; return true; }     // it stays charged, and goes off as soon as he can move again
            direction.y = 0f;
            if (!_autoCharge && direction.sqrMagnitude > 0.0001f) _throwDir = direction.normalized;
            if (!_autoCharge && _chargeHeld < QuickRelease)
            {
                _autoCharge = true;
                AimCharge(_throwDir, -1f);
                return true;
            }
            GoOff();
            return true;
        }

        void GoOff()
        {
            IsCharging = false;
            _throwRoutine = StartCoroutine(ThrowRoutine(_throwDir, -1f));
        }

        /// <summary>The thumb went back to the middle: nothing happens, and the ammo is still there. (Not while stunned: then nobody can do anything.)</summary>
        public void CancelCharge()
        {
            if (!IsCharging || (IsStunned && IsAlive && !controlLocked)) return;
            StopCharge();
            if (animator != null) animator.CrossFadeInFixedTime("Empty", 0.12f, 1, 0f);
            if (!isRemote) ThrowStarted?.Invoke(Vector3.zero);
        }

        void StopCharge()
        {
            IsCharging = false;
            Charge01 = _chargeHeld = 0f;
            _lockUntil = _animDue = 0f;
            BeamIsUlti = false;
        }

        void LockBeam(float wait, float reach, bool ulti)
        {
            _lockTime = wait;
            _lockUntil = Time.time + wait;
            _lockReach = reach;
            BeamIsUlti = ulti;
            LockCount++;
        }

        void TickCharge(float dt)
        {
            if (!IsAlive || controlLocked)
            {
                CancelCharge();
                return;
            }
            if (IsStunned) return;      // what is charged stays charged; it only doesn't get more
            if (_goWhenFree)
            {
                _goWhenFree = false;
                if (!isRemote) { GoOff(); return; }
            }
            _chargeHeld += dt;
            float full = Mathf.Max(0.1f, (Champion != null ? Champion.chargeTime : 1f) * Mods.charge * (HasBonus(BonusType.RapidFire) ? 0.6f : 1f));
            Charge01 = Mathf.MoveTowards(Charge01, 1f, dt / full);
            if (animator != null && _chargeHeld > 0.13f) animator.SetFloat(ThrowSpeedId, 0f);    // the arm stays back
            if (isRemote)
            {
                _throwDir = transform.forward;
                if (_chargeHeld > 8f) StopCharge();     // its phone is gone
                return;
            }
            _throwFaceTimer = 0.1f;
            if (_autoCharge)
            {
                bool there = BeamReach(false) >= _autoReach;
                if (_tracks && opponent != null && opponent.IsAlive)
                {
                    Vector3 to = opponent.transform.position - transform.position;
                    to.y = 0f;
                    if (to.sqrMagnitude > 0.01f) _throwDir = Quaternion.Euler(0f, _autoAngle, 0f) * to.normalized;
                    there = BeamReach(false) >= to.magnitude + 0.9f;
                }
                if (there || Charge01 >= 1f) GoOff();
            }
            else if (Charge01 >= 1f && _chargeHeld > full + (Champion != null ? Champion.holdTime : 1.5f)) GoOff();
        }

        /// <summary>
        /// One throw: a single projectile, or as many as FanOf says. Only the first one can mark the ground.
        /// 'three' = this is one of the throws that come three at once, 'share' = with this part of the damage.
        /// </summary>
        void FireVolley(Vector3 dir, float distance, bool marks = false, bool ulti = false, bool three = false, float share = 1f)
        {
            bool power = ulti || HasBonus(BonusType.Special);
            FanOf(ulti, three, _volley);
            Vector3 from = transform.position;
            for (int i = 0; i < _volley.Count; i++)
            {
                var spec = MakeSpec(Quaternion.Euler(0f, _volley[i], 0f) * dir, distance, power, i == 0, ulti);
                if (share < 1f) spec.damage = Tenth(spec.damage * share);
                if (i == 0)
                {
                    spec.marksGround = marks;
                    if (Charges) _lastBeam = spec;
                    from = spec.origin;
                }
                SpawnLocal(spec);
            }
            Punch(-0.1f, 0.2f);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayThrow(this, ReleasePoint(from), dir);
            VolleyFired?.Invoke(this);
        }
        readonly List<float> _volley = new List<float>();

        /// <summary>
        /// Everything that leaves the hand in one throw, in degrees to the side of the aim; the first one starts the volley. The throw and the
        /// lines on the ground (AimIndicator.SetFan) both take it from here, so what is shown is what flies.
        /// </summary>
        public void FanOf(bool ulti, bool three, List<float> into)
        {
            into.Clear();
            int n = Pellets(ulti);
            for (int i = 0; i < n; i++) into.Add(PelletAngle(i, n, ulti));
            // an ulti that is a shot of its own, or a row of them, never comes three times
            if (!(three || HasBonus(BonusType.TripleShot)) || (ulti && (OwnUlti || InARow))) return;
            into.Add(-tripleShotAngle);
            into.Add(tripleShotAngle);
        }

        /// <summary>Arena mode (Perks, "treat"): every so many throws three fly at once, and the next one is such a throw. Whoever is played on another phone: that phone says it.</summary>
        public bool NextIsThree => isRemote ? _toldThree : Mods.threeEvery > 0 && (_throwsMade + 1) % Mods.threeEvery == 0;
        bool _toldThree;
        public void ToldThree(bool on) => _toldThree = on;

        /// <summary>Arena mode (Perks, "twin"): everything he throws comes twice, side by side.</summary>
        bool Twin(bool ulti) => Mods.twin && !(ulti && (OwnUlti || InARow));
        /// <summary>That many degrees lie between two shots side by side: both hit somebody who is caught in the middle.</summary>
        const float TwinAngle = 5f;

        /// <summary>How many fly in one throw.</summary>
        public int Pellets(bool ulti)
        {
            if (Champion == null || (ulti && SecondUlti)) return 1;
            int n = ulti ? Champion.ultiPellets : HasBonus(BonusType.Special) ? Champion.powerPellets : Champion.pellets;
            n = Mathf.Max(1, n) + (Kind == ShotKind.Quills ? Mods.extraQuills + (HandFull ? Mods.fullHand : 0) : 0);
            return Twin(ulti) ? n * 2 : n;
        }

        /// <summary>Degrees to the side for each of them. Number 0 is the one in the middle (or next to it), then left and right in turn.</summary>
        public float PelletAngle(int i, int count, bool ulti)
        {
            if (Champion == null || count < 2) return 0f;
            if (ulti && InARow) return RowAngle(i, count);
            float step = (ulti ? Champion.ultiAngle : Champion.pelletAngle) * Mods.spread;
            if (step < TwinAngle && Twin(ulti)) step = count > 2 ? Mathf.Max(step, TwinAngle * 0.5f) : TwinAngle;
            int side = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
            return (side + (count % 2 == 0 ? -0.5f : 0f)) * step;
        }

        ShotSpec MakeSpec(Vector3 dir, float distance, bool power, bool volleyStart, bool ulti = false)
        {
            var spec = new ShotSpec
            {
                slot = 0,
                direction = dir,
                origin = transform.position + dir * ShotAhead + Vector3.up * throwHeight,
                speed = projectileSpeed,
                range = Reach(Charges ? _beamReach : range),
                damage = Tenth(damage * DamageScale * (ulti ? UltiFactor : 1f) * (Charges ? _beamPower : 1f)),
                power = power,
                ulti = ulti,
                volleyStart = volleyStart,
                localVolley = _throwId,
            };
            if (Lobs(ulti)) spec.target = Landing(dir, distance, ulti);
            return spec;
        }

        float UltiFactor => SecondUlti ? Champion.ultiSecondDamage : Champion != null && Champion.ultiDamage > 0f ? Champion.ultiDamage : ultiDamageMultiplier;

        // ---- shots that land on a chosen spot

        /// <summary>What flies when this fighter throws. The ulti may be a shot of its own.</summary>
        public Projectile ShotPrefab(bool ulti)
        {
            if (Champion == null) return projectilePrefab;
            if (ulti && SecondUlti) return Champion.ultiSecond;
            return ulti && Champion.ultiProjectile != null ? Champion.ultiProjectile : Champion.GetProjectile(team, 0);
        }

        /// <summary>Half as wide as the next throw (or the ulti) will be, with every boost he has right now.</summary>
        public float ShotRadius(bool ulti)
        {
            var prefab = ShotPrefab(ulti);
            return prefab == null ? 0.4f : prefab.RadiusWith(Mods, ulti || HasBonus(BonusType.Special));
        }

        /// <summary>This throw (or the ulti) flies in an arc and lands where it is aimed, over everything in between.</summary>
        public bool Lobs(bool ulti)
        {
            var prefab = ShotPrefab(ulti);
            return prefab != null ? prefab.kind == ShotKind.Lob : Kind == ShotKind.Lob;
        }

        public float LobMin => Champion != null ? Champion.lobMinRange : 4f;
        /// <summary>The farthest it can land.</summary>
        public float LobReach(bool ulti)
        {
            var prefab = ShotPrefab(ulti);
            return Mathf.Max(LobMin, prefab != null && prefab.lobRange > 0f ? prefab.lobRange : range);
        }

        /// <summary>Where a lobbed shot comes down. A trap is only of use on the other island, so it always lands there.</summary>
        public Vector3 Landing(Vector3 dir, float distance, bool ulti)
        {
            if (distance <= 0f)
            {
                Vector3 to = opponent != null ? opponent.transform.position - transform.position : Vector3.forward * range * 0.7f;
                to.y = 0f;
                distance = to.magnitude;
            }
            Vector3 target = transform.position + dir * Mathf.Clamp(distance, LobMin, LobReach(ulti));
            var arena = Arena.At(transform.position);
            if (arena != null) target = arena.LobLanding(team, transform.position, target, out _);
            var prefab = ShotPrefab(ulti);
            if (prefab != null && prefab.leavesTrap != null && arena != null)
                target = arena.Clamp(team == Team.Player ? Team.Enemy : Team.Player, target);
            target.y = 0f;
            return target;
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
            Projectile prefab = Champion == null ? null : spec.slot == 0 ? ShotPrefab(spec.ulti) : Champion.GetProjectile(team, spec.slot);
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

        static readonly float[] Starburst = { -90f, -60f, 0f, 60f, 90f }, Ring = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };

        /// <summary>Called by a splitter bolt of this fighter: create the shards and tell everyone the bolt is gone.</summary>
        public void SpawnSplitChildren(Projectile bolt, Vector3 point, bool power)
        {
            float[] angles = Mods.ring ? Ring : Mods.starburst ? Starburst : power ? bolt.powerSplitAngles : bolt.splitAngles;
            float childDamage = SecondDamage(bolt.Ulti);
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
                    ulti = bolt.Ulti,
                });
            }
            ShotEnded?.Invoke(bolt);
        }

        /// <summary>The champion's second number, grown like the first one: a shard of a splitter, a black hole that closes.</summary>
        public float SecondDamage(bool ulti = false) =>
            Tenth((Champion != null ? Champion.childDamage * Mods.shardDamage : damage) * PowerScale * DamageScale * (ulti ? UltiFactor : 1f));

        /// <summary>One decimal is enough. (Whole numbers would swallow a level: 5% of a small hit is less than 1.)</summary>
        static float Tenth(float value) => Mathf.Round(value * 10f) * 0.1f;

        /// <summary>The boomerang is back in the hand.</summary>
        public void CaughtShot()
        {
            if (isRemote || !IsAlive || Champion == null) return;
            Ammo = Mathf.Min(maxAmmo, Ammo + Champion.catchAmmo * Mods.catchAmmo);
        }

        /// <summary>A Void shot of this fighter turned into its black hole: the other phones open it at the same place.</summary>
        public void AnnounceShotEnd(Projectile p) => ShotEnded?.Invoke(p);

        /// <summary>A strong black hole gives back the shots it swallowed, in a fan at the opponent.</summary>
        public void SpitShots(Vector3 from, int count, bool ulti)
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
                    damage = SecondDamage(),
                    ulti = ulti,
                });
        }

        /// <summary>Called by a projectile of this fighter when it is removed.</summary>
        public void OnShotGone(Projectile p) => _bolts.Remove(p);

        void CancelThrow()
        {
            if (_throwRoutine != null) StopCoroutine(_throwRoutine);
            _throwRoutine = null;
            IsWindingUp = IsRooted = false;
            StopCharge();
        }

        // ---------------------------------------------------------------- remote fighter (multiplayer)

        /// <summary>The other player started a throw: play the wind-up.</summary>
        public void PlayRemoteThrowStart(Vector3 dir)
        {
            if (!IsAlive) return;
            if (!Charges) { PlayThrowAnimation(windup); return; }
            // a beam: the first word is that it charges, the second that it was let go. No direction = it was cancelled.
            float length = dir.magnitude;
            if (length < 0.1f) { CancelCharge(); return; }
            bool ulti = length > 1.5f;
            if (ulti && OwnUlti)
            {
                StopCharge();
                _throwDir = dir.normalized;
                PlayThrowAnimation(Champion.ultiWindup > 0f ? Champion.ultiWindup : windup);
                return;
            }
            if (!ulti && !IsCharging)
            {
                IsCharging = true;
                Charge01 = _chargeHeld = 0f;
                _throwDir = dir;
                PlayThrowAnimation(0.25f);
                return;
            }
            _throwDir = dir.normalized;
            float wait = ulti && Champion.ultiWindup > 0f ? Champion.ultiWindup : windup;
            LockBeam(wait, BeamReach(ulti), ulti);
            IsCharging = false;
            PlayThrowAnimation(wait, true);
        }

        float _rowSeen = -10f;

        /// <summary>A copy of a projectile the other player created.</summary>
        public Projectile SpawnRemoteShot(ShotSpec spec, int netId, float advance)
        {
            var projectile = SpawnShot(spec, netId, advance);
            if (projectile != null && spec.volleyStart)
            {
                if (spec.ulti)
                {
                    UltiCharge = 0f;
                    if (!InARow || Time.time - _rowSeen > 1.5f) UltiFired?.Invoke(this);    // a row of shots is one ulti
                    _rowSeen = Time.time;
                    if (InARow) PlayThrowAnimation(Champion.ultiInterval);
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
            if (!light && IsFrozen && Time.time - _frozenAt > 0.15f) BreakIce();
            Health = Mathf.Clamp(healthAfter, 0f, maxHealth);
            Flash();
            if (!light) Shaken(amount);
            Damaged?.Invoke(this, amount, !light);
            if (Health <= 0f) Die();
            else if (!light) Stagger();
        }

        /// <summary>The phone that plays him says that he was beaten and is back. After a direct hit this one knows it already; a burn or the gas comes without a last hit.</summary>
        public void RiseFromNetwork()
        {
            if (IsAlive && secondWind > 0f) Die();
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

        /// <summary>Health left after this much damage. Less than half a point is a knock-out: nobody stands there with 0 health.</summary>
        public float HealthAfter(float amount) => Health - amount < 0.5f ? 0f : Health - amount;

        /// <summary>
        /// 0..1: how hard the last hit shook this fighter. Small hits do it much less, and the second quill of the same throw not at
        /// all (0): five of them are one blow, not five. The camera and the vibration go by it too (GameFeel.PlayHit).
        /// </summary>
        public float HitWeight { get; private set; } = 1f;
        float _shakenAt = -1f, _shakenBy;

        float Shaken(float amount)
        {
            float hard = amount >= heavyHit ? 1f : Mathf.Lerp(0.12f, 0.6f, amount / Mathf.Max(0.1f, heavyHit));
            bool same = Time.time - _shakenAt < 0.18f;
            HitWeight = same && hard <= _shakenBy + 0.01f ? 0f : hard;
            if (HitWeight <= 0f) return 0f;
            _shakenAt = Time.time;
            _shakenBy = hard;
            Punch(squashAmount * hard, 0.35f);
            return hard;
        }

        void Stagger()
        {
            // (not while a beam is charged: the arm has to stay back, or it looks as if the charge was lost)
            if (HitWeight > 0.7f && animator != null && !IsStunned && !IsCharging && !IsBeamLocked) animator.CrossFadeInFixedTime("GetHit", 0.04f, 0, 0f);
        }

        public void TakeHit(float amount, Vector3 direction, Fighter attacker, bool byUlti = false)
        {
            if (!IsAlive || IsInvulnerable || InBubble()) return;
            if (IsFrozen && Time.time - _frozenAt > 0.15f) BreakIce();
            float left = HealthAfter(amount);
            amount = Mathf.Min(amount, Health);   // a finishing blow only counts for the health that was left
            Health = left;
            HurtByGround = false;
            lastHitBy = attacker;

            direction.y = 0f;
            Flash();
            float hard = Shaken(amount);
            if (hard > 0f)
            {
                _knockVelocity = direction.normalized * (knockback * hard);
                _slowTimer = Mathf.Max(_slowTimer, hitSlowTime * hard);
            }
            if (attacker != null && attacker != this) attacker.LandedHit(amount, byUlti);
            Damaged?.Invoke(this, amount, true);

            if (Mods.thorns > 0f && attacker != null && attacker != this) attacker.Prick(amount * Mods.thorns);
            if (Health <= 0f) Die();
            else Stagger();
        }

        int _boltsLanded;
        float _boltAt = -10f;

        /// <summary>How many shots of this fighter's row have hit already. Called for every one that does (on the phone that decides it).</summary>
        public int CountRowHit()
        {
            if (Time.time - _boltAt > 2.2f) _boltsLanded = 0;
            _boltAt = Time.time;
            return _boltsLanded++;
        }

        /// <summary>A small tick of damage with no knockback (burning ground). False while on cooldown / invulnerable.</summary>
        public bool TryBurn(float amount, float interval, Fighter attacker)
        {
            if (!IsAlive || IsInvulnerable || _burnTimer > 0f) return false;
            _burnTimer = interval;
            HurtByGround = attacker == null;
            float left = HealthAfter(amount);
            amount = Mathf.Min(amount, Health);
            Health = left;
            Flash();
            Damaged?.Invoke(this, amount, false);
            if (Health <= 0f) Die();
            return true;
        }

        /// <summary>Thorns: a part of the own hit comes back. It doesn't push, and it never knocks anybody out.</summary>
        public void Prick(float amount)
        {
            if (!IsAlive || IsInvulnerable) return;
            if (isRemote)
            {
                if (NetGame.Online) NetGame.Session.OnLocalPrick(this, amount); // the phone that plays it knows how much is left
                return;
            }
            amount = Tenth(Mathf.Min(amount, Health - 1f));
            if (amount < 0.5f) return;
            Health -= amount;
            Flash();
            Damaged?.Invoke(this, amount, false);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayBurn(this, amount);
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

        /// <summary>Holds the fighter in place: no moving, no throwing (traps, and boxes that land on them).</summary>
        public void Stun(float seconds, bool trap = true) => Hold(seconds, trap, false);

        void Hold(float seconds, bool trap, bool ice)
        {
            if (!IsAlive || controlLocked || IsInvulnerable) return;
            StunnedByTrap = trap;
            _stunTimer = Mathf.Max(_stunTimer, seconds);
            if (!IsCharging)
            {
                // a beam that is being charged waits until he can move again, also one that was just let go
                bool back = Charges && IsBeamLocked && !BeamIsUlti;
                float charge = Charge01, held = _chargeHeld;
                CancelThrow();
                if (back)
                {
                    IsCharging = _goWhenFree = true;
                    Charge01 = charge;
                    _chargeHeld = held;
                }
            }
            _moveVelocity = Vector3.zero;
            // (in ice there are no stars, and he stays the way he was caught)
            if (stunEffect != null) stunEffect.SetActive(!ice && !_frozen);
            if (animator != null && !ice && !_frozen)
            {
                animator.CrossFadeInFixedTime("Dizzy", 0.08f, 0, 0f);
                animator.CrossFadeInFixedTime("Empty", 0.05f, 1, 0f);
            }
            Punch(0.22f, 0.3f);
            Stunned?.Invoke(this);
        }

        // ---- a block of ice (Frost's ulti)

        /// <summary>After the ice is gone nobody is frozen again for this long.</summary>
        const float FreezePause = 1.5f;
        bool _frozen;
        float _frozenAt, _freezeAgain;
        IceBlock _ice;

        /// <summary>In a block of ice: no moving and no throwing until it melts, or until the next hit breaks it.</summary>
        public bool IsFrozen => _frozen;

        /// <summary>Puts the fighter into a block of ice for so many seconds; the next hit breaks it. False when he can't be frozen right now.</summary>
        public bool Freeze(float seconds)
        {
            if (seconds <= 0f || _frozen || !IsAlive || controlLocked || IsInvulnerable || Time.time < _freezeAgain) return false;
            Hold(seconds, false, true);
            _frozen = true;
            _frozenAt = Time.time;
            _ice = IceBlock.Around(this, _stunTimer);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayFreeze(this);
            return true;
        }

        /// <summary>A hit: the ice bursts and he is free again.</summary>
        void BreakIce()
        {
            if (!_frozen) return;
            Thaw(true);
            EndStun();
        }

        void Thaw(bool broken)
        {
            if (!_frozen) return;
            _frozen = false;
            _freezeAgain = Time.time + FreezePause;
            if (animator != null) animator.speed = 1f;
            if (_ice != null) _ice.Go(broken);
            _ice = null;
        }

        void EndStun()
        {
            Thaw(false);
            _stunTimer = 0f;
            if (stunEffect != null) stunEffect.SetActive(false);
            if (IsAlive && animator != null) animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
            if (IsAlive && animator != null && IsCharging) animator.CrossFadeInFixedTime("Throw", 0.08f, 1, 0.12f);    // the arm goes back again: he is still charging
        }

        void Die()
        {
            if (rises || secondWind > 0f)
            {
                Health = Mathf.Max(1f, maxHealth * (rises ? 1f : secondWind));
                secondWind = 0f;
                if (!rises) ComeBack();
                Rose?.Invoke(this);
                return;
            }
            CancelThrow();
            Thaw(true);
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

        /// <summary>Beaten, but not out (REVIVE): he is gone for a moment and drops out of the sky where he stood. Until then, and a little longer, nothing can hurt him.</summary>
        void ComeBack()
        {
            CancelThrow();
            if (_stunTimer > 0f) EndStun();
            _moveVelocity = _knockVelocity = _drag = Vector3.zero;
            _dropTimer = DropShadowTime + DropFallTime;
            _invulnTimer = _dropTimer + 1.2f;
            if (visual != null) visual.localPosition = _visualRest + Vector3.up * 90f;
            if (GameFeel.Instance == null) return;
            GameFeel.Instance.PlayGone(this);
            SkyShadow.Show(transform.position, 2.4f, GameFeel.Instance.ColorOf(team), _dropTimer);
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
            Thaw(false);
            _freezeAgain = 0f;
            SetFlash(false);
            SetRenderersVisible(true);
            foreach (var r in _vanished) if (r != null) r.enabled = true;
            _vanished.Clear();
            _dropTimer = 0f;
            if (visual != null)
            {
                for (int i = 0; i < Bonus.Count; i++) _bonusLeft[i] = 0f;
                Grow(99f);
                visual.localScale = _visualBaseScale;
                visual.localPosition = _visualRest;
            }
            if (stunEffect != null) stunEffect.SetActive(false);

            swell = might = armour = 1f;
            chained = false;
            secondWind = 0f;
            bubbles = 0;
            _bubbleAt = -10f;
            lastHitBy = null;
            Health = maxHealth;
            Ammo = maxAmmo;
            IsWindingUp = IsRooted = false;
            StopCharge();
            controlLocked = false;
            MoveInput = Vector2.zero;
            AimOverride = null;
            _moveVelocity = _knockVelocity = _drag = Vector3.zero;
            Velocity = Vector3.zero;
            _fireTimer = _slowTimer = _throwFaceTimer = _stunTimer = _invulnTimer = _burnTimer = _chillTimer = 0f;
            _hasNetState = false;
            _bolts.Clear();
            for (int i = 0; i < Bonus.Count; i++) _bonusLeft[i] = 0f;
            _throwsMade = Heat = 0;
            _heatAt = -1f;
            _toldThree = false;

            position.y = 0f;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(Arena.Forward(team)));
            if (animator != null && animator.isActiveAndEnabled)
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

        /// <summary>The body is gone (out for good in 2v2). The next Respawn or round brings it back.</summary>
        public void Vanish()
        {
            if (IsAlive) return;
            _invulnTimer = 0f;
            if (stunEffect != null) stunEffect.SetActive(false);
            SetRenderersVisible(false);
            // the ring and whatever else is on the ground under the fighter
            foreach (var r in GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled) continue;
                r.enabled = false;
                _vanished.Add(r);
            }
        }
        readonly List<Renderer> _vanished = new List<Renderer>();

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

        float DamageScale => (HasBonus(BonusType.Damage) ? damageBonusMultiplier : 1f) * might * (Raging ? 1f + Mods.rage : 1f) * (1f + Mods.heat * Heat);

        // ---- Arena mode: what makes him hit harder in the middle of a fight (Perks)

        /// <summary>At half his health or below, with something that makes him angry then.</summary>
        public bool Raging => Mods.rage > 0f && IsAlive && Health <= maxHealth * 0.5f;
        /// <summary>His hits that landed since the fight began, as far as they count: every one makes him stronger with the right card.</summary>
        public int Heat { get; private set; }
        public const int MostHeat = 5;
        float _heatAt = -1f;
        /// <summary>From there on, and up to there: metres to the victim for the most a shot from afar can do.</summary>
        const float FarFrom = 6f, FarTo = 12f;

        /// <summary>What a direct hit of his does to this victim, times the damage of the shot: more to somebody who is stunned, and to somebody who stands far away.</summary>
        public float Against(Fighter victim, BoostMods with)
        {
            float more = victim.IsStunned ? with.stunDamage : 1f;
            if (with.far <= 0f) return more;
            Vector3 way = victim.transform.position - transform.position;
            way.y = 0f;
            return more * (1f + with.far * Mathf.InverseLerp(FarFrom, FarTo, way.magnitude));
        }

        /// <summary>How big the body is right now: boosts, and the bonuses that make it giant or tiny.</summary>
        public float BodySize => Mods.size * _grown;
        float _grown = 1f;

        /// <summary>Grows into a giant, shrinks, or goes back to normal.</summary>
        void Grow(float dt)
        {
            float want = (HasBonus(BonusType.Giant) ? giantSize : 1f) * (HasBonus(BonusType.Tiny) ? tinySize : 1f) * swell;
            if (Mathf.Approximately(_grown, want) || _baseHitRadius <= 0f) return;
            _grown = Mathf.MoveTowards(_grown, want, dt * 2.4f);
            hitRadius = _baseHitRadius * BodySize;
            _visualBaseScale = _modelScale * BodySize;
            if (visual != null && _punchRoutine == null) visual.localScale = _visualBaseScale;
        }

        /// <summary>What a hit of this much really does to this fighter: a giant only feels a part of it.</summary>
        public float Hurt(float amount)
        {
            float part = (HasBonus(BonusType.Giant) ? giantToughness : 1f) * armour;
            return part < 1f ? Tenth(amount * part) : amount;
        }

        public float BonusDuration(BonusType type) => Mods.boostTime * PlainDuration(type);

        float PlainDuration(BonusType type)
        {
            switch (type)
            {
                case BonusType.DoubleThrow: return doubleThrowDuration;
                case BonusType.RapidFire: return rapidFireDuration;
                case BonusType.Heal: return 0f; // at once, see Heal
                case BonusType.TripleShot: return tripleShotDuration;
                case BonusType.Special: return specialDuration;
                case BonusType.Damage: return damageBonusDuration;
                case BonusType.Giant: return giantDuration;
                case BonusType.Tiny: return tinyDuration;
                default: return speedDuration;
            }
        }

        /// <summary>Starts (or restarts) a timed bonus.</summary>
        public void ApplyBonus(BonusType type)
        {
            if (!IsAlive) return;
            if (type == BonusType.Heal) { Heal(healOnBreak * HealScale); return; }
            int i = (int)type;
            _bonusLeft[i] = _bonusTotal[i] = BonusDuration(type);
        }

        /// <summary>A bonus that stays until the fight is over (Arena mode).</summary>
        public void HoldBonus(BonusType type) => _bonusLeft[(int)type] = _bonusTotal[(int)type] = 100000f;

        void TickBonuses(float dt)
        {
            for (int i = 0; i < Bonus.Count; i++)
                if (_bonusLeft[i] > 0f) _bonusLeft[i] -= dt;
        }

        /// <summary>Healing and lava are meant for 100 health: heroes with more get the same share of it.</summary>
        public float HealScale => maxHealth * 0.01f;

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
                _renderers[i].sharedMaterials = on && flashMaterial != null ? _flashMaterials[i] : _ghostMaterials != null ? _ghostMaterials[i] : _originalMaterials[i];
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
