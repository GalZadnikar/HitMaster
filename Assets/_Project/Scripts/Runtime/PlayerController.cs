using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Feeds the player's Fighter from the twin sticks (touch) and from keyboard + mouse.
    ///   Touch : left stick move. Right stick: tap = auto-aim, drag = aim, release = fire.
    ///           Ulti button (once full): the same, but throws the ulti.
    ///   PC    : WASD / arrows move. Left click = auto-aim, hold = aim at the cursor, release = fire.
    ///           Right click cancels an aim, Space = auto-aim shot, Q = ulti at the cursor.
    /// Lobbed shots land further away the further the stick is pulled (or where the cursor is).
    /// A splitter champion with a bolt in the air splits it with the next fire press.
    ///
    /// Aim assist (manual aim only, this phone only - nothing changes for the network):
    ///   - lobbed shots: the landing ring jumps onto a box it is close to and turns green. On an opponent it only locks when it is
    ///     right on him; around that it is pulled towards him, less and less, so a bomb can be put in front of him or beside him;
    ///   - aim stick pulled towards your own side: locks onto your own box (any champion);
    ///   - the stick is smoothed a little, and the shot uses the aim from just before the thumb lifted.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public Fighter fighter;
        public TwinStickInput sticks;
        public AimIndicator indicator;
        public Camera cam;

        [Header("Mouse")]
        [Tooltip("Holding the button longer than this switches from auto-aim to manual aim.")]
        public float mouseHoldToAim = 0.16f;
        public float mouseDragToAimPixels = 14f;

        [Header("Feel")]
        [Tooltip("A shot pressed slightly before it is possible still fires.")]
        public float inputBuffer = 0.25f;
        public float autoAimFlash = 0.18f;

        [Header("Aim assist")]
        public bool aimAssist = true;
        [Tooltip("Lobbed shots: the landing ring jumps onto a box or opponent this close to it (metres).")]
        public float magnetRadius = 2f;
        [Tooltip("Lobbed shots: a locked ring lets go once the aim is this far from the target (must be larger than the magnet radius).")]
        public float magnetRelease = 2.8f;
        [Tooltip("Lobbed shots at an opponent: the ring only locks onto him when it is this close (metres). From here to the magnet radius it is only pulled towards him, so the player can aim a bit in front of him or to his side.")]
        public float opponentLock = 0.75f;
        [Tooltip("Aim stick pulled towards your own side: locks onto your own box within this angle of the stick.")]
        [Range(10f, 120f)] public float ownBoxAngle = 75f;
        [Tooltip("The same in the arena with the warp gates, where throwing backwards also hits the opponent.")]
        [Range(0f, 60f)] public float gateBoxAngle = 13f;
        [Tooltip("Aim stick smoothing in seconds (0 = off).")]
        [Range(0f, 0.2f)] public float aimSmoothing = 0.05f;
        [Tooltip("The shot uses the aim from this long before the thumb left the stick, so a slip while lifting doesn't move it (0 = off).")]
        [Range(0f, 0.15f)] public float releaseLookback = 0.06f;
        [Tooltip("Lobbed shots: show faint rings where the bomb hops to if the first blast hits nothing.")]
        public bool showHops = true;

        struct AimSample
        {
            public float time;
            public Vector3 dir;
            public float distance;
        }

        bool _mouseDown, _mouseManual;
        bool _trackingTouch, _manualTouch;
        float _touchStart;
        Vector2 _touchOrigin;
        float _mouseDownTime;
        Vector2 _mouseDownPos;
        Vector3 _bufferedDir;
        float _bufferedDistance;
        float _bufferUntil;
        bool _hasBuffered, _bufferedUlti;
        bool _ultiAiming;
        /// <summary>The aim that is being worked out is for the ulti.</summary>
        bool _forUlti;

        // aim assist
        Vector2 _smoothStick;
        bool _stickAiming;
        BonusBox _lockBox;
        Fighter _lockFighter;
        /// <summary>The opponent the ring is pulled towards without being locked onto him.</summary>
        Fighter _pullFighter;
        /// <summary>The locked target is on the other side of the player's own warp gate.</summary>
        bool _lockThrough;
        readonly AimSample[] _history = new AimSample[16];
        int _histCount, _histHead;

        /// <summary>The aim is locked onto a box or an opponent right now.</summary>
        public bool AimLocked => _lockBox != null || _lockFighter != null;

        /// <summary>The first lesson in aiming: the own box is what is meant, whichever way the thumb pulls towards it.</summary>
        [System.NonSerialized] public bool boxesFirst;

        /// <summary>The last throw was a tap, so it aimed by itself.</summary>
        public bool LastWasTap { get; private set; }

        void OnEnable()
        {
            if (sticks == null) return;
            sticks.PointReleased += OnPointReleased;
            sticks.AimReleased += OnStickReleased;
            sticks.AimTapped += FireAuto;
            sticks.UltiReleased += OnUltiReleased;
            sticks.UltiTapped += FireAutoUlti;
        }

        void OnDisable()
        {
            if (sticks != null)
            {
                sticks.PointReleased -= OnPointReleased;
                sticks.AimReleased -= OnStickReleased;
                sticks.AimTapped -= FireAuto;
                sticks.UltiReleased -= OnUltiReleased;
                sticks.UltiTapped -= FireAutoUlti;
                sticks.SetUlti(0f);
            }
            _ultiAiming = false;
            if (indicator != null) indicator.SetShot(false);
            _hasBuffered = false;
            _trackingTouch = false;
            _mouseDown = _mouseManual = false;
            _stickAiming = false;
            _histCount = 0;
            ClearLock();
            if (indicator != null) indicator.Hide();
            if (fighter != null)
            {
                fighter.MoveInput = Vector2.zero;
                fighter.AimOverride = null;
            }
        }

        void Update()
        {
            if (fighter == null) return;
            if (cam == null) cam = Camera.main;

            // ---- move
            Vector2 move = sticks != null ? sticks.Move : Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.spaceKey.wasPressedThisFrame) FireAuto();
                if (kb.qKey.wasPressedThisFrame) FireUltiFromKeyboard();
            }
            fighter.MoveInput = Vector2.ClampMagnitude(move, 1f);

            // ---- aim
            Vector3? aimDir = null;
            float aimDistance = -1f;
            bool fromStick = false;
            bool ultiStick = sticks != null && sticks.UltiManual;
            if (sticks != null && (ultiStick || sticks.AimManual))
            {
                Vector2 raw = ultiStick ? sticks.Ulti : sticks.Aim; // the ulti stick wins while both are dragged
                if (!_stickAiming || aimSmoothing <= 0f) _smoothStick = raw;
                else _smoothStick = Vector2.Lerp(_smoothStick, raw, 1f - Mathf.Exp(-Time.unscaledDeltaTime / aimSmoothing));
                if (_smoothStick.sqrMagnitude < 0.0004f) _smoothStick = raw;
                _stickAiming = true;
                aimDir = new Vector3(_smoothStick.x, 0f, _smoothStick.y).normalized;
                aimDistance = StickDistance(_smoothStick.magnitude);
                fromStick = true;
            }
            else
            {
                _stickAiming = false;
                // the history survives a thumb that slips into the dead zone, but not the end of the touch
                if (sticks == null || (!sticks.aim.Held && !sticks.ulti.Held)) _histCount = 0;
            }
            if (sticks && sticks.Pointing)
            {
                if (!_trackingTouch)
                {
                    _trackingTouch = true;
                    _manualTouch = false;
                    _touchOrigin = sticks.Point;
                    _touchStart = Time.unscaledTime;
                }
                if (TouchIsManual(sticks.Point))
                {
                    aimDir = DirectionToCursor(sticks.Point,out aimDistance);
                    fromStick = false;
                }
            }
            else _trackingTouch = false;
            if (UpdateMouse(ref aimDir, ref aimDistance)) fromStick = false;
            _ultiAiming = _forUlti = ultiStick && fromStick;

            bool canAct = fighter.IsAlive && !fighter.controlLocked && !fighter.IsStunned;
            bool locked = false;
            if (aimDir.HasValue && canAct)
            {
                Vector3 dir = aimDir.Value;
                locked = Assist(ref dir, ref aimDistance, fromStick);
                aimDir = dir;
                if (fromStick) Record(dir, aimDistance);
            }
            else ClearLock();

            fighter.AimOverride = canAct ? aimDir : null;
            HoldBeam(aimDir, canAct);
            if (indicator != null)
            {
                indicator.SetShot(_ultiAiming, ShotWidthScale());
                indicator.SetFan(fighter, _ultiAiming);
                indicator.owner = fighter.team;
                if (aimDir.HasValue && canAct && !fighter.IsRooted && !(fighter.Charges && (fighter.IsCharging || fighter.IsBeamLocked) && !_ultiAiming)) // a beam that charges shows its own line (ChargeSight)
                {
                    bool ready = _ultiAiming ? fighter.UltiReady : fighter.Ammo >= 1f;
                    if (fighter.Lobs(_ultiAiming))
                    {
                        var prefab = LobPrefab();
                        // a blast that hits a box never hops, so the hop rings would only be noise there
                        bool bouncy = fighter.Mods.bouncy;
                        int hops = showHops && prefab != null && prefab.bounceDistance.Length > 0 && !(locked && _lockBox != null)
                            ? prefab.bounces + (bouncy ? 1 : 0)
                            : 0;
                        if (_hopsAhead.Length != hops) _hopsAhead = new float[hops];
                        for (int i = 0; i < hops; i++) _hopsAhead[i] = prefab.HopDistance(i);
                        float blast = LobBlastRadius();
                        Vector3 spot = fighter.Landing(aimDir.Value, LobDistance(aimDistance), _ultiAiming);
                        // aimed back through the warp gate: the line goes to where the spot seems to be, behind the gate
                        if (ThroughGate(aimDir.Value, spot)) spot = Here.Image(fighter.team, spot);
                        Vector3 land = spot - fighter.transform.position;
                        land.y = 0f;
                        indicator.ShowLob(fighter.transform.position, land, land.magnitude, blast, ready, locked,
                            hops > 0 ? _hopsAhead : null, hops, hops > 0 ? blast * (bouncy ? 1f : prefab.bounceRadius) : 0f);
                    }
                    else
                    {
                        float reach = _ultiAiming && fighter.SecondUlti ? 3.2f : fighter.Charges && !_ultiAiming ? fighter.BeamLength : fighter.range;
                        float length = locked && aimDistance > 0f ? Mathf.Min(reach, aimDistance) : reach;
                        indicator.Show(fighter.transform.position, aimDir.Value, length, ready, locked);
                    }
                }
                else indicator.Hide();
            }

            // ---- buffered shot
            if (_hasBuffered)
            {
                if (_bufferedUlti ? fighter.TryUlti(_bufferedDir, _bufferedDistance) : fighter.TryThrow(_bufferedDir, _bufferedDistance)) _hasBuffered = false;
                else if (Time.unscaledTime > _bufferUntil || !canAct) _hasBuffered = false;
            }

            if (sticks != null)
            {
                sticks.SetCooldown(fighter.Cooldown01);
                sticks.SetUltiAvailable(fighter.HasUlti);
                sticks.SetUlti(fighter.IsAlive ? fighter.UltiCharge : Mathf.Min(fighter.UltiCharge, 0.999f));
            }
        }

        /// <summary>Boosts can make shots bigger, and so does the ulti of a straight or boomerang champion: the aim strip shows that width.</summary>
        float ShotWidthScale()
        {
            var shot = LobPrefab();
            if (_ultiAiming && fighter.SecondUlti) return 1f;
            switch (fighter.Kind)
            {
                case ShotKind.Beam: return _ultiAiming ? 1f : fighter.BeamRadius(false) * 2f / Mathf.Max(0.1f, indicator.width);
                case ShotKind.Quills: return 0.5f;
                case ShotKind.Seeker: return shot == null ? 1f : shot.radius * fighter.Mods.shotSize * 2f / Mathf.Max(0.1f, indicator.width);
                // (a ball that grows has a line that opens the same way, see AimIndicator.SetFan)
                case ShotKind.Roller: return shot == null ? 1f : shot.radius * fighter.Mods.shotSize * 2f / Mathf.Max(0.1f, indicator.width);
            }
            return fighter.Mods.shotSize * (_ultiAiming ? UltiWidthScale() : 1f);
        }

        float _letGo;

        /// <summary>Volt: aiming charges the beam, the thumb back in the middle cancels it. (Letting go is a throw like every other, see TryThrow.)</summary>
        void HoldBeam(Vector3? aimDir, bool canAct)
        {
            if (!fighter.Charges) return;
            if (aimDir.HasValue && canAct && !_ultiAiming)
            {
                _letGo = 0f;
                fighter.HoldCharge(aimDir.Value);
            }
            else if (fighter.HeldByHand && !fighter.IsStunned)  // stunned: the charge waits, with the thumb still down
            {
                // a short moment: the thumb may only slip through the middle, or let go in this very frame
                _letGo += Time.unscaledDeltaTime;
                if (_letGo > 0.1f) fighter.CancelCharge();
            }
        }

        float UltiWidthScale()
        {
            if (fighter.Kind != ShotKind.Straight && fighter.Kind != ShotKind.Boomerang) return 1f;
            var prefab = LobPrefab();
            return prefab != null ? prefab.powerScale : 1f;
        }

        /// <summary>How far a lobbed shot lands for a stick pulled this far (0..1).</summary>
        float StickDistance(float magnitude)
        {
            float dead = sticks != null ? sticks.aimDeadzone : 0.28f;
            float t = Mathf.InverseLerp(dead, 1f, magnitude);
            return Mathf.Lerp(LobMin, fighter.LobReach(_forUlti), t);
        }

        float LobMin => fighter.LobMin;

        float LobDistance(float wanted)
        {
            float min = LobMin;
            return Mathf.Clamp(wanted > 0f ? wanted : fighter.range * 0.7f, min, fighter.LobReach(_forUlti));
        }

        float[] _hopsAhead = new float[0];

        Projectile LobPrefab() => fighter.ShotPrefab(_forUlti);

        float LobBlastRadius()
        {
            var prefab = LobPrefab();
            if (prefab == null) return 1.7f;
            if (prefab.leavesTrap != null) return prefab.leavesTrap.radius + 0.2f;
            return prefab.blastRadius * fighter.Mods.blast * (_forUlti || fighter.HasBonus(BonusType.Special) ? prefab.powerBlastScale : 1f);
        }

        // ------------------------------------------------------------------ warp gates (event arena)

        /// <summary>The arena the player stands in; the base of the Arena mode has none.</summary>
        Arena Here => fighter != null ? Arena.At(fighter.transform.position) : Arena.Instance;
        bool Warps => Here != null && Here.Warps;
        bool Backwards(Vector3 dir) => Vector3.Dot(dir, Arena.Forward(fighter.team)) < -0.05f;

        /// <summary>A throw in this direction that ends at 'spot' went through the player's own gate.</summary>
        bool ThroughGate(Vector3 dir, Vector3 spot)
        {
            Vector3 to = spot - fighter.transform.position;
            to.y = 0f;
            return Warps && Backwards(dir) && Vector3.Dot(to, dir) < 0f;
        }

        /// <summary>Where a target is for somebody who aims in this direction: aiming backwards, whatever is on the other side is behind the gate.</summary>
        Vector3 Seen(Vector3 target, Vector3 dir, out bool through)
        {
            through = Warps && Backwards(dir) && Vector3.Dot(target - Here.transform.position, Arena.Forward(fighter.team)) > 0f;
            return through ? Here.Image(fighter.team, target) : target;
        }

        // ------------------------------------------------------------------ aim assist

        /// <summary>
        /// Bends a manual aim onto a target. Returns true when the aim is locked (the shot will reach the target
        /// if it stays where it is). 'distance' matters for lobbed shots only.
        /// </summary>
        bool Assist(ref Vector3 dir, ref float distance, bool fromStick)
        {
            if (!aimAssist)
            {
                ClearLock();
                return false;
            }
            Vector3 me = fighter.transform.position;
            me.y = 0f;
            bool lob = fighter.Lobs(_forUlti);
            // an ulti of its own is for heroes: boxes don't pull it, and a trap goes exactly where you put it
            var own = _forUlti && fighter.OwnUlti ? fighter.ShotPrefab(true) : null;
            if (own != null && own.leavesTrap != null)
            {
                ClearLock();
                return false;
            }
            float blast = lob ? LobBlastRadius() : 0f;

            // 1. stick pulled towards our own side: that can only mean "my box"
            //    (not where warp gates are: there it is also the way to the opponent's back, so only a box right in the line counts)
            if (own == null && fromStick && (boxesFirst || Vector3.Dot(dir, Arena.Forward(fighter.team)) < -0.15f) && !(lob && Warps))
            {
                BonusBox best = null;
                float bestAngle = Warps ? gateBoxAngle : ownBoxAngle;
                for (int i = 0; i < BonusBox.All.Count; i++)
                {
                    var box = BonusBox.All[i];
                    if (box == null || box.Island != fighter.team) continue;
                    Vector3 to = box.transform.position - me;
                    to.y = 0f;
                    if (to.sqrMagnitude < 0.04f) continue;
                    float angle = Vector3.Angle(dir, to) + (box.Blocker ? 10f : 0f); // boxes before stones
                    if (box == _lockBox) angle -= Warps ? 3f : 12f; // stay on the box we already have
                    if (angle < bestAngle)
                    {
                        bestAngle = angle;
                        best = box;
                    }
                }
                if (best != null)
                {
                    _lockBox = best;
                    _lockFighter = null;
                    _lockThrough = false;
                    AimAt(best.transform.position, me, ref dir, ref distance);
                    return !lob || LobReaches(distance, blast + best.radius);
                }
            }

            // 2. lobbed shots: the landing ring is pulled onto a box or an opponent near it
            if (!lob)
            {
                ClearLock();
                return false;
            }
            Vector3 ring = me + dir * LobDistance(distance);
            float keep = Mathf.Max(0f, magnetRelease - magnetRadius);
            float bestDist = magnetRadius;
            BonusBox bestBox = null;
            Fighter bestFighter = null;
            bool through, bestThrough = false;
            for (int i = 0; own == null && i < BonusBox.All.Count; i++)
            {
                var box = BonusBox.All[i];
                if (box == null || (box.Blocker && box.Island != fighter.team)) continue; // their stones don't pull the aim away from them
                Vector3 at = Seen(box.transform.position, dir, out through);
                Vector3 to = at - me;
                to.y = 0f;
                if (!LobReaches(to.magnitude, blast + box.radius)) continue;
                float d = FlatDistance(ring, at);
                if (box == _lockBox) d -= keep;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestBox = box;
                    bestFighter = null;
                    bestThrough = through;
                }
            }
            for (int i = 0; i < Fighter.All.Count; i++)
            {
                var f = Fighter.All[i];
                if (f == null || f.team == fighter.team || !f.IsAlive || f.IsInvulnerable) continue;
                Vector3 at = Seen(f.transform.position, dir, out through);
                Vector3 to = at - me;
                to.y = 0f;
                if (!LobReaches(to.magnitude, blast + f.hitRadius * 0.5f)) continue;
                float d = FlatDistance(ring, at);
                if (f == _lockFighter || f == _pullFighter) d -= keep;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestFighter = f;
                    bestBox = null;
                    bestThrough = through;
                }
            }
            bool held = bestFighter != null && bestFighter == _lockFighter;
            _lockBox = bestBox;
            _lockFighter = bestFighter;
            _pullFighter = null;
            _lockThrough = bestThrough;
            if (bestBox == null && bestFighter == null) return false;
            if (bestFighter != null)
            {
                // An opponent moves, and a bomb hops on: sometimes it has to land in front of him or beside him. So the ring only
                // locks when it is right on him. Around that it follows the thumb, only closer to him than the thumb says: at the
                // edge of the lock it is on him, at the magnet radius it is where the thumb points, with no jump in between.
                Vector3 on = Locked();
                float raw = FlatDistance(ring, on), core = Mathf.Min(opponentLock, magnetRadius - 0.1f);
                if (raw > core + (held ? 0.15f : 0f))
                {
                    _lockFighter = null;
                    _pullFighter = bestFighter;
                    float part = Mathf.Clamp01((raw - core) / Mathf.Max(0.1f, magnetRadius - core));
                    Vector3 off = ring - on;
                    off.y = 0f;
                    // (further out than the magnet reaches he only holds on to the target a little longer: there the ring is the thumb's)
                    AimAt(on + off.normalized * (raw >= magnetRadius ? raw : magnetRadius * part), me, ref dir, ref distance);
                    return false;
                }
            }
            AimAt(Locked(), me, ref dir, ref distance);
            return true;
        }

        /// <summary>Where to aim for the locked target: at itself, or at where it seems to be behind the player's gate.</summary>
        Vector3 Locked()
        {
            Vector3 at = _lockBox != null ? _lockBox.transform.position : _lockFighter.transform.position;
            return _lockThrough && Warps ? Here.Image(fighter.team, at) : at;
        }

        /// <summary>A lobbed shot (which can't land closer than the minimum or further than the range) still catches something at this distance.</summary>
        bool LobReaches(float targetDistance, float reach)
        {
            return targetDistance >= LobMin - reach && targetDistance <= fighter.LobReach(_forUlti) + reach;
        }

        static void AimAt(Vector3 target, Vector3 me, ref Vector3 dir, ref float distance)
        {
            Vector3 to = target - me;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            distance = to.magnitude;
            dir = to / distance;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        void ClearLock()
        {
            _lockBox = null;
            _lockFighter = null;
            _pullFighter = null;
        }

        void Record(Vector3 dir, float distance)
        {
            _history[_histHead] = new AimSample { time = Time.unscaledTime, dir = dir, distance = distance };
            _histHead = (_histHead + 1) % _history.Length;
            if (_histCount < _history.Length) _histCount++;
        }

        /// <summary>The aim as it was shown at 'time' (the newest sample that is not younger).</summary>
        bool AimAtTime(float time, out Vector3 dir, out float distance)
        {
            dir = default;
            distance = -1f;
            for (int n = 1; n <= _histCount; n++)
            {
                var s = _history[(_histHead - n + _history.Length * 2) % _history.Length];
                if (s.time > time) continue;
                if (time - s.time > 0.3f) return false;
                dir = s.dir;
                distance = s.distance;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ mouse

        /// <summary>True while the mouse is aiming manually.</summary>
        bool UpdateMouse(ref Vector3? aimDir, ref float aimDistance)
        {
            var mouse = Mouse.current;
            if (mouse == null || (sticks != null && sticks.TouchActive))
            {
                _mouseDown = _mouseManual = false;
                return false;
            }

            Vector2 pos = mouse.position.ReadValue();
            bool onScreen = pos.x >= 0f && pos.y >= 0f && pos.x <= Screen.width && pos.y <= Screen.height;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse.leftButton.wasPressedThisFrame && onScreen && !overUi && (sticks == null || !sticks.MouseOnStick))
            {
                _mouseDown = true;
                _mouseManual = false;
                _mouseDownTime = Time.unscaledTime;
                _mouseDownPos = pos;
            }
            if (!_mouseDown) return false;

            if (!_mouseManual)
            {
                bool heldLong = Time.unscaledTime - _mouseDownTime > mouseHoldToAim;
                bool dragged = (pos - _mouseDownPos).sqrMagnitude > mouseDragToAimPixels * mouseDragToAimPixels;
                if (heldLong || dragged) _mouseManual = true;
            }

            Vector3 dir = DirectionToCursor(pos, out float distance);
            if (_mouseManual)
            {
                aimDir = dir;
                aimDistance = distance;
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                _mouseDown = _mouseManual = false;
                aimDir = null;
                return false;
            }

            if (!mouse.leftButton.isPressed)
            {
                if (_mouseManual) FireManual(dir, distance);
                else FireAuto();
                _mouseDown = _mouseManual = false;
            }
            return _mouseManual;
        }

        Vector3 DirectionToCursor(Vector2 screenPos, out float distance)
        {
            distance = -1f;
            if (cam == null) return Arena.Forward(fighter.team);
            Ray ray = cam.ScreenPointToRay(screenPos);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (!ground.Raycast(ray, out float enter)) return Arena.Forward(fighter.team);
            Vector3 dir = ray.GetPoint(enter) - fighter.transform.position;
            dir.y = 0f;
            distance = dir.magnitude;
            if (Warps && Backwards(dir.normalized) && fighter.Lobs(_forUlti))
            {
                // there is little screen left behind the player, and the shot has to go all the way round: spread the throw over it
                float toGate = Vector3.Dot(fighter.transform.position - Here.transform.position, Arena.Forward(fighter.team)) + Here.Gate;
                distance = Mathf.Lerp(LobMin, fighter.LobReach(_forUlti), Mathf.InverseLerp(1f, Mathf.Max(2f, toGate + 1.5f), distance));
            }
            return dir.sqrMagnitude > 0.01f ? dir.normalized : Arena.Forward(fighter.team);
        }

        bool TouchIsManual(Vector2 pos)
        {
            float threshold = mouseDragToAimPixels * (sticks.canvas ? sticks.canvas.scaleFactor : 1f);
            _manualTouch |= Time.unscaledTime - _touchStart > mouseHoldToAim ||
                            (pos - _touchOrigin).sqrMagnitude > threshold * threshold;
            return _manualTouch;
        }

        // ------------------------------------------------------------------ firing

        void OnPointReleased(Vector2 pos)
        {
            if (!_trackingTouch) return;
            _trackingTouch = false;
            if (!fighter || !fighter.IsAlive || fighter.controlLocked || fighter.IsStunned) return;
            if (TouchIsManual(pos))
            {
                var dir = DirectionToCursor(pos,out float distance);
                FireManual(dir,distance);
            }
            else FireAuto();
        }

        void OnStickReleased(Vector2 stick) => ReleaseShot(stick, false);
        void OnUltiReleased(Vector2 stick) => ReleaseShot(stick, true);

        void ReleaseShot(Vector2 stick, bool ulti)
        {
            if (fighter == null) return;
            _forUlti = ulti;
            Vector3 dir;
            float distance;
            Vector3 me = fighter.transform.position;
            me.y = 0f;
            if (aimAssist && _histCount > 0 && _lockBox != null)
            {
                // locked: throw at where the target is right now
                dir = Arena.Forward(fighter.team);
                distance = -1f;
                AimAt(Locked(), me, ref dir, ref distance);
            }
            else if (aimAssist && _histCount > 0 && _lockFighter != null && _lockFighter.IsAlive)
            {
                dir = Arena.Forward(fighter.team);
                distance = -1f;
                AimAt(Locked(), me, ref dir, ref distance);
            }
            else if (releaseLookback <= 0f || !AimAtTime(Time.unscaledTime - releaseLookback, out dir, out distance))
            {
                // a quick flick: nothing older to go by
                dir = new Vector3(stick.x, 0f, stick.y).normalized;
                distance = StickDistance(stick.magnitude);
                Assist(ref dir, ref distance, true);
            }
            _histCount = 0;
            _stickAiming = false;
            ClearLock();
            LastWasTap = false;
            Fire(dir, distance, ulti);
        }

        /// <summary>A manually aimed shot from the cursor or a finger on the arena.</summary>
        void FireManual(Vector3 dir, float distance, bool ulti = false)
        {
            _forUlti = ulti;
            Assist(ref dir, ref distance, false);
            ClearLock();
            LastWasTap = false;
            Fire(dir, distance, ulti);
        }

        /// <summary>Q: the ulti goes where the mouse points (auto-aimed when there is no mouse).</summary>
        void FireUltiFromKeyboard()
        {
            if (fighter == null || !fighter.UltiReady) return;
            var mouse = Mouse.current;
            if (mouse == null || (sticks != null && sticks.TouchActive))
            {
                FireAuto(true);
                return;
            }
            Vector3 dir = DirectionToCursor(mouse.position.ReadValue(), out float distance);
            FireManual(dir, distance, true);
        }

        void FireAuto() => FireAuto(false);
        void FireAutoUlti() => FireAuto(true);

        void FireAuto(bool ulti)
        {
            if (fighter == null) return;
            if (ulti && !fighter.UltiReady) return;
            LastWasTap = true;
            bool someone = fighter.opponent != null && fighter.opponent.IsAlive;
            Vector3 dir = someone ? fighter.opponent.transform.position - fighter.transform.position : Arena.Forward(fighter.team);
            dir.y = 0f;
            var guard = ulti ? null : NearestGuard(someone ? Mathf.Min(dir.magnitude, 7f) : 7f);
            if (guard != null)
            {
                someone = true;
                dir = guard.transform.position - fighter.transform.position;
                dir.y = 0f;
            }
            bool splitting = !ulti && Projectile.TwoTap(fighter.Kind) && fighter.ActiveBolts.Count > 0;
            // lobbed shots land on the opponent (distance -1 = the fighter works it out)
            if (Fire(dir, someone ? dir.magnitude : -1f, ulti)
                && indicator != null && !splitting && !fighter.Lobs(ulti) && !(fighter.Charges && !ulti))
            {
                indicator.SetFan(fighter, ulti);
                indicator.Flash(fighter.transform, dir, ulti && fighter.SecondUlti ? 3.2f : fighter.range, autoAimFlash);
            }
        }

        /// <summary>Somebody who was sent after the player and is closer than this: a tap is for her first.</summary>
        Projectile NearestGuard(float within)
        {
            Projectile best = null;
            for (int i = 0; i < Projectile.Guards.Count; i++)
            {
                var g = Projectile.Guards[i];
                if (g.Owner == null || g.Owner.team == fighter.team) continue;
                Vector3 to = g.transform.position - fighter.transform.position;
                to.y = 0f;
                if (to.magnitude >= within) continue;
                within = to.magnitude;
                best = g;
            }
            return best;
        }

        bool Fire(Vector3 dir, float distance, bool ulti = false)
        {
            if (ulti ? fighter.TryUlti(dir, distance) : fighter.TryThrow(dir, distance)) return true;
            if (ulti && !fighter.UltiReady) return false;
            _bufferedUlti = ulti;
            _bufferedDir = dir;
            _bufferedDistance = distance;
            _bufferUntil = Time.unscaledTime + inputBuffer;
            _hasBuffered = true;
            return false;
        }
    }
}
