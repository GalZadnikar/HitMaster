using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The black hole of a Void shot. It drags fighters of the other team towards its middle and then snaps shut; whoever is
    /// still inside the bright ring takes a hit. Walking straight out always works, unless you wait too long.
    /// The strong one (ulti or special bonus) is bigger, swallows the other team's shots and spits them back when it closes.
    /// Multiplayer: every phone shows the hole, but only drags and hurts the fighters it plays itself (like FirePatch).
    /// </summary>
    public class BlackHole : MonoBehaviour
    {
        public static readonly List<BlackHole> All = new List<BlackHole>();

        [Header("Tuning")]
        [Tooltip("How far out it pulls.")]
        public float radius = 2.08f;
        [Tooltip("Who is this close to the middle when it closes takes the damage (the bright ring).")]
        public float biteRadius = 1.44f;
        public float duration = 1.5f;
        [Tooltip("Metres per second towards the middle. Heroes run about 4.")]
        public float pull = 2.3f;
        [Tooltip("The strong hole: bigger and longer by this much.")]
        public float powerSize = 1.4f, powerDuration = 1.6f;
        [Tooltip("The strong hole: most shots it gives back.")]
        public int maxSpit = 3;

        [Header("Setup")]
        [Tooltip("The flat disc on the ground; its material gets _Open (0..1) and _Close (0..1).")]
        public Renderer disc;
        [Tooltip("The ball over it.")]
        public Transform orb;
        public ParticleSystem inflow;
        public GameObject closeVfx;

        public Fighter Owner { get; private set; }
        public bool Power { get; private set; }
        public bool Active => _age < duration;
        /// <summary>How far out it pulls, with the size of a strong hole counted in.</summary>
        public float Reach => radius * _size;

        static readonly int OpenId = Shader.PropertyToID("_Open"), CloseId = Shader.PropertyToID("_Close");
        const float CloseTime = 0.22f;
        /// <summary>The flash at the end was drawn for a hole this wide.</summary>
        const float FlashRadius = 2.6f;

        float _age, _damage, _size = 1f;
        int _volley, _swallowed;
        bool _closed, _ulti;
        Vector3 _orbScale = Vector3.one;
        MaterialPropertyBlock _block;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Open(Fighter owner, bool power, float damage, int volley, bool ulti)
        {
            Owner = owner;
            Power = power;
            _ulti = ulti;
            _damage = damage;
            _volley = volley;
            _size = owner.Mods.holeSize * (power ? powerSize : 1f);
            transform.localScale *= _size;
            pull *= owner.Mods.holePull;
            if (power) duration *= powerDuration;
            if (orb != null) _orbScale = orb.localScale;
            Paint();
            if (GameFeel.Instance != null) GameFeel.Instance.PlayHoleOpen(transform.position, owner, power);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            Paint();
            if (Owner == null || _closed) return;
            if (!Active)
            {
                Close();
                return;
            }
            float strength = Mathf.Clamp01(_age / 0.15f) * pull;
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (!Grabs(f)) continue;
                Vector3 o = Flat(f.transform.position);
                float far = o.magnitude;
                if (far > Reach || far < 0.02f) continue;
                f.Drag(o / far * -(strength * Mathf.Clamp01(far / 0.4f)));
            }
            if (Power) Swallow();
        }

        /// <summary>A fighter of the other team that this phone plays.</summary>
        bool Grabs(Fighter f) => f.team != Owner.team && !f.isRemote && f.IsAlive && !f.IsInvulnerable && !f.IsDropping && !f.controlLocked;

        Vector3 Flat(Vector3 p)
        {
            p -= transform.position;
            p.y = 0f;
            return p;
        }

        void Swallow()
        {
            for (int i = Projectile.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Projectile.Active.Count) continue;
                var p = Projectile.Active[i];
                if (p.Owner == null || p.InGate || p.kind == ShotKind.Guard || p.Owner.team == Owner.team || Flat(p.transform.position).magnitude > Reach) continue;
                _swallowed++;
                if (GameFeel.Instance != null) GameFeel.Instance.PlaySwallow(p.transform.position, Owner.team);
                p.Despawn();
            }
        }

        void Close()
        {
            _closed = true;
            Vector3 centre = transform.position;
            for (int i = Fighter.All.Count - 1; i >= 0; i--)
            {
                if (i >= Fighter.All.Count) continue;
                var f = Fighter.All[i];
                if (!Grabs(f)) continue;
                Vector3 o = Flat(f.transform.position);
                if (o.magnitude > biteRadius * _size) continue;
                Vector3 away = o.sqrMagnitude > 0.01f ? o.normalized : Arena.Forward(Owner.team);
                float damage = f.Hurt(_damage * Owner.Against(f, Owner.Mods));
                if (NetGame.Online)
                {
                    if (f.WouldBlock) NetGame.Session.OnLocalBlock(Owner, 0, f);
                    else NetGame.Session.OnLocalHit(Owner, 0, f, damage, away, f.HealthAfter(damage), false, _ulti);
                }
                f.TakeHit(damage, away, Owner, _ulti);
                if (GameFeel.Instance != null) GameFeel.Instance.PlayHit(f, Owner, f.transform.position + Vector3.up, away, damage, _volley);
            }
            Projectile.CrushGuards(Owner, centre, biteRadius * _size, _damage, _ulti);
            if (inflow != null) inflow.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayHoleClose(centre, closeVfx, Reach / FlashRadius, Owner);
            // the phone that plays the thrower gives the shots back; the others are told like about any shot
            if (_swallowed > 0 && !Owner.isRemote) Owner.SpitShots(centre, Mathf.Min(_swallowed, maxSpit), _ulti);
            Destroy(gameObject, CloseTime + 0.5f);
        }

        void Paint()
        {
            float open = Mathf.Clamp01(_age / 0.22f), close = Mathf.Clamp01((_age - duration) / CloseTime);
            // it swells open, trembles before it closes, then falls into itself
            float swell = 1f - Mathf.Pow(1f - open, 3f);
            float nervous = Mathf.Clamp01((_age - duration + 0.4f) / 0.4f) * (1f - close);
            if (disc != null)
            {
                _block ??= new MaterialPropertyBlock();
                disc.GetPropertyBlock(_block);
                _block.SetFloat(OpenId, swell);
                _block.SetFloat(CloseId, close);
                disc.SetPropertyBlock(_block);
                disc.enabled = close < 1f;
            }
            if (orb == null) return;
            float beat = 1f + 0.05f * Mathf.Sin(_age * 9f) + 0.12f * nervous * Mathf.Sin(_age * 44f);
            orb.localScale = _orbScale * Mathf.Max(0.001f, swell * beat * (1f - close * close));
        }

        public static void ClearAll()
        {
            for (int i = All.Count - 1; i >= 0; i--)
                if (All[i] != null) Destroy(All[i].gameObject);
        }

        /// <summary>The hole of the other team this place is in, or none.</summary>
        public static BlackHole Around(Vector3 position, Team team, float margin = 0f)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var hole = All[i];
                if (hole.Owner == null || hole.Owner.team == team || !hole.Active) continue;
                if (hole.Flat(position).magnitude < hole.Reach + margin) return hole;
            }
            return null;
        }
    }
}
