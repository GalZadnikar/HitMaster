using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The first minute of a new player: pick one of two heroes on the beach (Tutorial.Pick.cs), learn by doing (run, tap to throw,
    /// dodge, aim at a box), knock the opponent out, type a name and keep the hero. Every step ends the moment it is done; nobody
    /// has to read or wait.
    /// Each step teaches one thing, and the arena shows it better than the words do:
    ///   - tapping comes first: four corners and a line on the ground hold on to the opponent wherever he walks, so it is plain that
    ///     the throws aim by themselves. The throw button has no ring yet, nothing invites to drag it;
    ///   - for dodging he takes aim with the same red line on the ground that every bot shows in a real match;
    ///   - only for the box the button gets its ring: the hand pulls it, and the line on the ground follows the hand.
    /// It is a small scene of its own that the menu loads over the game when PlayerProfile.NeedsTutorial, and it uses the
    /// real match (MatchMode.Tutorial). Pressing Play with the Tutorial scene open starts it too.
    /// Built by HitMaster > Build Tutorial Scene; its parts are found by name.
    /// </summary>
    public partial class Tutorial : UiView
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
        [Tooltip("The dodge step: this long his red line follows the player before he throws along it.")]
        public float takesAim = 0.75f;
        [Tooltip("Seconds between the opponent's practice throws.")]
        public float throwGap = 0.45f;
        [Tooltip("How long the red line stays where it is before the throw leaves his hand.")]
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
        BonusType _bonus;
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
            Show("Lock", false);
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
            _match.player.gameObject.SetActive(true);
            _match.enemy.gameObject.SetActive(true);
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
            _bonus = BonusFor(_me.Champion);
            _me.Damaged += OnHurt;
            _me.VolleyFired += OnThrow;
            _foe.Damaged += OnHit;
            _lessons = _guarding = true;
            if (_chat != null) _chat.gameObject.SetActive(false);
            if (_match.hudRoot != null) _match.hudRoot.SetActive(false);
            Stick(_sticks != null ? _sticks.aim : null, false);
            if (_sticks != null) _sticks.SetUltiAvailable(_me.HasUlti); // not even for one frame
            Fighter.HoldFire = true;
            if (_stand.Count > 0) yield return FlyIn();
            else
            {
                yield return null;
                for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { SetCover(1f - t / 0.3f); yield return null; }
                SetCover(0f);
            }
            if (_skip) { Tidy(); yield break; }
            _moveAge = 0f;
            Show("Skip", true);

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

        /// <summary>Played with keyboard and mouse: a computer browser.</summary>
        static bool Keys => TwinStickInput.KeyboardAndMouse;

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
            Progress(false);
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
            Coach(Keys ? "MOVE" : "DRAG TO MOVE", Keys ? "Run into the ring with WASD" : "Run into the ring");
            _ring = MakeRing(goal);
            Point(() => goal + Vector3.up * 0.3f);
            Guide(HandMove.Steer, _sticks != null ? _sticks.move : null, () => goal);
            while (!_next && Flat(_me.transform.position - goal) > 1.05f) yield return null;
            yield return Praise("NICE!");
        }

        // ---- 2: a tap is enough. He strolls, and the corners and the line stay on him: whenever the tap comes, it goes to him
        IEnumerator TapToThrow()
        {
            Begin(Step.Tap);
            Arm();
            Plain(true);
            _tapHits = 0;
            _countedVolley = -1;
            Coach(Keys ? "CLICK TO THROW" : "TAP TO THROW", "It aims for you!");
            HoldOn(true);
            Guide(HandMove.Tap, _sticks != null ? _sticks.aim : null, null);
            _strollAt = Time.time + 1.2f; // he is found standing first, then the line goes with him
            _strollTo = Post(-2.2f);
            while (!_next && _tapHits < taps)
            {
                Stroll();
                yield return null;
            }
            HoldOn(false);
            _foe.MoveInput = Vector2.zero;
            yield return Praise("HIT!", Keys ? "Click = auto aim" : "Tap = auto aim");
        }

        // ---- 3: his turn. He takes aim with the red line that every bot shows, only slower. Only real dodges count. After a hit he
        // throws a little slower and behind a player who runs: trying works soon, standing still never does
        IEnumerator Dodge()
        {
            Begin(Step.Dodge);
            Arm(false);
            Coach("DODGE!", Keys ? "Run out of the red line with A or D" : "Run out of the red line");
            Guide(HandMove.Sway, _sticks != null ? _sticks.move : null, null);
            _sides = true;
            _sidesHot = false;
            yield return Wait(0.5f);
            int dodged = 0, slow = 0, tries = 0;
            while (dodged < dodges && !_next)
            {
                while (!_foe.CanThrow && !_next) yield return null;
                if (_me.Health < _me.maxHealth * 0.6f) _me.SetNetworkHealth(_me.maxHealth); // practice doesn't hurt
                _foe.extraWindup = slowWindup + 0.12f * slow;
                _foe.projectileSpeed = _speedBefore * (1f - 0.08f * slow);
                _hurt = false;
                // the line follows the player, then it stays where it is, and he throws along it. The first time he takes longer:
                // there are words to read
                Vector3 to = ToMe(0f);
                for (float t = tries++ == 0 ? -0.8f : 0f; t < takesAim + 0.2f * slow && !_next; t += Time.deltaTime)
                {
                    to = Vector3.Lerp(to, ToMe(0.2f * slow), 1f - Mathf.Exp(-9f * Time.deltaTime));
                    TakeAim(to);
                    yield return null;
                }
                _foe.TryThrow(to.normalized, to.magnitude);
                while (_foe.IsWindingUp && !_next) yield return null;
                yield return Wait(0.1f);
                TakeAim(null);
                for (float t = 0f; t < 5f && !_next && !_hurt && !FlewPast(); t += Time.deltaTime) yield return null;
                if (_next) break;
                foreach (var p in Projectile.Active) if (p != null && p.Owner == _foe) p.Spare(_me); // a boomerang on its way back
                if (!_hurt)
                {
                    if (++dodged >= dodges) break;
                    Haptics.Play(HapticKind.Light);
                    Say("DODGED!", "Keep running left and right");
                }
                else
                {
                    slow = Mathf.Min(slow + 1, 3);
                    _sidesHot = true;
                    if (_ranWhenHurt) Say("ALMOST!", "Keep running, don't turn back");
                    else Say("OUCH!", Keys ? "Leave the red line: press A or D" : "Leave the red line: run left or right");
                    for (float t = 0f; t < 4f && InAir(_foe); t += Time.deltaTime) yield return null;
                }
                yield return Wait(throwGap);
            }
            _sides = false;
            TakeAim(null);
            _foe.extraWindup = _windupBefore;
            _foe.projectileSpeed = _speedBefore;
            _me.SetNetworkHealth(_me.maxHealth);
            yield return Praise("DODGED!");
        }

        /// <summary>From him to the player, or to a little behind a player who runs.</summary>
        Vector3 ToMe(float behind)
        {
            Vector3 to = _me.transform.position - _me.Velocity * behind - _foe.transform.position;
            to.y = 0f;
            return to;
        }

        /// <summary>Nothing he threw can still reach the player on its way out.</summary>
        bool FlewPast()
        {
            foreach (var p in Projectile.Active)
                if (p != null && p.Owner == _foe && !p.IsReturning && Vector3.Dot(_me.transform.position - p.transform.position, p.Direction) > -0.8f) return false;
            return true;
        }

        // ---- 4: a box with a bonus lands next to the player; this is what aiming is for. Now the button gets its ring
        IEnumerator Box()
        {
            Begin(Step.Box);
            Arm();
            Plain(false);
            if (_control != null) _control.boxesFirst = true;
            BonusBox box = null;
            Coach(Keys ? "HOLD TO AIM" : "DRAG TO AIM", Keys ? "Hold the mouse on the box, then let go" : "Pull towards the box, then let go");
            Guide(HandMove.Drag, _sticks != null ? _sticks.aim : null, () => box != null ? box.transform.position : _me.transform.position + Vector3.back * 3f);
            Point(() => box != null ? box.transform.position + Vector3.up * 2.5f : (Vector3?)null);
            while (!_next && !_me.HasBonus(_bonus))
            {
                if (box == null)
                {
                    yield return Wait(0.35f);
                    if (_me.HasBonus(_bonus)) break;
                    box = DropBox(_bonus);
                    if (box == null) break;
                }
                Stroll();   // he doesn't stand there like a post, and is back at the front for the fight
                yield return null;
            }
            if (box != null) box.Remove(false);
            _foe.MoveInput = Vector2.zero;
            if (_control != null) _control.boxesFirst = false;
            yield return Praise("BONUS!", "Boxes make you stronger");
        }

        // ---- 5: the first duel. One K.O. wins it, and the red arrow says who has to go down
        IEnumerator Fight()
        {
            Begin(Step.Fight);
            Arm();
            if (_me.HasBonus(_bonus)) _me.ApplyBonus(_bonus); // its whole time again: it is meant for this fight
            Coach("KNOCK HIM OUT!", Keys ? "Click until his health is empty" : "Tap until his health is empty");
            Point(OverHim, true);
            HoldOn(true);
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
                if (_coachAge > 3.4f) Show("Coach", false);
                yield return null;
            }
            HoldOn(false);
            Guide(HandMove.None, null, null);
            _pointAt = null;
            Show("Coach", false);
            Show("Skip", false);
            yield return Wait(2.3f); // the K.O. and his dance
        }

        float _throwAt, _strollAt;
        Vector3 _strollTo;

        /// <summary>
        /// The opponent of the first duel, instead of the bot: he strolls a little and now and then throws at where the player stands.
        /// </summary>
        void PlayEasy()
        {
            if (!Stroll() || Time.time < _throwAt || !_foe.CanThrow || !_me.IsAlive) return;
            _foe.MoveInput = Vector2.zero;
            Vector3 to = ToMe(0f);
            if (!_foe.TryThrow(to.normalized, to.magnitude)) return;
            _throwAt = Time.time + fightGap;
            if (RedLine == null) return;
            RedLine.SetFan(_foe, false);
            RedLine.Flash(_foe.transform, to.normalized, _foe.range, _foe.windup + _foe.extraWindup + 0.08f);
        }

        /// <summary>
        /// He walks up and down, but stands still as soon as something is thrown at him, so every tap hits. False while he stands
        /// there for that, or is busy.
        /// </summary>
        bool Stroll()
        {
            _foe.MoveInput = Vector2.zero;
            if (!_foe.IsAlive || _foe.IsWindingUp) return false;
            if (_me.IsWindingUp || InAir(_me)) { _strollAt = Time.time + 0.4f; return false; }
            if (Time.time < _strollAt) return true;
            Vector3 way = _strollTo - _foe.transform.position;
            way.y = 0f;
            if (way.magnitude > 0.25f) { _foe.MoveInput = new Vector2(way.x, way.z).normalized * fightStroll; return true; }
            _strollAt = Time.time + 0.7f;
            _strollTo = Post(_foe.transform.position.x > 0f ? -2.2f : 2.2f);
            return true;
        }

        /// <summary>Where the health bar over a fighter is.</summary>
        static readonly Vector3 AtBar = Vector3.up * 2.59f;
        Vector3? OverHim() => _foe != null && _foe.IsAlive ? _foe.transform.position + AtBar : (Vector3?)null;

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
            if (At == Step.Box && _volleyTapped) CoachLine(Keys ? "A click goes to him. Hold the mouse on the box" : "A tap goes to him. Drag towards the box");
            _beat = 1f;
        }

        /// <summary>He was hit. In the tap step only throws that aimed by themselves count, each one once.</summary>
        void OnHit(Fighter f, float amount, bool light)
        {
            _beat = 1f;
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
            Guide(HandMove.None, null, null);
            PaintHand();
            HoldOn(false);
            _lock = 0f;
            TakeAim(null);
            PaintRedLine();
            Plain(false, true);
            if (_control != null) _control.boxesFirst = false;
            _pointAt = null;
            if (_ring != null) Destroy(_ring);
            Show("Coach", false);
            Show("Lock", false);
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
                _foe.AimOverride = null;
                _foe.extraWindup = _windupBefore;
                _foe.projectileSpeed = _speedBefore;
            }
            Stick(_sticks != null ? _sticks.aim : null, true);
        }

        void Stick(VirtualStick stick, bool on)
        {
            if (_sticks != null && stick == _sticks.aim) _throws = on;
            if (stick != null && stick.baseRect != null && !Keys) stick.baseRect.gameObject.SetActive(on);
        }

        // ------------------------------------------------------------------ the name and the hero

        IEnumerator Reward()
        {
            Begin(Step.Name);
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime) { SetCover(t / 0.2f); yield return null; }
            SetCover(1f);
            if (_stand.Count > 0) ClearTheBeach();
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
            if (_stand.Count > 0) ClearTheBeach();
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

        void Coach(string title, string line)
        {
            Txt("Coach/Bubble/Title", title);
            R("Coach/Bubble/Title").anchoredPosition = new Vector2(0f, TitleUp);
            CoachLine(line);
            Show("Coach/Bubble/Done", false);
            Show("Coach", true);
            _coachAge = 0f;
        }

        /// <summary>Where the title stands with a line below it.</summary>
        const float TitleUp = 26f;

        void CoachLine(string line) => Txt("Coach/Bubble/Line", line);

        /// <summary>Other words in the same step: the bubble jumps once.</summary>
        void Say(string title, string line)
        {
            Txt("Coach/Bubble/Title", title);
            CoachLine(line);
            _coachAge = 0.08f;
        }

        /// <summary>The five marks at the foot of the bubble: how far it is. 'done' = the step that is on is done, too.</summary>
        void Progress(bool done)
        {
            int now = At - Step.Move;
            for (int i = 0; i < 5; i++)
            {
                Show("Coach/Bubble/Steps/S" + i + "/On", i < now || (i == now && done));
                Show("Coach/Bubble/Steps/S" + i + "/Now", i == now && !done);
            }
        }

        void Guide(HandMove move, VirtualStick stick, System.Func<Vector3> goal)
        {
            _move = Keys || stick == null ? HandMove.None : move;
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
            R("Coach/Bubble/Title").anchoredPosition = new Vector2(0f, line.Length > 0 ? TitleUp : 2f);
            CoachLine(line);
            Progress(true);
            Show("Coach/Bubble/Done", true);
            Show("Coach", true);
            _coachAge = 0f;
            var burst = T("Coach/Burst");
            if (burst) burst.GetComponent<UiBurst>().Fire(new Color(0.45f, 1f, 0.45f), new Color(1f, 0.9f, 0.35f));
            Haptics.Play(HapticKind.Medium);
            yield return Wait(line.Length > 0 ? 1.25f : 0.75f);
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
            CutCamera();
            if (_ring != null) _ring.transform.localScale = Vector3.one * (2.3f + 0.22f * Mathf.Sin(Time.unscaledTime * 6f));
        }

        void LateUpdate()
        {
            if (_view == null) _view = Camera.main;
            CutCamera();
            PaintArrow();
            PaintSides();
            PaintRedLine();
            PaintLock();
            PaintHand();
            PaintButtons();
        }

        // ------------------------------------------------------------------ auto aim, his aim, and the throw button

        /// <summary>The corners around the opponent and the line to him: 0 = gone, 1 = locked.</summary>
        float _lock;
        /// <summary>Auto aim has him: they are on. 'beat' = 1 at every throw and hit, and dies away.</summary>
        bool _holdsOn;
        float _beat;

        /// <summary>Shows that auto aim has the opponent: four corners around him, and the line a tap would throw along.</summary>
        void HoldOn(bool on) => _holdsOn = on;

        void PaintLock()
        {
            float dt = Time.unscaledDeltaTime;
            _beat = Mathf.MoveTowards(_beat, 0f, dt * 4.5f);
            // while the thumb aims by itself, auto aim lets go of him
            bool on = _holdsOn && _foe != null && _foe.IsAlive && _match.MatchLive && !(_sticks != null && _sticks.AimManual);
            _lock = Mathf.MoveTowards(_lock, on ? 1f : 0f, dt / (on ? 0.3f : 0.2f));
            Show("Lock", _lock > 0f);
            if (_lock <= 0f || _foe == null) return;
            Vector3 him = _foe.transform.position;
            if (ToLayer(_view, him + Vector3.up * 0.78f, out var at)) R("Lock").anchoredPosition = at;
            // they snap onto him from outside; when they let go they fly apart
            var corners = R("Lock/Corners");
            corners.localScale = Vector3.one * ((on ? Mathf.Lerp(2.1f, 1f, Pop(_lock)) : Mathf.Lerp(1.5f, 1f, _lock)) * (1f + 0.02f * Mathf.Sin(Time.unscaledTime * 5f) - 0.13f * _beat));
            SetAlpha(corners, on ? Mathf.Clamp01(_lock * 2f) : _lock);
            bool word = on && At == Step.Tap;   // the last fight has the red arrow there
            Show("Lock/Tag", word);
            if (word)
            {
                var tag = R("Lock/Tag");
                tag.localScale = Vector3.one * Mathf.Max(0.001f, Pop((_lock - 0.35f) / 0.65f));
                if (ToLayer(_view, him + AtBar, out var bar)) tag.anchoredPosition = Vector2.up * (bar.y - R("Lock").anchoredPosition.y + 54f);
            }
            // the line on the ground, as long as there is something to throw
            if (!on || _control == null || _control.indicator == null || Fighter.HoldFire || !_me.IsAlive || _me.Ammo < 1f || _me.IsWindingUp || InAir(_me)) return;
            Vector3 way = him - _me.transform.position;
            way.y = 0f;
            _control.indicator.Show(_me.transform.position, way, Mathf.Max(0.5f, (way.magnitude - 0.5f) * Ease(_lock)), true, true);
        }

        /// <summary>The line on the ground where the opponent aims: the same one every bot shows in a match.</summary>
        AimIndicator RedLine => _match != null && _match.enemyAI != null ? _match.enemyAI.telegraph : null;
        Vector3? _aimsAt;
        bool _redLine;

        /// <summary>He aims that way (and looks there), or no longer.</summary>
        void TakeAim(Vector3? way)
        {
            _aimsAt = way;
            if (_foe != null) _foe.AimOverride = way;
        }

        void PaintRedLine()
        {
            var line = RedLine;
            if (line == null) return;
            if (!_aimsAt.HasValue)
            {
                if (_redLine) line.Hide();
                _redLine = false;
                return;
            }
            _redLine = true;
            line.owner = Team.Enemy;
            line.SetShot(false);
            line.SetFan(_foe, false);
            line.Show(_foe.transform.position, _aimsAt.Value, _foe.range, true);
        }

        /// <summary>The throw button without its ring: a button to tap, nothing to pull. The ring opens around it with the first own aim.</summary>
        bool _plain;
        float _ringOpen = 1f, _moveAge = 9f, _aimAge = 9f;
        bool _aimWas;
        /// <summary>The throw button is there: not while the player only has to run.</summary>
        bool _throws;
        ControlsLook _look;

        void Plain(bool on, bool now = false)
        {
            _plain = on;
            if (on || now) _ringOpen = on ? 0f : 1f;
            if (now) { _moveAge = _aimAge = 9f; PaintButtons(); }
        }

        /// <summary>Both thumb buttons pop up when they come, and the ring opens around the throw button.</summary>
        void PaintButtons()
        {
            if (_sticks == null || Keys || (!_lessons && _aimAge < 9f)) return;
            float dt = Time.unscaledDeltaTime;
            _moveAge += dt;
            _aimAge += dt;
            // the sticks put themselves back whenever the controls come on (TwinStickInput.ApplyInputMode)
            var button = _sticks.aim.baseRect.gameObject;
            if (_lessons && button.activeSelf != _throws) button.SetActive(_throws);
            bool aim = button.activeInHierarchy;
            if (aim && !_aimWas && _lessons) _aimAge = 0f;
            _aimWas = aim;
            _ringOpen = Mathf.MoveTowards(_ringOpen, _plain ? 0f : 1f, dt / 0.4f);
            if (_moveAge < 1f + dt || _moveAge >= 9f) _sticks.move.baseRect.localScale = Vector3.one * Mathf.Max(0.001f, Pop(_moveAge / 0.35f));
            _sticks.aim.baseRect.localScale = Vector3.one * (Mathf.Max(0.001f, Pop(_aimAge / 0.35f)) * Mathf.Lerp(1.3f, 1f, Ease(_ringOpen)));
            var ring = _sticks.aim.baseRect.Find("Base");
            if (ring == null) return;
            ring.localScale = Vector3.one * (_ringOpen >= 1f ? 1f : Mathf.Lerp(0.45f, 1f, Pop(_ringOpen)));
            SetAlpha(ring, Mathf.Clamp01(_ringOpen * 2f));
            if (_look == null) _sticks.TryGetComponent(out _look);
            if (_look != null) _look.ringSize = Mathf.Lerp(0.54f, 1f, _ringOpen);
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
            arrow.anchoredPosition = p + Vector2.up * ((_target ? 60f : 44f) + 14f * hop);
            arrow.localScale = Vector3.one;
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

        /// <summary>The knob that the hand pulls along while it shows how.</summary>
        VirtualStick _shown;

        void PaintHand()
        {
            // while the thumb does it, nobody has to show it
            bool on = _move != HandMove.None && _stick != null && !_stick.Held && _stick.baseRect.gameObject.activeInHierarchy && _handAge > 0.35f;
            Show("Hand", on);
            if (_shown != null && (!on || _shown != _stick))
            {
                if (!_shown.Held) _shown.knob.anchoredPosition = Vector2.zero;
                _shown = null;
            }
            if (!on) return;
            var hand = R("Hand");
            var finger = R("Hand/Finger");
            var ring = R("Hand/Ring");
            ScreenToLayer(StickOnScreen(_stick), out var home);
            float reach = _stick.radius, press = 0f, fade = 1f;
            Vector2 offset = Vector2.zero;
            if (_move == HandMove.Tap)
            {
                float t = Mathf.Repeat(_handAge, 1.05f) / 1.05f;
                press = Mathf.Clamp01(1f - Mathf.Abs(t - 0.36f) / 0.13f);
                float run = Mathf.Clamp01((t - 0.36f) / 0.5f);
                ring.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.55f, Ease(run));
                SetAlpha(ring, t < 0.36f ? 0f : 0.95f * (1f - run));
                // the button gives way under the finger, and the corners answer
                if (press > 0.1f) _stick.knob.localScale = Vector3.one * (1f - 0.12f * press);
                if (press > 0.6f && _holdsOn) _beat = Mathf.Max(_beat, 0.55f);
            }
            else if (_move == HandMove.Sway)
            {
                press = 1f;
                offset = Vector2.right * (reach * Mathf.Sin(_handAge * 4.2f));
                SetAlpha(ring, 0f);
            }
            else
            {
                // press, pull, wait a moment, let go
                const float Round = 1.9f;
                float t = Mathf.Repeat(_handAge, Round) / Round;
                press = Mathf.Clamp01(t / 0.1f) * (1f - Mathf.Clamp01((t - 0.72f) / 0.06f));
                float pull = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.14f) / 0.3f));
                bool holds = t < 0.75f;
                offset = Aim() * (reach * pull);
                fade = Mathf.Clamp01(t / 0.08f) * (1f - Mathf.Clamp01((t - 0.88f) / 0.12f));
                float run = Mathf.Clamp01((t - 0.75f) / 0.2f);
                ring.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.3f, Ease(run));
                SetAlpha(ring, holds || _move != HandMove.Drag ? 0f : 0.95f * (1f - run));
                // the line on the ground does what the hand does
                if (_move == HandMove.Drag && holds && pull > 0.04f && _control != null && _control.indicator != null && _me != null && _me.IsAlive)
                {
                    Vector3 way = _handGoal() - _me.transform.position;
                    way.y = 0f;
                    _control.indicator.Show(_me.transform.position, way, Mathf.Max(0.4f, way.magnitude * pull), true, pull > 0.97f);
                }
                if (!holds)
                {
                    _stick.knob.anchoredPosition = Vector2.zero;
                    _shown = null;
                }
            }
            if (_move != HandMove.Tap && press > 0.5f)
            {
                _stick.knob.anchoredPosition = offset;
                _shown = _stick;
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

        float _cover;

        void SetCover(float a)
        {
            _cover = a = Mathf.Clamp01(a);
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
