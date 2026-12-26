using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>How a bot likes to play. It keeps its style for a whole match, whatever hero it plays.</summary>
    public enum BotStyle
    {
        Allrounder,
        /// <summary>Stands at the shore and throws as soon as it can. Dodges a little less.</summary>
        Bully,
        /// <summary>Keeps its distance, dodges well, takes its time.</summary>
        Careful,
        /// <summary>Goes for the boxes, its own and yours.</summary>
        Collector,
        /// <summary>Waits for a good moment and rarely aims wrong.</summary>
        Sniper,
        /// <summary>Throws a lot and not very well.</summary>
        Wild,
    }

    /// <summary>
    /// Duel bot: wanders on its island, side-steps incoming shots (with a reaction time and a chance to fail), walks around
    /// traps and fire, and throws with imperfect leading. It plays whatever champion its fighter is: it lands lobbed shots on
    /// the predicted spot and splits splitter bolts when they line up. How often it throws comes from the hero's own ammo.
    /// Two things decide how it plays: its skill (0 = beginner, 1 = master, see PlayerRank.BotSkill) and its style.
    /// The skill also goes up and down a little during a match, like a person's concentration, and with the score: many take the
    /// first round lightly and try hard after the first K.O. (BotPerson.FormAt).
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        public Fighter fighter;
        [Tooltip("Optional ground line shown during the wind-up so the player can read the shot.")]
        public AimIndicator telegraph;

        [Header("From a beginner (X) to a master (Y)")]
        [Tooltip("Chance to see a shot coming.")]
        public Vector2 dodge = new Vector2(0.26f, 0.78f);
        [Tooltip("Seconds before it starts to dodge.")]
        public Vector2 reaction = new Vector2(0.34f, 0.14f);
        [Tooltip("Degrees it may aim to the side.")]
        public Vector2 aimError = new Vector2(9.5f, 1.5f);
        [Tooltip("Shortest and longest time it thinks once it could throw.")]
        public Vector2 thinkShort = new Vector2(0.55f, 0.08f), thinkLong = new Vector2(1.7f, 0.6f);
        [Tooltip("Chance to throw the next one right after the last.")]
        public Vector2 burst = new Vector2(0.25f, 0.6f);
        [Tooltip("Heroes whose first throw from a full hand is the good one (Blaze): chance to wait until the hand is full again.")]
        public Vector2 patience = new Vector2(0.3f, 0.85f);
        [Tooltip("How quickly it uses a moment of weakness: you are stunned, slowed or busy throwing.")]
        public Vector2 punish = new Vector2(0f, 0.7f);
        [Tooltip("Extra wind-up in seconds, so its throws can be read.")]
        public Vector2 tell = new Vector2(0.26f, 0.1f);
        [Tooltip("Splitter and black hole: longest delay of the second tap.")]
        public Vector2 splitDelay = new Vector2(0.3f, 0.13f);
        [Tooltip("How often it notices a trap or fire on its path. 1 = never walks into one while wandering.")]
        public Vector2 awareness = new Vector2(0.6f, 0.95f);

        [Header("The same for everyone")]
        public Vector2 wanderInterval = new Vector2(0.5f, 1.3f);
        public float dodgeMargin = 0.45f;
        public float firstThrowDelay = 1.4f;
        [Tooltip("Chance that a throw goes at a bonus box instead of the player, when one is in range.")]
        [Range(0f, 1f)] public float boxInterest = 0.4f;
        [Tooltip("Splitter champion: chance to aim beside the target and hit it with the split. (Beginners try it less than half as often.)")]
        [Range(0f, 1f)] public float splitShotChance = 0.5f;
        [Tooltip("Warp gates: chance that a throw goes backwards through its own gate into your back, for a beginner and a master.")]
        public Vector2 gateChance = new Vector2(0.18f, 0.4f);
        [Tooltip("How much the skill goes up and down during a match.")]
        [Range(0f, 0.3f)] public float mood = 0.07f;

        /// <summary>What a style changes, as a factor of the numbers above. 'depth' = where it likes to stand: 0 far back, 1 at the shore, below 0 anywhere.</summary>
        struct Style { public float dodge, think, burst, box, aim, depth; }
        static readonly Style[] Styles =
        {
            new Style { dodge = 1f, think = 1f, burst = 1f, box = 1f, aim = 1f, depth = -1f },
            new Style { dodge = 0.88f, think = 0.6f, burst = 1.5f, box = 0.6f, aim = 1f, depth = 0.9f },
            new Style { dodge = 1.18f, think = 1.3f, burst = 0.7f, box = 0.9f, aim = 1f, depth = 0.1f },
            new Style { dodge = 0.97f, think = 1f, burst = 0.9f, box = 1.8f, aim = 1f, depth = 0.5f },
            new Style { dodge = 1f, think = 1.5f, burst = 0.4f, box = 0.7f, aim = 0.6f, depth = 0.25f },
            new Style { dodge = 0.95f, think = 0.8f, burst = 1.2f, box = 1f, aim = 1.25f, depth = 0.6f },
        };

        /// <summary>How well it plays in this match, 0..1, before its mood.</summary>
        public float Skill { get; private set; } = 0.5f;
        public BotStyle Character { get; private set; }
        /// <summary>Its hero's level in this match, and the rank it shows.</summary>
        [System.NonSerialized] public int level = 1, trophies;
        /// <summary>It takes this many times longer to think (at the base of the Arena mode nobody is in a hurry).</summary>
        [System.NonSerialized] public float calm = 1f;
        /// <summary>Who plays here, in matches that count for rank. null = just a bot.</summary>
        [System.NonSerialized] public BotPerson person;
        /// <summary>What the score does to its skill: where that goes, and where it is.</summary>
        float _formTo, _form;
        public float Form => _formTo;
        int _own, _theirs;

        /// <summary>Somebody else sits down here for the next match.</summary>
        public void Meet(BotPerson who, float skill)
        {
            person = who;
            if (who == null) { Become(skill, RandomStyle()); }
            else
            {
                Become(skill + who.talent, who.style);
                level = who.level;
                trophies = who.trophies;
            }
            Score(0, 0);
            _form = _formTo;
        }

        /// <summary>A K.O.: K.O.s his team has made, and those it has taken.</summary>
        public void Score(int own, int theirs)
        {
            _own = own;
            _theirs = theirs;
            float to = person != null ? person.FormAt(own, theirs) : 0f;
            // nobody tries that hard against a beginner
            _formTo = to > 0f && PlayerRank.Best < PlayerRank.SafeTrophies ? to * 0.4f : to;
        }

        /// <summary>He was just knocked out and takes it seriously now.</summary>
        public bool Serious => person != null && person.form != BotForm.Nervous && _own <= _theirs;

        /// <summary>How this bot plays in the next match.</summary>
        public void Become(float skill, BotStyle style)
        {
            Skill = Mathf.Clamp01(skill);
            Character = style;
            _moodStart = Random.Range(0f, 100f);
            _moodPace = Random.Range(9f, 16f);
        }

        public static BotStyle RandomStyle() => (BotStyle)Random.Range(0, Styles.Length);

        float _moodStart, _moodPace = 12f;
        /// <summary>Skill right now.</summary>
        float Now => Mathf.Clamp01(Skill + _form + mood * Mathf.Sin((Time.time + _moodStart) * Mathf.PI * 2f / _moodPace));
        float Of(Vector2 range) => Mathf.Lerp(range.x, range.y, Now);
        Style My => Styles[(int)Character];
        float DodgeChance => Mathf.Clamp(Of(dodge) * My.dodge, 0f, 0.95f);
        float ThinkTime => Random.Range(Of(thinkShort), Of(thinkLong)) * My.think * calm * Mathf.Clamp(1f - 1.4f * _form, 0.8f, 1.25f);

        Vector3 _wanderTarget;
        float _nextWander, _nextThrow, _standUntil;
        /// <summary>It threw and waits until it can again; only then it starts to think.</summary>
        bool _reloading;
        /// <summary>There were more throws in the hand after the last one.</summary>
        bool _handFull;
        Projectile _dodging;
        float _dodgeSide, _dodgeReactAt;
        readonly HashSet<Projectile> _evaluated = new HashSet<Projectile>();

        void OnEnable() => ResetTimers();

        public void ResetTimers()
        {
            _nextThrow = Time.time + firstThrowDelay * Random.Range(0.6f, 1.5f);
            _nextWander = _standUntil = 0f;
            _reloading = false;
            _dodging = null;
            _splitting = null;
            _evaluated.Clear();
        }

        void Update()
        {
            if (fighter == null) return;
            var target = fighter.opponent;
            if (!fighter.IsAlive || fighter.controlLocked || (fighter.ground == null && Arena.At(fighter.transform.position) == null))
            {
                fighter.MoveInput = Vector2.zero;
                _nextThrow = Mathf.Max(_reloading ? 0f : _nextThrow, Time.time + 0.6f);
                _reloading = false;
                return;
            }
            fighter.extraWindup = Of(tell);
            _form = Mathf.MoveTowards(_form, _formTo, 0.08f * Time.deltaTime);

            Vector3 pos = fighter.transform.position;
            Vector3 move = Vector3.zero;

            LookForIncoming(pos);
            LookForBeams(pos);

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
                        if ((fighter.Keep(probe) - probe).sqrMagnitude > 0.25f)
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
                if (away.sqrMagnitude < 0.04f) away = fighter.Home - pos + new Vector3(0.1f, 0f, 0f);
                move = away.normalized;
                _nextWander = 0f;
            }
            else if (_dodging == null)
            {
                if (Time.time >= _nextWander || (pos - _wanderTarget).sqrMagnitude < 0.16f || StandingInFire(pos))
                {
                    // people stop for a moment now and then, the less practised ones more often
                    bool rest = Random.value < Mathf.Lerp(0.32f, 0.06f, Now) && !StandingInFire(pos);
                    _standUntil = rest ? Time.time + Random.Range(0.18f, 0.5f) : 0f;
                    _wanderTarget = PickWanderTarget(pos);
                    _nextWander = Mathf.Max(Time.time, _standUntil) + Random.Range(wanderInterval.x, wanderInterval.y);
                }
                Vector3 to = _wanderTarget - pos;
                to.y = 0f;
                if (to.sqrMagnitude > 0.04f && Time.time >= _standUntil) move = to.normalized;
            }

            if (_dodging == null && Time.time >= _beamFrom && Time.time < _beamUntil) move = _beamAway;
            else if (_dodging == null && falling == null) KeepAwayFromGuard(pos, ref move);

            // the same way out of a black hole and out of lava
            var hole = HoleToLeave(pos);
            var lava = hole == null && _dodging == null ? Trap.LavaAt(pos) : null;
            if (hole != null || lava != null)
            {
                Vector3 away = pos - (hole != null ? hole.transform.position : lava.transform.position);
                away.y = 0f;
                if (away.sqrMagnitude < 0.04f) away = fighter.Home - pos + new Vector3(0.1f, 0f, 0f);
                // the shore is in the way: slide along it
                Vector3 probe = pos + away.normalized;
                Vector3 back = fighter.Keep(probe) - probe;
                back.y = 0f;
                if (back.sqrMagnitude > 0.1f) away = away.normalized + back.normalized * 0.9f + new Vector3(away.z, 0f, -away.x).normalized * 0.8f;
                move = away.normalized;
                _nextWander = 0f;
            }
            else if (_dodging == null)
            {
                // poison gas closes in: into the clear before it is here. The less practised ones only go once they are in it
                Vector3 clear = BrawlGas.Free(pos, Mathf.Lerp(-0.5f, 0.9f, Now)) - pos;
                clear.y = 0f;
                if (clear.sqrMagnitude > 0.01f)
                {
                    move = clear.normalized;
                    _nextWander = 0f;
                }
            }

            fighter.MoveInput = new Vector2(move.x, move.z);

            Think(target);
            if (target == null || !target.IsAlive)
            {
                // nobody to shoot at (they are down): use the time to break a box
                var free = MayThrow && fighter.CanThrow && !Projectile.TwoTap(fighter.Kind) ? PickBox(pos) : null;
                if (free != null)
                {
                    Vector3 toBox = free.transform.position - pos;
                    toBox.y = 0f;
                    if (fighter.TryThrow(toBox, toBox.magnitude)) Reload();
                }
                return;
            }

            if (Projectile.TwoTap(fighter.Kind) && fighter.ActiveBolts.Count > 0)
            {
                TrySplit(target);
                return;
            }
            _splitting = null;
            if ((MayThrow && fighter.CanThrow) || (Time.time >= _nextUlti && fighter.CanUlti)) Throw(pos, target);
        }

        bool MayThrow => !_reloading && Time.time >= _nextThrow;
        float _nextUlti;

        /// <summary>This hero's first throw from a full hand is better than the others: Blaze's sets the ground on fire, Quill's is a whole handful.</summary>
        bool FullHandCounts => fighter.Kind == ShotKind.Fire || fighter.Mods.fullHand > 0;

        /// <summary>
        /// When the next throw comes. The clock starts once the hand is ready again, so a hero that reloads fast throws often,
        /// and one with several throws in hand sometimes empties it at once.
        /// </summary>
        void Think(Fighter target)
        {
            if (_reloading && fighter.CanThrow)
            {
                _reloading = false;
                bool quick = _handFull && Random.value < Of(burst) * My.burst;
                _nextThrow = Time.time + (quick ? Random.Range(0.03f, 0.25f) : ThinkTime + (_handFull ? 0.4f : 0f));
                // the first throw from a full hand is the good one: many wait for it
                if (FullHandCounts && !fighter.HandFull && Random.value < Of(patience))
                {
                    float reload = fighter.reloadTime * (fighter.HasBonus(BonusType.RapidFire) ? fighter.rapidFireCooldownMultiplier : 1f);
                    _nextThrow = Time.time + (fighter.maxAmmo - fighter.Ammo) * reload + ThinkTime * 0.5f;
                }
            }
            // a good moment doesn't last
            bool weak = target != null && target.IsAlive && (target.IsStunned || target.IsChilled || target.IsWindingUp);
            if (weak && !_reloading && _nextThrow > Time.time && fighter.CanThrow && Random.value < Of(punish) * 4f * Time.deltaTime) _nextThrow = Time.time;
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
                _holeMissed = Random.value > 0.35f + 0.65f * DodgeChance;
                _holeReactAt = Time.time + Of(reaction) * 1.8f;
            }
            return _holeMissed || Time.time < _holeReactAt ? null : hole;
        }

        Projectile _guardSeen;
        bool _guardStruck, _guardMissed;
        float _guardReactAt;

        /// <summary>The nearest of those who were sent after this bot (see Projectile.Guard.cs).</summary>
        Projectile GuardNear(Vector3 pos, float within)
        {
            Projectile best = null;
            for (int i = 0; i < Projectile.Guards.Count; i++)
            {
                var g = Projectile.Guards[i];
                if (g.Owner == null || g.Owner.team == fighter.team) continue;
                float far = Flat(g.transform.position - pos).magnitude;
                if (far > within) continue;
                within = far;
                best = g;
            }
            return best;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>It gives way while she comes close, and steps aside when she lifts her sting (if it notices in time).</summary>
        void KeepAwayFromGuard(Vector3 pos, ref Vector3 move)
        {
            var guard = GuardNear(pos, 3.2f);
            if (guard == null) { _guardSeen = null; return; }
            if (guard != _guardSeen || guard.GuardStrikes != _guardStruck)
            {
                // one look at every attack
                _guardSeen = guard;
                _guardStruck = guard.GuardStrikes;
                _guardMissed = Random.value > (_guardStruck ? DodgeChance : 0.45f + 0.5f * Now);
                _guardReactAt = Time.time + Of(reaction);
            }
            if (_guardMissed || Time.time < _guardReactAt) return;
            Vector3 away = Flat(pos - guard.transform.position), way;
            if (guard.GuardStrikes)
            {
                Vector3 d = guard.Direction;
                float side = away.x * d.z - away.z * d.x;
                way = new Vector3(d.z, 0f, -d.x) * (side >= 0f ? 1f : -1f);
            }
            else way = away.sqrMagnitude > 0.04f ? away.normalized : Vector3.right;
            // the shore is in the way: slide along it
            Vector3 probe = pos + way * 1.1f, back = Flat(fighter.Keep(probe) - probe);
            if (back.sqrMagnitude > 0.1f) way = guard.GuardStrikes ? -way : (way + back.normalized * 0.9f + new Vector3(way.z, 0f, -way.x) * 0.9f).normalized;
            move = way;
            _nextWander = 0f;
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
                    _boxMissed = Random.value > Of(awareness);
                }
                if (!_boxMissed) return box;
            }
            return null;
        }

        Vector3 PickWanderTarget(Vector3 from)
        {
            Vector3 target = fighter.AnyPoint();
            float depth = My.depth;
            for (int i = 0; depth >= 0f && i < 2; i++)
            {
                // of three places, the one closest to where it likes to stand
                Vector3 other = fighter.AnyPoint();
                if (Mathf.Abs(Depth(other) - depth) < Mathf.Abs(Depth(target) - depth)) target = other;
            }
            target = BrawlGas.Free(target, 1.2f);
            if (Random.value > Of(awareness)) return target;          // careless this time
            for (int i = 0; i < 8 && PathIsDangerous(from, target); i++)
                target = BrawlGas.Free(fighter.AnyPoint(), 1.2f);
            return target;
        }

        /// <summary>0 = as far back as it can walk, 1 = at the shore.</summary>
        float Depth(Vector3 p)
        {
            var arena = Arena.At(p);
            if (fighter.ground != null || arena == null) return My.depth;
            float along = Vector3.Dot(p - arena.IslandCenter(fighter.team), Arena.Forward(fighter.team));
            return Mathf.InverseLerp(-arena.backLimit, arena.WalkRadius, along);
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
                if (p.Owner == null || p.kind == ShotKind.Guard || p.Owner.team == fighter.team || _evaluated.Contains(p)) continue;
                if (fighter.safe || Flat(p.transform.position - pos).sqrMagnitude > 900f) continue;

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
                if (Random.value > DodgeChance) continue;                // didn't see it coming
                _dodging = p;
                _dodgeSide = Mathf.Abs(lateral) < 0.05f ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(lateral);
                _dodgeReactAt = Time.time + Of(reaction);
            }
        }

        readonly Dictionary<Fighter, int> _beamsSeen = new Dictionary<Fighter, int>();
        float _beamFrom, _beamUntil;
        Vector3 _beamAway;

        /// <summary>
        /// A beam is announced by its line, not by something that flies. While it charges this bot changes its way more often;
        /// once it is let go there is only a moment to step off the line.
        /// </summary>
        void LookForBeams(Vector3 pos)
        {
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f.team == fighter.team || !f.Charges || !f.IsAlive) continue;
                if (f.IsCharging) _nextWander = Mathf.Min(_nextWander, Time.time + Mathf.Lerp(0.9f, 0.4f, Now));
                if (!f.IsBeamLocked || (_beamsSeen.TryGetValue(f, out int seen) && seen == f.LockCount)) continue;
                _beamsSeen[f] = f.LockCount;
                Vector3 rel = pos - f.transform.position, d = f.BeamDirection;
                float along = Vector3.Dot(rel, d), lateral = rel.x * d.z - rel.z * d.x;
                if (along < 0f || along > f.BeamLength + 1f || Mathf.Abs(lateral) > f.BeamRadius(f.BeamIsUlti) + fighter.hitRadius + 0.3f) continue;
                if (Random.value > DodgeChance) continue;
                float side = Mathf.Abs(lateral) < 0.05f ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(lateral);
                Vector3 perp = new Vector3(d.z, 0f, -d.x) * side, probe = pos + perp * 1.2f;
                if ((fighter.Keep(probe) - probe).sqrMagnitude > 0.25f) perp = -perp;
                _beamAway = perp;
                _beamFrom = Time.time + Of(reaction) * 0.5f;    // the charge was seen long before
                _beamUntil = Time.time + 0.6f;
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

        /// <summary>
        /// Warp gates: throw backwards this time? More often when something stands in the way or the player is far back, close
        /// to where it comes out. The way through must hit the gate.
        /// </summary>
        bool TakeGate(Vector3 pos, Vector3 targetPos)
        {
            var arena = Arena.At(pos);
            if (arena == null || !arena.Warps || !arena.IntoOwnGate(fighter.team, pos, arena.Image(fighter.team, targetPos), out _)) return false;
            float chance = Of(gateChance);
            var a = new Vector2(pos.x, pos.z);
            var b = new Vector2(targetPos.x, targetPos.z);
            for (int i = 0; i < BonusBox.All.Count; i++)
                if (NearSegment(a, b, BonusBox.All[i].transform.position, BonusBox.All[i].radius + 0.3f)) { chance += 0.3f; break; }
            if (Mathf.Abs(targetPos.z) > Mathf.Abs(arena.IslandCenter(fighter.team).z)) chance += 0.12f;
            return Random.value < chance;
        }

        void Throw(Vector3 pos, Fighter target)
        {
            Vector3 targetPos = target.transform.position;
            bool gate = TakeGate(pos, targetPos);
            // through the gate the player seems to stand behind this bot
            Vector3 Seen(Vector3 p) => gate ? Arena.At(pos).Image(fighter.team, p) : p;
            float flight = fighter.Kind == ShotKind.Lob ? 0.9f : fighter.Charges ? 0f : Vector3.Distance(pos, Seen(targetPos)) / Mathf.Max(0.1f, fighter.projectileSpeed);
            if (gate) flight += Arena.WarpTime;
            float travel = flight + fighter.windup + fighter.extraWindup;
            float lead = Random.Range(Mathf.Lerp(0f, 0.5f, Now), Mathf.Lerp(0.5f, 1f, Now));
            Vector3 predicted = target.Keep(targetPos + target.Velocity * (travel * lead));

            Vector3 dir = Seen(predicted) - pos;
            dir.y = 0f;
            float distance = dir.magnitude;
            float error = Of(aimError) * My.aim;
            dir = Quaternion.Euler(0f, Random.Range(-error, error), 0f) * dir;

            // splitter: sometimes aim beside the target and catch it with the split
            if (fighter.Kind == ShotKind.Splitter && Random.value < splitShotChance * Mathf.Lerp(0.4f, 1.1f, Now) && distance > 4f)
            {
                Vector3 side = new Vector3(dir.z, 0f, -dir.x).normalized * (Random.value < 0.5f ? -1f : 1f);
                dir = Seen(predicted) + side * Random.Range(2f, 4f) - pos;
                dir.y = 0f;
            }

            // a full ulti goes at the player, never at a box, and better players wait for a good moment
            bool moment = Vector3.Distance(pos, targetPos) < 8f || target.IsStunned || target.IsChilled || target.IsWindingUp || Random.value < 0.35f;
            Vector3 throwAt = dir;
            float throwFar = distance;
            if (fighter.CanUlti && Time.time >= _nextUlti)
            {
                _nextUlti = Time.time + 0.15f;
                if (fighter.Lobs(true) && !fighter.SecondUlti)
                {
                    // it lands on a spot: a trap a step ahead of them, a slow bomb where they are
                    moment |= Random.value < 0.5f;
                    Vector3 spot = target.Keep(targetPos + target.Velocity * Random.Range(0.2f, 0.7f));
                    dir = Seen(spot) - pos;
                    dir.y = 0f;
                    distance = dir.magnitude;
                }
                if (moment && fighter.TryUlti(dir, distance))
                {
                    if (!_reloading) _nextThrow = Time.time + fighter.windup + fighter.extraWindup + Random.Range(0.25f, 0.6f);
                    if (!fighter.Lobs(true) && !fighter.SecondUlti) Warn(dir, true);
                    return;
                }
            }
            if (!MayThrow || !fighter.CanThrow) return;
            dir = throwAt;
            distance = throwFar;

            // somebody hunts this bot: often the next throw is for her, more often the closer she is
            var guard = GuardNear(pos, 6.5f);
            if (guard != null && Random.value < Mathf.Lerp(0.75f, 0.35f, Flat(guard.transform.position - pos).magnitude / 6.5f))
            {
                dir = Quaternion.Euler(0f, Random.Range(-error, error), 0f) * Flat(guard.transform.position - pos);
                if (!fighter.TryThrow(dir, dir.magnitude)) return;
                Reload();
                Warn(dir);
                return;
            }

            // sometimes the nearest bonus box is the better target
            var box = Random.value < boxInterest * My.box ? PickBox(pos) : null;
            if (box != null)
            {
                dir = box.transform.position - pos;
                dir.y = 0f;
                distance = dir.magnitude;
            }
            if (!fighter.TryThrow(dir, distance)) return;
            Reload();
            Warn(dir);
        }

        void Reload()
        {
            _reloading = true;
            _handFull = fighter.Ammo >= 2f; // the throw itself is taken off when it leaves the hand
        }

        void Warn(Vector3 dir, bool ulti = false)
        {
            if (telegraph == null || fighter.Kind == ShotKind.Lob || fighter.Charges) return;   // a beam shows its own line
            telegraph.SetFan(fighter, ulti);
            telegraph.Flash(fighter.transform, dir, fighter.Reach(fighter.range), fighter.windup + fighter.extraWindup + 0.08f);
        }

        Projectile _splitting;
        float _splitAt;

        /// <summary>Splits a flying bolt once the target is beside it and within reach of the shards, a little late like a thumb.</summary>
        void TrySplit(Fighter target)
        {
            if (_splitting != null)
            {
                if (Time.time < _splitAt) return;
                _splitting = null;
                fighter.TriggerSplit();
                return;
            }
            float reach = fighter.Champion != null ? fighter.Champion.childRange : 8f;
            bool hole = fighter.Kind == ShotKind.Void;
            if (hole) reach = 1.36f * fighter.Mods.holeSize; // close enough to be dragged in properly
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
                    _splitting = bolt;
                    _splitAt = Time.time + Random.Range(0f, Of(splitDelay));
                    return;
                }
            }
        }
    }
}
