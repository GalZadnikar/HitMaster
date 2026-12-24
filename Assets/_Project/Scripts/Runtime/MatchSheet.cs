using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The window behind the MENU button of a match: go on, switch the vibration, or give up. The fight never waits for it, against
    /// bots just as with friends: every match feels like a real one. Giving up ends the match as a loss: the result comes, but it pays
    /// nothing (otherwise starting and giving up would be the quickest way to rewards). In 2v2 with friends there is no giving up
    /// for the whole team, so there the player only leaves, and a bot takes over.
    /// Built by HitMaster > Build Match Controls (ProControls.cs).
    /// </summary>
    public class MatchSheet : UiView
    {
        public LobbyMenu lobby;
        public MatchManager match;
        public NetSession net;
        public Sprite switchOn, switchOff;

        const string Panel = "Panel/Safe/Page/Sheet/";
        float _opened, _look;

        public bool IsOpen { get { var p = T("Panel"); return p && p.gameObject.activeSelf; } }
        bool Friends => match.Mode == MatchMode.Host || match.Mode == MatchMode.Client;
        /// <summary>Two people against two: one of them can't end it for the others.</summary>
        bool OnlyLeaves => Friends && match.Teams;

        void Awake()
        {
            On("Panel/Dim", Close);
            On(Panel + "Close", Close);
            On(Panel + "Go", Close);
            On(Panel + "Give", GiveUp);
            On(Panel + "Haptic", () =>
            {
                Haptics.Enabled = !Haptics.Enabled;
                Haptics.Play(HapticKind.Medium);
                Paint();
            });
            Show("Panel", false);
        }

        void On(string path, System.Action act)
        {
            var t = T(path);
            if (t && t.TryGetComponent<Button>(out var b)) b.onClick.AddListener(() => act());
        }

        void OnDisable() => Hide();

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (IsOpen || !match.InMatch) return;
            Show("Panel", true);
            _opened = Time.unscaledTime;
            var dim = R("Panel/Dim");
            if (dim && !TwinStickInput.Blockers.Contains(dim)) TwinStickInput.Blockers.Add(dim);
            Haptics.Play(HapticKind.Light);
            Paint();
            Move();
        }

        public void Close()
        {
            if (!IsOpen) return;
            Hide();
            TwinStickInput.IgnoreNewTouches(0.25f); // the tap that closes it is not a throw
        }

        void Hide()
        {
            Show("Panel", false);
            var dim = R("Panel/Dim");
            if (dim) TwinStickInput.Blockers.Remove(dim);
        }

        void Update()
        {
            if (!IsOpen) return;
            // decided (or gone) while it was open
            if (!match.InMatch || (!match.MatchLive && !match.Starting)) { Hide(); return; }
            Move();
            if (Time.unscaledTime < _look) return;
            _look = Time.unscaledTime + 0.2f;
            Paint();
        }

        void Move()
        {
            float t = (Time.unscaledTime - _opened) / 0.24f;
            var sheet = R("Panel/Safe/Page/Sheet");
            if (sheet) sheet.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, Pop(t));
            var dim = T("Panel/Dim");
            if (dim && dim.TryGetComponent<Graphic>(out var g))
            {
                var c = g.color;
                c.a = 0.42f * Mathf.Clamp01(t * 1.5f);   // the fight goes on behind it, so it stays visible
                g.color = c;
            }
        }

        void Paint()
        {
            Txt(Panel + "Title", "MATCH MENU");
            Txt(Panel + "Score/Mine", match.PlayerScore.ToString());
            Txt(Panel + "Score/Theirs", match.EnemyScore.ToString());
            bool early = match.Starting;
            Txt(Panel + "Give/Label", OnlyLeaves ? "LEAVE MATCH" : early ? "LEAVE" : "SURRENDER");
            string cost;
            if (early) cost = "It has not begun: nothing is lost";
            else if (OnlyLeaves) cost = match.Mode == MatchMode.Host ? "You are the host: it ends for everyone" : "A bot fights on for you";
            else if (Friends) cost = "Your friend wins this one";
            else
            {
                int loss = match.Ranked ? -PlayerRank.Preview(false, PlayerRank.Trophies, match.Teams) : 0;
                cost = loss > 0 ? "Counts as a loss: <color=#FFD63A>-" + loss + " trophies</color>, no rewards" : "Counts as a loss, no rewards";
            }
            Txt(Panel + "Give/Cost", cost);
            Txt(Panel + "Haptic/State", Haptics.Enabled ? "ON" : "OFF");
            Pic(Panel + "Haptic/Switch", Haptics.Enabled ? switchOn : switchOff);
        }

        void GiveUp()
        {
            bool leave = match.Starting || OnlyLeaves;
            Hide();
            Haptics.Play(HapticKind.Medium);
            if (leave) lobby.BackToMenu();
            else if (match.Mode == MatchMode.Client) net.SendSurrender();
            else match.Surrender();
        }
    }
}
