using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The first minute of a new player: pick a common hero, learn by doing (run, tap to throw, dodge, aim at a box), knock
    /// the opponent out, type a name and keep the hero. Every step ends the moment it is done; nobody has to read or wait.
    /// Tapping comes first and most: the throws aim by themselves, only boxes need an own aim.
    /// It is a small scene of its own that the menu loads over the game when PlayerProfile.NeedsTutorial, and it uses the
    /// real match (MatchMode.Tutorial). Pressing Play with the Tutorial scene open starts it too.
    /// Built by HitMaster > Build Tutorial Scene; its parts are found by name.
    /// </summary>
    public class Tutorial : UiView
    {
        public const string SceneName = "Tutorial";

        /// <summary>The tutorial is on: the menu stays away and the back button does nothing.</summary>
        public static bool Running { get; private set; }

        [Tooltip("Loaded first when this scene is started on its own.")]
        public string gameScene = "Breakwater";
        [Tooltip("Only used until the game is loaded.")]
        public GameObject ownCamera;
        public CanvasGroup group;
        public Canvas canvas;

        [Header("Pace")]
        [Tooltip("Hits with a tap. Everything is done once: doing it again and again is boring.")]
        public int taps = 1;
        [Tooltip("Throws to dodge. Being hit doesn't count, however long it takes.")]
        public int dodges = 1;
        [Tooltip("Seconds between the opponent's practice throws.")]
        public float throwGap = 0.7f;
        [Tooltip("How long the opponent shows where he aims in the dodge step.")]
        public float slowWindup = 0.42f;
        [Tooltip("Health of the box at most. It never has more than one throw takes off: every hero breaks it with one hit.")]
        public float boxHealth = 20f;
        [Tooltip("Health the opponent begins with, and what practice leaves him for the last fight (two hits).")]
        public float opponentStart = 66f, opponentHealth = 44f;
        [Tooltip("The last fight: seconds between his throws, how fast he strolls (1 = running), how fast his throws fly.")]
        public float fightGap = 2.8f;
        [Range(0f, 1f)] public float fightStroll = 0.4f;
        [Range(0.3f, 1f)] public float fightShotSpeed = 0.8f;
        [Tooltip("The player never falls below this: the first duel is always won.")]
        public float playerFloor = 40f;
        public Color ringColor = new Color(1f, 0.84f, 0.2f);
        [Tooltip("The arrow: where to go or look, and the opponent to knock out.")]
        public Color arrowTop = new Color(1f, 0.84f, 0.23f), arrowLow = new Color(1f, 0.62f, 0.12f);
        public Color targetTop = new Color(1f, 0.33f, 0.27f), targetLow = new Color(0.78f, 0.07f, 0.13f);

        public enum Step { Pick, Move, Tap, Dodge, Box, Fight, Name }
        /// <summary>The step that is on now.</summary>
        public Step At { get; private set; }
        /// <summary>The tutorial that is on now, or none.</summary>
        public static Tutorial Live { get; private set; }
        static Step _startAt;

        MatchManager _match;
        PlayerController _control;
        LobbyMenu _lobby;
        TwinStickInput _sticks;
        EmoteChatView _chat;
        Fighter _me, _foe;
        RectTransform _layer;
        Camera _view;

        int _hero = -1;
        bool _fight, _won, _skip, _named, _hurt, _guarding, _next, _lessons;
        float _windupBefore, _speedBefore;
        int _volley, _countedVolley, _tapHits;
        bool _volleyTapped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clean()
        {
            Running = false;
            Live = null;
            _startAt = Step.Pick;
        }

        /// <summary>The menu calls this for a new player, before anything is on the screen. 'from' = a later step (testing).</summary>
        public static bool Open(Step from = Step.Pick)
        {
            if (Running) return true;
            if (!Application.CanStreamedLevelBeLoaded(SceneName))
            {
                Debug.LogWarning("The Tutorial scene is not in the build: HitMaster > Build Tutorial Scene.");
                return false;
            }
            Running = true;
            _startAt = from;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            return true;
        }

        // ---- for the debug panel

        /// <summary>This step counts as done.</summary>
        public void NextStep()
        {
            _next = true;
            if (At == Step.Pick && _hero < 0) _hero = Common();
            if (At == Step.Name) _named = true;
        }

        /// <summary>The same as the SKIP button: straight to the name.</summary>
        public void Skip()
        {
            _skip = true;
            if (At == Step.Pick && _hero < 0) _hero = Common();
        }

        /// <summary>Ends it right here and leaves everything as it was. Whoever calls this decides what comes next.</summary>
        public void Stop()
        {
            StopAllCoroutines();
            if (_lessons) Tidy();
            if (_match != null && _match.InMatch) _match.StopMatch();
            Close();
        }

        /// <summary>Heroes that are easy to begin with: common ones who throw one thing at a time, straight ahead.</summary>
        public static bool ForBeginners(int hero) => Champions.Get(hero).rarity == Rarity.Common && Champions.Get(hero).kind < ShotKind.Quills;

        /// <summary>The beginners' hero the player plays already, or the first one.</summary>
        public static int Common()
        {
            var mine = Champions.Get(Champions.Selected);
            if (mine != null && ForBeginners(Champions.Selected)) return Champions.Selected;
            for (int i = 0; i < Champions.Count; i++) if (ForBeginners(i)) return i;
            return 0;
        }

        void Awake()
        {
            Running = true;
            Live = this;
        }

        IEnumerator Start()
        {
            _layer = (RectTransform)transform;
            Show("Pick", false);
            Show("Coach", false);
            Show("Marks", false);
            Show("Sides", false);
            Show("Hand", false);
            Show("Skip", false);
            Show("Name", false);
            SetCover(1f);
            var from = _startAt;
            _startAt = Step.Pick;

            if (FindFirstObjectByType<MatchManager>() == null)
            {
                // started on its own: get the game first
                if (ownCamera != null) ownCamera.SetActive(true);
                DontDestroyOnLoad(gameObject);
                yield return SceneManager.LoadSceneAsync(gameScene);
            }
            yield return null;

            _match = FindFirstObjectByType<MatchManager>();
            _lobby = FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include);
            if (_match == null || _lobby == null || Champions.Count == 0) { Close(); yield break; }
            _lobby.root.SetActive(false);
            _sticks = FindFirstObjectByType<TwinStickInput>(FindObjectsInactive.Include);
            _chat = FindFirstObjectByType<EmoteChatView>(FindObjectsInactive.Include);
            _match.MatchEnded += OnMatchEnded;
            _control = _match.playerController;
            Click("Skip/Button", () => _skip = true);

            if (from == Step.Pick) yield return Pick();
            else _hero = Common();
            if (from != Step.Name) yield return Lessons(from);
            yield return Reward();
        }

        void OnDestroy()
        {
            if (_match != null) _match.MatchEnded -= OnMatchEnded;
            if (Live != this) return; // another one is on already
            Live = null;
            Running = false;
        }

        void Click(string path, UnityEngine.Events.UnityAction action)
        {
            var t = T(path);
            if (t && t.TryGetComponent<Button>(out var b)) b.onClick.AddListener(action);
        }

        void OnMatchEnded(bool won, int mine, int theirs) => _won = true;

        // ------------------------------------------------------------------ the hero

        IEnumerator Pick()
        {
            At = Step.Pick;
            var commons = new List<int>();
            for (int i = 0; i < Champions.Count; i++)
                if (ForBeginners(i)) commons.Add(i);
            if (commons.Count == 0) commons.Add(0);

            var page = R("Pick/Safe/Page");
            var template = R("Pick/Safe/Page/Card");
            var cards = new List<RectTransform>();
            float step = template.sizeDelta.x + 44f;
            for (int i = 0; i < commons.Count; i++)
            {
                int hero = commons[i];
                var card = Instantiate(template, page);
                card.name = "Hero" + hero;
                card.gameObject.SetActive(true);
                card.anchoredPosition = template.anchoredPosition + Vector2.right * ((i - (commons.Count - 1) * 0.5f) * step);
                var def = Champions.Get(hero);
                RarityFrame.On(card, hero);
                HeroBackdrop.On(card.Find("Art/Rays"), hero);
                HeroPop.On(card, def);
                Set(card, "Name", def.displayName.ToUpperInvariant());
                Set(card, "Line", ShortLine(def));
                card.GetComponent<Button>().onClick.AddListener(() => { if (_hero < 0) _hero = hero; });
                cards.Add(card);
            }
            template.gameObject.SetActive(false);
            Show("Pick", true);
            foreach (var card in cards) HeroPop.On(card, Champions.Get(commons[cards.IndexOf(card)])); // the window has its size now

            for (float t = 0f; t < 1.2f && _hero < 0; t += Time.unscaledDeltaTime)
            {
                SetCover(1f - t / 0.25f);
                for (int i = 0; i < cards.Count; i++) cards[i].localScale = Vector3.one * Mathf.Max(0.001f, Pop((t - 0.12f - i * 0.12f) / 0.4f));
                yield return null;
            }
            SetCover(0f);
            while (_hero < 0) yield return null;

            Haptics.Play(HapticKind.Medium);
            int chosen = commons.IndexOf(_hero);
            for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    float k = Mathf.Clamp01(t / 0.25f);
                    cards[i].localScale = Vector3.one * (i == chosen ? 1f + 0.12f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.4f)) : Mathf.Max(0.001f, 1f - Ease(k)));
                }
                SetCover((t - 0.3f) / 0.22f);
                yield return null;
            }
            SetCover(1f);
            Show("Pick", false);
        }

        static string ShortLine(ChampionDef def)
        {
            switch (def.kind)
            {
                case ShotKind.Boomerang: return "It flies out and comes back";
                case ShotKind.Lob: return "Throws over everything";
                default: return "Fast and straight";
            }
        }

        static void Set(Transform root, string path, string value)
        {
            var t = root.Find(path);
            if (t && t.TryGetComponent<TMP_Text>(out var text)) text.text = value;
        }

        // ------------------------------------------------------------------ the lessons

        IEnumerator Lessons(Step from)
        {
            if (_skip) yield break;
            // the other common hero is the opponent
            int other = _hero;
            for (int i = 0; i < Champions.Count; i++)
                if (i != _hero && ForBeginners(i)) { other = i; break; }
            _match.TutorialHero = _hero;
            _match.StartMatch(MatchMode.Tutorial, other);
            _me = _match.player;
            _foe = _match.enemy;
            _foe.ResetForRound(Post(0f)); // near the water: easy to see, with room for the arrow over his head
            _foe.SetNetworkHealth(opponentStart);
            if (_match.enemyAI != null) _match.enemyAI.enabled = false;
            _foe.MoveInput = Vector2.zero;
            _windupBefore = _foe.extraWindup;
            _speedBefore = _foe.projectileSpeed;
            _me.Damaged += OnHurt;
            _me.VolleyFired += OnThrow;
            _foe.Damaged += OnHit;
            _lessons = _guarding = true;
            if (_chat != null) _chat.gameObject.SetActive(false);
            if (_match.hudRoot != null) _match.hudRoot.SetActive(false);
            Stick(_sticks != null ? _sticks.aim : null, false);
            Fighter.HoldFire = true;
            yield return null;
            Show("Skip", true);
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { SetCover(1f - t / 0.3f); yield return null; }
            SetCover(0f);

            _done = false;
            var steps = StartCoroutine(Run(Steps(from)));
            while (!_done && !_skip) yield return null;
            StopCoroutine(steps);
            Tidy();
        }

        bool _done;

        /// <summary>Runs a routine and the routines inside it as one, so that stopping it stops all of them.</summary>
        static IEnumerator Run(IEnumerator routine)
        {
            var open = new Stack<IEnumerator>();
            open.Push(routine);
            while (open.Count > 0)
            {
                var now = open.Peek();
                if (!now.MoveNext()) open.Pop();
                else if (now.Current is IEnumerator inner) open.Push(inner);
                else yield return now.Current;
            }
        }

        static bool Keys => TwinStickInput.ComputerBrowser;

        /// <summary>Where the opponent stands while the player practises.</summary>
        static Vector3 Post(float side) => Arena.Instance.Clamp(Team.Enemy, Arena.Instance.IslandCenter(Team.Enemy)
            + Arena.Forward(Team.Enemy) * (Arena.Instance.WalkRadius - 1.3f) + Vector3.right * side);

        /// <summary>A throw of this fighter is still on its way (also a boomerang coming back).</summary>
        static bool InAir(Fighter f)
        {
            foreach (var p in Projectile.Active) if (p != null && p.Owner == f) return true;
            return false;
        }

        IEnumerator Steps(Step from)
        {
            if (from <= Step.Move) yield return Move();
            if (from <= Step.Tap) yield return TapToThrow();
            if (from <= Step.Dodge) yield return Dodge();
            if (from <= Step.Box) yield return Box();
            yield return Fight();
            _done = true;
        }

        void Begin(Step step)
        {
            At = step;
            _next = false;
        }

        /// <summary>Health bars and the throw button: they come with the first throw.</summary>
        void Arm(bool aimStick = true)
        {
            Fighter.HoldFire = false;
            if (_match.hudRoot != null) _match.hudRoot.SetActive(true);
            Stick(_sticks != null ? _sticks.aim : null, aimStick);
        }

        // ---- 1: run to the ring
        IEnumerator Move()
        {
            Begin(Step.Move);
            Vector3 goal = Arena.Instance.Clamp(Team.Player, Arena.Instance.IslandCenter(Team.Player) + new Vector3(2.7f, 0f, 3f));
            Coach("MOVE", Keys ? "Run into the ring with WASD" : "Drag the joystick to run into the ring");
            _ring = MakeRing(goal);
            Point(() => goal + Vector3.up * 0.3f);
            Guide(HandMove.Steer, _sticks != null ? _sticks.move : null, () => goal);
            while (!_next && Flat(_me.transform.position - goal) > 1.05f) yield return null;
            yield return Praise("NICE!");
        }

        // ---- 2: a tap is enough. He changes his place after every hit, and the next tap finds him again
        IEnumerator TapToThrow()
        {
            Begin(Step.Tap);
            Arm();
            _tapHits = 0;
            _countedVolley = -1;
            Coach("JUST TAP!", Keys ? "Click to throw. It aims for you!" : "Tap to throw. It aims for you!", taps > 1 ? taps : 0);
            Point(OverHim);
            Guide(HandMove.Tap, _sticks != null ? _sticks.aim : null, null);
            int shown = 0;
            while (!_next)
            {
                if (_tapHits > shown)
                {
                    shown = _tapHits;
                    Pips(shown);
                    Haptics.Play(HapticKind.Light);
                    if (shown >= taps) break;
                    CoachLine(shown == 1 ? "You never have to aim at him" : "Wherever he stands, a tap finds him");
                    yield return Walk(shown % 2 == 1 ? 2.6f : -2.6f);
                    _tapHits = shown; // a boomerang that hits again on its way back is no new throw
                }
                yield return null;
            }
            yield return Praise("EASY!", "You never have to aim at him");
        }

        /// <summary>He walks to another place. Nobody throws meanwhile, so no tap goes to where he was.</summary>
        IEnumerator Walk(float side)
        {
            for (float t = 0f; t < 2.5f && (_me.IsWindingUp || InAir(_me)); t += Time.deltaTime) yield return null;
            Fighter.HoldFire = true;
            Vector3 to = Post(side);
            for (float t = 0f; t < 1.8f && Flat(to - _foe.transform.position) > 0.3f; t += Time.deltaTime)
            {
                Vector3 way = to - _foe.transform.position;
                _foe.MoveInput = new Vector2(way.x, way.z).normalized;
                yield return null;
            }
            _foe.MoveInput = Vector2.zero;
            Fighter.HoldFire = false;
        }

        // ---- 3: his turn. Only real dodges count. After a hit there are arrows and a hand, and he throws a little slower and
        // behind a player who runs: trying works soon, standing still never does
        IEnumerator Dodge()
        {
            Begin(Step.Dodge);
            Arm(false);
            Coach("DODGE!", Keys ? "Run left or right with A and D" : "Run left or right when he throws", dodges > 1 ? dodges : 0);
            Guide(HandMove.Sway, _sticks != null ? _sticks.move : null, null);
            _sides = true;
            _sidesHot = false;
            yield return Wait(0.9f);
            int dodged = 0, slow = 0;
            while (dodged < dodges && !_next)
            {
                while (!_foe.CanThrow && !_next) yield return null;
                if (_me.Health < _me.maxHealth * 0.6f) _me.SetNetworkHealth(_me.maxHealth); // practice doesn't hurt
                _foe.extraWindup = slowWindup + 0.12f * slow;
                _foe.projectileSpeed = _speedBefore * (1f - 0.08f * slow);
                _hurt = false;
                Vector3 to = _me.transform.position - _me.Velocity * (0.2f * slow) - _foe.transform.position;
                to.y = 0f;
                _foe.TryThrow(to.normalized, to.magnitude);
                yield return Wait(0.35f);
                for (float t = 0f; t < 5f && !_next && !_hurt && (_foe.IsWindingUp || InAir(_foe)); t += Time.deltaTime) yield return null;
                if (_next) break;
                if (_hurt)
                {
                    slow = Mathf.Min(slow + 1, 3);
                    _sides = _sidesHot = true;
                    if (_ranWhenHurt) Say("ALMOST!", "Keep running, don't turn back");
                    else Say("OUCH!", Keys ? "Don't stand still: press A or D" : "Don't stand still: run left or right");
                    for (float t = 0f; t < 4f && InAir(_foe); t += Time.deltaTime) yield return null;
                    yield return Wait(0.5f);
                }
                else
                {
                    dodged++;
                    Pips(dodged);
                    Haptics.Play(HapticKind.Light);
                    _sides = _sidesHot = false;
                    if (dodged >= dodges) break;
                    Say("DODGED!", "Keep running left and right");
                }
                yield return Wait(throwGap);
            }
            _sides = false;
            _foe.extraWindup = _windupBefore;
            _foe.projectileSpeed = _speedBefore;
            _me.SetNetworkHealth(_me.maxHealth);
            yield return Praise("GREAT!");
        }

        // ---- 4: a box with a bonus lands next to the player; this is what aiming is for
        IEnumerator Box()
        {
            Begin(Step.Box);
            Arm();
            BonusBox box = null;
            var bonus = BonusFor(_me.Champion);
            Coach("BONUS BOX", Keys ? "Hold the mouse on the box, then let go" : "Only boxes need aiming: drag to it, let go");
            Guide(HandMove.Drag, _sticks != null ? _sticks.aim : null, () => box != null ? box.transform.position : _me.transform.position + Vector3.back);
            Point(() => box != null ? box.transform.position + Vector3.up * 2.5f : (Vector3?)null);
            while (!_next && !_me.HasBonus(bonus))
            {
                if (box == null)
                {
                    yield return Wait(0.35f);
                    if (_me.HasBonus(bonus)) break;
                    box = DropBox(bonus);
                    if (box == null) break;
                }
                yield return null;
            }
            if (box != null) box.Remove(false);
            yield return Praise("BONUS!", "You are stronger for a while");
        }

        // ---- 5: the first duel. One K.O. wins it, and the red arrow says who has to go down
        IEnumerator Fight()
        {
            Begin(Step.Fight);
            Arm();
            Coach("KNOCK HIM OUT!", Keys ? "Click, click, click: empty his red bar" : "Tap, tap, tap: empty his red bar");
            Point(OverHim, true);
            Guide(HandMove.Tap, _sticks != null ? _sticks.aim : null, null);
            _handAge = -2.5f; // only for somebody who doesn't throw
            _fight = true;
            _won = false;
            _foe.SetNetworkHealth(Mathf.Min(_foe.Health, opponentHealth));
            _foe.projectileSpeed = _speedBefore * fightShotSpeed;
            _foe.extraWindup = slowWindup;
            _throwAt = Time.time + fightGap; // the arrow over him is seen first
            _strollAt = Time.time + 1f;
            _strollTo = _foe.transform.position;
            while (!_won)
            {
                if (_match.MatchLive) PlayEasy();
                if (_next && _match.MatchLive) _foe.TakeHit(9999f, Vector3.forward, _me);
                if (_coachAge > 3.2f) Show("Coach", false);
                yield return null;
            }
            Guide(HandMove.None, null, null);
            _pointAt = null;
            Show("Coach", false);
            Show("Skip", false);
            yield return Wait(2.3f); // the K.O. and his dance
        }

        float _throwAt, _strollAt;
        Vector3 _strollTo;

        /// <summary>
        /// The opponent of the first duel, instead of the bot: he strolls a little, but stands still as soon as something is
        /// thrown at him, so every tap hits. Now and then he throws at where the player stands.
        /// </summary>
        void PlayEasy()
        {
            _foe.MoveInput = Vector2.zero;
            if (!_foe.IsAlive) return;
            if (_me.IsWindingUp || InAir(_me)) { _strollAt = Time.time + 0.4f; return; }
            if (_foe.IsWindingUp) return;
            if (Time.time >= _throwAt && _foe.CanThrow && _me.IsAlive)
            {
                Vector3 to = _me.transform.position - _foe.transform.position;
                to.y = 0f;
                _foe.TryThrow(to.normalized, to.magnitude);
                _throwAt = Time.time + fightGap;
                return;
            }
            if (Time.time < _strollAt) return;
            Vector3 way = _strollTo - _foe.transform.position;
            way.y = 0f;
            if (way.magnitude > 0.25f) { _foe.MoveInput = new Vector2(way.x, way.z).normalized * fightStroll; return; }
            _strollAt = Time.time + 0.7f;
            _strollTo = Post(_foe.transform.position.x > 0f ? -2.2f : 2.2f);
        }

        Vector3? OverHim() => _foe != null && _foe.IsAlive ? _foe.transform.position + Vector3.up * 2.7f : (Vector3?)null;

        bool _ranWhenHurt;
        void OnHurt(Fighter f, float amount, bool light)
        {
            if (!_hurt) _ranWhenHurt = _me.MoveInput.sqrMagnitude > 0.1f;
            _hurt = true;
        }

        void OnThrow(Fighter f)
        {
            _volley++;
            _volleyTapped = _control == null || _control.LastWasTap;
            if (_move == HandMove.Tap) _handAge = At == Step.Fight ? -2f : -1.1f; // the hand comes back when the thumb rests
            if (At == Step.Tap && !_volleyTapped) CoachLine(Keys ? "No need to hold: just click" : "No need to drag: just tap");
        }

        /// <summary>He was hit. In the tap step only throws that aimed by themselves count, each one once.</summary>
        void OnHit(Fighter f, float amount, bool light)
        {
            if (At != Step.Tap || !_volleyTapped || _countedVolley == _volley) return;
            _countedVolley = _volley;
            _tapHits++;
        }

        static BonusType BonusFor(ChampionDef def)
        {
            foreach (var type in new[] { BonusType.TripleShot, BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Special })
                if (def.Allows(type)) return type;
            return def.bonuses != null && def.bonuses.Length > 0 ? def.bonuses[0] : BonusType.Special;
        }

        /// <summary>Beside or behind the player (the aim then snaps to it), never on top of him and never far.</summary>
        BonusBox DropBox(BonusType type)
        {
            if (_match.director == null) return null;
            Vector3 me = _me.transform.position, best = me;
            float score = float.MaxValue;
            for (int i = 0; i < 60; i++)
            {
                Vector3 p = Arena.Instance.RandomPointInZone(Team.Player), o = p - me;
                o.y = 0f;
                float far = o.magnitude;
                if (far < 2.2f) continue;
                float s = Mathf.Abs(far - 3.2f) + Mathf.Max(0f, Vector3.Dot(o / far, Vector3.forward) + 0.3f) * 3f;
                s += Mathf.Max(0f, Mathf.Abs(p.x - Arena.Instance.IslandCenter(Team.Player).x) - 3f); // away from the edge of the screen
                if (s >= score) continue;
                score = s;
                best = p;
            }
            if (score == float.MaxValue) return null;
            float health = Mathf.Min(boxHealth, _me.damage * 0.9f); // one hit, also for Boomer (19)
            var box = _match.director.CreateBox(Team.Player, best, type, 9001, 35f, health);
            if (box != null) box.lifetime = 600f;
            return box;
        }

        /// <summary>Everything the lessons changed is as before.</summary>
        void Tidy()
        {
            _fight = _guarding = _lessons = _sides = false;
            _move = HandMove.None;
            _pointAt = null;
            if (_ring != null) Destroy(_ring);
            Show("Coach", false);
            Show("Marks", false);
            Show("Sides", false);
            Show("Hand", false);
            Show("Skip", false);
            Fighter.HoldFire = false;
            if (_me != null)
            {
                _me.Damaged -= OnHurt;
                _me.VolleyFired -= OnThrow;
            }
            if (_foe != null)
            {
                _foe.Damaged -= OnHit;
                _foe.MoveInput = Vector2.zero;
                _foe.extraWindup = _windupBefore;
                _foe.projectileSpeed = _speedBefore;
            }
            Stick(_sticks != null ? _sticks.aim : null, true);
        }

        void Stick(VirtualStick stick, bool on)
        {
            if (stick != null && stick.baseRect != null && !TwinStickInput.ComputerBrowser) stick.baseRect.gameObject.SetActive(on);
        }

        // ------------------------------------------------------------------ the name and the hero

        IEnumerator Reward()
        {
            Begin(Step.Name);
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime) { SetCover(t / 0.2f); yield return null; }
            SetCover(1f);
            _match.StopMatch();

            var def = Champions.Get(_hero);
            HeroBackdrop.On(T("Name/Back"), _hero);
            Txt("Name/Safe/Page/Title", _skip ? "WELCOME!" : "YOU WON!");
            Txt("Name/Safe/Page/Note", "");
            var field = T("Name/Safe/Page/Field").GetComponent<TMP_InputField>();
            field.text = PlayerProfile.Name == PlayerProfile.DefaultName ? "" : PlayerProfile.Name;
            bool shake = false;
            void Confirm()
            {
                if (PlayerProfile.SetName(field.text)) _named = true;
                else
                {
                    Txt("Name/Safe/Page/Note", PlayerProfile.NameMin + " to " + PlayerProfile.NameMax + " letters or numbers");
                    shake = true;
                }
            }
            Click("Name/Safe/Page/Ok", Confirm);
            Click("Name/Safe/Page/Later", () => _named = true);
            field.onSubmit.AddListener(_ => Confirm());
            field.onValueChanged.AddListener(_ => Txt("Name/Safe/Page/Note", ""));
            Show("Name", true);

            var face = R("Name/Safe/Page/Face");
            HeroBackdrop.On(face.Find("Art/Rays"), _hero);
            HeroPop.On(face, def);
            Vector2 home = face.anchoredPosition;
            var box = (RectTransform)field.transform;
            Vector2 boxHome = box.anchoredPosition;
            float shaking = 0f;
            for (float t = 0f; !_named; t += Time.unscaledDeltaTime)
            {
                SetCover(1f - t / 0.25f);
                face.localScale = Vector3.one * Mathf.Max(0.001f, Pop((t - 0.1f) / 0.45f)) * (1f + 0.012f * Mathf.Sin(t * 2.4f));
                face.anchoredPosition = home + Vector2.up * (6f * Mathf.Sin(t * 2.4f));
                if (shake) { shake = false; shaking = 0.4f; }
                shaking = Mathf.Max(0f, shaking - Time.unscaledDeltaTime);
                box.anchoredPosition = boxHome + Vector2.right * (Mathf.Sin(shaking * 50f) * 26f * shaking / 0.4f);
                yield return null;
            }

            // the hero is his: the menu comes back behind this page, and the card turns over in front of it
            Haptics.Play(HapticKind.Medium);
            PlayerProfile.FinishTutorial(_hero);
            _lobby.ShowMenu(null);
            var menu = FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            yield return null;
            if (menu != null) menu.ShowNewHero(_hero, null);
            yield return null;
            yield return null;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
            {
                if (group != null) group.alpha = 1f - t;
                yield return null;
            }
            Close();
        }

        void Close()
        {
            if (Live == this)
            {
                Live = null;
                Running = false;
            }
            if (_chat != null) _chat.gameObject.SetActive(true);
            var scene = gameObject.scene;
            Destroy(gameObject);
            if (scene.name == SceneName && SceneManager.sceneCount > 1) SceneManager.UnloadSceneAsync(scene);
        }

        // ------------------------------------------------------------------ what helps the player: words, hand, ring, arrow

        enum HandMove { None, Steer, Tap, Drag, Sway }
        HandMove _move;
        VirtualStick _stick;
        System.Func<Vector3> _handGoal;
        System.Func<Vector3?> _pointAt;
        bool _target;
        /// <summary>The arrows left and right of the player, and whether he was just hit.</summary>
        bool _sides, _sidesHot;
        GameObject _ring;
        float _coachAge, _handAge;

        void Coach(string title, string line, int pips = 0)
        {
            Txt("Coach/Bubble/Title", title);
            R("Coach/Bubble/Title").anchoredPosition = new Vector2(0f, 40f);
            CoachLine(line);
            Show("Coach/Bubble/Done", false);
            Show("Coach/Bubble/Pips", pips > 0);
            for (int i = 0; i < 6; i++) Show("Coach/Bubble/Pips/P" + i, i < pips);
            Pips(0);
            Show("Coach", true);
            _coachAge = 0f;
        }

        void CoachLine(string line) => Txt("Coach/Bubble/Line", line);

        /// <summary>Other words in the same step: the bubble jumps once, the points stay.</summary>
        void Say(string title, string line)
        {
            Txt("Coach/Bubble/Title", title);
            CoachLine(line);
            _coachAge = 0.08f;
        }

        void Pips(int done)
        {
            for (int i = 0; i < 6; i++) Show("Coach/Bubble/Pips/P" + i + "/On", i < done);
        }

        void Guide(HandMove move, VirtualStick stick, System.Func<Vector3> goal)
        {
            _move = TwinStickInput.ComputerBrowser || stick == null ? HandMove.None : move;
            _stick = stick;
            _handGoal = goal;
            _handAge = 0f;
            Show("Hand", false);
        }

        /// <summary>The arrow over a place. 'target' = the red one: this is who has to go down.</summary>
        void Point(System.Func<Vector3?> at, bool target = false)
        {
            _pointAt = at;
            _target = target;
            var arrow = T("Marks/Arrow");
            if (!arrow || !arrow.TryGetComponent<UiShape>(out var shape)) return;
            shape.color = target ? targetTop : arrowTop;
            shape.bottom = target ? targetLow : arrowLow;
            shape.SetVerticesDirty();
        }
        void Point(System.Func<Vector3> at) => Point(() => (Vector3?)at());

        /// <summary>A step is done: say so for a moment, and clear the pointers.</summary>
        IEnumerator Praise(string word, string line = "")
        {
            Guide(HandMove.None, null, null);
            _pointAt = null;
            if (_ring != null) Destroy(_ring);
            Txt("Coach/Bubble/Title", word);
            R("Coach/Bubble/Title").anchoredPosition = new Vector2(0f, line.Length > 0 ? 40f : 4f);
            CoachLine(line);
            Show("Coach/Bubble/Pips", false);
            Show("Coach/Bubble/Done", true);
            Show("Coach", true);
            _coachAge = 0f;
            Haptics.Play(HapticKind.Medium);
            yield return Wait(line.Length > 0 ? 1.2f : 0.75f);
        }

        /// <summary>The ring to run into: the ring under the heroes, in yellow.</summary>
        GameObject MakeRing(Vector3 at)
        {
            var feel = GameFeel.Instance;
            if (feel == null || feel.dropRing == null) return null;
            var go = new GameObject("Tutorial ring");
            go.transform.SetParent(feel.dynamicRoot, false);
            go.transform.position = new Vector3(at.x, 0.06f, at.z);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", ringColor);
            for (int i = 0; i < 3; i++)
            {
                // three rings inside each other: a target
                var ring = new GameObject("Ring");
                ring.transform.SetParent(go.transform, false);
                ring.transform.localPosition = Vector3.up * (0.006f * i);
                ring.transform.localScale = Vector3.one * (i == 0 ? 1f : i == 1 ? 0.93f : 0.5f);
                ring.AddComponent<MeshFilter>().sharedMesh = SkyShadow.Quad;
                var r = ring.AddComponent<MeshRenderer>();
                r.sharedMaterial = feel.dropRing;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.SetPropertyBlock(block);
            }
            return go;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _coachAge += dt;
            _handAge += dt;
            if (_guarding && _me != null && _match.MatchLive)
            {
                // the first duel is always won, and the practice before it never ends early
                if (_me.IsAlive && _me.Health < playerFloor) _me.SetNetworkHealth(playerFloor);
                if (!_fight && _foe.IsAlive && _foe.Health < opponentHealth) _foe.SetNetworkHealth(opponentHealth);
            }
            var bubble = R("Coach/Bubble");
            if (bubble && bubble.gameObject.activeInHierarchy) bubble.localScale = Vector3.one * Mathf.Max(0.001f, Pop(_coachAge / 0.32f));
            if (_ring != null) _ring.transform.localScale = Vector3.one * (2.3f + 0.22f * Mathf.Sin(Time.unscaledTime * 6f));
        }

        void LateUpdate()
        {
            if (_view == null) _view = Camera.main;
            PaintArrow();
            PaintSides();
            PaintHand();
        }

        void PaintArrow()
        {
            Vector3? at = _pointAt?.Invoke();
            bool on = at.HasValue && ToLayer(_view, at.Value, out _);
            Show("Marks", on);
            if (!on) return;
            ToLayer(_view, at.Value, out var p);
            var arrow = R("Marks/Arrow");
            float hop = Mathf.Abs(Mathf.Sin(Time.unscaledTime * (_target ? 6f : 5f)));
            arrow.anchoredPosition = p + Vector2.up * ((_target ? 50f : 44f) + (_target ? 24f : 16f) * hop);
            arrow.localScale = Vector3.one * (_target ? 1.3f : 1f);
        }

        /// <summary>A small, soft arrow at each side of the player's feet: that is where to run. None where the island ends.</summary>
        void PaintSides()
        {
            Show("Sides", _sides && _me != null);
            if (!_sides || _me == null) return;
            Vector3 me = _me.transform.position;
            float t = Mathf.Repeat(Time.unscaledTime * 1.1f, 1f);
            float alpha = (_sidesHot ? 0.95f : 0.65f) * Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((1f - t) / 0.4f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 way = i == 0 ? Vector3.left : Vector3.right;
                string path = i == 0 ? "Sides/L" : "Sides/R";
                bool room = Flat(Arena.Instance.Clamp(Team.Player, me + way * 2.4f) - me) > 1.3f;
                bool seen = ToLayer(_view, me + way * (1.15f + 0.4f * Ease(t)) + Vector3.up * 0.1f, out var p);
                Show(path, room && seen);
                R(path).anchoredPosition = p;
                SetAlpha(T(path), alpha);
            }
        }

        void PaintHand()
        {
            // while the thumb does it, nobody has to show it
            bool on = _move != HandMove.None && _stick != null && !_stick.Held && _stick.baseRect.gameObject.activeInHierarchy && _handAge > 0.35f;
            Show("Hand", on);
            if (!on) return;
            var hand = R("Hand");
            var finger = R("Hand/Finger");
            var ring = R("Hand/Ring");
            ScreenToLayer(StickOnScreen(_stick), out var home);
            float reach = _stick.radius * 1.1f, press = 0f, fade = 1f;
            Vector2 offset = Vector2.zero;
            if (_move == HandMove.Tap)
            {
                float t = Mathf.Repeat(_handAge, 0.9f) / 0.9f;
                press = Mathf.Clamp01(1f - Mathf.Abs(t - 0.4f) / 0.16f);
                ring.localScale = Vector3.one * (0.5f + 1.2f * Mathf.Clamp01((t - 0.4f) / 0.45f));
                SetAlpha(ring, t < 0.4f ? 0f : 1f - Mathf.Clamp01((t - 0.4f) / 0.45f));
            }
            else if (_move == HandMove.Sway)
            {
                press = 1f;
                offset = Vector2.right * (reach * Mathf.Sin(_handAge * 4.2f));
                ring.localScale = Vector3.one * 0.7f;
                SetAlpha(ring, 0.8f);
            }
            else
            {
                float t = Mathf.Repeat(_handAge, 1.5f) / 1.5f;
                press = Mathf.Clamp01(t / 0.12f) * (1f - Mathf.Clamp01((t - 0.8f) / 0.08f));
                offset = Aim() * (reach * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.14f) / 0.4f)));
                fade = Mathf.Clamp01(t / 0.1f) * (1f - Mathf.Clamp01((t - 0.88f) / 0.12f));
                ring.localScale = Vector3.one * 0.7f;
                SetAlpha(ring, 0.8f * press);
            }
            hand.anchoredPosition = home + offset;
            finger.localScale = Vector3.one * (1f - 0.14f * press);
            SetAlpha(finger, fade);
        }

        /// <summary>From the player to what the step is about, as a direction on the screen.</summary>
        Vector2 Aim()
        {
            if (_handGoal == null || _view == null || _me == null) return Vector2.up;
            Vector3 way = _handGoal() - _me.transform.position;
            // the sticks steer the ground, not the picture: right is +x, up is +z
            var d = new Vector2(way.x, way.z);
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector2.up;
        }

        static Vector2 StickOnScreen(VirtualStick stick)
        {
            var c = stick.baseRect.GetComponentInParent<Canvas>();
            if (c != null) c = c.rootCanvas;
            return RectTransformUtility.WorldToScreenPoint(c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null, stick.baseRect.position);
        }

        bool ToLayer(Camera cam, Vector3 world, out Vector2 at)
        {
            at = Vector2.zero;
            if (cam == null) return false;
            Vector3 s = cam.WorldToScreenPoint(world);
            return s.z > 0f && ScreenToLayer(s, out at);
        }

        bool ScreenToLayer(Vector2 screen, out Vector2 at) => RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen,
            canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null, out at);

        static void SetAlpha(Transform t, float a)
        {
            if (!t || !t.TryGetComponent<Graphic>(out var g)) return;
            var c = g.color;
            c.a = a;
            g.color = c;
        }

        void SetCover(float a)
        {
            a = Mathf.Clamp01(a);
            Show("Cover", a > 0f);
            SetAlpha(T("Cover"), a);
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        static float Flat(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }
    }
}
