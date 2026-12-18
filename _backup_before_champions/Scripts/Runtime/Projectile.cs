using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Straight-line skillshot. No physics: it sweeps a circle on the ground plane against
    /// the opposing fighters every frame, so it can never tunnel through a target.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public static readonly List<Projectile> Active = new List<Projectile>();

        [Header("Setup")]
        public Transform spinVisual;
        public TrailRenderer trail;
        public ParticleSystem sparkles;

        [Header("Tuning")]
        public float radius = 0.35f;
        public float spinSpeed = 1100f;
        [Tooltip("A miss that passes closer than this (beyond the hit radius) counts as a dodge.")]
        public float nearMissDistance = 0.9f;
        [Tooltip("Multiplayer: when this reaches the other player, it waits this long (hidden) for their phone to confirm the hit.")]
        public float confirmWait = 0.3f;

        /// <summary>Id shared by both phones in a multiplayer match (unique per thrower).</summary>
        [System.NonSerialized] public int NetId;

        public Fighter Owner { get; private set; }
        public Vector3 Direction { get; private set; }
        public float Speed { get; private set; }
        public float Range => _range;
        public float Damage => _damage;

        float _range, _damage, _travelled;
        float _hold;
        bool _done;
        readonly HashSet<Fighter> _passed = new HashSet<Fighter>();

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        public void Launch(Fighter owner, Vector3 direction, float speed, float range, float damage)
        {
            Owner = owner;
            Direction = direction.normalized;
            Speed = speed;
            _range = range;
            _damage = damage;
            transform.rotation = Quaternion.LookRotation(Direction);
        }

        /// <summary>Moves the projectile ahead along its path (used to make up for network delay).</summary>
        public void Advance(float seconds)
        {
            if (seconds <= 0f) return;
            float distance = Mathf.Min(Speed * seconds, _range * 0.5f);
            transform.position += Direction * distance;
            _travelled += distance;
        }

        void Update()
        {
            if (_done || Owner == null) return;
            if (_hold > 0f)
            {
                // waiting for the other phone to say whether this hit
                _hold -= Time.unscaledDeltaTime;
                if (_hold > 0f) return;
                SetVisible(true);
            }
            float step = Speed * Time.deltaTime;
            if (step <= 0f) return;

            Vector3 from = transform.position;
            Vector3 to = from + Direction * step;
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            var dir2 = new Vector2(Direction.x, Direction.z);

            for (int i = 0; i < BonusBox.All.Count; i++)
            {
                var box = BonusBox.All[i];
                var c = new Vector2(box.transform.position.x, box.transform.position.z);
                float t = Mathf.Clamp01(Vector2.Dot(c - a, b - a) / Mathf.Max(0.0001f, (b - a).sqrMagnitude));
                Vector2 closest = a + (b - a) * t;
                if ((c - closest).sqrMagnitude > (radius + box.radius) * (radius + box.radius)) continue;

                var point = new Vector3(closest.x, from.y, closest.y);
                transform.position = point;
                if (NetGame.Online)
                {
                    // both phones show the impact; only the thrower's phone reports the damage (to the host)
                    box.PlayHitEffect(Owner, Direction, point);
                    if (!Owner.isRemote) NetGame.Session.OnLocalShotHitBox(box, _damage);
                }
                else
                {
                    box.TakeHit(_damage, Owner, Direction, point);
                }
                Despawn();
                return;
            }

            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f.team == Owner.team || !f.IsAlive) continue;

                var c = new Vector2(f.transform.position.x, f.transform.position.z);
                float t = Mathf.Clamp01(Vector2.Dot(c - a, b - a) / Mathf.Max(0.0001f, (b - a).sqrMagnitude));
                Vector2 closest = a + (b - a) * t;
                if ((c - closest).sqrMagnitude <= (radius + f.hitRadius) * (radius + f.hitRadius))
                {
                    if (f.isRemote)
                    {
                        // the other player's phone decides whether they were hit: hide and wait for its answer
                        if (_passed.Add(f))
                        {
                            transform.position = new Vector3(closest.x, from.y, closest.y);
                            _hold = confirmWait;
                            SetVisible(false);
                            return;
                        }
                        continue;
                    }
                    Hit(f, new Vector3(closest.x, from.y, closest.y));
                    return;
                }

                // flew past without touching: was it close enough to call it a dodge?
                if (!_passed.Contains(f) && Vector2.Dot(c - b, dir2) < 0f)
                {
                    _passed.Add(f);
                    float lateral = Mathf.Abs(dir2.x * (c.y - a.y) - dir2.y * (c.x - a.x));
                    if (lateral < radius + f.hitRadius + nearMissDistance && GameFeel.Instance != null)
                        GameFeel.Instance.PlayNearMiss(f);
                }
            }

            transform.position = to;
            _travelled += step;
            if (spinVisual != null) spinVisual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);

            bool outside = Arena.Instance != null && !Arena.Instance.Contains(to, 0.4f);
            if (_travelled >= _range || outside) Expire();
        }

        void Hit(Fighter victim, Vector3 point)
        {
            transform.position = point;
            // tell the thrower's phone first, so the hit arrives before any round-over message it causes
            if (NetGame.Online) NetGame.Session.OnLocalPlayerHit(this, victim, Mathf.Max(0f, victim.Health - _damage), point);
            victim.TakeHit(_damage, Direction, Owner);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayHit(victim, Owner, point, Direction, _damage);
            Despawn();
        }

        /// <summary>The other phone confirmed that this projectile hit its player.</summary>
        public void ConfirmHit(Fighter victim)
        {
            if (_done) return;
            if (GameFeel.Instance != null) GameFeel.Instance.PlayHit(victim, Owner, transform.position, Direction, _damage);
            Despawn();
        }

        void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (!(r is TrailRenderer)) r.enabled = visible;
            if (trail != null) trail.emitting = visible;
        }

        void Expire()
        {
            if (GameFeel.Instance != null)
            {
                bool water = Arena.Instance != null && Arena.Instance.IsOverWater(transform.position);
                GameFeel.Instance.PlayMiss(transform.position, water);
            }
            Despawn();
        }

        public void Despawn()
        {
            if (_done) return;
            _done = true;

            // let the trail and sparkles fade out on their own instead of popping
            if (trail != null)
            {
                trail.transform.SetParent(transform.parent, true);
                trail.autodestruct = true;
            }
            if (sparkles != null)
            {
                sparkles.transform.SetParent(transform.parent, true);
                sparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(sparkles.gameObject, 1f);
            }
            Destroy(gameObject);
        }
    }
}
