using System;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Counts what happened in a match for the result screen. Everything is counted from what this phone saw,
    /// which in multiplayer is the same on both phones (hits, throws, boxes and traps are all shared events).
    /// </summary>
    public class MatchStats : MonoBehaviour
    {
        public static MatchStats Instance { get; private set; }

        [Serializable]
        public class Side
        {
            public float damage;
            public int throws;
            public int hits;
            public int boosters;
            public int denies;
            public int stuns;
            public int kills;

            /// <summary>Share of throws that hit the opponent, 0-100 (several hits from one throw still count as hits).</summary>
            public int Accuracy => throws <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(100f * hits / throws), 0, 100);
        }

        public Fighter playerFighter;
        public Fighter enemyFighter;

        public Side player = new Side();
        public Side enemy = new Side();

        /// <summary>Only the player's own, also in 2v2: traps stepped on and ultis thrown (for quests).</summary>
        [NonSerialized] public int ownTraps, ownUltis;

        public Side Of(Team team) => team == Team.Player ? player : enemy;
        Side Other(Team team) => team == Team.Player ? enemy : player;

        void OnEnable()
        {
            Instance = this;
            Hook(playerFighter, true);
            Hook(enemyFighter, true);
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            Hook(playerFighter, false);
            Hook(enemyFighter, false);
        }

        internal void Hook(Fighter f, bool on)
        {
            if (f == null) return;
            f.Damaged -= OnDamaged;
            f.VolleyFired -= OnVolley;
            f.Stunned -= OnStunned;
            f.UltiFired -= OnUlti;
            if (!on) return;
            f.Damaged += OnDamaged;
            f.VolleyFired += OnVolley;
            f.Stunned += OnStunned;
            f.UltiFired += OnUlti;
        }

        public void ResetAll()
        {
            player = new Side();
            enemy = new Side();
            ownTraps = ownUltis = 0;
        }

        void OnDamaged(Fighter victim, float amount, bool direct)
        {
            if (victim.HurtByGround) return;    // lava: nobody's hit
            var attacker = Other(victim.team);
            attacker.damage += amount;
            if (direct) attacker.hits++;
        }

        void OnVolley(Fighter thrower) => Of(thrower.team).throws++;
        void OnStunned(Fighter victim)
        {
            if (victim.StunnedByTrap) AddTrap(victim);
        }

        /// <summary>Caught by the arena: spikes, roots, or a step onto ice or lava.</summary>
        public void AddTrap(Fighter victim)
        {
            Of(victim.team).stuns++;
            if (victim == playerFighter) ownTraps++;
        }

        void OnUlti(Fighter thrower) { if (thrower == playerFighter) ownUltis++; }

        public void AddBooster(Team team) => Of(team).boosters++;
        public void AddDeny(Team team) => Of(team).denies++;
        public void AddKill(Team team) => Of(team).kills++;
    }
}
