using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// "Play with a friend" on the main menu. Opening it makes an online room and shows its code to copy or share;
    /// a 1v1 starts by itself when the friend joins, a 2v2 when the host presses START. A code from a friend can be
    /// typed in below. Built by HitMaster > Build Main Menu; its parts are found by name.
    /// </summary>
    public class InviteSheet : MonoBehaviour
    {
        public LobbyMenu lobby;
        public Color on = Color.white, off = new Color(0.55f, 0.62f, 0.8f, 1f);

        const int Letters = 6;
        /// <summary>Unity Relay closes a room whose host is alone and silent for 60 seconds (another app is open).</summary>
        const float AwayLimit = 50f;

        bool _teams, _joining, _joinFailed;
        string _error, _note, _copied;
        float _paint;
        System.DateTime _pausedAt;

        NetSession Net => lobby != null ? lobby.net : null;
        bool Hosting => Net != null && Net.IsHost && (Net.IsOnline || Net.GoingOnline);
        bool Joined => Net != null && !Net.IsHost && Net.InLobby;
        bool CodeReady => Hosting && !Net.GoingOnline && !string.IsNullOrEmpty(Net.JoinCode);

        Transform T(string path) => transform.Find("Panel/" + path);
        void Txt(string path, string value) { var t = T(path); if (t && t.TryGetComponent<TMP_Text>(out var text) && text.text != value) text.text = value; }
        void Show(string path, bool show) { var t = T(path); if (t && t.gameObject.activeSelf != show) t.gameObject.SetActive(show); }
        void Click(string path, UnityEngine.Events.UnityAction action) { var t = T(path); if (t && t.TryGetComponent<Button>(out var b)) b.onClick.AddListener(action); }

        TMP_InputField _input;

        void Awake()
        {
            Click("F0", () => SetTeams(false));
            Click("F1", () => SetTeams(true));
            Click("Room/Copy", Copy);
            Click("Room/Share", Share);
            Click("Room/Start", () => lobby.StartTeamMatch());
            Click("Room/Again", CreateRoom);
            Click("Join/Go", Join);
            Click("Nearby", () => { Close(); lobby.OpenJoin(); });
            Click("Close", Close);
            var dim = transform.Find("Dim");
            if (dim && dim.TryGetComponent<Button>(out var outside)) outside.onClick.AddListener(Close);
            var field = T("Join/Field");
            _input = field ? field.GetComponent<TMP_InputField>() : null;
            if (_input != null)
            {
                _input.onValidateInput = (text, index, c) => c < 128 && char.IsLetterOrDigit(c) ? char.ToUpperInvariant(c) : '\0';
                _input.onSubmit.AddListener(_ => Join());
            }
        }

        public void Open(bool teams)
        {
            _teams = teams;
            gameObject.SetActive(true);
            CreateRoom();
        }

        public void Close()
        {
            if (Net != null && !Net.InMatch) Net.Leave();
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            _error = _note = _copied = null;
            _joining = _joinFailed = false;
            if (Net == null) return;
            Net.Failed += OnProblem;
            Net.Ended += OnProblem;
            Net.LobbyChanged += Paint;
        }

        void OnDisable()
        {
            if (Net == null) return;
            Net.Failed -= OnProblem;
            Net.Ended -= OnProblem;
            Net.LobbyChanged -= Paint;
        }

        void CreateRoom()
        {
            if (Net == null) return;
            _error = _note = _copied = null;
            _joining = _joinFailed = false;
            lobby.SetTeams(_teams);
            Net.HostOnline(_teams);
            Paint();
        }

        void SetTeams(bool teams)
        {
            if (_teams == teams && Hosting) return;
            _teams = teams;
            CreateRoom();
        }

        void Join()
        {
            if (Net == null || _input == null) return;
            string code = RelayConnect.CleanCode(_input.text);
            if (!RelayConnect.LooksLikeCode(code))
            {
                _error = "Type the code your friend sent you";
                _joinFailed = true;
                Paint();
                return;
            }
            _error = _note = null;
            _joining = true;
            _joinFailed = false;
            Net.Join(code);
            Paint();
        }

        void OnProblem(string reason)
        {
            reason = reason ?? "";
            _joinFailed = _joining;
            _joining = false;
            // next to the code box there is room for the first line only
            if (_joinFailed && reason.IndexOf('\n') > 0) reason = reason.Substring(0, reason.IndexOf('\n'));
            reason = reason.Replace("\n", " ");
            int tag = reason.IndexOf('<');
            _error = tag > 0 ? reason.Substring(0, tag).Trim() : reason;
            Paint();
        }

        void Copy()
        {
            if (!CodeReady) return;
            WebPlatform.CopyText(Net.JoinCode);
            _copied = Net.JoinCode;
            Paint();
        }

        void Share()
        {
            if (!CodeReady) return;
            ShareSheet.Send("Invite a friend", "Play HitMaster with me! Open the game, tap INVITE and type this code: " + Net.JoinCode);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) { _pausedAt = System.DateTime.UtcNow; return; }
            if (!CodeReady || Net.Connected || (System.DateTime.UtcNow - _pausedAt).TotalSeconds < AwayLimit) return;
            CreateRoom();
            _note = "You were away for a while, so this is a NEW code";
        }

        void Update()
        {
            _paint -= Time.unscaledDeltaTime;
            if (_paint > 0f) return;
            _paint = 0.25f;
            Paint();
        }

        void Paint()
        {
            if (!isActiveAndEnabled || Net == null) return;
            bool ready = CodeReady, joined = Joined, closed = !Hosting && !_joining && !joined, failed = closed && _error != null && !_joinFailed;
            Tint("F0", !_teams);
            Tint("F1", _teams);
            Show("F0/On", !_teams);
            Show("F1/On", _teams);

            string code = ready ? Net.JoinCode : "";
            int dots = 1 + (int)(Time.unscaledTime * 3f) % 3;
            for (int i = 0; i < Letters; i++)
                Txt("Room/L" + i + "/Letter", i < code.Length ? code[i].ToString() : closed || joined ? "-" : i < dots * 2 ? "." : "");

            bool teamRoom = joined || (ready && _teams);
            int count = teamRoom ? Mathf.Max(1, Net.LobbyCount) : 1;
            Txt("Room/Title", joined ? "YOU'RE IN" : "SEND THIS CODE TO A FRIEND");
            Txt("Room/Status", failed ? "<color=#FF9C8A>" + _error + "</color>"
                : closed ? "Make a new room to invite someone"
                : _joining && !joined ? "Joining your friend's game..."
                : joined ? "PLAYERS " + count + " / " + NetSession.MaxTeamPlayers + "   Waiting for the host to start..."
                : !ready ? "Making a room..."
                : _note != null ? "<color=#FFD63A>" + _note + "</color>"
                : teamRoom ? "PLAYERS " + count + " / " + NetSession.MaxTeamPlayers + (count < 2 ? "   Waiting for friends..." : "   Bots fill the empty seats")
                : "Waiting for your friend... The duel starts when they join");
            bool share = ShareSheet.Available && ready;
            Show("Room/Share", share);
            Show("Room/Copy", ready);
            Show("Room/Again", closed);
            Txt("Room/Again/Label", failed ? "TRY AGAIN" : "NEW ROOM");
            Show("Room/Start", ready && _teams && Net.CanStart);
            Txt("Room/Copy/Label", _copied != null && _copied == code ? "COPIED!" : "COPY CODE");
            Txt("Join/Error", _joinFailed && _error != null ? _error : "");
            Show("Nearby", WebPlatform.LanAvailable);
        }

        void Tint(string path, bool selected)
        {
            var t = T(path);
            if (t && t.TryGetComponent<Graphic>(out var g)) g.color = selected ? on : off;
        }
    }
}
