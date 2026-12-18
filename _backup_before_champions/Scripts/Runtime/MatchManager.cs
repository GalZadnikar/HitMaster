using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    public enum MatchMode
    {
        /// <summary>In the menu: nothing runs.</summary>
        None,
        /// <summary>Single player against the bot.</summary>
        Bot,
        /// <summary>Multiplayer, this phone hosts: it runs the rounds, traps and boxes.</summary>
        Host,
        /// <summary>Multiplayer, this phone joined: it follows the host's rounds.</summary>
        Client,
    }

    /// <summary>
    /// Round flow: fight until a K.O., celebrate, reset, first to 'roundsToWin' wins the match.
    /// In a multiplayer match the host decides rounds and score; the joining phone shows what the host sends.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        public Fighter player;
        public Fighter enemy;
        public Transform playerSpawn;
        public Transform enemySpawn;
        public Text bannerText;
        [Tooltip("Spawns traps and bonus boxes; optional.")]
        public ArenaDirector director;
        public float roundRestartDelay = 2.6f;

        [Header("Rounds")]
        public int roundsToWin = 3;
        [Tooltip("One pip per round a side has to win; they light up as rounds are won.")]
        public Image[] playerPips;
        public Image[] enemyPips;
        public Color playerPipColor = new Color(0.25f, 0.65f, 1f);
        public Color enemyPipColor = new Color(1f, 0.32f, 0.3f);
        public Color emptyPipColor = new Color(0f, 0f, 0f, 0.45f);

        [Header("Switched on and off with the match")]
        public PlayerController playerController;
        [Tooltip("The bot on the enemy fighter (only used against the bot).")]
        public EnemyAI enemyAI;
        [Tooltip("Top HUD (health bars, pips, bonus chips).")]
        public GameObject hudRoot;
        [Tooltip("On-screen sticks.")]
        public GameObject controlsRoot;

        public MatchMode Mode { get; private set; } = MatchMode.None;
        public bool InMatch => Mode != MatchMode.None;
        public bool RoundLive { get; private set; }
        public int RoundId { get; private set; }
        public int PlayerScore => _playerScore;
        public int EnemyScore => _enemyScore;

        /// <summary>Bot / host: a round started (round id).</summary>
        public event Action<int> RoundStarted;
        /// <summary>Bot / host: a round ended (player won, player score, enemy score, match over).</summary>
        public event Action<bool, int, int, bool> RoundEnded;

        int _playerScore, _enemyScore;
        Coroutine _banner;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Start()
        {
            player.opponent = enemy;
            enemy.opponent = player;
            player.Died += OnDied;
            enemy.Died += OnDied;
            if (bannerText != null) bannerText.gameObject.SetActive(false);
            if (Mode == MatchMode.None) StopMatch();
        }

        void OnDestroy()
        {
            if (player != null) player.Died -= OnDied;
            if (enemy != null) enemy.Died -= OnDied;
        }

        // ------------------------------------------------------------------ match

        public void StartMatch(MatchMode mode)
        {
            if (mode == MatchMode.None) { StopMatch(); return; }
            StopAllCoroutines();
            _banner = null;
            Mode = mode;
            RoundId = 0;
            _playerScore = _enemyScore = 0;
            UpdateScore();

            bool online = mode == MatchMode.Host || mode == MatchMode.Client;
            enemy.isRemote = online;
            if (enemyAI != null) enemyAI.enabled = mode == MatchMode.Bot;
            if (playerController != null) playerController.enabled = true;
            SetGameUi(true);

            if (mode == MatchMode.Client)
            {
                // wait for the host's first round
                ClearArena();
                ResetFighters();
                player.controlLocked = enemy.controlLocked = true;
                RoundLive = false;
                ShowBanner("GET READY", Color.white, 1.5f);
            }
            else
            {
                StartRound();
            }
        }

        /// <summary>Back to the menu: nothing moves, nothing spawns, no HUD.</summary>
        public void StopMatch()
        {
            StopAllCoroutines();
            _banner = null;
            Mode = MatchMode.None;
            RoundLive = false;
            ClearArena();
            if (GameFeel.Instance != null) GameFeel.Instance.ResetTime();
            enemy.isRemote = false;
            if (enemyAI != null) enemyAI.enabled = false;
            if (playerController != null) playerController.enabled = false;
            ResetFighters();
            player.controlLocked = enemy.controlLocked = true;
            if (bannerText != null) bannerText.gameObject.SetActive(false);
            SetGameUi(false);
        }

        void SetGameUi(bool on)
        {
            if (hudRoot != null) hudRoot.SetActive(on);
            if (controlsRoot != null) controlsRoot.SetActive(on);
        }

        void ClearArena()
        {
            if (director != null)
            {
                director.StopRound();
                director.Clear();
            }
            for (int i = Projectile.Active.Count - 1; i >= 0; i--) Projectile.Active[i].Despawn();
        }

        void ResetFighters()
        {
            player.ResetForRound(playerSpawn != null ? playerSpawn.position : Arena.Instance.ZoneCenter(Team.Player));
            enemy.ResetForRound(enemySpawn != null ? enemySpawn.position : Arena.Instance.ZoneCenter(Team.Enemy));
        }

        // ------------------------------------------------------------------ rounds (bot / host)

        void StartRound()
        {
            RoundId++;
            ClearArena();
            ResetFighters();
            if (enemyAI != null && Mode == MatchMode.Bot) enemyAI.ResetTimers();
            if (director != null) director.BeginRound();
            RoundLive = true;
            ShowBanner("FIGHT!", Color.white, 0.9f);
            RoundStarted?.Invoke(RoundId);
        }

        void OnDied(Fighter loser)
        {
            if (!RoundLive || (Mode != MatchMode.Bot && Mode != MatchMode.Host)) return;
            RoundLive = false;
            if (director != null) director.StopRound();

            bool playerWon = loser == enemy;
            if (playerWon) _playerScore++; else _enemyScore++;
            UpdateScore();
            bool matchOver = _playerScore >= roundsToWin || _enemyScore >= roundsToWin;

            ShowRoundEnd(playerWon, matchOver);
            RoundEnded?.Invoke(playerWon, _playerScore, _enemyScore, matchOver);
            StartCoroutine(RestartRoutine(matchOver));
        }

        IEnumerator RestartRoutine(bool matchOver)
        {
            yield return new WaitForSecondsRealtime(roundRestartDelay);
            if (matchOver)
            {
                _playerScore = _enemyScore = 0;
                UpdateScore();
            }
            StartRound();
        }

        // ------------------------------------------------------------------ rounds (joined phone)

        /// <summary>The host started a round. Scores are from this phone's point of view.</summary>
        public void ApplyRemoteRoundStart(int roundId, int myScore, int theirScore)
        {
            if (Mode != MatchMode.Client) return;
            StopAllCoroutines();
            _banner = null;
            RoundId = roundId;
            _playerScore = myScore;
            _enemyScore = theirScore;
            UpdateScore();
            ClearArena();
            ResetFighters();
            RoundLive = true;
            ShowBanner("FIGHT!", Color.white, 0.9f);
        }

        /// <summary>The host ended a round. Scores are from this phone's point of view.</summary>
        public void ApplyRemoteRoundEnd(bool iWon, int myScore, int theirScore, bool matchOver)
        {
            if (Mode != MatchMode.Client) return;
            RoundLive = false;
            _playerScore = myScore;
            _enemyScore = theirScore;
            UpdateScore();
            (iWon ? enemy : player).Kill();
            ShowRoundEnd(iWon, matchOver);
        }

        // ------------------------------------------------------------------ shared presentation

        void ShowRoundEnd(bool playerWon, bool matchOver)
        {
            (playerWon ? player : enemy).Celebrate();
            string text = matchOver ? (playerWon ? "VICTORY!" : "DEFEAT") : (playerWon ? "K.O.!" : "OUCH!");
            ShowBanner(text, playerWon ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.3f), roundRestartDelay - 0.4f);
        }

        void UpdateScore()
        {
            SetPips(playerPips, _playerScore, playerPipColor);
            SetPips(enemyPips, _enemyScore, enemyPipColor);
        }

        void SetPips(Image[] pips, int won, Color color)
        {
            if (pips == null) return;
            for (int i = 0; i < pips.Length; i++)
                if (pips[i] != null) pips[i].color = i < won ? color : emptyPipColor;
        }

        void ShowBanner(string text, Color color, float duration)
        {
            if (bannerText == null) return;
            if (_banner != null) StopCoroutine(_banner);
            _banner = StartCoroutine(BannerRoutine(text, color, duration));
        }

        IEnumerator BannerRoutine(string text, Color color, float duration)
        {
            bannerText.text = text;
            bannerText.gameObject.SetActive(true);
            var rt = bannerText.rectTransform;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float n = t / duration;
                // slam in with overshoot, hold, fade
                float pop = n < 0.12f ? Mathf.Lerp(2.2f, 0.9f, n / 0.12f) : n < 0.2f ? Mathf.Lerp(0.9f, 1f, (n - 0.12f) / 0.08f) : 1f;
                rt.localScale = Vector3.one * pop;
                color.a = n < 0.75f ? 1f : 1f - (n - 0.75f) / 0.25f;
                bannerText.color = color;
                yield return null;
            }
            bannerText.gameObject.SetActive(false);
            _banner = null;
        }
    }
}
