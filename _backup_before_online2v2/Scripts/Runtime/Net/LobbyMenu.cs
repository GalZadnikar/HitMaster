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

        [Header("Host")]
        public Text hostInfo;
        public Button hostCancel;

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
        }

        // ------------------------------------------------------------------ actions

        /// <summary>Back to the start screen, leaving any match or session. Optional message for the player.</summary>
        public void ShowMenu(string message)
        {
            if (net != null) net.Leave();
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
            hostButton.interactable = joinButton.interactable = !_teams;
            menuHint.text = _teams ? "2v2 is bots only. First team to 3 KOs wins.\nChoose 1v1 to host or join a game." : _lanHint;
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
            ShowPanel(hostPanel);
            Toast(null);
            hostInfo.text = HostText();
            net.Host();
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
            if (hostPanel.activeSelf) hostInfo.text = HostText();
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
