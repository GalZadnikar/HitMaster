using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Start screen: pick a champion, play the bot, host a game, or join a friend's game on the same
    /// Wi-Fi / hotspot or online with a code (friends on other networks).
    /// Also the in-game MENU button, the result screen's buttons and the phone's back button.
    /// </summary>
    public class LobbyMenu : MonoBehaviour
    {
        public MatchManager match;
        public NetSession net;

        [Header("Panels")]
        public GameObject root;
        public GameObject menuPanel;
        public GameObject hostPanel;
        public GameObject joinPanel;
        [Tooltip("Champion selection screen.")]
        public GameObject championPanel;

        [Header("Menu")]
        public Button settingsButton, fingerToggle, settingsDone;
        public GameObject settingsPanel;
        public Text fingerState, fingerHint;

        public Button botButton;
        public Button modePrevious, modeNext;
        public Text modeCaption, menuHint;
        bool _teams;
        string _lanHint;
        public Button hostButton;
        public Button joinButton;
        public Button championButton;
        public Text championButtonLabel;

        [Header("Host (also the 2v2 waiting room of a joined phone)")]
        public Text hostInfo;
        public Button hostCancel;
        [Tooltip("2v2 host: starts the match with everyone who joined (bots fill the empty seats).")]
        public Button hostStart;
        public Text hostTitle;
        [Tooltip("Host: switches between the local Wi-Fi and online (join code). Made from the Cancel button when empty.")]
        public Button hostOnlineToggle;

        [Header("Join")]
        public Text joinStatus;
        public Button[] foundButtons;
        public Text[] foundLabels;
        public InputField addressInput;
        public Button joinAddressButton;
        public Button joinBack;

        [Header("Champion screen")]
        public ChampionSelect championSelect;
        [Tooltip("The dark background of the lobby; made see-through on the champion screen so the fighter shows.")]
        public Graphic dim;
        [Tooltip("Things hidden on the champion screen (logo...).")]
        public GameObject[] hideOnChampionScreen = new GameObject[0];

        [Header("Other")]
        public Text toast;
        [Tooltip("In-game button: opens the menu of the match (go on, give up).")]
        public Button leaveButton;
        public MatchSheet matchSheet;
        public VictoryScreen victory;
        [Tooltip("The main menu's invite sheet. While it is open it shows the room and its problems itself.")]
        public InviteSheet invite;
        bool InviteOpen => invite != null && invite.isActiveAndEnabled;

        readonly List<LanDiscovery.FoundGame> _shown = new List<LanDiscovery.FoundGame>();
        float _toastUntil, _refresh;
        Color _dimColor;
        bool _hostingTeams;
        string _hostTitleText;
        Text _hostStartLabel;
        Text _onlineToggleLabel;
        string _copiedCode;

        const string HostOnlineKey = "hm.hostOnline";
        /// <summary>HOST GAME goes online (join code) instead of the local Wi-Fi; remembers the last choice. Always online in a browser.</summary>
        public static bool HostOnlinePreferred
        {
            get => !WebPlatform.LanAvailable || PlayerPrefs.GetInt(HostOnlineKey, 0) == 1;
            set { PlayerPrefs.SetInt(HostOnlineKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        bool TeamsAvailable => match != null && match.court != null;

        void Start()
        {
            if (dim != null) _dimColor = dim.color;
            if (settingsButton)
            {
                settingsButton.onClick.AddListener(() => { RefreshControls(); ShowPanel(settingsPanel); });
                settingsDone.onClick.AddListener(BackToMenu);
                fingerToggle.onClick.AddListener(() =>
                {
                    PlayerPrefs.SetInt(TwinStickInput.FingerAimKey,FingerEnabled ? 0 : 1);
                    PlayerPrefs.Save();
                    RefreshControls();
                });
                AddVibrationRow();
            }
            botButton.onClick.AddListener(PlayBot);
            if (modeCaption)
            {
                _lanHint = menuHint.text;
                modePrevious.onClick.AddListener(ToggleMode);
                modeNext.onClick.AddListener(ToggleMode);
                RefreshMode();
            }
            hostButton.onClick.AddListener(HostGame);
            if (hostTitle != null) _hostTitleText = hostTitle.text;
            if (hostStart != null)
            {
                _hostStartLabel = hostStart.GetComponentInChildren<Text>(true);
                hostStart.onClick.AddListener(StartTeamMatch);
                hostStart.gameObject.SetActive(false);
            }
            joinButton.onClick.AddListener(OpenJoin);
            hostCancel.onClick.AddListener(() => ShowMenu(null));
            joinBack.onClick.AddListener(() => ShowMenu(null));
            joinAddressButton.onClick.AddListener(JoinTypedAddress);
            SetUpOnlineUi();
            if (leaveButton != null) leaveButton.onClick.AddListener(() => { if (matchSheet != null) matchSheet.Open(); else BackToMenu(); });
            if (championButton != null) championButton.onClick.AddListener(OpenChampions);
            if (championSelect != null && championSelect.confirm != null) championSelect.confirm.onClick.AddListener(ConfirmChampion);
            if (victory != null)
            {
                if (victory.playAgain != null) victory.playAgain.onClick.AddListener(PlayAgain);
                if (victory.menu != null) victory.menu.onClick.AddListener(BackToMenu);
            }
            for (int i = 0; i < foundButtons.Length; i++)
            {
                int index = i;
                foundButtons[i].onClick.AddListener(() => JoinFound(index));
            }
            if (net != null)
            {
                net.MatchBegan += OnMatchBegan;
                net.ArenaBegan += OnArenaBegan;
                net.Failed += OnFailed;
                net.Ended += OnEnded;
                net.LobbyChanged += OnLobbyChanged;
                net.PartyReturned += ShowPartyMenu;
            }
            if (addressInput != null) addressInput.text = NetSession.LastHost;
            ShowMenu(null);
            // a new player learns the game first; the menu waits behind it
            if (Tutorial.Running || (PlayerProfile.NeedsTutorial && !NetTestDriver.Asked && Tutorial.Open())) root.SetActive(false);
        }

        void OnDestroy()
        {
            if (net == null) return;
            net.MatchBegan -= OnMatchBegan;
            net.ArenaBegan -= OnArenaBegan;
            net.Failed -= OnFailed;
            net.Ended -= OnEnded;
            net.LobbyChanged -= OnLobbyChanged;
            net.PartyReturned -= ShowPartyMenu;
        }

        /// <summary>Adds the Wi-Fi / online switch to the host screen and lets the join box take online codes.</summary>
        void SetUpOnlineUi()
        {
            if (hostOnlineToggle == null && hostCancel != null && WebPlatform.LanAvailable) // no Wi-Fi switch in a browser
            {
                // the switch sits next to CANCEL, both half as wide
                var cancelRect = (RectTransform)hostCancel.transform;
                var clone = Instantiate(hostCancel.gameObject, cancelRect.parent);
                clone.name = "OnlineToggle";
                hostOnlineToggle = clone.GetComponent<Button>();
                hostOnlineToggle.onClick = new Button.ButtonClickedEvent();
                var r = (RectTransform)clone.transform;
                float half = Mathf.Min(cancelRect.sizeDelta.x, 470f);
                cancelRect.sizeDelta = new Vector2(half, cancelRect.sizeDelta.y);
                r.sizeDelta = cancelRect.sizeDelta;
                Vector2 pos = cancelRect.anchoredPosition;
                cancelRect.anchoredPosition = new Vector2(pos.x - half * 0.5f - 20f, pos.y);
                r.anchoredPosition = new Vector2(pos.x + half * 0.5f + 20f, pos.y);
            }
            if (hostOnlineToggle != null)
            {
                _onlineToggleLabel = hostOnlineToggle.GetComponentInChildren<Text>(true);
                hostOnlineToggle.onClick.AddListener(ToggleHostOnline);
            }

            if (addressInput != null)
            {
                // letters too, for codes like K7QX2P
                addressInput.contentType = InputField.ContentType.Standard;
                addressInput.keyboardType = TouchScreenKeyboardType.ASCIICapable;
                addressInput.characterValidation = InputField.CharacterValidation.None;
                addressInput.onValidateInput = (text, index, c) => char.IsLetterOrDigit(c) || c == '.' ? char.ToUpperInvariant(c) : '\0';
                if (addressInput.placeholder is Text placeholder) placeholder.text = WebPlatform.LanAvailable ? "address or code" : "online code";
            }
            var orType = joinPanel != null ? joinPanel.transform.Find("OrType") : null;
            if (orType != null && orType.TryGetComponent<Text>(out var orText))
                orText.text = WebPlatform.LanAvailable ? "or type the host's address (same Wi-Fi) or online code:" : "Type the online code your friend sent you:";
            if (menuHint != null && _lanHint != null && menuHint.text == _lanHint)
            {
                _lanHint = WebPlatform.LanAvailable
                    ? "To play a friend, one player hosts and the other joins:\nsame Wi-Fi / hotspot, or ONLINE with a code."
                    : "To play a friend, one player hosts and sends the online code,\nthe other taps JOIN GAME and types it.";
                menuHint.text = _lanHint;
            }
        }

        void ToggleHostOnline()
        {
            if (net == null || net.Connected) return; // don't drop friends who are already in
            HostOnlinePreferred = !HostOnlinePreferred;
            HostGame();
        }

        // ------------------------------------------------------------------ actions

        /// <summary>Back to the start screen, leaving any match or session. Optional message for the player.</summary>
        public void ShowMenu(string message)
        {
            if (net != null) net.Leave();
            _hostingTeams = false;
            if (match != null && match.InMatch) match.StopMatch();
            if (victory != null) victory.Hide();
            root.SetActive(true);
            ShowPanel(menuPanel);
            if (Arena.Instance != null && Arena.Instance.TryGetComponent<StageSelector>(out var stages))
                stages.ShowPreview();
            if (leaveButton != null) leaveButton.gameObject.SetActive(false);
            Toast(message);
        }

        /// <summary>Back to the main screen. A party stays together, unless the player walks out of a running match.</summary>
        public void BackToMenu()
        {
            if (net != null && net.InLobby) ShowPartyMenu();
            else if (net != null && net.FromParty && !match.MatchLive && !match.Starting) net.ReturnToParty();
            else ShowMenu(null);
        }

        /// <summary>The main screen, without leaving the room or party.</summary>
        void ShowPartyMenu()
        {
            if (victory != null) victory.Hide();
            root.SetActive(true);
            ShowPanel(menuPanel);
            if (Arena.Instance != null && Arena.Instance.TryGetComponent<StageSelector>(out var stages)) stages.ShowPreview();
            if (leaveButton != null) leaveButton.gameObject.SetActive(false);
            Toast(null);
        }

        bool FingerEnabled => PlayerPrefs.GetInt(TwinStickInput.FingerAimKey,0) == 1;

        void RefreshControls()
        {
            if (TwinStickInput.ComputerBrowser)
            {
                // a computer browser plays with keyboard + mouse: no finger-aim option, just the controls
                var row = fingerToggle.transform.parent;
                if (row != null && row != settingsPanel.transform) row.gameObject.SetActive(false);
                else fingerToggle.gameObject.SetActive(false);
                fingerHint.text = "WASD or arrows move. Click for a quick shot, hold the mouse to aim and release to throw. Right click cancels.";
                return;
            }
            bool direct = FingerEnabled;
            fingerState.text = direct ? "ON" : "OFF";
            fingerToggle.image.color = direct ? new Color(.22f,.92f,.65f) : new Color(.52f,.65f,.82f);
            fingerHint.text = direct
                ? "Move with the left joystick. Hold anywhere else to aim, then lift to fire. Tap for auto-aim."
                : "Move on the left half of the screen. Drag on the right to aim, or tap for auto-aim.";
        }

        // ---- vibration on/off: a copy of the finger-aim row, added under it (phones only)
        Button _vibrationToggle;

        void AddVibrationRow()
        {
            if (_vibrationToggle != null || TwinStickInput.ComputerBrowser) return;
            var row = fingerToggle.transform.parent as RectTransform;
            var panel = settingsPanel.transform as RectTransform;
            if (row == null || panel == null || row == panel) return;
            const float step = 170f;
            float rowY = row.anchoredPosition.y;
            panel.sizeDelta += new Vector2(0f, step);
            foreach (RectTransform child in panel)
                child.anchoredPosition += new Vector2(0f, child.anchoredPosition.y >= rowY ? step * 0.5f : -step * 0.5f);
            var copy = Instantiate(row, panel);
            copy.name = "Vibration";
            copy.SetSiblingIndex(row.GetSiblingIndex() + 1);
            copy.anchoredPosition = row.anchoredPosition - new Vector2(0f, step);
            foreach (var t in copy.GetComponentsInChildren<Text>(true))
                if (t.transform.parent == copy) t.text = "VIBRATION";
            _vibrationToggle = copy.GetComponentInChildren<Button>(true);
            if (_vibrationToggle == null) return;
            _vibrationToggle.onClick.RemoveAllListeners();
            _vibrationToggle.onClick.AddListener(() =>
            {
                Haptics.Enabled = !Haptics.Enabled;
                RefreshVibration();
                Haptics.Play(HapticKind.Medium);
            });
            RefreshVibration();
        }

        void RefreshVibration()
        {
            if (_vibrationToggle == null) return;
            bool on = Haptics.Enabled;
            var label = _vibrationToggle.GetComponentInChildren<Text>(true);
            if (label != null) label.text = on ? "ON" : "OFF";
            _vibrationToggle.image.color = on ? new Color(.22f,.92f,.65f) : new Color(.52f,.65f,.82f);
        }

        void ToggleMode()
        {
            _teams = !_teams;
            RefreshMode();
        }

        void RefreshMode()
        {
            modeCaption.text = _teams ? "2v2" : "1v1";
            botButton.GetComponentInChildren<Text>(true).text = _teams ? "PLAY VS BOTS" : "PLAY VS BOT";
            hostButton.interactable = joinButton.interactable = !_teams || TeamsAvailable;
            menuHint.text = _teams
                ? (WebPlatform.LanAvailable ? "2v2: play the bots, or HOST for up to 4 phones (same Wi-Fi or online)." : "2v2: play the bots, or HOST online for up to 4 players.") +
                  "\nBots fill the empty seats. First team to 3 K.O.s wins."
                : _lanHint;
        }

        public void PlayBot() => StartBots(_teams ? MatchMode.TeamBots : MatchMode.Bot);

        /// <summary>A match against bots, with a certain hero as the opponent (debug panel).</summary>
        public void PlayAgainst(int hero, bool teams) => StartBots(teams && TeamsAvailable ? MatchMode.TeamBots : MatchMode.Bot, hero);

        void StartBots(MatchMode mode, int opponent = -1)
        {
            ShowPanel(null);
            root.SetActive(false);
            match.StartMatch(mode, opponent);
            if (leaveButton != null) leaveButton.gameObject.SetActive(true);
        }

        /// <summary>The Arena mode: four teams of two. It runs by itself (BrawlMatch) and comes back with BackToMenu. 'told' = the heroes, when a friend's phone picked them.</summary>
        public bool PlayBrawl(List<NetSession.ArenaHero> told = null)
        {
            if (!BrawlMatch.Open(this, told)) return false;
            ShowPanel(null);
            root.SetActive(false);
            if (leaveButton != null) leaveButton.gameObject.SetActive(false);
            return true;
        }

        /// <summary>Result screen: another match with the same opponent.</summary>
        public void PlayAgain()
        {
            if (match.Mode == MatchMode.Bot || match.Mode == MatchMode.TeamBots)
            {
                var mode = match.Mode;
                if (match.intro == null || !match.intro.isActiveAndEnabled) match.StartMatch(mode);
                else match.intro.Close(() => match.StartMatch(mode));
            }
            else if (net != null) net.RequestRematch();
        }

        void ConfirmChampion()
        {
            Champions.Selected = championSelect.Current;
            BackToMenu();
        }

        public void OpenChampions()
        {
            if (championPanel == null) return;
            ShowPanel(championPanel);
            Toast(null);
        }

        public void HostGame()
        {
            _hostingTeams = _teams && TeamsAvailable;
            _copiedCode = null;
            ShowPanel(hostPanel);
            Toast(null);
            if (HostOnlinePreferred) net.HostOnline(_hostingTeams);
            else net.Host(_hostingTeams);
            RefreshHostPanel();
        }

        /// <summary>2v2 host: START pressed.</summary>
        public void StartTeamMatch()
        {
            if (net != null && net.CanStart) net.HostStartTeams();
        }

        /// <summary>Choose 1v1 or 2v2 from code (tests).</summary>
        public void SetTeams(bool teams)
        {
            _teams = teams && TeamsAvailable;
            if (modeCaption) RefreshMode();
        }

        public void OpenJoin()
        {
            ShowPanel(joinPanel);
            Toast(null);
            joinStatus.text = WebPlatform.LanAvailable ? "Looking for games on this Wi-Fi..." : "Join a friend's online game:";
            net.StartBrowsing();
            RefreshFound();
        }

        public void JoinFound(int index)
        {
            if (index < _shown.Count) JoinAddress(_shown[index].address);
        }

        public void JoinTypedAddress() => JoinAddress(addressInput != null ? addressInput.text : "");

        public void JoinAddress(string address)
        {
            if (!joinPanel.activeSelf) ShowPanel(joinPanel);
            string code = RelayConnect.CleanCode(address);
            joinStatus.text = address.Contains(".") || !RelayConnect.LooksLikeCode(code)
                ? "Connecting to " + address + "..."
                : "Joining online game " + code + "...";
            if (!net.Join(address)) net.StartBrowsing();
        }

        // ------------------------------------------------------------------ session events

        void OnMatchBegan()
        {
            ShowPanel(null);
            root.SetActive(false);
            Toast(null);
            if (leaveButton != null) leaveButton.gameObject.SetActive(true);
        }

        /// <summary>The Arena mode with a friend begins on both phones, for the first time or once more. 'heroes' = the host picked them, null = this is the host.</summary>
        void OnArenaBegan(List<NetSession.ArenaHero> heroes)
        {
            if (BrawlMatch.Now != null) BrawlMatch.Now.Close();     // the result of the last one was still on the screen
            else if (match.InMatch) match.StopMatch();
            Toast(null);
            if (!PlayBrawl(heroes)) { ShowMenu("The Arena can't start right now."); return; }
            if (match.intro != null) match.intro.Hide();            // it has a loading screen of its own
        }

        void OnFailed(string reason)
        {
            if (InviteOpen)
            {
                net.Leave();
                return;
            }
            if (root.activeSelf && joinPanel.activeSelf)
            {
                joinStatus.text = reason;
                net.StartBrowsing();
            }
            else
            {
                ShowMenu(reason);
            }
        }

        void OnEnded(string reason)
        {
            if (InviteOpen) net.Leave();
            else ShowMenu(reason);
        }

        void OnLobbyChanged()
        {
            // a joined phone got into a party: it waits on the main screen, next to its friends
            if (net != null && !net.IsHost && net.InLobby && root.activeSelf && joinPanel.activeSelf) ShowPartyMenu();
            if (hostPanel.activeSelf) RefreshHostPanel();
        }

        // ------------------------------------------------------------------ screen upkeep

        void Update()
        {
            if (toast != null && toast.gameObject.activeSelf && Time.unscaledTime > _toastUntil)
                toast.gameObject.SetActive(false);

            // phone back button / Esc
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && BrawlMatch.Now == null)  // the Arena mode asks for itself (BrawlUi)
            {
                bool fight = match != null && match.InMatch && (match.MatchLive || match.Starting);
                if (fight && matchSheet != null && !Tutorial.Running) matchSheet.Toggle(); // nobody loses a match by a slip on the back button
                else if (!Tutorial.Running && (!root.activeSelf || !menuPanel.activeSelf)) BackToMenu();
            }

            if (!root.activeSelf) return;
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.3f;
            if (joinPanel.activeSelf) RefreshFound();
            if (hostPanel.activeSelf) RefreshHostPanel();
        }

        void RefreshHostPanel()
        {
            bool joined = net != null && !net.IsHost && net.InLobby;
            bool teams = joined || _hostingTeams;
            hostInfo.text = joined ? LobbyText() : teams ? TeamHostText() : HostText();
            if (hostOnlineToggle != null)
            {
                bool online = HostOnlinePreferred;
                hostOnlineToggle.gameObject.SetActive(!joined && WebPlatform.LanAvailable);
                hostOnlineToggle.interactable = net != null && !net.Connected && !net.GoingOnline;
                if (_onlineToggleLabel != null) _onlineToggleLabel.text = online ? "USE WI-FI" : "GO ONLINE";
            }
            // put the code on the clipboard once, so it can be pasted into a message
            if (net != null && net.IsHost && net.IsOnline && !string.IsNullOrEmpty(net.JoinCode) && _copiedCode != net.JoinCode)
            {
                _copiedCode = net.JoinCode;
                WebPlatform.CopyText(net.JoinCode); // in a browser that wants a tap first, the next tap copies it
            }
            if (hostTitle != null) hostTitle.text = teams ? "2v2 LOBBY" : _hostTitleText;
            if (hostStart != null)
            {
                bool show = teams && !joined;
                hostStart.gameObject.SetActive(show);
                hostStart.interactable = show && net != null && net.CanStart;
                if (_hostStartLabel != null) _hostStartLabel.text = hostStart.interactable ? "START" : "WAITING...";
            }
        }

        void RefreshFound()
        {
            _shown.Clear();
            if (net != null && net.discovery != null) _shown.AddRange(net.discovery.Found);
            for (int i = 0; i < foundButtons.Length; i++)
            {
                bool on = i < _shown.Count;
                foundButtons[i].gameObject.SetActive(on);
                if (on && foundLabels != null && i < foundLabels.Length)
                    foundLabels[i].text = "JOIN  " + _shown[i].name.ToUpperInvariant() + "\n<size=30>" + _shown[i].address + "</size>";
            }
        }

        string HostText()
        {
            if (net != null && net.IsOnline)
            {
                if (net.GoingOnline || string.IsNullOrEmpty(net.JoinCode))
                    return "Going online...\n\n<size=34>Getting a code for your game.</size>";
                string copied = WebPlatform.WasCopied(net.JoinCode) ? "(copied - paste it in a message)" : "(tap anywhere to copy it)";
                return "Waiting for your friend...\n\nOnline code:\n<size=110><b>" + net.JoinCode + "</b></size>\n<size=30>" + copied + "</size>\n\n" +
                       "<size=34>Your friend taps JOIN GAME and types the code.\nWorks on any Wi-Fi or mobile data.</size>";
            }
            var addresses = LanDiscovery.LocalAddresses();
            string where = addresses.Count == 0 ? "(no network found - turn on Wi-Fi or hotspot)"
                : addresses.Count == 1 ? addresses[0] : addresses[0] + "\n<size=34>or " + addresses[1] + "</size>";
            return "Waiting for your friend...\n\nYour address:\n<size=64><b>" + where + "</b></size>\n\n" +
                   "<size=34>Your friend taps JOIN GAME on the same Wi-Fi\nor on your hotspot. If your game doesn't show up,\nthey type the address above.\nNot on the same Wi-Fi? Tap GO ONLINE.</size>";
        }

        string PlayerList()
        {
            var names = net.LobbyNames;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < names.Count; i++)
            {
                string n = names[i].ToUpperInvariant();
                if (i == 0) n += "  <size=30>(HOST)</size>";
                else if (!net.IsHost && names[i] == NetSession.LocalName) n += "  <size=30>(YOU)</size>";
                sb.Append("\n" + n);
            }
            return sb.ToString();
        }

        string TeamHostText()
        {
            bool online = net != null && net.IsOnline;
            string where, how;
            if (online)
            {
                where = "Online code: <b>" + (net.GoingOnline || string.IsNullOrEmpty(net.JoinCode) ? "..." : net.JoinCode) + "</b>";
                how = "Friends tap JOIN GAME and type the code (any network).";
            }
            else
            {
                var addresses = LanDiscovery.LocalAddresses();
                where = "Your address: <b>" + (addresses.Count == 0 ? "(no network - turn on Wi-Fi or hotspot)" : addresses[0]) + "</b>";
                how = "Friends tap JOIN GAME on the same Wi-Fi or hotspot.";
            }
            int count = net != null ? Mathf.Max(1, net.LobbyCount) : 1;
            return "<size=52><b>PLAYERS " + count + "/" + NetSession.MaxTeamPlayers + "</b></size><size=40>" + (net != null ? PlayerList() : "") + "</size>\n\n" +
                   where + "\n" +
                   "<size=34>" + how + "\n" +
                   (count < 2 ? "START works once a friend is in." : count == 2 ? "Tap START: you two against 2 bots." : count == 3 ? "Tap START: random teams, one of you gets a bot partner." : "Tap START: random teams, 2 against 2.") + "</size>";
        }

        string LobbyText()
        {
            int count = Mathf.Max(1, net.LobbyCount);
            return "<size=52><b>PLAYERS " + count + "/" + NetSession.MaxTeamPlayers + "</b></size><size=40>" + PlayerList() + "</size>\n\n" +
                   "Waiting for the host to start...\n<size=34>2 players team up against 2 bots.\n3 or 4 players: random teams, a bot fills the gap.</size>";
        }

        void ShowPanel(GameObject panel)
        {
            if (settingsPanel) settingsPanel.SetActive(panel == settingsPanel);
            menuPanel.SetActive(panel == menuPanel);
            hostPanel.SetActive(panel == hostPanel);
            joinPanel.SetActive(panel == joinPanel);
            bool champions = championPanel != null && panel == championPanel;
            if (championPanel != null) championPanel.SetActive(champions);
            if (dim != null) dim.color = champions ? new Color(_dimColor.r, _dimColor.g, _dimColor.b, 0f) : _dimColor;
            foreach (var go in hideOnChampionScreen)
                if (go != null) go.SetActive(!champions);

            if (championButtonLabel != null)
            {
                var def = Champions.Get(Champions.Selected);
                championButtonLabel.text = "CHAMPION:  " + (def != null ? def.displayName.ToUpperInvariant() : "-");
            }
        }

        void Toast(string message)
        {
            if (toast == null) return;
            bool on = !string.IsNullOrEmpty(message);
            toast.gameObject.SetActive(on);
            if (!on) return;
            toast.text = message;
            _toastUntil = Time.unscaledTime + 6f;
        }
    }
}
