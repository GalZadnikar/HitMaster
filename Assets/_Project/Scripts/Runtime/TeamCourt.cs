using TMPro;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // Extra slots are inactive during duels. MatchManager owns scoring and respawn for all four.
    public class TeamCourt : MonoBehaviour
    {
        public Fighter ally, rival;
        public GameObject extras;
        public FighterHud allyHud, rivalHud, home, away;
        public TMP_Text blue, red;
        /// <summary>What stands over the other side's bar when it has no name.</summary>
        public const string Foe = "ENEMY";
        [Tooltip("The duel's scenery of each stage. In a 2v2 it is hidden.")]
        public Transform[] scenery;
        public Renderer[] courts;
        [Tooltip("What stands around the wide courts, one per stage, and their floors (HitMaster > Art > Build the 2v2 stages).")]
        public GameObject[] wide = new GameObject[0];
        public Texture2D[] floors = new Texture2D[0], redFloors = new Texture2D[0];
        public StageSelector stages;
        public CameraShake cameraRig;

        MatchManager _match;
        int _duelGoal;
        string _homeLabel, _awayLabel;

        static readonly int WideId = Shader.PropertyToID("_TeamCourt"), StageId = Shader.PropertyToID("_Stage"), TeamId = Shader.PropertyToID("_Team"), FloorId = Shader.PropertyToID("_BaseMap");

        /// <summary>Lays out this stage for a 2v2: its courts, and its own scenery around them instead of the duel's. Below 0 = a duel's arena again.</summary>
        public void Lay(int stage)
        {
            for (int i = 0; i < wide.Length; i++) if (wide[i] != null && wide[i].activeSelf != (i == stage)) wide[i].SetActive(i == stage);
            Shader.SetGlobalFloat(WideId, stage >= 0 ? 1f : 0f);    // the ground around knows other shores then (TeamWater.hlsl)
            if (stage < 0) return;
            foreach (var part in stages.stages[stage].scenery) part.SetActive(false);
            foreach (var court in courts) Paint(court, stage, court.transform.position.z < 0f);
        }

        /// <summary>The floor of a court: the stage's picture and the team's colour on the rim.</summary>
        public void Paint(Renderer court, int stage, bool blue)
        {
            var block = new MaterialPropertyBlock();
            block.SetFloat(StageId, stage);
            block.SetColor(TeamId, blue ? new Color(.07f, .57f, 1f) : new Color(1f, .26f, .23f));
            var floor = stage < floors.Length ? blue ? floors[stage] : redFloors[stage] : null;
            if (floor != null) block.SetTexture(FloorId, floor);
            court.SetPropertyBlock(block);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Fresh() => Shader.SetGlobalFloat(WideId, 0f);

        /// <summary>Switches the arena to 2v2. 'online': the network session decides champions and who plays which fighter.</summary>
        public void Open(MatchManager match, bool online = false)
        {
            _match = match;
            var arena = Arena.Instance;
            arena.Shape = CourtShape.Rectangle;
            arena.playerIsland.gameObject.SetActive(false);
            arena.enemyIsland.gameObject.SetActive(false);
            Lay(stages.Current);
            cameraRig.TeamView = true;
            extras.SetActive(true);
            _duelGoal = match.roundsToWin;
            match.roundsToWin = 2 + match.teamRespawns; // two fighters, and everyone who comes back
            _homeLabel = blue.text;
            _awayLabel = red.text;
            blue.text = "BLUE";
            red.text = "RED";
            home.partner = ally;
            away.partner = rival;
            match.player.ResetForRound(arena.ZoneCenter(Team.Player) + Vector3.left*3);
            match.enemy.ResetForRound(arena.ZoneCenter(Team.Enemy) + Vector3.right*3);
            AddBot(ally,match.player,allyHud,3,online);
            AddBot(rival,match.enemy,rivalHud,-3,online);
            Update();
        }

        void AddBot(Fighter bot,Fighter lead,FighterHud hud,float x,bool online)
        {
            if (!online)
            {
                var who = bot.GetComponent<EnemyAI>().person;
                int look = who != null ? who.LookOf(who.First(lead.ChampionIndex)) : Skins.ForBot(Champions.RandomForBot(lead.ChampionIndex));
                _match.SetPower(bot, Skins.HeroIn(look));
                bot.SetChampion(look);
            }
            bot.extraWindup = 0f;
            bot.ResetForRound(Arena.Instance.ZoneCenter(bot.team) + Vector3.right*x);
            var ai = bot.GetComponent<EnemyAI>();
            ai.enabled = !online;
            ai.ResetTimers();
            hud.gameObject.SetActive(true);
            _match.stats.Hook(bot,true);
        }

        void Update()
        {
            if (!_match) return;
            Choose(_match.player,_match.enemy,rival);
            Choose(ally,rival,_match.enemy);
            Choose(_match.enemy,_match.player,ally);
            Choose(rival,ally,_match.player);
        }

        static void Choose(Fighter f,Fighter a,Fighter b)
        {
            float da = Vector3.Distance(f.transform.position,a.transform.position);
            float db = Vector3.Distance(f.transform.position,b.transform.position);
            // A small bias prevents rapid turns when two targets are equally close.
            if (f.opponent == a) da -= 1;
            if (f.opponent == b) db -= 1;
            f.opponent = !b.IsAlive || (a.IsAlive && da < db) ? a : b;
        }

        public void Finish(MatchManager match,bool won)
        {
            foreach (var f in new[]{match.player,ally,match.enemy,rival})
            {
                f.controlLocked = true;
                if (f.TryGetComponent<EnemyAI>(out var ai)) ai.enabled = false;
                if ((f.team == Team.Player) == won) f.Celebrate();
            }
        }

        public void Close(MatchManager match)
        {
            if (!_match) return;
            _match = null;
            match.roundsToWin = _duelGoal;
            blue.text = _homeLabel;
            red.text = _awayLabel;
            match.stats.Hook(ally,false);
            match.stats.Hook(rival,false);
            home.partner = away.partner = null;
            allyHud.gameObject.SetActive(false);
            rivalHud.gameObject.SetActive(false);
            extras.SetActive(false);
            cameraRig.TeamView = false;
            Lay(-1);
            match.player.opponent = match.enemy;
            match.enemy.opponent = match.player;
            Arena.Instance.playerIsland.gameObject.SetActive(true);
            Arena.Instance.enemyIsland.gameObject.SetActive(true);
            stages.Apply(stages.Current);
        }
    }
}
