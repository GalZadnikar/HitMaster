using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    public enum MatchMode
    {
        /// <summary>In the menu: nothing runs.</summary>
        None,
        /// <summary>Single player against the bot.</summary>
        Bot,
        /// <summary>Multiplayer, this phone hosts: it runs traps and boxes and has the final word on the result.</summary>
        Host,
        /// <summary>Multiplayer, this phone joined.</summary>
        Client,
        /// <summary>2v2 on this phone: your team (you + a bot) against two bots.</summary>
        TeamBots,
    }

    /// <summary>
    /// Match flow, best of three: every K.O. is a point, first to 'roundsToWin' (2) wins.
    /// After a K.O. only the loser comes back - somewhere on their island, blinking and untouchable for a moment,
    /// and they may switch champion while they wait. The other fighter keeps the health they had.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        public TeamCourt court;
        public Fighter player;
        public Fighter enemy;
        public Transform playerSpawn;
        public Transform enemySpawn;
        public Text bannerText;
        [Tooltip("FIGHT!, K.O.!... in the menu's lettering. Used instead of the text above when set.")]
        public TMPro.TMP_Text banner;
        [Tooltip("Spawns traps and bonus boxes; optional.")]
        public ArenaDirector director;
        [Tooltip("Old setting, no longer used.")]
        [HideInInspector] public float roundRestartDelay = 2.6f;

        [Header("Best of three")]
        [Tooltip("K.O.s needed to win the match (2 = best of three).")]
        public int roundsToWin = 2;
        [Tooltip("Seconds a fighter stays down before coming back (time to pick another champion).")]
        public float respawnDelay = 5f;
        [Tooltip("Seconds of blinking protection after coming back.")]
        public float respawnInvulnerability = 2f;
        [Tooltip("Seconds between the last K.O. and the result screen.")]
        public float victoryDelay = 2.4f;
        [Tooltip("Extra wind-up for the bot so its throws can be read.")]
        public float botExtraWindup = 0.18f;
        [Tooltip("Chance the bot comes back as a different champion.")]
        [Range(0f, 1f)] public float botSwitchChance = 0.5f;

        [Header("Score pips (one per K.O. needed; extra ones are hidden)")]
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

        [Header("Screens")]
        public MatchStats stats;
        public VictoryScreen victory;
        public RespawnPicker respawnPicker;
        [Tooltip("Loading and countdown before the fight. Without it a match starts at once.")]
        public MatchIntro intro;

        public MatchMode Mode { get; private set; } = MatchMode.None;
        public bool InMatch => Mode != MatchMode.None;
        /// <summary>2v2 (against bots, or online with friends).</summary>
        public bool Teams { get; private set; }
        /// <summary>True from FIGHT! until the deciding K.O.</summary>
        public bool MatchLive { get; private set; }
        /// <summary>The players are loading or the countdown runs: everyone stands still.</summary>
        public bool Starting { get; private set; }
        public int MatchId { get; private set; }
        public int PlayerScore => _playerScore;
        public int EnemyScore => _enemyScore;
        /// <summary>This match changes the player's trophies (see PlayerRank).</summary>
        public bool Ranked { get; private set; }
        /// <summary>Trophies before this match's result was booked, and what it changed.</summary>
        public int RankBefore { get; private set; }
        public int RankDelta { get; private set; }
        bool _rankBooked;
        /// <summary>What the last finished match paid out (coins, XP, pack progress, goals).</summary>
        public MatchReward LastReward { get; private set; }
        int _botLevel = 1;

        /// <summary>A fighter this phone controls came back (fighter, position).</summary>
        public event Action<Fighter, Vector3> FighterRespawned;
        /// <summary>Bot / host: the match was decided (player won, player score, enemy score).</summary>
        public event Action<bool, int, int> MatchEnded;
        /// <summary>Test hook: decides the champion a fighter comes back as.</summary>
        [NonSerialized] public Func<Fighter, int> respawnChampionOverride;

        int _playerScore, _enemyScore;
        bool _resultPlayerWon;
        Coroutine _banner;

        void Awake()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            Fighter.HoldFire = false;
            Application.targetFrameRate = 60; // the web build follows the browser's frame loop instead (WebMobileTuning)
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void OnEnable()
        {
            if (court) { court.ally.Died += OnDied; court.rival.Died += OnDied; }
            player.Died += OnDied;
            enemy.Died += OnDied;
        }

        void Start()
        {
            player.opponent = enemy;
            enemy.opponent = player;
            if (Banner != null) Banner.gameObject.SetActive(false);
            if (Champions.Count > 0)
            {
                player.SetChampion(Champions.Selected);
                enemy.SetChampion(Mathf.Min(1, Champions.Count - 1));
            }
            if (Mode == MatchMode.None) StopMatch();
        }

        void OnDisable()
        {
            if (court) { court.ally.Died -= OnDied; court.rival.Died -= OnDied; }
            if (player != null) player.Died -= OnDied;
            if (enemy != null) enemy.Died -= OnDied;
        }

        // ------------------------------------------------------------------ match

        /// <summary>
        /// Starts a match. 'enemyChampion' below zero = a random one (the bot). 'teams' = an online 2v2
        /// (TeamBots is always 2v2); the network session then sets up who controls which fighter.
        /// </summary>
        public void StartMatch(MatchMode mode, int enemyChampion = -1, bool teams = false)
        {
            if (mode == MatchMode.None) { StopMatch(); return; }
            BookRank(false); // a ranked match that was still running was abandoned
            Ranked = PlayerRank.Counts(mode);
            _rankBooked = false;
            RankBefore = PlayerRank.Trophies;
            RankDelta = 0;
            StopAllCoroutines();
            _banner = null;
            Mode = mode;
            bool bots = mode == MatchMode.Bot || mode == MatchMode.TeamBots;
            Teams = court != null && (mode == MatchMode.TeamBots || teams);
            if (court) court.Close(this);
            if (bots && Arena.Instance != null &&
                Arena.Instance.TryGetComponent<StageSelector>(out var stages))
                stages.BeginMatch();
            MatchId++;
            _playerScore = _enemyScore = 0;

            bool online = mode == MatchMode.Host || mode == MatchMode.Client;
            enemy.isRemote = online;
            enemy.extraWindup = bots ? botExtraWindup : 0f;
            player.extraWindup = 0f;
            if (enemyAI != null) enemyAI.enabled = bots;
            if (playerController != null) playerController.enabled = true;
            SetGameUi(true);
            if (victory != null) victory.Hide();
            if (respawnPicker != null) respawnPicker.Hide();
            if (GameFeel.Instance != null) GameFeel.Instance.ResetTime();

            ClearArena();
            LastReward = default;
            // hero levels: the player's own hero, and bots at the same level so the fight stays even
            _botLevel = PlayerProfile.Level(Champions.Selected);
            SetPower(player, Champions.Selected);
            SetPower(enemy, 0);
            if (court)
            {
                SetPower(court.ally, 0);
                SetPower(court.rival, 0);
            }
            if (Champions.Count > 0)
            {
                player.SetChampion(Champions.Selected);
                enemy.SetChampion(enemyChampion >= 0 ? enemyChampion : Random.Range(0, Champions.Count));
            }
            ResetFighters();
            ResetUltis();
            if (Teams) court.Open(this, online);
            if (bots)
            {
                // the opposing bots play as well as the player's rank asks for
                float skill = PlayerRank.BotSkill;
                foreach (var f in Fighter.All)
                    if (f.team == Team.Enemy && f.TryGetComponent<EnemyAI>(out var bot)) bot.SetDifficulty(skill);
                if (enemyAI != null) enemyAI.SetDifficulty(skill);
            }
            UpdateScore();
            if (GameFeel.Instance) GameFeel.Instance.ClearStreak();
            if (stats != null) stats.ResetAll();
            if (enemyAI != null && bots) enemyAI.ResetTimers();
            MatchLive = false;
            Starting = intro != null && intro.isActiveAndEnabled;
            if (Starting) StartCoroutine(OpeningRoutine());
            else BeginFight();
        }

        /// <summary>
        /// Holds everyone while the intro runs. It takes the same time on every phone, so they all start together.
        /// In version C they may walk before the fight begins; attacks stay blocked (Fighter.HoldFire).
        /// </summary>
        IEnumerator OpeningRoutine()
        {
            bool done = false, walk = false;
            SetGameUi(false);
            StartCoroutine(intro.Play(() => SetGameUi(true), () => { walk = true; Fighter.HoldFire = true; }, () => done = true));
            while (!done)
            {
                foreach (var f in Fighter.All) f.controlLocked = !walk;
                yield return null;
            }
            foreach (var f in Fighter.All)
            {
                f.controlLocked = false;
                if (f.TryGetComponent<EnemyAI>(out var ai) && ai.enabled) ai.ResetTimers();
            }
            Starting = false;
            BeginFight();
        }

        void BeginFight()
        {
            Fighter.HoldFire = false;
            if (director != null && Mode != MatchMode.Client) director.BeginRound();
            MatchLive = true;
            ShowBanner("FIGHT!", Color.white, 0.9f);
        }

        /// <summary>Back to the menu: nothing moves, nothing spawns, no HUD.</summary>
        public void StopMatch()
        {
            BookRank(false); // leaving a ranked match before it is decided counts as a loss
            Ranked = false;
            StopAllCoroutines();
            _banner = null;
            Starting = false;
            if (intro != null) intro.Hide();
            if (court) court.Close(this);
            Mode = MatchMode.None;
            Teams = false;
            MatchLive = false;
            ClearArena();
            if (GameFeel.Instance != null) GameFeel.Instance.ResetTime();
            enemy.isRemote = false;
            if (court) court.ally.isRemote = court.rival.isRemote = false;
            if (enemyAI != null) enemyAI.enabled = false;
            if (playerController != null) playerController.enabled = false;
            ResetFighters();
            ResetUltis();
            player.controlLocked = enemy.controlLocked = true;
            if (Banner != null) Banner.gameObject.SetActive(false);
            if (victory != null) victory.Hide();
            if (respawnPicker != null) respawnPicker.Hide();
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
            FirePatch.ClearAll();
        }

        void ResetFighters()
        {
            player.ResetForRound(playerSpawn != null ? playerSpawn.position : Arena.Instance.ZoneCenter(Team.Player));
            enemy.ResetForRound(enemySpawn != null ? enemySpawn.position : Arena.Instance.ZoneCenter(Team.Enemy));
        }

        /// <summary>
        /// Level and ulti for a fighter about to take a champion. Matches that count (against bots for now) use
        /// the player's hero levels, with the bots at the level the player started with. Matches with friends
        /// are even: everyone at level 1 with the ulti available.
        /// </summary>
        void SetPower(Fighter f, int champion)
        {
            if (f == null) return;
            int level = 1;
            bool ulti = true;
            if (Ranked)
            {
                level = f == player ? PlayerProfile.Level(champion) : _botLevel;
                ulti = level >= PlayerProfile.UltiLevel;
            }
            f.powerLevel = level;
            f.ultiUnlocked = ulti;
        }

        /// <summary>Every fighter starts a match with an empty ulti (it is kept through K.O.s).</summary>
        void ResetUltis()
        {
            player.ResetUlti();
            enemy.ResetUlti();
            if (court)
            {
                court.ally.ResetUlti();
                court.rival.ResetUlti();
            }
        }

        // ------------------------------------------------------------------ K.O.s

        void OnDied(Fighter loser)
        {
            if (!MatchLive) return;
            bool playerScored = loser.team == Team.Enemy;
            if (playerScored) _playerScore++; else _enemyScore++;
            if (stats != null) stats.AddKill(playerScored ? Team.Player : Team.Enemy);
            UpdateScore();

            if (_playerScore >= roundsToWin || _enemyScore >= roundsToWin)
            {
                EndMatch(playerScored);
                return;
            }
            ShowBanner(playerScored ? "K.O.!" : "OUCH!", playerScored ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.3f), 1.3f);
            // each phone brings back the fighter it controls
            if (!loser.isRemote) StartCoroutine(RespawnRoutine(loser));
        }

        IEnumerator RespawnRoutine(Fighter f)
        {
            bool human = f == player && playerController != null && playerController.enabled;
            if (human)
            {
                if (controlsRoot != null) controlsRoot.SetActive(false);
                if (respawnPicker != null) respawnPicker.Show(respawnDelay, f.ChampionIndex);
            }

            float until = Time.unscaledTime + respawnDelay;
            while (Time.unscaledTime < until) yield return null;

            if (human)
            {
                if (respawnPicker != null) respawnPicker.Hide();
                if (controlsRoot != null && MatchLive) controlsRoot.SetActive(true);
            }
            if (!MatchLive) yield break;

            int champion = f.ChampionIndex;
            if (respawnChampionOverride != null) champion = respawnChampionOverride(f);
            else if (human && respawnPicker != null) champion = respawnPicker.Choice;
            else if (!human && f.TryGetComponent<EnemyAI>(out var bot) && bot.enabled && Champions.Count > 1 && Random.value < botSwitchChance)
                champion = Random.Range(0, Champions.Count);
            if (f == player) Champions.Selected = champion;

            Vector3 position = FindRespawnSpot(f.team);
            SetPower(f, champion);
            f.Respawn(position, champion, respawnInvulnerability);
            FighterRespawned?.Invoke(f, position);
            if (f.TryGetComponent<EnemyAI>(out var ai) && ai.enabled) ai.ResetTimers();
        }

        /// <summary>A fighter another phone controls came back (position already in this phone's world).</summary>
        public void ApplyRemoteRespawn(Fighter f, Vector3 position, int champion)
        {
            if (!InMatch || f == null) return;
            f.Respawn(position, champion, respawnInvulnerability);
        }

        /// <summary>
        /// Online 2v2, host: a friend left, so a bot plays their fighter from now on (brought back here if it is down).
        /// </summary>
        public void TakeOverAsBot(Fighter f)
        {
            if (f == null || f == player) return;
            f.isRemote = false;
            f.extraWindup = botExtraWindup;
            if (f.TryGetComponent<EnemyAI>(out var ai))
            {
                ai.enabled = MatchLive || Starting;
                ai.ResetTimers();
            }
            if (MatchLive && !f.IsAlive) StartCoroutine(RespawnRoutine(f));
        }

        Vector3 FindRespawnSpot(Team team)
        {
            var arena = Arena.Instance;
            if (arena == null) return team == Team.Player ? playerSpawn.position : enemySpawn.position;
            for (int i = 0; i < 20; i++)
            {
                Vector3 p = arena.RandomPointInZone(team);
                if (IsSafe(p, team)) return p;
            }
            return arena.ZoneCenter(team);
        }

        static bool IsSafe(Vector3 p, Team team)
        {
            foreach (var f in Fighter.All)
                if (f.team == team && f.IsAlive && Flat(f.transform.position - p) < 2.5f) return false;
            foreach (var t in Trap.All)
                if (Flat(t.transform.position - p) < t.radius + 1.3f) return false;
            foreach (var b in BonusBox.All)
                if (Flat(b.transform.position - p) < b.radius + 1f) return false;
            foreach (var patch in FirePatch.All)
                if (patch.Owner != null && patch.Owner.team != team && Flat(patch.transform.position - p) < patch.radius + 0.8f) return false;
            return true;
        }

        static float Flat(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }

        // ------------------------------------------------------------------ end of the match

        /// <summary>Books a ranked match's result once (only while the match is still undecided).</summary>
        bool BookRank(bool playerWon)
        {
            if (!Ranked || _rankBooked || !MatchLive) return false;
            _rankBooked = true;
            RankBefore = PlayerRank.Trophies;
            RankDelta = PlayerRank.Apply(playerWon);
            return true;
        }

        void EndMatch(bool playerWon)
        {
            // a finished match that counts also pays coins, XP and pack progress, win or lose (leaving early pays nothing)
            if (BookRank(playerWon)) LastReward = PlayerProfile.GrantMatch(playerWon, stats != null ? stats.player.hits : 0);
            MatchLive = false;
            _resultPlayerWon = playerWon;
            if (director != null) director.StopRound();
            if (respawnPicker != null) respawnPicker.Hide();
            if (Teams) court.Finish(this,playerWon);
            else (playerWon ? player : enemy).Celebrate();
            ShowBanner(playerWon ? "VICTORY!" : "DEFEAT", playerWon ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.3f), victoryDelay);
            if (Mode != MatchMode.Client) MatchEnded?.Invoke(playerWon, _playerScore, _enemyScore);
            StartCoroutine(VictoryRoutine());
        }

        /// <summary>Joined phone: the host's verdict (scores from this phone's point of view). The host has the final word.</summary>
        public void ApplyRemoteMatchEnd(bool iWon, int myScore, int theirScore)
        {
            if (Mode != MatchMode.Client) return;
            _playerScore = myScore;
            _enemyScore = theirScore;
            UpdateScore();
            if (MatchLive) EndMatch(iWon);
            else _resultPlayerWon = iWon;
        }

        IEnumerator VictoryRoutine()
        {
            float until = Time.unscaledTime + victoryDelay;
            while (Time.unscaledTime < until) yield return null;

            if (controlsRoot != null) controlsRoot.SetActive(false);
            if (playerController != null) playerController.enabled = false;
            if (enemyAI != null) enemyAI.enabled = false;
            player.controlLocked = enemy.controlLocked = true;
            for (int i = Projectile.Active.Count - 1; i >= 0; i--) Projectile.Active[i].Despawn();
            if (victory != null) victory.Show(_resultPlayerWon, _playerScore, _enemyScore, stats, player.Champion, enemy.Champion, Teams ? court : null, Ranked, RankBefore, RankDelta, LastReward);
        }

        // ------------------------------------------------------------------ presentation

        void UpdateScore()
        {
            SetPips(playerPips, _playerScore, playerPipColor);
            SetPips(enemyPips, _enemyScore, enemyPipColor);
        }

        void SetPips(Image[] pips, int won, Color color)
        {
            if (pips == null) return;
            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] == null) continue;
                pips[i].gameObject.SetActive(i < roundsToWin);
                pips[i].color = i < won ? color : emptyPipColor;
            }
        }

        Graphic Banner => banner != null ? banner : (Graphic)bannerText;

        void ShowBanner(string text, Color color, float duration)
        {
            if (Banner == null) return;
            if (_banner != null) StopCoroutine(_banner);
            _banner = StartCoroutine(BannerRoutine(text, color, duration));
        }

        IEnumerator BannerRoutine(string text, Color color, float duration)
        {
            var shown = Banner;
            if (banner != null) banner.text = text;
            else bannerText.text = text;
            shown.gameObject.SetActive(true);
            var rt = shown.rectTransform;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float n = t / duration;
                // slam in with overshoot, hold, fade
                float pop = n < 0.12f ? Mathf.Lerp(2.2f, 0.9f, n / 0.12f) : n < 0.2f ? Mathf.Lerp(0.9f, 1f, (n - 0.12f) / 0.08f) : 1f;
                rt.localScale = Vector3.one * pop;
                color.a = n < 0.75f ? 1f : 1f - (n - 0.75f) / 0.25f;
                shown.color = color;
                yield return null;
            }
            shown.gameObject.SetActive(false);
            _banner = null;
        }
    }
}
