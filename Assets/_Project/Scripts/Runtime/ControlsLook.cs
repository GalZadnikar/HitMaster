using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// How the sticks and the ulti button look while a match runs. TwinStickInput decides what they do; this only paints it:
    ///   - the thumb buttons sink in and grow a little when they are held, and a light on the rim shows where they pull to;
    ///   - the aim button shows what the hero throws, and turns grey with a cross while letting go would cancel the shot;
    ///   - a ring around it fills while the hero reloads and is gone as soon as he can throw;
    ///   - the ulti fills with light from below, with the hero's own ulti as its picture. When it is full, a golden frame snaps on
    ///     with one big moment, and then it burns quietly: low flames around it, and a small hop every few seconds until it is used.
    /// Built by HitMaster > Build Match Controls (ProControls.cs).
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class ControlsLook : MonoBehaviour
    {
        public TwinStickInput sticks;
        public PlayerController player;

        [Header("Sticks")]
        public Image moveBeam;
        public Image aimBeam, aimKnob, aimIcon, aimCross;
        public Sprite knobReady, knobOff;
        public Color iconColor = new Color(0.36f, 0.15f, 0.02f, 1f);
        public CanvasGroup reload;
        public Image reloadFill;
        [Tooltip("The same ring while a beam is being charged.")]
        public Color chargedColor = new Color(0.35f, 0.95f, 1f);

        [Header("Ulti")]
        public RectTransform ulti;
        public RawImage core, aura;
        public Image frame, frameReady, charge, rays, wave, gloss;
        public CanvasGroup percentPlate;
        public TMP_Text percent;
        public RectTransform word;
        public UiBurst burst;
        public UiTwinkle twinkle;
        [Tooltip("The thumb button: only there while the ulti is being aimed.")]
        public CanvasGroup ultiThumb;
        [Tooltip("The ultis' pictures, one per ShotKind.")]
        public Texture[] ultiPictures = new Texture[0];
        [Tooltip("How strong the flames and the light behind it are while it waits (the first second is always at full strength).")]
        [Range(0f, 1f)] public float waitingFlames = 0.62f, waitingRays = 0.18f;
        [Tooltip("Seconds between two reminders (a hop and a ring that runs outwards).")]
        public float remindEvery = 4.5f;
        [Tooltip("Colour of the charge ring while it fills, and when it is full.")]
        public Color chargeColor = new Color(1f, 0.45f, 0.9f), fullColor = new Color(1f, 0.92f, 0.45f);

        /// <summary>Size of the reload ring: smaller while the throw button has no ring of its own (Tutorial).</summary>
        [System.NonSerialized] public float ringSize = 1f;

        static readonly int FillId = Shader.PropertyToID("_Fill"), ReadyId = Shader.PropertyToID("_Ready"), ClockId = Shader.PropertyToID("_Clock");

        ChampionDef _shown;
        Material _core, _aura;
        Vector2 _coreRest;
        float _fill, _ready, _readyAt = -10f, _bump, _reloadShown, _press, _moveLight, _aimLight;
        int _shownPercent = -1;
        bool _was;

        void Awake()
        {
            // copies: the numbers change every frame and must not end up in the assets
            if (core != null && core.material != null) core.material = _core = new Material(core.material);
            if (aura != null && aura.material != null) aura.material = _aura = new Material(aura.material);
            if (core != null) _coreRest = ((RectTransform)core.transform.parent).anchoredPosition;
        }

        void OnDestroy()
        {
            if (_core != null) Destroy(_core);
            if (_aura != null) Destroy(_aura);
        }

        void OnEnable()
        {
            _was = false;
            _ready = 0f;
            _fill = sticks != null ? sticks.UltiCharge01 : 0f;
            _readyAt = -10f;
            _shown = null;
            _shownPercent = -1;
        }

        void LateUpdate()
        {
            if (sticks == null) return;
            var fighter = player != null ? player.fighter : null;
            if (fighter != null && (fighter.Champion != _shown || fighter.SecondUlti != _second)) Dress(fighter.Champion, fighter.SecondUlti);
            float dt = Time.unscaledDeltaTime;

            // ---- the light on the rim
            Light(moveBeam, sticks.move, ref _moveLight, dt);
            Light(aimBeam, sticks.aim, ref _aimLight, dt);

            // ---- letting go in the middle cancels: say so before it happens
            bool cancel = sticks.aim.Held && sticks.aim.draggedPastDeadzone && !sticks.AimManual;
            if (aimKnob != null) aimKnob.sprite = cancel && knobOff != null ? knobOff : knobReady;
            if (aimCross != null && aimCross.enabled != cancel) aimCross.enabled = cancel;
            if (aimIcon != null) aimIcon.enabled = !cancel && aimIcon.sprite != null;

            // ---- how a held button gives way
            Press(sticks.move, dt);
            Press(sticks.aim, dt);

            // ---- the reload ring is only there while there is something to wait for
            if (reload != null && fighter != null)
            {
                bool charges = fighter.IsCharging || fighter.IsBeamLocked;
                bool wait = fighter.IsAlive && (fighter.Ammo < 1f || charges);
                _reloadShown = Mathf.MoveTowards(_reloadShown, wait ? 1f : 0f, dt / (wait ? 0.08f : 0.22f));
                reload.alpha = _reloadShown;
                if (reloadFill != null)
                {
                    reloadFill.fillAmount = charges ? (fighter.IsCharging ? fighter.Charge01 : 1f) : wait ? 1f - fighter.Cooldown01 : 1f;
                    if (charges) reloadFill.color = fighter.Charge01 >= 1f ? Color.Lerp(chargedColor, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f)) : chargedColor;
                    else reloadFill.color = wait ? Color.Lerp(new Color(1f, 0.62f, 0.2f), new Color(1f, 0.93f, 0.55f), reloadFill.fillAmount) : Color.white;
                }
                reload.transform.localScale = Vector3.one * (ringSize * (wait ? 1f : 1f + 0.1f * (1f - _reloadShown)));
                if (aimIcon != null) aimIcon.color = new Color(iconColor.r, iconColor.g, iconColor.b, wait ? 0.45f : 1f);
            }

            _soft = fighter != null && fighter.UltiByTime;
            PaintUlti(dt);
        }

        /// <summary>An ulti that comes back every few seconds makes no fuss about it.</summary>
        bool _soft;

        bool _second;

        void Dress(ChampionDef hero, bool second)
        {
            _shown = hero;
            _second = second;
            if (hero == null) return;
            if (aimIcon != null && hero.specialIcon != null) aimIcon.sprite = hero.specialIcon;
            int kind = second && hero.ultiSecond != null ? (int)hero.ultiSecond.kind : (int)hero.kind;
            if (core != null && kind < ultiPictures.Length && ultiPictures[kind] != null) core.texture = ultiPictures[kind];
        }

        static void Light(Image beam, VirtualStick stick, ref float shown, float dt)
        {
            if (beam == null) return;
            float pull = stick.Held ? stick.value.magnitude : 0f;
            shown = Mathf.MoveTowards(shown, pull > 0.12f ? Mathf.Lerp(0.35f, 1f, pull) : 0f, dt * 9f);
            beam.color = new Color(1f, 1f, 1f, shown);
            if (pull > 0.12f) beam.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(stick.value.y, stick.value.x) * Mathf.Rad2Deg - 90f);
        }

        static void Press(VirtualStick stick, float dt)
        {
            if (stick.knob == null) return;
            float want = stick.Held ? 1.1f : 1f;
            stick.knob.localScale = Vector3.one * Mathf.MoveTowards(stick.knob.localScale.x, want, dt * 1.6f);
        }

        // ------------------------------------------------------------------ the ulti

        void PaintUlti(float dt)
        {
            if (ulti == null || !ulti.gameObject.activeInHierarchy) return;
            float now = Time.unscaledTime, target = sticks.UltiCharge01;
            bool ready = sticks.UltiReady;

            // the level rises smoothly, with a small bump for every hit
            if (target > _fill + 0.001f && !ready) _bump = Mathf.Max(_bump, 0.6f);
            _fill = target < _fill ? Mathf.MoveTowards(_fill, target, dt * 4f) : Mathf.Lerp(_fill, target, 1f - Mathf.Exp(-9f * dt));
            _bump = Mathf.MoveTowards(_bump, 0f, dt * 3.4f);

            if (ready && !_was)
            {
                _readyAt = now;
                if (burst != null && !_soft) burst.Fire(new Color(1f, 0.5f, 0.95f), new Color(1f, 0.88f, 0.35f));
            }
            _was = ready;
            _ready = Mathf.MoveTowards(_ready, ready ? 1f : 0f, dt / (ready ? 0.18f : 0.12f));
            float since = now - _readyAt;
            // the moment it is full is loud; after that it must not pull the eye off the fight
            float loud = ready && !_soft ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1.6f, since)) : 0f;

            if (_core != null)
            {
                _core.SetFloat(FillId, ready ? 1f : _fill);
                _core.SetFloat(ReadyId, _ready);
                _core.SetFloat(ClockId, now);
            }
            if (aura != null)
            {
                bool on = _ready > 0.01f;
                if (aura.enabled != on) aura.enabled = on;
                aura.color = new Color(1f, 1f, 1f, _ready * Mathf.Lerp(waitingFlames, 1f, loud));
                if (_aura != null) _aura.SetFloat(ClockId, now);
                aura.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, Mathf.Lerp(0.93f, 1f, loud), _ready);
            }
            if (charge != null)
            {
                charge.fillAmount = ready ? 1f : _fill;
                charge.color = Color.Lerp(chargeColor, fullColor, _ready);
            }
            if (frame != null) frame.color = new Color(1f, 1f, 1f, 1f - _ready);
            if (frameReady != null)
            {
                frameReady.color = new Color(1f, 1f, 1f, _ready);
                // the golden frame comes down from big
                float slam = Mathf.Clamp01(since / 0.22f);
                frameReady.rectTransform.localScale = Vector3.one * (ready ? Mathf.Lerp(_soft ? 1.15f : 1.7f, 1f, slam * slam) : 1f);
            }
            if (rays != null)
            {
                rays.color = new Color(1f, 0.72f, 1f, Mathf.Lerp(waitingRays, 0.5f, loud) * _ready);
                rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, now * -14f);
            }
            if (wave != null)
            {
                // a ring runs outwards when it is full, and again now and then as a reminder
                float beat = ready ? Mathf.Repeat(since, remindEvery) / 0.6f : 1f;
                bool on = beat < 1f;
                if (wave.enabled != on) wave.enabled = on;
                if (on)
                {
                    wave.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, since < 1f ? 2.1f : 1.35f, 1f - (1f - beat) * (1f - beat));
                    wave.color = new Color(1f, 0.8f, 1f, (1f - beat) * (since < 1f ? 0.9f : 0.5f));
                }
            }
            if (twinkle != null && twinkle.enabled != loud > 0f) twinkle.enabled = loud > 0f;

            // ---- how far it is, in a number; and the word when it is there
            if (percentPlate != null) percentPlate.alpha = Mathf.MoveTowards(percentPlate.alpha, ready ? 0f : 1f, dt * 8f);
            if (percent != null && !ready)
            {
                int p = Mathf.Min(99, Mathf.FloorToInt(target * 100f + 0.01f));
                if (p != _shownPercent)
                {
                    _shownPercent = p;
                    percent.text = p + "%";
                }
            }
            if (word != null)
            {
                bool on = ready && !sticks.ulti.Held;
                if (word.gameObject.activeSelf != on) word.gameObject.SetActive(on);
                if (on)
                {
                    float pop = Mathf.Clamp01((since - 0.12f) / 0.26f), back = pop - 1f;
                    float size = 1f + 2.4f * back * back * back + 1.4f * back * back;
                    word.localScale = Vector3.one * Mathf.Max(0.001f, size * (1f + 0.022f * Mathf.Sin(now * 4f)));
                }
            }

            // ---- the whole button: a bump with every hit, a hop now and then while it waits
            float hop = 0f, tilt = 0f;
            if (ready && !sticks.ulti.Held && since > 0.6f)
            {
                float t = Mathf.Repeat(since - 0.6f, remindEvery) / 0.5f;
                if (t < 1f)
                {
                    hop = Mathf.Sin(t * Mathf.PI) * 7f;
                    tilt = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 4f;
                }
            }
            if (ultiThumb != null) ultiThumb.alpha = Mathf.MoveTowards(ultiThumb.alpha, sticks.UltiManual ? 1f : 0f, dt * 12f);
            var middle = (RectTransform)core.transform.parent;
            _press = Mathf.MoveTowards(_press, sticks.ulti.Held ? 1f : 0f, dt * 10f);
            float scale = (1f + 0.1f * Mathf.Sin(_bump / 0.6f * Mathf.PI)) * (1f - 0.05f * _press);
            if (ready && since < 0.45f) scale *= 1f + (_soft ? 0.08f : 0.22f) * Mathf.Sin(since / 0.45f * Mathf.PI);
            middle.localScale = Vector3.one * scale;
            middle.localRotation = Quaternion.Euler(0f, 0f, tilt);
            // it leans a little towards where the thumb pulls
            middle.anchoredPosition = _coreRest + Vector2.up * hop + sticks.ulti.value * 14f;
        }
    }
}
