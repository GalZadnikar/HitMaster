using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A box with health that appears on an island. Anyone's projectile damages it (it also blocks the shot);
    /// whoever lands the final hit gets the bonus it carries.
    /// </summary>
    public class BonusBox : MonoBehaviour
    {
        public static readonly List<BonusBox> All = new List<BonusBox>();

        [Header("Setup")]
        public Renderer body;
        public Transform visual;

        [Header("Tuning")]
        public float maxHealth = 50f;
        [Tooltip("Size on the ground for projectiles and for blocking fighters.")]
        public float radius = 0.6f;
        [Tooltip("Seconds before an untouched box disappears.")]
        public float lifetime = 14f;
        public float spinSpeed = 25f;

        /// <summary>Id shared by both phones in a multiplayer match.</summary>
        [System.NonSerialized] public int NetId;

        public BonusType Type { get; private set; }
        public Team Island { get; private set; }
        public float Health { get; private set; }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        MaterialPropertyBlock _mpb;
        Color _color;
        WorldTag _tag;
        float _age, _flash, _punch;
        bool _gone;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(BonusType type, Team island)
        {
            Type = type;
            Island = island;
            Health = maxHealth;
            _color = Bonus.Color(type);
            _mpb = new MaterialPropertyBlock();
            ApplyColor(_color);
            if (visual != null) visual.localScale = Vector3.zero;
            if (GameFeel.Instance != null)
            {
                _tag = GameFeel.Instance.CreateTag(transform, Bonus.Label(type), _color, new Vector3(0f, 1.7f, 0f));
                if (_tag != null) _tag.ShowBonus(type);
                GameFeel.Instance.PlayItemSpawn(transform.position);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_flash > 0f)
            {
                _flash -= Time.unscaledDeltaTime;
                if (_flash <= 0f) ApplyColor(_color);
            }
            if (_punch > 0f) _punch = Mathf.Max(0f, _punch - dt * 4f);

            if (visual != null)
            {
                // pop in, wobble when hit, blink away near the end of its life
                float pop = Mathf.Clamp01(_age / 0.25f);
                float scale = pop < 1f ? Mathf.Lerp(0f, 1.2f, pop) : Mathf.Lerp(1.2f, 1f, Mathf.Clamp01((_age - 0.25f) / 0.12f));
                float squash = Mathf.Sin(_punch * Mathf.PI * 3f) * _punch * 0.3f;
                visual.localScale = new Vector3(scale * (1f + squash), scale * (1f - squash), scale * (1f + squash));
                visual.Rotate(0f, spinSpeed * dt, 0f, Space.World);

                float left = lifetime - _age;
                if (body != null) body.enabled = left > 2.5f || Mathf.Repeat(left * 5f, 1f) > 0.35f;
            }

            if (_age >= lifetime) Remove(true);
        }

        /// <summary>Single player: damage, feedback, and the bonus for whoever breaks it.</summary>
        public void TakeHit(float amount, Fighter attacker, Vector3 direction, Vector3 point)
        {
            if (_gone) return;
            bool destroyed = ApplyDamage(amount);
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
            if (_tag != null) _tag.SetFill(Health / maxHealth);
        }

        /// <summary>The box breaks: the winner gets the bonus.</summary>
        public void Break(Fighter winner, bool withBurst = true)
        {
            if (_gone) return;
            if (withBurst && GameFeel.Instance != null) GameFeel.Instance.PlayBoxBreak(this);
            GiveBonus(winner, Type);
            Remove(false);
        }

        public static void GiveBonus(Fighter winner, BonusType type)
        {
            if (winner == null || !winner.IsAlive) return;
            winner.ApplyBonus(type);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayBonus(winner, type);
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
            Destroy(gameObject);
        }

        void ApplyColor(Color color)
        {
            if (body == null) return;
            body.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetColor(EmissionColorId, color * 0.45f);
            body.SetPropertyBlock(_mpb);
        }
    }
}
