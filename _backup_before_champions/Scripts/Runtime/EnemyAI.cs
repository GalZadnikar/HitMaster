using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Simple duel bot: wanders on its bank, side-steps incoming shots (with a reaction time and a
    /// chance to fail) and throws with imperfect leading. All the difficulty knobs are in the inspector.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        public Fighter fighter;
        [Tooltip("Optional ground line shown during the wind-up so the player can read the shot.")]
        public AimIndicator telegraph;

        [Header("Movement")]
        public Vector2 wanderInterval = new Vector2(0.5f, 1.3f);

        [Header("Dodge")]
        [Range(0f, 1f)] public float dodgeChance = 0.55f;
        public float reactionTime = 0.2f;
        public float dodgeMargin = 0.45f;

        [Header("Attack")]
        public float firstThrowDelay = 1.4f;
        public Vector2 throwInterval = new Vector2(1.3f, 2.4f);
        [Tooltip("0 = aims where you are, 1 = leads your movement perfectly.")]
        public Vector2 leadRange = new Vector2(0.2f, 1f);
        public float aimErrorDegrees = 5f;

        [Header("Traps and boxes")]
        [Tooltip("Chance that a throw goes at a bonus box instead of the player, when one is in range.")]
        [Range(0f, 1f)] public float boxInterest = 0.45f;
        [Tooltip("How often it notices a trap on its path. 1 = never walks into one while wandering.")]
        [Range(0f, 1f)] public float trapAwareness = 0.85f;

        Vector3 _wanderTarget;
        float _nextWander, _nextThrow;
        Projectile _dodging;
        float _dodgeSide, _dodgeReactAt;
        readonly HashSet<Projectile> _evaluated = new HashSet<Projectile>();

        void OnEnable() => ResetTimers();

        public void ResetTimers()
        {
            _nextThrow = Time.time + firstThrowDelay;
            _nextWander = 0f;
            _dodging = null;
            _evaluated.Clear();
        }

        void Update()
        {
            if (fighter == null) return;
            var target = fighter.opponent;
            if (!fighter.IsAlive || fighter.controlLocked || target == null || !target.IsAlive || Arena.Instance == null)
            {
                fighter.MoveInput = Vector2.zero;
                _nextThrow = Mathf.Max(_nextThrow, Time.time + 0.6f);
                return;
            }

            Vector3 pos = fighter.transform.position;
            Vector3 move = Vector3.zero;

            LookForIncoming(pos);

            if (_dodging != null)
            {
                Vector3 d = _dodging.Direction;
                bool passed = Vector3.Dot(pos - _dodging.transform.position, d) <= 0f;
                if (passed) _dodging = null;
                else if (Time.time >= _dodgeReactAt)
                {
                    Vector3 perp = new Vector3(d.z, 0f, -d.x) * _dodgeSide;
                    // no room on that side? go the other way
                    Vector3 probe = pos + perp * 1.2f;
                    if ((Arena.Instance.Clamp(fighter.team, probe) - probe).sqrMagnitude > 0.25f)
                    {
                        _dodgeSide = -_dodgeSide;
                        perp = -perp;
                    }
                    move = perp;
                }
            }

            if (_dodging == null)
            {
                if (Time.time >= _nextWander || (pos - _wanderTarget).sqrMagnitude < 0.16f)
                {
                    _wanderTarget = PickWanderTarget(pos);
                    _nextWander = Time.time + Random.Range(wanderInterval.x, wanderInterval.y);
                }
                Vector3 to = _wanderTarget - pos;
                to.y = 0f;
                if (to.sqrMagnitude > 0.04f) move = to.normalized;
            }

            fighter.MoveInput = new Vector2(move.x, move.z);

            if (Time.time >= _nextThrow && fighter.CanThrow) Throw(pos, target);
        }

        Vector3 PickWanderTarget(Vector3 from)
        {
            Vector3 target = Arena.Instance.RandomPointInZone(fighter.team);
            if (Random.value > trapAwareness) return target;          // careless this time
            for (int i = 0; i < 8 && PathCrossesTrap(from, target); i++)
                target = Arena.Instance.RandomPointInZone(fighter.team);
            return target;
        }

        bool PathCrossesTrap(Vector3 from, Vector3 to)
        {
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            for (int i = 0; i < Trap.All.Count; i++)
            {
                var trap = Trap.All[i];
                if (trap.Island != fighter.team) continue;
                var c = new Vector2(trap.transform.position.x, trap.transform.position.z);
                float t = Mathf.Clamp01(Vector2.Dot(c - a, b - a) / Mathf.Max(0.0001f, (b - a).sqrMagnitude));
                float clear = trap.radius + 0.6f;
                if ((c - (a + (b - a) * t)).sqrMagnitude < clear * clear) return true;
            }
            return false;
        }

        BonusBox PickBox(Vector3 pos)
        {
            BonusBox best = null;
            float bestDistance = fighter.range - 0.5f;
            for (int i = 0; i < BonusBox.All.Count; i++)
            {
                Vector3 to = BonusBox.All[i].transform.position - pos;
                to.y = 0f;
                if (to.magnitude >= bestDistance) continue;
                bestDistance = to.magnitude;
                best = BonusBox.All[i];
            }
            return best;
        }

        void LookForIncoming(Vector3 pos)
        {
            _evaluated.RemoveWhere(p => p == null);
            for (int i = 0; i < Projectile.Active.Count; i++)
            {
                var p = Projectile.Active[i];
                if (p.Owner == null || p.Owner.team == fighter.team || _evaluated.Contains(p)) continue;

                Vector3 rel = pos - p.transform.position;
                Vector3 d = p.Direction;
                if (Vector3.Dot(rel, d) <= 0f) continue;                 // already behind it
                float lateral = rel.x * d.z - rel.z * d.x;               // signed distance from its line
                if (Mathf.Abs(lateral) > fighter.hitRadius + p.radius + dodgeMargin) continue; // not a threat (yet)

                _evaluated.Add(p);
                if (Random.value > dodgeChance) continue;                // didn't see it coming
                _dodging = p;
                _dodgeSide = Mathf.Abs(lateral) < 0.05f ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(lateral);
                _dodgeReactAt = Time.time + reactionTime;
            }
        }

        void Throw(Vector3 pos, Fighter target)
        {
            Vector3 targetPos = target.transform.position;
            float travel = Vector3.Distance(pos, targetPos) / Mathf.Max(0.1f, fighter.projectileSpeed) + fighter.windup;
            float lead = Random.Range(leadRange.x, leadRange.y);
            Vector3 predicted = Arena.Instance.Clamp(target.team, targetPos + target.Velocity * (travel * lead));

            Vector3 dir = predicted - pos;
            dir.y = 0f;
            dir = Quaternion.Euler(0f, Random.Range(-aimErrorDegrees, aimErrorDegrees), 0f) * dir;

            // sometimes the nearest bonus box is the better target
            var box = Random.value < boxInterest ? PickBox(pos) : null;
            if (box != null)
            {
                dir = box.transform.position - pos;
                dir.y = 0f;
            }

            if (!fighter.TryThrow(dir)) return;
            _nextThrow = Time.time + Random.Range(throwInterval.x, throwInterval.y);
            if (telegraph != null) telegraph.Flash(fighter.transform, dir, fighter.range, fighter.windup + 0.08f);
        }
    }
}
