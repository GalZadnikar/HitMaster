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
    ///   Trap event: a wave of traps on BOTH islands (same number on each, so it stays fair). Waves get bigger
    ///               as the round goes on.
    /// In a multiplayer match only the host runs this; the joining phone gets the spawns from the host.
    /// </summary>
    public class ArenaDirector : MonoBehaviour
    {
        public Trap trapPrefab;
        public BonusBox boxPrefab;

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
        public int trapsPerWaveMax = 3;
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

        /// <summary>Raised when this director creates a trap / box (the host forwards these to the other phone).</summary>
        public event Action<Trap> TrapSpawned;
        public event Action<BonusBox> BoxSpawned;

        /// <summary>Seconds since the round started.</summary>
        public float RoundTime { get; private set; }
        public bool Running => _running;
        /// <summary>0 at the end of the quiet time, 1 once the round has run for 'rampTime'.</summary>
        public float Ramp01 => Mathf.Clamp01((RoundTime - quietTime) / Mathf.Max(0.1f, rampTime));
        /// <summary>Current gap between events, for debugging / tuning.</summary>
        public float CurrentInterval => Mathf.Lerp(startInterval, minInterval, Ramp01);

        float _nextEvent;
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

            if (trap) SpawnTrapWave(TrapsThisWave());
            else
            {
                Team island = NextBoxIsland();
                SpawnBox(island, PickBonus(island));
            }
        }

        int TrapsThisWave()
        {
            int max = Mathf.RoundToInt(Mathf.Lerp(trapsPerWaveStart, trapsPerWaveMax, Ramp01));
            if (max > 1 && Random.value < smallerWaveChance) max--;
            return Mathf.Max(1, max);
        }

        /// <summary>The same number of traps on both islands, each at its own random spot.</summary>
        public void SpawnTrapWave(int perIsland)
        {
            for (int t = 0; t < 2; t++)
            {
                var team = (Team)t;
                for (int i = 0; i < perIsland; i++)
                {
                    if (Count(team, true) >= maxTraps || !FindSpot(team, minDistanceFromFighter, out Vector3 pos)) break;
                    var trap = CreateTrap(team, pos, ++_nextId);
                    TrapSpawned?.Invoke(trap);
                }
            }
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
            if (trapPrefab == null) return null;
            var trap = Instantiate(trapPrefab, position, Quaternion.identity, Parent);
            trap.NetId = id;
            trap.Init(island);
            return trap;
        }

        public BonusBox CreateBox(Team island, Vector3 position, BonusType type, int id, float yaw, float health = 0f)
        {
            if (boxPrefab == null) return null;
            var box = Instantiate(boxPrefab, position, Quaternion.Euler(0f, yaw, 0f), Parent);
            box.NetId = id;
            if (health > 0f) box.maxHealth = health;
            box.Init(type, island);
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
            Fighter owner = null;
            foreach (var f in Fighter.All) if (f.team == island) owner = f;
            BonusType[] pool = owner != null && owner.Champion != null && owner.Champion.bonuses != null && owner.Champion.bonuses.Length > 0
                ? owner.Champion.bonuses
                : new[] { BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Heal, BonusType.Speed, BonusType.TripleShot };

            for (int i = 0; i < 6; i++)
            {
                var type = pool[Random.Range(0, pool.Length)];
                // a heal its owner doesn't need is a wasted box
                if (type == BonusType.Heal && owner != null && owner.Health >= owner.maxHealth && pool.Length > 1) continue;
                return type;
            }
            return pool[0];
        }

        int Count(Team team, bool traps)
        {
            int n = 0;
            if (traps) { foreach (var t in Trap.All) if (t.Island == team) n++; }
            else
            {
                foreach (var b in BonusBox.All) if (b.Island == team) n++;
                foreach (var b in BonusBox.Incoming) if (b.Island == team) n++;
            }
            return n;
        }

        bool FindSpot(Team team, float fromFighters, out Vector3 spot)
        {
            for (int i = 0; i < 30; i++)
            {
                spot = Arena.Instance.RandomPointInZone(team);
                float side = Mathf.Abs(spot.x - Arena.Instance.IslandCenter(team).x);
                if (side > Arena.Instance.WalkRadius * sideLimit) continue;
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
                if (Flat(t.transform.position - p) < minDistanceBetweenItems) return false;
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
