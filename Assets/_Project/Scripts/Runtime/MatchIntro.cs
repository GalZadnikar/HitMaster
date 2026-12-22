using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// What happens between PLAY and FIGHT!, in two versions to compare:
    ///   A  versus cards: both teams on cards with a loading bar each, the arena's picture between them.
    ///   B  hero drop: the arena is already there, everyone drops onto their spot, then the countdown.
    /// Both take exactly the same time, so phones in one match can show different versions and still start together.
    /// One to four players a side. Loading is played, not real, until Progress is set (see there).
    /// The parts are built by HitMaster > Build Match Screens and found by name.
    /// </summary>
    public class MatchIntro : UiView
    {
        public enum Test
        {
            /// <summary>A, B, A, B...: for looking at both.</summary>
            TakeTurns,
            /// <summary>Half of the players always get A, the other half always B: for the real test.</summary>
            SplitPlayers,
            OnlyA,
            OnlyB,
        }

        public const float LoadTime = 3.4f, CountTime = 1.8f;
        const string TurnKey = "hm.introTurn", GroupKey = "hm.introGroup";

        public Test test = Test.TakeTurns;
        public MatchManager match;
        public NetSession net;
        public StageSelector stages;
        [Tooltip("Camera of version B, gliding into the match view.")]
        public GameObject introCamera;
        [Tooltip("The match camera.")]
        public Transform matchCamera;
        public Sprite allyCard, enemyCard;

        /// <summary>The version shown last ('A' or 'B'), to send along with analytics.</summary>
        public static char Shown { get; private set; } = '-';
        /// <summary>Set this once loading is real: how far a seat (NetSession.Seats order) is, 0..1.</summary>
        [NonSerialized] public Func<int, float> Progress;

        static readonly string[] BotNames = { "ZIPPY", "NUGGET", "TOFU", "MOMO", "PICKLES", "WAFFLES", "BISCUIT", "TURBO", "NOODLE", "PEPPER" };

        class Player
        {
            public string name;
            public int seat, champion, level;
            public bool you, bot, myTeam;
            public Fighter fighter;
            public RectTransform view;
            public float speed, shown, dropAt;
            public bool landed;
            public Vector3 rest;
        }

        readonly List<Player> _players = new List<Player>();
        readonly List<GameObject> _made = new List<GameObject>();
        Camera _view;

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
            if (introCamera != null) introCamera.SetActive(false);
        }

        char Choose()
        {
            switch (test)
            {
                case Test.OnlyA: return 'A';
                case Test.OnlyB: return 'B';
                case Test.SplitPlayers:
                    if (!PlayerPrefs.HasKey(GroupKey)) PlayerPrefs.SetInt(GroupKey, Random.Range(0, 2));
                    return PlayerPrefs.GetInt(GroupKey) == 0 ? 'A' : 'B';
                default:
                    int turn = PlayerPrefs.GetInt(TurnKey, 0);
                    PlayerPrefs.SetInt(TurnKey, 1 - turn);
                    return turn == 0 ? 'A' : 'B';
            }
        }

        public IEnumerator Play(Action showGame, Action done)
        {
            Hide();
            float start = Time.unscaledTime;
            Shown = Choose();
            if (Shown == 'B')
            {
                Show("Curtain", true);
                Tint("Curtain", new Color(0.05f, 0.09f, 0.32f, 1f));
            }
            yield return null; // the network session names the players right after the match was started
            FillPlayers();
            if (Shown == 'A') yield return VersusCards(start);
            else yield return HeroDrop(start);
            showGame?.Invoke();
            yield return Countdown(start + LoadTime);
            Hide();
            done?.Invoke();
        }

        void FillPlayers()
        {
            _players.Clear();
            var seats = net != null && net.InMatch ? net.Seats() : null;
            if (seats != null && seats.Count > 0)
            {
                for (int i = 0; i < seats.Count; i++) Add(seats[i].name, i, seats[i].champion, seats[i].you, seats[i].bot, seats[i].myTeam, seats[i].fighter);
            }
            else
            {
                var court = match.Teams ? match.court : null;
                Add(PlayerProfile.Name, 0, match.player.ChampionIndex, true, false, true, match.player);
                if (court) Add("", 1, court.ally.ChampionIndex, false, true, true, court.ally);
                Add("", 2, match.enemy.ChampionIndex, false, true, false, match.enemy);
                if (court) Add("", 3, court.rival.ChampionIndex, false, true, false, court.rival);
            }
            // you first in your own team
            _players.Sort((a, b) => a.myTeam != b.myTeam ? (a.myTeam ? -1 : 1) : a.you != b.you ? (a.you ? -1 : 1) : a.seat.CompareTo(b.seat));
            int name = Random.Range(0, BotNames.Length);
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p.bot) p.name = BotNames[(name + i) % BotNames.Length];
                p.speed = p.you ? Random.Range(1.25f, 1.6f) : Random.Range(1.02f, 1.6f);
                if (p.fighter != null && p.fighter.visual != null) p.rest = p.fighter.visual.localPosition;
            }
        }

        void Add(string name, int seat, int champion, bool you, bool bot, bool myTeam, Fighter fighter)
        {
            _players.Add(new Player
            {
                name = (name ?? "").ToUpperInvariant(), seat = seat, champion = Mathf.Max(0, champion), you = you, bot = bot, myTeam = myTeam, fighter = fighter,
                level = fighter != null ? fighter.powerLevel : 1,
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
        string ModeName => (match.Teams ? "CREW BATTLE  2v2" : "QUICK DUEL  1v1") + "  \u00b7  FIRST TO " + match.roundsToWin + " K.O.s";

        // ------------------------------------------------------------------ A: versus cards

        IEnumerator VersusCards(float start)
        {
            var preview = stages != null ? stages.stages[stages.Current].preview : null;
            Pic("Cards/Stage/Window/Picture", preview);
            Txt("Cards/Stage/Name", StageName);
            Txt("Cards/Stage/Mode", ModeName);
            Show("Cards/Card", false);
            foreach (bool mine in new[] { true, false })
            {
                int n = CountOf(mine), i = 0;
                var row = R("Cards/" + (mine ? "Mine" : "Theirs") + "/Row");
                float gap = n > 2 ? 10f : 28f, width = Mathf.Min(440f, (1040f - gap * (n - 1)) / Mathf.Max(1, n));
                // as big as the half allows beside the arena's picture
                float room = ((RectTransform)transform).rect.height * 0.5f - 200f - 120f;
                row.localScale = Vector3.one * Mathf.Min(n == 1 ? 1.14f : n == 2 ? 1.08f : 1f, room / (n > 2 ? 500f : 560f));
                foreach (var p in _players)
                {
                    if (p.myTeam != mine) continue;
                    p.view = Copy("Cards/Card", row);
                    p.view.sizeDelta = new Vector2(width, n > 2 ? 500f : 560f);
                    p.view.anchoredPosition = new Vector2((i++ - (n - 1) * 0.5f) * (width + gap), 0f);
                    Dress(p, n > 2);
                }
            }
            Show("Cards", true);
            var top = R("Cards/Theirs");
            var bottom = R("Cards/Mine");
            var band = R("Cards/Stage");
            var versus = R("Cards/Vs");
            bool hit = false;
            float half = ((RectTransform)transform).rect.height * 0.5f + 60f;
            while (true)
            {
                float t = Time.unscaledTime - start;
                // the two halves slam together, wait for everyone, and open like a gate
                float shut = Ease(t / 0.3f), open = Mathf.Pow(Mathf.Clamp01((t - (LoadTime - 0.32f)) / 0.32f), 2f);
                float away = (1f - shut + open) * half;
                top.anchoredPosition = new Vector2(0f, away);
                bottom.anchoredPosition = new Vector2(0f, -away);
                band.localScale = new Vector3(1f, Mathf.Clamp01(Ease((t - 0.22f) / 0.25f) - open * 1.4f), 1f);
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
                    p.view.localScale = Vector3.one * Mathf.Max(0.01f, Pop((t - 0.2f - i * 0.06f) / 0.3f));
                    float load = Load(p, Mathf.Clamp01((t - 0.55f) / (LoadTime - 1.15f)));
                    PaintLoad(p, load);
                }
                if (t >= LoadTime) break;
                yield return null;
            }
            Show("Cards", false);
        }

        void Dress(Player p, bool small)
        {
            var def = Champions.Get(p.champion);
            p.view.GetComponent<Image>().sprite = p.myTeam ? allyCard : enemyCard;
            p.view.Find("Art/Rays").GetComponent<HeroBackdrop>().color = HeroBackdrop.ColorOf(p.champion);
            p.view.Find("Art/Face").GetComponent<Image>().sprite = Art(def);
            Set(p.view, "Name", p.you ? "YOU" : Short(p.name, small ? 9 : 14));
            Set(p.view, "Hero", def.displayName.ToUpperInvariant());
            Set(p.view, "Power/Number", PlayerProfile.PowerAt(p.level).ToString());
            p.view.Find("Bot").gameObject.SetActive(p.bot);
            p.view.Find("Power").gameObject.SetActive(match.Ranked);
        }

        // ------------------------------------------------------------------ B: heroes drop into the arena

        IEnumerator HeroDrop(float start)
        {
            Txt("Drop/Safe/Title/Name", StageName);
            Txt("Drop/Safe/Title/Mode", ModeName);
            Show("Drop/Tag", false);
            var layer = R("Drop/Tags");
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                p.view = Copy("Drop/Tag", layer);
                Set(p.view, "Name", p.you ? "YOU" : Short(p.name, 14));
                p.view.GetComponent<UiShape>().color = p.myTeam ? new Color(0.16f, 0.45f, 1f) : new Color(0.95f, 0.27f, 0.3f);
                p.view.GetComponent<UiShape>().bottom = p.myTeam ? new Color(0.08f, 0.24f, 0.75f) : new Color(0.62f, 0.1f, 0.2f);
                // you land last, everyone sees who they are up against first
                int order = p.you ? _players.Count - 1 : i - 1;
                p.dropAt = Mathf.Lerp(1.15f, LoadTime - 0.75f, _players.Count < 2 ? 0f : order / (float)(_players.Count - 1));
            }
            Show("Drop", true);
            var title = R("Drop/Safe/Title");
            float titleRest = title.anchoredPosition.y;
            var lens = introCamera != null ? introCamera.GetComponent<Unity.Cinemachine.CinemachineCamera>() : null;
            var matchLens = matchCamera != null ? matchCamera.GetComponent<Unity.Cinemachine.CinemachineCamera>() : null;
            if (introCamera != null) introCamera.SetActive(true);
            if (_view == null) _view = Camera.main;
            while (true)
            {
                float t = Time.unscaledTime - start;
                Tint("Curtain", new Color(0.05f, 0.09f, 0.32f, 1f - Mathf.Clamp01((t - 0.25f) / 0.35f)));
                title.anchoredPosition = new Vector2(0f, titleRest + 700f * (1f - Pop((t - 0.35f) / 0.4f)));
                if (introCamera != null && matchCamera != null)
                {
                    // from the side and further back, gliding into the match view
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (LoadTime - 0.3f)));
                    var turn = Quaternion.Euler(0f, Mathf.Lerp(26f, 0f, k), 0f);
                    introCamera.transform.SetPositionAndRotation(turn * (matchCamera.position * Mathf.Lerp(1.16f, 1f, k)), turn * matchCamera.rotation);
                    if (lens != null && matchLens != null) lens.Lens.FieldOfView = matchLens.Lens.FieldOfView;
                }
                foreach (var p in _players)
                {
                    float load = Load(p, Mathf.Clamp01((t - 0.3f) / Mathf.Max(0.1f, p.dropAt - 0.35f)));
                    PaintLoad(p, load);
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
                    var above = p.fighter.transform.position + Vector3.up * (p.landed ? 3.4f : 0.9f);
                    bool seen = UiUtil.WorldToOverlay(_view, layer, above, out var at);
                    float edge = layer.rect.width * 0.5f - 146f;
                    at.x = Mathf.Clamp(at.x, -edge, edge);
                    if (seen)
                        p.view.anchoredPosition = p.shown <= 0.01f ? at : Vector2.Lerp(p.view.anchoredPosition, at, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
                    p.view.localScale = Vector3.one * Mathf.Max(0.01f, Pop((t - 0.45f) / 0.3f));
                }
                if (t >= LoadTime) break;
                yield return null;
            }
            Show("Curtain", false);
            title.anchoredPosition = new Vector2(0f, titleRest);
            Show("Drop", false);
            if (introCamera != null) introCamera.SetActive(false);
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

        static void PaintLoad(Player p, float load)
        {
            bool ready = load >= 1f;
            var fill = p.view.Find("Load/Fill") as RectTransform;
            fill.anchorMax = new Vector2(Mathf.Clamp(load, 0.08f, 1f), fill.anchorMax.y);
            fill.GetComponent<Image>().color = ready ? new Color(0.36f, 0.94f, 0.48f) : new Color(1f, 0.84f, 0.23f);
            Set(p.view, "Load/Count", ready ? "READY" : Mathf.FloorToInt(load * 100f) + "%");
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
