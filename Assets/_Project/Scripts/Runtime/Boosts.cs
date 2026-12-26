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
        /// <summary>Arena mode only (see Perks): how fast hits fill the ulti, the share of a hit that whoever landed it gets back, and the share of the own damage that heals.</summary>
        public float ultiCharge, thorns, lifeSteal;
        /// <summary>
        /// Arena mode only, all of them shares of the own damage: more below half health, more for every hit that landed in this fight
        /// (Fighter.MostHeat at most), and more the farther away the victim is.
        /// </summary>
        public float rage, heat, far;

        // ---- every shot
        public float damage, shotSize, shotSpeed;
        /// <summary>Every so many throws a second one follows for free (0 = never).</summary>
        public int freeThrowEvery;
        /// <summary>Arena mode only: always two at once, side by side. Every so many throws three at once (0 = never). And every throw comes a second time with this share of its damage (0 = no).</summary>
        public bool twin;
        public int threeEvery;
        public float again;
        /// <summary>Damage to bonus boxes and stones, and to heroes who are stunned.</summary>
        public float boxDamage, stunDamage;

        // ---- boxes
        /// <summary>Chance that one more box falls on this side whenever a box falls anywhere. Every second box is yours anyway, so 0.5 means twice as many.</summary>
        public float moreBoxes;
        /// <summary>How long the boosts from boxes last.</summary>
        public float boostTime;

        // ---- one kind of shot only
        /// <summary>Fire and ice: size and life of what is left on the ground, damage of the flames, running speed on the ice.</summary>
        public float patchSize, patchTime, burn, iceSpeed;
        /// <summary>Every snowball leaves ice, not only the one from a full hand.</summary>
        public bool alwaysIce;
        /// <summary>Snowballs (and, in the Arena mode, cleavers) fly on through heroes and boxes.</summary>
        public bool pierce;
        /// <summary>Arena mode only (see Perks): every fireball leaves fire, not only the first one of a full hand, and so many more fires burn at once.</summary>
        public bool alwaysFire;
        public int moreFires;
        /// <summary>Arena mode only: a bolt bursts into eight shards, all around.</summary>
        public bool ring;
        /// <summary>Boomerang: damage on the way back, and how much of a throw a catch gives back.</summary>
        public float returnDamage, catchAmmo;
        /// <summary>Seconds that a thrown trap holds longer.</summary>
        public float trapTime;
        /// <summary>Splitter: wait before the shards fly, their size and damage, and three more of them.</summary>
        public float shardDelay, shardSize, shardDamage;
        public bool starburst;
        /// <summary>Bomb: time in the air, size of the blast, and one more hop with all of them as strong as the first blast.</summary>
        public float flight, blast;
        public bool bouncy;
        /// <summary>Black hole.</summary>
        public float holePull, holeSize;
        /// <summary>Quills: more of them, and how far the fan opens. Bees: how sharply they turn. Ball: how soon it is at its full size, and seconds its hit slows.</summary>
        public int extraQuills;
        /// <summary>That many more quills in the first throw from a full hand.</summary>
        public int fullHand;
        public float spread, turn, grow;
        /// <summary>Seconds a hit slows whoever it lands on (0 = not at all).</summary>
        public float hitSlow;
        /// <summary>Beam: seconds to a full charge, walking speed while charging, and a second beam with this share of the damage (0 = none).</summary>
        public float charge, chargeWalk, echo;

        /// <summary>Puts another set of changes on top of this one: factors multiply, extras add up. (Arena mode, where one hero collects many.)</summary>
        public void Add(BoostMods o)
        {
            ammo += o.ammo;
            reload *= o.reload; health *= o.health; speed *= o.speed; size *= o.size;
            healOnHit += o.healOnHit; thorns += o.thorns; lifeSteal += o.lifeSteal; ultiCharge *= o.ultiCharge;
            damage *= o.damage; shotSize *= o.shotSize; shotSpeed *= o.shotSpeed; boxDamage *= o.boxDamage; stunDamage *= o.stunDamage;
            freeThrowEvery = Sooner(freeThrowEvery, o.freeThrowEvery);
            threeEvery = Sooner(threeEvery, o.threeEvery);
            rage += o.rage; heat += o.heat; far += o.far; twin |= o.twin;
            again = UnityEngine.Mathf.Max(again, o.again);
            moreBoxes += o.moreBoxes; boostTime *= o.boostTime;
            patchSize *= o.patchSize; patchTime *= o.patchTime; burn *= o.burn; iceSpeed *= o.iceSpeed;
            alwaysIce |= o.alwaysIce; pierce |= o.pierce; starburst |= o.starburst; bouncy |= o.bouncy;
            alwaysFire |= o.alwaysFire; moreFires += o.moreFires; ring |= o.ring;
            returnDamage *= o.returnDamage; catchAmmo *= o.catchAmmo; trapTime += o.trapTime;
            shardDelay *= o.shardDelay; shardSize *= o.shardSize; shardDamage *= o.shardDamage;
            flight *= o.flight; blast *= o.blast; holePull *= o.holePull; holeSize *= o.holeSize;
            extraQuills += o.extraQuills; fullHand += o.fullHand;
            spread *= o.spread; turn *= o.turn; grow *= o.grow; charge *= o.charge;
            hitSlow = UnityEngine.Mathf.Max(hitSlow, o.hitSlow);
            chargeWalk = UnityEngine.Mathf.Max(chargeWalk, o.chargeWalk);
            echo = UnityEngine.Mathf.Max(echo, o.echo);
        }

        /// <summary>Two cards that do something every so many throws: the one that does it more often counts.</summary>
        public static int Sooner(int a, int b) => a <= 0 ? b : b <= 0 ? a : UnityEngine.Mathf.Min(a, b);

        public static BoostMods None => new BoostMods
        {
            reload = 1f, health = 1f, speed = 1f, size = 1f, damage = 1f, shotSize = 1f, shotSpeed = 1f, boxDamage = 1f, stunDamage = 1f, boostTime = 1f,
            patchSize = 1f, patchTime = 1f, burn = 1f, iceSpeed = 1f, returnDamage = 1f, catchAmmo = 1f,
            shardDelay = 1f, shardSize = 1f, shardDamage = 1f, flight = 1f, blast = 1f, holePull = 1f, holeSize = 1f,
            spread = 1f, turn = 1f, grow = 1f, charge = 1f, chargeWalk = 0.62f, ultiCharge = 1f,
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
            int pick = picks >> (step * 2) & 3;
            return pick == 0 && everything ? 1 : pick;
        }

        /// <summary>The ulti is there with its level. (Heroes with two of them have the first one until the player picks.)</summary>
        public bool HasUlti => everything || level >= Boosts.Levels[Boosts.UltiStep];

        // Level and picks travel between phones in one number: 4 bits each for the level and the boosts, 8 for the boxes.
        public ushort Packed => Pack(level, Seconds, boxes);
        public static ushort Pack(int level, int seconds, int boxes) => (ushort)((level & 15) | (seconds & 15) << 4 | (boxes & 255) << 8);
        public static int LevelIn(ushort packed) => packed & 15;
        public static int SecondsIn(ushort packed) => packed >> 4 & 15;
        public static int BoxesIn(ushort packed) => packed >> 8 & 255;
    }

    /// <summary>
    /// The boosts on every hero's way up: four steps, each opened by a hero level. On most of them the player picks one of two,
    /// made for the way that hero plays (a step can also have only one); the third is always the ulti (Buzzy has two to pick from) and
    /// the last one is the strongest.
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
            Bomb, Dynamite, Magnet, Heart, Ice, Cold, Hole, Booster,
            "PU_Cleaver2", "PU_BoxBreaker", "PU_LuckyBox", "PU_Rang2", "PU_StunHunter", "PU_RangReturn", "PU_Bomb3", "PU_BombFast", "PU_Pierce",
            "PU_UltiCleaver", "PU_UltiFire", "PU_UltiTrap", "PU_UltiSplit", "PU_UltiBomb", "PU_UltiSnow", "PU_UltiHole", "PU_RangFast", "PU_SplitFast", "PU_SnowFast",
            "PU_Quills7", "PU_QuillFan", "PU_UltiQuill", "PU_BallGrow", "PU_BallSlow", "PU_UltiBall", "PU_BeeTurn", "PU_BeeThird", "PU_UltiBees",
            "PU_BeamCharge", "PU_BeamWide", "PU_BeamEcho", "PU_UltiBeam", "PU_UltiSister" };

        // drawn for the heroes' own weapons (Tools/draw_powerup_icons.py, in Art/Breakwater/PowerUps)
        const string Cleavers = "PU_Cleaver2", Breaker = "PU_BoxBreaker", Lucky = "PU_LuckyBox", Rangs = "PU_Rang2", Dizzy = "PU_StunHunter", RangBack = "PU_RangReturn",
            Bombs = "PU_Bomb3", FastBomb = "PU_BombFast", Pierce = "PU_Pierce", UltiCleaver = "PU_UltiCleaver", UltiFire = "PU_UltiFire", UltiTrap = "PU_UltiTrap",
            UltiSplit = "PU_UltiSplit", UltiBomb = "PU_UltiBomb", UltiSnow = "PU_UltiSnow", UltiHole = "PU_UltiHole";

        static BoostOption[] Pick(BoostOption a, BoostOption b) => new[] { a, b };
        /// <summary>A step without a choice.</summary>
        static BoostOption[] Only(BoostOption one) => new[] { one };
        static BoostOption[] Ulti(string name, string icon, string text) => new[] { Strong(name, icon, text) };
        static BoostOption Strong(string name, string icon, string text) => new BoostOption(name, icon, "Land hits to charge it, then " + text, null);

        // One list per kind of shot, in the order of ShotKind.
        static readonly BoostOption[][][] All =
        {
            new[] // Chopper: one good cleaver at a time, then more of them
            {
                Pick(new BoostOption("SECOND CLEAVER", Cleavers, "Carry two cleavers. Each one reloads slower.", (ref BoostMods m) => { m.ammo = 1; m.reload = 1.4f; }),
                     new BoostOption("QUICK HANDS", Watch, "Reload 30% faster.", (ref BoostMods m) => m.reload = 0.7f)),
                Pick(new BoostOption("BIG BOY", Meat, "15% more health, but 10% bigger.", (ref BoostMods m) => { m.health = 1.15f; m.size = 1.1f; }),
                     new BoostOption("LIGHT FEET", Boots, "Run 8% faster and be 5% smaller.", (ref BoostMods m) => { m.speed = 1.08f; m.size = 0.95f; })),
                Ulti("GIANT CLEAVER", UltiCleaver, "throw a cleaver as wide as a door."),
                Pick(new BoostOption("FREE THROW", Dice, "A free cleaver follows every 4th throw.", (ref BoostMods m) => m.freeThrowEvery = 4),
                     new BoostOption("HEAVY IRON", Hammer, "Cleavers are 35% bigger and hit 7% harder.", (ref BoostMods m) => { m.shotSize = 1.35f; m.damage = 1.07f; })),
            },
            new[] // Blaze: the ground does the work
            {
                Pick(new BoostOption("HOT HANDS", Watch, "Reload 30% faster.", (ref BoostMods m) => m.reload = 0.7f),
                     new BoostOption("BIG POOL", Oil, "Fire pools are 30% wider.", (ref BoostMods m) => m.patchSize = 1.3f)),
                Pick(new BoostOption("LIGHT FEET", Boots, "Run 12% faster.", (ref BoostMods m) => m.speed = 1.12f),
                     new BoostOption("THICK SKIN", Shield, "8% more health.", (ref BoostMods m) => m.health = 1.08f)),
                Ulti("INFERNO", UltiFire, "set half an island on fire."),
                Pick(new BoostOption("SLOW BURN", Glass, "Fire pools burn more than twice as long.", (ref BoostMods m) => m.patchTime = 2.25f),
                     new BoostOption("WILDFIRE", Energy, "Flames hurt 75% more.", (ref BoostMods m) => m.burn = 1.75f)),
            },
            new[] // Boomer: throw, hit twice, catch, throw again
            {
                Pick(new BoostOption("FAST RANG", "PU_RangFast", "The boomerang flies 12% faster.", (ref BoostMods m) => m.shotSpeed = 1.12f),
                     new BoostOption("BOX BREAKER", Breaker, "One hit breaks a boost box, yours or theirs.", (ref BoostMods m) => m.boxDamage = 2.7f)),
                Pick(new BoostOption("LUCKY BOXES", Lucky, "Twice as many boost boxes fall on your side, and their boosts last 50% longer.", (ref BoostMods m) => { m.moreBoxes = 0.5f; m.boostTime = 1.5f; }),
                     new BoostOption("SECOND RANG", Rangs, "Carry two boomerangs. A catch reloads less.", (ref BoostMods m) => { m.ammo = 1; m.catchAmmo = 0.13f; })),
                Ulti("BEAR TRAP", UltiTrap, "throw a trap on their side. Whoever steps in is stunned."),
                Pick(new BoostOption("STUN HUNTER", Dizzy, "Hits on stunned heroes do triple damage. Your trap holds 1 s longer.", (ref BoostMods m) => { m.stunDamage = 3f; m.trapTime = 1f; }),
                     new BoostOption("RAZOR RETURN", RangBack, "Hits 60% harder on the way back.", (ref BoostMods m) => m.returnDamage = 1.6f)),
            },
            new[] // Prism: the second tap
            {
                Pick(new BoostOption("SNAP SPLIT", "PU_SplitFast", "Shards shoot off in half the time.", (ref BoostMods m) => m.shardDelay = 0.5f),
                     new BoostOption("BIG SHARDS", Shard, "Shards are 35% bigger.", (ref BoostMods m) => m.shardSize = 1.35f)),
                Pick(new BoostOption("SLIM LIGHT", Boots, "Run 5% faster and be 7% smaller.", (ref BoostMods m) => { m.speed = 1.05f; m.size = 0.93f; }),
                     new BoostOption("CRYSTAL SKIN", Shield, "6% more health.", (ref BoostMods m) => m.health = 1.06f)),
                Ulti("QUAD SPLIT", UltiSplit, "split one bolt into four heavy shards."),
                Pick(new BoostOption("STARBURST", Shards, "Every bolt bursts into five shards.", (ref BoostMods m) => m.starburst = true),
                     new BoostOption("SHARP SHARDS", Sword, "Shards hit 25% harder.", (ref BoostMods m) => m.shardDamage = 1.25f)),
            },
            new[] // Bombo: slow, heavy, hard to knock over
            {
                Pick(new BoostOption("BOMB BAG", Watch, "Reload 12% faster.", (ref BoostMods m) => m.reload = 0.88f),
                     new BoostOption("SHORT FUSE", Bomb, "Bombs land 10% sooner.", (ref BoostMods m) => m.flight *= 0.9f)),
                Pick(new BoostOption("THIRD BOMB", Bombs, "Carry one more bomb.", (ref BoostMods m) => m.ammo = 1),
                     new BoostOption("QUICK DROP", FastBomb, "Bombs land another 10% sooner.", (ref BoostMods m) => m.flight *= 0.9f)),
                Ulti("MEGA BOMB", UltiBomb, "call down a huge bomb. It falls slowly, but nothing near it is safe."),
                Pick(new BoostOption("BOUNCY", Booster, "One more hop, and none of them gets weaker.", (ref BoostMods m) => m.bouncy = true),
                     new BoostOption("MEGA BLAST", Dynamite, "Blasts are 12% wider.", (ref BoostMods m) => m.blast = 1.12f)),
            },
            new[] // Frost: many small hits, and nowhere to run
            {
                Pick(new BoostOption("FAST SNOW", "PU_SnowFast", "Snowballs fly 10% faster.", (ref BoostMods m) => m.shotSpeed = 1.1f),
                     new BoostOption("COLD HANDS", Watch, "Reload 15% faster.", (ref BoostMods m) => m.reload = 0.85f)),
                Only(new BoostOption("PIERCE", Pierce, "Snowballs fly right through heroes and boxes.", (ref BoostMods m) => m.pierce = true)),
                Ulti("BLIZZARD", UltiSnow, "freeze a hero in a block of ice for 2 seconds. The next hit breaks it."),
                Pick(new BoostOption("ICE AGE", Ice, "Every snowball leaves ice. It melts sooner.", (ref BoostMods m) => { m.alwaysIce = true; m.patchTime = 0.6f; }),
                     new BoostOption("DEEP FREEZE", Cold, "Ice slows more and stays 60% longer.", (ref BoostMods m) => { m.iceSpeed = 0.73f; m.patchTime = 1.6f; })),
            },
            new[] // Gulp: pull them in, eat, get bigger
            {
                Pick(new BoostOption("HUNGER", Watch, "Reload 25% faster.", (ref BoostMods m) => m.reload = 0.75f),
                     new BoostOption("STRONG PULL", Magnet, "Black holes pull 15% harder.", (ref BoostMods m) => m.holePull = 1.15f)),
                Pick(new BoostOption("BIG BELLY", Meat, "20% more health, but 10% bigger.", (ref BoostMods m) => { m.health = 1.2f; m.size = 1.1f; }),
                     new BoostOption("FLOAT", Boots, "Glide 15% faster.", (ref BoostMods m) => m.speed = 1.15f)),
                Ulti("FEAST", UltiHole, "open a hole that swallows shots and spits them back."),
                Pick(new BoostOption("WIDE HOLE", Hole, "Black holes are 25% wider.", (ref BoostMods m) => m.holeSize = 1.25f),
                     new BoostOption("LEFTOVERS", Heart, "Every hit heals 10 health.", (ref BoostMods m) => m.healOnHit = 10f)),
            },
            new[] // Quill: two quills at a time, and a handful for whoever waits
            {
                Pick(new BoostOption("QUICK QUILLS", Watch, "Reload 5% faster.", (ref BoostMods m) => m.reload = 0.95f),
                     new BoostOption("THICK QUILLS", "PU_QuillFan", "Quills are 35% thicker.", (ref BoostMods m) => m.shotSize = 1.35f)),
                Pick(new BoostOption("FAT HEDGE", Meat, "15% more health, but 10% bigger.", (ref BoostMods m) => { m.health = 1.15f; m.size = 1.1f; }),
                     new BoostOption("SNEAKERS", Boots, "Run 8% faster.", (ref BoostMods m) => m.speed = 1.08f)),
                Only(new BoostOption("HANDFUL", "PU_UltiQuill", "The first throw from a full hand has five quills instead of two.", (ref BoostMods m) => m.fullHand = 3)),
                Pick(new BoostOption("THIRD QUILL", "PU_Quills7", "One more quill in every throw. Each one hits 35% weaker.", (ref BoostMods m) => { m.extraQuills = 1; m.damage = 0.65f; }),
                     new BoostOption("SHARPENED", Sword, "Quills hit 15% harder.", (ref BoostMods m) => m.damage = 1.15f)),
            },
            new[] // Rollo: the longer it rolls, the worse it gets
            {
                Pick(new BoostOption("DOWNHILL", Booster, "Balls roll 15% faster and hit 6% harder.", (ref BoostMods m) => { m.shotSpeed = 1.15f; m.damage = 1.06f; }),
                     new BoostOption("BUSY LEGS", Watch, "Reload 20% faster.", (ref BoostMods m) => m.reload = 0.8f)),
                Pick(new BoostOption("DOUBLE LUNCH", Meat, "10% more health.", (ref BoostMods m) => m.health = 1.1f),
                     new BoostOption("BIG STEPS", Boots, "Run 10% faster.", (ref BoostMods m) => m.speed = 1.1f)),
                Only(new BoostOption("MUD BOMB", "PU_UltiBall", "Throw some mud right where you want it. Ready again every 5 seconds.", null)),
                Pick(new BoostOption("STICKY MUD", "PU_BallGrow", "Balls grow twice as fast and are 15% bigger.", (ref BoostMods m) => { m.grow = 0.5f; m.shotSize = 1.15f; }),
                     new BoostOption("STUCK IN MUD", "PU_BallSlow", "Whoever is hit is slowed for 1.5 s.", (ref BoostMods m) => m.hitSlow = 1.5f)),
            },
            new[] // Buzzy: the bees do the aiming
            {
                Pick(new BoostOption("BUSY BEES", Watch, "Reload 10% faster.", (ref BoostMods m) => m.reload = 0.9f),
                     new BoostOption("SHARP TURNS", "PU_BeeTurn", "Bees turn 8% sharper.", (ref BoostMods m) => m.turn = 1.08f)),
                Pick(new BoostOption("HONEY", Heart, "Every hit heals 2 health.", (ref BoostMods m) => m.healOnHit = 2f),
                     new BoostOption("FAST WINGS", Boots, "Fly 10% faster.", (ref BoostMods m) => m.speed = 1.1f)),
                Pick(Strong("SWARM", "PU_UltiBees", "send five bees, one after the other, from left to right."),
                     Strong("BIG SISTER", "PU_UltiSister", "call her big sister. She hunts the enemy until she is beaten.")),
                Pick(new BoostOption("LITTLE SISTER", "PU_BeeThird", "A free bee follows every 6th throw.", (ref BoostMods m) => m.freeThrowEvery = 6),
                     new BoostOption("BIG STING", Sword, "Bees sting 12% harder.", (ref BoostMods m) => m.damage = 1.12f)),
            },
            new[] // Volt: one shot, so it has to count
            {
                Pick(new BoostOption("FAST CHARGE", "PU_BeamCharge", "Charge 25% faster.", (ref BoostMods m) => m.charge = 0.75f),
                     new BoostOption("BIG BATTERY", Watch, "Reload 30% faster.", (ref BoostMods m) => m.reload = 0.7f)),
                Pick(new BoostOption("THICK COAT", Shield, "7% more health.", (ref BoostMods m) => m.health = 1.07f),
                     new BoostOption("LIGHT STEPS", Boots, "Run 5% faster, also while you charge.", (ref BoostMods m) => { m.chargeWalk = 1f; m.speed = 1.05f; })),
                Ulti("THUNDERSTORM", "PU_UltiBeam", "three bolts strike where they stand. Every hit makes the next one stronger."),
                Pick(new BoostOption("WIDE BEAM", "PU_BeamWide", "The beam is 45% wider.", (ref BoostMods m) => m.shotSize = 1.45f),
                     new BoostOption("AFTERSHOCK", "PU_BeamEcho", "A second beam follows in the same place, with 18% of the damage.", (ref BoostMods m) => m.echo = 0.18f)),
            },
        };

        /// <summary>The options of one step for a hero: two to pick from, or only the ulti.</summary>
        public static BoostOption[] Of(ChampionDef hero, int step)
        {
            int kind = hero != null ? (int)hero.kind : 0;
            return All[kind < All.Length ? kind : 0][step];
        }

        /// <summary>There is nothing to choose on this step: the ulti, or a power-up without an alternative.</summary>
        public static bool Single(ChampionDef hero, int step) => Of(hero, step).Length == 1;

        /// <summary>The option a hero has on a step: 0 = none (not open, or nothing picked yet), 1 = the first or only one, 2 = the second.</summary>
        public static int Chosen(ChampionDef hero, Loadout with, int step) =>
            Single(hero, step) ? (with.everything || with.level >= Levels[step] ? 1 : 0) : with.Option(step);

        /// <summary>Everything this loadout changes on a hero.</summary>
        public static BoostMods Mods(ChampionDef hero, Loadout with)
        {
            var m = BoostMods.None;
            for (int step = 0; step < Steps; step++)
            {
                int option = Chosen(hero, with, step);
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
