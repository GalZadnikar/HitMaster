namespace DawnOfPlay.HitMaster
{
    /// <summary>What a hero's boosts change, all together. Factors start at 1 and extras at 0, which changes nothing.</summary>
    public struct BoostMods
    {
        // ---- the hero
        /// <summary>Extra throws in hand.</summary>
        public int ammo;
        public float reload, health, speed;
        /// <summary>Size of the body: how big it looks and how easy it is to hit.</summary>
        public float size;
        /// <summary>Health back for every direct hit that lands.</summary>
        public float healOnHit;

        // ---- every shot
        public float damage, shotSize, shotSpeed;
        /// <summary>Every so many throws a second one follows for free (0 = never).</summary>
        public int freeThrowEvery;

        // ---- one kind of shot only
        /// <summary>Fire and ice: size and life of what is left on the ground, damage of the flames, running speed on the ice.</summary>
        public float patchSize, patchTime, burn, iceSpeed;
        /// <summary>Every snowball leaves ice, not only the one from a full hand.</summary>
        public bool alwaysIce;
        /// <summary>Boomerang: damage on the way back, and how much of a throw a catch gives back.</summary>
        public float returnDamage, catchAmmo;
        /// <summary>Splitter: wait before the shards fly, their size and damage, and three more of them.</summary>
        public float shardDelay, shardSize, shardDamage;
        public bool starburst;
        /// <summary>Bomb: time in the air, size of the blast, and one more hop with all of them as strong as the first blast.</summary>
        public float flight, blast;
        public bool bouncy;
        /// <summary>Black hole.</summary>
        public float holePull, holeSize;

        public static BoostMods None => new BoostMods
        {
            reload = 1f, health = 1f, speed = 1f, size = 1f, damage = 1f, shotSize = 1f, shotSpeed = 1f,
            patchSize = 1f, patchTime = 1f, burn = 1f, iceSpeed = 1f, returnDamage = 1f, catchAmmo = 1f,
            shardDelay = 1f, shardSize = 1f, shardDamage = 1f, flight = 1f, blast = 1f, holePull = 1f, holeSize = 1f,
        };
    }

    public class BoostOption
    {
        public delegate void Tweak(ref BoostMods m);

        public readonly string name, text;
        /// <summary>Name of the picture, one of Boosts.Icons.</summary>
        public readonly string icon;
        public readonly Tweak tweak;

        public BoostOption(string name, string icon, string text, Tweak tweak)
        {
            this.name = name;
            this.icon = icon;
            this.text = text;
            this.tweak = tweak;
        }
    }

    /// <summary>What one fighter brings into a match besides the hero: its level and the boosts that were picked.</summary>
    public struct Loadout
    {
        /// <summary>Scales health and damage, and opens the boost steps.</summary>
        public int level;
        /// <summary>Two bits per step: 0 = nothing picked yet, 1 = the first option, 2 = the second.</summary>
        public int picks;
        /// <summary>Matches with friends: every step is open, whatever the level (a step without a pick takes its first option).</summary>
        public bool everything;
        /// <summary>What is in the three boxes, as one number (see BoxBonuses.Code). 0 = nothing picked yet.</summary>
        public int boxes;

        public static Loadout Basic => new Loadout { level = 1 };

        /// <summary>For a match with friends, where everyone is equally strong. 'seconds' = one bit per step with the second option.</summary>
        public static Loadout Friendly(int seconds, int boxes = 0)
        {
            var l = new Loadout { level = 1, everything = true, boxes = boxes };
            for (int step = 0; step < Boosts.Steps; step++) l.picks |= ((seconds >> step & 1) + 1) << (step * 2);
            return l;
        }

        /// <summary>The steps with the second option picked, one bit each.</summary>
        public int Seconds
        {
            get
            {
                int bits = 0;
                for (int step = 0; step < Boosts.Steps; step++) if ((picks >> (step * 2) & 3) == 2) bits |= 1 << step;
                return bits;
            }
        }

        /// <summary>The option in use on a step: 0 = none, 1 = the first, 2 = the second.</summary>
        public int Option(int step)
        {
            if (!everything && level < Boosts.Levels[step]) return 0;
            if (step == Boosts.UltiStep) return 1;
            int pick = picks >> (step * 2) & 3;
            return pick == 0 && everything ? 1 : pick;
        }

        public bool HasUlti => Option(Boosts.UltiStep) > 0;

        // Level and picks travel between phones in one number: 4 bits each for the level and the boosts, 8 for the boxes.
        public ushort Packed => Pack(level, Seconds, boxes);
        public static ushort Pack(int level, int seconds, int boxes) => (ushort)((level & 15) | (seconds & 15) << 4 | (boxes & 255) << 8);
        public static int LevelIn(ushort packed) => packed & 15;
        public static int SecondsIn(ushort packed) => packed >> 4 & 15;
        public static int BoxesIn(ushort packed) => packed >> 8 & 255;
    }

    /// <summary>
    /// The boosts on every hero's way up: four steps, each opened by a hero level. On most of them the player picks one of two,
    /// made for the way that hero plays; the third is always the ulti and the last one is the strongest.
    /// The two options of a step are worth about the same (measured with thousands of simulated duels, see the project doc).
    /// Used in matches that count and in matches with friends. All numbers are playtest values.
    /// </summary>
    public static class Boosts
    {
        public const int Steps = 4, UltiStep = 2;
        /// <summary>Hero level that opens each step. The levels in between only make the hero stronger, so a new step stays something special.</summary>
        public static readonly int[] Levels = { 3, 5, 6, 8 };

        /// <summary>The step that this hero level opens, or -1.</summary>
        public static int StepAt(int level) => System.Array.IndexOf(Levels, level);
        /// <summary>The next level above this one that opens a step, or -1.</summary>
        public static int NextStepLevel(int level)
        {
            foreach (int l in Levels) if (l > level) return l;
            return -1;
        }

        const string Bag = "Icon_Bag", Watch = "Icon_Stopwatch", Meat = "Icon_Food_Meat", Boots = "Icon_Boots", Star = "Icon_Star_Red", Dice = "Icon_Dice",
            Hammer = "Icon_Hammer", Oil = "Icon_Oil", Shield = "Icon_Shield", Glass = "Icon_Hourglass", Energy = "Icon_Energy_Yellow", Bolt = "Icon_Bolt",
            Target = "Icon_Target", Sword = "Icon_Sword", Shard = "Icon_Gem03_Diamond_Purple", Shards = "Icon_Gems", Bomb = "Icon_Bomb_Bomb",
            Dynamite = "Icon_Bomb_Dynamite", Magnet = "Icon_Magnetic", Heart = "Icon_Heart", Ice = "Icon_Gem01_Blue", Cold = "Icon_Potion01_Blue", Hole = "Icon_Mana",
            Booster = "Icon_Booster";
        /// <summary>Every picture an option may use (Build Main Menu hands them to the menu).</summary>
        public static readonly string[] Icons = { Bag, Watch, Meat, Boots, Star, Dice, Hammer, Oil, Shield, Glass, Energy, Bolt, Target, Sword, Shard, Shards,
            Bomb, Dynamite, Magnet, Heart, Ice, Cold, Hole, Booster };

        static BoostOption[] Pick(BoostOption a, BoostOption b) => new[] { a, b };
        static BoostOption[] Ulti(string name, string text) => new[] { new BoostOption(name, Star, "ULTI: land hits to charge it, then " + text, null) };

        // One list per kind of shot, in the order of ShotKind.
        static readonly BoostOption[][][] All =
        {
            new[] // Chopper: one good cleaver at a time, then more of them
            {
                Pick(new BoostOption("SECOND CLEAVER", Bag, "Carry two cleavers. Each one reloads slower.", (ref BoostMods m) => { m.ammo = 1; m.reload = 1.4f; }),
                     new BoostOption("QUICK HANDS", Watch, "Reload 30% faster.", (ref BoostMods m) => m.reload = 0.7f)),
                Pick(new BoostOption("BIG BOY", Meat, "15% more health, but 10% bigger.", (ref BoostMods m) => { m.health = 1.15f; m.size = 1.1f; }),
                     new BoostOption("LIGHT FEET", Boots, "Run 8% faster and be 5% smaller.", (ref BoostMods m) => { m.speed = 1.08f; m.size = 0.95f; })),
                Ulti("GIANT CLEAVER", "throw a cleaver as wide as a door."),
                Pick(new BoostOption("FREE THROW", Dice, "A free cleaver follows every 4th throw.", (ref BoostMods m) => m.freeThrowEvery = 4),
                     new BoostOption("HEAVY IRON", Hammer, "Cleavers are 35% bigger and hit 7% harder.", (ref BoostMods m) => { m.shotSize = 1.35f; m.damage = 1.07f; })),
            },
            new[] // Blaze: the ground does the work
            {
                Pick(new BoostOption("HOT HANDS", Watch, "Reload 30% faster.", (ref BoostMods m) => m.reload = 0.7f),
                     new BoostOption("BIG POOL", Oil, "Fire pools are 30% wider.", (ref BoostMods m) => m.patchSize = 1.3f)),
                Pick(new BoostOption("LIGHT FEET", Boots, "Run 12% faster.", (ref BoostMods m) => m.speed = 1.12f),
                     new BoostOption("THICK SKIN", Shield, "8% more health.", (ref BoostMods m) => m.health = 1.08f)),
                Ulti("INFERNO", "set half an island on fire."),
                Pick(new BoostOption("SLOW BURN", Glass, "Fire pools burn more than twice as long.", (ref BoostMods m) => m.patchTime = 2.25f),
                     new BoostOption("WILDFIRE", Energy, "Flames hurt 75% more.", (ref BoostMods m) => m.burn = 1.75f)),
            },
            new[] // Boomer: throw, hit twice, catch, throw again
            {
                Pick(new BoostOption("FAST RANG", Bolt, "The boomerang flies 12% faster.", (ref BoostMods m) => m.shotSpeed = 1.12f),
                     new BoostOption("WIDE RANG", Target, "The boomerang is 35% bigger.", (ref BoostMods m) => m.shotSize = 1.35f)),
                Pick(new BoostOption("LIGHT FEET", Boots, "Run 12% faster.", (ref BoostMods m) => m.speed = 1.12f),
                     new BoostOption("THICK SKIN", Shield, "10% more health.", (ref BoostMods m) => m.health = 1.1f)),
                Ulti("MEGA RANG", "throw a boomerang nobody gets around."),
                Pick(new BoostOption("SECOND RANG", Bag, "Carry two. A catch reloads a third of one.", (ref BoostMods m) => { m.ammo = 1; m.catchAmmo = 0.34f; }),
                     new BoostOption("RAZOR RETURN", Sword, "Hits 60% harder on the way back.", (ref BoostMods m) => m.returnDamage = 1.6f)),
            },
            new[] // Prism: the second tap
            {
                Pick(new BoostOption("SNAP SPLIT", Bolt, "Shards shoot off in half the time.", (ref BoostMods m) => m.shardDelay = 0.5f),
                     new BoostOption("BIG SHARDS", Shard, "Shards are 35% bigger.", (ref BoostMods m) => m.shardSize = 1.35f)),
                Pick(new BoostOption("SLIM LIGHT", Boots, "Run 5% faster and be 7% smaller.", (ref BoostMods m) => { m.speed = 1.05f; m.size = 0.93f; }),
                     new BoostOption("CRYSTAL SKIN", Shield, "6% more health.", (ref BoostMods m) => m.health = 1.06f)),
                Ulti("QUAD SPLIT", "split one bolt into four heavy shards."),
                Pick(new BoostOption("STARBURST", Shards, "Every bolt bursts into five shards.", (ref BoostMods m) => m.starburst = true),
                     new BoostOption("SHARP SHARDS", Sword, "Shards hit 25% harder.", (ref BoostMods m) => m.shardDamage = 1.25f)),
            },
            new[] // Bombo: slow, heavy, hard to knock over
            {
                Pick(new BoostOption("BOMB BAG", Watch, "Reload 12% faster.", (ref BoostMods m) => m.reload = 0.88f),
                     new BoostOption("SHORT FUSE", Bomb, "Bombs land 10% sooner.", (ref BoostMods m) => m.flight = 0.9f)),
                Pick(new BoostOption("TANK", Meat, "15% more health, but 10% bigger.", (ref BoostMods m) => { m.health = 1.15f; m.size = 1.1f; }),
                     new BoostOption("GOOD BOOTS", Boots, "Run 10% faster.", (ref BoostMods m) => m.speed = 1.1f)),
                Ulti("BIG BOOM", "drop the bomb of all bombs."),
                Pick(new BoostOption("BOUNCY", Booster, "One more hop, and none of them gets weaker.", (ref BoostMods m) => m.bouncy = true),
                     new BoostOption("MEGA BLAST", Dynamite, "Blasts are 12% wider.", (ref BoostMods m) => m.blast = 1.12f)),
            },
            new[] // Frost: many small hits, and nowhere to run
            {
                Pick(new BoostOption("FAST SNOW", Bolt, "Snowballs fly 10% faster.", (ref BoostMods m) => m.shotSpeed = 1.1f),
                     new BoostOption("COLD HANDS", Watch, "Reload 15% faster.", (ref BoostMods m) => m.reload = 0.85f)),
                Pick(new BoostOption("SKATER", Boots, "Run 12% faster.", (ref BoostMods m) => m.speed = 1.12f),
                     new BoostOption("WARM COAT", Shield, "6% more health.", (ref BoostMods m) => m.health = 1.06f)),
                Ulti("BLIZZARD", "freeze a wide path across the island."),
                Pick(new BoostOption("ICE AGE", Ice, "Every snowball leaves ice. It melts sooner.", (ref BoostMods m) => { m.alwaysIce = true; m.patchTime = 0.6f; }),
                     new BoostOption("DEEP FREEZE", Cold, "Ice slows more and stays 60% longer.", (ref BoostMods m) => { m.iceSpeed = 0.73f; m.patchTime = 1.6f; })),
            },
            new[] // Gulp: pull them in, eat, get bigger
            {
                Pick(new BoostOption("HUNGER", Watch, "Reload 25% faster.", (ref BoostMods m) => m.reload = 0.75f),
                     new BoostOption("STRONG PULL", Magnet, "Black holes pull 15% harder.", (ref BoostMods m) => m.holePull = 1.15f)),
                Pick(new BoostOption("BIG BELLY", Meat, "20% more health, but 10% bigger.", (ref BoostMods m) => { m.health = 1.2f; m.size = 1.1f; }),
                     new BoostOption("FLOAT", Boots, "Glide 15% faster.", (ref BoostMods m) => m.speed = 1.15f)),
                Ulti("FEAST", "open a hole that swallows shots and spits them back."),
                Pick(new BoostOption("WIDE HOLE", Hole, "Black holes are 25% wider.", (ref BoostMods m) => m.holeSize = 1.25f),
                     new BoostOption("LEFTOVERS", Heart, "Every hit heals 10 health.", (ref BoostMods m) => m.healOnHit = 10f)),
            },
        };

        /// <summary>The options of one step for a hero: two to pick from, or only the ulti.</summary>
        public static BoostOption[] Of(ChampionDef hero, int step)
        {
            int kind = hero != null ? (int)hero.kind : 0;
            return All[kind < All.Length ? kind : 0][step];
        }

        /// <summary>Everything this loadout changes on a hero.</summary>
        public static BoostMods Mods(ChampionDef hero, Loadout with)
        {
            var m = BoostMods.None;
            for (int step = 0; step < Steps; step++)
            {
                int option = with.Option(step);
                if (option == 0) continue;
                var options = Of(hero, step);
                options[UnityEngine.Mathf.Min(option, options.Length) - 1].tweak?.Invoke(ref m);
            }
            return m;
        }

        /// <summary>Picks for a bot, one of two on every step.</summary>
        public static int RandomPicks() => Loadout.Friendly(UnityEngine.Random.Range(0, 1 << Steps)).picks;
    }
}
