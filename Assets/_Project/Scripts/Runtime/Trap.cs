using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Appears on an island, arms itself after a short warning, and stuns the first fighter who steps on it.
    /// </summary>
    public class Trap : MonoBehaviour
    {
        public static readonly List<Trap> All = new List<Trap>();

        [Header("Setup")]
        public Transform visual;
        [Tooltip("Pop up when the trap becomes dangerous.")]
        public Transform spikes;

        [Header("Tuning")]
        public float radius = 0.75f;
        [Tooltip("Warning time after it appears, during which it is harmless.")]
        public float armDelay = 1f;
        [Tooltip("Seconds before an untouched trap disappears.")]
        public float lifetime = 10f;
        public float stunDuration = 2f;

        /// <summary>Id shared by both phones in a multiplayer match.</summary>
        [System.NonSerialized] public int NetId;

        public Team Island { get; private set; }
        public bool Armed => _age >= armDelay && !_gone;

        float _age;
        bool _gone;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(Team island)
        {
            Island = island;
            if (visual != null) visual.localScale = Vector3.zero;
            if (spikes != null) spikes.localScale = new Vector3(1f, 0f, 1f);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayItemSpawn(transform.position);
        }

        void Update()
        {
            _age += Time.deltaTime;

            if (visual != null)
            {
                float left = lifetime - _age;
                float grow = Mathf.Clamp01(_age / 0.25f);
                float pulse = Armed ? 1f + Mathf.Sin(Time.time * 7f) * 0.05f : 0.8f + Mathf.PingPong(_age * 4f, 0.2f);
                float fade = Mathf.Clamp01(left / 0.3f);
                visual.localScale = Vector3.one * (grow * pulse * fade);
            }
            if (spikes != null)
            {
                float up = Mathf.Clamp01((_age - armDelay) / 0.12f);
                spikes.localScale = new Vector3(1f, up, 1f);
            }

            if (Armed)
            {
                for (int i = 0; i < Fighter.All.Count; i++)
                {
                    var f = Fighter.All[i];
                    // in multiplayer each phone only checks its own player; the other phone reports theirs
                    if (!f.IsAlive || f.controlLocked || f.isRemote || f.IsInvulnerable) continue;
                    Vector3 o = f.transform.position - transform.position;
                    o.y = 0f;
                    if (o.sqrMagnitude > (radius + 0.2f) * (radius + 0.2f)) continue;

                    f.Stun(stunDuration);
                    if (GameFeel.Instance != null) GameFeel.Instance.PlayTrap(f, transform.position);
                    if (NetGame.Online) NetGame.Session.OnLocalTrapTriggered(this, f);
                    Remove();
                    return;
                }
            }

            if (_age >= lifetime) Remove();
        }

        public void Remove()
        {
            if (_gone) return;
            _gone = true;
            Destroy(gameObject);
        }
    }
}
