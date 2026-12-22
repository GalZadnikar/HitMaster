using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A dangerous spot on an island (see HazardKind). It shows itself for a moment with a ring closing in, then it is live:
    /// spikes and roots catch the first fighter who steps in, ice slows and lava burns everyone who is on it.
    /// Its look comes from two shaders, HitMaster/Hazard Ground (the painted spot) and HitMaster/Hazard Prop (what grows
    /// out of it). Prefabs: HitMaster > Build Map Hazards.
    /// </summary>
    public class Trap : MonoBehaviour
    {
        public static readonly List<Trap> All = new List<Trap>();

        public HazardKind kind = HazardKind.Spikes;

        [Header("Setup: spikes")]
        public Transform visual;
        [Tooltip("Pop up when the trap becomes dangerous.")]
        public Transform spikes;

        [Header("Setup: roots, ice, lava")]
        [Tooltip("The painted spot on the ground.")]
        public Renderer ground;
        [Tooltip("What grows out of the ground around it.")]
        public Renderer props;
        [Tooltip("Roots: close around whoever was caught.")]
        public Renderer cage;
        public ParticleSystem ambient;

        [Header("Setup: bear trap (thrown by a hero)")]
        [Tooltip("The two halves: they open flat while it arms, and snap shut around whoever steps in.")]
        public Transform[] jaws = new Transform[0];
        [Tooltip("Takes the colour of whoever threw it.")]
        public Renderer ring;

        [Header("Tuning")]
        public float radius = 0.75f;
        [Tooltip("Warning time after it appears, during which it is harmless.")]
        public float armDelay = 1f;
        [Tooltip("Seconds before an untouched trap disappears.")]
        public float lifetime = 10f;
        [Tooltip("Spikes and roots.")]
        public float stunDuration = 2f;
        [Tooltip("Ice: running speed on it (0.5 = half), and how long the slow lasts after stepping off.")]
        [Range(0.2f, 1f)] public float slowMultiplier = 0.5f;
        public float slowTime = 0.25f;
        [Tooltip("Lava: damage each time, and seconds between two times.")]
        public float tickDamage = 4f, tickInterval = 0.5f;

        /// <summary>Id shared by both phones in a multiplayer match.</summary>
        [System.NonSerialized] public int NetId;

        public Team Island { get; private set; }
        /// <summary>A hero threw it; it is not one of the arena's own.</summary>
        public bool Thrown { get; private set; }
        public bool Armed => _age >= armDelay && _age < lifetime - Closing && !_gone && _victim == null;

        const float Closing = 0.45f;
        static readonly int OpenId = Shader.PropertyToID("_Open"), ArmId = Shader.PropertyToID("_Arm"), WarnId = Shader.PropertyToID("_Warn"),
            SeedId = Shader.PropertyToID("_Seed"), RiseId = Shader.PropertyToID("_Rise"), SqueezeId = Shader.PropertyToID("_Squeeze"), HitId = Shader.PropertyToID("_Hit");

        float _age, _seed, _caughtAt, _holdFor;
        bool _gone;
        Fighter _victim;
        MaterialPropertyBlock _block;
        readonly List<Fighter> _inside = new List<Fighter>();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        bool Catches => kind == HazardKind.Spikes || kind == HazardKind.Roots;

        public void Init(Team island)
        {
            Island = island;
            // every phone paints the same spot
            _seed = Mathf.Repeat(NetId * 7.37f, 40f);
            if (visual != null) visual.localScale = Vector3.zero;
            if (spikes != null) spikes.localScale = new Vector3(1f, 0f, 1f);
            if (props != null) props.transform.localRotation = Quaternion.Euler(0f, _seed * 47f, 0f);
            if (cage != null) cage.enabled = false;
            Paint();
            if (GameFeel.Instance != null) GameFeel.Instance.PlayHazardStart(this);
        }

        /// <summary>It just landed on that island, thrown by a hero of the other one.</summary>
        public void Throw(Fighter by, Team island)
        {
            Thrown = true;
            if (ring != null && GameFeel.Instance != null)
            {
                var block = new MaterialPropertyBlock();
                ring.GetPropertyBlock(block);
                block.SetColor(BaseColorId, GameFeel.Instance.ColorOf(by.team));
                ring.SetPropertyBlock(block);
            }
            Init(island);
        }
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Update()
        {
            bool before = _age >= armDelay;
            _age += Time.deltaTime;
            if (!before && _age >= armDelay)
            {
                if (ambient != null) ambient.Play();
                if (kind != HazardKind.Spikes && GameFeel.Instance != null) GameFeel.Instance.PlayHazardLive(this);
            }
            Paint();

            if (_victim != null)
            {
                Hold();
                return;
            }
            if (Armed)
            {
                if (Catches) Catch();
                else Stand();
            }
            else if (ambient != null && _age > lifetime - Closing) ambient.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_age >= lifetime) Remove();
        }

        float DistanceTo(Fighter f)
        {
            Vector3 o = f.transform.position - transform.position;
            o.y = 0f;
            return o.magnitude;
        }

        // ------------------------------------------------------------------ spikes and roots

        void Catch()
        {
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                // in multiplayer each phone only checks its own player; the other phone reports theirs
                if (!f.IsAlive || f.controlLocked || f.isRemote || f.IsInvulnerable) continue;
                if (DistanceTo(f) > (kind == HazardKind.Roots ? radius : radius + 0.2f)) continue;
                f.Stun(stunDuration);
                if (GameFeel.Instance != null) GameFeel.Instance.PlayTrap(f, transform.position, kind);
                if (NetGame.Online) NetGame.Session.OnLocalTrapTriggered(this, f);
                Spring(f);
                return;
            }
        }

        /// <summary>It caught somebody: spikes are used up, roots close around them for as long as they are stunned.</summary>
        public void Spring(Fighter victim)
        {
            if (_gone || _victim != null) return;
            bool snaps = jaws.Length > 0 && victim != null;
            if (!snaps && (kind != HazardKind.Roots || cage == null || victim == null)) { Remove(); return; }
            _victim = victim;
            _caughtAt = _age;
            _holdFor = stunDuration;
            if (cage != null) cage.enabled = true;
            if (ambient != null) ambient.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void Hold()
        {
            float t = _age - _caughtAt;
            // let go early when they are knocked out in there
            if (t > 0.1f && t < _holdFor && (!_victim.IsAlive || !_victim.IsStunned)) _holdFor = t;
            if (cage == null)
            {
                if (t > _holdFor + 0.3f) Remove();
                return;
            }
            var at = _victim.transform.position;
            if (t < _holdFor) cage.transform.position = new Vector3(at.x, 0f, at.z);
            float left = 1f - Mathf.Clamp01((t - _holdFor) / 0.3f);
            // shoots up, then tightens with a tremble
            Set(cage, Mathf.Clamp01(t / 0.24f) * left, Mathf.Clamp01((t - 0.1f) / 0.2f) * (1f + 0.12f * Mathf.Sin(t * 21f) * Mathf.Exp(-t * 2.4f)));
            if (t > _holdFor + 0.32f) Remove();
        }

        // ------------------------------------------------------------------ ice and lava

        void Stand()
        {
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                bool on = f.IsAlive && !f.IsDropping && f.gameObject.activeInHierarchy && DistanceTo(f) <= radius;
                if (!on) { _inside.Remove(f); continue; }
                if (!_inside.Contains(f))
                {
                    // counted on every phone from where everyone is, so the numbers agree
                    _inside.Add(f);
                    if (!f.IsInvulnerable && MatchStats.Instance != null) MatchStats.Instance.AddTrap(f);
                    if (GameFeel.Instance != null) GameFeel.Instance.PlayHazardStep(f, kind);
                }
                if (f.isRemote || f.controlLocked || f.IsInvulnerable) continue;
                if (kind == HazardKind.Ice)
                {
                    if (f.Chill(slowMultiplier, slowTime) && GameFeel.Instance != null) GameFeel.Instance.PlayChill(f);
                }
                else if (f.TryBurn(tickDamage * f.HealScale, tickInterval, null))
                {
                    if (GameFeel.Instance != null) GameFeel.Instance.PlayBurn(f, tickDamage * f.HealScale);
                    if (NetGame.Online) NetGame.Session.OnLocalHit(null, 0, f, tickDamage * f.HealScale, Vector3.zero, f.Health, true);
                }
            }
        }

        /// <summary>The live lava this place is in, or none (bots walk out of it).</summary>
        public static Trap LavaAt(Vector3 position)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var trap = All[i];
                if (trap.kind != HazardKind.Lava || trap._age > trap.lifetime - Closing) continue;
                Vector3 o = position - trap.transform.position;
                o.y = 0f;
                if (o.magnitude < trap.radius + 0.25f) return trap;
            }
            return null;
        }

        // ------------------------------------------------------------------ the look

        void Paint()
        {
            float close = Mathf.Clamp01((_age - (lifetime - Closing)) / Closing);
            if (jaws.Length > 0)
            {
                // drops, opens while it arms, and closes with a snap
                float caught = _victim != null ? _age - _caughtAt : -1f;
                float open = Mathf.SmoothStep(0f, 1f, (_age - 0.08f) / Mathf.Max(0.05f, armDelay - 0.08f));
                float angle = caught < 0f ? Mathf.Lerp(12f, 80f, open) : Mathf.Lerp(80f, 7f, caught / 0.07f) + 9f * Mathf.Exp(-9f * caught) * Mathf.Sin(caught * 55f);
                for (int i = 0; i < jaws.Length; i++) jaws[i].localRotation = Quaternion.Euler(0f, i * 180f, 0f) * Quaternion.Euler(angle, 0f, 0f);
                float gone = caught < 0f ? Mathf.Clamp01((lifetime - _age) / 0.3f) : 1f - Mathf.Clamp01((caught - _holdFor) / 0.25f);
                float pop = _age < 0.3f ? 1f + 0.35f * Mathf.Sin(_age / 0.3f * Mathf.PI * 2f) * (1f - _age / 0.3f) : caught >= 0f ? 1f + 0.22f * Mathf.Exp(-10f * caught) : 1f;
                if (visual != null) visual.localScale = new Vector3(pop, 2f - pop, pop) * Mathf.Max(0.001f, gone);
                return;
            }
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
            if (ground == null) return;

            if (_victim != null) close = Mathf.Clamp01((_age - _caughtAt - _holdFor) / 0.3f);
            float warn = Mathf.Clamp01(_age / armDelay), arm = Mathf.Clamp01((_age - armDelay + 0.08f) / 0.22f);
            _block ??= new MaterialPropertyBlock();
            ground.GetPropertyBlock(_block);
            _block.SetFloat(SeedId, _seed);
            // small and trembling while it warns, full size with a jump when it is live
            float swell = arm < 1f ? Mathf.Lerp(0.72f + 0.02f * Mathf.Sin(_age * 38f), 1.08f, arm) : 1f + 0.08f * Mathf.Exp(-(_age - armDelay - 0.14f) * 9f);
            _block.SetFloat(OpenId, Mathf.SmoothStep(0f, 1f, _age / 0.25f) * swell * (1f - close));
            _block.SetFloat(ArmId, arm);
            _block.SetFloat(WarnId, warn);
            _block.SetFloat(HitId, _victim != null ? Mathf.Exp(-(_age - _caughtAt) * 3f) : 0f);
            ground.SetPropertyBlock(_block);
            // the tips look out of the ground during the warning
            if (props != null) Set(props, (arm > 0f ? Mathf.Lerp(0.3f, 1f, arm) : 0.3f * Mathf.Clamp01(warn * 1.6f) + 0.03f * Mathf.Sin(_age * 34f) * warn) * (1f - close) * (_victim != null ? Mathf.Clamp01(1f - (_age - _caughtAt) / 0.2f) : 1f), 0f);
        }

        void Set(Renderer what, float rise, float squeeze)
        {
            _block ??= new MaterialPropertyBlock();
            what.GetPropertyBlock(_block);
            _block.SetFloat(RiseId, rise);
            _block.SetFloat(SqueezeId, squeeze);
            what.SetPropertyBlock(_block);
        }

        public void Remove()
        {
            if (_gone) return;
            _gone = true;
            Destroy(gameObject);
        }
    }
}
