using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// "Play with friends" on the main menu. Opening it makes an online room and shows its code to copy or share.
    /// The room stays open after the sheet is closed; friends who join appear next to the player's hero on the main
    /// screen, and the host starts from there with PLAY. A friend's code can be typed in below, and on the same Wi-Fi
    /// games are found without a code. Built by HitMaster > Build Main Menu; its parts are found by name.
    /// </summary>
    public class InviteSheet : MonoBehaviour
    {
        public LobbyMenu lobby;

        const int Letters = 6, Found = 2;
        /// <summary>Unity Relay closes a room whose host is alone and silent for 60 seconds (another app is open).</summary>
        const float AwayLimit = 50f;

        bool _wifi, _joining, _joinFailed;
        string _error, _note, _copied;
        float _paint;
        System.DateTime _pausedAt;
        TMP_InputField _input;

        NetSession Net => lobby != null ? lobby.net : null;
        bool Hosting => Net != null && Net.IsHost && (Net.GoingOnline || Net.InLobby);
        bool Joined => Net != null && !Net.IsHost && Net.InLobby;
        bool CodeReady => Hosting && Net.IsOnline && !Net.GoingOnline && !string.IsNullOrEmpty(Net.JoinCode);

        Transform T(string path) => transform.Find("Panel/" + path);
        void Txt(string path, string value) { var t = T(path); if (t && t.TryGetComponent<TMP_Text>(out var text) && text.text != value) text.text = value; }
        void Show(string path, bool show) { var t = T(path); if (t && t.gameObject.activeSelf != show) t.gameObject.SetActive(show); }
        void Click(string path, UnityEngine.Events.UnityAction action) { var t = T(path); if (t && t.TryGetComponent<Button>(out var b)) b.onClick.AddListener(action); }

        void Awake()
        {
            Click("F0", () => SetWifi(false));
            Click("F1", () => SetWifi(true));
            Click("Room/Copy", Copy);
            Click("Room/Share", Share);
            Click("Room/Again", CreateRoom);
            Click("Join/Leave", LeaveParty);
            Click("Join/Go", Join);
            for (int i = 0; i < Found; i++) { int index = i; Click("Join/G" + i, () => JoinFound(index)); }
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

        public void Open()
        {
            gameObject.SetActive(true);
            if (Net != null && (Net.InLobby || Net.GoingOnline)) _wifi = !Net.IsOnline;
            else if (_wifi) Net?.StartBrowsing();
            else CreateRoom();
            Paint();
        }

        /// <summary>Closes the sheet. An open room stays open, so friends can still use its code.</summary>
        public void Close()
        {
            if (Net != null && !Net.InLobby && !Net.GoingOnline && !Net.InMatch) Net.Leave();
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            _error = _note = _copied = null;
            _joining = _joinFailed = false;
            if (Net == null) return;
            Net.Failed += OnProblem;
            Net.Ended += OnProblem;
            Net.LobbyChanged += OnLobby;
        }

        void OnDisable()
        {
            if (Net == null) return;
            Net.Failed -= OnProblem;
            Net.Ended -= OnProblem;
            Net.LobbyChanged -= OnLobby;
        }

        /// <summary>Somebody came in, here or at the friend's: show everyone together on the main screen.</summary>
        void OnLobby()
        {
            if (Net.InParty) gameObject.SetActive(false);
            else Paint();
        }

        void CreateRoom()
        {
            if (Net == null) return;
            _error = _note = _copied = null;
            _joining = _joinFailed = false;
            if (_wifi) Net.Host(true);
            else Net.HostOnline(true);
            Paint();
        }

        void SetWifi(bool wifi)
        {
            if (_wifi == wifi || Net == null || Net.InParty) return;
            _wifi = wifi;
            _error = null;
            _joinFailed = false;
            Net.Leave();
            if (wifi) Net.StartBrowsing();
            else CreateRoom();
            Paint();
        }

        void LeaveParty()
        {
            Net?.Leave();
            gameObject.SetActive(false);
            lobby.BackToMenu();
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
            StartJoining(code);
        }

        void JoinFound(int index)
        {
            var list = Net != null && Net.discovery != null ? Net.discovery.Found : null;
            if (list != null && index < list.Count) StartJoining(list[index].address);
        }

        void StartJoining(string address)
        {
            _error = _note = null;
            _joining = true;
            _joinFailed = false;
            Net.Join(address);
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
            if (_wifi && Net != null) Net.StartBrowsing();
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
            bool party = Net.InParty, joined = Joined, ready = CodeReady;
            bool closed = !Hosting && !_joining && !joined, failed = closed && _error != null && !_joinFailed;
            Show("F1", WebPlatform.LanAvailable);
            Show("F0/On", !_wifi);
            Show("F1/On", _wifi);

            // ---- who is in
            var members = Net.Party;
            for (int i = 0; i < NetSession.MaxTeamPlayers; i++)
            {
                bool on = i < members.Count || i == 0;
                int hero = i < members.Count ? members[i].champion : Champions.Selected;
                Show("Party/P" + i + "/Face", on);
                Show("Party/P" + i + "/Plus", !on);
                var face = T("Party/P" + i + "/Face");
                if (on && face && face.TryGetComponent<Image>(out var image)) image.sprite = Champions.Get(hero)?.portrait;
                Txt("Party/P" + i + "/Name", i < members.Count ? (members[i].you ? "YOU" : Short(members[i].name)) : i == 0 ? "YOU" : "");
            }

            // ---- the room
            string code = ready ? Net.JoinCode : "";
            int dots = 1 + (int)(Time.unscaledTime * 3f) % 3;
            for (int i = 0; i < Letters; i++)
            {
                Show("Room/L" + i, !_wifi);
                Txt("Room/L" + i + "/Letter", i < code.Length ? code[i].ToString() : closed || joined ? "-" : i < dots * 2 ? "." : "");
            }
            var addresses = _wifi && Hosting ? LanDiscovery.LocalAddresses() : null;
            Show("Room/Address", _wifi);
            Txt("Room/Address", addresses == null ? "ROOM CLOSED" : addresses.Count > 0 ? addresses[0] : "NO WI-FI FOUND");
            Txt("Room/Title", joined ? "YOU'RE IN" : _wifi ? "YOUR ROOM ON THIS WI-FI" : "SEND THIS CODE TO FRIENDS");
            Txt("Room/Status", failed ? "<color=#FF9C8A>" + _error + "</color>"
                : closed ? (_wifi ? "Open a room and it shows up on your friends' phones" : "Make a new room to invite someone")
                : _joining && !joined ? "Joining your friend's game..."
                : joined ? "Waiting for the host to start..."
                : _wifi ? "Friends on this Wi-Fi see your room in this same window"
                : !ready ? "Making a room..."
                : _note != null ? "<color=#FFD63A>" + _note + "</color>"
                : "You can close this window, the room stays open");
            Show("Room/Share", ShareSheet.Available && ready);
            Show("Room/Copy", ready);
            Show("Room/Again", closed);
            Txt("Room/Again/Label", failed ? "TRY AGAIN" : _wifi ? "OPEN ROOM" : "NEW ROOM");
            var copy = T("Room/Copy") as RectTransform;
            if (copy) copy.anchoredPosition = new Vector2(ShareSheet.Available ? -222f : 0f, copy.anchoredPosition.y);
            Txt("Room/Copy/Label", _copied != null && _copied == code ? "COPIED!" : "COPY CODE");

            // ---- a friend's room
            var found = _wifi && Net.discovery != null ? Net.discovery.Found : null;
            int games = found != null ? found.Count : 0;
            bool together = party || joined;
            Show("Join/Leave", together);
            Show("Join/Field", !_wifi && !together);
            Show("Join/Go", !_wifi && !together);
            Show("Keep", !_wifi);
            for (int i = 0; i < Found; i++)
            {
                Show("Join/G" + i, _wifi && !together && i < games);
                if (_wifi && i < games) Txt("Join/G" + i + "/Label", "JOIN  " + Short(found[i].name));
            }
            Txt("Join/Title", together ? "YOU ARE TOGETHER" : _wifi ? "ROOMS NEARBY" : "GOT A CODE?");
            Txt("Join/Error", together ? "<color=#C9DCFF>" + (joined ? "The host starts the match" : "Close this window and press PLAY") + "</color>" : _joinFailed && _error != null ? _error
                : _wifi && games == 0 ? "<color=#C9DCFF>" + (Hosting ? "Your own room is open" : "Looking for rooms on this Wi-Fi...") + "</color>" : "");
        }

        static string Short(string name)
        {
            name = (name ?? "").ToUpperInvariant();
            return name.Length > 11 ? name.Substring(0, 10).TrimEnd() + "." : name;
        }
    }
}
