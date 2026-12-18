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
        [Tooltip("A shot pressed slightly before the cooldown ends still fires.")]
        public float inputBuffer = 0.25f;
        public float autoAimFlash = 0.18f;

        bool _mouseDown, _mouseManual;
        float _mouseDownTime;
        Vector2 _mouseDownPos;
        Vector3 _bufferedDir;
        float _bufferUntil;
        bool _hasBuffered;

        void OnEnable()
        {
            if (sticks == null) return;
            sticks.AimReleased += OnStickReleased;
            sticks.AimTapped += FireAuto;
        }

        void OnDisable()
        {
            if (sticks == null) return;
            sticks.AimReleased -= OnStickReleased;
            sticks.AimTapped -= FireAuto;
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
            if (sticks != null && sticks.AimManual)
                aimDir = new Vector3(sticks.Aim.x, 0f, sticks.Aim.y).normalized;
            UpdateMouse(ref aimDir);

            bool canAct = fighter.IsAlive && !fighter.controlLocked && !fighter.IsStunned;
            fighter.AimOverride = canAct ? aimDir : null;
            if (indicator != null)
            {
                if (aimDir.HasValue && canAct)
                    indicator.Show(fighter.transform.position, aimDir.Value, fighter.range, fighter.Cooldown01 <= 0f);
                else
                    indicator.Hide();
            }

            // ---- buffered shot
            if (_hasBuffered)
            {
                if (fighter.TryThrow(_bufferedDir)) _hasBuffered = false;
                else if (Time.unscaledTime > _bufferUntil || !canAct) _hasBuffered = false;
            }

            if (sticks != null) sticks.SetCooldown(fighter.Cooldown01);
        }

        void UpdateMouse(ref Vector3? aimDir)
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

            Vector3 dir = DirectionToCursor(pos);
            if (_mouseManual) aimDir = dir;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                _mouseDown = _mouseManual = false;
                aimDir = null;
                return;
            }

            if (!mouse.leftButton.isPressed)
            {
                if (_mouseManual) Fire(dir);
                else FireAuto();
                _mouseDown = _mouseManual = false;
            }
        }

        Vector3 DirectionToCursor(Vector2 screenPos)
        {
            if (cam == null) return Arena.Forward(fighter.team);
            Ray ray = cam.ScreenPointToRay(screenPos);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (!ground.Raycast(ray, out float enter)) return Arena.Forward(fighter.team);
            Vector3 dir = ray.GetPoint(enter) - fighter.transform.position;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.01f ? dir.normalized : Arena.Forward(fighter.team);
        }

        void OnStickReleased(Vector2 screenDir)
        {
            Fire(new Vector3(screenDir.x, 0f, screenDir.y));
        }

        void FireAuto()
        {
            if (fighter == null) return;
            Vector3 dir = fighter.opponent != null && fighter.opponent.IsAlive
                ? fighter.opponent.transform.position - fighter.transform.position
                : Arena.Forward(fighter.team);
            dir.y = 0f;
            if (Fire(dir) && indicator != null)
                indicator.Flash(fighter.transform, dir, fighter.range, autoAimFlash);
        }

        bool Fire(Vector3 dir)
        {
            if (fighter.TryThrow(dir)) return true;
            _bufferedDir = dir;
            _bufferUntil = Time.unscaledTime + inputBuffer;
            _hasBuffered = true;
            return false;
        }
    }
}
