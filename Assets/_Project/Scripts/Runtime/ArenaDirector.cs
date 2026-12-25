using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Spawns traps and bonus boxes during a round. A round starts quiet; after that an event happens every
    /// few seconds and the gap between events shrinks the longer the round lasts.
    ///   Box event : ONE box on one island, carrying a bonus that island's champion can use. Its owner wants to
    ///               break it; the other player wants to break it first to deny it. Islands take turns (roughly).
    ///   Trap event: a wave of what this arena does (StageHazard: roots, ice, lava, falling stones) on BOTH islands, the
    ///               same number on each, so it stays fair. Waves get bigger as the round goes on.
    /// In a multiplayer match only the host runs this; the joining phone gets the spawns from the host.
    /// </summary>
    public class ArenaDirector : MonoBehaviour
    {
        [Tooltip("Used where an arena has no hazard of its own.")]
        public Trap trapPrefab;
        public BonusBox boxPrefab;

        /// <summary>What one arena throws at the players.</summary>
        [Serializable]
        public class StageHazard
        {
            [Tooltip("Title of the arena in the StageSelector.")]
            public string stage;
            public HazardKind kind;
            [Tooltip("Roots, ice, lava.")]
            public Trap prefab;
            [Tooltip("Most of them on one island at a time.")]
            public int max = 3;
            [Tooltip("Size of a wave compared to the numbers below (big ones come in smaller waves).")]
            [Range(0.2f, 1.5f)] public float share = 1f;
        }

        [Header("Map hazards")]
        public StageHazard[] hazards = new StageHazard[0];
        [Tooltip("Stones that fall down and stay in the way (a BonusBox with 'looks').")]
        public BonusBox blockerPrefab;

        [Header("Pacing (seconds, per round)")]
        [Tooltip("Nothing spawns for this long at the start of a round.")]
        public float quietTime = 8f;
        [Tooltip("Gap between events right after the quiet time.")]
        public float startInterval = 7f;
        [Tooltip("Gap between events once the round has run for 'rampTime'.")]
        public float minInterval = 3f;
        [Tooltip("How long it takes to go from the start interval to the minimum.")]
        public float rampTime = 60f;
        [Range(0f, 1f)] public float trapChance = 0.45f;

        [Header("Trap waves")]
        [Tooltip("Traps per island in a wave right after the quiet time.")]
        public int trapsPerWaveStart = 1;
        [Tooltip("Traps per island in a wave once the round has run for 'rampTime'.")]
        public int trapsPerWaveMax = 2;
        [Tooltip("At least this many seconds between two waves. A trap event that comes sooner is left out; boxes keep their pace.")]
        public float trapGap = 12f;
        [Tooltip("Chance a wave has one trap fewer than the current maximum, so waves vary in size.")]
        [Range(0f, 1f)] public float smallerWaveChance = 0.35f;

        [Header("Limits per island")]
        public int maxTraps = 4;
        public int maxBoxes = 2;
        public float minDistanceFromFighter = 2.2f;
        [Tooltip("The same for boxes. 0 = they may come down right on top of someone, who sees the shadow first.")]
        public float boxDistanceFromFighter = 0f;
        public float minDistanceBetweenItems = 1.8f;
        [Tooltip("How far towards the sides of an island things may appear (1 = right up to the shore). Keeps them on screen.")]
        [Range(0.3f, 1f)] public float sideLimit = 0.78f;

        /// <summary>The arena it looks after. Nothing set = the usual one.</summary>
        [NonSerialized] public Arena place;
        Arena Place => place != null ? place : Arena.Instance;

        /// <summary>Raised when this director creates a trap / box (the host forwards these to the other phone).</summary>
        public event Action<Trap> TrapSpawned;
        public event Action<BonusBox> BoxSpawned;
        /// <summary>A hazard appeared, on every phone.</summary>
        public event Action<HazardKind> HazardAppeared;

        /// <summary>The hazard of the arena that is being played, or null.</summary>
        public StageHazard Here
        {
            get
            {
                var stages = Arena.Instance != null ? Arena.Instance.GetComponent<StageSelector>() : null;
                if (stages == null || stages.stages == null || stages.Current >= stages.stages.Length) return null;
                foreach (var h in hazards) if (h.stage == stages.stages[stages.Current].title) return h;
                return null;
            }
        }

        /// <summary>Seconds since the round started.</summary>
        public float RoundTime { get; private set; }
        public bool Running => _running;
        /// <summary>0 at the end of the quiet time, 1 once the round has run for 'rampTime'.</summary>
        public float Ramp01 => Mathf.Clamp01((RoundTime - quietTime) / Mathf.Max(0.1f, rampTime));
        /// <summary>Current gap between events, for debugging / tuning.</summary>
        public float CurrentInterval => Mathf.Lerp(startInterval, minInterval, Ramp01);

        float _nextEvent, _nextTraps;
        bool _running;
        int _sameKindStreak;
        bool _lastWasTrap;
        int _nextId;
        Team _lastBoxIsland;
        int _boxStreak;

        public void BeginRound()
        {
            Clear();
            RoundTime = 0f;
            _nextEvent = quietTime;
            _nextTraps = 0f;
            _sameKindStreak = 0;
            _boxStreak = 0;
            _running = true;
        }

        /// <summary>Stops new spawns (round is over) but leaves what is on the islands.</summary>
        public void StopRound() => _running = false;

        public void Clear()
        {
            for (int i = Trap.All.Count - 1; i >= 0; i--) Trap.All[i].Remove();
            for (int i = BonusBox.All.Count - 1; i >= 0; i--) BonusBox.All[i].Remove(false);
            for (int i = BonusBox.Incoming.Count - 1; i >= 0; i--) BonusBox.Incoming[i].Remove(false);
        }

        void Update()
        {
            if (!_running || Arena.Instance == null) return;
            RoundTime += Time.deltaTime;
            if (RoundTime < _nextEvent) return;

            SpawnEvent();
            _nextEvent = RoundTime + CurrentInterval * Random.Range(0.8f, 1.2f);
        }

        void SpawnEvent()
        {
            bool trap = Random.value < trapChance;
            // never more than two of the same kind in a row
            if (trap == _lastWasTrap && _sameKindStreak >= 2) trap = !trap;
            _sameKindStreak = trap == _lastWasTrap ? _sameKindStreak + 1 : 1;
            _lastWasTrap = trap;

            // the warp gates are what this arena does; nothing lies on the ground on top of it
            if (trap && Arena.Instance.Warps) return;
            if (trap && RoundTime < _nextTraps) return;
            if (trap && SpawnTrapWave(TrapsThisWave()) > 0)
            {
                _nextTraps = RoundTime + trapGap;
                return;
            }
            {   // also when there is no room for another stone
                Team island = NextBoxIsland();
                SpawnBox(island, PickBonus(island));
                for (int t = 0; t < 2; t++)
                {
                    var side = (Team)t;
                    float luck = 0f;
                    foreach (var f in Fighter.All) if (f.team == side && f.isActiveAndEnabled) luck = Mathf.Max(luck, f.Mods.moreBoxes);
                    if (luck > 0f && Random.value < luck) SpawnBox(side, PickBonus(side));
                }
            }
        }

        int TrapsThisWave()
        {
            int max = Mathf.RoundToInt(Mathf.Lerp(trapsPerWaveStart, trapsPerWaveMax, Ramp01));
            if (max > 1 && Random.value < smallerWaveChance) max--;
            return Mathf.Max(1, max);
        }

        /// <summary>The same number of this arena's hazards on both islands, each at its own random spot. Returns how many there were.</summary>
        public int SpawnTrapWave(int perIsland)
        {
            var here = Here;
            bool blockers = here != null && here.kind == HazardKind.Blockers && blockerPrefab != null;
            int most = here != null ? here.max : maxTraps, made = 0;
            if (here != null) perIsland = Mathf.Max(1, Mathf.CeilToInt(perIsland * here.share - 0.01f));
            for (int t = 0; t < 2; t++)
            {
                var team = (Team)t;
                for (int i = 0; i < perIsland; i++)
                {
                    int there = blockers ? Blockers(team) : Count(team, true);
                    if (there >= most || !FindSpot(team, blockers ? boxDistanceFromFighter : minDistanceFromFighter, out Vector3 pos)) break;
                    // create first, then tell: inside '?.Invoke(...)' nothing is created while nobody listens (matches against bots)
                    if (blockers)
                    {
                        var type = BonusBox.BlockerType(Random.Range(0, Mathf.Max(1, blockerPrefab.looks.Length)));
                        var stone = CreateBox(team, pos, type, ++_nextId, Random.Range(-28f, 28f));
                        if (stone == null) continue;
                        made++;
                        BoxSpawned?.Invoke(stone);
                    }
                    else
                    {
                        var trap = CreateTrap(team, pos, ++_nextId);
                        if (trap == null) continue;
                        made++;
                        TrapSpawned?.Invoke(trap);
                    }
                }
            }
            return made;
        }

        /// <summary>One box with the given bonus on the given island.</summary>
        public void SpawnBox(Team island, BonusType type)
        {
            if (Count(island, false) >= maxBoxes || !FindSpot(island, boxDistanceFromFighter, out Vector3 pos)) return;
            var box = CreateBox(island, pos, type, ++_nextId, Random.Range(0f, 360f));
            BoxSpawned?.Invoke(box);
        }

        /// <summary>Old behaviour kept for testing: a box on each island.</summary>
        public void SpawnBoxes(BonusType type)
        {
            SpawnBox(Team.Player, type);
            SpawnBox(Team.Enemy, type);
        }

        // ---- creation without any spawn rules (also used by the joining phone, with the host's ids)

        public Trap CreateTrap(Team island, Vector3 position, int id)
        {
            var here = Here;
            var prefab = here != null && here.prefab != null ? here.prefab : trapPrefab;
            if (prefab == null) return null;
            var trap = Instantiate(prefab, position, Quaternion.identity, Parent);
            trap.NetId = id;
            trap.Init(island);
            HazardAppeared?.Invoke(trap.kind);
            return trap;
        }

        public BonusBox CreateBox(Team island, Vector3 position, BonusType type, int id, float yaw, float health = 0f)
        {
            bool blocker = type >= BonusBox.BlockerType(0) && blockerPrefab != null;
            if (boxPrefab == null) return null;
            var box = Instantiate(blocker ? blockerPrefab : boxPrefab, position, Quaternion.Euler(0f, yaw, 0f), Parent);
            box.NetId = id;
            if (health > 0f) box.maxHealth = health;
            box.Init(type, island);
            if (blocker) HazardAppeared?.Invoke(HazardKind.Blockers);
            return box;
        }

        Transform Parent => GameFeel.Instance != null ? GameFeel.Instance.dynamicRoot : null;

        /// <summary>Random, but never three boxes in a row for the same island.</summary>
        Team NextBoxIsland()
        {
            Team island = Random.value < 0.5f ? Team.Player : Team.Enemy;
            if (island == _lastBoxIsland && _boxStreak >= 2) island = island == Team.Player ? Team.Enemy : Team.Player;
            _boxStreak = island == _lastBoxIsland ? _boxStreak + 1 : 1;
            _lastBoxIsland = island;
            return island;
        }

        /// <summary>A bonus the champion living on that island can use.</summary>
        public BonusType PickBonus(Team island)
        {
            // 2v2: the box is made for one of the two, whoever is still standing
            Fighter owner = null;
            int seen = 0;
            foreach (var f in Fighter.All)
                if (f.team == island && f.isActiveAndEnabled && (f.IsAlive || owner == null) && Place.Has(f.transform.position))
                {
                    if (owner != null && !owner.IsAlive) seen = 0;
                    if (Random.Range(0, ++seen) == 0) owner = f;
                }
            if (owner == null || owner.Champion == null) return BonusType.Speed;
            // one of the three boxes its player set up
            return BoxBonuses.Draw(owner.Champion, owner.loadout, owner.Health >= owner.maxHealth);
        }

        int Count(Team team, bool traps)
        {
            int n = 0;
            var here = Place;
            if (traps) { foreach (var t in Trap.All) if (t.Island == team && !t.Thrown && here.Has(t.transform.position)) n++; }
            else
            {
                foreach (var b in BonusBox.All) if (b.Island == team && !b.Blocker && here.Has(b.transform.position)) n++;
                foreach (var b in BonusBox.Incoming) if (b.Island == team && !b.Blocker && here.Has(b.transform.position)) n++;
            }
            return n;
        }

        static int Blockers(Team team)
        {
            int n = 0;
            foreach (var b in BonusBox.All) if (b.Island == team && b.Blocker) n++;
            foreach (var b in BonusBox.Incoming) if (b.Island == team && b.Blocker) n++;
            return n;
        }

        /// <summary>One trap on this side, if there is room (Arena mode: somebody bought it). Always the spikes, whatever the map has.</summary>
        public Trap DropTrap(Team side, int most)
        {
            if (trapPrefab == null || Count(side, true) >= most || !FindSpot(side, minDistanceFromFighter, out Vector3 pos)) return null;
            var trap = PutTrap(side, pos, ++_nextId);
            TrapSpawned?.Invoke(trap);
            return trap;
        }

        /// <summary>The same trap in this place (on a friend's phone, with the host's number).</summary>
        public Trap PutTrap(Team side, Vector3 position, int id)
        {
            var trap = Instantiate(trapPrefab, position, Quaternion.identity, Parent);
            trap.NetId = id;
            trap.Init(side);
            return trap;
        }

        /// <summary>The numbers of this one's traps and boxes begin here, so two of them never use the same.</summary>
        public void CountFrom(int id) => _nextId = id;

        bool FindSpot(Team team, float fromFighters, out Vector3 spot)
        {
            for (int i = 0; i < 30; i++)
            {
                spot = Place.RandomPointInZone(team);
                float side = Mathf.Abs(spot.x - Place.IslandCenter(team).x);
                if (side > Place.WalkRadius * sideLimit) continue;
                if (IsFree(spot, fromFighters)) return true;
            }
            spot = Vector3.zero;
            return false;
        }

        bool IsFree(Vector3 p, float fromFighters)
        {
            foreach (var f in Fighter.All)
                if (Flat(f.transform.position - p) < fromFighters) return false;
            foreach (var t in Trap.All)
                if (Flat(t.transform.position - p) < Mathf.Max(minDistanceBetweenItems, t.radius + 1.2f)) return false;
            foreach (var b in BonusBox.All)
                if (Flat(b.transform.position - p) < minDistanceBetweenItems) return false;
            foreach (var b in BonusBox.Incoming)
                if (Flat(b.transform.position - p) < minDistanceBetweenItems) return false;
            return true;
        }

        static float Flat(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }
    }
}
