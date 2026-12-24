using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A box with health that falls onto an island and carries a bonus for the champion of THAT island. First only its
    /// shadow is there (SkyShadow); whoever stands under it when it lands is pushed away and stunned.
    /// Anyone's projectile damages it (it also blocks the shot). If the island's own fighter breaks it, they get
    /// the bonus; if the other player breaks it, nobody does - the bonus is denied.
    /// </summary>
    public class BonusBox : MonoBehaviour
    {
        /// <summary>Boxes on the ground: only these can be hit, picked and bumped into.</summary>
        public static readonly List<BonusBox> All = new List<BonusBox>();
        /// <summary>Boxes that are still in the air (their shadow is on the ground).</summary>
        public static readonly List<BonusBox> Incoming = new List<BonusBox>();

        [Header("Setup")]
        public Renderer body;
        public Transform visual;

        [Header("Tuning")]
        public float maxHealth = 50f;
        [Tooltip("Size on the ground for projectiles and for blocking fighters.")]
        public float radius = 0.6f;
        [Tooltip("Seconds before an untouched box disappears.")]
        public float lifetime = 14f;
        public float spinSpeed = 16f;
        [Tooltip("It never lies quite still: up and down by this much.")]
        public float bob = 0.045f;

        [Header("Falling in")]
        [Tooltip("Seconds only the shadow is there: time to step aside.")]
        public float warning = 0.8f;
        public float fallTime = 0.34f;
        public float dropHeight = 14f;
        [Tooltip("Whoever stands this close to the middle when it lands is hit.")]
        public float crushRadius = 1f;
        [Tooltip("Seconds of stun, and how hard the fighter is pushed away.")]
        public float crushStun = 1.3f, crushPush = 21f;
        [Tooltip("Ring around the shadow. Not the bonus's own colour: green would look like a good place to stand.")]
        public Color warningColor = new Color(1f, 0.74f, 0.18f);

        [Header("Blockers (beach): no bonus, they stay until somebody breaks them")]
        [Tooltip("The different things that can fall down.")]
        public GameObject[] looks = new GameObject[0];
        [Tooltip("Colour of the pieces when one breaks.")]
        public Color[] lookColors = new Color[0];

        /// <summary>Types from here on are not a bonus but a thing that is in the way; what it looks like is in the number.</summary>
        const int FirstBlocker = 100;
        public static BonusType BlockerType(int look) => (BonusType)(FirstBlocker + look);
        static bool IsBlocker(BonusType type) => (int)type >= FirstBlocker;
        /// <summary>A stone on the beach: it only takes away room, and blocks shots.</summary>
        public bool Blocker => IsBlocker(Type);
        int Look => Mathf.Clamp((int)Type - FirstBlocker, 0, Mathf.Max(0, looks.Length - 1));
        /// <summary>Colour of its effects.</summary>
        public Color Tint => !Blocker ? _color : lookColors.Length > Look ? lookColors[Look] : Color.white;

        /// <summary>Id shared by both phones in a multiplayer match.</summary>
        [System.NonSerialized] public int NetId;

        public BonusType Type { get; private set; }
        public Team Island { get; private set; }
        public float Health { get; private set; }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor"), FlashId = Shader.PropertyToID("_Flash");

        MaterialPropertyBlock _mpb;
        Color _color, _deep;
        int _sign;
        ChampionDef _displayOwner;
        WorldTag _tag;
        float _age, _flash, _punch, _air;
        bool _gone;
        SkyShadow _shadow;

        /// <summary>On the ground.</summary>
        public bool Landed { get; private set; }
        public float TimeToLand => Landed ? 0f : _air;
        /// <summary>Blocks fighters. Not in the very first moment, so whoever was hit slides out from under it.</summary>
        public bool Solid => Landed && _age > 0.22f;

        void OnEnable() { if (Landed) All.Add(this); else Incoming.Add(this); }
        void OnDisable() { All.Remove(this); Incoming.Remove(this); }

        public static BonusBox Find(int id)
        {
            foreach (var b in All) if (b.NetId == id) return b;
            foreach (var b in Incoming) if (b.NetId == id) return b;
            return null;
        }

        public void Init(BonusType type, Team island)
        {
            Type = type;
            Island = island;
            Health = maxHealth;
            _displayOwner = Blocker ? null : OwnerChampion(island, transform.position);
            _color = Blocker ? Tint : Bonus.Color(Type);
            if (Blocker)
            {
                for (int i = 0; i < looks.Length; i++) looks[i].SetActive(i == Look);
                if (looks.Length > 0) body = looks[Look].GetComponentInChildren<Renderer>(true);
            }

            if (visual != null) visual.gameObject.SetActive(false);
            _air = warning + fallTime;
            _shadow = SkyShadow.Show(transform.position, 2.1f, warningColor, _air);
            RefreshBadge();
        }

        void Fall(float dt)
        {
            _air -= dt;
            if (visual != null && _air < fallTime)
            {
                float k = Mathf.Clamp01(1f - _air / Mathf.Max(0.01f, fallTime));
                visual.gameObject.SetActive(true);
                visual.localPosition = Vector3.up * (dropHeight * (1f - k * k));
                visual.localScale = new Vector3(0.9f, 1.18f, 0.9f);
                visual.Rotate(0f, 260f * dt, 0f, Space.World);
            }
            if (_air <= 0f) Land();
        }

        void Land()
        {
            Landed = true;
            Incoming.Remove(this);
            All.Add(this);
            _age = 0f;
            _punch = 1f;
            if (visual != null)
            {
                visual.gameObject.SetActive(true);
                visual.localPosition = Vector3.zero;
                if (Blocker) visual.localRotation = Quaternion.identity;
            }
            if (Blocker)
            {
                if (GameFeel.Instance != null) GameFeel.Instance.PlayBlockerLanding(transform.position);
            }
            else if (GameFeel.Instance != null) GameFeel.Instance.PlayBoxLanding(transform.position, _color);
            RefreshBadge();
            Crush();
        }

        /// <summary>Whoever stood under it. In multiplayer each phone checks the fighters it plays and tells the others.</summary>
        void Crush()
        {
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (!f.IsAlive || f.controlLocked || f.isRemote || f.IsInvulnerable) continue;
                Vector3 away = f.transform.position - transform.position;
                away.y = 0f;
                if (away.magnitude > crushRadius) continue;
                // right under it: towards the middle of the island, where there is room
                if (away.sqrMagnitude < 0.01f) away = f.Home - transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.right;
                f.Shove(away.normalized * crushPush);
                f.Stun(crushStun, false);
                if (GameFeel.Instance != null) GameFeel.Instance.PlayCrush(f, transform.position);
                if (NetGame.Online) NetGame.Session.OnLocalBoxCrush(this, f);
            }
        }

        // An existing box can outlive a respawn. Show the reward Resolve will actually grant.
        void RefreshBadge()
        {
            if (Blocker) { if (_flash <= 0f) ApplyColor(_color); return; }
            BonusType reward = _displayOwner != null && !_displayOwner.Allows(Type) ? BonusType.Special : Type;
            _color = PowerCube.ColorOf(reward, _displayOwner);
            _deep = PowerCube.DeepOf(reward, _displayOwner);
            _sign = PowerCube.SignOf(reward, _displayOwner);
            if (_tag != null) _tag.OnlyBar(_color);
            if (_flash <= 0f) ApplyColor(_color);
        }

        void Update()
        {
            var owner = Blocker ? null : OwnerChampion(Island, transform.position);
            if (_displayOwner != owner)
            {
                _displayOwner = owner;
                RefreshBadge();
            }
            float dt = Time.deltaTime;
            if (!Landed)
            {
                Fall(dt);
                return;
            }
            _age += dt;
            if (_flash > 0f)
            {
                _flash -= Time.unscaledDeltaTime;
                if (_flash <= 0f) ApplyColor(_color);
            }
            if (_punch > 0f) _punch = Mathf.Max(0f, _punch - dt * 4f);

            if (visual != null)
            {
                // flat from the landing, wobble when hit, blink away near the end of its life
                float squash = Mathf.Sin(_punch * Mathf.PI * 3f) * _punch * 0.3f + 0.45f * Mathf.Pow(Mathf.Clamp01(1f - _age / 0.16f), 2f);
                visual.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
                if (Blocker) return;    // it stays where and as it is
                visual.Rotate(0f, spinSpeed * dt, 0f, Space.World);
                visual.localPosition = Vector3.up * (bob * Mathf.Sin(_age * 2.4f) * Mathf.Clamp01(_age - 0.3f));

                float left = lifetime - _age;
                if (body != null) body.enabled = left > 2.5f || Mathf.Repeat(left * 5f, 1f) > 0.35f;
            }

            if (_age >= lifetime && !Blocker) Remove(true);
        }

        /// <summary>Single player: damage, feedback, and the bonus for whoever breaks it.</summary>
        public void TakeHit(float amount, Fighter attacker, Vector3 direction, Vector3 point)
        {
            if (_gone) return;
            float before = Health;
            bool destroyed = ApplyDamage(amount);
            HealFor(attacker, before - Health);
            Wobble();
            if (GameFeel.Instance != null) GameFeel.Instance.PlayBoxHit(this, attacker, point, direction, destroyed);
            if (destroyed) Break(attacker, false);
        }

        /// <summary>Multiplayer: the impact without any damage (damage is decided by the host).</summary>
        public void PlayHitEffect(Fighter attacker, Vector3 direction, Vector3 point)
        {
            if (_gone) return;
            Wobble();
            if (GameFeel.Instance != null) GameFeel.Instance.PlayBoxHit(this, attacker, point, direction, false);
        }

        /// <summary>
        /// A heal box gives some of it with every hit: 'removed' = health this hit took off the box. Only for the fighters of
        /// its own island, like every bonus; the rest comes when it breaks.
        /// </summary>
        public void HealFor(Fighter hitter, float removed)
        {
            if (Type != BonusType.Heal || removed <= 0f || hitter == null || hitter.team != Island) return;
            if (hitter.Champion != null && !hitter.Champion.Allows(BonusType.Heal)) return;
            float got = hitter.Heal(removed * hitter.healPerBoxDamage * hitter.HealScale);
            if (got > 0f && GameFeel.Instance != null) GameFeel.Instance.PlayHeal(hitter, got, false, transform.position);
        }

        /// <summary>Takes health off. True when that breaks the box (it is not removed yet).</summary>
        public bool ApplyDamage(float amount)
        {
            if (_gone) return false;
            SetHealth(Health - amount);
            return Health <= 0f;
        }

        public void SetHealth(float value)
        {
            Health = Mathf.Clamp(value, 0f, maxHealth);
            // its bar shows once somebody works on it
            if (Landed && _tag == null && Health < maxHealth && Health > 0f && GameFeel.Instance != null)
            {
                var color = Blocker ? new Color(1f, 0.85f, 0.35f) : _color;
                _tag = GameFeel.Instance.CreateTag(transform, "", color, new Vector3(0f, Blocker ? 1.75f : 1.95f, 0f));
                if (_tag != null) _tag.OnlyBar(color);
            }
            if (_tag != null) _tag.SetFill(Health / maxHealth);
            if (!Blocker) ApplyColor(_color); // more cracks
        }

        /// <summary>The box breaks: bonus for the island's own fighter, a deny when the other player broke it.</summary>
        public void Break(Fighter breaker, bool withBurst = true)
        {
            if (_gone) return;
            if (withBurst && GameFeel.Instance != null) GameFeel.Instance.PlayBoxBreak(this);
            Resolve(breaker, Island, Type, transform.position);
            Remove(false);
        }

        /// <summary>What breaking a box means, without needing the box itself (the other phone may have lost it already).</summary>
        public static void Resolve(Fighter breaker, Team island, BonusType type, Vector3 position)
        {
            if (breaker == null || IsBlocker(type)) return;
            if (breaker.team == island)
            {
                GiveBonus(breaker, type);
                return;
            }
            if (GameFeel.Instance != null) GameFeel.Instance.PlayDeny(position, breaker);
            if (MatchStats.Instance != null) MatchStats.Instance.AddDeny(breaker.team);
        }

        public static void GiveBonus(Fighter winner, BonusType type)
        {
            if (winner == null || !winner.IsAlive) return;
            // a box left over from before a champion switch may carry something this champion can't use
            if (winner.Champion != null && !winner.Champion.Allows(type)) type = BonusType.Special;
            if (type == BonusType.Heal)
            {
                float got = winner.Heal(winner.healOnBreak * winner.HealScale);
                if (GameFeel.Instance != null) GameFeel.Instance.PlayHeal(winner, got, true, winner.transform.position);
                if (MatchStats.Instance != null) MatchStats.Instance.AddBooster(winner.team);
                return;
            }
            winner.ApplyBonus(type);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayBonus(winner, type);
            if (MatchStats.Instance != null) MatchStats.Instance.AddBooster(winner.team);
        }

        static ChampionDef OwnerChampion(Team island, Vector3 at)
        {
            var arena = Arena.At(at);
            for (int i = 0; i < Fighter.All.Count; i++)
                if (Fighter.All[i].team == island && (arena == null || arena.Has(Fighter.All[i].transform.position))) return Fighter.All[i].Champion;
            return null;
        }

        void Wobble()
        {
            _flash = 0.08f;
            _punch = 1f;
            ApplyColor(Color.white);
        }

        /// <summary>Takes the box away. With a puff when it simply timed out.</summary>
        public void Remove(bool puff)
        {
            if (_gone) return;
            _gone = true;
            if (puff && GameFeel.Instance != null) GameFeel.Instance.PlayItemSpawn(transform.position);
            if (_tag != null) Destroy(_tag.gameObject);
            if (_shadow != null) Destroy(_shadow.gameObject);
            Destroy(gameObject);
        }

        void ApplyColor(Color color)
        {
            if (body == null) return;
            _mpb ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(_mpb);
            if (!Blocker)
            {
                PowerCube.Dress(_mpb, _color, _deep, _sign, 1f - Health / Mathf.Max(1f, maxHealth), _flash > 0f ? 1f : 0f, true);
                body.SetPropertyBlock(_mpb);
                return;
            }
            _mpb.SetFloat(FlashId, _flash > 0f ? 0.75f : 0f);   // blockers are painted, they only light up
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetColor(EmissionColorId, color * 0.45f);
            body.SetPropertyBlock(_mpb);
        }
    }
}
