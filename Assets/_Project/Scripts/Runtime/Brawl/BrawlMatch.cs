using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The Arena mode: four teams of two, last team standing. (In the code it is called Brawl, because Arena is the place a duel is fought in.)
    ///   Base   : everyone is on one round stage, each team in its own part, and trains. Three cards lie on the table: in the first round one of
    ///            them is free, later each has its price, and a new one comes for one that was bought. The player can hide them and train.
    ///   Fights : two battles at the same time, two against two, nobody comes back. Whoever loses costs the team health, more every round.
    ///            With three teams left the one without an opponent fights the team that is out, as ghosts, and nothing is at stake.
    /// Everybody starts as a level 1 hero without anything from outside, and gets stronger only by what he picks and buys here.
    /// The player's partner is a bot, or a friend on another phone (see BrawlMatch.Online). Three or four players are two teams. All others are bots.
    /// </summary>
    public partial class BrawlMatch : MonoBehaviour
    {
        /// <summary>What a lost fight costs, round by round. With it the player's match has about 6 rounds (it was 7 with 15, 20, 25...).</summary>
        public static readonly int[] Loss = { 20, 25, 30, 35, 40, 50, 60, 80, 100 };
        public static int LossIn(int round) => Loss[Mathf.Clamp(round - 1, 0, Loss.Length - 1)];
        /// <summary>Tokens: at the start, after every round (and more each round), for a win, for each win in a row on top, and for a loss.</summary>
        const int StartTokens = 60, RoundTokens = 130, MoreTokens = 20, WinTokens = 50, StreakTokens = 25, StreakMost = 100, LossTokens = 30;
        /// <summary>
        /// And for a round in which somebody bought nothing: he took the risk to be weaker now and stronger later (the user's idea, 26 Dec 2026).
        /// Only a bit, so that waiting for a prism is another way to play and not the only one.
        /// </summary>
        public const int SaveTokens = 40;
        /// <summary>Everybody gets this much more health every round. Damage grows faster than health with what people pick, and later fights would be over in a moment.</summary>
        public const float RoundHealth = 0.07f;
        /// <summary>Seconds at the base: before the first fight, before every other one, and the least that is left once the other fight is over.</summary>
        const float FirstTime = 20f, BaseTime = 20f, LeastTime = 5f;
        static readonly Vector3 SecondAt = new Vector3(60f, 0f, 0f), BaseAt = new Vector3(-60f, 0f, 0f);

        static readonly string[] Names = { "BLUE", "ORANGE", "GREEN", "PINK" };
        static readonly Color[] Colors = { new Color(0.2f, 0.62f, 1f), new Color(1f, 0.55f, 0.13f), new Color(0.35f, 0.86f, 0.32f), new Color(1f, 0.38f, 0.72f) };

        /// <summary>The one that is being played, null otherwise.</summary>
        public static BrawlMatch Now { get; private set; }

        public MatchManager match;
        public LobbyMenu lobby;
        public BrawlKit kit;
        public readonly BrawlTeam[] teams = new BrawlTeam[4];
        public BrawlHero me;
        /// <summary>The round that is being fought, or comes next while everybody is at the base.</summary>
        public int round = 1;
        /// <summary>Seconds until the next fight.</summary>
        public float clock;
        public bool AtBase { get; private set; }
        public bool Ready { get; private set; }
        /// <summary>The fight the camera follows although the player isn't in it.</summary>
        public BrawlFight Watching { get; private set; }
        public readonly List<BrawlFight> fights = new List<BrawlFight>();
        /// <summary>The first round: one of the three cards is a present, and then the table is empty.</summary>
        public bool Free => round == 1;
        /// <summary>The cards cover the training ground.</summary>
        public bool CardsOpen => _ui != null && _ui.CardsOpen;
        /// <summary>The four teams as this phone shows them: the player's own one first, in front at the base, then round to the left.</summary>
        public readonly BrawlTeam[] order = new BrawlTeam[4];
        public int PlaceOf(BrawlTeam t) => (t.index - me.team.index + 4) % 4;
        /// <summary>Who fights whom in the round that comes next. Teams that rest are not in it.</summary>
        public readonly List<BrawlTeam[]> pairs = new List<BrawlTeam[]>();
        /// <summary>For tests: a bot plays for the player, and nothing waits for a finger.</summary>
        public static bool Auto;
        public static event System.Action<BrawlFight> Fought;
        public static event System.Action<BrawlMatch> Ended;

        BrawlUi _ui;
        BrawlBase _home;
        Arena _second;
        ArenaDirector _director2;
        TeamCourt _court;
        StageSelector _stages;
        CameraShake _rig;
        GameObject _root, _copy;
        readonly List<BrawlHero> _all = new List<BrawlHero>();
        readonly Dictionary<GameObject, bool> _hud = new Dictionary<GameObject, bool>();
        readonly List<GameObject> _made = new List<GameObject>();
        int _stage = -1;
        float _started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Now = null; Auto = false; Fought = null; Ended = null; }

        // ------------------------------------------------------------------ opening and closing

        /// <summary>The menu starts it. The menu's own screen is already covered or hidden. On a friend's phone with the heroes the host picked.</summary>
        public static bool Open(LobbyMenu lobby, List<NetSession.ArenaHero> told = null)
        {
            if (Now != null) return false;
            var kit = Resources.Load<BrawlKit>(BrawlKit.Path);
            if (kit == null || lobby == null || lobby.match == null || lobby.match.court == null) { Debug.LogWarning("Arena mode: something is missing. HitMaster > Art > Build the base of the Arena mode."); return false; }
            var go = new GameObject("Arena mode");
            Now = go.AddComponent<BrawlMatch>();
            Now.lobby = lobby;
            Now.match = lobby.match;
            Now.kit = kit;
            Now._net = lobby.net != null && lobby.net.InArena ? lobby.net : null;
            Now._told = told;
            Now.Begin();
            return true;
        }

        void Begin()
        {
            _court = match.court;
            _stages = _court.stages;
            _rig = _court.cameraRig;
            _started = Time.realtimeSinceStartup;
            match.BeginBrawl();
            Invite();
            RememberHud();      // (before the screens of the mode: they switch the quick chat off, and it has to come back for the next match)
            _ui = BrawlUi.Put(this);
            _ui.Loading(true);
            StartCoroutine(Run());
        }

        /// <summary>The teams: the player and a partner first, everybody else is a bot with a name, a style and a hero of its own.</summary>
        void Invite()
        {
            if (Follows) { Meet(_told); LineUp(); return; }
            var people = BotPeople.Crowd(7, PlayerRank.Trophies);
            me = new BrawlHero { you = true, human = true, name = string.IsNullOrEmpty(PlayerProfile.Name) ? "YOU" : PlayerProfile.Name, look = Skins.Mine };
            var players = new List<BrawlHero> { me };
            if (Online) Welcome(players);
            var used = new HashSet<int>();
            foreach (var h in players) used.Add(h.Hero);
            int next = 0;
            for (int t = 0; t < 4; t++)
            {
                var team = teams[t] = new BrawlTeam { index = t, name = Names[t], color = Colors[t] };
                for (int seat = 0; seat < 2; seat++)
                {
                    // the players two by two. Whoever is left over has a bot at his side
                    var h = team.heroes[seat] = _all.Count < players.Count ? players[_all.Count] : new BrawlHero();
                    h.team = team;
                    h.seat = seat;
                    h.tokens = StartTokens;
                    _all.Add(h);
                    if (h.human) continue;
                    h.person = people[next++];
                    h.name = h.person.name;
                    // every hero once, as long as there are enough for the player's level; never two of the same in one team
                    int mate = seat == 1 ? team.heroes[0].Hero : -1, hero = Champions.RandomForBot(mate);
                    for (int i = 0; i < 40 && used.Contains(hero); i++) hero = Champions.RandomForBot(mate);
                    used.Add(hero);
                    h.look = Skins.ForBot(hero);
                }
            }
            LineUp();
            if (Online) TellHeroes();
        }

        void LineUp() { for (int i = 0; i < 4; i++) order[i] = teams[(me.team.index + i) % 4]; }

        /// <summary>Everything as it was. Called for every way out.</summary>
        public void Close()
        {
            if (Now != this) return;
            Now = null;
            StopAllCoroutines();
            foreach (var fight in fights) fight.Sweep();
            fights.Clear();
            Fighter.HoldFire = false;
            _net = null;
            foreach (var h in _all)
            {
                var f = h.body;
                if (f == null) continue;
                f.isRemote = false;
                f.ground = null;
                f.perks = null;
                f.safe = f.chained = false;
                f.leash = 0f;
                f.swell = f.might = f.armour = 1f;
                f.secondWind = 0f;
                f.Unghost();
                f.ultiUnlocked = true;
                f.extraWindup = 0f;
                f.gameObject.SetActive(true);
                if (h.brain != null) { h.brain.calm = 1f; h.brain.enabled = false; }
                if (h.you && h.brain != null) Destroy(h.brain);
            }
            match.player.team = _court.ally.team = Team.Player;
            match.enemy.team = _court.rival.team = Team.Enemy;
            match.player.opponent = match.enemy;
            match.enemy.opponent = match.player;
            if (_rig != null) { _rig.look = null; _rig.focus = Vector3.zero; _rig.TeamView = false; }
            if (GameFeel.Instance != null) { GameFeel.Instance.focus = Vector3.zero; GameFeel.Instance.mute = null; }
            Bars(false);
            foreach (var pair in _hud) if (pair.Key != null) pair.Key.SetActive(pair.Value);
            foreach (var go in _made) if (go != null) Destroy(go);
            ShowCourt(false);
            Sea(true);
            if (_copy != null) Destroy(_copy);
            if (_root != null) Destroy(_root);
            if (_ui != null) Destroy(_ui.gameObject);
            match.StopMatch();
            Destroy(gameObject);
        }

        public void Leave()
        {
            bool walksOut = Online && !_over;
            // whoever is out has earned his place already, and doesn't have to watch his friends to the end
            if (!_over && me.team != null && me.team.Out) Earn();
            Close();
            // the friend goes on with a bot. After the end the party stays together
            if (walksOut) lobby.ShowMenu(null);
            else lobby.BackToMenu();
        }
        bool _over;

        void OnDestroy() { if (Now == this) Now = null; }

        // ------------------------------------------------------------------ building it

        /// <summary>A bit in every frame, behind the loading screen.</summary>
        IEnumerator Build()
        {
            _root = new GameObject("Arena mode stage");
            // the second arena first: from then on everybody asks which one he stands in
            _second = Arena.Instance.Twin(SecondAt);
            _second.transform.SetParent(_root.transform, true);
            _home = Instantiate(kit.stage, BaseAt, Quaternion.identity, _root.transform);
            yield return null;
            _director2 = _second.gameObject.AddComponent<ArenaDirector>();
            _director2.boxPrefab = match.director.boxPrefab;
            _director2.trapPrefab = match.director.trapPrefab;
            _director2.blockerPrefab = match.director.blockerPrefab;
            _director2.place = _second;
            _director2.CountFrom(100000);
            HideHud();
            ShowCourt(true);

            // ---- eight bodies: the four of the scene, and four more like them
            var spare = new Queue<Fighter>(new[] { match.enemy, _court.rival });
            for (int i = 0; i < _all.Count; i++)
            {
                var h = _all[i];
                // (the player's own body is his, wherever he stands in the list)
                h.body = h == me ? match.player : h.team == me.team ? _court.ally : spare.Count > 0 ? spare.Dequeue() : Copy(_court.rival);
                h.body.gameObject.SetActive(true);
                var mind = h.body.GetComponent<EnemyAI>();
                if (mind != null) mind.enabled = false;
                h.brain = h.remote || (h.you && !Auto) ? null : mind;
                if (h.you && Auto) h.brain = OwnBot(h.body);
                if (h.brain != null)
                {
                    h.brain.enabled = false;
                    if (h.person != null) h.brain.Meet(h.person, PlayerRank.BotSkill);
                    else h.brain.Meet(null, PlayerRank.BotSkill);
                }
                h.bar = Bar(h);
                h.body.extraWindup = 0f;
                yield return null;
            }
            foreach (var d in _home.dummies)
            {
                d.team = Team.Enemy;
                d.ground = new Spot { at = d.transform.position };
                d.rises = true;
                d.controlLocked = true;
                d.maxHealth = 150f;
                d.Heal(1000f);
                d.Rose += DummyFell;
            }
            var bar = CopyBar(_court.rivalHud, _home.dummies[0]);
            _dummyBar = bar.gameObject;
            // (last: the bars are copies of each other)
            foreach (var h in _all) _made.Add(ReviveSign.On(h.bar, h.body, kit).gameObject);
            Lay();
            foreach (var t in teams) SendHome(t);
            if (Online) Connect();
        }

        GameObject _dummyBar;

        /// <summary>A place to stand on and nothing else.</summary>
        class Spot : IGround
        {
            public Vector3 at;
            public Vector3 Clamp(Vector3 p) => at;
            public Vector3 AnyPoint() => at;
            public Vector3 Middle => at;
        }

        Fighter Copy(Fighter of)
        {
            var go = Instantiate(of.gameObject, _root.transform);
            go.name = "Arena hero";
            // what the original holds was copied, too, and the copy doesn't know it
            foreach (var part in go.GetComponentsInChildren<Transform>(true)) if (part != null && part.name == "HeldWeapon") DestroyImmediate(part.gameObject);
            var f = go.GetComponent<Fighter>();
            f.KnowModelFrom(of);
            var ai = go.GetComponent<EnemyAI>();
            if (ai.telegraph != null)
            {
                ai.telegraph = Instantiate(ai.telegraph, _root.transform);
                ai.telegraph.gameObject.SetActive(true);
            }
            return f;
        }

        /// <summary>For tests: the player's fighter with a bot's head.</summary>
        EnemyAI OwnBot(Fighter f)
        {
            var ai = f.GetComponent<EnemyAI>();
            if (ai == null)
            {
                ai = f.gameObject.AddComponent<EnemyAI>();
                ai.enabled = false;
                ai.fighter = f;
            }
            match.playerController.enabled = false;
            return ai;
        }

        static void DummyFell(Fighter d)
        {
            if (GameFeel.Instance == null || GameFeel.Instance.Far(d.transform.position)) return;
            GameFeel.Instance.Popup("K.O.!", d.transform.position + Vector3.up * 2.6f, new Color(1f, 0.85f, 0.2f), 1.3f);
            GameFeel.Instance.PlayExplosion(d.transform.position, 1.2f, Team.Player, false);
        }

        // ---- health bars: the scene has four, the others are copies

        Sprite _blueBar, _redBar;
        Color _blueInk, _redInk;
        static readonly Color GhostBar = new Color(0.72f, 0.86f, 1f);

        FighterHud Bar(BrawlHero h)
        {
            if (_blueBar == null)
            {
                var b = _court.allyHud.fill.GetComponent<Image>();
                var r = _court.rivalHud.fill.GetComponent<Image>();
                if (b != null) { _blueBar = b.sprite; _blueInk = b.color; }
                if (r != null) { _redBar = r.sprite; _redInk = r.color; }
            }
            if (h.body == _court.ally) return _court.allyHud;
            if (h.body == _court.rival) return _court.rivalHud;
            if (h.body == match.player || h.body == match.enemy)
                foreach (var hud in _court.allyHud.transform.parent.GetComponentsInChildren<FighterHud>(true))
                    if (hud.fighter == h.body) return hud;
            return CopyBar(_court.rivalHud, h.body);
        }

        FighterHud CopyBar(FighterHud of, Fighter f)
        {
            bool on = of.gameObject.activeSelf;
            of.gameObject.SetActive(false);
            var bar = Instantiate(of, of.transform.parent);
            of.gameObject.SetActive(on);
            bar.fighter = f;
            bar.partner = null;
            _made.Add(bar.gameObject);
            return bar;
        }

        /// <summary>Blue for the side at the bottom of the screen, red for the other one.</summary>
        void Bars(bool on)
        {
            foreach (var h in _all)
            {
                if (h.bar == null) continue;
                var fill = h.bar.fill.GetComponent<Image>();
                bool blue = h.body.team == Team.Player;
                if (fill != null) { fill.sprite = blue ? _blueBar : _redBar; fill.color = on && h.team.Out ? GhostBar : blue ? _blueInk : _redInk; }
                Ring(h.body, !on ? (Color?)null : h.body.safe ? h.team.color : blue ? new Color(0.25f, 0.72f, 1f) : new Color(1f, 0.32f, 0.3f));
                bool seen = on && !h.body.safe && h.body.gameObject.activeInHierarchy;
                if (h.bar.gameObject.activeSelf != seen) h.bar.gameObject.SetActive(seen);
            }
            if (_dummyBar != null) _dummyBar.SetActive(on && AtBase && _ui != null && _ui.Training);
        }

        static readonly int RingColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _ringInk;

        /// <summary>The ring under a hero: his team's colour at the base, blue or red in a fight. Nothing = as in the scene.</summary>
        void Ring(Fighter f, Color? color)
        {
            var ring = f.transform.Find("TeamRing");
            if (ring == null || !ring.TryGetComponent<Renderer>(out var r)) return;
            if (!color.HasValue) { r.SetPropertyBlock(null); return; }
            if (_ringInk == null) _ringInk = new MaterialPropertyBlock();
            _ringInk.SetColor(RingColor, color.Value);
            r.SetPropertyBlock(_ringInk);
        }

        static readonly HashSet<string> Stay = new HashSet<string> { "Shade", "HealthBars", "Returns" };

        /// <summary>What of the match's screen was there before: Close puts it back.</summary>
        void RememberHud()
        {
            foreach (Transform t in match.hudRoot.transform) _hud[t.gameObject] = t.gameObject.activeSelf;
            // the bars over the heads are switched on and off one by one
            foreach (var bar in match.hudRoot.GetComponentsInChildren<FighterHud>(true)) if (bar.followFighter) _hud[bar.gameObject] = bar.gameObject.activeSelf;
        }

        void HideHud()
        {
            foreach (Transform t in match.hudRoot.transform) if (!Stay.Contains(t.name)) t.gameObject.SetActive(false);
            match.hudRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ the two courts

        void ShowCourt(bool on)
        {
            var arena = Arena.Instance;
            _court.extras.SetActive(on);
            arena.playerIsland.gameObject.SetActive(!on);
            arena.enemyIsland.gameObject.SetActive(!on);
            if (on) return;
            _court.Lay(-1);
            _stages.Apply(_stages.Current);
        }

        int _nextStage;

        void PickCourt()
        {
            var open = new List<int>();
            for (int i = 0; i < _stages.stages.Length; i++) if (!_stages.stages[i].eventOnly && i != _stage) open.Add(i);
            _nextStage = open[Random.Range(0, open.Count)];
        }

        /// <summary>Another map every round, the same one for both battles.</summary>
        void NextCourt()
        {
            _stage = _nextStage;
            _stages.Apply(_stage);
            var arena = Arena.Instance;
            arena.Shape = _second.Shape = CourtShape.Rectangle;
            arena.playerIsland.gameObject.SetActive(false);
            arena.enemyIsland.gameObject.SetActive(false);
            _court.Lay(_stage);

            if (_copy != null) Destroy(_copy);
            _copy = null;
            if (pairs.Count < 2) return;
            _copy = new GameObject("Second court");
            _copy.transform.position = SecondAt;
            var around = _stage < _court.wide.Length ? _court.wide[_stage] : null;
            if (around != null) Instantiate(around, _copy.transform).transform.localPosition = Vector3.zero;
            foreach (var court in _court.courts)
            {
                var twin = Instantiate(court, _copy.transform);
                twin.transform.localPosition = court.transform.position;
                twin.transform.localRotation = court.transform.rotation;
                twin.transform.localScale = court.transform.lossyScale;
                _court.Paint(twin, _stage, court.transform.position.z < 0f);
            }
        }

        // ------------------------------------------------------------------ the camera

        /// <summary>With the cards over the lower half of the screen: the player's part of the base above them. Without: the whole base in the middle, like a match.</summary>
        static readonly CameraShake.Look OverCards = new CameraShake.Look { z = -5f, pitch = 52f, wide = 12.5f, lift = 0.1f },
            WholeBase = new CameraShake.Look { z = -5f, pitch = 52f, wide = 13f, lift = -0.085f };

        void LookAtBase()
        {
            Watching = null;
            Sea(false);
            _rig.TeamView = false;
            _rig.focus = BaseAt;
            _rig.look = _ui != null && _ui.CardsOpen ? OverCards : WholeBase;      // it glides from one to the other
            if (GameFeel.Instance == null) return;
            GameFeel.Instance.focus = BaseAt;
            GameFeel.Instance.mute = NotMine;
        }

        /// <summary>The sea of the map reaches under the base, which stands in a hall of its own.</summary>
        void Sea(bool on) { if (_stages != null && _stages.water != null) _stages.water.enabled = on; }

        /// <summary>At the base only what happens in the player's own part has numbers and shakes the screen.</summary>
        static bool NotMine(Vector3 p)
        {
            p -= BaseAt;
            return p.z > -Mathf.Abs(p.x) * 0.98f;
        }

        void LookAtFight(BrawlFight fight)
        {
            Sea(true);
            _rig.look = null;
            _rig.TeamView = true;
            _rig.focus = fight.arena.transform.position;
            if (GameFeel.Instance == null) return;
            GameFeel.Instance.focus = _rig.focus;
            GameFeel.Instance.mute = null;
        }

        /// <summary>The player opened the cards or hid them.</summary>
        public void Trained()
        {
            if (AtBase && Watching == null) LookAtBase();
            match.controlsRoot.SetActive(AtBase && Watching == null && _ui.Training);
            Bars(true);
        }

        // ------------------------------------------------------------------ at the base

        void SendHome(BrawlTeam t)
        {
            int place = PlaceOf(t);
            var part = _home.Of(place);
            // players who are out stay as ghosts for as long as their friends are in: they can train, watch, and maybe fight once more
            bool here = !t.Out || t.Human;
            foreach (var h in t.heroes)
            {
                var f = h.body;
                f.gameObject.SetActive(here);
                f.safe = true;
                f.ghost = t.Out ? kit.ghostMaterial : null;
                if (!here) continue;
                f.team = Team.Player;
                f.ground = part;
                f.leash = 6.5f;
                h.Dress();
                f.ResetForRound(part.At(6.5f, h.seat == 0 ? -1.5f : 1.5f));
                f.opponent = _home.dummies[place];
                _home.dummies[place].opponent = (t == me.team ? me : t.heroes[0]).body;     // it looks at you
                f.transform.rotation = Quaternion.LookRotation(-part.away);
                if (h.brain != null)
                {
                    h.brain.enabled = true;
                    h.brain.calm = 3f;
                    h.brain.ResetTimers();
                }
            }
            _home.Paint(order, Next(me.team));
            Bars(true);
        }

        /// <summary>Whom this team fights next, null = it rests.</summary>
        public BrawlTeam Next(BrawlTeam of)
        {
            foreach (var p in pairs)
            {
                if (p[0] == of) return p[1];
                if (p[1] == of) return p[0];
            }
            return null;
        }

        public BrawlFight FightOf(BrawlTeam team)
        {
            foreach (var f in fights) if (f.Has(team)) return f;
            return null;
        }

        public int Alive
        {
            get
            {
                int n = 0;
                foreach (var t in teams) if (!t.Out) n++;
                return n;
            }
        }

        /// <summary>For the clocks at the base: they stand still while the debug panel holds the game, and don't run on while the phone is asleep.</summary>
        static float Dt => Time.timeScale > 0f ? Mathf.Min(0.1f, Time.unscaledDeltaTime) : 0f;

        /// <summary>Anybody in this match has this card.</summary>
        public bool Somebody(string id)
        {
            foreach (var t in teams) if (t != null && t.Has(id)) return true;
            return false;
        }

        /// <summary>One more lost fight and this team is out. (Against ghosts there is nothing to lose.)</summary>
        public bool InDanger(BrawlTeam t) => !t.Out && t.hp <= LossIn(round) && !Haunted(t);

        /// <summary>This team fights one that is out already, or is the one that is out. (Whoever drops out in a real fight doesn't make it one afterwards.)</summary>
        public bool Haunted(BrawlTeam t)
        {
            var fight = FightOf(t);
            if (fight != null && fight.round == round) return fight.ghosts != null;
            var foe = Next(t);
            return foe != null && (t.Out || foe.Out);
        }

        /// <summary>The match is over for everybody here: one team is left, or all that are left are bots.</summary>
        public bool Over
        {
            get
            {
                bool players = false;
                foreach (var t in teams) players |= t.Human && !t.Out;
                return !players || Alive < 2;
            }
        }

        /// <summary>Everybody meets everybody in turn. With three teams one has no opponent, the one that had none least often: it fights the team that is out.</summary>
        void Pair()
        {
            pairs.Clear();
            var inn = new List<BrawlTeam>();
            foreach (var t in teams) if (!t.Out) inn.Add(t);
            if (inn.Count == 4)
            {
                int r = (round - 1 + _turn) % 3;
                pairs.Add(new[] { teams[0], teams[r + 1] });
                var rest = new List<BrawlTeam>();
                for (int i = 1; i < 4; i++) if (i != r + 1) rest.Add(teams[i]);
                pairs.Add(rest.ToArray());
            }
            else if (inn.Count == 3)
            {
                var rests = inn[0];
                foreach (var t in inn) if (t.rests < rests.rests || (t.rests == rests.rests && Random.value < 0.5f)) rests = t;
                rests.rests++;
                inn.Remove(rests);
                pairs.Add(inn.ToArray());
                // (between two teams of bots there would be nobody who sees it: there the one simply rests)
                foreach (var t in teams) if (t.Out && (t.Human || rests.Human)) pairs.Add(new[] { rests, t });
            }
            else if (inn.Count == 2) pairs.Add(inn.ToArray());
        }
        int _turn;

        // ---- the cards

        /// <summary>The player takes this card: the present of the first round, or for its price. False = he can't pay it.</summary>
        public bool Take(int i)
        {
            if (!AtBase || me.cards == null || i < 0 || i >= me.cards.Length) return false;
            if (!Free) return Purchase(me, i);
            Give(me, me.cards[i]);
            me.cards = null;
            return true;
        }

        /// <summary>He bought nothing in this round, so he gets something on top after it.</summary>
        static bool Saved(BrawlHero h, int of) => of > 1 && h.bought != of;
        /// <summary>The player still gets the tokens for a round without buying.</summary>
        public bool Saving => !Free && !me.team.Out && Saved(me, round);
        /// <summary>He got them after the last round (the table shows it once).</summary>
        public bool gotSaved;

        /// <summary>Another card in this place. That works once a round for each of the three.</summary>
        public bool Reroll(int i) => AtBase && Swap(me, i);

        bool Swap(BrawlHero h, int i)
        {
            if (h.cards == null || h.cards[i].swapped) return false;
            h.cards[i] = Perks.Draw(h, Free ? Perks.RoundOf(round - 1) : (PerkKind?)null, round, h.cards);
            h.cards[i].swapped = true;
            return true;
        }

        /// <summary>There is something on the player's table for him: a present, a card he can pay, or a reroll that may bring one.</summary>
        public bool CanTake
        {
            get
            {
                if (me.cards == null) return false;
                if (Free) return true;
                foreach (var o in me.cards) if (o.Price <= me.tokens || (!o.swapped && me.tokens >= Perks.Prices[0])) return true;
                return false;
            }
        }

        bool Purchase(BrawlHero h, int i)
        {
            var o = h.cards != null ? h.cards[i] : null;
            if (o == null || h.tokens < o.Price) return false;
            h.tokens -= o.Price;
            h.bought = round;
            bool swapped = o.swapped;
            Give(h, o);
            h.cards[i] = Perks.Draw(h, null, round, h.cards);
            h.cards[i].swapped = swapped;     // the reroll belongs to the place, not to the card
            // and what lies beside it is of no use to him any more: two at once, now that he throws three
            for (int k = 0; k < h.cards.Length; k++)
            {
                if (k == i || Perks.Open(h, h.cards[k].perk)) continue;
                swapped = h.cards[k].swapped;
                h.cards[k] = Perks.Draw(h, null, round, h.cards);
                h.cards[k].swapped = swapped;
                if (h.you) _ui.Changed(k);
            }
            return true;
        }

        /// <summary>What was in the player's MYSTERY CARD. The table shows it for a moment and takes it from here.</summary>
        public PerkOffer surprise;

        void Give(BrawlHero h, PerkOffer o)
        {
            if (o.perk.id == Perks.Mystery)
            {
                o = Perks.Surprise(h, round, h.cards);
                if (h.you) surprise = o;
            }
            h.Take(o);
            TellCard(h, o);
            if (h.body == null || !h.body.safe || h.team.Out) return;
            h.Dress();
            var feel = GameFeel.Instance;
            h.body.Punch(0.3f, 0.45f);
            if (feel != null && h.you) feel.Spawn(feel.burstVfx, h.body.transform.position + Vector3.up * 0.1f, Quaternion.identity, BrawlUi.TierColor(o.tier));
        }

        /// <summary>Bots take their cards once a round, as soon as they are back from their fight.</summary>
        void ShopOnce(BrawlHero h)
        {
            if ((h.you && !Auto) || h.remote || h.team.Out || h.shopped == round) return;
            h.shopped = round;
            BotShops(h);
        }

        /// <summary>A bot has the same three cards, prices and rerolls as the player, and chooses like somebody who knows roughly what is good.</summary>
        void BotShops(BrawlHero h)
        {
            h.cards = Perks.Deal(h, Perks.RoundOf(round - 1), round);
            if (Free) Give(h, Best(h, h.cards, int.MaxValue));
            else
                for (int turn = 0; turn < 12; turn++)
                {
                    // now and then something better is worth saving for
                    if (Random.value < (turn > 0 ? 0.12f : 0.08f)) break;
                    var o = Best(h, h.cards, h.tokens);
                    if (o != null) { Purchase(h, System.Array.IndexOf(h.cards, o)); continue; }
                    int dear = System.Array.FindIndex(h.cards, c => !c.swapped);
                    if (dear < 0 || h.tokens < Perks.Prices[0]) break;
                    Swap(h, dear);
                }
            h.cards = null;
            if (h.body != null && h.body.safe) h.Dress();
        }

        static PerkOffer Best(BrawlHero h, PerkOffer[] from, int tokens)
        {
            PerkOffer best = null;
            float most = 0f;
            foreach (var o in from)
            {
                if (o.Price > tokens && tokens != int.MaxValue) continue;
                float w = Perks.Taste(h, o);
                if (w <= most) continue;
                most = w;
                best = o;
            }
            return best;
        }

        public void GetReady()
        {
            if (!AtBase || me.team.Out || (Free && me.cards != null)) return;      // the present comes first
            Ready = !Ready;
            TellReady();
        }

        public void Watch(BrawlFight fight)
        {
            if (!AtBase) return;
            Watching = fight != null && !fight.done ? fight : null;
            if (Watching != null) LookAtFight(Watching);
            else LookAtBase();
            match.controlsRoot.SetActive(Watching == null && _ui.Training);
            Bars(true);
        }

        public BrawlFight OtherFight
        {
            get
            {
                foreach (var f in fights) if (!f.done && !f.Has(me.team)) return f;
                return null;
            }
        }

        // ------------------------------------------------------------------ the match

        IEnumerator Run()
        {
            float from = Time.unscaledTime;
            yield return null;
            yield return Build();
            _turn = Random.Range(0, 3);
            if (!Follows) Pair();
            LookAtBase();
            _home.Paint(order, Next(me.team));
            // drawn once behind the loading screen, so nothing stutters when the first beast is chained in a fight
            var warm = kit.chainLink != null ? BrawlChains.Put(me.body, kit) : null;
            for (int i = 0; i < 4; i++) yield return null;
            if (warm != null) warm.Gone();
            yield return Meet();
            while (Time.unscaledTime < from + (Auto ? 0.5f : 3.4f)) yield return null;
            _ui.Loading(false);

            while (true)
            {
                yield return AtTheBase();
                if (Over) break;        // (friends who are out hear about it here, and a phone that was asleep)
                yield return Fight();
                if (Over) break;
            }
            yield return End();
        }

        IEnumerator AtTheBase()
        {
            AtBase = true;
            Ready = false;
            clock = Free ? FirstTime : BaseTime;
            foreach (var h in _all)
            {
                var busy = FightOf(h.team);
                if (busy == null || busy.done) ShopOnce(h);
            }
            if (Auto) _ui.Home(true);
            else
            {
                me.cards = me.team.Out ? null : Perks.Deal(me, Perks.RoundOf(round - 1), round);
                _ui.Deal();
            }
            Trained();
            while (true)
            {
                SettleOthers();
                bool others = OtherFight != null || ComingBack;
                if (Follows)
                {
                    // the host says when it goes on; until then this clock only shows it
                    if (_call != null || Over) break;
                    if (others) clock = Mathf.Max(clock, LeastTime);
                    if (!others || clock > LeastTime) clock = Mathf.Max(0f, clock - Dt);
                    yield return null;
                    continue;
                }
                if (Over) break;
                if (AllReady || Auto) clock = Mathf.Min(clock, others ? clock : 0f);
                else if (others) clock = Mathf.Max(clock, LeastTime);
                if (!others || clock > LeastTime) clock -= Dt;
                if (clock <= 0f && !others) break;
                yield return null;
            }
            if (Over) yield break;
            foreach (var h in _all) ShopOnce(h);
            // the clock ran out over the present: chance decides
            if (!Auto && Free && me.cards != null) Take(Random.Range(0, 3));
            if (Follows)
            {
                if (_call == null) yield break;
                FollowCall();
            }
            else
            {
                if (pairs.Count == 0) Pair();
                PickCourt();
                TellFight();
            }
            AtBase = false;
            if (Watching != null) LookAtBase();
            _ui.Home(false);
            match.controlsRoot.SetActive(false);
        }

        IEnumerator Fight()
        {
            var mine = Next(me.team);
            yield return _ui.Versus(true);
            // ---- behind the closed gates
            foreach (var f in fights) f.Sweep();
            fights.Clear();
            NextCourt();
            foreach (var p in pairs)
            {
                bool here = System.Array.IndexOf(p, me.team) >= 0 || (mine == null && fights.Count == 0 && pairs.Count == 1);
                bool swap = p[1] == me.team;        // everybody sees his own team at the bottom
                var fight = new BrawlFight(swap ? p[1] : p[0], swap ? p[0] : p[1], swap, here ? Arena.Instance : _second, here ? match.director : _director2, kit);
                fight.Gassed += f => { if ((f == FightOf(me.team) && !AtBase) || f == Watching) _ui.Banner("POISON GAS!", GameFeel.PoisonColor, 1.5f, "GET TO THE MIDDLE!"); };
                fight.round = round;
                fight.index = fights.Count;
                fight.follows = Follows;
                fights.Add(fight);
            }
            Lay();
            foreach (var f in fights)
            {
                foreach (var t in new[] { f.blue, f.red }) foreach (var h in t.heroes) h.body.leash = 0f;
                f.Place();
            }
            TellPlaced(round);
            Bars(true);
            var own = FightOf(me.team);
            if (own != null) LookAtFight(own);
            else { AtBase = true; LookAtBase(); }
            match.controlsRoot.SetActive(own != null && !Auto);
            yield return _ui.Versus(false);

            if (own != null)
                _ui.Banner("ROUND " + round, Color.white, own.ghosts != null ? 1.6f : 1f, own.ghosts != null ? (me.team.Out ? "ONE MORE FIGHT, AS GHOSTS" : "THEY ARE OUT ALREADY. YOU CAN'T LOSE HEALTH!")
                    : InDanger(me.team) ? "LOSE AND YOU ARE OUT!" : InDanger(mine) ? "WIN AND THEY ARE OUT!" : "THE LOSERS LOSE " + LossIn(round));
            float until = Time.time + (own != null ? 1.1f : 0.5f);
            while (Time.time < until) yield return null;
            yield return Together();
            foreach (var f in fights) f.Begin();
            CatchUp();
            if (own != null) _ui.Banner("FIGHT!", new Color(1f, 0.85f, 0.2f), 0.8f);

            if (own == null)
            {
                // his team is out and the others fight for the cup: he watches, or goes back to train
                _ui.Home(true);
                Trained();
                _ui.Banner(Alive == 2 ? "THE FINAL!" : "YOU REST THIS ROUND", new Color(1f, 0.85f, 0.2f), 2.2f, OtherFight != null ? OtherFight.blue.name + " VS " + OtherFight.red.name : null);
                Watch(OtherFight);
                clock = 0f;
                while (OtherFight != null) yield return null;
                float wait = Time.unscaledTime + (Auto ? 0.2f : 2.2f);
                while (Time.unscaledTime < wait) yield return null;
                if (Watching != null) Watch(null);
                _ui.Home(false);
                match.controlsRoot.SetActive(false);
                AtBase = false;
                NextRound();
                yield break;
            }

            bool down = false;
            while (!own.done)
            {
                if (Over && own.ghosts != null) { match.controlsRoot.SetActive(false); yield break; }     // the cup is won: nobody waits for ghosts
                if (!down && !me.body.IsAlive)
                {
                    down = true;
                    match.controlsRoot.SetActive(false);
                    _ui.Banner("YOU ARE DOWN", new Color(1f, 0.4f, 0.35f), 1.6f, me.team.Mate(me).name + " FIGHTS ON");
                }
                yield return null;
            }
            match.controlsRoot.SetActive(false);
            Settle(own);
            bool won = own.winner == me.team, ghosts = own.ghosts != null;
            string under = ghosts ? (me.team.Out ? "YOUR TEAM IS OUT. THIS ONE WAS FOR FUN" : won ? "+" + WinTokens + " TOKENS" : "BUT YOU LOSE NO HEALTH")
                : won ? own.loser.name + " LOSES " + LossIn(round) + (own.loser.Out ? "  -  THEY ARE OUT!" : "")
                : me.team.Out && !Over ? "YOUR FRIENDS FIGHT ON. YOU STAY AS A GHOST" : "YOU LOSE " + LossIn(round) + " HEALTH";
            _ui.Banner(won ? (ghosts ? "GHOSTS BEATEN!" : "ROUND WON!") : me.team.Out && !ghosts ? "YOU ARE OUT!" : "ROUND LOST", won ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.4f, 0.35f), Auto ? 0.2f : 2f, under);
            until = Time.unscaledTime + (Auto ? 0.2f : 2.1f);
            while (Time.unscaledTime < until) yield return null;
            if (Over) yield break;

            yield return _ui.Curtain(true);
            own.Sweep();
            NextRound();
            SendHome(own.blue);
            SendHome(own.red);
            LookAtBase();
            yield return _ui.Curtain(false);
            // whoever is left alone has won
        }

        void NextRound()
        {
            SettleOthers();
            round++;
            // who is next is known as soon as nobody can drop out any more in the fight that still goes on
            var other = OtherFight;
            if (Follows) FollowPairs();
            else if (other == null || other.ghosts != null || (other.blue.hp > LossIn(other.round) && other.red.hp > LossIn(other.round))) { Pair(); TellPairs(); }
            else pairs.Clear();
            _home.Paint(order, Next(me.team));
            _ui.Refresh();
        }

        void Update()
        {
            foreach (var f in fights) f.Tick(Time.deltaTime);
            SettleOthers();
        }

        /// <summary>
        /// Books the fights of the others that are over. A fight can end in the middle of a frame, by a shot. Whatever decides about the next round
        /// asks here first, or a team that has just dropped out would be paired once more.
        /// </summary>
        void SettleOthers()
        {
            foreach (var f in fights) if (f.done && !f.booked && f != FightOf(me.team)) Settle(f);
        }

        /// <summary>A fight is over: health, tokens and streaks. The fight of the player settles itself (Fight).</summary>
        void Settle(BrawlFight f)
        {
            if (f.booked) return;
            f.booked = true;
            TellOver(f);
            Book(f.winner, f.loser, f.round);
            Fought?.Invoke(f);
            if (f != FightOf(me.team)) StartCoroutine(Return(f));
        }

        void Book(BrawlTeam won, BrawlTeam lost, int r)
        {
            // whoever rests is paid as well, once a round
            if (_paid.Add(r))
                foreach (var t in teams)
                {
                    if (t.Out || t == won || t == lost || FightOf(t) != null) continue;
                    t.results.Add(0);
                    Pay(t, r, LossTokens);
                }
            if (won.Out || lost.Out)
            {
                // against ghosts: a win pays, but nobody loses health, and no streak grows or ends
                var real = won.Out ? lost : won;
                real.results.Add(0);
                Pay(real, r, real == won ? WinTokens : LossTokens);
                _ui.Refresh();
                return;
            }
            int standing = Alive;
            lost.hp = Mathf.Max(0, lost.hp - LossIn(r));
            won.results.Add(1);
            lost.results.Add(-1);
            won.streak++;
            won.wins++;
            lost.streak = 0;
            Pay(won, r, WinTokens + Mathf.Min(StreakMost, StreakTokens * Mathf.Max(0, won.streak - 1)));
            Pay(lost, r, LossTokens);
            if (lost.Out) lost.place = standing;
            _ui.Hit(lost, LossIn(r));
        }
        readonly HashSet<int> _paid = new HashSet<int>();

        /// <summary>The tokens after a round: the same for everybody, 'more' for how it went, and what somebody has put aside.</summary>
        void Pay(BrawlTeam t, int r, int more)
        {
            foreach (var h in t.heroes)
            {
                h.tokens += RoundTokens + MoreTokens * r + more + Mathf.RoundToInt(h.Sum("bank")) + (Saved(h, r) ? SaveTokens : 0);
                if (h.you) gotSaved = Saved(h, r);
            }
        }

        /// <summary>Fights that are over but not swept yet. The next round waits for them, or their teams would be sent home out of their next fight.</summary>
        int _walking;
        public bool ComingBack => _walking > 0;

        /// <summary>The other fight is over: they walk back to the base a moment later.</summary>
        IEnumerator Return(BrawlFight f)
        {
            _walking++;
            float until = Time.unscaledTime + (Auto ? 0.1f : 1.8f);
            while (Time.unscaledTime < until) yield return null;
            _walking--;
            if (Watching == f) Watch(null);
            if (!fights.Contains(f)) yield break;       // (a friend's phone was told to go on in the meantime)
            f.Sweep();
            SendHome(f.blue);
            SendHome(f.red);
            if (round > f.round) foreach (var t in new[] { f.blue, f.red }) foreach (var h in t.heroes) ShopOnce(h);
            if (!Follows && pairs.Count == 0 && OtherFight == null) { Pair(); TellPairs(); _home.Paint(order, Next(me.team)); }
            _ui.Refresh();
        }

        IEnumerator End()
        {
            AtBase = false;
            _over = true;
            match.controlsRoot.SetActive(false);
            if (me.team.place == 0) me.team.place = 1;
            var left = new List<BrawlTeam>();
            foreach (var t in teams) if (t.place == 0) left.Add(t);
            left.Sort((a, b) => b.hp != a.hp ? b.hp - a.hp : b.wins - a.wins);
            for (int i = 0; i < left.Count; i++) { left[i].place = i + 1; left[i].stillIn = left.Count > 1; }     // (one that is left alone has won, somebody else's team)
            Earn();
            Seconds = Time.realtimeSinceStartup - _started;
            _ui.Result();
            Ended?.Invoke(this);
            yield break;
        }

        /// <summary>Paid by its length: every round the team was in, and something for the place.</summary>
        void Earn()
        {
            Rounds = Mathf.Max(1, me.team.results.Count);
            Reward = PlayerProfile.GrantBrawl(me.team.place, Rounds);
        }

        /// <summary>Where the match stands, in one line for test logs.</summary>
        public string Line()
        {
            var line = new System.Text.StringBuilder("arena round " + round + (AtBase ? " base " + clock.ToString("F0") : "") + (Ready ? " ready" : "") + (_over ? " over" : ""));
            foreach (var t in teams)
            {
                line.Append(" | ").Append(t.name[0]).Append(t.hp).Append(" w").Append(t.wins);
                foreach (var h in t.heroes)
                    line.Append(" ").Append(h.you ? "ME:" : h.human ? "FRIEND" + (ReadyFor(h) ? "(ready):" : ":") : "").Append(h.Def.displayName).Append(h.body != null ? (h.body.isRemote ? "~" : "=") + Mathf.CeilToInt(h.body.Health) : "")
                        .Append("/").Append(h.owned.Count).Append("c").Append(h.tokens);
            }
            foreach (var f in fights) line.Append(" | fight ").Append(f.blue.name[0]).Append(f.red.name[0]).Append(f.ghosts != null ? " ghosts " + f.ghosts.name[0] : "").Append(f.done ? " won by " + f.winner.name : f.live ? " " + f.time.ToString("F1") + "s" : " waits");
            return line.ToString();
        }

        // ---- for the debug panel

        /// <summary>The player's fight ends now.</summary>
        public void Decide(bool won)
        {
            var f = FightOf(me.team);
            if (f != null && f.live && !Follows) f.Finish(won ? me.team : f.Other(me.team));
        }

        /// <summary>A card for free, as strong as it gets. In a fight it counts from the next one on.</summary>
        public void Gift(Perk perk)
        {
            var tier = perk.In(PerkTier.Prism) ? PerkTier.Prism : perk.In(PerkTier.Rare) ? PerkTier.Rare : PerkTier.Common;
            Give(me, new PerkOffer { perk = perk, tier = tier });
            _ui.RefreshOwn();
        }

        public MatchReward Reward { get; private set; }
        public float Seconds { get; private set; }
        /// <summary>Rounds the player's team was in (fought or rested) when its match ended: the reward goes by them.</summary>
        public int Rounds { get; private set; }
    }
}
