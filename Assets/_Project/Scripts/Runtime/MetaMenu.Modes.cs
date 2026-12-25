using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // What to play: the mode window and the bar on the home screen. On top of the two modes that are always there stands the
    // event with its clock (GameEvent). Its card is alive, and choosing it is a small jump through a warp gate: the screen
    // flies through the light and the home screen floats in space afterwards.
    // Built by ProModes (HitMaster > Refresh Mode Window).
    public partial class MetaMenu
    {
        const int Duel = 0, Crew = 1, Special = 2, Four = 3;
        const string EventCard = "Modes/Panel/Event", Bar1 = "Home/Mode/";
        static readonly Color Cyan = new Color(0.38f, 0.94f, 1f), Chosen = new Color(0.45f, 1f, 0.62f), Resting = new Color(0.81f, 0.55f, 1f);

        [Tooltip("The bar on the home screen: a duel or crew battle, and the Arena.")]
        public Sprite duelIcon, arenaIcon;

        [Header("Event")]
        [Tooltip("The foot of the button on the home screen, where the time stands (top and bottom colour).")]
        public Color tileTop = new Color(0.29f, 0.13f, 0.77f), tileLow = new Color(0.2f, 0.09f, 0.56f);
        [Tooltip("The clock's plate: normal, and on the last day (top and bottom colour).")]
        public Color clockTop = new Color(0.2f, 0.1f, 0.5f), clockLow = new Color(0.11f, 0.05f, 0.33f), lateTop = new Color(1f, 0.35f, 0.4f), lateLow = new Color(0.78f, 0.12f, 0.28f);

        /// <summary>What the player chose for playing alone.</summary>
        int _mode;
        bool _jumping;
        Coroutine _unfold;

        /// <summary>What PLAY starts right now. A party of two may choose, more always play 2v2.</summary>
        int Playing => InParty ? (Net.PartyCrew || _partySize > 2 ? Crew : Net.PartyEvent ? Special : Net.PartyArena ? Four : Duel)
            : _mode == Special && !(GameEvent.Open && GameEvent.Unlocked) ? Duel : _mode;

        void WireModes()
        {
            Click("Modes/Dim", CloseModes);
            Click("Modes/Panel/Close", CloseModes);
            Click("Modes/Panel/M0", () => SetMode(Duel));
            Click("Modes/Panel/M1", () => SetMode(Crew));
            Click("Modes/Panel/M2", () => SetMode(Four));
            Click(EventCard, PickEvent);
            Click("Modes/Panel/Arena/Previous", () => Arenas(-1));
            Click("Modes/Panel/Arena/Next", () => Arenas(1));
        }

        // ------------------------------------------------------------------ choosing

        void Keep(int mode)
        {
            _mode = mode;
            PlayerPrefs.SetInt(TeamsKey, mode);
            TellMode();
        }

        /// <summary>The party plays what the host chose.</summary>
        void TellMode()
        {
            if (Net != null) Net.SetPartyMode(_mode == Crew, _mode == Special && GameEvent.Open && GameEvent.Unlocked, _mode == Four);
        }

        void SetMode(int mode)
        {
            if (_jumping) return;
            if (InParty && mode != Crew && _partySize > 2) { Toast(mode == Four ? "The Arena is for two players" : "With 3 or more it's always 2v2"); return; }
            Keep(mode);
            CloseModes();
            Refresh();
        }

        void PickEvent()
        {
            if (_jumping) return;
            if (!GameEvent.Open)
            {
                Haptics.Play(HapticKind.Light);
                Toast(GameEvent.Name + " is back in " + GameEvent.Clock);
                return;
            }
            if (!GameEvent.Unlocked) { Refuse(EventCard, LockedEvent); return; }
            if (InParty && _partySize > 2) { Toast(GameEvent.Name + " is for two players"); return; }
            Keep(Special);
            StartCoroutine(Jump());
        }

        /// <summary>The card bursts, the screen flies through a gate, and behind it is the home screen in space.</summary>
        IEnumerator Jump()
        {
            _jumping = true;
            if (_unfold != null) { StopCoroutine(_unfold); Settle(); }
            Show(EventCard + "/On", true);
            Tint(EventCard + "/Edge", Chosen);
            Show("Modes/Panel/M0/On", false);
            Show("Modes/Panel/M1/On", false);
            var check = T(EventCard + "/On/Check");
            Haptics.Play(HapticKind.Success);
            var burst = T("Modes/Panel/Burst");
            if (burst != null) burst.GetComponent<UiBurst>().Fire(Violet, Cyan);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.24f)
            {
                if (check != null) check.localScale = Vector3.one * Overshoot(t);
                yield return null;
            }
            if (check != null) check.localScale = Vector3.one;

            var light = T("Warp") != null ? T("Warp").GetComponent<UiWarp>() : null;
            Show("Warp", light != null);
            const float into = 0.34f, after = 0.42f;
            for (float t = 0f; t < 1f && light != null; t += Time.unscaledDeltaTime / into)
            {
                light.Open = t * t;
                light.Alpha = 1f;
                yield return null;
            }
            Haptics.Play(HapticKind.Heavy);
            CloseModes();
            Refresh();
            if (light != null) light.Open = 1f;
            var bar = T("Home/Mode");
            yield return null;
            for (float t = 0f; t < 1f && light != null; t += Time.unscaledDeltaTime / after)
            {
                light.Alpha = 1f - t * t;
                yield return null;
            }
            Show("Warp", false);
            if (bar != null) bar.localScale = Vector3.one * 1.09f; // UiPress lets it sink back
            _jumping = false;
        }

        static float Overshoot(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return Mathf.Max(0.01f, 1f + 2.9f * t * t * t + 1.9f * t * t);
        }

        // ------------------------------------------------------------------ the window

        static readonly string[] Rows = { "Event", "M2", "M0", "M1", "Arena" };
        readonly System.Collections.Generic.Dictionary<string, Vector2> _rowRest = new System.Collections.Generic.Dictionary<string, Vector2>();

        void OpenModes()
        {
            if (_jumping) return;
            Show("Modes", true);
            if (GameEvent.Unlocked) GameEvent.Seen();
            PaintParty();
            if (_unfold != null) StopCoroutine(_unfold);
            _unfold = StartCoroutine(Unfold());
        }

        void CloseModes()
        {
            if (_unfold != null) StopCoroutine(_unfold);
            Settle();
            Show("Modes", false);
        }

        /// <summary>Everything where the builder put it.</summary>
        void Settle()
        {
            _unfold = null;
            var panel = T("Modes/Panel");
            if (panel == null) return;
            panel.localScale = Vector3.one;
            foreach (string row in Rows) Slide(row, 1f);
        }

        void Slide(string row, float t)
        {
            var r = T("Modes/Panel/" + row) as RectTransform;
            if (r == null) return;
            if (!_rowRest.ContainsKey(row)) _rowRest[row] = r.anchoredPosition;
            float back = 1f - Mathf.Clamp01(t);
            r.anchoredPosition = _rowRest[row] + new Vector2(0f, -90f * back * back * back);
            if (r.TryGetComponent<CanvasGroup>(out var group)) group.alpha = Mathf.Clamp01(t * 1.6f);
        }

        /// <summary>The window pops up, then its rows come in one after the other, the event first.</summary>
        IEnumerator Unfold()
        {
            var panel = T("Modes/Panel");
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                panel.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, Overshoot(t / 0.26f));
                for (int i = 0; i < Rows.Length; i++) Slide(Rows[i], (t - 0.04f - i * 0.05f) / 0.24f);
                yield return null;
            }
            Settle();
        }

        // ------------------------------------------------------------------ painting

        void PaintClock(string plate)
        {
            bool late = GameEvent.Ending;
            Paint(plate, late ? lateTop : clockTop, late ? lateLow : clockLow);
        }

        /// <summary>The event's card and the bar on the home screen; the arena follows what is chosen.</summary>
        void PaintEvent(bool chosen, bool together)
        {
            bool open = GameEvent.Open, locked = open && !GameEvent.Unlocked;
            var stages = Stages;
            if (stages != null) stages.SetEvent(chosen);
            if (stage != null) stage.EventSky = chosen;

            // ---- the bar on the home screen
            Show(Bar1 + "Space", chosen);
            Show(Bar1 + "Icon", !chosen);
            Show(Bar1 + "Gate", chosen);
            Show(Bar1 + "Clock", chosen && open);
            Txt(Bar1 + "Clock/Label", "ENDS IN " + GameEvent.Clock);
            PaintClock(Bar1 + "Clock");
            PaintPrizes();
            if (!IsOn("Modes")) return;

            // ---- the card
            Txt(EventCard + "/Clock/Label", (open ? "ENDS IN " : "BACK IN ") + GameEvent.Clock);
            PaintClock(EventCard + "/Clock");
            Show(EventCard + "/On", chosen);
            Tint(EventCard + "/Edge", chosen ? Chosen : Resting);
            Show(EventCard + "/Glow", open);
            Show(EventCard + "/Closed", !open || locked);
            Txt(EventCard + "/Closed/Why", locked ? "AFTER " + GameEvent.FromDuels + " DUELS" : "");
            Txt(EventCard + "/Note", together ? "1v1 against your friend" : "1v1  \u00b7  first to 2 K.O.s");
            Show(EventCard + "/Trophy", !together && open);
            Show(EventCard + "/Reward", !together && open);
            Show(EventCard + "/Star", !together && open);
            Show(EventCard + "/Stars", !together && open);
            Txt(EventCard + "/Reward", "+" + PlayerRank.WinTrophies(false));
            var loop = T(EventCard + "/Loop");
            if (loop != null && loop.TryGetComponent<UiWarpLoop>(out var show))
            {
                show.enabled = open && !locked;
                show.Dress(Skins.Dress(Skins.Mine), Champions.Get(Selected == 0 ? 1 : 0));
            }
            // the event has its own arena: nothing to pick
            var faded = chosen || Playing == Four ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            Tint("Modes/Panel/Arena/Previous", faded);
            Tint("Modes/Panel/Arena/Next", faded);
            Txt("Modes/Panel/Arena/Name", Playing == Four ? "RANDOM" : ArenaName);
        }
    }
}
