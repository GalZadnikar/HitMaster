using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A patch of ground left by a shot: fire (small ticks of damage) or ice (slows). It only affects fighters
    /// of the other team.
    /// </summary>
    public class FirePatch : MonoBehaviour
    {
        public static readonly List<FirePatch> All = new List<FirePatch>();

        public float radius = 0.85f;
        public float duration = 3.2f;
        public float tickDamage = 5f;
        [Tooltip("A fighter can't be burned more often than this, however many patches it stands in.")]
        public float tickInterval = 0.5f;
        [Tooltip("Ice: movement speed multiplier while standing on it (1 = no slow).")]
        [Range(0.2f, 1f)] public float slowMultiplier = 1f;
        [Tooltip("Ice: how long the slow lasts after stepping off.")]
        public float slowTime = 0.5f;
        public ParticleSystem flames;
        public Transform glow;

        /// <summary>So many normal fires of one thrower burn at the same time. With one more the oldest goes out. (The ulti's fire doesn't count.)</summary>
        const int MostFires = 2;

        public Fighter Owner { get; private set; }
        public bool Burning => !_ending;
        bool _fromUlti;

        /// <summary>This thrower's next fire is about to start.</summary>
        public static void MakeRoom(Fighter owner)
        {
            FirePatch oldest = null;
            int burning = 0;
            foreach (var patch in All)
            {
                if (patch.Owner != owner || patch._fromUlti || patch._ice || !patch.Burning) continue;
                burning++;
                if (oldest == null || patch._age > oldest._age) oldest = patch;
            }
            if (burning >= MostFires + (owner != null ? owner.Mods.moreFires : 0)) oldest._age = Mathf.Max(oldest._age, oldest.duration - 0.25f);
        }

        float _age;
        bool _ending;
        Vector3 _glowScale = Vector3.one;

        FirePatch _previous, _next;
        bool _ice;

        // Keep individual slow zones and timers, but draw one ribbon from the oldest live zone.
        public void JoinIce(FirePatch previous, Vector3 direction)
        {
            _ice = true;
            transform.rotation = Quaternion.LookRotation(direction);
            _previous = previous;
            if (previous != null) previous._next = this;
        }

        void LateUpdate()
        {
            if (!_ice || glow == null) return;
            bool head = Burning && (_previous == null || !_previous.Burning);
            glow.gameObject.SetActive(head);
            if (!head) return;
            var end = this;
            while (end._next != null && end._next.Burning) end = end._next;
            float length = Vector3.Distance(transform.position, end.transform.position);
            glow.position = (transform.position + end.transform.position) * .5f + Vector3.up * .02f;
            float fade = Mathf.Clamp01((end.duration - end._age) / .32f);
            glow.localScale = new Vector3(_glowScale.x * fade,
                _glowScale.y + length / transform.lossyScale.z, 1);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(Fighter owner, bool power, float sizeScale = 1f, bool ulti = false)
        {
            Owner = owner;
            _fromUlti = ulti;
            var mods = owner.Mods;
            sizeScale *= mods.patchSize;
            duration *= mods.patchTime;
            tickDamage *= owner.PowerScale * mods.burn * (ulti ? owner.ultiDamageMultiplier : 1f);
            if (slowMultiplier < 1f) slowMultiplier *= mods.iceSpeed;
            if (sizeScale != 1f)
            {
                radius *= sizeScale;
                transform.localScale *= sizeScale;
            }
            if (power)
            {
                radius *= 1.5f;
                duration *= 1.6f;
                transform.localScale *= 1.5f;
            }
            if (glow != null) _glowScale = glow.localScale;
        }

        void Update()
        {
            _age += Time.deltaTime;
            float left = duration - _age;
            if (!_ice && glow != null) glow.localScale = _glowScale * (Mathf.Clamp01(_age / 0.15f) * Mathf.Clamp01(left / 0.4f));

            if (left <= 0f)
            {
                if (_ending) return;
                _ending = true;
                if (flames != null) flames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(gameObject, 0.8f);
                return;
            }
            if (Owner == null) return;

            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                // each phone only burns the fighters it controls; the other phone reports its own
                if (f.team == Owner.team || f.isRemote || !f.IsAlive) continue;
                Vector3 o = f.transform.position - transform.position;
                o.y = 0f;
                if (o.sqrMagnitude > (radius + 0.25f) * (radius + 0.25f)) continue;
                if (slowMultiplier < 1f && f.Chill(slowMultiplier, slowTime) && GameFeel.Instance != null)
                    GameFeel.Instance.PlayChill(f);
                float damage = f.Hurt(tickDamage);
                if (damage <= 0f || !f.TryBurn(damage, tickInterval, Owner)) continue;

                if (GameFeel.Instance != null) GameFeel.Instance.PlayBurn(f, damage);
                if (NetGame.Online) NetGame.Session.OnLocalHit(Owner, 0, f, damage, Vector3.zero, f.Health, true);
            }
        }

        public static void ClearAll()
        {
            for (int i = All.Count - 1; i >= 0; i--)
                if (All[i] != null) Destroy(All[i].gameObject);
        }
    }
}
