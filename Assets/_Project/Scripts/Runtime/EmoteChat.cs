using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    public enum ChatKind : byte
    {
        Emote = 0,
        Phrase = 1,
    }

    /// <summary>
    /// One emote of the catalogue. Shown as its animated sheet if it has one, else as its sprite, else as its label.
    /// Sheets come from GIFs: Tools/gif_to_emote_sheets.py makes them, HitMaster > Import Emote Sheets fills this in.
    /// </summary>
    [Serializable]
    public class EmoteDef
    {
        public string id;
        public string label;
        public Sprite sprite;

        [Header("Animated (sprite sheet, frames left to right, top to bottom)")]
        public Texture2D sheet;
        public int frames;
        public int columns = 8;
        public float fps = 15f;

        public bool Animated => sheet != null && frames > 0;
        /// <summary>Seconds one run through the animation takes (0 when it is not animated).</summary>
        public float Length => Animated ? frames / Mathf.Max(1f, fps) : 0f;
    }

    /// <summary>A chat message as it is shown on this phone.</summary>
    public struct ChatMessage
    {
        public Fighter from;
        public ChatKind kind;
        public int index;
        /// <summary>The phrase, or the emote's label.</summary>
        public string text;
        /// <summary>Emotes only, may be null.</summary>
        public Sprite sprite;
        /// <summary>The catalogue entry (emotes only; null for a phrase).</summary>
        public EmoteDef emote;
        /// <summary>Sent by this phone's player.</summary>
        public bool mine;
    }

    /// <summary>
    /// Quick chat during a match: the player picks an emote or a ready-made phrase and it appears over their
    /// fighter on every phone. This is the logic only (catalogue, cooldown, mute, bots, network);
    /// <see cref="EmoteChatView"/> is the on-screen part and listens to <see cref="MessageShown"/>.
    /// Only catalogue indices travel over the network, so nobody can send free text.
    /// </summary>
    public class EmoteChat : MonoBehaviour
    {
        public static EmoteChat Instance { get; private set; }
        public const string MutedKey = "hm.chatMuted";

        public MatchManager match;

        [Header("Catalogue (the order is what phones send each other - add new entries at the end)")]
        public List<EmoteDef> emotes = new List<EmoteDef>
        {
            new EmoteDef { id = "laugh", label = "HAHA" },
            new EmoteDef { id = "nice", label = "NICE!" },
            new EmoteDef { id = "cry", label = "NOOO" },
            new EmoteDef { id = "angry", label = "GRR!" },
            new EmoteDef { id = "wow", label = "WOW" },
            new EmoteDef { id = "missed", label = "MISSED!" },
            new EmoteDef { id = "heart", label = "<3" },
            new EmoteDef { id = "sleepy", label = "ZZZ" },
        };
        public List<string> phrases = new List<string>
        {
            "Good luck!", "Well played!", "Wow!", "Thanks!", "Good game!", "Oops",
        };

        [Header("Rules")]
        [Tooltip("Seconds before the player can send the next message.")]
        public float sendCooldown = 1.5f;
        [Tooltip("How long a message stays over the fighter.")]
        public float showSeconds = 2.5f;
        [Tooltip("Messages from another phone that arrive faster than this after the previous one are dropped.")]
        public float minIncomingGap = 0.4f;

        [Header("Bots")]
        [Range(0f, 1f)] public float botReactChance = 0.35f;
        [Tooltip("A bot sometimes answers when the player sends something.")]
        [Range(0f, 1f)] public float botReplyChance = 0.2f;
        public Vector2 botDelay = new Vector2(0.5f, 1.4f);
        [Tooltip("Emote indices a bot uses after its team scored a K.O.")]
        public int[] botOnKill = { 0, 1, 5 };
        [Tooltip("Emote indices a bot uses after it was knocked out.")]
        public int[] botOnDeath = { 2, 3 };

        /// <summary>A message should appear over a fighter (already filtered by the mute setting).</summary>
        public event Action<ChatMessage> MessageShown;
        public event Action MutedChanged;

        float _nextSend;
        readonly Dictionary<Fighter, float> _lastIncoming = new Dictionary<Fighter, float>();
        readonly List<Fighter> _hooked = new List<Fighter>();

        /// <summary>Opponents' messages are hidden on this phone (saved). Teammates and our own still show.</summary>
        public bool Muted
        {
            get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
            set
            {
                if (Muted == value) return;
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                MutedChanged?.Invoke();
            }
        }

        public bool InMatch => match != null && match.InMatch;
        public bool CanSend => InMatch && match.player != null && Time.unscaledTime >= _nextSend;
        /// <summary>1 right after sending, 0 when the next message can go out.</summary>
        public float Cooldown01 => sendCooldown <= 0f ? 0f : Mathf.Clamp01((_nextSend - Time.unscaledTime) / sendCooldown);

        void Awake() => Instance = this;

        void OnEnable()
        {
            Instance = this;
            if (match == null) match = FindFirstObjectByType<MatchManager>();
            if (match == null) return;
            Hook(match.player);
            Hook(match.enemy);
            if (match.court != null)
            {
                Hook(match.court.ally);
                Hook(match.court.rival);
            }
        }

        void OnDisable()
        {
            foreach (var f in _hooked)
                if (f != null) f.Died -= OnFighterDied;
            _hooked.Clear();
            if (Instance == this) Instance = null;
        }

        void Hook(Fighter f)
        {
            if (f == null || _hooked.Contains(f)) return;
            f.Died += OnFighterDied;
            _hooked.Add(f);
        }

        // ------------------------------------------------------------------ sending

        public bool SendEmote(int index) => Send(ChatKind.Emote, index);
        public bool SendPhrase(int index) => Send(ChatKind.Phrase, index);

        /// <summary>The player of this phone says something. False when it is too soon, or there is no match.</summary>
        public bool Send(ChatKind kind, int index)
        {
            if (!CanSend || !Valid(kind, index)) return false;
            _nextSend = Time.unscaledTime + sendCooldown;
            Say(match.player, kind, index);
            if (botReplyChance > 0f) BotReply(kind, index);
            return true;
        }

        /// <summary>A fighter this phone plays (the player or a bot) says something: shown here and sent to the other phones.</summary>
        void Say(Fighter from, ChatKind kind, int index)
        {
            Show(from, kind, index);
            if (NetGame.Online) NetGame.Session.SendChat(from, (byte)kind, (byte)index);
        }

        /// <summary>From another phone.</summary>
        public void Receive(Fighter from, byte kind, byte index)
        {
            if (from == null || kind > (byte)ChatKind.Phrase || !Valid((ChatKind)kind, index)) return;
            float now = Time.unscaledTime;
            if (_lastIncoming.TryGetValue(from, out float last) && now - last < minIncomingGap) return;
            _lastIncoming[from] = now;
            Show(from, (ChatKind)kind, index);
        }

        bool Valid(ChatKind kind, int index)
        {
            return index >= 0 && index < (kind == ChatKind.Emote ? emotes.Count : phrases.Count);
        }

        void Show(Fighter from, ChatKind kind, int index)
        {
            if (from == null || !InMatch) return;
            bool mine = from == match.player;
            if (Muted && match.player != null && from.team != match.player.team) return;
            var message = new ChatMessage { from = from, kind = kind, index = index, mine = mine };
            if (kind == ChatKind.Emote)
            {
                message.emote = emotes[index];
                message.text = emotes[index].label;
                message.sprite = emotes[index].sprite;
            }
            else message.text = phrases[index];
            MessageShown?.Invoke(message);
        }

        // ------------------------------------------------------------------ bots

        /// <summary>A fighter that this phone runs as a bot (on a joined phone every other fighter is remote).</summary>
        bool IsBot(Fighter f)
        {
            return f != null && match != null && f != match.player && !f.isRemote && f.gameObject.activeInHierarchy;
        }

        void OnFighterDied(Fighter loser)
        {
            if (!InMatch || botReactChance <= 0f) return;
            foreach (var f in _hooked)
            {
                if (!IsBot(f) || UnityEngine.Random.value > botReactChance * Talks(f)) continue;
                int[] pool = f == loser ? botOnDeath : f.team != loser.team ? botOnKill : null;
                if (pool == null || pool.Length == 0) continue;
                StartCoroutine(BotSay(f, ChatKind.Emote, pool[UnityEngine.Random.Range(0, pool.Length)]));
            }
        }

        // the phrases bots use, by their place in the catalogue
        const int GoodLuck = 0, WellPlayed = 1, Thanks = 3, GoodGame = 4;

        /// <summary>Some talk more than others.</summary>
        static float Talks(Fighter f) => f.TryGetComponent<EnemyAI>(out var bot) && bot.person != null ? bot.person.Talks : 1f;

        /// <summary>The opponent answers now and then: a polite word with a polite word, everything else with an emote.</summary>
        void BotReply(ChatKind kind, int index)
        {
            bool polite = kind == ChatKind.Phrase && (index == GoodLuck || index == WellPlayed || index == GoodGame);
            foreach (var f in _hooked)
            {
                if (!IsBot(f) || f.team == match.player.team || emotes.Count == 0) continue;
                if (UnityEngine.Random.value > (polite ? 0.5f : botReplyChance * Talks(f))) return;
                if (polite) StartCoroutine(BotSay(f, ChatKind.Phrase, index == GoodLuck || UnityEngine.Random.value < 0.4f ? index : Thanks));
                else if (f.IsAlive) StartCoroutine(BotSay(f, ChatKind.Emote, UnityEngine.Random.Range(0, emotes.Count)));
                return;
            }
        }

        /// <summary>Everybody has landed: some wish good luck.</summary>
        public void BotsGreet()
        {
            foreach (var f in _hooked)
                if (IsBot(f) && UnityEngine.Random.value < 0.16f * Talks(f)) StartCoroutine(BotSay(f, ChatKind.Phrase, GoodLuck));
        }

        /// <summary>It is decided: a good loser, or somebody who enjoys it.</summary>
        public void BotsGoodbye(bool playerWon)
        {
            foreach (var f in _hooked)
            {
                if (!IsBot(f) || UnityEngine.Random.value > 0.3f * Talks(f)) continue;
                bool lost = playerWon == (f.team != match.player.team);
                if (lost || UnityEngine.Random.value < 0.5f) StartCoroutine(BotSay(f, ChatKind.Phrase, UnityEngine.Random.value < 0.6f ? GoodGame : WellPlayed));
                else if (botOnKill.Length > 0) StartCoroutine(BotSay(f, ChatKind.Emote, botOnKill[UnityEngine.Random.Range(0, botOnKill.Length)]));
            }
        }

        IEnumerator BotSay(Fighter bot, ChatKind kind, int index)
        {
            int matchId = match.MatchId;
            float until = Time.unscaledTime + UnityEngine.Random.Range(botDelay.x, botDelay.y);
            while (Time.unscaledTime < until) yield return null;
            if (!InMatch || match.MatchId != matchId || !IsBot(bot) || !Valid(kind, index)) yield break;
            Say(bot, kind, index);
        }
    }
}
