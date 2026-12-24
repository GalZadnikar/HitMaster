using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// One battle of the Arena mode, two against two: nobody comes back, the last team standing wins. Two of them can run at the same time
    /// on two arenas. It looks after everything that was picked and doesn't live in a hero's numbers: boxes and traps, second lives,
    /// the chained beast. After a while the ground gets hot, so no battle goes on for ever.
    /// </summary>
    public class BrawlFight
    {
        /// <summary>Seconds until the heat begins, how much it takes at first and how much more every second.</summary>
        public const float HeatAfter = 28f, HeatFrom = 3f, HeatMore = 1.2f;
        /// <summary>Every hit is this much harder than in a duel: nobody comes back here, and a fight should be over before the ground gets hot.</summary>
        public const float Harder = 1.3f;
        /// <summary>Chained beast: how long it grows, which share of its health breaks the chain, and what it is worth when it holds out.</summary>
        public const float BeastTime = 8f, BeastBreak = 0.4f, BeastSize = 0.65f, BeastMight = 0.55f, BeastArmour = 0.3f;

        public readonly BrawlTeam blue, red;
        public readonly Arena arena;
        readonly ArenaDirector _director;
        readonly BrawlKit _kit;

        public float time;
        /// <summary>The round it belongs to: a long fight can still run when the player is back at the base.</summary>
        public int round;
        public bool live, done, booked;
        public BrawlTeam winner, loser;
        public event Action<BrawlFight> Hot;

        class Extra { public float boxAt, trapAt, goneAt = -1f; public bool lastOne; }
        readonly Dictionary<BrawlHero, Extra> _extras = new Dictionary<BrawlHero, Extra>();

        /// <summary>A hero in chains, or one who was.</summary>
        public class Beast
        {
            public BrawlHero hero;
            public float charge, health, taken;
            public bool free, held;
            public BrawlChains chains;
        }
        public readonly List<Beast> beasts = new List<Beast>();
        float _heatAt = HeatAfter;
        bool _heatTold;

        public BrawlFight(BrawlTeam blue, BrawlTeam red, Arena arena, ArenaDirector director, BrawlKit kit)
        {
            this.blue = blue;
            this.red = red;
            this.arena = arena;
            _director = director;
            _kit = kit;
            _everyone = new[] { blue.heroes[0], red.heroes[0], blue.heroes[1], red.heroes[1] };
        }

        public bool Has(BrawlTeam team) => team == blue || team == red;
        public BrawlTeam Other(BrawlTeam team) => team == blue ? red : blue;
        readonly BrawlHero[] _everyone;

        /// <summary>All four on their places, as strong as they are by now, and still held.</summary>
        public void Place()
        {
            foreach (var h in _everyone)
            {
                var team = h.team == blue ? Team.Player : Team.Enemy;
                var f = h.body;
                f.gameObject.SetActive(true);
                f.team = team;
                f.ground = null;
                f.safe = false;
                h.Dress();
                f.ResetUlti();
                bool beast = h.Sum("beast") > 0f;
                float x = (h.seat == 0 ? -3f : 3f) * (team == Team.Player ? 1f : -1f);
                f.transform.position = arena.ZoneCenter(team);
                f.ResetForRound(arena.ZoneCenter(team) + (beast ? Vector3.zero : Vector3.right * x));
                f.controlLocked = true;
                f.Died -= OnDied;
                f.Died += OnDied;
                f.Rose -= OnRose;
                f.Rose += OnRose;
                f.Blocked -= OnBlocked;
                f.Blocked += OnBlocked;
                f.bubbles = Mathf.RoundToInt(h.Sum("bubble"));
                f.might = Harder;
                if (h.brain != null) { h.brain.enabled = true; h.brain.calm = 1f; h.brain.ResetTimers(); }
                if (h.bar != null) h.bar.gameObject.SetActive(true);
                _extras[h] = new Extra { boxAt = h.Every("boxes") * 0.5f, trapAt = h.Every("traps") * 0.55f };
                float up = h.Sum("phoenix");
                if (up > 0f) f.secondWind = up * 0.01f;
                if (h.Sum("full") > 0f) f.AddUltiCharge(100000f);
            }
            Aim();
        }

        public void Begin()
        {
            live = true;
            time = 0f;
            foreach (var h in _everyone)
            {
                var f = h.body;
                f.controlLocked = false;
                if (h.brain != null) h.brain.ResetTimers();
                if (h.Sum("triple") > 0f) f.HoldBonus(BonusType.TripleShot);
                for (int n = Mathf.RoundToInt(h.Sum("head")); n > 0; n--) BonusBox.GiveBonus(f, Quick());
                if (h.Sum("beast") > 0f) Chain(h);
            }
        }

        static BonusType Quick()
        {
            var some = new[] { BonusType.Speed, BonusType.Damage, BonusType.RapidFire, BonusType.DoubleThrow, BonusType.Giant };
            return some[Random.Range(0, some.Length)];
        }

        public void Tick(float dt)
        {
            if (!live || done) return;
            time += dt;
            Aim();
            foreach (var pair in _extras)
                if (pair.Value.goneAt > 0f && time >= pair.Value.goneAt)
                {
                    // whoever is down doesn't lie in the way
                    pair.Value.goneAt = -1f;
                    if (GameFeel.Instance != null) GameFeel.Instance.PlayItemSpawn(pair.Key.body.transform.position);
                    pair.Key.body.Vanish();
                }
            foreach (var b in beasts) Grow(b, dt);
            Fall(dt);
            Heat();
        }

        // ------------------------------------------------------------------ who aims at whom

        void Aim()
        {
            for (int i = 0; i < 2; i++)
            {
                Choose(blue.heroes[i], red);
                Choose(red.heroes[i], blue);
            }
        }

        /// <summary>The nearer one. A hero in chains is worth more: before it gets too big, or simply because it can't run.</summary>
        void Choose(BrawlHero h, BrawlTeam against)
        {
            Fighter f = h.body, a = against.heroes[0].body, b = against.heroes[1].body;
            float da = Vector3.Distance(f.transform.position, a.transform.position), db = Vector3.Distance(f.transform.position, b.transform.position);
            if (f.opponent == a) da -= 1f;
            if (f.opponent == b) db -= 1f;
            if (h.brain != null)
            {
                // the first bot of a team goes for the chains, the second one mostly for whoever protects them
                if (a.chained) da -= h.seat == 0 ? 9f : 2f;
                if (b.chained) db -= h.seat == 0 ? 9f : 2f;
            }
            f.opponent = !b.IsAlive || (a.IsAlive && da < db) ? a : b;
        }

        // ------------------------------------------------------------------ what falls from the sky

        void Fall(float dt)
        {
            foreach (var h in _everyone)
            {
                if (!h.body.IsAlive) continue;
                var x = _extras[h];
                var own = h.body.team;
                float boxes = h.Every("boxes"), traps = h.Every("traps");
                if (boxes > 0f && time >= x.boxAt)
                {
                    x.boxAt = time + boxes;
                    _director.SpawnBox(own, _director.PickBonus(own));
                }
                if (traps > 0f && time >= x.trapAt)
                {
                    x.trapAt = time + traps;
                    _director.DropTrap(own == Team.Player ? Team.Enemy : Team.Player, _director.trapPrefab, 4);
                }
            }
        }

        void Heat()
        {
            if (time < _heatAt) return;
            if (!_heatTold) { _heatTold = true; Hot?.Invoke(this); }
            _heatAt = time + 1f;
            float amount = HeatFrom + HeatMore * (time - HeatAfter);
            foreach (var h in _everyone)
            {
                var f = h.body;
                // everybody loses the same share, however much health he has
                float now = amount * f.maxHealth * 0.01f;
                if (f.IsAlive && f.TryBurn(now, 0.1f, null) && GameFeel.Instance != null) GameFeel.Instance.PlayBurn(f, now);
            }
        }

        // ------------------------------------------------------------------ the chained beast

        void Chain(BrawlHero h)
        {
            var f = h.body;
            f.chained = true;
            var b = new Beast { hero = h, health = f.Health };
            if (_kit != null && _kit.chainLink != null) b.chains = BrawlChains.Put(f, _kit);
            beasts.Add(b);
            if (GameFeel.Instance != null) GameFeel.Instance.Popup("HOLD OUT!", f.transform.position + Vector3.up * 3.2f, new Color(1f, 0.72f, 0.18f), 1.2f);
        }

        void Grow(Beast b, float dt)
        {
            var f = b.hero.body;
            if (b.free) return;
            if (!f.IsAlive) { Free(b, false); return; }
            // healing doesn't mend a chain
            if (f.Health < b.health) b.taken += b.health - f.Health;
            b.health = f.Health;
            b.charge = Mathf.Min(1f, b.charge + dt / BeastTime);
            Strength(b);
            if (b.chains != null) b.chains.Show(b.charge, b.taken / (f.maxHealth * BeastBreak));
            if (b.charge >= 1f) Free(b, true);
            else if (b.taken >= f.maxHealth * BeastBreak) Free(b, false);
        }

        static void Strength(Beast b)
        {
            var f = b.hero.body;
            f.swell = 1f + BeastSize * b.charge;
            f.might = Harder * (1f + BeastMight * b.charge);
            f.armour = 1f - BeastArmour * b.charge;
        }

        void Free(Beast b, bool held)
        {
            b.free = true;
            b.held = held;
            var f = b.hero.body;
            f.chained = false;
            if (b.chains != null) b.chains.Break();
            if (!f.IsAlive) return;
            var feel = GameFeel.Instance;
            if (feel == null) return;
            f.Punch(held ? 0.45f : 0.25f, 0.5f);
            feel.Popup(held ? "THE BEAST IS FREE!" : "CHAINS BROKEN!", f.transform.position + Vector3.up * 3f, held ? new Color(1f, 0.55f, 0.15f) : Color.white, held ? 1.5f : 1.1f);
            feel.PlayExplosion(f.transform.position, held ? 3f : 1.6f, f.team, false);
        }

        // ------------------------------------------------------------------ falling

        void OnRose(Fighter f)
        {
            var feel = GameFeel.Instance;
            if (feel == null) return;
            feel.Popup("SECOND LIFE!", f.transform.position + Vector3.up * 2.6f, new Color(1f, 0.6f, 0.2f), 1.3f);
            feel.PlayExplosion(f.transform.position, 1.8f, f.team, false);
        }

        static void OnBlocked(Fighter f)
        {
            if (GameFeel.Instance != null) GameFeel.Instance.Popup("BLOCKED!", f.transform.position + Vector3.up * 2.4f, new Color(0.62f, 0.9f, 1f), 1f);
        }

        void OnDied(Fighter f)
        {
            if (!live || done) return;
            BrawlHero fallen = null;
            foreach (var h in _everyone) if (h.body == f) fallen = h;
            if (fallen == null) return;
            foreach (var h in _everyone) if (h.body == f.lastHitBy && h.team != fallen.team) { h.kos++; if (h.Sum("hunter") > 0f) h.hunted++; }
            var mate = fallen.team.heroes[1 - fallen.seat];
            if (!mate.body.IsAlive) { Finish(Other(fallen.team)); return; }
            _extras[fallen].goneAt = time + 1.5f;
            float last = mate.Sum("last");
            if (last > 0f && !_extras[mate].lastOne)
            {
                _extras[mate].lastOne = true;
                mate.body.might *= 1f + last * 0.01f;
                mate.body.moveSpeed *= 1f + last * 0.005f;
                mate.body.Heal(mate.body.maxHealth * last * 0.005f);
                if (GameFeel.Instance != null) GameFeel.Instance.Popup("LAST ONE STANDING!", mate.body.transform.position + Vector3.up * 2.6f, new Color(1f, 0.85f, 0.2f), 1.05f);
            }
        }

        public void Finish(BrawlTeam who)
        {
            if (done) return;
            done = true;
            winner = who;
            loser = Other(who);
            foreach (var h in who.heroes) if (h.body.IsAlive) h.body.Celebrate();
            foreach (var h in _everyone) if (h.brain != null) h.brain.enabled = false;
            // what is still in the air hurts nobody any more
            for (int i = Projectile.Active.Count - 1; i >= 0; i--)
                if (arena.Has(Projectile.Active[i].transform.position)) Projectile.Active[i].Despawn();
        }

        /// <summary>The arena is empty again.</summary>
        public void Sweep()
        {
            foreach (var h in _everyone) { h.body.Died -= OnDied; h.body.Rose -= OnRose; h.body.Blocked -= OnBlocked; }
            foreach (var b in beasts) if (b.chains != null) b.chains.Gone();
            beasts.Clear();
            for (int i = Trap.All.Count - 1; i >= 0; i--) if (arena.Has(Trap.All[i].transform.position)) Trap.All[i].Remove();
            for (int i = BonusBox.All.Count - 1; i >= 0; i--) if (arena.Has(BonusBox.All[i].transform.position)) BonusBox.All[i].Remove(false);
            for (int i = BonusBox.Incoming.Count - 1; i >= 0; i--) if (arena.Has(BonusBox.Incoming[i].transform.position)) BonusBox.Incoming[i].Remove(false);
            for (int i = Projectile.Active.Count - 1; i >= 0; i--)
                if (arena.Has(Projectile.Active[i].transform.position)) Projectile.Active[i].Despawn();
        }
    }
}
