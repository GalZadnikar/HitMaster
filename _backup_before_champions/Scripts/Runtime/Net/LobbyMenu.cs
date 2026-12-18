using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Start screen: play the bot, host a game, or join a friend's game on the same Wi-Fi / hotspot.
    /// Also the in-game MENU button and the phone's back button.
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

        [Header("Menu")]
        public Button botButton;
        public Button hostButton;
        public Button joinButton;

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

        [Header("Other")]
        public Text toast;
        [Tooltip("In-game button that goes back to this menu.")]
        public Button leaveButton;

        readonly List<LanDiscovery.FoundGame> _shown = new List<LanDiscovery.FoundGame>();
        float _toastUntil, _refresh;

        void Start()
        {
            botButton.onClick.AddListener(PlayBot);
            hostButton.onClick.AddListener(HostGame);
            joinButton.onClick.AddListener(OpenJoin);
            hostCancel.onClick.AddListener(BackToMenu);
            joinBack.onClick.AddListener(BackToMenu);
            joinAddressButton.onClick.AddListener(JoinTypedAddress);
            if (leaveButton != null) leaveButton.onClick.AddListener(BackToMenu);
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
            root.SetActive(true);
            ShowPanel(menuPanel);
            if (leaveButton != null) leaveButton.gameObject.SetActive(false);
            Toast(message);
        }

        public void BackToMenu() => ShowMenu(null);

        public void PlayBot()
        {
            root.SetActive(false);
            match.StartMatch(MatchMode.Bot);
            if (leaveButton != null) leaveButton.gameObject.SetActive(true);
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
            menuPanel.SetActive(panel == menuPanel);
            hostPanel.SetActive(panel == hostPanel);
            joinPanel.SetActive(panel == joinPanel);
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
