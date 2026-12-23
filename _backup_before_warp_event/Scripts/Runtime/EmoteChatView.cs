using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// On-screen part of the quick chat (built by HitMaster > Add Emote Chat):
    /// a button that opens a panel with one button per emote and per phrase, a mute button, and the
    /// bubbles over the fighters. All the rules are in <see cref="EmoteChat"/>; restyle or replace this freely.
    /// </summary>
    public class EmoteChatView : MonoBehaviour
    {
        public EmoteChat chat;
        public Camera cam;

        [Header("Open button")]
        public Button openButton;
        [Tooltip("Optional: dimmed while the player has to wait before the next message.")]
        public CanvasGroup openGroup;

        [Header("Panel")]
        public GameObject panel;
        public RectTransform emoteGrid;
        public RectTransform phraseGrid;
        [Tooltip("Inactive button that is copied once per emote (its first Text gets the label, 'Icon' the sprite).")]
        public Button emoteButtonTemplate;
        public Button phraseButtonTemplate;
        public Button muteButton;
        public Text muteLabel;
        [Tooltip("Speaker pictures on the mute button (instead of a label).")]
        public GameObject soundOn, soundOff;
        public Button closeButton;

        [Header("Bubbles")]
        public RectTransform bubbleLayer;
        public EmoteBubble bubbleTemplate;
        public Vector3 bubbleOffset = new Vector3(0f, 3.1f, 0f);

        readonly Dictionary<Fighter, EmoteBubble> _bubbles = new Dictionary<Fighter, EmoteBubble>();
        readonly List<RectTransform> _blocking = new List<RectTransform>();
        bool _built;

        public bool IsOpen => panel != null && panel.activeSelf;

        void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(Toggle);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (muteButton != null) muteButton.onClick.AddListener(ToggleMute);
        }

        void OnEnable()
        {
            if (chat == null) chat = EmoteChat.Instance != null ? EmoteChat.Instance : FindFirstObjectByType<EmoteChat>();
            if (chat != null)
            {
                chat.MessageShown += OnMessage;
                chat.MutedChanged += RefreshMute;
            }
            Build();
            Close();
            RefreshMute();
            // touches on the chat UI must not move the sticks or fire
            Block(openButton != null ? (RectTransform)openButton.transform : null);
            Block(panel != null ? (RectTransform)panel.transform : null);
        }

        void OnDisable()
        {
            if (chat != null)
            {
                chat.MessageShown -= OnMessage;
                chat.MutedChanged -= RefreshMute;
            }
            foreach (var rect in _blocking) TwinStickInput.Blockers.Remove(rect);
            _blocking.Clear();
            foreach (var bubble in _bubbles.Values)
                if (bubble != null) bubble.HideNow();
        }

        void Block(RectTransform rect)
        {
            if (rect == null) return;
            _blocking.Add(rect);
            TwinStickInput.Blockers.Add(rect);
        }

        void Build()
        {
            if (_built || chat == null) return;
            _built = true;
            if (emoteButtonTemplate != null && emoteGrid != null)
            {
                for (int i = 0; i < chat.emotes.Count; i++)
                {
                    int index = i;
                    var def = chat.emotes[i];
                    var button = Clone(emoteButtonTemplate, emoteGrid, "Emote_" + def.id, def.label);
                    var label = Label(button);
                    var player = button.GetComponentInChildren<EmoteSheetPlayer>(true);
                    bool moving = player != null && def.Animated;
                    if (player != null) player.Play(moving ? def : null);
                    var icon = button.transform.Find("Icon");
                    if (icon != null && icon.TryGetComponent<Image>(out var image))
                    {
                        image.sprite = def.sprite;
                        image.enabled = !moving && def.sprite != null;
                    }
                    if (label != null && (moving || def.sprite != null)) label.enabled = false;
                    button.onClick.AddListener(() => Pick(ChatKind.Emote, index));
                }
            }
            if (phraseButtonTemplate != null && phraseGrid != null)
            {
                for (int i = 0; i < chat.phrases.Count; i++)
                {
                    int index = i;
                    var button = Clone(phraseButtonTemplate, phraseGrid, "Phrase_" + i, chat.phrases[i]);
                    button.onClick.AddListener(() => Pick(ChatKind.Phrase, index));
                }
            }
        }

        static Graphic Label(Button button)
        {
            var tmp = button.GetComponentInChildren<TMPro.TMP_Text>(true);
            return tmp != null ? tmp : (Graphic)button.GetComponentInChildren<Text>(true);
        }

        static Button Clone(Button template, RectTransform parent, string name, string label)
        {
            var button = Instantiate(template, parent);
            button.name = name;
            var text = Label(button);
            if (text is Text old) old.text = label;
            else if (text is TMPro.TMP_Text tmp) tmp.text = label;
            button.gameObject.SetActive(true);
            return button;
        }

        void Update()
        {
            if (chat == null) return;
            if (openGroup != null) openGroup.alpha = chat.CanSend ? 1f : 0.45f;
            if (IsOpen && !chat.InMatch) Close();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (panel == null || chat == null || !chat.InMatch) return;
            FitPanel();
            panel.SetActive(true);
            if (openButton != null) openButton.gameObject.SetActive(false);
            TwinStickInput.IgnoreNewTouches(0.15f);
        }

        void OnRectTransformDimensionsChange()
        {
            if (IsOpen) FitPanel();
        }

        // Keep the tray above the stick rings on phones and below the score on shorter displays.
        void FitPanel()
        {
            var tray = (RectTransform)panel.transform;
            var bounds = ((RectTransform)tray.parent).rect;
            float bottom = Mathf.Min(470f, bounds.height * .28f);
            float top = Mathf.Min(220f, bounds.height * .2f);
            float scale = Mathf.Min(1f, bounds.width * .94f / tray.rect.width,
                (bounds.height - bottom - top) / tray.rect.height);
            tray.localScale = Vector3.one * scale;
            tray.anchoredPosition = new Vector2(0f, bottom + tray.rect.height * scale * .5f);
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
            if (openButton != null) openButton.gameObject.SetActive(true);
            // the tap that closed the panel must not reach the sticks underneath it
            TwinStickInput.IgnoreNewTouches(0.15f);
        }

        void Pick(ChatKind kind, int index)
        {
            if (chat != null) chat.Send(kind, index);
            Close();
        }

        void ToggleMute()
        {
            if (chat != null) chat.Muted = !chat.Muted;
        }

        void RefreshMute()
        {
            if (chat != null && soundOn != null) soundOn.SetActive(!chat.Muted);
            if (chat != null && soundOff != null) soundOff.SetActive(chat.Muted);
            if (muteLabel == null || chat == null) return;
            muteLabel.text = chat.Muted ? "MUTED" : "MUTE";
            muteLabel.color = chat.Muted ? new Color32(255, 207, 51, 255) : Color.white;
        }

        void OnMessage(ChatMessage message)
        {
            if (bubbleTemplate == null || bubbleLayer == null || message.from == null) return;
            if (!_bubbles.TryGetValue(message.from, out var bubble) || bubble == null)
            {
                bubble = Instantiate(bubbleTemplate, bubbleLayer);
                bubble.name = "Bubble_" + message.from.name;
                _bubbles[message.from] = bubble;
            }
            if (cam == null) cam = GameFeel.Instance != null && GameFeel.Instance.cam != null ? GameFeel.Instance.cam : Camera.main;
            float seconds = chat != null ? chat.showSeconds : 2.5f;
            // an animated emote plays through at least once
            if (message.emote != null) seconds = Mathf.Max(seconds, message.emote.Length);
            bubble.Show(message, bubbleOffset, seconds, cam, bubbleLayer);
        }
    }
}
