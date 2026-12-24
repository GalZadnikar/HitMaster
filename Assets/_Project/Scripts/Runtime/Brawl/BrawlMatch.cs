using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The Arena mode: four teams of two, last team standing. (In the code it is called Brawl, because Arena is the place a duel is fought in.)
    ///   Base   : everyone is on one round stage, each team in its own part. A free card out of three, then a shop with three offers.
    ///   Fights : two battles at the same time, two against two, nobody comes back. Whoever loses costs the team health, more every round.
    /// Everybody starts as a level 1 hero without anything from outside, and gets stronger only by what he picks and buys here.
    /// First version: the player with a bot as partner against three teams of bots.
    /// </summary>
    public class BrawlMatch : MonoBehaviour
    {
        /// <summary>What a lost fight costs, round by round. With it a match has about 7 rounds.</summary>
        public static readonly int[] Loss = { 15, 20, 25, 30, 35, 40, 50, 60, 75, 100 };
        public static int LossIn(int round) => Loss[Mathf.Clamp(round - 1, 0, Loss.Length - 1)];
        /// <summary>Tokens: at the start, after every round (and more each round), for a win, for each win in a row on top, and for a loss.</summary>
        const int StartTokens = 100, RoundTokens = 90, MoreTokens = 15, WinTokens = 50, StreakTokens = 25, StreakMost = 100, LossTokens = 25;
        /// <summary>Everybody gets this much more health every round. Damage grows faster than health with what people pick, and later fights would be over in a moment.</summary>
        public const float RoundHealth = 0.07f;
        /// <summary>Seconds: for the free card, for the shop, and the least that is left once the other fight is over.</summary>
        const float PickTime = 12f, ShopTime = 16f, LeastTime = 5f;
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
        /// <summary>The free cards on the table, null = none.</summary>
        public PerkOffer[] Cards { get; private set; }
        public float CardTime { get; private set; }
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
        Transform _decor;
        Vector3 _decorSize;
        int _stage = -1;
        float _started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Now = null; Auto = false; Fought = null; Ended = null; }

        // ------------------------------------------------------------------ opening and closing

        /// <summary>The menu starts it. The menu's own screen is already covered or hidden.</summary>
        public static bool Open(LobbyMenu lobby)
        {
            if (Now != null) return false;
            var kit = Resources.Load<BrawlKit>(BrawlKit.Path);
            if (kit == null || lobby == null || lobby.match == null || lobby.match.court == null) { Debug.LogWarning("Arena mode: something is missing. HitMaster > Art > Build the base of the Arena mode."); return false; }
            var go = new GameObject("Arena mode");
            Now = go.AddComponent<BrawlMatch>();
            Now.lobby = lobby;
            Now.match = lobby.match;
            Now.kit = kit;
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
            _ui = BrawlUi.Put(this);
            _ui.Loading(true);
            StartCoroutine(Run());
        }

        /// <summary>The teams: the player and a partner in front, everybody else is a bot with a name, a style and a hero of its own.</summary>
        void Invite()
        {
            var people = BotPeople.Crowd(7, PlayerRank.Trophies);
            var used = new HashSet<int> { Champions.Selected };
            int next = 0;
            for (int t = 0; t < 4; t++)
            {
                var team = teams[t] = new BrawlTeam { index = t, name = Names[t], color = Colors[t] };
                for (int seat = 0; seat < 2; seat++)
                {
                    var h = team.heroes[seat] = new BrawlHero { team = team, seat = seat, tokens = StartTokens };
                    _all.Add(h);
                    if (t == 0 && seat == 0)
                    {
                        me = h;
                        h.you = true;
                        h.name = string.IsNullOrEmpty(PlayerProfile.Name) ? "YOU" : PlayerProfile.Name;
                        h.look = Skins.Mine;
                        continue;
                    }
                    h.person = people[next++];
                    h.name = h.person.name;
                    // every hero once, as long as there are enough for the player's level; never two of the same in one team
                    int mate = seat == 1 ? team.heroes[0].Hero : -1, hero = Champions.RandomForBot(mate);
                    for (int i = 0; i < 40 && used.Contains(hero); i++) hero = Champions.RandomForBot(mate);
                    used.Add(hero);
                    h.look = Skins.ForBot(hero);
                }
            }
        }

        /// <summary>Everything as it was. Called for every way out.</summary>
        public void Close()
        {
            if (Now != this) return;
            Now = null;
            StopAllCoroutines();
            foreach (var fight in fights) fight.Sweep();
            fights.Clear();
            Fighter.HoldFire = false;
            foreach (var h in _all)
            {
                var f = h.body;
                if (f == null) continue;
                f.ground = null;
                f.perks = null;
                f.safe = f.chained = false;
                f.leash = 0f;
                f.swell = f.might = f.armour = 1f;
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
            Close();
            lobby.BackToMenu();
        }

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
            HideHud();
            ShowCourt(true);

            // ---- eight bodies: the four of the scene, and four more like them
            var scene = new[] { match.player, _court.ally, match.enemy, _court.rival };
            for (int i = 0; i < _all.Count; i++)
            {
                var h = _all[i];
                h.body = i < 4 ? scene[i] : Copy(_court.rival);
                h.body.gameObject.SetActive(true);
                h.brain = h.you && !Auto ? null : h.body.GetComponent<EnemyAI>();
                if (h.you && Auto) h.brain = OwnBot(h.body);
                if (h.brain != null)
                {
                    h.brain.enabled = false;
                    if (h.person != null) h.brain.Meet(h.person, PlayerRank.BotSkill);
                    else h.brain.Meet(null, PlayerRank.BotSkill);
                }
                h.bar = Bar(h, i);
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
            foreach (var t in teams) SendHome(t);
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

        FighterHud Bar(BrawlHero h, int i)
        {
            if (_blueBar == null)
            {
                var b = _court.allyHud.fill.GetComponent<Image>();
                var r = _court.rivalHud.fill.GetComponent<Image>();
                if (b != null) { _blueBar = b.sprite; _blueInk = b.color; }
                if (r != null) { _redBar = r.sprite; _redInk = r.color; }
            }
            if (i == 1) return _court.allyHud;
            if (i == 3) return _court.rivalHud;
            if (i == 0 || i == 2)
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
                if (fill != null) { fill.sprite = blue ? _blueBar : _redBar; fill.color = blue ? _blueInk : _redInk; }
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

        void HideHud()
        {
            foreach (Transform t in match.hudRoot.transform)
            {
                _hud[t.gameObject] = t.gameObject.activeSelf;
                if (!Stay.Contains(t.name)) t.gameObject.SetActive(false);
            }
            // the bars over the heads are switched on and off one by one
            foreach (var bar in match.hudRoot.GetComponentsInChildren<FighterHud>(true)) if (bar.followFighter) _hud[bar.gameObject] = bar.gameObject.activeSelf;
            match.hudRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ the two courts

        void ShowCourt(bool on)
        {
            var arena = Arena.Instance;
            _court.extras.SetActive(on);
            arena.playerIsland.gameObject.SetActive(!on);
            arena.enemyIsland.gameObject.SetActive(!on);
            if (_decor != null) _decor.localScale = _decorSize;
            _decor = null;
            if (!on) _stages.Apply(_stages.Current);
        }

        /// <summary>Another map every round, the same one for both battles.</summary>
        void NextCourt()
        {
            var open = new List<int>();
            for (int i = 0; i < _stages.stages.Length; i++) if (!_stages.stages[i].eventOnly && i != _stage) open.Add(i);
            _stage = open[Random.Range(0, open.Count)];
            if (_decor != null) _decor.localScale = _decorSize;
            _stages.Apply(_stage);
            var arena = Arena.Instance;
            arena.Shape = _second.Shape = CourtShape.Rectangle;
            arena.playerIsland.gameObject.SetActive(false);
            arena.enemyIsland.gameObject.SetActive(false);
            _decor = _court.scenery[_stage];
            _decorSize = _decor.localScale;
            _decor.localScale = Vector3.Scale(_decorSize, new Vector3(1.83f, 1f, 1.2f));
            foreach (var court in _court.courts) Dye(court, court.transform.position.z < 0f);

            if (_copy != null) Destroy(_copy);
            _copy = null;
            if (pairs.Count < 2) return;
            _copy = new GameObject("Second court");
            _copy.transform.position = SecondAt;
            var decor = Instantiate(_decor.gameObject, _copy.transform);
            decor.transform.localPosition = _decor.position;
            decor.transform.localRotation = _decor.rotation;
            decor.transform.localScale = _decor.lossyScale;
            foreach (var court in _court.courts)
            {
                var twin = Instantiate(court, _copy.transform);
                twin.transform.localPosition = court.transform.position;
                twin.transform.localRotation = court.transform.rotation;
                twin.transform.localScale = court.transform.lossyScale;
                Dye(twin, court.transform.position.z < 0f);
            }
        }

        void Dye(Renderer court, bool blue)
        {
            var block = new MaterialPropertyBlock();
            block.SetFloat("_Stage", _stage);
            block.SetColor("_Team", blue ? new Color(.07f, .57f, 1f) : new Color(1f, .26f, .23f));
            court.SetPropertyBlock(block);
        }

        // ------------------------------------------------------------------ the camera

        void LookAtBase()
        {
            Watching = null;
            Sea(false);
            bool train = _ui != null && _ui.Training;
            _rig.TeamView = false;
            _rig.focus = BaseAt;
            _rig.look = train ? new CameraShake.Look { z = -5f, pitch = 52f, wide = 12.5f, lift = 0.1f } : new CameraShake.Look { z = -0.3f, pitch = 56f, wide = 19.6f, lift = 0.105f };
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

        /// <summary>The player opened or closed the training ground.</summary>
        public void Trained()
        {
            if (AtBase && Watching == null) LookAtBase();
            match.controlsRoot.SetActive(AtBase && Watching == null && _ui.Training);
            Bars(true);
        }

        // ------------------------------------------------------------------ at the base

        void SendHome(BrawlTeam t)
        {
            var part = _home.Of(t.index);
            foreach (var h in t.heroes)
            {
                var f = h.body;
                f.gameObject.SetActive(!t.Out);
                f.safe = true;
                if (t.Out) continue;
                f.team = Team.Player;
                f.ground = part;
                f.leash = 6.5f;
                h.Dress();
                f.ResetForRound(part.At(6.5f, h.seat == 0 ? -1.5f : 1.5f));
                f.opponent = _home.dummies[t.index];
                _home.dummies[t.index].opponent = t.heroes[0].body;     // it looks at you
                f.transform.rotation = Quaternion.LookRotation(-part.away);
                if (h.brain != null)
                {
                    h.brain.enabled = true;
                    h.brain.calm = 3f;
                    h.brain.ResetTimers();
                }
            }
            _home.Paint(teams, Next(me.team));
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

        /// <summary>One more lost fight and this team is out.</summary>
        public bool InDanger(BrawlTeam t) => !t.Out && t.hp <= LossIn(round);

        /// <summary>Everybody meets everybody in turn. With three teams one rests, the one that rested least.</summary>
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
            }
            else if (inn.Count == 2) pairs.Add(inn.ToArray());
        }
        int _turn;

        // ---- the cards and the shop

        /// <summary>The player takes one of the three free cards.</summary>
        public void TakeCard(int i)
        {
            if (Cards == null || i < 0 || i >= Cards.Length) return;
            var o = Cards[i];
            Cards = null;
            Give(me, o);
            _ui.CardTaken(i);
        }

        /// <summary>Each card and each offer can be swapped once for free.</summary>
        public bool SwapCard(int i)
        {
            if (Cards == null || Cards[i].swapped) return false;
            Cards[i] = Perks.Draw(me, Perks.RoundOf(round - 1), round, Cards);
            Cards[i].swapped = true;
            return true;
        }

        public bool SwapOffer(int i)
        {
            if (me.shop == null || me.shop[i].swapped) return false;
            me.shop[i] = Perks.Draw(me, null, round, me.shop);
            me.shop[i].swapped = true;
            return true;
        }

        public bool Buy(int i)
        {
            if (!Purchase(me, i)) return false;
            return true;
        }

        bool Purchase(BrawlHero h, int i)
        {
            var o = h.shop != null ? h.shop[i] : null;
            if (o == null || h.tokens < o.Price) return false;
            h.tokens -= o.Price;
            bool swapped = o.swapped;
            Give(h, o);
            h.shop[i] = Perks.Draw(h, null, round, h.shop);
            h.shop[i].swapped = swapped;     // the free swap belongs to the place, not to the card
            return true;
        }

        void Give(BrawlHero h, PerkOffer o)
        {
            h.Take(o);
            if (h.body == null || !h.body.safe || h.team.Out) return;
            h.Dress();
            var feel = GameFeel.Instance;
            h.body.Punch(0.3f, 0.45f);
            if (feel != null && h.you) feel.Spawn(feel.burstVfx, h.body.transform.position + Vector3.up * 0.1f, Quaternion.identity, BrawlUi.TierColor(o.tier));
        }

        /// <summary>Bots shop once a round, as soon as they are back from their fight.</summary>
        void ShopOnce(BrawlHero h)
        {
            if ((h.you && !Auto) || h.team.Out || h.shopped == round) return;
            h.shopped = round;
            BotShops(h);
        }

        /// <summary>A bot takes a card and spends its tokens, like somebody who knows roughly what is good.</summary>
        void BotShops(BrawlHero h)
        {
            var cards = Perks.Deal(h, Perks.RoundOf(round - 1), round);
            h.Take(Best(h, cards, int.MaxValue));
            if (h.shop == null) h.shop = Perks.Deal(h, null, round);
            for (int turn = 0; turn < 6; turn++)
            {
                var o = Best(h, h.shop, h.tokens);
                // sometimes something better is worth waiting for
                if (o == null || (turn > 0 && Random.value < 0.25f)) break;
                Purchase(h, System.Array.IndexOf(h.shop, o));
            }
            for (int i = 0; i < 3; i++) if (Random.value < 0.6f) h.shop[i] = Perks.Draw(h, null, round, h.shop);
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
            if (!AtBase || Cards != null) return;
            Ready = !Ready;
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
            Pair();
            LookAtBase();
            _home.Paint(teams, Next(me.team));
            // drawn once behind the loading screen, so nothing stutters when the first beast is chained in a fight
            var warm = kit.chainLink != null ? BrawlChains.Put(me.body, kit) : null;
            for (int i = 0; i < 4; i++) yield return null;
            if (warm != null) warm.Gone();
            while (Time.unscaledTime < from + (Auto ? 0.5f : 3.4f)) yield return null;
            _ui.Loading(false);

            while (true)
            {
                yield return AtTheBase();
                yield return Fight();
                if (me.team.Out || Alive < 2) break;
            }
            yield return End();
        }

        IEnumerator AtTheBase()
        {
            AtBase = true;
            Ready = false;
            clock = ShopTime;
            foreach (var h in _all)
            {
                var busy = FightOf(h.team);
                if (busy == null || busy.done) ShopOnce(h);
            }
            if (!Auto)
            {
                if (me.shop == null) me.shop = Perks.Deal(me, null, round);
                else for (int i = 0; i < 3; i++) me.shop[i].swapped = false;
                Cards = Perks.Deal(me, Perks.RoundOf(round - 1), round);
                CardTime = PickTime;
                _ui.Deal();
                while (Cards != null)
                {
                    CardTime -= Dt;
                    if (CardTime <= 0f) TakeCard(Random.Range(0, 3));
                    yield return null;
                }
            }
            _ui.Shop(true);
            Trained();
            while (true)
            {
                bool others = OtherFight != null;
                if (Ready || Auto) clock = Mathf.Min(clock, others ? clock : 0f);
                else if (others) clock = Mathf.Max(clock, LeastTime);
                if (!others || clock > LeastTime) clock -= Dt;
                if (clock <= 0f && !others) break;
                yield return null;
            }
            foreach (var h in _all) ShopOnce(h);
            if (pairs.Count == 0) Pair();
            AtBase = false;
            Cards = null;
            if (Watching != null) LookAtBase();
            _ui.Shop(false);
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
                bool swap = p[1] == me.team;
                var fight = new BrawlFight(swap ? p[1] : p[0], swap ? p[0] : p[1], here ? Arena.Instance : _second, here ? match.director : _director2, kit);
                fight.Hot += f => { if (f == FightOf(me.team) || f == Watching) _ui.Banner("IT'S GETTING HOT!", new Color(1f, 0.45f, 0.15f), 1.8f, "THE GROUND BURNS EVERYBODY"); };
                fight.round = round;
                fights.Add(fight);
            }
            foreach (var f in fights)
            {
                foreach (var t in new[] { f.blue, f.red }) foreach (var h in t.heroes) h.body.leash = 0f;
                f.Place();
            }
            Bars(true);
            var own = FightOf(me.team);
            if (own != null) LookAtFight(own);
            else { AtBase = true; LookAtBase(); }
            match.controlsRoot.SetActive(own != null && !Auto);
            yield return _ui.Versus(false);

            if (own != null) _ui.Banner("ROUND " + round, Color.white, 1f, InDanger(me.team) ? "LOSE AND YOU ARE OUT!" : InDanger(mine) ? "WIN AND THEY ARE OUT!" : "THE LOSERS LOSE " + LossIn(round));
            float until = Time.time + (own != null ? 1.1f : 0.5f);
            while (Time.time < until) yield return null;
            foreach (var f in fights) f.Begin();
            if (own != null) _ui.Banner("FIGHT!", new Color(1f, 0.85f, 0.2f), 0.8f);

            if (own == null)
            {
                // the player rests: the shop is open, and there is something to watch
                _ui.Shop(true);
                Trained();
                _ui.Banner("YOU REST THIS ROUND", new Color(0.6f, 0.9f, 1f), 2.2f, "WATCH THE OTHERS, OR GO SHOPPING");
                clock = 0f;
                while (OtherFight != null) yield return null;
                float wait = Time.unscaledTime + (Auto ? 0.2f : 2.2f);
                while (Time.unscaledTime < wait) yield return null;
                if (Watching != null) Watch(null);
                _ui.Shop(false);
                match.controlsRoot.SetActive(false);
                AtBase = false;
                NextRound();
                yield break;
            }

            bool down = false;
            while (!own.done)
            {
                if (!down && !me.body.IsAlive)
                {
                    down = true;
                    match.controlsRoot.SetActive(false);
                    _ui.Banner("YOU ARE DOWN", new Color(1f, 0.4f, 0.35f), 1.6f, me.team.heroes[1].name + " FIGHTS ON");
                }
                yield return null;
            }
            match.controlsRoot.SetActive(false);
            Settle(own);
            bool won = own.winner == me.team;
            _ui.Banner(won ? "ROUND WON!" : me.team.Out ? "YOU ARE OUT!" : "ROUND LOST", won ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.4f, 0.35f), Auto ? 0.2f : 2f,
                won ? own.loser.name + " LOSES " + LossIn(round) + (own.loser.Out ? "  -  THEY ARE OUT!" : "") : "YOU LOSE " + LossIn(round) + " HEALTH");
            until = Time.unscaledTime + (Auto ? 0.2f : 2.1f);
            while (Time.unscaledTime < until) yield return null;
            if (me.team.Out) yield break;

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
            round++;
            // who is next is known as soon as nobody can drop out any more in the fight that still goes on
            var other = OtherFight;
            if (other == null || (other.blue.hp > LossIn(other.round) && other.red.hp > LossIn(other.round))) Pair();
            else pairs.Clear();
            _home.Paint(teams, Next(me.team));
            _ui.Refresh();
        }

        void Update()
        {
            foreach (var f in fights)
            {
                f.Tick(Time.deltaTime);
                if (f.done && !f.booked && f != FightOf(me.team)) Settle(f);
            }
        }

        /// <summary>A fight is over: health, tokens and streaks. The fight of the player settles itself (Fight).</summary>
        void Settle(BrawlFight f)
        {
            if (f.booked) return;
            f.booked = true;
            int r = f.round;
            var won = f.winner;
            var lost = f.loser;
            int standing = Alive;
            lost.hp = Mathf.Max(0, lost.hp - LossIn(r));
            won.streak++;
            won.wins++;
            lost.streak = 0;
            int pay = RoundTokens + MoreTokens * r;
            foreach (var h in won.heroes) h.tokens += pay + WinTokens + Mathf.Min(StreakMost, StreakTokens * Mathf.Max(0, won.streak - 1)) + Mathf.RoundToInt(h.Sum("bank"));
            foreach (var h in lost.heroes) h.tokens += pay + LossTokens + Mathf.RoundToInt(h.Sum("bank"));
            // whoever rests is paid as well, once a round
            if (!_paid.Contains(r))
            {
                _paid.Add(r);
                foreach (var t in teams) if (!t.Out && t != won && t != lost && FightOf(t) == null) foreach (var h in t.heroes) h.tokens += pay + LossTokens + Mathf.RoundToInt(h.Sum("bank"));
            }
            if (lost.Out) lost.place = standing;
            _ui.Hit(lost, LossIn(r));
            Fought?.Invoke(f);
            if (f != FightOf(me.team)) StartCoroutine(Return(f));
        }
        readonly HashSet<int> _paid = new HashSet<int>();

        /// <summary>The other fight is over: they walk back to the base a moment later.</summary>
        IEnumerator Return(BrawlFight f)
        {
            float until = Time.unscaledTime + (Auto ? 0.1f : 1.8f);
            while (Time.unscaledTime < until) yield return null;
            if (Watching == f) Watch(null);
            f.Sweep();
            SendHome(f.blue);
            SendHome(f.red);
            if (round > f.round) foreach (var t in new[] { f.blue, f.red }) foreach (var h in t.heroes) ShopOnce(h);
            if (pairs.Count == 0 && OtherFight == null) { Pair(); _home.Paint(teams, Next(me.team)); }
            _ui.Refresh();
        }

        IEnumerator End()
        {
            AtBase = false;
            if (me.team.place == 0) me.team.place = 1;
            var left = new List<BrawlTeam>();
            foreach (var t in teams) if (t.place == 0) left.Add(t);
            left.Sort((a, b) => b.hp != a.hp ? b.hp - a.hp : b.wins - a.wins);
            for (int i = 0; i < left.Count; i++) { left[i].place = i + 1; left[i].stillIn = true; }
            Reward = PlayerProfile.GrantBrawl(me.team.place);
            Seconds = Time.realtimeSinceStartup - _started;
            _ui.Result();
            Ended?.Invoke(this);
            yield break;
        }

        // ---- for the debug panel

        /// <summary>The player's fight ends now.</summary>
        public void Decide(bool won)
        {
            var f = FightOf(me.team);
            if (f != null && f.live) f.Finish(won ? me.team : f.Other(me.team));
        }

        /// <summary>A card for free, as strong as it gets. In a fight it counts from the next one on.</summary>
        public void Gift(Perk perk)
        {
            var tier = perk.In(PerkTier.Prism) ? PerkTier.Prism : perk.In(PerkTier.Rare) ? PerkTier.Rare : PerkTier.Common;
            Give(me, new PerkOffer { perk = perk, tier = tier });
            _ui.Shop(_ui.ShopOn);
        }

        public MatchReward Reward { get; private set; }
        public float Seconds { get; private set; }
    }
}
