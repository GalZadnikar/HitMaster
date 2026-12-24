using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace DawnOfPlay.HitMaster
{
    [Serializable]
    public class VirtualStick
    {
        public RectTransform baseRect;
        public RectTransform knob;
        public CanvasGroup group;
        [Tooltip("Knob travel in canvas units.")]
        public float radius = 110f;

        [NonSerialized] public int finger = TwinStickInput.NoFinger;
        [NonSerialized] public Vector2 value;
        [NonSerialized] public bool draggedPastDeadzone;
        [NonSerialized] public Vector2 centerScreen;
        [NonSerialized] public Vector2 homeAnchored;

        public bool Held => finger != TwinStickInput.NoFinger;

        // where the knob was during the last moments (to undo a slip while the thumb lifts)
        const int HistorySize = 12;
        readonly float[] _histTime = new float[HistorySize];
        readonly Vector2[] _histValue = new Vector2[HistorySize];
        int _histCount, _histHead;

        public void ClearHistory() => _histCount = 0;

        public void Record(float time)
        {
            _histTime[_histHead] = time;
            _histValue[_histHead] = value;
            _histHead = (_histHead + 1) % HistorySize;
            if (_histCount < HistorySize) _histCount++;
        }

        /// <summary>The stick value at 'time' (the newest recorded one that is not younger).</summary>
        public bool ValueAt(float time, out Vector2 past)
        {
            for (int n = 1; n <= _histCount; n++)
            {
                int i = (_histHead - n + HistorySize * 2) % HistorySize;
                if (_histTime[i] > time) continue;
                past = _histValue[i];
                return true;
            }
            past = Vector2.zero;
            return false;
        }
    }

    /// <summary>
    /// Brawl Stars style twin sticks. Left half of the screen = move, right half = aim.
    /// Aim stick: tap = auto-aim shot, drag = manual aim, release = fire, drag back to the centre = cancel.
    /// It floats: it appears where the thumb lands in the right half.
    /// Ulti stick: a smaller button with its own colour that fills up as hits land. It only reacts when it is full,
    /// and then works like the aim stick (tap = auto-aim, drag = aim, release = fire, back to the centre = cancel).
    /// Touches are polled directly (no EventSystem needed). The mouse can grab a stick by pressing on it,
    /// which is handy for testing the touch controls in the Game view.
    /// In a web browser on a computer the sticks are hidden and a WASD + mouse hint shows instead (ComputerBrowser).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class TwinStickInput : MonoBehaviour
    {
        public const int NoFinger = -1;
        const int MouseFinger = -100;

        /// <summary>UI that sits where the sticks are (chat button, chat panel): a touch that starts on one of these never reaches the sticks.</summary>
        public static readonly List<RectTransform> Blockers = new List<RectTransform>();
        static float _ignoreNewUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh()
        {
            Blockers.Clear();
            _ignoreNewUntil = 0f;
            KeyboardAndMouse = false;
            AttackHidden = false;
        }

        /// <summary>
        /// Before FIGHT! the aim stick and the ulti button are not there, and pop up when the clock runs out (MatchIntro).
        /// A thumb that already rests on their side takes the stick in that moment.
        /// </summary>
        public static bool AttackHidden;
        const float AttackPopTime = 0.3f;
        float _attackIn = 1f;

        readonly HashSet<int> _blocked = new HashSet<int>();

        /// <summary>For a moment, touches that are not already on a stick are ignored (a UI tap that closes a panel over the sticks).</summary>
        public static void IgnoreNewTouches(float seconds) => _ignoreNewUntil = Mathf.Max(_ignoreNewUntil, Time.unscaledTime + seconds);

        static bool OverBlocker(Vector2 screenPos)
        {
            for (int i = Blockers.Count - 1; i >= 0; i--)
            {
                var rect = Blockers[i];
                if (rect == null) { Blockers.RemoveAt(i); continue; }
                if (rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPos, null)) return true;
            }
            return false;
        }

        public const string FingerAimKey = "hm.fingerAim";
        public RectTransform menuButton;
        public bool FingerAim { get; private set; }
        public bool Pointing => _pointer != NoFinger;
        public Vector2 Point { get; private set; }
        public event Action<Vector2> PointReleased;
        int _pointer = NoFinger;

        public Canvas canvas;
        public VirtualStick move = new VirtualStick();
        public VirtualStick aim = new VirtualStick();
        public Image cooldownRing;

        [Header("Ulti button (optional)")]
        public VirtualStick ulti = new VirtualStick();
        [Tooltip("Radial fill that shows how far the ulti has charged.")]
        public Image ultiFill;
        [Tooltip("Shown only while the ulti is full (glow, 'ULTI' label...).")]
        public GameObject ultiReadyMark;
        public float ultiChargingAlpha = 0.55f;
        [Tooltip("How much the full ulti button pulses.")]
        public float ultiPulse = 0.07f;

        [Header("Behaviour")]
        [Tooltip("The stick base jumps to where the thumb lands.")]
        public bool floating = true;
        [Range(0.05f, 0.9f)] public float aimDeadzone = 0.28f;
        [Tooltip("A thumb that slips into the centre during this last moment before lifting still fires (dragging back and holding there cancels).")]
        [Range(0f, 0.15f)] public float cancelGrace = 0.06f;
        [Tooltip("Touches above this fraction of the screen height are ignored.")]
        [Range(0.3f, 1f)] public float maxTouchHeight = 0.85f;
        public float idleAlpha = 0.35f;
        public float activeAlpha = 1f;

        [Header("Computer browser (keyboard + mouse)")]
        [Tooltip("Background of the WASD + mouse hint shown instead of the sticks (sliced if it has borders). Empty = a dark see-through box.")]
        public Sprite keyHintBackground;
        [Tooltip("Font of the hint. Empty = a bold font from this canvas.")]
        public Font keyHintFont;
        [Tooltip("Distance of the hint from the bottom, in canvas units.")]
        public float keyHintBottom = 70f;
        [Tooltip("Editor only: behave like a computer browser (no sticks, keyboard hint) to try it in Play mode. Call ApplyInputMode after changing it while playing.")]
        public bool editorComputerBrowser;

        public Vector2 Move => move.value;
        public Vector2 Aim => aim.value;
        public bool AimManual => aim.Held && aim.draggedPastDeadzone && aim.value.magnitude > aimDeadzone;
        public Vector2 Ulti => ulti.value;
        /// <summary>The ulti stick is being dragged to aim.</summary>
        public bool UltiManual => ulti.Held && ulti.draggedPastDeadzone && ulti.value.magnitude > aimDeadzone;
        /// <summary>The ulti is full (set by the PlayerController every frame).</summary>
        public bool UltiReady { get; private set; }
        bool HasUlti => ulti.baseRect != null;
        public bool TouchActive { get; private set; }
        /// <summary>True while the mouse is holding one of the on-screen sticks.</summary>
        public bool MouseOnStick => move.finger == MouseFinger || aim.finger == MouseFinger || ulti.finger == MouseFinger;

        /// <summary>Aim stick released after a drag. Argument = the stick value on screen (x right, y up, length up to 1).</summary>
        public event Action<Vector2> AimReleased;
        /// <summary>Aim stick tapped without dragging: auto-aim.</summary>
        public event Action AimTapped;
        /// <summary>Ulti stick released after a drag (same meaning as AimReleased).</summary>
        public event Action<Vector2> UltiReleased;
        /// <summary>Ulti stick tapped without dragging: auto-aimed ulti.</summary>
        public event Action UltiTapped;

        void Awake()
        {
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            move.homeAnchored = move.baseRect.anchoredPosition;
            aim.homeAnchored = aim.baseRect.anchoredPosition;
            if (HasUlti) ulti.homeAnchored = ulti.baseRect.anchoredPosition;
            ApplyInputMode();
        }

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            FingerAim = PlayerPrefs.GetInt(FingerAimKey,0) == 1;
            ApplyInputMode();
            ShowAttack();
        }

        void OnDisable()
        {
            _pointer = NoFinger;
            TouchActive = false;
            _blocked.Clear();
            Release(move, false);
            Release(aim, false);
            Release(ulti, false);
            EnhancedTouchSupport.Disable();
        }

        void Update()
        {
            var touches = Touch.activeTouches;
            TouchActive = touches.Count > 0;
            if (TouchActive && _sticksHidden)
            {
                _touchSeen = true; // a touchscreen computer: give the fingers their sticks back
                ApplyInputMode();
            }

            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                int id = t.touchId;
                if (move.finger != id && aim.finger != id && ulti.finger != id && _pointer != id)
                {
                    // not on a stick (yet): touches that belong to other UI stay away from the sticks for good
                    bool blocked = _blocked.Contains(id) || Time.unscaledTime < _ignoreNewUntil || OverBlocker(t.startScreenPosition);
                    if (blocked)
                    {
                        if (ended) _blocked.Remove(id);
                        else _blocked.Add(id);
                        continue;
                    }
                }
                if (HandleUlti(id, t.screenPosition, t.startScreenPosition, ended)) continue;
                if (FingerAim) HandleDirect(t.touchId, t.screenPosition, t.phase);
                else HandlePointer(t.touchId, t.screenPosition, ended);
            }
            if (Pointing)
            {
                bool found = false;
                for (int i = 0; i < touches.Count; i++)
                    if (touches[i].touchId == _pointer) found = true;
                if (!found) _pointer = NoFinger;
            }
            ReleaseIfFingerGone(move, touches);
            ReleaseIfFingerGone(aim, touches);
            ReleaseIfFingerGone(ulti, touches);

            var mouse = Mouse.current;
            if (mouse != null && !TouchActive && !_sticksHidden)
            {
                Vector2 pos = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame && !OverBlocker(pos) && Time.unscaledTime >= _ignoreNewUntil)
                {
                    var s = StickUnder(pos);
                    if (s != null && !s.Held)
                    {
                        Begin(s, MouseFinger, pos, false);
                        if (s == ulti) s.centerScreen = pos;
                    }
                }
                var held = move.finger == MouseFinger ? move : aim.finger == MouseFinger ? aim : ulti.finger == MouseFinger ? ulti : null;
                if (held != null)
                {
                    if (mouse.leftButton.isPressed) Drag(held, pos);
                    else Release(held, true);
                }
            }

            Fade(move);
            Fade(aim);
            ShowUlti();
            ShowAttack();
        }

        /// <summary>Hides the attack buttons, or lets them pop up: bright at first, then they fade to their resting look.</summary>
        void ShowAttack()
        {
            if (AttackHidden)
            {
                _attackIn = 0f;
                Release(aim, false);
                Release(ulti, false);
            }
            else if (_attackIn >= 1f) return;
            else _attackIn = Mathf.Min(1f, _attackIn + Time.unscaledDeltaTime / AttackPopTime);
            float size = 1f - Mathf.Pow(1f - _attackIn, 3f) + 0.18f * Mathf.Sin(_attackIn * Mathf.PI);
            foreach (var s in new[] { aim, ulti })
            {
                if (s.baseRect == null) continue;
                s.baseRect.localScale = Vector3.one * (_attackIn >= 1f ? 1f : size);
                if (s.group != null) s.group.alpha = _attackIn > 0f ? activeAlpha : 0f;
            }
        }

        // ------------------------------------------------------------------ ulti button

        /// <summary>How full the ulti is (0..1). Called by the PlayerController every frame.</summary>
        public void SetUlti(float charge01)
        {
            _ultiCharge = Mathf.Clamp01(charge01);
            bool ready = _ultiCharge >= 1f;
            if (UltiReady && !ready && ulti.Held) Release(ulti, false); // used up or lost while the thumb was on it
            UltiReady = ready;
        }

        float _ultiCharge;
        /// <summary>How full the ulti is, 0..1 (for ControlsLook).</summary>
        public float UltiCharge01 => _ultiCharge;
        bool _ultiAvailable = true;

        /// <summary>Hides the ulti button for a hero that has not unlocked its ulti yet.</summary>
        public void SetUltiAvailable(bool on)
        {
            if (_ultiAvailable == on) return;
            _ultiAvailable = on;
            if (!on) Release(ulti, false);
            if (HasUlti) ulti.baseRect.gameObject.SetActive(on);
        }

        bool InsideUlti(Vector2 screenPos)
        {
            if (!HasUlti || AttackHidden || !ulti.baseRect.gameObject.activeInHierarchy) return false;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            Vector2 c = RectTransformUtility.WorldToScreenPoint(null, ulti.baseRect.position);
            float r = ulti.baseRect.rect.width * 0.5f * scale * 1.15f;
            return (screenPos - c).sqrMagnitude <= r * r;
        }

        /// <summary>True when this touch belongs to the ulti button (it then never reaches the other sticks).</summary>
        bool HandleUlti(int id, Vector2 pos, Vector2 start, bool ended)
        {
            if (!HasUlti) return false;
            if (ulti.finger == id)
            {
                if (ended) Release(ulti, true);
                else Drag(ulti, pos);
                return true;
            }
            if (move.finger == id || aim.finger == id || _pointer == id) return false;
            if (!InsideUlti(start)) return false;
            if (!UltiReady || ulti.Held)
            {
                if (!ended) _blocked.Add(id); // not charged yet: the tap does nothing (and does not start an aim)
                return true;
            }
            if (ended)
            {
                UltiTapped?.Invoke(); // began and ended before we ever saw it
                return true;
            }
            Begin(ulti, id, pos, false);
            ulti.centerScreen = pos; // the button stays put; the drag is measured from where the thumb landed
            Drag(ulti, pos);
            return true;
        }

        void ShowUlti()
        {
            if (!HasUlti) return;
            if (ultiFill != null) ultiFill.fillAmount = _ultiCharge;
            if (ultiReadyMark != null && ultiReadyMark.activeSelf != UltiReady) ultiReadyMark.SetActive(UltiReady);
            if (ulti.group != null)
                ulti.group.alpha = Mathf.MoveTowards(ulti.group.alpha, UltiReady ? activeAlpha : ultiChargingAlpha, Time.unscaledDeltaTime * 6f);
            float pulse = UltiReady && !ulti.Held ? 1f + ultiPulse * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f)) : 1f;
            ulti.baseRect.localScale = Vector3.one * pulse;
        }

        public void SetCooldown(float remaining01)
        {
            if (cooldownRing != null) cooldownRing.fillAmount = 1f - Mathf.Clamp01(remaining01);
        }

        bool InsideMove(Vector2 pos)
        {
            var rect = move.baseRect;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,pos,null,out var local)
                && (local - rect.rect.center).sqrMagnitude <= rect.rect.width * rect.rect.width * .25f;
        }

        // Assign roles only on touchdown. Crossing the stick boundary never swaps fingers.
        void HandleDirect(int id, Vector2 pos, TouchPhase phase)
        {
            if (phase == TouchPhase.Began)
            {
                if (menuButton && RectTransformUtility.RectangleContainsScreenPoint(menuButton,pos)) return;
                if (InsideMove(pos))
                {
                    if (!move.Held) Begin(move,id,pos,false);
                }
                else if (!Pointing)
                {
                    _pointer = id;
                    Point = pos;
                }
            }
            bool ended = phase == TouchPhase.Ended || phase == TouchPhase.Canceled;
            if (move.finger == id)
            {
                if (ended) Release(move,false);
                else Drag(move,pos);
            }
            else if (_pointer == id)
            {
                Point = pos;
                if (!ended) return;
                _pointer = NoFinger;
                if (phase == TouchPhase.Ended && !InsideMove(pos)) PointReleased?.Invoke(pos);
            }
        }

        void HandlePointer(int id, Vector2 pos, bool ended)
        {
            var s = move.finger == id ? move : aim.finger == id ? aim : null;
            if (s == null)
            {
                bool rightSide = pos.x >= Screen.width * 0.5f;
                if (pos.y > Screen.height * maxTouchHeight) return;
                var side = rightSide ? aim : move;
                if (side.Held || (rightSide && AttackHidden)) return;

                if (ended)
                {
                    // began and ended before we ever saw it: a very quick tap
                    if (rightSide) AimTapped?.Invoke();
                    return;
                }
                Begin(side, id, pos, floating);
                s = side;
            }

            if (ended) Release(s, true);
            else Drag(s, pos);
        }

        void ReleaseIfFingerGone(VirtualStick s, UnityEngine.InputSystem.Utilities.ReadOnlyArray<Touch> touches)
        {
            if (!s.Held || s.finger == MouseFinger) return;
            for (int i = 0; i < touches.Count; i++)
                if (touches[i].touchId == s.finger) return;
            Release(s, true);
        }

        void Begin(VirtualStick s, int id, Vector2 screenPos, bool moveBase)
        {
            s.finger = id;
            s.draggedPastDeadzone = false;
            s.value = Vector2.zero;
            s.ClearHistory();
            if (moveBase) s.baseRect.position = new Vector3(screenPos.x, screenPos.y, 0f);
            s.centerScreen = RectTransformUtility.WorldToScreenPoint(null, s.baseRect.position);
        }

        void Drag(VirtualStick s, Vector2 screenPos)
        {
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            Vector2 delta = (screenPos - s.centerScreen) / Mathf.Max(0.0001f, scale);
            s.value = Vector2.ClampMagnitude(delta / s.radius, 1f);
            s.knob.anchoredPosition = s.value * s.radius;
            if (s.value.magnitude > aimDeadzone) s.draggedPastDeadzone = true;
            s.Record(Time.unscaledTime);
        }

        void Release(VirtualStick s, bool notify)
        {
            if (!s.Held) return;
            Vector2 value = s.value;
            bool dragged = s.draggedPastDeadzone;

            s.finger = NoFinger;
            s.value = Vector2.zero;
            s.draggedPastDeadzone = false;
            s.knob.anchoredPosition = Vector2.zero;
            s.baseRect.anchoredPosition = s.homeAnchored;

            if (!notify || s == move) return;
            bool isUlti = s == ulti;
            if (!dragged) (isUlti ? UltiTapped : AimTapped)?.Invoke();
            else if (value.magnitude > aimDeadzone) (isUlti ? UltiReleased : AimReleased)?.Invoke(value);
            else if (cancelGrace > 0f && s.ValueAt(Time.unscaledTime - cancelGrace, out Vector2 past) && past.magnitude > aimDeadzone)
                (isUlti ? UltiReleased : AimReleased)?.Invoke(past); // the thumb slipped into the centre while lifting
            // dragged out and back to the centre (and held there a moment) = cancelled, nothing fires
        }

        VirtualStick StickUnder(Vector2 screenPos)
        {
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            if (UltiReady && InsideUlti(screenPos)) return ulti;
            if (FingerAim) return InsideMove(screenPos) ? move : null;
            foreach (var s in new[] { aim, move })
            {
                if (s == aim && AttackHidden) continue;
                Vector2 c = RectTransformUtility.WorldToScreenPoint(null, s.baseRect.position);
                float r = s.baseRect.rect.width * 0.5f * scale * 1.1f;
                if ((screenPos - c).sqrMagnitude <= r * r) return s;
            }
            return null;
        }

        // ------------------------------------------------------------------ computer browser: keyboard + mouse

        /// <summary>
        /// A web browser on a computer: there are no on-screen sticks there (you play with WASD + mouse, see PlayerController),
        /// and a hint with those controls sits where the sticks would be. Phone and tablet browsers and the app keep the sticks.
        /// </summary>
        public static bool ComputerBrowser => WebPlatform.IsWeb && !Application.isMobilePlatform;

        /// <summary>True while the sticks are hidden for keyboard + mouse play.</summary>
        public static bool KeyboardAndMouse { get; private set; }

        public const string KeyHintText =
            "<color=#FFD23F><b>WASD</b></color>  move        <color=#FFD23F><b>MOUSE</b></color>  aim\n" +
            "<size=30>Click: quick shot   \u00b7   Hold + release: aimed shot\nRight click: cancel   \u00b7   Space: auto shot   \u00b7   <color=#C98BFF><b>Q</b></color>: ulti</size>";

        bool _sticksHidden, _touchSeen;
        GameObject _keyHint;

        bool WantsKeyboardAndMouse => ComputerBrowser || (Application.isEditor && editorComputerBrowser);

        /// <summary>Shows the sticks, or hides them and shows the keyboard + mouse hint, for this device.</summary>
        public void ApplyInputMode()
        {
            _sticksHidden = WantsKeyboardAndMouse && !_touchSeen;
            KeyboardAndMouse = _sticksHidden;
            if (_sticksHidden)
            {
                Release(move, false);
                Release(aim, false);
                Release(ulti, false);
            }
            if (HasUlti)
            {
                // keyboard + mouse: the button stays as a charge display (Q throws it), moved clear of the key hint
                ulti.baseRect.anchoredPosition = _sticksHidden ? new Vector2(-130f, keyHintBottom + 310f) : ulti.homeAnchored;
            }
            if (move.baseRect != null) move.baseRect.gameObject.SetActive(!_sticksHidden);
            if (aim.baseRect != null) aim.baseRect.gameObject.SetActive(!_sticksHidden && !FingerAim);
            if (_sticksHidden && _keyHint == null) _keyHint = BuildKeyHint();
            if (_keyHint != null) _keyHint.SetActive(_sticksHidden);
        }

        GameObject BuildKeyHint()
        {
            var go = new GameObject("KeyboardMouseHint", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, keyHintBottom);
            rt.sizeDelta = new Vector2(900f, 190f);
            var bg = go.AddComponent<Image>();
            bg.raycastTarget = false; // clicks go through to the game (aiming starts anywhere)
            if (keyHintBackground != null)
            {
                bg.sprite = keyHintBackground;
                bg.type = keyHintBackground.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = new Color(1f, 1f, 1f, 0.9f);
            }
            else bg.color = new Color(0.03f, 0.07f, 0.13f, 0.62f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            var trt = (RectTransform)textGo.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(20f, 10f);
            trt.offsetMax = new Vector2(-20f, -10f);
            var text = textGo.AddComponent<Text>();
            text.raycastTarget = false;
            text.font = keyHintFont != null ? keyHintFont : CanvasFont();
            text.fontSize = 44;
            text.lineSpacing = 1.05f;
            text.supportRichText = true;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Color.white;
            text.text = KeyHintText;
            return go;
        }

        Font CanvasFont()
        {
            if (canvas != null)
            {
                Font any = null;
                foreach (var t in canvas.GetComponentsInChildren<Text>(true))
                {
                    if (t.font == null) continue;
                    if (t.font.name.Contains("Bold") && !t.font.name.Contains("Italic")) return t.font;
                    if (any == null) any = t.font;
                }
                if (any != null) return any;
            }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        void Fade(VirtualStick s)
        {
            if (s.group == null) return;
            float target = s.Held ? activeAlpha : idleAlpha;
            s.group.alpha = Mathf.MoveTowards(s.group.alpha, target, Time.unscaledDeltaTime * 6f);
        }
    }
}
