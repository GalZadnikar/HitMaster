using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// What happens between PLAY and FIGHT!, in three versions to compare:
    ///   A  versus cards: both teams on cards with rank, power and a loading bar each, the arena's picture between them.
    ///   B  hero drop: the arena is already there, everyone loads and drops onto their spot, then the countdown.
    ///   C  both: the cards while loading, then they open and the heroes drop onto the arena. Everyone can already move,
    ///      nobody can attack until the countdown ends.
    /// All phones in one match show the same version (the host picks it), because they don't all take equally long.
    /// One to four players a side. Loading is played, not real, until Progress is set (see there).
    /// The parts are built by HitMaster > Build Match Screens and found by name.
    /// </summary>
    public class MatchIntro : UiView
    {
        public enum Test
        {
            /// <summary>A, B, C, A...: for looking at all of them.</summary>
            TakeTurns,
            /// <summary>Every player always gets the same one, a third of them each: for the real test.</summary>
            SplitPlayers,
            OnlyA,
            OnlyB,
            OnlyC,
        }

        public const float LoadTime = 3.4f, CountTime = 1.8f;
        /// <summary>The gates take this long to close and to open; version C's heroes land within DropTime.</summary>
        const float GateTime = 0.28f, OpenTime = 0.32f, DropTime = 1.3f;

        public Test test = Test.OnlyC;
        [Tooltip("Version C: seconds to find a good place before attacks are allowed. The same on every phone.")]
        [Range(2, 5)] public int moveTime = 3;
        public MatchManager match;
        public NetSession net;
        public StageSelector stages;
        [Tooltip("Camera of versions B and C, gliding into the match view.")]
        public GameObject introCamera;
        [Tooltip("The match camera.")]
        public Transform matchCamera;
        public Sprite allyCard, enemyCard;
        [Tooltip("The word BOT on the loading cards in matches that count. Off = the opponents look like players. With friends it always shows, so nobody takes a bot for a friend.")]
        public bool botSign;

        /// <summary>The version shown last ('A', 'B' or 'C'), to send along with analytics.</summary>
        public static char Shown { get; private set; } = '-';
        /// <summary>Set this once loading is real: how far a seat (NetSession.Seats order) is, 0..1.</summary>
        [NonSerialized] public Func<int, float> Progress;
        /// <summary>The screen is closed over whatever was there, waiting for the match to begin.</summary>
        public bool Closed { get; private set; }

        const string TurnKey = "hm.introTurn", GroupKey = "hm.introGroup3";

        static readonly string[] BotNames = { "ZIPPY", "NUGGET", "TOFU", "MOMO", "PICKLES", "WAFFLES", "BISCUIT", "TURBO", "NOODLE", "PEPPER" };

        class Player
        {
            public string name, flag;
            public int seat, champion, level, trophies;
            public bool you, bot, myTeam;
            public Fighter fighter;
            public RectTransform card, tag;
            public float speed, shown, dropAt;
            public bool landed;
            public Vector3 rest;
        }

        readonly List<Player> _players = new List<Player>();
        readonly List<GameObject> _made = new List<GameObject>();
        Camera _view;
        char _next;

        void Awake() => Hide();

        /// <summary>Everything off, fighters back on the ground (also when a match is left half-way).</summary>
        public void Hide()
        {
            foreach (var p in _players)
                if (p.fighter != null && p.fighter.visual != null) p.fighter.visual.localPosition = p.rest;
            _players.Clear();
            foreach (var go in _made) Destroy(go);
            _made.Clear();
            Show("Cards", false);
            Show("Drop", false);
            Show("Curtain", false);
            Show("Count", false);
            Show("Ready", false);
            if (introCamera != null) introCamera.SetActive(false);
            StopAllCoroutines();
            Closed = false;
            Fighter.HoldFire = false;
            TwinStickInput.AttackHidden = false;
        }

        /// <summary>The version the next match will show. The host asks for it and sends it along.</summary>
        public char Decide() => _next == '\0' ? _next = Choose() : _next;
        /// <summary>A joined phone shows what the host decided.</summary>
        public void Decide(char version) => _next = version >= 'A' && version <= 'C' ? version : 'A';

        /// <summary>
        /// Covers the resting menu (or result) and then calls 'closed', which starts the match behind it. So nothing moves
        /// in sight between PLAY and the loading screen.
        /// </summary>
        public void Close(Action closed)
        {
            Hide();
            StartCoroutine(Closing(closed));
        }

        IEnumerator Closing(Action closed)
        {
            bool cards = Decide() != 'B';
            if (cards) ShowGates();
            else Show("Curtain", true);
            float half = Half;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / GateTime)
            {
                if (cards) SetGates((1f - t * t) * half);
                else Tint("Curtain", new Color(0.05f, 0.09f, 0.32f, t));
                yield return null;
            }
            if (cards) SetGates(0f);
            else Tint("Curtain", new Color(0.05f, 0.09f, 0.32f, 1f));
            Haptics.Play(HapticKind.Medium);
            yield return null;
            Closed = true;
            closed?.Invoke();
        }

        float Half => ((RectTransform)transform).rect.height * 0.5f + 60f;

        void ShowGates()
        {
            Show("Cards/Card", false);
            Show("Cards/Vs", false);
            Show("Cards/Stage", false);
            SetGates(Half);
            Show("Cards", true);
        }

        void SetGates(float away)
        {
            R("Cards/Theirs").anchoredPosition = new Vector2(0f, away);
            R("Cards/Mine").anchoredPosition = new Vector2(0f, -away);
        }

        /// <summary>The next camera is there at once instead of gliding over from the last one.</summary>
        IEnumerator CutCamera()
        {
            if (_view == null) _view = Camera.main;
            var brain = _view != null ? _view.GetComponent<Unity.Cinemachine.CinemachineBrain>() : null;
            for (int i = 0; i < 3 && brain != null; i++)
            {
                brain.ActiveBlend = null;
                yield return null;
            }
        }

        char Choose()
        {
            switch (test)
            {
                case Test.OnlyA: return 'A';
                case Test.OnlyB: return 'B';
                case Test.OnlyC: return 'C';
                case Test.SplitPlayers:
                    if (!PlayerPrefs.HasKey(GroupKey)) PlayerPrefs.SetInt(GroupKey, Random.Range(0, 3));
                    return (char)('A' + Mathf.Clamp(PlayerPrefs.GetInt(GroupKey), 0, 2));
                default:
                    int turn = Mathf.Clamp(PlayerPrefs.GetInt(TurnKey, 0), 0, 2);
                    PlayerPrefs.SetInt(TurnKey, (turn + 1) % 3);
                    return (char)('A' + turn);
            }
        }

        /// <summary>'showGame' brings in the health bars, 'move' (version C only) lets everyone walk, 'done' starts the fight.</summary>
        public IEnumerator Play(Action showGame, Action move, Action done)
        {
            Hide();
            TwinStickInput.AttackHidden = true; // the attack buttons pop up at FIGHT!
            float start = Time.unscaledTime;
            Shown = Decide();
            _next = '\0';
            if (Shown == 'B')
            {
                Show("Curtain", true);
                Tint("Curtain", new Color(0.05f, 0.09f, 0.32f, 1f));
            }
            else
            {
                ShowGates();
                SetGates(0f);
            }
            yield return null; // the network session names the players right after the match was started
            FillPlayers();
            if (Shown == 'A')
            {
                yield return VersusCards(start, null);
                showGame?.Invoke();
                yield return Countdown(start + LoadTime);
            }
            else if (Shown == 'B')
            {
                yield return HeroDrop(start, LoadTime, true, null);
                showGame?.Invoke();
                yield return Countdown(start + LoadTime);
            }
            else
            {
                float open = start + LoadTime - OpenTime;
                yield return VersusCards(start, () => StartCoroutine(HeroDrop(open, DropTime, false, () => { showGame?.Invoke(); move?.Invoke(); })));
                yield return GetReady(open + DropTime);
            }
            Hide();
            done?.Invoke();
        }

        void FillPlayers()
        {
            _players.Clear();
            var seats = net != null && net.InMatch ? net.Seats() : null;
            if (seats != null && seats.Count > 0)
            {
                for (int i = 0; i < seats.Count; i++) Add(seats[i].name, i, seats[i].champion, seats[i].you, seats[i].bot, seats[i].myTeam, seats[i].fighter, seats[i].flag, seats[i].trophies, seats[i].level);
            }
            else
            {
                var court = match.Teams ? match.court : null;
                Add(PlayerProfile.Name, 0, match.player.Look, true, false, true, match.player, PlayerProfile.Flag, match.RankBefore);
                if (court) Add("", 1, court.ally.Look, false, true, true, court.ally);
                Add("", 2, match.enemy.Look, false, true, false, match.enemy);
                if (court) Add("", 3, court.rival.Look, false, true, false, court.rival);
            }
            // you first in your own team
            _players.Sort((a, b) => a.myTeam != b.myTeam ? (a.myTeam ? -1 : 1) : a.you != b.you ? (a.you ? -1 : 1) : a.seat.CompareTo(b.seat));
            int name = Random.Range(0, BotNames.Length);
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p.bot)
                {
                    // in a match that counts each of them is somebody (BotPeople)
                    var who = match.Ranked && p.fighter != null && p.fighter.TryGetComponent<EnemyAI>(out var bot) ? bot.person : null;
                    p.name = who != null ? who.name : BotNames[(name + i) % BotNames.Length];
                    p.flag = who != null ? who.flag : "";
                    p.trophies = who != null ? who.trophies : Mathf.Max(0, match.RankBefore + Random.Range(-4, 5) * 10);
                }
                p.speed = p.you ? Random.Range(1.25f, 1.6f) : Random.Range(1.02f, 1.6f);
                if (p.fighter != null && p.fighter.visual != null) p.rest = p.fighter.visual.localPosition;
                if (!p.myTeam && !match.Teams && match.court != null && p.name.Length > 0) match.court.red.text = Short(p.name, 14); // over his bar
            }
        }

        void Add(string name, int seat, int champion, bool you, bool bot, bool myTeam, Fighter fighter, string flag = "", int trophies = 0, int level = 0)
        {
            _players.Add(new Player
            {
                name = (name ?? "").ToUpperInvariant(), seat = seat, champion = Mathf.Max(0, champion), you = you, bot = bot, myTeam = myTeam, fighter = fighter,
                level = level > 0 ? level : fighter != null ? fighter.powerLevel : 1, flag = flag ?? "", trophies = trophies,
            });
        }

        int CountOf(bool myTeam)
        {
            int n = 0;
            foreach (var p in _players) if (p.myTeam == myTeam) n++;
            return n;
        }

        /// <summary>How far a player has loaded. 't' runs 0..1 over the loading time.</summary>
        float Load(Player p, float t)
        {
            float to = Progress != null ? Progress(p.seat) : Mathf.Clamp01(t * p.speed + 0.07f * Mathf.Sin(t * 17f + p.seat * 2.3f) * (1f - Mathf.Clamp01(t * p.speed)));
            if (t >= 1f) to = 1f;
            p.shown = Mathf.Max(p.shown, to);
            return p.shown;
        }

        string StageName => stages != null && stages.stages != null && stages.Current < stages.stages.Length ? stages.stages[stages.Current].title.ToUpperInvariant() : "";
        string ModeName => (match.Teams ? "CREW BATTLE  2v2" : stages != null && stages.InEvent ? GameEvent.Name + "  1v1" : "QUICK DUEL  1v1") + "  \u00b7  " + (match.Teams ? match.teamRespawns + " RESPAWNS PER TEAM" : match.Ranked ? "FIRST TO " + match.roundsToWin + " K.O.s" : "FRIENDLY, EVEN POWER");

        // ------------------------------------------------------------------ A and C: versus cards

        /// <summary>'opening' is called when the gates begin to open.</summary>
        IEnumerator VersusCards(float start, Action opening)
        {
            var preview = stages != null ? stages.stages[stages.Current].preview : null;
            Pic("Cards/Stage/Window/Picture", preview);
            Txt("Cards/Stage/Name", StageName);
            Txt("Cards/Stage/Mode", ModeName);
            Show("Cards/Card", false);
            Show("Cards/Stage", true);
            foreach (bool mine in new[] { true, false })
            {
                int n = CountOf(mine), i = 0;
                var row = R("Cards/" + (mine ? "Mine" : "Theirs") + "/Row");
                float gap = n > 2 ? 10f : 28f, width = Mathf.Min(440f, (1040f - gap * (n - 1)) / Mathf.Max(1, n));
                // as big as the half allows beside the arena's picture
                float room = ((RectTransform)transform).rect.height * 0.5f - 200f - 120f;
                row.localScale = Vector3.one * Mathf.Min(n == 1 ? 1.14f : n == 2 ? 1.08f : 1f, room / (n > 2 ? 560f : 620f));
                foreach (var p in _players)
                {
                    if (p.myTeam != mine) continue;
                    p.card = Copy("Cards/Card", row);
                    p.card.sizeDelta = new Vector2(width, n > 2 ? 560f : 620f);
                    p.card.anchoredPosition = new Vector2((i++ - (n - 1) * 0.5f) * (width + gap), 0f);
                    Dress(p, n > 2);
                }
            }
            var band = R("Cards/Stage");
            var versus = R("Cards/Vs");
            bool hit = false;
            float half = Half;
            while (true)
            {
                float t = Time.unscaledTime - start;
                // the two halves are closed already; they wait for everyone, and open like a gate
                float open = Mathf.Pow(Mathf.Clamp01((t - (LoadTime - OpenTime)) / OpenTime), 2f);
                if (open > 0f && opening != null)
                {
                    opening();
                    opening = null;
                }
                SetGates(open * half);
                band.localScale = new Vector3(1f, Mathf.Clamp01(Ease((t - 0.05f) / 0.25f) - open * 1.4f), 1f);
                float slam = Mathf.Clamp01((t - 0.45f) / 0.16f);
                versus.gameObject.SetActive(slam > 0f && open <= 0f);
                versus.localScale = Vector3.one * Mathf.Lerp(3.2f, 1f, slam * slam);
                if (slam >= 1f && !hit)
                {
                    hit = true;
                    Haptics.Play(HapticKind.Medium);
                }
                float shake = hit ? Mathf.Max(0f, 1f - (t - 0.61f) / 0.25f) : 0f;
                versus.anchoredPosition = new Vector2(Mathf.Sin(t * 90f), Mathf.Cos(t * 77f)) * (shake * 14f) + Vector2.up * 26f;
                for (int i = 0; i < _players.Count; i++)
                {
                    var p = _players[i];
                    p.card.localScale = Vector3.one * Mathf.Max(0.01f, Pop((t - 0.1f - i * 0.06f) / 0.3f));
                    PaintLoad(p.card, Load(p, Mathf.Clamp01((t - 0.55f) / (LoadTime - 1.15f))));
                }
                if (t >= LoadTime) break;
                yield return null;
            }
            Show("Cards", false);
        }

        void Dress(Player p, bool small)
        {
            var def = Skins.Dress(p.champion);
            var card = p.card;
            card.GetComponent<Image>().sprite = p.myTeam ? allyCard : enemyCard;
            HeroBackdrop.On(card.Find("Art/Rays"), p.champion);
            RarityFrame.On(card, p.champion);
            HeroPop.On(card, def);
            Set(card, "Name", p.you && p.name == PlayerProfile.DefaultName ? "YOU" : Short(p.name, small ? 9 : 14));
            Set(card, "Hero", def.displayName.ToUpperInvariant());
            card.Find("Bot").gameObject.SetActive(p.bot && (botSign || !match.Ranked));
            Flags.Paint(card.Find("Flag").GetComponent<RawImage>(), p.flag);
            // rank left, power right
            int league = PlayerRank.LeagueIndex(p.trophies);
            card.Find("Info/Rank/Badge").GetComponent<Image>().sprite = PlayerRank.Icon(league);
            Set(card, "Info/Rank/Number", p.trophies.ToString("N0"));
            Set(card, "Info/Power/Number", PlayerProfile.PowerAt(p.level).ToString());
            if (small) card.Find("Info").localScale = Vector3.one * 0.66f; // four next to each other
        }

        // ------------------------------------------------------------------ B and C: heroes drop into the arena

        /// <summary>'bars': everyone loads under their name first (B). Otherwise they come down at once (C). 'landed' is called after the last one.</summary>
        IEnumerator HeroDrop(float start, float length, bool bars, Action landed)
        {
            Txt("Drop/Safe/Title/Name", StageName);
            Txt("Drop/Safe/Title/Mode", ModeName);
            Show("Drop/Tag", false);
            var layer = R("Drop/Tags");
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                p.landed = false;
                p.tag = Copy("Drop/Tag", layer);
                Set(p.tag, "Name", p.you ? "YOU" : Short(p.name, 14));
                var badge = p.tag.Find("Badge") as RectTransform;
                if (badge != null) badge.GetComponent<Image>().sprite = PlayerRank.Icon(PlayerRank.LeagueIndex(p.trophies));
                if (!bars)
                {
                    p.tag.Find("Load").gameObject.SetActive(false);
                    p.tag.sizeDelta = new Vector2(p.tag.sizeDelta.x, 62f);
                    var name = (RectTransform)p.tag.Find("Name");
                    name.anchoredPosition = new Vector2(name.anchoredPosition.x, 1f);
                    if (badge != null)
                    {
                        // clearly taller than the low plate: at the same height it looked like a mistake
                        badge.sizeDelta = new Vector2(148f, 148f);
                        badge.anchoredPosition = new Vector2(4f, 2f);
                        name.offsetMin = new Vector2(74f, name.offsetMin.y);
                    }
                    p.tag.localScale = Vector3.zero;
                }
                p.tag.GetComponent<UiShape>().color = p.myTeam ? new Color(0.16f, 0.45f, 1f) : new Color(0.95f, 0.27f, 0.3f);
                p.tag.GetComponent<UiShape>().bottom = p.myTeam ? new Color(0.08f, 0.24f, 0.75f) : new Color(0.62f, 0.1f, 0.2f);
                // you land last, everyone sees who they are up against first
                int order = p.you ? _players.Count - 1 : i - 1;
                p.dropAt = Mathf.Lerp(bars ? 1.15f : 0.4f, bars ? length - 0.75f : length - 0.42f, _players.Count < 2 ? 0f : order / (float)(_players.Count - 1));
            }
            Show("Drop", true);
            Show("Drop/Safe/Title", bars); // in C the cards have already said where and what
            var title = R("Drop/Safe/Title");
            float titleRest = title.anchoredPosition.y;
            var lens = introCamera != null ? introCamera.GetComponent<Unity.Cinemachine.CinemachineCamera>() : null;
            var matchLens = matchCamera != null ? matchCamera.GetComponent<Unity.Cinemachine.CinemachineCamera>() : null;
            if (introCamera != null) introCamera.SetActive(true);
            if (_view == null) _view = Camera.main;
            StartCoroutine(CutCamera());
            while (true)
            {
                float t = Time.unscaledTime - start;
                if (bars) Tint("Curtain", new Color(0.05f, 0.09f, 0.32f, 1f - Mathf.Clamp01((t - 0.25f) / 0.35f)));
                title.anchoredPosition = new Vector2(0f, titleRest + 700f * (1f - Pop((t - 0.35f) / 0.4f)));
                if (introCamera != null && matchCamera != null)
                {
                    // from the side and further back, gliding into the match view
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (length - (bars ? 0.3f : 0.1f))));
                    var turn = Quaternion.Euler(0f, Mathf.Lerp(bars ? 26f : 14f, 0f, k), 0f);
                    introCamera.transform.SetPositionAndRotation(turn * (matchCamera.position * Mathf.Lerp(1.16f, 1f, k)), turn * matchCamera.rotation);
                    if (lens != null && matchLens != null) lens.Lens.FieldOfView = matchLens.Lens.FieldOfView;
                }
                foreach (var p in _players)
                {
                    if (bars) PaintLoad(p.tag, Load(p, Mathf.Clamp01((t - 0.3f) / Mathf.Max(0.1f, p.dropAt - 0.35f))));
                    if (p.fighter == null || p.fighter.visual == null) continue;
                    float fall = Mathf.Clamp01((t - p.dropAt) / 0.3f);
                    // out of sight until its turn, then straight down
                    p.fighter.visual.localPosition = p.rest + Vector3.up * (fall <= 0f ? 90f : 11f * (1f - fall * fall));
                    if (fall >= 1f && !p.landed)
                    {
                        p.landed = true;
                        p.fighter.Punch(0.38f, 0.45f);
                        if (GameFeel.Instance != null) GameFeel.Instance.PlayRespawn(p.fighter);
                        if (matchCamera != null && matchCamera.TryGetComponent<CameraShake>(out var shake)) shake.AddTrauma(p.you ? 0.55f : 0.4f);
                        if (p.you) Haptics.Play(HapticKind.Medium);
                    }
                    PlaceTag(p, layer, bars && p.shown <= 0.01f);
                    p.tag.localScale = Vector3.one * Mathf.Max(0.01f, Pop((t - (bars ? 0.45f : p.dropAt + 0.2f)) / 0.3f));
                }
                if (t >= length) break;
                yield return null;
            }
            Show("Curtain", false);
            title.anchoredPosition = new Vector2(0f, titleRest);
            if (bars) Show("Drop", false); // in C the names stay until the fight begins
            if (introCamera != null) introCamera.SetActive(false);
            landed?.Invoke();
        }

        /// <summary>The name over a fighter, or at the edge while they are out of sight.</summary>
        void PlaceTag(Player p, RectTransform layer, bool now)
        {
            var above = p.fighter.transform.position + Vector3.up * (p.landed ? 3.4f : 0.9f);
            if (!UiUtil.WorldToOverlay(_view, layer, above, out var at)) return;
            float edge = layer.rect.width * 0.5f - 200f; // half the plate and the rank that stands out at its side
            at.x = Mathf.Clamp(at.x, -edge, edge);
            p.tag.anchoredPosition = now ? at : Vector2.Lerp(p.tag.anchoredPosition, at, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
        }

        /// <summary>
        /// Version C's countdown: a clock in the gap between the islands. Everyone walks, no attack goes off (Fighter.HoldFire).
        /// </summary>
        IEnumerator GetReady(float from)
        {
            var layer = R("Drop/Tags");
            var clock = R("Ready");
            var number = clock.Find("Clock/Number").GetComponent<TMPro.TMP_Text>();
            var ring = clock.Find("Clock/Ring").GetComponent<Image>();
            while (Time.unscaledTime < from) yield return null; // the last hero is still coming down
            Fighter.HoldFire = true;
            Show("Ready", true);
            int last = -1;
            while (true)
            {
                float t = Time.unscaledTime - from;
                if (t >= moveTime) break;
                int left = moveTime - (int)t;
                float beat = t - (int)t;
                if (left != last)
                {
                    last = left;
                    number.text = left.ToString();
                    number.color = left == 1 ? new Color(1f, 0.45f, 0.36f) : Color.white;
                    ring.color = left == 1 ? new Color(1f, 0.36f, 0.3f) : new Color(1f, 0.84f, 0.23f);
                    Haptics.Play(HapticKind.Light);
                }
                ring.fillAmount = 1f - t / moveTime;
                number.transform.localScale = Vector3.one * Mathf.Lerp(1.55f, 1f, Ease(beat / 0.25f));
                clock.localScale = Vector3.one * Mathf.Max(0.01f, Pop(t / 0.3f)) * (1f - Mathf.Pow(Mathf.Clamp01((t - moveTime + 0.14f) / 0.14f), 2f));
                foreach (var p in _players)
                    if (p.tag != null && p.fighter != null) PlaceTag(p, layer, false);
                yield return null;
            }
            Fighter.HoldFire = false;
        }

        // ------------------------------------------------------------------ shared

        IEnumerator Countdown(float from)
        {
            var number = R("Count");
            var text = number.GetComponent<TMPro.TMP_Text>();
            number.gameObject.SetActive(true);
            const float beat = CountTime / 3f;
            int last = -1;
            while (true)
            {
                float t = Time.unscaledTime - from;
                if (t >= CountTime) break;
                int i = Mathf.Clamp((int)(t / beat), 0, 2);
                float n = Mathf.Clamp01((t - i * beat) / beat);
                if (i != last)
                {
                    last = i;
                    text.text = (3 - i).ToString();
                    Haptics.Play(HapticKind.Light);
                }
                number.localScale = Vector3.one * (n < 0.25f ? Mathf.Lerp(2.1f, 1f, n / 0.25f) : Mathf.Lerp(1f, 0.9f, (n - 0.25f) / 0.75f));
                text.alpha = n < 0.7f ? 1f : 1f - (n - 0.7f) / 0.3f;
                yield return null;
            }
            number.gameObject.SetActive(false);
        }

        static void PaintLoad(Transform view, float load)
        {
            bool ready = load >= 1f;
            var fill = view.Find("Load/Fill") as RectTransform;
            fill.anchorMax = new Vector2(Mathf.Clamp(load, 0.08f, 1f), fill.anchorMax.y);
            fill.GetComponent<Image>().color = ready ? new Color(0.36f, 0.94f, 0.48f) : new Color(1f, 0.84f, 0.23f);
            Set(view, "Load/Count", ready ? "READY" : Mathf.FloorToInt(load * 100f) + "%");
        }

        RectTransform Copy(string template, Transform parent)
        {
            var copy = Instantiate(T(template), parent);
            copy.gameObject.SetActive(true);
            _made.Add(copy.gameObject);
            return (RectTransform)copy;
        }

        static void Set(Transform root, string path, string value) => root.Find(path).GetComponent<TMPro.TMP_Text>().text = value;

        static string Short(string name, int max) => name.Length > max ? name.Substring(0, max - 1).TrimEnd() + "." : name;
    }
}
