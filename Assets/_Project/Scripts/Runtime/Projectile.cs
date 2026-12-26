using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A champion's shot. No physics: it checks circles on the ground plane every frame, so it can never
    /// tunnel through a target. The 'kind' decides how it flies (see ShotKind).
    /// Multiplayer rule: a phone only applies hits to the fighter it controls; for the other phone's fighter
    /// it waits to be told.
    /// </summary>
    public partial class Projectile : MonoBehaviour
    {
        public static readonly List<Projectile> Active = new List<Projectile>();

        [Header("Setup")]
        public ShotKind kind;
        public Transform spinVisual;
        public TrailRenderer trail;
        public Material guideMaterial;
        public ParticleSystem sparkles;
        [Tooltip("Optional: renderers that take the thrower's team colour.")]
        public Renderer[] tintRenderers;
        [Tooltip("Effect in this shot's own colours, shown where it hits, breaks or splits (on top of the common hit effect).")]
        public GameObject impactVfx;
        [Tooltip("Lobbed shots, optional: shown where it lands instead of the usual explosion (mud, lightning).")]
        public GameObject landVfx;
        [Tooltip("Optional: sticks to the face of whoever it hits (a pie).")]
        public FaceSplat faceSplat;
        [Tooltip("The trail takes the thrower's team colour.")]
        public bool tintTrail;

        [Header("Tuning")]
        public float radius = 0.35f;
        public float spinSpeed = 1100f;
        [Tooltip("A miss that passes closer than this (beyond the hit radius) counts as a dodge.")]
        public float nearMissDistance = 0.9f;
        [Tooltip("Multiplayer: when this reaches the other player, it waits this long (hidden) for their phone to confirm the hit.")]
        public float confirmWait = 0.3f;
        [Tooltip("Size multiplier when thrown with the champion's special bonus (straight shots and boomerangs).")]
        public float powerScale = 1.7f;

        [Header("Ground patches (fire / frost)")]
        [Tooltip("Fire: one patch where the shot lands. Frost: a line of patches along its path.")]
        public FirePatch firePatchPrefab;
        [Tooltip("Frost: distance between patches of the trail.")]
        public float patchSpacing = 0.9f;
        [Tooltip("Fire: size of the patch left at the point of impact (x the prefab's radius).")]
        public float impactPatchScale = 1.6f;
        [Tooltip("Whoever it hits is frozen in a block of ice for this many seconds. The next hit breaks it. (Frost's ulti; 0 = never.)")]
        public float freezeTime;

        [Header("Boomerang")]
        public float returnSpeedMultiplier = 1.25f;
        public float catchDistance = 0.9f;

        [Header("Splitter")]
        public float[] splitAngles = { -90f, 90f };
        [Tooltip("Used with the special bonus.")]
        public float[] powerSplitAngles = { -90f, -45f, 45f, 90f };
        [Tooltip("The bolt can't be split before it has flown this far.")]
        public float minSplitDistance = 1.5f;

        [Header("Void")]
        [Tooltip("Opens where the shot is stopped, or where it hits.")]
        public BlackHole holePrefab;

        [Header("Lob")]
        public float lobHeight = 4.5f;
        public float blastRadius = 1.7f;
        public float powerBlastScale = 1.5f;
        [Tooltip("Shortest and longest time in the air.")]
        public Vector2 flightTime = new Vector2(0.6f, 1.15f);
        [Tooltip("Ring shown on the ground where it will land.")]
        public Transform groundMarker;
        public Transform groundShadow;
        [Tooltip("A bomb that hits nothing hops on this many times.")]
        public int bounces = 2;
        [Tooltip("How far each hop carries it forward.")]
        public float[] bounceDistance = { 2.8f, 2.2f };
        [Tooltip("Damage of each hop, as a share of the first blast.")]
        public float[] bounceDamage = { 0.6f, 0.35f };
        public float bounceFlight = 0.53f;
        public float bounceHeight = 2.15f;
        [Tooltip("Blast radius of a hop, as a share of the first blast.")]
        public float bounceRadius = 0.85f;
        [Tooltip("Ulti shots: how far it can be thrown (0 = as far as the hero's other shots).")]
        public float lobRange;
        [Tooltip("Outer part of the blast: from this share of the radius on, only this much of the damage.")]
        [Range(0f, 1f)] public float edgeFrom = 1f, edgeDamage = 1f;
        [Tooltip("A second ring closes in on the landing ring while it falls.")]
        public bool countdown;
        [Tooltip("It doesn't explode: this trap stays where it lands.")]
        public Trap leavesTrap;
        [Tooltip("Optional: an explosion of its own, and the blast radius that was made for.")]
        public GameObject blastVfx;
        public float blastVfxRadius = 3f;

        [Header("Rolling ball")]
        [Tooltip("At its full size: how much bigger than at the start, how much harder it hits, and after how many metres that is.")]
        public float growSize = 2.6f;
        public float growDamage = 2.2f, growDistance = 10f;

        [Header("Bee")]
        [Tooltip("Degrees per second it can turn towards its target.")]
        public float turnRate = 38f;
        [Tooltip("Metres it flies straight on, the way it was thrown, before it turns towards anybody.")]
        public float straightFor = 4f;
        public Transform[] wings = new Transform[0];

        [Header("One of a row (an ulti that comes in several shots)")]
        [Tooltip("Every shot of the row that has hit already makes the next one this much stronger (0.4 = +40%, then +80%).")]
        public float strongerEach;

        [Header("Beam")]
        [Tooltip("One for each half of a beam that goes through a warp gate (the second one is switched off otherwise).")]
        public LineRenderer[] beams = new LineRenderer[0];
        public float beamTime = 0.42f;
        [Tooltip("How much wider the light is than what it hits.")]
        public float beamLook = 1.5f;

        /// <summary>Id shared by both phones in a multiplayer match (unique per thrower).</summary>
        [System.NonSerialized] public int NetId;

        public int Volley { get; private set; }
        public Fighter Owner { get; private set; }
        public Vector3 Direction { get; private set; }
        public float Speed { get; private set; }
        public float Range { get; private set; }
        public float Damage { get; private set; }
        public bool Power { get; private set; }
        public bool Ulti { get; private set; }
        /// <summary>What a hit does to this fighter right now (a boomerang may be sharper on the way back, and some boosts punish the stunned, or those far away).</summary>
        float HitDamage(Fighter victim) => victim.Hurt(Damage * (_returning ? _mods.returnDamage : 1f) * Owner.Against(victim, _mods));
        /// <summary>Flies on after a hit: boomerangs, snowballs with the right power-up, and somebody who was sent out.</summary>
        bool FliesOn => kind == ShotKind.Boomerang || kind == ShotKind.Beam || kind == ShotKind.Guard || (_mods.pierce && (kind == ShotKind.Frost || kind == ShotKind.Straight));
        /// <summary>Breaks its way through boxes: what flies on, and a boulder.</summary>
        bool ThroughBoxes => FliesOn || (kind == ShotKind.Roller && Ulti);
        /// <summary>One of several quills that left the hand together, and not the one in the middle: it keeps quiet when it misses.</summary>
        bool _oneOfMany;
        /// <summary>Lobbed shots: the landing point.</summary>
        public Vector3 Target { get; private set; }
        public bool IsReturning => _returning;
        /// <summary>Shots that wait for a second tap: the bolt that splits, and the orb that becomes a black hole.</summary>
        public static bool TwoTap(ShotKind kind) => kind == ShotKind.Splitter || kind == ShotKind.Void;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        float _travelled, _hold, _life, _patchTravel;
        float _lobT, _lobFlight = 1f, _baseDamage, _baseBlast;
        float _splitDelay, _splitTotal = .24f;
        LineRenderer _guide;
        int _bounced;
        Vector3 _origin;
        FirePatch _lastIce;
        bool _iceTrail, _burns, _catch;
        BoostMods _mods = BoostMods.None;
        bool _done, _returning, _waitingForEnd;
        /// <summary>Warp gates: it went through one (a shot does that once), and the seconds until it comes out.</summary>
        bool _warped;
        float _warpLeft;
        /// <summary>Lobbed through the gate: where it goes in, and the parts of its time when it does and when it is out again.</summary>
        bool _lobThrough;
        Vector3 _lobGate;
        float _lobIn, _lobOut;
        readonly HashSet<Fighter> _touched = new HashSet<Fighter>();
        readonly HashSet<Fighter> _passed = new HashSet<Fighter>();
        readonly HashSet<BonusBox> _pierced = new HashSet<BonusBox>();
        Transform _closing;

        void OnEnable() => Active.Add(this);
        void OnDisable()
        {
            Active.Remove(this);
            Guards.Remove(this);
        }

        public void Launch(Fighter owner, ShotSpec spec)
        {
            Owner = owner;
            Volley = spec.localVolley;
            Vector3 dir = spec.direction;
            dir.y = 0f;
            Direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            Speed = spec.speed;
            Range = spec.range;
            Damage = spec.damage;
            Power = spec.power;
            Ulti = spec.ulti;
            _catch = spec.volleyStart && !spec.ulti;
            _iceTrail = kind == ShotKind.Frost && spec.marksGround;
            _burns = kind == ShotKind.Fire && spec.marksGround;
            Target = spec.target;
            _origin = spec.origin;
            _baseDamage = Damage;
            _oneOfMany = kind == ShotKind.Quills && !spec.volleyStart;
            transform.rotation = Quaternion.LookRotation(Direction);

            _mods = owner.Mods;
            Grow(spec.slot == 1 ? _mods.shardSize : _mods.shotSize);
            blastRadius *= _mods.blast;

            if (Power)
            {
                if (kind == ShotKind.Lob) blastRadius *= powerBlastScale;
                else if (GrowsWithPower) Grow(powerScale);
                else
                {
                    // a stronger fireball, snowball or bolt looks the part (its reach is the same)
                    if (spinVisual != null) spinVisual.localScale *= 1.3f;
                    if (trail != null) trail.widthMultiplier *= 1.4f;
                }
            }
            if (kind == ShotKind.Fire && !Ulti)
            {
                // everybody can see which one will set the ground on fire
                float look = _burns ? 1.18f : 0.8f;
                if (spinVisual != null) spinVisual.localScale *= look;
                if (trail != null) trail.widthMultiplier *= look;
            }

            if (kind == ShotKind.Roller)
            {
                _smallRadius = radius;
                _smallLook = spinVisual != null ? spinVisual.localScale : Vector3.one;
                _grownAt = Ulti ? 1f : Power ? 0.5f : 0f;
                Swell();
            }
            foreach (var beam in beams) if (beam != null) beam.enabled = false;

            Color teamColor = GameFeel.Instance != null ? GameFeel.Instance.ColorOf(owner.team) : Color.white;
            if (tintRenderers != null)
            {
                var block = new MaterialPropertyBlock();
                foreach (var r in tintRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, teamColor);
                    r.SetPropertyBlock(block);
                }
            }
            if (tintTrail && trail != null)
            {
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.Lerp(teamColor, Color.white, 0.5f), 0f), new GradientColorKey(teamColor, 1f) },
                          new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = g;
            }

            // Shards warn on both phones before moving or testing collisions.
            if (spec.slot == 1)
            {
                _splitDelay = _splitTotal = .24f * _mods.shardDelay;
                if (guideMaterial != null)
                {
                    _guide = CreateGuide(teamColor, 2);
                    _guide.SetPosition(0, _origin);
                    _guide.SetPosition(1, _origin + Direction * Range);
                    if (trail != null) trail.widthMultiplier *= 1.35f;
                }
            }

            if (kind == ShotKind.Guard) StartGuard();

            _baseBlast = blastRadius;
            if (kind == ShotKind.Lob)
            {
                Vector3 flat = Target - _origin;
                flat.y = 0f;
                var arena = Here;
                _lobThrough = arena != null && arena.Warps && Vector3.Dot(flat, Direction) < 0f; // lands in front of someone who threw it back
                Vector3 seen = _lobThrough ? arena.Image(owner.team, Target) : Target;
                if (_lobThrough) { flat = seen - _origin; flat.y = 0f; }
                _lobFlight = Mathf.Clamp(flat.magnitude / Mathf.Max(1f, Speed), flightTime.x, flightTime.y) * _mods.flight;
                if (_lobThrough)
                {
                    arena.IntoOwnGate(owner.team, _origin, seen, out _lobGate);
                    Vector3 first = _lobGate - _origin;
                    first.y = 0f;
                    float whole = _lobFlight + Arena.WarpTime;
                    _lobIn = Mathf.Max(0.12f, _lobFlight * first.magnitude / Mathf.Max(0.1f, flat.magnitude)) / whole;
                    _lobOut = _lobIn + Arena.WarpTime / whole;
                    _lobFlight = whole;
                }
                if (groundMarker != null)
                {
                    groundMarker.SetParent(transform.parent, true);
                    groundMarker.position = new Vector3(Target.x, 0.07f, Target.z);
                    groundMarker.rotation = Quaternion.Euler(90f, 0f, 0f);
                    groundMarker.localScale = Vector3.one * (blastRadius * 2f);
                    var mr = groundMarker.GetComponent<Renderer>();
                    if (mr != null)
                    {
                        var block = new MaterialPropertyBlock();
                        mr.GetPropertyBlock(block);
                        block.SetColor(BaseColorId, teamColor);
                        mr.SetPropertyBlock(block);
                        if (countdown)
                        {
                            _closing = Instantiate(mr, transform.parent).transform;
                            for (int i = _closing.childCount - 1; i >= 0; i--) Destroy(_closing.GetChild(i).gameObject);
                            _closing.position = groundMarker.position + Vector3.up * 0.01f;
                            block.SetColor(BaseColorId, Color.white);
                            _closing.GetComponent<Renderer>().SetPropertyBlock(block);
                        }
                    }
                }
            }
        }

        /// <summary>With the special boost and as an ulti these are bigger. The others only look stronger.</summary>
        bool GrowsWithPower => kind == ShotKind.Straight || kind == ShotKind.Boomerang || kind == ShotKind.Beam;

        /// <summary>
        /// Asked of the prefab: half the width this shot will have for somebody with these boosts, the same steps as in Launch. The aim line
        /// is drawn that wide, so what it covers is what gets hit (AimIndicator.SetFan).
        /// </summary>
        public float RadiusWith(BoostMods mods, bool power) => radius * mods.shotSize * (power && GrowsWithPower ? powerScale : 1f);

        /// <summary>Bigger to look at and bigger to hit with.</summary>
        void Grow(float scale)
        {
            if (Mathf.Approximately(scale, 1f)) return;
            radius *= scale;
            if (spinVisual != null) spinVisual.localScale *= scale;
            foreach (var ribbon in GetComponentsInChildren<TrailRenderer>()) ribbon.widthMultiplier *= scale;
        }

        LineRenderer CreateGuide(Color tint, int points)
        {
            var line = gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = guideMaterial;
            line.useWorldSpace = true;
            line.positionCount = points;
            line.startColor = Color.Lerp(tint, Color.white, .15f);
            line.endColor = tint;
            line.startWidth = .32f;
            line.endWidth = .17f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        /// <summary>Moves the projectile ahead along its path (used to make up for network delay).</summary>
        public void Advance(float seconds)
        {
            // Never skip the warning or advance a shard past a nearby defender.
            if (seconds <= 0f || _splitDelay > 0f || kind == ShotKind.Beam || kind == ShotKind.Guard) return;
            if (kind == ShotKind.Lob)
            {
                _lobT = Mathf.Min(_lobT + seconds / _lobFlight, 0.6f);
                return;
            }
            float distance = Mathf.Min(Speed * seconds, Range * 0.5f);
            if (IntoGate(transform.position, transform.position + Direction * distance, out Vector3 gate))
            {
                // what is left of the delay comes off the time in the gate, but there is always some warning
                float before = Vector3.Distance(transform.position, gate) / Mathf.Max(0.1f, Speed);
                EnterGate(gate);
                _warpLeft = Mathf.Max(Arena.WarpTime * 0.5f, _warpLeft - (seconds - before));
                return;
            }
            transform.position += Direction * distance;
            _travelled += distance;
            if (_iceTrail) DropPatches(distance);
        }

        // The visible shot leaves the palm and settles onto the authoritative path.
        // Keep the collider, range, aim guide and network origin on that path throughout.
        const float ReleaseDuration = .075f;
        Vector3 _spinRest, _releaseOffset;
        float _releaseTime;

        public void StartAtHand(Vector3 point)
        {
            if (!spinVisual || spinVisual == transform || !spinVisual.parent || kind == ShotKind.Beam) return;
            _spinRest = spinVisual.localPosition;
            _releaseOffset = spinVisual.parent.InverseTransformPoint(point) - _spinRest;
            _releaseTime = ReleaseDuration;
            spinVisual.localPosition = _spinRest + _releaseOffset;
        }

        void LateUpdate()
        {
            if (_releaseTime <= 0f || !spinVisual) return;
            _releaseTime = Mathf.Max(0, _releaseTime - Time.deltaTime);
            spinVisual.localPosition = _spinRest + _releaseOffset * Mathf.SmoothStep(0, 1, _releaseTime / ReleaseDuration);
        }

        void Update()
        {
            if (_done || Owner == null) return;
            if (_hold > 0f)
            {
                // waiting for the other phone (hit confirmation, or the split of a bolt)
                _hold -= Time.unscaledDeltaTime;
                if (_hold > 0f) return;
                if (_waitingForEnd) { Despawn(); return; }
                SetVisible(true);
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_splitDelay > 0f)
            {
                _splitDelay -= dt;
                if (_splitDelay > 0f)
                {
                    if (_guide != null) _guide.widthMultiplier = 1f + .55f * Mathf.Sin(_splitDelay * Mathf.PI / _splitTotal);
                    return;
                }
                if (_guide != null) _guide.enabled = false;
                dt = -_splitDelay;
            }
            if (_warpLeft > 0f)
            {
                _warpLeft -= dt;
                if (_warpLeft > 0f) return;
                LeaveGate();
                dt = Mathf.Max(0.0001f, -_warpLeft);
                _warpLeft = 0f;
            }
            _life += dt;

            if (kind == ShotKind.Lob)
            {
                UpdateLob(dt);
                return;
            }
            if (kind == ShotKind.Beam)
            {
                UpdateBeam(dt);
                return;
            }
            if (kind == ShotKind.Guard)
            {
                UpdateGuard(dt);
                return;
            }
            if (kind == ShotKind.Seeker) Steer(dt);

            if (_returning)
            {
                Vector3 home = Owner.transform.position;
                home.y = transform.position.y;
                Vector3 back = home - transform.position;
                bool caught = back.magnitude <= catchDistance;
                if (caught || _life > 8f)
                {
                    if (caught && _catch) Owner.CaughtShot();
                    Despawn();
                    return;
                }
                Direction = back.normalized;
            }

            float step = Speed * (_returning ? returnSpeedMultiplier : 1f) * dt;
            Vector3 from = transform.position;
            Vector3 to = from + Direction * step;
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            var dir2 = new Vector2(Direction.x, Direction.z);

            // boxes block the way out (a returning boomerang flies over them)
            if (!_returning)
            {
                for (int i = 0; i < BonusBox.All.Count; i++)
                {
                    var box = BonusBox.All[i];
                    if (_pierced.Contains(box)) continue;
                    var c = new Vector2(box.transform.position.x, box.transform.position.z);
                    Vector2 closest = Closest(a, b, c);
                    if ((c - closest).sqrMagnitude > (radius + box.radius) * (radius + box.radius)) continue;

                    var point = new Vector3(closest.x, from.y, closest.y);
                    if (ThroughBoxes && kind != ShotKind.Boomerang)
                    {
                        _pierced.Add(box);
                        DamageBox(box, point); // may take it out of the list
                        i--;
                        continue;
                    }
                    transform.position = point;
                    DamageBox(box, point);
                    if (kind == ShotKind.Boomerang) StartReturn();
                    else if (TwoTap(kind)) SplitOrWait(point);
                    else { ImpactPatch(point); Despawn(); }
                    return;
                }
            }

            if (Guards.Count > 0 && MeetsGuard(a, b, from.y)) return;

            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f.team == Owner.team || !f.IsAlive || f.IsInvulnerable || _touched.Contains(f)) continue;

                var c = new Vector2(f.transform.position.x, f.transform.position.z);
                Vector2 closest = Closest(a, b, c);
                if ((c - closest).sqrMagnitude <= (radius + f.hitRadius) * (radius + f.hitRadius))
                {
                    _touched.Add(f);
                    var point = new Vector3(closest.x, from.y, closest.y);
                    if (f.isRemote)
                    {
                        // the other player's phone decides whether they were hit
                        if (FliesOn) continue;
                        transform.position = point;
                        _hold = confirmWait;
                        SetVisible(false);
                        return;
                    }
                    if (!FliesOn) transform.position = point;
                    HitFighter(f, point, Direction);
                    if (FliesOn) continue;
                    ImpactPatch(point);
                    Despawn();
                    return;
                }

                // flew past without touching: was it close enough to call it a dodge?
                if (kind != ShotKind.Boomerang && !_passed.Contains(f) && Vector2.Dot(c - b, dir2) < 0f && Vector2.Dot(c - a, dir2) >= 0f)
                {
                    _passed.Add(f);
                    float lateral = Mathf.Abs(dir2.x * (c.y - a.y) - dir2.y * (c.x - a.x));
                    if (!_oneOfMany && lateral < radius + f.hitRadius + nearMissDistance && GameFeel.Instance != null)
                        GameFeel.Instance.PlayNearMiss(f, Owner);
                }
            }

            if (!_returning && IntoGate(from, to, out Vector3 into))
            {
                EnterGate(into);
                return;
            }
            transform.position = to;
            _travelled += step;
            if (kind == ShotKind.Roller) Roll(step);
            else if (spinVisual != null) spinVisual.Rotate(0f, spinSpeed * dt, 0f, Space.Self);
            if (_iceTrail) DropPatches(step);
            if (_returning) return;

            bool outside = Here != null && (!Here.Contains(to, 0.4f) || (!_warped && Here.PastFarGate(Owner.team, to)));
            if (_travelled < Range && !outside) return;
            if (kind == ShotKind.Boomerang) StartReturn();
            else if (TwoTap(kind)) SplitOrWait(to);
            else Expire();
        }

        // ------------------------------------------------------------------ rolling ball

        float _smallRadius, _grownAt;
        Vector3 _smallLook;

        /// <summary>As big, and as hard, as the way it has rolled makes it.</summary>
        void Swell()
        {
            float k = Mathf.Clamp01(_grownAt + _travelled / Mathf.Max(0.5f, growDistance * _mods.grow));
            float size = Mathf.Lerp(1f, growSize, k);
            radius = _smallRadius * size;
            Damage = Mathf.Round(_baseDamage * Mathf.Lerp(1f, growDamage, k) * 10f) * 0.1f;
            if (spinVisual == null) return;
            spinVisual.localScale = _smallLook * size;
            _spinRest = new Vector3(0f, radius - transform.position.y + 0.02f, 0f);     // it stays on the ground
            if (_releaseTime <= 0f) spinVisual.localPosition = _spinRest;
        }

        void Roll(float step)
        {
            Swell();
            if (spinVisual != null) spinVisual.Rotate(step / Mathf.Max(0.05f, radius) * Mathf.Rad2Deg, 0f, 0f, Space.Self);
            if (trail != null) trail.widthMultiplier = radius * 1.7f;
        }

        // ------------------------------------------------------------------ bee

        /// <summary>Turns towards the nearest opponent in front of it. Once it is past them it flies on straight.</summary>
        void Steer(float dt)
        {
            if (spinVisual != null)
            {
                float beat = Mathf.Sin(_life * 75f);
                for (int i = 0; i < wings.Length; i++)
                    if (wings[i] != null) wings[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (18f + 34f * beat));
                if (_releaseTime <= 0f) spinVisual.localPosition = new Vector3(Mathf.Sin(_life * 9f) * 0.09f, Mathf.Sin(_life * 13f) * 0.1f, 0f);
            }
            if (_travelled < straightFor && !_warped) return;
            Fighter target = null;
            float nearest = 95f;
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f.team == Owner.team || !f.IsAlive || f.IsInvulnerable) continue;
                Vector3 to = f.transform.position - transform.position;
                to.y = 0f;
                float angle = Vector3.Angle(Direction, to);
                if (angle >= nearest) continue;
                nearest = angle;
                target = f;
            }
            if (target == null) return;
            Vector3 way = target.transform.position - transform.position;
            way.y = 0f;
            if (way.sqrMagnitude < 0.01f) return;
            Direction = Vector3.RotateTowards(Direction, way.normalized, turnRate * _mods.turn * Mathf.Deg2Rad * dt, 0f).normalized;
            transform.rotation = Quaternion.LookRotation(Direction);
        }

        // ------------------------------------------------------------------ beam

        bool _struck;
        float _beamWait;
        Vector3 _beamFrom;
        float _beamLength;
        readonly float[] _beamLit = { -1f, -1f };
        bool _fromHand;

        /// <summary>It is there at once, from the hand to its end, and everything on the way is hit. What stays is only light.</summary>
        void UpdateBeam(float dt)
        {
            if (!_struck)
            {
                _struck = true;
                Vector3 from = _origin;
                float length = Range;
                var arena = Here;
                if (arena != null && arena.Warps)
                {
                    if (arena.IntoOwnGate(Owner.team, from, from + Direction * length, out Vector3 gate))
                    {
                        // through the thrower's gate: the other half comes out of the other gate a moment later
                        gate.y = from.y;
                        _warped = true;
                        _beamFrom = gate + arena.Skip(Owner.team);
                        _beamLength = arena.WayAfterGate(Direction);
                        _beamWait = Arena.WarpTime;
                        if (WarpCourt.Instance != null) WarpCourt.Instance.Pass(Owner.team, gate, _beamFrom, Direction, _beamLength, radius);
                        length = Vector3.Distance(from, gate);
                    }
                    else length = Mathf.Min(length, arena.ToFarGate(Owner.team, from, Direction));
                }
                Strike(from, length, 0);
            }
            if (_beamWait > 0f)
            {
                _beamWait -= dt;
                if (_beamWait <= 0f)
                {
                    if (WarpCourt.Instance != null) WarpCourt.Instance.Out(Owner.team, _beamFrom, Direction);
                    Strike(_beamFrom, _beamLength, 1);
                }
            }
            bool any = _beamWait > 0f;
            for (int i = 0; i < beams.Length && i < _beamLit.Length; i++)
            {
                if (_beamLit[i] < 0f || beams[i] == null) continue;
                _beamLit[i] += dt / Mathf.Max(0.05f, beamTime);
                float t = _beamLit[i];
                if (t >= 1f) { beams[i].enabled = false; continue; }
                any = true;
                // bursts open, stands for a moment, and closes to a thread
                float open = t < 0.16f ? Mathf.Lerp(0.35f, 1.18f, t / 0.16f) : t < 0.3f ? Mathf.Lerp(1.18f, 1f, (t - 0.16f) / 0.14f) : Mathf.Pow(1f - (t - 0.3f) / 0.7f, 1.6f);
                beams[i].widthMultiplier = radius * 2f * beamLook * open;
                if (i == 0 && _fromHand) beams[0].SetPosition(0, Hand());
                beams[i].startColor = beams[i].endColor = new Color(1f, 1f, 1f, 1f - t);
            }
            // it waits a little for the other phone to say whether it hit
            if (!any && _life > 1.1f) Despawn();
        }

        void Strike(Vector3 from, float length, int half)
        {
            Vector3 to = from + Direction * length;
            // the light comes out of what he holds, not out of his chest (unless he has moved on, like for an aftershock); what it
            // hits and the line that announced it are the same way (AimIndicator.LayBeam)
            Vector3 hand = half == 0 ? Hand() : from;
            if (half == 0) _fromHand = (hand - from).sqrMagnitude < 2.6f;
            if (half == 0 && _fromHand) from = new Vector3(hand.x, from.y, hand.z);
            if (half < beams.Length && beams[half] != null)
            {
                beams[half].enabled = true;
                beams[half].positionCount = 2;
                beams[half].SetPosition(0, half == 0 && _fromHand ? hand : from - Direction * (half == 0 ? 0.1f : 0f));
                beams[half].SetPosition(1, to);
                beams[half].widthMultiplier = 0f;
                _beamLit[half] = 0f;
            }
            if (sparkles != null) Shower(half == 0 && _fromHand ? hand : from, to);
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f.team == Owner.team || !f.IsAlive || f.IsInvulnerable || f.isRemote || _touched.Contains(f)) continue;
                var c = new Vector2(f.transform.position.x, f.transform.position.z);
                Vector2 closest = Closest(a, b, c);
                float off = (c - closest).magnitude;
                if (off <= radius + f.hitRadius)
                {
                    _touched.Add(f);
                    HitFighter(f, new Vector3(closest.x, from.y, closest.y), Direction);
                }
                else if (off < radius + f.hitRadius + nearMissDistance && GameFeel.Instance != null) GameFeel.Instance.PlayNearMiss(f, Owner);
            }
            if (Guards.Count > 0) MeetsGuard(a, b, from.y);
            for (int i = BonusBox.All.Count - 1; i >= 0; i--)
            {
                if (i >= BonusBox.All.Count) continue;
                var box = BonusBox.All[i];
                if (_pierced.Contains(box)) continue;
                var c = new Vector2(box.transform.position.x, box.transform.position.z);
                Vector2 closest = Closest(a, b, c);
                if ((c - closest).magnitude > radius + box.radius) continue;
                _pierced.Add(box);
                DamageBox(box, new Vector3(closest.x, from.y, closest.y));
            }
            transform.position = to;
            Impact(to);
        }

        Vector3 Hand() => Owner != null ? Owner.ReleasePoint(_origin) : _origin;

        /// <summary>Sparks all along the beam.</summary>
        void Shower(Vector3 from, Vector3 to)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(Vector3.Distance(from, to) * 3.2f), 8, 60);
            var at = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                Vector3 off = Random.insideUnitSphere * radius;
                at.position = Vector3.Lerp(from, to, (i + Random.value) / n) + off;
                at.velocity = off * 5f + Vector3.up * Random.Range(0.2f, 1.6f) + Direction * Random.Range(0f, 3f);
                sparkles.Emit(at, 1);
            }
        }

        static Vector2 Closest(Vector2 a, Vector2 b, Vector2 c)
        {
            float t = Mathf.Clamp01(Vector2.Dot(c - a, b - a) / Mathf.Max(0.0001f, (b - a).sqrMagnitude));
            return a + (b - a) * t;
        }

        // ------------------------------------------------------------------ warp gates

        /// <summary>It is between the two gates right now.</summary>
        public bool InGate => _warpLeft > 0f || _lobHidden;
        /// <summary>It went through its thrower's gate, so it comes from behind.</summary>
        public bool Warped => _warped;

        /// <summary>The arena it flies in.</summary>
        Arena Here => Arena.At(transform.position);

        bool IntoGate(Vector3 from, Vector3 to, out Vector3 at)
        {
            at = from;
            return !_warped && Owner != null && Here != null && Here.IntoOwnGate(Owner.team, from, to, out at);
        }

        /// <summary>
        /// Gone at the thrower's gate. It waits out of sight at the other one, which shows for WarpTime where it will come out
        /// and which way it will fly (WarpCourt).
        /// </summary>
        void EnterGate(Vector3 at)
        {
            _warped = true;
            _warpLeft = Arena.WarpTime;
            Vector3 exit = at + Here.Skip(Owner.team);
            float way = Here.WayAfterGate(Direction);
            Range = _travelled + way;
            ShowInGate(false);
            bool lob = kind == ShotKind.Lob;
            if (WarpCourt.Instance != null) WarpCourt.Instance.Pass(Owner.team, at, exit, Direction, lob ? 0f : way, lob ? blastRadius * 0.4f : radius);
            transform.position = exit;
        }

        void LeaveGate()
        {
            ShowInGate(true);
            if (WarpCourt.Instance != null) WarpCourt.Instance.Out(Owner.team, transform.position, Direction);
        }

        void ShowInGate(bool visible)
        {
            SetVisible(visible);
            foreach (var ribbon in GetComponentsInChildren<TrailRenderer>())
            {
                ribbon.Clear(); // or it would draw a line from one gate to the other
                ribbon.emitting = visible;
            }
            foreach (var bits in GetComponentsInChildren<ParticleSystem>())
            {
                if (visible) { bits.Clear(); bits.Play(); }
                else bits.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (visible && _guide != null) _guide.enabled = kind == ShotKind.Lob;
            if (groundShadow != null) groundShadow.gameObject.SetActive(visible);
        }

        // ------------------------------------------------------------------ hits

        void Impact(Vector3 point)
        {
            if (impactVfx == null || GameFeel.Instance == null) return;
            var fx = GameFeel.Instance.Spawn(impactVfx, point, Quaternion.identity, Color.white);
            if (Power && fx != null) fx.transform.localScale *= 1.35f;
        }

        void HitFighter(Fighter victim, Vector3 point, Vector3 direction) => HitFighter(victim, point, direction, HitDamage(victim));

        void HitFighter(Fighter victim, Vector3 point, Vector3 direction, float damage)
        {
            Impact(point);
            FaceSplat.Put(faceSplat, victim);
            // tell the thrower's phone first, so the hit arrives before anything it causes
            if (NetGame.Online)
            {
                if (victim.WouldBlock) NetGame.Session.OnLocalBlock(Owner, NetId, victim);
                else NetGame.Session.OnLocalHit(Owner, NetId, victim, damage, direction, victim.HealthAfter(damage), false, Ulti);
            }
            float before = victim.Health;
            victim.TakeHit(damage, direction, Owner, Ulti);
            if (freezeTime > 0f && victim.Health < before && victim.Freeze(freezeTime) && NetGame.Online)
                NetGame.Session.OnLocalFreeze(victim, freezeTime);
            if (_mods.hitSlow > 0f && victim.IsAlive && victim.Chill(0.55f, _mods.hitSlow) && GameFeel.Instance != null)
                GameFeel.Instance.PlayChill(victim);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayHit(victim, Owner, point, direction, damage, Volley);
        }

        void DamageBox(BonusBox box, Vector3 point)
        {
            Impact(point);
            float damage = Damage * _mods.boxDamage;
            if (NetGame.Online)
            {
                // both phones show the impact; only the thrower's phone reports the damage (to the host)
                box.PlayHitEffect(Owner, Direction, point);
                if (!Owner.isRemote) NetGame.Session.OnLocalShotHitBox(Owner, box, damage);
            }
            else
            {
                box.TakeHit(damage, Owner, Direction, point);
            }
        }

        /// <summary>The phone that plays the victim confirmed that this projectile hit it, for this much.</summary>
        public void ConfirmHit(Fighter victim, float damage)
        {
            if (_done) return;
            FaceSplat.Put(faceSplat, victim);
            bool keepsFlying = FliesOn;
            Impact(keepsFlying || kind == ShotKind.Lob ? victim.transform.position + Vector3.up : transform.position);
            bool lob = kind == ShotKind.Lob;
            if (GameFeel.Instance != null)
            {
                Vector3 at = keepsFlying || lob ? victim.transform.position + Vector3.up : transform.position;
                GameFeel.Instance.PlayHit(victim, Owner, at, Direction, damage, Volley);
            }
            // a bomb that hit stops hopping; a fireball leaves its fire where it hit
            if (!keepsFlying && !lob) ImpactPatch(transform.position);
            if (!keepsFlying) Despawn();
        }

        // ------------------------------------------------------------------ fire

        void DropPatches(float step)
        {
            _patchTravel += step;
            while (_patchTravel >= patchSpacing)
            {
                _patchTravel -= patchSpacing;
                TryPatch(transform.position - Direction * _patchTravel);
            }
        }

        /// <summary>Fire: burning ground where the shot ended, if it was the first one of a full hand. Void: the black hole.</summary>
        void ImpactPatch(Vector3 p)
        {
            if (_burns) TryPatch(p, impactPatchScale);
            else if (kind == ShotKind.Void) OpenHole(p);
        }

        void OpenHole(Vector3 p)
        {
            if (holePrefab == null || Owner == null) return;
            p.y = 0f;
            Instantiate(holePrefab, p, Quaternion.identity, transform.parent).Open(Owner, Power, Owner.SecondDamage(Ulti), Volley, Ulti);
        }

        void TryPatch(Vector3 p, float scale = 1f)
        {
            if (firePatchPrefab == null || Here == null) return;
            Team other = Owner.team == Team.Player ? Team.Enemy : Team.Player;
            if (!Here.IsOnIsland(other, p)) return;
            p.y = 0.03f;
            if (_burns && !Ulti) FirePatch.MakeRoom(Owner);
            var patch = Instantiate(firePatchPrefab, p, Quaternion.identity, transform.parent);
            patch.Init(Owner, Power, scale, Ulti);
            if (_iceTrail)
            {
                patch.JoinIce(_lastIce, Direction);
                _lastIce = patch;
            }
        }

        // ------------------------------------------------------------------ boomerang

        void StartReturn()
        {
            _returning = true;
            _touched.Clear();
            _metGuards.Clear();
            if (_spared != null) _touched.Add(_spared);
        }

        Fighter _spared;

        /// <summary>This throw doesn't hurt him any more, also not on its way back (the tutorial: he has dodged it).</summary>
        public void Spare(Fighter f)
        {
            _spared = f;
            _touched.Add(f);
        }

        // ------------------------------------------------------------------ splitter

        /// <summary>Owner pressed fire again. True when the bolt split (or the black hole opened).</summary>
        public bool TriggerSplit()
        {
            if (!TwoTap(kind) || _done || _hold > 0f || _warpLeft > 0f || Owner == null || Owner.isRemote) return false;
            if (_travelled < minSplitDistance) return false;
            Split(transform.position);
            return true;
        }

        void SplitOrWait(Vector3 point)
        {
            if (!Owner.isRemote)
            {
                Split(point);
                return;
            }
            // a copy of the other player's bolt: their phone says where it split
            _waitingForEnd = true;
            _hold = 0.6f;
            SetVisible(false);
        }

        void Split(Vector3 point)
        {
            if (_done) return;
            transform.position = point;
            if (kind == ShotKind.Void)
            {
                OpenHole(point);
                Owner.AnnounceShotEnd(this);
                Despawn();
                return;
            }
            Impact(point);
            if (GameFeel.Instance != null) GameFeel.Instance.PlaySplit(point, Owner.team);
            Owner.SpawnSplitChildren(this, point, Power);
            Despawn();
        }

        /// <summary>The other phone says this (remote) projectile ended here, e.g. a bolt that split.</summary>
        public void EndFromNetwork(Vector3 position)
        {
            if (_done) return;
            transform.position = position;
            if (kind == ShotKind.Void)
            {
                OpenHole(position);
                Despawn();
                return;
            }
            Impact(position);
            if (GameFeel.Instance != null && Owner != null) GameFeel.Instance.PlaySplit(position, Owner.team);
            Despawn();
        }

        // ------------------------------------------------------------------ lob

        void UpdateLob(float dt)
        {
            _lobT += dt / _lobFlight;
            float t = Mathf.Clamp01(_lobT);
            Vector3 flat;
            float y;
            if (_lobThrough)
            {
                // a flat throw into the gate, nothing for a moment, and a hop out of the other one
                const float gateHeight = 1.15f;
                Vector3 exit = _lobGate + Here.Skip(Owner.team);
                if (t < _lobIn)
                {
                    float k = t / _lobIn;
                    flat = Vector3.Lerp(_origin, _lobGate, k);
                    y = Mathf.Lerp(_origin.y, gateHeight, k) + Mathf.Sin(k * Mathf.PI) * 0.5f;
                }
                else
                {
                    if (!_warped)
                    {
                        EnterGate(new Vector3(_lobGate.x, gateHeight, _lobGate.z));
                        _warpLeft = 0f; // its own clock runs on, for the ring where it lands
                        _lobHidden = true;
                    }
                    if (t >= _lobOut && _lobHidden)
                    {
                        _lobHidden = false;
                        transform.position = new Vector3(exit.x, gateHeight, exit.z);
                        LeaveGate();
                    }
                    float k = Mathf.Clamp01((t - _lobOut) / Mathf.Max(0.01f, 1f - _lobOut));
                    flat = Vector3.Lerp(exit, Target, k);
                    y = Mathf.Lerp(gateHeight, 0.25f, k) + Mathf.Sin(k * Mathf.PI) * lobHeight * 0.45f;
                }
            }
            else
            {
                flat = Vector3.Lerp(_origin, Target, t);
                y = Mathf.Lerp(_origin.y, 0.25f, t) + Mathf.Sin(t * Mathf.PI) * lobHeight;
            }
            transform.position = new Vector3(flat.x, y, flat.z);
            if (spinVisual != null) spinVisual.Rotate(spinSpeed * dt, 0f, 0f, Space.Self);
            if (groundShadow != null) groundShadow.position = new Vector3(flat.x, 0.05f, flat.z);
            if (groundMarker != null)
                groundMarker.localScale = Vector3.one * (blastRadius * 2f * (0.9f + 0.1f * Mathf.Sin(Time.time * 18f)));
            if (_closing != null) _closing.localScale = Vector3.one * (blastRadius * Mathf.Lerp(4.4f, 2f, t));
            if (_lobT >= 1f) Explode();
        }

        bool _lobHidden;

        int Hops => bounces + (_mods.bouncy ? 1 : 0);
        /// <summary>How far a hop carries the bomb (hops beyond the list are as long as its last one).</summary>
        public float HopDistance(int hop) => bounceDistance[Mathf.Min(hop, bounceDistance.Length - 1)];

        void Explode()
        {
            Vector3 centre = new Vector3(Target.x, 0f, Target.z);
            transform.position = centre + Vector3.up * 0.3f;
            if (leavesTrap != null)
            {
                DropTrap(centre);
                Despawn();
                return;
            }

            bool hitSomething = false;
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f.team == Owner.team || !f.IsAlive || f.IsInvulnerable || f.isRemote) continue;
                Vector3 o = f.transform.position - centre;
                o.y = 0f;
                if (o.magnitude > blastRadius + f.hitRadius * 0.5f) continue;
                Vector3 push = o.sqrMagnitude > 0.01f ? o.normalized : Direction;
                float share = edgeFrom < 1f && o.magnitude > blastRadius * edgeFrom ? edgeDamage : 1f;
                if (strongerEach > 0f) share *= 1f + strongerEach * Owner.CountRowHit();
                HitFighter(f, f.transform.position + Vector3.up, push, HitDamage(f) * share);
                hitSomething = true;
            }
            if (Guards.Count > 0 && BlastGuards(centre)) hitSomething = true;
            for (int i = BonusBox.All.Count - 1; i >= 0; i--)
            {
                if (i >= BonusBox.All.Count) continue;
                var box = BonusBox.All[i];
                Vector3 o = box.transform.position - centre;
                o.y = 0f;
                if (o.magnitude > blastRadius + box.radius) continue;
                DamageBox(box, box.transform.position + Vector3.up * 0.5f);
                hitSomething = true;
            }

            // missed: hop forward and try again, weaker each time
            bool hopping = !hitSomething && _bounced < Hops && bounceDistance.Length > 0 && bounceDamage.Length > 0;
            _lobThrough = false; // the hops stay on this side, and none of them jumps over a gate
            if (hopping && Here != null && Here.PastFarGate(Owner.team, centre + Direction * HopDistance(_bounced))) hopping = false;
            if (GameFeel.Instance != null)
            {
                if (landVfx != null) GameFeel.Instance.PlayLanding(landVfx, centre);
                else GameFeel.Instance.PlayExplosion(centre, blastRadius, Owner.team, hopping, blastVfx, blastVfxRadius);
            }
            if (hopping)
            {
                _origin = centre + Vector3.up * 0.25f;
                Target = centre + Direction * HopDistance(_bounced);
                Damage = _baseDamage * (_mods.bouncy ? 1f : bounceDamage[Mathf.Min(_bounced, bounceDamage.Length - 1)]);
                blastRadius = _baseBlast * (_mods.bouncy ? 1f : bounceRadius);
                lobHeight = bounceHeight;
                _lobFlight = bounceFlight;
                _lobT = 0f;
                _bounced++;
                // Trace the actual arc so the next landing is readable through the blast.
                if (_guide == null && guideMaterial != null)
                    _guide = CreateGuide(new Color(1f, .42f, .04f), 17);
                if (_guide != null)
                {
                    for (int i = 0; i < _guide.positionCount; i++)
                    {
                        float t = i / (float)(_guide.positionCount - 1);
                        _guide.SetPosition(i, Vector3.Lerp(_origin, Target + Vector3.up * .25f, t)
                            + Vector3.up * (Mathf.Sin(t * Mathf.PI) * lobHeight));
                    }
                }
                if (groundMarker != null) groundMarker.position = new Vector3(Target.x, 0.07f, Target.z);
                return;
            }
            Despawn();
        }

        // ------------------------------------------------------------------ a trap that is thrown

        static int _thrown;

        void DropTrap(Vector3 at)
        {
            Team other = Owner.team == Team.Player ? Team.Enemy : Team.Player;
            if (Here == null || !Here.IsOnIsland(other, at))
            {
                if (GameFeel.Instance != null) GameFeel.Instance.PlayMiss(at, Here != null && Here.IsOverWater(at));
                return;
            }
            var trap = Instantiate(leavesTrap, at, Quaternion.LookRotation(Direction), transform.parent);
            // the same number on every phone; the arena's own traps count up from 1
            trap.NetId = NetGame.Online ? NetGame.Session.ThrownTrapId(Owner, NetId) : -(++_thrown);
            trap.stunDuration += _mods.trapTime;
            trap.Throw(Owner, other);
        }

        // ------------------------------------------------------------------ ending

        void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (!(r is TrailRenderer)) r.enabled = visible;
            if (trail != null) trail.emitting = visible;
        }

        void Expire()
        {
            if (!_warped && Here != null && Here.PastFarGate(Owner.team, transform.position))
            {
                // missed, and into the gate behind them: that one only lets shots out
                if (WarpCourt.Instance != null) WarpCourt.Instance.Swallow(Owner.team, transform.position);
                if (kind == ShotKind.Void) OpenHole(transform.position);
                Despawn();
                return;
            }
            if (GameFeel.Instance != null && !_oneOfMany)
            {
                bool water = Here != null && Here.IsOverWater(transform.position);
                GameFeel.Instance.PlayMiss(transform.position, water);
                if (!water) Impact(transform.position);
            }
            ImpactPatch(transform.position);
            Despawn();
        }

        public void Despawn()
        {
            if (_done) return;
            _done = true;
            if (Owner != null) Owner.OnShotGone(this);
            if (groundMarker != null) Destroy(groundMarker.gameObject);
            if (_closing != null) Destroy(_closing.gameObject);

            // let the trails and sparkles fade out on their own instead of popping
            foreach (var ribbon in GetComponentsInChildren<TrailRenderer>())
            {
                ribbon.transform.SetParent(transform.parent, true);
                ribbon.autodestruct = true;
            }
            foreach (var bits in GetComponentsInChildren<ParticleSystem>())
            {
                bits.transform.SetParent(transform.parent, true);
                bits.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(bits.gameObject, 1f);
            }
            Destroy(gameObject);
        }
    }
}
