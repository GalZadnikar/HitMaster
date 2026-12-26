using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // Somebody who is sent out and fights on her own: Buzzy's big sister (ShotKind.Guard). She flies slowly after the nearest
    // opponent. Once she is close she stops, lifts her sting for a moment, and shoots forward, straight on: that moment is the
    // chance to step aside. She has health of her own. Whatever the other team throws at her stops there and hurts her.
    // Multiplayer: every phone flies its own copy. A sting counts on the phone of the one who is stung (like every hit), a hit on her
    // on the phone of the one who threw it, which tells the others (NetSession, Op.GuardHit).
    public partial class Projectile
    {
        [Header("Guard (somebody who hunts on her own)")]
        [Tooltip("Her health at hero level 1 (it grows with the level), and the seconds until she leaves by herself.")]
        public float guardHealth = 80f;
        public float guardTime = 12f;
        [Tooltip("Metres per second while she hunts. Heroes run about 4. 'Sway' = how much she drifts from side to side on her way.")]
        public float guardSpeed = 2.8f, guardSway = 1.5f;
        [Tooltip("This close she attacks: takes aim, shoots forward, rests. Seconds for each of them, and how fast she shoots forward.")]
        public float guardReach = 2.1f;
        public float guardAim = 0.5f, guardDash = 0.26f, guardRest = 0.8f, guardDashSpeed = 10f;
        [Tooltip("How big she is for shots.")]
        public float guardBody = 0.6f;
        public GameObject guardGoneVfx;

        /// <summary>Everybody who is out there right now.</summary>
        public static readonly List<Projectile> Guards = new List<Projectile>();

        public float GuardHealth { get; private set; }
        /// <summary>She lifted her sting: in a moment she shoots forward, along Direction.</summary>
        public bool GuardStrikes => kind == ShotKind.Guard && (_mood == Mood.Aim || _mood == Mood.Dash);

        enum Mood { Leave, Hunt, Aim, Dash, Rest, Gone }
        Mood _mood;
        float _moodTime, _guardFull, _hurt;
        Vector3 _guardWay, _guardLook;
        WorldTag _guardBar;
        /// <summary>Of a normal shot: those it has met already.</summary>
        readonly HashSet<Projectile> _metGuards = new HashSet<Projectile>();

        void StartGuard()
        {
            _guardFull = GuardHealth = guardHealth * Owner.PowerScale;
            _guardLook = spinVisual != null ? spinVisual.localScale : Vector3.one;
            _guardWay = Direction * Speed * 0.6f;
            Feel(Mood.Leave);
            Guards.Add(this);
            if (GameFeel.Instance == null) return;
            _guardBar = GameFeel.Instance.CreateTag(transform, "", GameFeel.Instance.ColorOf(Owner.team), Vector3.up * 1.05f);
            if (_guardBar == null) return;
            FighterHud like = null;
            foreach (var hud in FindObjectsByType<FighterHud>(FindObjectsSortMode.None))
                if (hud.followFighter && hud.fighter != null && hud.fighter.team == Owner.team) like = hud;
            _guardBar.OnlyBar(like);
        }

        void Feel(Mood mood)
        {
            _mood = mood;
            _moodTime = 0f;
            if (mood == Mood.Dash) _touched.Clear();
        }

        /// <summary>Whom she goes for: the nearest opponent who is there.</summary>
        Fighter Prey()
        {
            Fighter best = null;
            float nearest = float.MaxValue;
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f.team == Owner.team || !f.IsAlive || f.IsDropping) continue;
                Vector3 to = f.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude >= nearest) continue;
                nearest = to.sqrMagnitude;
                best = f;
            }
            return best;
        }

        void UpdateGuard(float dt)
        {
            _moodTime += dt;
            if (_mood == Mood.Gone) { FlyAway(dt); return; }
            if (!Owner.IsAlive || _life > guardTime) { SendHome(); return; }

            Vector3 from = transform.position, to = Vector3.zero, want = Vector3.zero;
            var prey = Prey();
            if (prey != null) { to = prey.transform.position - from; to.y = 0f; }
            float far = to.magnitude, quick = 6f;
            switch (_mood)
            {
                case Mood.Leave:
                    want = Direction * guardSpeed;
                    if (_moodTime > 0.45f) Feel(Mood.Hunt);
                    break;
                case Mood.Hunt:
                    if (far > 0.05f)
                    {
                        Turn(to, 220f, dt);
                        want = to / far * guardSpeed;
                        // she doesn't come in a straight line: that would make her a shield for her own hero
                        if (far > guardReach + 0.3f) want += Vector3.Cross(Vector3.up, to / far) * (guardSway * Mathf.Sin(_life * 3.2f + NetId * 1.7f));
                        if (far < guardReach && !prey.IsInvulnerable && _moodTime > 0.25f) Feel(Mood.Aim);
                    }
                    break;
                case Mood.Aim:
                    // she looks at him for the first part; after that her way stands
                    if (far > 0.05f && _moodTime < guardAim * 0.6f) Turn(to, 300f, dt);
                    want = Direction * -0.7f;
                    if (_moodTime >= guardAim) Feel(Mood.Dash);
                    break;
                case Mood.Dash:
                    _guardWay = want = Direction * guardDashSpeed;
                    if (_moodTime < guardDash) break;
                    if (_touched.Count == 0 && prey != null && far < 1.8f && GameFeel.Instance != null) GameFeel.Instance.PlayNearMiss(prey, Owner);
                    Feel(Mood.Rest);
                    break;
                case Mood.Rest:
                    quick = 34f;
                    if (_moodTime >= guardRest) Feel(Mood.Hunt);
                    break;
            }
            _guardWay = Vector3.MoveTowards(_guardWay, want, quick * dt);
            Vector3 next = from + _guardWay * dt;
            if (_mood == Mood.Dash) Sting(from, next);
            transform.SetPositionAndRotation(next, Quaternion.LookRotation(Direction));
            Hover(dt);
        }

        void Turn(Vector3 to, float degrees, float dt) => Direction = Vector3.RotateTowards(Direction, to.normalized, degrees * Mathf.Deg2Rad * dt, 0f).normalized;

        /// <summary>Whoever is in the way while she shoots forward is stung, once each time.</summary>
        void Sting(Vector3 from, Vector3 to)
        {
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f.team == Owner.team || !f.IsAlive || f.IsInvulnerable || _touched.Contains(f)) continue;
                var c = new Vector2(f.transform.position.x, f.transform.position.z);
                Vector2 closest = Closest(a, b, c);
                if ((c - closest).magnitude > radius + f.hitRadius) continue;
                _touched.Add(f);
                if (!f.isRemote) HitFighter(f, new Vector3(closest.x, from.y, closest.y), Direction);
            }
        }

        /// <summary>Wings, a little up and down, the sting lifted before she strikes, and a jolt when she is hit.</summary>
        void Hover(float dt)
        {
            if (spinVisual == null) return;
            float beat = Mathf.Sin(_life * 62f);
            for (int i = 0; i < wings.Length; i++)
                if (wings[i] != null) wings[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (20f + 32f * beat));
            _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 4f);
            float tip = _mood == Mood.Aim ? Mathf.Lerp(0f, -34f, _moodTime / Mathf.Max(0.05f, guardAim) * 2f) : _mood == Mood.Dash ? 42f : 0f;
            float shake = _mood == Mood.Aim ? 0.035f * Mathf.Clamp01(_moodTime / guardAim) : 0f;
            spinVisual.localRotation = Quaternion.Slerp(spinVisual.localRotation, Quaternion.Euler(tip, 0f, Mathf.Sin(_life * 3.1f) * 5f + _hurt * 22f * Mathf.Sin(_life * 40f)), 1f - Mathf.Exp(-14f * dt));
            float swell = 1f + (_mood == Mood.Aim ? 0.12f * Mathf.Clamp01(_moodTime / guardAim) : 0f);
            spinVisual.localScale = Vector3.Scale(_guardLook, new Vector3(1f + 0.25f * _hurt, 1f - 0.25f * _hurt, 1f + 0.25f * _hurt)) * swell;
            if (_releaseTime <= 0f)
                spinVisual.localPosition = new Vector3(shake * Mathf.Sin(_life * 71f), 0.1f * Mathf.Sin(_life * 3.6f) + shake * Mathf.Sin(_life * 53f), 0f);
        }

        // ------------------------------------------------------------------ she is hit

        /// <summary>A shot on its way from a to b: does it meet somebody of the other team? True = it ended there.</summary>
        bool MeetsGuard(Vector2 a, Vector2 b, float height)
        {
            for (int i = Guards.Count - 1; i >= 0; i--)
            {
                if (i >= Guards.Count) continue;
                var guard = Guards[i];
                if (guard.Owner == null || guard.Owner.team == Owner.team || _metGuards.Contains(guard)) continue;
                var c = new Vector2(guard.transform.position.x, guard.transform.position.z);
                Vector2 closest = Closest(a, b, c);
                float touch = radius + guard.guardBody;
                if ((c - closest).sqrMagnitude > touch * touch) continue;
                _metGuards.Add(guard);
                var point = new Vector3(closest.x, height, closest.y);
                if (!Owner.isRemote) guard.HurtGuard(Damage * (_returning ? _mods.returnDamage : 1f), this, point);
                if (FliesOn) continue;
                transform.position = point;
                if (TwoTap(kind)) { SplitOrWait(point); return true; }
                if (Owner.isRemote)
                {
                    // the phone of the one who threw it says whether she was in the way (StopAtGuard)
                    _hold = confirmWait;
                    SetVisible(false);
                    return true;
                }
                ImpactPatch(point);
                Despawn();
                return true;
            }
            return false;
        }

        /// <summary>A bomb (or a bolt out of the sky) went off here.</summary>
        bool BlastGuards(Vector3 centre)
        {
            bool any = false;
            for (int i = Guards.Count - 1; i >= 0; i--)
            {
                if (i >= Guards.Count) continue;
                var guard = Guards[i];
                if (guard.Owner == null || guard.Owner.team == Owner.team) continue;
                Vector3 o = guard.transform.position - centre;
                o.y = 0f;
                if (o.magnitude > blastRadius + guard.guardBody * 0.5f) continue;
                any = true;
                if (!Owner.isRemote) guard.HurtGuard(Damage, this, guard.transform.position);
            }
            return any;
        }

        /// <summary>A black hole closed on whoever is this near.</summary>
        public static void CrushGuards(Fighter by, Vector3 centre, float reach, float damage, bool ulti)
        {
            if (by == null || by.isRemote) return;
            for (int i = Guards.Count - 1; i >= 0; i--)
            {
                if (i >= Guards.Count) continue;
                var guard = Guards[i];
                if (guard.Owner == null || guard.Owner.team == by.team) continue;
                Vector3 o = guard.transform.position - centre;
                o.y = 0f;
                if (o.magnitude <= reach + guard.guardBody * 0.5f) guard.HurtGuard(damage, by, 0, guard.transform.position, ulti);
            }
        }

        void HurtGuard(float damage, Projectile by, Vector3 point) => HurtGuard(damage, by.Owner, by.NetId, point, by.Ulti);

        /// <summary>On the phone of the one who threw it: it counts, and the other phones hear about it.</summary>
        void HurtGuard(float damage, Fighter by, int shot, Vector3 point, bool ulti)
        {
            damage = Mathf.Round(damage * 10f) * 0.1f;
            if (NetGame.Online) NetGame.Session.OnLocalGuardHit(Owner, NetId, by, shot, damage);
            by.LandedHit(damage * 0.5f, ulti);  // she shouldn't fill the other one's ulti
            GuardStruck(damage, by, point);
        }

        /// <summary>She loses health (on every phone).</summary>
        public void GuardStruck(float damage, Fighter by, Vector3 point)
        {
            if (_done || _mood == Mood.Gone) return;
            GuardHealth -= damage;
            _hurt = 1f;
            var feel = GameFeel.Instance;
            bool beaten = GuardHealth < 0.5f;
            if (feel != null)
            {
                feel.PlayGuardHit(this, by, point, damage, beaten);
                if (beaten) feel.Spawn(guardGoneVfx, transform.position, Quaternion.identity, Color.white);
            }
            if (_guardBar != null) _guardBar.SetFill(GuardHealth / Mathf.Max(1f, _guardFull));
            if (!beaten) return;
            Guards.Remove(this);
            DropBar();
            Despawn();
        }

        /// <summary>The phone of the thrower says that this shot ended at somebody's guard.</summary>
        public void StopAtGuard()
        {
            if (_done || FliesOn || TwoTap(kind) || kind == ShotKind.Lob) return;
            Impact(transform.position);
            ImpactPatch(transform.position);
            Despawn();
        }

        /// <summary>Her time is up, or the one who called her is down.</summary>
        void SendHome()
        {
            Guards.Remove(this);
            DropBar();
            Feel(Mood.Gone);
        }

        void DropBar()
        {
            if (_guardBar != null) Destroy(_guardBar.gameObject);
            _guardBar = null;
        }

        void FlyAway(float dt)
        {
            transform.position += (Vector3.up * (1.5f + 9f * _moodTime) + Direction * 1.5f) * dt;
            Hover(dt);
            if (spinVisual != null) spinVisual.localScale = _guardLook * Mathf.Clamp01(1f - _moodTime / 0.7f);
            if (_moodTime >= 0.7f) Despawn();
        }
    }
}
