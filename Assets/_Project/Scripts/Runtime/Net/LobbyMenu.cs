using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Start screen: pick a champion, play the bot, host a game, or join a friend's game on the same
    /// Wi-Fi / hotspot. Also the in-game MENU button, the result screen's buttons and the phone's back button.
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
        [Tooltip("In-game button that goes back to this menu.")]
        public Button leaveButton;
        public VictoryScreen victory;

        readonly List<LanDiscovery.FoundGame> _shown = new List<LanDiscovery.FoundGame>();
        float _toastUntil, _refresh;
        Color _dimColor;
        bool _hostingTeams;
        string _hostTitleText;
        Text _hostStartLabel;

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
            hostCancel.onClick.AddListener(BackToMenu);
            joinBack.onClick.AddListener(BackToMenu);
            joinAddressButton.onClick.AddListener(JoinTypedAddress);
            if (leaveButton != null) leaveButton.onClick.AddListener(BackToMenu);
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
                net.Failed += OnFailed;
                net.Ended += OnEnded;
                net.LobbyChanged += OnLobbyChanged;
            }
            if (addressInput != null) addressInput.text = NetSession.LastHost;
            ShowMenu(null);
        }

        void OnDestroy()
        {
            if (net == null) return;
            net.MatchBegan -= OnMatchBegan;
            net.Failed -= OnFailed;
            net.Ended -= OnEnded;
            net.LobbyChanged -= OnLobbyChanged;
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

        public void BackToMenu() => ShowMenu(null);

        bool FingerEnabled => PlayerPrefs.GetInt(TwinStickInput.FingerAimKey,0) == 1;

        void RefreshControls()
        {
            bool direct = FingerEnabled;
            fingerState.text = direct ? "ON" : "OFF";
            fingerToggle.image.color = direct ? new Color(.22f,.92f,.65f) : new Color(.52f,.65f,.82f);
            fingerHint.text = direct
                ? "Move with the left joystick. Hold anywhere else to aim, then lift to fire. Tap for auto-aim."
                : "Move on the left half of the screen. Drag on the right to aim, or tap for auto-aim.";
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
                ? "2v2: play the bots, or HOST for up to 4 phones on the same Wi-Fi.\nBots fill the empty seats. First team to 3 K.O.s wins."
                : _lanHint;
        }

        public void PlayBot() => StartBots(_teams ? MatchMode.TeamBots : MatchMode.Bot);

        void StartBots(MatchMode mode)
        {
            ShowPanel(null);
            root.SetActive(false);
            match.StartMatch(mode);
            if (leaveButton != null) leaveButton.gameObject.SetActive(true);
        }

        /// <summary>Result screen: another match with the same opponent.</summary>
        public void PlayAgain()
        {
            if (match.Mode == MatchMode.Bot || match.Mode == MatchMode.TeamBots) match.StartMatch(match.Mode);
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
            ShowPanel(hostPanel);
            Toast(null);
            RefreshHostPanel();
            net.Host(_hostingTeams);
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
            joinStatus.text = "Looking for games on this Wi-Fi...";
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
            joinStatus.text = "Connecting to " + address + "...";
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

        void OnFailed(string reason)
        {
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

        void OnEnded(string reason) => ShowMenu(reason);

        void OnLobbyChanged()
        {
            // a joined phone got into a 2v2 waiting room: show it on the host panel
            if (net != null && !net.IsHost && net.InLobby && root.activeSelf && !hostPanel.activeSelf)
            {
                ShowPanel(hostPanel);
                Toast(null);
            }
            if (hostPanel.activeSelf) RefreshHostPanel();
        }

        // ------------------------------------------------------------------ screen upkeep

        void Update()
        {
            if (toast != null && toast.gameObject.activeSelf && Time.unscaledTime > _toastUntil)
                toast.gameObject.SetActive(false);

            // phone back button / Esc
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (!root.activeSelf || !menuPanel.activeSelf) BackToMenu();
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

        static string HostText()
        {
            var addresses = LanDiscovery.LocalAddresses();
            string where = addresses.Count == 0 ? "(no network found - turn on Wi-Fi or hotspot)"
                : addresses.Count == 1 ? addresses[0] : addresses[0] + "\n<size=34>or " + addresses[1] + "</size>";
            return "Waiting for your friend...\n\nYour address:\n<size=64><b>" + where + "</b></size>\n\n" +
                   "<size=34>Your friend taps JOIN GAME on the same Wi-Fi\nor on your hotspot. If your game doesn't show up,\nthey type the address above.</size>";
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
            var addresses = LanDiscovery.LocalAddresses();
            string where = addresses.Count == 0 ? "(no network - turn on Wi-Fi or hotspot)" : addresses[0];
            int count = net != null ? Mathf.Max(1, net.LobbyCount) : 1;
            return "<size=52><b>PLAYERS " + count + "/" + NetSession.MaxTeamPlayers + "</b></size><size=40>" + (net != null ? PlayerList() : "") + "</size>\n\n" +
                   "Your address: <b>" + where + "</b>\n" +
                   "<size=34>Friends tap JOIN GAME on the same Wi-Fi or hotspot.\n" +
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
