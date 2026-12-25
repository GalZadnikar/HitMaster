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
        /// <summary>The first lesson: the Tutorial decides what happens; no rank, no rewards, one K.O. wins.</summary>
        Tutorial,
        /// <summary>The Arena mode, four teams of two: BrawlMatch runs all of it, this class only holds still.</summary>
        Brawl,
    }

    /// <summary>
    /// Match flow. 1v1 is best of three: every K.O. is a point, first to 'roundsToWin' (2) wins.
    /// 2v2: each team has 'teamRespawns' (2) respawns. The first two of a team to fall come back, whoever falls after that
    /// stays out, so the fourth K.O. finishes the team.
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
        [Tooltip("The smaller line under the banner: what this K.O. means.")]
        public TMPro.TMP_Text notice;
        [Tooltip("2v2: the word beside the respawns a team has left.")]
        public TMPro.TMP_Text playerLives, enemyLives;
        [Tooltip("Spawns traps and bonus boxes; optional.")]
        public ArenaDirector director;
        [Tooltip("Old setting, no longer used.")]
        [HideInInspector] public float roundRestartDelay = 2.6f;

        [Header("Best of three")]
        [Tooltip("K.O.s needed to win the match (2 = best of three).")]
        public int roundsToWin = 2;
        [Tooltip("Seconds a player has to pick a hero after a K.O. A tap on one brings them back at once; when the time is up they come back as the same one.")]
        public float respawnDelay = 5f;
        [Tooltip("Bots 'pick' too: they are back after a random time between these two (seconds).")]
        public Vector2 botPicks = new Vector2(2.5f, 5f);
        [Tooltip("2v2: a fighter who doesn't come back disappears after this many seconds, so the partner has the island for himself.")]
        public float clearAwayAfter = 1.5f;
        [Tooltip("2v2: how often fighters of a team come back, together. After that they stay out.")]
        public int teamRespawns = 2;
        [Tooltip("Seconds of blinking protection after coming back.")]
        public float respawnInvulnerability = 2f;
        [Tooltip("Seconds between the last K.O. and the result screen.")]
        public float victoryDelay = 2.4f;
        [Tooltip("Chance a bot comes back as a different champion, in matches that don't count (in the others see BotPerson.Next).")]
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

        /// <summary>A fighter this phone controls came back (fighter, position).</summary>
        public event Action<Fighter, Vector3> FighterRespawned;
        /// <summary>Bot / host: the match was decided (player won, player score, enemy score).</summary>
        public event Action<bool, int, int> MatchEnded;
        /// <summary>Test hook: decides the champion a fighter comes back as.</summary>
        [NonSerialized] public Func<Fighter, int> respawnChampionOverride;

        /// <summary>Poison gas that ends a match which takes too long (see MatchGas).</summary>
        public MatchGas Gas => _gas ?? (_gas = new MatchGas(this));
        MatchGas _gas;

        int _playerScore, _enemyScore;
        readonly System.Collections.Generic.Dictionary<Fighter, float> _backAt = new System.Collections.Generic.Dictionary<Fighter, float>();
        readonly System.Collections.Generic.HashSet<Fighter> _out = new System.Collections.Generic.HashSet<Fighter>();

        /// <summary>2v2: this fighter stays down, their team has no respawns left.</summary>
        public bool IsOut(Fighter f) => _out.Contains(f);
        /// <summary>K.O.s that win this match.</summary>
        int Goal => Mode == MatchMode.Tutorial ? 1 : roundsToWin;
        /// <summary>The hero a new player tries in the tutorial.</summary>
        [NonSerialized] public int TutorialHero;
        /// <summary>K.O.s this team has taken in this match.</summary>
        int Fallen(Team team) => team == Team.Player ? _enemyScore : _playerScore;
        /// <summary>2v2: how many more of this team's fighters come back.</summary>
        public int RespawnsLeft(Team team) => Mathf.Max(0, teamRespawns - Fallen(team));

        /// <summary>Seconds until a knocked-out fighter is back, and the same as a part of the whole wait (1..0).</summary>
        public float SecondsDown(Fighter f, out float part)
        {
            float left = _backAt.TryGetValue(f, out float at) ? Mathf.Max(0f, at - Time.unscaledTime) : 0f;
            part = Mathf.Clamp01(left / Mathf.Max(0.1f, respawnDelay));
            return left;
        }

        void ForgetFallen()
        {
            _backAt.Clear();
            _out.Clear();
        }
        bool _resultPlayerWon;
        Coroutine _banner;

        void Awake()
        {
            Fighter.HoldFire = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void OnEnable()
        {
            if (court) { court.ally.Died += OnDied; court.rival.Died += OnDied; }
            player.Died += OnDied;
            enemy.Died += OnDied;
            if (director != null) director.HazardAppeared += OnHazard;
        }

        void Start()
        {
            player.opponent = enemy;
            enemy.opponent = player;
            if (Banner != null) Banner.gameObject.SetActive(false);
            if (Champions.Count > 0)
            {
                player.SetChampion(Skins.Mine);
                enemy.SetChampion(Mathf.Min(1, Champions.Count - 1));
            }
            if (Mode == MatchMode.None) StopMatch();
        }

        void OnDisable()
        {
            if (court) { court.ally.Died -= OnDied; court.rival.Died -= OnDied; }
            if (player != null) player.Died -= OnDied;
            if (enemy != null) enemy.Died -= OnDied;
            if (director != null) director.HazardAppeared -= OnHazard;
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
            bool lesson = mode == MatchMode.Tutorial;
            bool bots = mode == MatchMode.Bot || mode == MatchMode.TeamBots || lesson;
            int hero = lesson ? TutorialHero : Champions.Selected;
            Teams = court != null && (mode == MatchMode.TeamBots || teams);
            if (court) court.Close(this);
            if (bots && Arena.Instance != null &&
                Arena.Instance.TryGetComponent<StageSelector>(out var stages))
            {
                if (lesson) stages.Apply(0);
                else stages.BeginMatch(Teams);
            }
            MatchId++;
            _playerScore = _enemyScore = 0;
            _gaveUp = false;
            ForgetFallen();

            bool online = mode == MatchMode.Host || mode == MatchMode.Client;
            enemy.isRemote = online;
            enemy.extraWindup = player.extraWindup = 0f; // a bot sets its own (EnemyAI.tell)
            if (enemyAI != null) enemyAI.enabled = bots;
            if (playerController != null) playerController.enabled = true;
            SetGameUi(true);
            if (victory != null) victory.Hide();
            if (respawnPicker != null) respawnPicker.Hide();
            if (GameFeel.Instance != null) GameFeel.Instance.ResetTime();

            ClearArena();
            LastReward = default;
            // the player's own hero and boosts; every bot is somebody with a skill, a style and a level of its own
            if (bots) InviteBots(hero);
            var foe = Ranked && enemyAI != null ? enemyAI.person : null;
            int foeLook = enemyChampion >= 0 ? enemyChampion : foe != null ? foe.LookOf(foe.First()) : Skins.ForBot(Champions.RandomForBot());
            SetPower(player, hero);
            SetPower(enemy, Skins.HeroIn(foeLook));
            if (court)
            {
                SetPower(court.ally, 0);
                SetPower(court.rival, 0);
            }
            if (Champions.Count > 0)
            {
                player.SetChampion(Skins.Worn(hero));
                enemy.SetChampion(foeLook);
            }
            ResetFighters();
            ResetUltis();
            if (Teams) court.Open(this, online);
            else if (court) court.red.text = TeamCourt.Foe; // the intro knows his name
            UpdateScore();
            if (GameFeel.Instance) GameFeel.Instance.ClearStreak();
            if (stats != null) stats.ResetAll();
            if (enemyAI != null && bots) enemyAI.ResetTimers();
            MatchLive = false;
            Starting = !lesson && intro != null && intro.isActiveAndEnabled;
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
            StartCoroutine(intro.Play(() => SetGameUi(true), () => { walk = true; Fighter.HoldFire = true; if (Ranked && EmoteChat.Instance != null) EmoteChat.Instance.BotsGreet(); }, () => done = true));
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

        void Update()
        {
            // (the Arena mode has its own gas in every fight, the first lesson has none)
            if (_gas != null) _gas.Tick(MatchLive && Mode != MatchMode.Brawl && Mode != MatchMode.Tutorial ? Time.deltaTime : 0f);
        }

        /// <summary>A big word in the middle of the screen with a line under it, for whoever has something to say about this match (the gas).</summary>
        public void Say(string text, Color color, float seconds, string under = null) { if (MatchLive) ShowBanner(text, color, seconds, under); }

        void BeginFight()
        {
            Fighter.HoldFire = false;
            MatchLive = true;
            if (Mode == MatchMode.Tutorial) return; // it brings its own boxes and traps, and says when the fight begins
            Gas.Begin();
            if (director != null && Mode != MatchMode.Client) director.BeginRound();
            // the event's rule in one line, until the player has seen it a few times
            if (Arena.Instance != null && Arena.Instance.Warps && GameEvent.TakeTip()) ShowBanner("FIGHT!", Color.white, 2.8f, "THROW BACKWARDS TO HIT FROM BEHIND");
            // how a match is won, in the first two of a new player
            else if (Ranked && PlayerProfile.Matches < 2) ShowBanner("FIGHT!", Color.white, 2.4f, Teams ? "LAST TEAM STANDING WINS" : "FIRST TO " + roundsToWin + " K.O.s WINS");
            else ShowBanner("FIGHT!", Color.white, 0.9f);
        }

        /// <summary>The Arena mode takes over. It has its own fights, score and screens (BrawlMatch); StopMatch ends it like any other match.</summary>
        public void BeginBrawl()
        {
            BookRank(false);
            Ranked = false;
            StopAllCoroutines();
            _banner = null;
            if (court) court.Close(this);
            Mode = MatchMode.Brawl;
            Teams = false;
            MatchLive = Starting = false;
            MatchId++;
            _playerScore = _enemyScore = 0;
            _gaveUp = false;
            LastReward = default;
            ForgetFallen();
            ClearArena();
            enemy.isRemote = false;
            enemy.extraWindup = player.extraWindup = 0f;
            if (enemyAI != null) enemyAI.enabled = false;
            if (playerController != null) playerController.enabled = true;
            if (Banner != null) Banner.gameObject.SetActive(false);
            if (notice != null) notice.gameObject.SetActive(false);
            if (victory != null) victory.Hide();
            if (respawnPicker != null) respawnPicker.Hide();
            if (GameFeel.Instance != null) { GameFeel.Instance.ResetTime(); GameFeel.Instance.ClearStreak(); }
            if (stats != null) stats.ResetAll();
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
            ForgetFallen();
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
            if (notice != null) notice.gameObject.SetActive(false);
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
            if (_gas != null) _gas.Clear();
            if (director != null)
            {
                director.StopRound();
                director.Clear();
            }
            for (int i = Projectile.Active.Count - 1; i >= 0; i--) Projectile.Active[i].Despawn();
            FirePatch.ClearAll();
            BlackHole.ClearAll();
            if (WarpCourt.Instance != null) WarpCourt.Instance.Clear();
        }

        void ResetFighters()
        {
            player.ResetForRound(playerSpawn != null ? playerSpawn.position : Arena.Instance.ZoneCenter(Team.Player));
            enemy.ResetForRound(enemySpawn != null ? enemySpawn.position : Arena.Instance.ZoneCenter(Team.Enemy));
        }

        /// <summary>
        /// Who the bots of this match are. In a match that counts each is somebody (BotPeople): about as good as the player's rank asks
        /// for, with the heroes, levels and skins one has by then. Everywhere else they are just bots.
        /// </summary>
        void InviteBots(int hero)
        {
            var seats = new[] { enemy, court ? court.ally : null, court ? court.rival : null };
            var people = Ranked ? BotPeople.Invite(Teams ? 3 : 1, RankBefore, PlayerProfile.Level(hero), Arena.Instance != null && Arena.Instance.Warps) : new BotPerson[0];
            for (int i = 0; i < seats.Length; i++)
                if (seats[i] != null && seats[i].TryGetComponent<EnemyAI>(out var bot)) bot.Meet(i < people.Length ? people[i] : null, PlayerRank.BotSkill);
        }

        /// <summary>The name of whoever plays this fighter, null when it has none to show.</summary>
        public static string NameOf(Fighter f) => f != null && f.TryGetComponent<EnemyAI>(out var bot) && bot.person != null ? bot.person.name : null;

        /// <summary>The bots hear how it stands.</summary>
        void TellBots()
        {
            foreach (var f in Fighter.All)
                if (f != player && f.TryGetComponent<EnemyAI>(out var bot))
                    if (f.team == Team.Player) bot.Score(_playerScore, _enemyScore);
                    else bot.Score(_enemyScore, _playerScore);
        }

        /// <summary>
        /// Level and boosts for a fighter about to take a champion. Matches that count (against bots for now) use what the player
        /// has and what the bot was given. Matches with friends are even: level 1 for everyone, with all boost steps open.
        /// </summary>
        internal void SetPower(Fighter f, int champion)
        {
            if (f == null) return;
            var with = Loadout.Basic; // the tutorial: nothing extra
            if (Ranked)
            {
                if (f == player) with = PlayerProfile.LoadoutOf(champion);
                else if (f.TryGetComponent<EnemyAI>(out var bot) && bot.person != null) with = bot.person.LoadoutOf(champion);
                else with = new Loadout { level = bot != null ? bot.level : 1, picks = Boosts.RandomPicks(), boxes = BoxBonuses.RandomCode() };
            }
            else if (Mode != MatchMode.Tutorial)
            {
                var own = f == player ? PlayerProfile.LoadoutOf(champion) : f.loadout;
                with = Loadout.Friendly(own.Seconds, own.boxes);
            }
            f.loadout = with;
            f.ultiUnlocked = with.HasUlti;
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
            TellBots();

            if (_playerScore >= Goal || _enemyScore >= Goal)
            {
                EndMatch(playerScored);
                return;
            }
            bool back = !Teams || Fallen(loser.team) <= teamRespawns;
            if (back) _backAt[loser] = Time.unscaledTime + respawnDelay;
            else _out.Add(loser);
            ShowBanner(playerScored ? "K.O.!" : loser == player && !back ? "OUT!" : "OUCH!", playerScored ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.3f), 2f, Meaning(loser, back), loser == player && back);
            if (!back) StartCoroutine(ClearAway(loser));
            // each phone brings back the fighter it controls
            if (back && !loser.isRemote) StartCoroutine(RespawnRoutine(loser));
            else if (!back && loser == player && controlsRoot != null) controlsRoot.SetActive(false); // watches the rest
        }

        /// <summary>What a K.O. that does not end the match means, in a few words.</summary>
        string Meaning(Fighter loser, bool back)
        {
            bool foe = loser.team == Team.Enemy;
            if (!Teams)
            {
                int need = roundsToWin - (foe ? _playerScore : _enemyScore);
                return foe ? (need == 1 ? "ONE MORE K.O. TO WIN" : need + " MORE K.O.s TO WIN") : need == 1 ? "LAST CHANCE!" : "GET BACK IN THERE!";
            }
            int left = RespawnsLeft(loser.team);
            if (back) return (foe ? "THEY HAVE " : "YOUR TEAM HAS ") + (left == 0 ? "NO RESPAWNS LEFT" : left + (left == 1 ? " RESPAWN LEFT" : " RESPAWNS LEFT"));
            return foe ? "ONE MORE K.O. TO WIN" : loser == player ? "YOUR TEAMMATE FIGHTS ON" : "YOU ARE THE LAST ONE!";
        }

        /// <summary>Whoever is out for good doesn't lie in the way: the body is gone soon after the fall.</summary>
        IEnumerator ClearAway(Fighter f)
        {
            float until = Time.unscaledTime + clearAwayAfter;
            while (Time.unscaledTime < until) yield return null;
            if (!MatchLive || f.IsAlive || !_out.Contains(f)) yield break;
            if (GameFeel.Instance != null) GameFeel.Instance.PlayItemSpawn(f.transform.position);
            f.Vanish();
        }

        IEnumerator RespawnRoutine(Fighter f)
        {
            bool human = f == player && playerController != null && playerController.enabled;
            if (human)
            {
                if (controlsRoot != null) controlsRoot.SetActive(false);
                if (respawnPicker != null) respawnPicker.Show(respawnDelay, f.ChampionIndex);
            }

            // READY ends the wait; bots take a moment to 'choose' as well
            float until = Time.unscaledTime + (human ? respawnDelay : Random.Range(botPicks.x, botPicks.y));
            while (Time.unscaledTime < until && !(human && respawnPicker != null && respawnPicker.Decided)) yield return null;

            if (human)
            {
                if (respawnPicker != null) respawnPicker.Hide();
                if (controlsRoot != null && MatchLive) controlsRoot.SetActive(true);
                if (MatchLive) HideBanner(); // back in the fight sooner than the big word would be gone
            }
            if (!MatchLive) yield break;

            int champion = f.ChampionIndex;
            var bot = !human && f.TryGetComponent<EnemyAI>(out var brain) && brain.enabled ? brain : null;
            var person = bot != null ? bot.person : null;
            if (respawnChampionOverride != null) champion = respawnChampionOverride(f);
            else if (human && respawnPicker != null) champion = respawnPicker.Choice;
            else if (person != null) champion = person.Next(champion, bot.Serious);
            else if (bot != null && Champions.Count > 1 && Random.value < botSwitchChance) champion = Champions.RandomForBot();
            if (f == player) Champions.Selected = champion;
            int look = f == player ? Skins.Worn(champion) : champion == f.ChampionIndex ? f.Look : person != null ? person.LookOf(champion) : Skins.ForBot(champion);

            Vector3 position = FindRespawnSpot(f.team);
            SetPower(f, champion);
            f.Respawn(position, look, respawnInvulnerability);
            FighterRespawned?.Invoke(f, position);
            if (bot != null) bot.ResetTimers();
        }

        /// <summary>A fighter another phone controls came back (position already in this phone's world).</summary>
        public void ApplyRemoteRespawn(Fighter f, Vector3 position, int champion, int seconds, int boxes)
        {
            if (!InMatch || f == null) return;
            f.loadout = Loadout.Friendly(seconds, boxes);
            _out.Remove(f); // two fell at the same moment and the phones counted them in a different order: the owner decides
            f.Respawn(position, champion, respawnInvulnerability);
        }

        /// <summary>
        /// Online 2v2, host: a friend left, so a bot plays their fighter from now on (brought back here if it is down).
        /// </summary>
        public void TakeOverAsBot(Fighter f)
        {
            if (f == null || f == player) return;
            f.isRemote = false;
            if (f.TryGetComponent<EnemyAI>(out var ai))
            {
                ai.enabled = MatchLive || Starting;
                ai.ResetTimers();
            }
            if (!MatchLive || f.IsAlive || _out.Contains(f)) return;
            _backAt[f] = Time.unscaledTime + respawnDelay;
            StartCoroutine(RespawnRoutine(f));
        }

        Vector3 FindRespawnSpot(Team team)
        {
            var arena = Arena.Instance;
            if (arena == null) return team == Team.Player ? playerSpawn.position : enemySpawn.position;
            // (with poison gas over the arena: in what is still free of it)
            for (int i = 0; i < 20; i++)
            {
                Vector3 p = BrawlGas.Free(arena.RandomPointInZone(team), 1f);
                if (IsSafe(p, team)) return p;
            }
            return BrawlGas.Free(arena.ZoneCenter(team), 1f);
        }

        static bool IsSafe(Vector3 p, Team team)
        {
            foreach (var f in Fighter.All)
                if (f.team == team && f.IsAlive && Flat(f.transform.position - p) < 2.5f) return false;
            foreach (var t in Trap.All)
                if (Flat(t.transform.position - p) < t.radius + 1.3f) return false;
            foreach (var b in BonusBox.All)
                if (Flat(b.transform.position - p) < b.radius + 1f) return false;
            foreach (var b in BonusBox.Incoming)
                if (Flat(b.transform.position - p) < b.radius + 1.2f) return false;
            if (BlackHole.Around(p, team, 0.6f) != null) return false;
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
            RankDelta = PlayerRank.Apply(playerWon, Teams);
            return true;
        }

        /// <summary>Debug panel: the match is decided now (not online: there the host decides).</summary>
        public void DecideNow(bool playerWon)
        {
            if (!MatchLive || Mode == MatchMode.Host || Mode == MatchMode.Client || Mode == MatchMode.Tutorial) return;
            if (playerWon) _playerScore = Goal; else _enemyScore = Goal;
            UpdateScore();
            EndMatch(playerWon);
        }

        bool _gaveUp;

        /// <summary>The player of this phone gives up: a loss, at once. It books the trophies but pays nothing. (A joined phone asks the host.)</summary>
        public void Surrender()
        {
            if (!MatchLive || Mode == MatchMode.Client || Mode == MatchMode.Tutorial) return;
            _gaveUp = true;
            _enemyScore = Goal;
            UpdateScore();
            EndMatch(false);
        }

        /// <summary>Host: the friend on the other phone gave up.</summary>
        public void FriendGaveUp()
        {
            if (!MatchLive || Mode != MatchMode.Host || Teams) return;
            _playerScore = Goal;
            UpdateScore();
            EndMatch(true, "THEY GAVE UP");
        }

        /// <summary>Debug panel: another hero (or the same one in another skin) right where the fighter stands.</summary>
        public void ChangeHero(Fighter f, int hero)
        {
            SetPower(f, Skins.HeroIn(hero));
            f.SetChampion(hero);
        }

        int _hazardTold = -1;

        /// <summary>The first time in a match the arena joins in, a banner says what it does. Old spikes only once, to a new player.</summary>
        void OnHazard(HazardKind kind)
        {
            if (!MatchLive || _hazardTold == MatchId) return;
            if (kind == HazardKind.Spikes && !((Mode == MatchMode.Bot || Mode == MatchMode.TeamBots) && PlayerProfile.TakeTrapTip())) return;
            _hazardTold = MatchId;
            ShowBanner(Hazards.Title(kind), Hazards.Tint(kind), 2f, Hazards.Line(kind));
        }

        void EndMatch(bool playerWon, string under = null)
        {
            // a finished match that counts also pays coins, XP and pack progress, win or lose (leaving early pays nothing)
            if (BookRank(playerWon) && !_gaveUp) LastReward = PlayerProfile.GrantMatch(playerWon, stats, Teams, player.ChampionIndex, Arena.Instance != null && Arena.Instance.Warps);
            MatchLive = false;
            _resultPlayerWon = playerWon;
            if (_gas != null) _gas.End();
            // what the loser still has in the air doesn't hit the winner any more
            for (int i = Projectile.Active.Count - 1; i >= 0; i--)
                if (Projectile.Active[i].Owner != null && (Projectile.Active[i].Owner.team == Team.Player) != playerWon) Projectile.Active[i].Despawn();
            if (director != null) director.StopRound();
            if (respawnPicker != null) respawnPicker.Hide();
            if (Teams) court.Finish(this,playerWon);
            else (playerWon ? player : enemy).Celebrate();
            float show = _gaveUp ? victoryDelay * 0.55f : victoryDelay;
            ShowBanner(playerWon ? "VICTORY!" : _gaveUp ? "SURRENDER" : "DEFEAT", playerWon ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.3f), show, under);
            if (Mode != MatchMode.Client) MatchEnded?.Invoke(playerWon, _playerScore, _enemyScore);
            if (Ranked && !_gaveUp && EmoteChat.Instance != null) EmoteChat.Instance.BotsGoodbye(playerWon);
            StartCoroutine(VictoryRoutine(show));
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

        IEnumerator VictoryRoutine(float delay)
        {
            float until = Time.unscaledTime + delay;
            while (Time.unscaledTime < until) yield return null;

            if (controlsRoot != null) controlsRoot.SetActive(false);
            if (playerController != null) playerController.enabled = false;
            if (enemyAI != null) enemyAI.enabled = false;
            player.controlLocked = enemy.controlLocked = true;
            for (int i = Projectile.Active.Count - 1; i >= 0; i--) Projectile.Active[i].Despawn();
            BlackHole.ClearAll();
            if (Mode == MatchMode.Tutorial) yield break; // it goes on to the name and the first hero
            if (victory != null && victory.view != null) victory.view.Called(Teams ? NameOf(court.ally) : null, NameOf(enemy), Teams ? NameOf(court.rival) : null);
            if (victory != null) victory.Show(_resultPlayerWon, _playerScore, _enemyScore, stats, player.Champion, enemy.Champion, Teams ? court : null, Ranked, RankBefore, RankDelta, LastReward);
        }

        // ------------------------------------------------------------------ presentation

        void UpdateScore()
        {
            // a duel counts K.O.s up, 2v2 counts each team's respawns down
            SetPips(playerPips, Teams ? RespawnsLeft(Team.Player) : _playerScore, Teams ? teamRespawns : Goal, playerPipColor);
            SetPips(enemyPips, Teams ? RespawnsLeft(Team.Enemy) : _enemyScore, Teams ? teamRespawns : Goal, enemyPipColor);
            SetLives(playerLives, Team.Player);
            SetLives(enemyLives, Team.Enemy);
        }

        void SetLives(TMPro.TMP_Text text, Team team)
        {
            if (text == null) return;
            text.gameObject.SetActive(Teams);
            bool none = RespawnsLeft(team) == 0;
            text.text = none ? "LAST STAND" : "RESPAWNS";
            text.color = none ? new Color(1f, 0.84f, 0.23f) : Color.white;
        }

        void SetPips(Image[] pips, int won, int all, Color color)
        {
            if (pips == null) return;
            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] == null) continue;
                pips[i].gameObject.SetActive(i < all);
                pips[i].color = i < won ? color : emptyPipColor;
            }
        }

        Graphic Banner => banner != null ? banner : (Graphic)bannerText;

        /// <summary>Over the hero picker, in what is left of the screen below the health bars.</summary>
        Vector2 Lifted(RectTransform rt, Vector2 home)
        {
            const float pickerTop = 1200f, hud = 210f;
            float height = ((RectTransform)rt.parent).rect.height;
            float middle = Mathf.Max(pickerTop + 175f, (pickerTop + height - hud) * 0.5f + 40f);
            return new Vector2(home.x, middle - height * 0.5f);
        }

        /// <summary>'under' = the smaller line below it. 'picking' = the hero picker opens now and covers the lower half.</summary>
        void ShowBanner(string text, Color color, float duration, string under = null, bool picking = false)
        {
            if (Banner == null) return;
            if (_banner != null) StopCoroutine(_banner);
            picking |= respawnPicker != null && respawnPicker.root != null && respawnPicker.root.activeSelf;
            _banner = StartCoroutine(BannerRoutine(text, color, duration, under, picking));
        }

        void HideBanner()
        {
            if (_banner == null) return;
            StopCoroutine(_banner);
            _banner = null;
            if (Banner != null) Banner.gameObject.SetActive(false);
            if (notice != null) notice.gameObject.SetActive(false);
        }

        Vector2 _bannerHome;
        float _noticeGap;

        IEnumerator BannerRoutine(string text, Color color, float duration, string under, bool lifted)
        {
            var shown = Banner;
            if (banner != null) banner.text = text;
            else bannerText.text = text;
            shown.gameObject.SetActive(true);
            var rt = shown.rectTransform;
            if (_bannerHome == Vector2.zero)
            {
                _bannerHome = rt.anchoredPosition;
                if (notice != null) _noticeGap = notice.rectTransform.anchoredPosition.y - _bannerHome.y;
            }
            rt.anchoredPosition = lifted ? Lifted(rt, _bannerHome) : _bannerHome;
            if (notice != null)
            {
                notice.rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(0f, _noticeGap);
                notice.gameObject.SetActive(!string.IsNullOrEmpty(under));
                notice.text = under ?? "";
            }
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
                if (notice != null)
                {
                    // a beat after the big word
                    float late = Mathf.Clamp01((t - 0.28f) / 0.2f);
                    notice.rectTransform.localScale = Vector3.one * (late <= 0f ? 0.001f : Mathf.Lerp(1.7f, 1f, late * late));
                    notice.alpha = Mathf.Min(late, color.a);
                }
                yield return null;
            }
            shown.gameObject.SetActive(false);
            if (notice != null) notice.gameObject.SetActive(false);
            _banner = null;
        }
    }
}
