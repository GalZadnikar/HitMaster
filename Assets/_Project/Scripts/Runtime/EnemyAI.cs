using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Simple duel bot: wanders on its island, side-steps incoming shots (with a reaction time and a chance to
    /// fail), walks around traps and fire, and throws with imperfect leading. It plays whatever champion its
    /// fighter is: it lands lobbed shots on the predicted spot and splits splitter bolts when they line up.
    /// All the difficulty knobs are in the inspector.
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
        [Tooltip("Splitter champion: chance to aim beside the target and hit it with the split.")]
        [Range(0f, 1f)] public float splitShotChance = 0.5f;

        [Header("Traps and boxes")]
        [Tooltip("Chance that a throw goes at a bonus box instead of the player, when one is in range.")]
        [Range(0f, 1f)] public float boxInterest = 0.45f;
        [Tooltip("How often it notices a trap or fire on its path. 1 = never walks into one while wandering.")]
        [Range(0f, 1f)] public float trapAwareness = 0.85f;

        Vector3 _wanderTarget;
        float _nextWander, _nextThrow;
        Projectile _dodging;
        float _dodgeSide, _dodgeReactAt;
        readonly HashSet<Projectile> _evaluated = new HashSet<Projectile>();

        void OnEnable() => ResetTimers();

        bool _tuned;
        float _tunedDodge, _tunedReaction, _tunedAimError;
        Vector2 _tunedInterval;

        /// <summary>
        /// How well this bot plays, 0 (beginner) .. 1 (full strength), from the player's rank.
        /// The values set in the Inspector are what it plays like at about 0.6; lower dodges less, reacts later,
        /// aims worse and throws less often, higher the opposite.
        /// </summary>
        public void SetDifficulty(float skill01)
        {
            if (!_tuned)
            {
                _tuned = true;
                _tunedDodge = dodgeChance;
                _tunedReaction = reactionTime;
                _tunedAimError = aimErrorDegrees;
                _tunedInterval = throwInterval;
            }
            float t = Mathf.Clamp01(skill01);
            dodgeChance = Mathf.Clamp01(_tunedDodge * Mathf.Lerp(0.5f, 1.35f, t));
            reactionTime = _tunedReaction * Mathf.Lerp(1.6f, 0.7f, t);
            aimErrorDegrees = _tunedAimError * Mathf.Lerp(1.9f, 0.4f, t);
            throwInterval = _tunedInterval * Mathf.Lerp(1.3f, 0.85f, t);
            leadRange = new Vector2(Mathf.Lerp(0f, 0.45f, t), Mathf.Lerp(0.55f, 1f, t));
        }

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
            if (!fighter.IsAlive || fighter.controlLocked || Arena.Instance == null)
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
                bool lob = _dodging.kind == ShotKind.Lob;
                Vector3 d = _dodging.Direction;
                bool over = lob ? false : Vector3.Dot(pos - _dodging.transform.position, d) <= 0f;
                if (over) _dodging = null;
                else if (Time.time >= _dodgeReactAt)
                {
                    if (lob)
                    {
                        // get out of the landing circle
                        Vector3 away = pos - _dodging.Target;
                        away.y = 0f;
                        move = away.sqrMagnitude > 0.04f ? away.normalized : new Vector3(_dodgeSide, 0f, 0f);
                    }
                    else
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
            }

            var falling = _dodging == null ? BoxOverhead(pos) : null;
            if (falling != null)
            {
                Vector3 away = pos - falling.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.04f) away = Arena.Instance.ZoneCenter(fighter.team) - pos + new Vector3(0.1f, 0f, 0f);
                move = away.normalized;
                _nextWander = 0f;
            }
            else if (_dodging == null)
            {
                if (Time.time >= _nextWander || (pos - _wanderTarget).sqrMagnitude < 0.16f || StandingInFire(pos))
                {
                    _wanderTarget = PickWanderTarget(pos);
                    _nextWander = Time.time + Random.Range(wanderInterval.x, wanderInterval.y);
                }
                Vector3 to = _wanderTarget - pos;
                to.y = 0f;
                if (to.sqrMagnitude > 0.04f) move = to.normalized;
            }

            // the same way out of a black hole and out of lava
            var hole = HoleToLeave(pos);
            var lava = hole == null && _dodging == null ? Trap.LavaAt(pos) : null;
            if (hole != null || lava != null)
            {
                Vector3 away = pos - (hole != null ? hole.transform.position : lava.transform.position);
                away.y = 0f;
                if (away.sqrMagnitude < 0.04f) away = Arena.Instance.ZoneCenter(fighter.team) - pos + new Vector3(0.1f, 0f, 0f);
                // the shore is in the way: slide along it
                Vector3 probe = pos + away.normalized;
                Vector3 back = Arena.Instance.Clamp(fighter.team, probe) - probe;
                back.y = 0f;
                if (back.sqrMagnitude > 0.1f) away = away.normalized + back.normalized * 0.9f + new Vector3(away.z, 0f, -away.x).normalized * 0.8f;
                move = away.normalized;
                _nextWander = 0f;
            }

            fighter.MoveInput = new Vector2(move.x, move.z);

            if (target == null || !target.IsAlive)
            {
                // nobody to shoot at (they are down): use the time to break a box
                var free = Time.time >= _nextThrow && fighter.CanThrow && !Projectile.TwoTap(fighter.Kind) ? PickBox(pos) : null;
                if (free != null)
                {
                    Vector3 toBox = free.transform.position - pos;
                    toBox.y = 0f;
                    if (fighter.TryThrow(toBox, toBox.magnitude)) _nextThrow = Time.time + Random.Range(throwInterval.x, throwInterval.y) * 0.6f;
                }
                return;
            }

            if (Projectile.TwoTap(fighter.Kind) && fighter.ActiveBolts.Count > 0)
            {
                TrySplit(target);
                return;
            }
            if (Time.time >= _nextThrow && (fighter.CanThrow || fighter.CanUlti)) Throw(pos, target);
        }

        // ------------------------------------------------------------------ moving

        BlackHole _holeSeen;
        bool _holeMissed;
        float _holeReactAt;

        /// <summary>The black hole this bot is caught in, once it has noticed (good bots nearly always do, and faster).</summary>
        BlackHole HoleToLeave(Vector3 pos)
        {
            var hole = BlackHole.Around(pos, fighter.team, 0.2f);
            if (hole == null) return null;
            if (hole != _holeSeen)
            {
                _holeSeen = hole;
                _holeMissed = Random.value > 0.35f + 0.65f * dodgeChance;
                _holeReactAt = Time.time + reactionTime * 1.8f;
            }
            return _holeMissed || Time.time < _holeReactAt ? null : hole;
        }

        BonusBox _boxSeen;
        bool _boxMissed;

        /// <summary>A box is about to land here, and this bot noticed (as often as it notices traps).</summary>
        BonusBox BoxOverhead(Vector3 pos)
        {
            for (int i = 0; i < BonusBox.Incoming.Count; i++)
            {
                var box = BonusBox.Incoming[i];
                Vector3 o = box.transform.position - pos;
                o.y = 0f;
                if (o.magnitude > box.crushRadius + 0.35f || box.TimeToLand > box.warning) continue;
                if (box != _boxSeen)
                {
                    _boxSeen = box;
                    _boxMissed = Random.value > trapAwareness;
                }
                if (!_boxMissed) return box;
            }
            return null;
        }

        Vector3 PickWanderTarget(Vector3 from)
        {
            Vector3 target = Arena.Instance.RandomPointInZone(fighter.team);
            if (Random.value > trapAwareness) return target;          // careless this time
            for (int i = 0; i < 8 && PathIsDangerous(from, target); i++)
                target = Arena.Instance.RandomPointInZone(fighter.team);
            return target;
        }

        bool PathIsDangerous(Vector3 from, Vector3 to)
        {
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            for (int i = 0; i < Trap.All.Count; i++)
            {
                var trap = Trap.All[i];
                if (trap.Island != fighter.team) continue;
                if (NearSegment(a, b, trap.transform.position, trap.radius + 0.6f)) return true;
            }
            for (int i = 0; i < FirePatch.All.Count; i++)
            {
                var patch = FirePatch.All[i];
                if (patch.Owner == null || patch.Owner.team == fighter.team || !patch.Burning) continue;
                // ending the walk in fire is worse than crossing it
                Vector3 o = patch.transform.position - to;
                o.y = 0f;
                if (o.magnitude < patch.radius + 0.5f) return true;
            }
            return false;
        }

        static bool NearSegment(Vector2 a, Vector2 b, Vector3 point, float clear)
        {
            var c = new Vector2(point.x, point.z);
            float t = Mathf.Clamp01(Vector2.Dot(c - a, b - a) / Mathf.Max(0.0001f, (b - a).sqrMagnitude));
            return (c - (a + (b - a) * t)).sqrMagnitude < clear * clear;
        }

        bool StandingInFire(Vector3 pos)
        {
            for (int i = 0; i < FirePatch.All.Count; i++)
            {
                var patch = FirePatch.All[i];
                if (patch.Owner == null || patch.Owner.team == fighter.team || !patch.Burning) continue;
                Vector3 o = patch.transform.position - pos;
                o.y = 0f;
                if (o.magnitude < patch.radius + 0.3f) return true;
            }
            return false;
        }

        void LookForIncoming(Vector3 pos)
        {
            _evaluated.RemoveWhere(p => p == null);
            for (int i = 0; i < Projectile.Active.Count; i++)
            {
                var p = Projectile.Active[i];
                if (p.Owner == null || p.Owner.team == fighter.team || _evaluated.Contains(p)) continue;

                float lateral;
                if (p.kind == ShotKind.Lob)
                {
                    Vector3 o = pos - p.Target;
                    o.y = 0f;
                    if (o.magnitude > p.blastRadius + fighter.hitRadius + dodgeMargin) continue;
                    lateral = o.x;
                }
                else
                {
                    if (p.IsReturning) continue;
                    Vector3 rel = pos - p.transform.position;
                    Vector3 d = p.Direction;
                    if (Vector3.Dot(rel, d) <= 0f) continue;                 // already behind it
                    lateral = rel.x * d.z - rel.z * d.x;                     // signed distance from its line
                    if (Mathf.Abs(lateral) > fighter.hitRadius + p.radius + dodgeMargin) continue; // not a threat (yet)
                }

                _evaluated.Add(p);
                if (Random.value > dodgeChance) continue;                // didn't see it coming
                _dodging = p;
                _dodgeSide = Mathf.Abs(lateral) < 0.05f ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(lateral);
                _dodgeReactAt = Time.time + reactionTime;
            }
        }

        // ------------------------------------------------------------------ attacking

        BonusBox PickBox(Vector3 pos)
        {
            BonusBox best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < BonusBox.All.Count; i++)
            {
                Vector3 to = BonusBox.All[i].transform.position - pos;
                to.y = 0f;
                float far = to.magnitude;
                if (far >= fighter.range - 0.5f) continue;
                if (BonusBox.All[i].Blocker) far += 5f; // a box with something in it first
                if (far >= bestDistance) continue;
                bestDistance = far;
                best = BonusBox.All[i];
            }
            return best;
        }

        void Throw(Vector3 pos, Fighter target)
        {
            Vector3 targetPos = target.transform.position;
            float flight = fighter.Kind == ShotKind.Lob ? 0.9f : Vector3.Distance(pos, targetPos) / Mathf.Max(0.1f, fighter.projectileSpeed);
            float travel = flight + fighter.windup + fighter.extraWindup;
            float lead = Random.Range(leadRange.x, leadRange.y);
            Vector3 predicted = Arena.Instance.Clamp(target.team, targetPos + target.Velocity * (travel * lead));

            Vector3 dir = predicted - pos;
            dir.y = 0f;
            float distance = dir.magnitude;
            dir = Quaternion.Euler(0f, Random.Range(-aimErrorDegrees, aimErrorDegrees), 0f) * dir;

            // splitter: sometimes aim beside the target and catch it with the split
            if (fighter.Kind == ShotKind.Splitter && Random.value < splitShotChance && distance > 4f)
            {
                Vector3 side = new Vector3(dir.z, 0f, -dir.x).normalized * (Random.value < 0.5f ? -1f : 1f);
                dir = predicted + side * Random.Range(2f, 4f) - pos;
                dir.y = 0f;
            }

            // sometimes the nearest bonus box is the better target
            var box = Random.value < boxInterest ? PickBox(pos) : null;
            if (box != null)
            {
                dir = box.transform.position - pos;
                dir.y = 0f;
                distance = dir.magnitude;
            }

            // a full ulti goes at the player, never at a box
            bool thrown = box == null && fighter.CanUlti && fighter.TryUlti(dir, distance);
            if (!thrown && !fighter.TryThrow(dir, distance)) return;
            _nextThrow = Time.time + Random.Range(throwInterval.x, throwInterval.y);
            if (telegraph != null && fighter.Kind != ShotKind.Lob)
                telegraph.Flash(fighter.transform, dir, fighter.range, fighter.windup + fighter.extraWindup + 0.08f);
        }

        /// <summary>Splits a flying bolt once the target is beside it and within reach of the shards.</summary>
        void TrySplit(Fighter target)
        {
            float reach = fighter.Champion != null ? fighter.Champion.childRange : 8f;
            bool hole = fighter.Kind == ShotKind.Void;
            if (hole) reach = 1.36f; // close enough to be dragged in properly
            var bolts = fighter.ActiveBolts;
            for (int i = 0; i < bolts.Count; i++)
            {
                var bolt = bolts[i];
                if (bolt == null) continue;
                Vector3 rel = target.transform.position - bolt.transform.position;
                rel.y = 0f;
                float along = Vector3.Dot(rel, bolt.Direction);
                float lateral = Mathf.Abs(rel.x * bolt.Direction.z - rel.z * bolt.Direction.x);
                if (along <= 0.3f && along > -1.5f && lateral <= reach && (hole || lateral > 0.9f))
                {
                    fighter.TriggerSplit();
                    return;
                }
            }
        }
    }
}
