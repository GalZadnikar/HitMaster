using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Feeds the player's Fighter from the twin sticks (touch) and from keyboard + mouse.
    ///   Touch : left stick move. Right stick: tap = auto-aim, drag = aim, release = fire.
    ///   PC    : WASD / arrows move. Left click = auto-aim, hold = aim at the cursor, release = fire.
    ///           Right click cancels an aim, Space = auto-aim shot.
    /// Lobbed shots land further away the further the stick is pulled (or where the cursor is).
    /// A splitter champion with a bolt in the air splits it with the next fire press.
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

        bool _mouseDown, _mouseManual;
        bool _trackingTouch, _manualTouch;
        float _touchStart;
        Vector2 _touchOrigin;
        float _mouseDownTime;
        Vector2 _mouseDownPos;
        Vector3 _bufferedDir;
        float _bufferedDistance;
        float _bufferUntil;
        bool _hasBuffered;

        void OnEnable()
        {
            if (sticks == null) return;
            sticks.PointReleased += OnPointReleased;
            sticks.AimReleased += OnStickReleased;
            sticks.AimTapped += FireAuto;
        }

        void OnDisable()
        {
            if (sticks != null)
            {
                sticks.PointReleased -= OnPointReleased;
                sticks.AimReleased -= OnStickReleased;
                sticks.AimTapped -= FireAuto;
            }
            _hasBuffered = false;
            _trackingTouch = false;
            _mouseDown = _mouseManual = false;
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
            }
            fighter.MoveInput = Vector2.ClampMagnitude(move, 1f);

            // ---- aim
            Vector3? aimDir = null;
            float aimDistance = -1f;
            if (sticks != null && sticks.AimManual)
            {
                aimDir = new Vector3(sticks.Aim.x, 0f, sticks.Aim.y).normalized;
                aimDistance = StickDistance(sticks.Aim.magnitude);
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
                if (TouchIsManual(sticks.Point)) aimDir = DirectionToCursor(sticks.Point,out aimDistance);
            }
            else _trackingTouch = false;
            UpdateMouse(ref aimDir, ref aimDistance);

            bool canAct = fighter.IsAlive && !fighter.controlLocked && !fighter.IsStunned;
            fighter.AimOverride = canAct ? aimDir : null;
            if (indicator != null)
            {
                if (aimDir.HasValue && canAct)
                {
                    bool ready = fighter.Ammo >= 1f;
                    if (fighter.Kind == ShotKind.Lob)
                        indicator.ShowLob(fighter.transform.position, aimDir.Value, LobDistance(aimDistance), LobBlastRadius(), ready);
                    else
                        indicator.Show(fighter.transform.position, aimDir.Value, fighter.range, ready);
                }
                else indicator.Hide();
            }

            // ---- buffered shot
            if (_hasBuffered)
            {
                if (fighter.TryThrow(_bufferedDir, _bufferedDistance)) _hasBuffered = false;
                else if (Time.unscaledTime > _bufferUntil || !canAct) _hasBuffered = false;
            }

            if (sticks != null) sticks.SetCooldown(fighter.Cooldown01);
        }

        /// <summary>How far a lobbed shot lands for a stick pulled this far (0..1).</summary>
        float StickDistance(float magnitude)
        {
            float dead = sticks != null ? sticks.aimDeadzone : 0.28f;
            float t = Mathf.InverseLerp(dead, 1f, magnitude);
            float min = fighter.Champion != null ? fighter.Champion.lobMinRange : 4f;
            return Mathf.Lerp(min, fighter.range, t);
        }

        float LobDistance(float wanted)
        {
            float min = fighter.Champion != null ? fighter.Champion.lobMinRange : 4f;
            return Mathf.Clamp(wanted > 0f ? wanted : fighter.range * 0.7f, min, Mathf.Max(min, fighter.range));
        }

        float LobBlastRadius()
        {
            var def = fighter.Champion;
            var prefab = def != null ? def.GetProjectile(fighter.team, 0) : fighter.projectilePrefab;
            if (prefab == null) return 1.7f;
            return prefab.blastRadius * (fighter.HasBonus(BonusType.Special) ? prefab.powerBlastScale : 1f);
        }

        void UpdateMouse(ref Vector3? aimDir, ref float aimDistance)
        {
            var mouse = Mouse.current;
            if (mouse == null || (sticks != null && sticks.TouchActive))
            {
                _mouseDown = _mouseManual = false;
                return;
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
            if (!_mouseDown) return;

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
                return;
            }

            if (!mouse.leftButton.isPressed)
            {
                if (_mouseManual) Fire(dir, distance);
                else FireAuto();
                _mouseDown = _mouseManual = false;
            }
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
            return dir.sqrMagnitude > 0.01f ? dir.normalized : Arena.Forward(fighter.team);
        }

        bool TouchIsManual(Vector2 pos)
        {
            float threshold = mouseDragToAimPixels * (sticks.canvas ? sticks.canvas.scaleFactor : 1f);
            _manualTouch |= Time.unscaledTime - _touchStart > mouseHoldToAim ||
                            (pos - _touchOrigin).sqrMagnitude > threshold * threshold;
            return _manualTouch;
        }

        void OnPointReleased(Vector2 pos)
        {
            if (!_trackingTouch) return;
            _trackingTouch = false;
            if (!fighter || !fighter.IsAlive || fighter.controlLocked || fighter.IsStunned) return;
            if (TouchIsManual(pos))
            {
                var dir = DirectionToCursor(pos,out float distance);
                Fire(dir,distance);
            }
            else FireAuto();
        }

        void OnStickReleased(Vector2 stick)
        {
            Fire(new Vector3(stick.x, 0f, stick.y).normalized, StickDistance(stick.magnitude));
        }

        void FireAuto()
        {
            if (fighter == null) return;
            Vector3 dir = fighter.opponent != null && fighter.opponent.IsAlive
                ? fighter.opponent.transform.position - fighter.transform.position
                : Arena.Forward(fighter.team);
            dir.y = 0f;
            bool splitting = fighter.Kind == ShotKind.Splitter && fighter.ActiveBolts.Count > 0;
            // lobbed shots land on the opponent (distance -1 = the fighter works it out)
            if (Fire(dir, fighter.opponent != null && fighter.opponent.IsAlive ? dir.magnitude : -1f)
                && indicator != null && !splitting && fighter.Kind != ShotKind.Lob)
                indicator.Flash(fighter.transform, dir, fighter.range, autoAimFlash);
        }

        bool Fire(Vector3 dir, float distance)
        {
            if (fighter.TryThrow(dir, distance)) return true;
            _bufferedDir = dir;
            _bufferedDistance = distance;
            _bufferUntil = Time.unscaledTime + inputBuffer;
            _hasBuffered = true;
            return false;
        }
    }
}
