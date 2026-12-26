using System;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// One battle of the Arena mode, two against two: nobody comes back, the last team standing wins. Two of them can run at the same time
    /// on two arenas. It looks after everything that was picked and doesn't live in a hero's numbers: boxes, snacks and traps, second lives,
    /// the doctor of the team, the chained beast. After a while poison gas closes in (BrawlGas), so no battle goes on for ever.
    /// </summary>
    public class BrawlFight
    {
        /// <summary>Every hit is this much harder than in a duel: nobody comes back here, and most fights should be over before the gas has closed in.</summary>
        public const float Harder = 1.3f;
        /// <summary>The gas hurts in steps of this many seconds.</summary>
        const float GasStep = 0.5f;
        /// <summary>Chained beast: how long it grows, which share of its health breaks the chain, and what it is worth when it holds out.</summary>
        public const float BeastTime = 8f, BeastBreak = 0.4f, BeastSize = 0.65f, BeastMight = 0.55f, BeastArmour = 0.3f;

        public readonly BrawlTeam blue, red;
        /// <summary>
        /// The one of the two that is out of the match already. When three teams are left, whoever has no opponent fights this one instead of
        /// watching (the user's wish, 26 Dec 2026). They look like ghosts, and nobody loses health. Null in every other fight.
        /// </summary>
        public readonly BrawlTeam ghosts;
        /// <summary>On the map that all phones share the red team stands at the bottom: this phone sees it turned round, with its own team in front.</summary>
        public readonly bool turned;
        public readonly Arena arena;
        readonly ArenaDirector _director;
        readonly BrawlKit _kit;

        public float time;
        /// <summary>The round it belongs to (a long fight can still run when the player is back at the base), and which of the two it is.</summary>
        public int round, index;
        /// <summary>A friend's phone runs this match: it says who won, and it lets boxes and traps fall.</summary>
        public bool follows;
        public bool live, done, booked;
        public BrawlTeam winner, loser;
        public event Action<BrawlFight> Gassed;

        class Extra { public float boxAt, snackAt, trapAt, goneAt = -1f; public bool lastOne, raged; public float ragedAt = -100f; public int heat; }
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
        BrawlGas _gas;
        float _gasAt;

        public BrawlFight(BrawlTeam blue, BrawlTeam red, bool turned, Arena arena, ArenaDirector director, BrawlKit kit)
        {
            this.blue = blue;
            this.red = red;
            this.turned = turned;
            this.arena = arena;
            ghosts = blue.Out ? blue : red.Out ? red : null;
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
            foreach (var h in _everyone) Place(h);
            Aim();
        }

        /// <summary>One of them (once more, when a friend took another card at the last moment).</summary>
        public void Place(BrawlHero h)
        {
            var team = h.team == blue ? Team.Player : Team.Enemy;
            var f = h.body;
            f.gameObject.SetActive(true);
            f.team = team;
            f.ground = null;
            f.safe = false;
            f.ghost = h.team == ghosts && _kit != null ? _kit.ghostMaterial : null;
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
            f.Landed -= OnLanded;
            f.Landed += OnLanded;
            f.bubbles = Mathf.RoundToInt(h.Sum("bubble"));
            f.might = Harder;
            if (h.brain != null) { h.brain.enabled = true; h.brain.calm = 1f; h.brain.ResetTimers(); }
            if (h.bar != null) h.bar.gameObject.SetActive(true);
            _extras[h] = new Extra { boxAt = h.Every("boxes") * 0.5f, snackAt = h.Every("snacks") * 0.6f, trapAt = h.Every("traps") * 0.55f };
            float up = h.Sum("phoenix");
            if (up > 0f) f.secondWind = up * 0.01f;
            if (h.Sum("full") > 0f) f.AddUltiCharge(100000f);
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
                for (int n = Mathf.RoundToInt(h.Sum("head")); n > 0; n--) BonusBox.GiveBonus(f, Quick(h, n));
                if (h.Sum("beast") > 0f) Chain(h);
            }
        }

        /// <summary>Different in every round and for everybody, but the same on every phone.</summary>
        BonusType Quick(BrawlHero h, int n)
        {
            var some = new[] { BonusType.Speed, BonusType.Damage, BonusType.RapidFire, BonusType.DoubleThrow, BonusType.Giant };
            return some[(round * 7 + h.look * 3 + h.team.index * 2 + h.seat + n) % some.Length];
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
            foreach (var h in _everyone) Shout(h);
            if (!follows) Fall(dt);
            Gas();
        }

        /// <summary>Somebody gets angry, or hot: everybody should see that he hits harder from now on.</summary>
        void Shout(BrawlHero h)
        {
            var x = _extras[h];
            var f = h.body;
            bool angry = f.Raging, hot = f.Mods.heat > 0f && f.Heat >= Fighter.MostHeat;
            if (angry && !x.raged && time - x.ragedAt > 6f)     // (not every time when he is healed a bit and hit again)
            {
                x.ragedAt = time;
                Say(f, "RAGE!", new Color(1f, 0.32f, 0.2f));
            }
            if (hot && x.heat < Fighter.MostHeat) Say(f, "HOT HAND!", new Color(1f, 0.62f, 0.12f));
            x.raged = angry;
            x.heat = f.Heat;
        }

        static void Say(Fighter f, string word, Color color)
        {
            var feel = GameFeel.Instance;
            if (feel == null) return;
            f.Punch(0.2f, 0.4f);
            feel.Popup(word, f.transform.position + Vector3.up * 2.7f, color, 1.15f);
            feel.Spawn(feel.burstVfx, f.transform.position + Vector3.up * 0.1f, Quaternion.identity, color);
        }

        /// <summary>One of his hits landed. TEAM DOCTOR: a part of it heals his partner (on the phone that plays him; the others hear his health from there).</summary>
        void OnLanded(Fighter f, float dealt)
        {
            if (!live || done) return;
            foreach (var h in _everyone)
            {
                if (h.body != f) continue;
                float share = h.Sum("doctor");
                var mate = h.team.heroes[1 - h.seat].body;
                if (share <= 0f || !mate.IsAlive) return;
                float got = mate.Heal(dealt * share * 0.01f);
                if (got >= 1f && GameFeel.Instance != null) GameFeel.Instance.PlayHeal(mate, got, false, f.transform.position);
                return;
            }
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
                float boxes = h.Every("boxes"), snacks = h.Every("snacks"), traps = h.Every("traps");
                if (boxes > 0f && time >= x.boxAt)
                {
                    x.boxAt = time + boxes;
                    _director.SpawnBox(own, _director.PickBonus(own));
                }
                if (snacks > 0f && time >= x.snackAt)
                {
                    x.snackAt = time + snacks;
                    _director.SpawnBox(own, BonusType.Heal);
                }
                if (traps > 0f && time >= x.trapAt)
                {
                    x.trapAt = time + traps;
                    _director.DropTrap(own == Team.Player ? Team.Enemy : Team.Player, 4);
                }
            }
        }

        void Gas()
        {
            if (time < BrawlGas.After) return;
            if (_gas == null)
            {
                _gas = BrawlGas.Over(arena, _kit);
                _gasAt = time + 1f;
                Gassed?.Invoke(this);
            }
            _gas.Close(time);
            if (time < _gasAt) return;
            _gasAt = time + GasStep;
            float amount = (BrawlGas.Hurts + BrawlGas.HurtsMore * (time - BrawlGas.After)) * GasStep;
            foreach (var h in _everyone)
            {
                var f = h.body;
                // (whoever is played on another phone gets it from there)
                if (!f.IsAlive || f.isRemote || !_gas.Hits(f.transform.position)) continue;
                // everybody loses the same share, however much health he has
                float now = amount * f.maxHealth * 0.01f;
                if (!f.TryBurn(now, 0.1f, null)) continue;
                if (GameFeel.Instance != null) GameFeel.Instance.PlayPoison(f, now);
                if (NetGame.Online) NetGame.Session.OnLocalHit(null, 0, f, now, Vector3.zero, f.Health, true);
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
            feel.Popup("REVIVE!", f.transform.position + Vector3.up * 2.6f, new Color(1f, 0.85f, 0.25f), 1.5f);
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
            if (!mate.body.IsAlive) { if (!follows) Finish(Other(fallen.team)); return; }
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

        /// <summary>From now on this phone decides about it (the one that did is gone). A team that is down already has lost.</summary>
        public void Lead()
        {
            follows = false;
            if (!live || done) return;
            foreach (var t in new[] { blue, red })
                if (!t.heroes[0].body.IsAlive && !t.heroes[1].body.IsAlive) { Finish(Other(t)); return; }
        }

        public void Finish(BrawlTeam who)
        {
            if (done) return;
            done = true;
            winner = who;
            loser = Other(who);
            foreach (var h in who.heroes) if (h.body.IsAlive) h.body.Celebrate();
            foreach (var h in _everyone) if (h.brain != null) h.brain.enabled = false;
            if (_gas != null) _gas.Leave();
            // what is still in the air hurts nobody any more
            for (int i = Projectile.Active.Count - 1; i >= 0; i--)
                if (arena.Has(Projectile.Active[i].transform.position)) Projectile.Active[i].Despawn();
        }

        /// <summary>The arena is empty again.</summary>
        public void Sweep()
        {
            foreach (var h in _everyone) { h.body.Died -= OnDied; h.body.Rose -= OnRose; h.body.Blocked -= OnBlocked; h.body.Landed -= OnLanded; }
            foreach (var b in beasts) if (b.chains != null) b.chains.Gone();
            beasts.Clear();
            if (_gas != null) UnityEngine.Object.Destroy(_gas.gameObject);
            for (int i = Trap.All.Count - 1; i >= 0; i--) if (arena.Has(Trap.All[i].transform.position)) Trap.All[i].Remove();
            for (int i = BonusBox.All.Count - 1; i >= 0; i--) if (arena.Has(BonusBox.All[i].transform.position)) BonusBox.All[i].Remove(false);
            for (int i = BonusBox.Incoming.Count - 1; i >= 0; i--) if (arena.Has(BonusBox.Incoming[i].transform.position)) BonusBox.Incoming[i].Remove(false);
            for (int i = Projectile.Active.Count - 1; i >= 0; i--)
                if (arena.Has(Projectile.Active[i].transform.position)) Projectile.Active[i].Despawn();
        }
    }
}
