using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>The same thing in three strengths: the better one costs more.</summary>
    public enum PerkTier { Common, Rare, Prism }

    /// <summary>What the cards of a round are about.</summary>
    public enum PerkKind { Body, Stats, Boxes, Hero, Prism }

    /// <summary>One thing a hero can pick or buy in the Arena mode. What it does is either a change of the hero's numbers (act) or something
    /// that BrawlFight looks up by its id (boxes, traps, the chained beast...).</summary>
    public class Perk
    {
        public delegate void Act(ref BoostMods m, float v);

        public string id, name, icon, text;
        public PerkKind kind;
        /// <summary>Its number at each strength. 0 = it doesn't exist there.</summary>
        public float[] v;
        /// <summary>Its own way to say it, instead of 'text'.</summary>
        public Func<float, string> say;
        /// <summary>The second number of the text, made from the first.</summary>
        public Func<float, float> also;
        public Act act;
        /// <summary>How often one hero can have it.</summary>
        public int most = 3;
        /// <summary>Of use for this hero, and for what he has so far.</summary>
        public Func<ChampionDef, bool> fits;
        public Func<BrawlHero, bool> when;
        /// <summary>Only this hero can have it: his picture is on the card.</summary>
        public ChampionDef hero;
        public bool ulti;
        public int price;

        public bool In(PerkTier tier) => v[(int)tier] != 0f;
        public string Text(PerkTier tier)
        {
            float a = v[(int)tier];
            if (say != null) return say(a);
            return string.Format(text, Number(a), also != null ? Number(also(a)) : "");
        }
        static string Number(float x) => Mathf.Abs(x - Mathf.Round(x)) < 0.05f ? Mathf.RoundToInt(x).ToString() : x.ToString("0.#");
        public int Price(PerkTier tier) => price > 0 ? price : Perks.Prices[(int)tier];
    }

    /// <summary>One card on the table: free in the first round, for its price later.</summary>
    public class PerkOffer
    {
        public Perk perk;
        public PerkTier tier;
        /// <summary>Its place was rerolled in this round already.</summary>
        public bool swapped;
        public int Price => perk.Price(tier);
    }

    /// <summary>
    /// Everything there is to pick and to buy in the Arena mode, and who gets offered what. All numbers are playtest values.
    /// A new one: one more line in All. Its picture is a name from BrawlKit.icons.
    /// </summary>
    public static class Perks
    {
        public static readonly int[] Prices = { 100, 175, 300 };
        const int UltiPrice = 225;
        /// <summary>The chained beast is something rare: so often it lies among the cards of a prism round, only there, and only while nobody in the match has it.</summary>
        const float BeastChance = 0.06f;
        /// <summary>So often a prism round has another card that exists only there (triple shot, ready to blow).</summary>
        const float SpecialChance = 0.55f;

        /// <summary>What the three cards at the start of each round are about, over and over. (The bar on top shows it.)</summary>
        static readonly PerkKind[] Rounds = { PerkKind.Body, PerkKind.Stats, PerkKind.Boxes, PerkKind.Hero, PerkKind.Prism, PerkKind.Stats, PerkKind.Hero, PerkKind.Prism, PerkKind.Body };
        public static PerkKind RoundOf(int round) => Rounds[Mathf.Max(0, round) % Rounds.Length];
        public static string Title(PerkKind kind) => kind == PerkKind.Body ? "HERO BOOST" : kind == PerkKind.Stats ? "STATS" : kind == PerkKind.Boxes ? "BOXES AND TRAPS" : kind == PerkKind.Hero ? "HERO POWER" : "PRISM ROUND";
        public static string TierName(PerkTier tier) => tier == PerkTier.Common ? "COMMON" : tier == PerkTier.Rare ? "RARE" : "PRISM";

        static Perk P(PerkKind kind, string id, string name, string icon, float c, float r, float p, string text, Perk.Act act = null) =>
            new Perk { kind = kind, id = id, name = name, icon = icon, v = new[] { c, r, p }, text = text, act = act };

        static bool Shoots(ChampionDef d) => d.kind != ShotKind.Beam;

        public static readonly Perk[] All = Make();

        static Perk[] Make()
        {
            var list = new List<Perk>();
            // ---- plain numbers, like items
            list.Add(P(PerkKind.Stats, "power", "POWER", "Icon_Sword", 10, 17, 29, "{0}% more damage.", (ref BoostMods m, float v) => { m.damage *= 1 + v * .01f; m.shardDamage *= 1 + v * .01f; m.burn *= 1 + v * .01f; }));
            list.Add(P(PerkKind.Stats, "tough", "TOUGH", "Icon_Shield", 16, 27, 45, "{0}% more health.", (ref BoostMods m, float v) => m.health *= 1 + v * .01f));
            list.Add(P(PerkKind.Stats, "reload", "QUICK HANDS", "Icon_Stopwatch", 12, 19, 31, "Reload {0}% faster.", (ref BoostMods m, float v) => m.reload *= 1 - v * .01f));
            list.Add(P(PerkKind.Stats, "run", "FAST FEET", "Icon_Boots", 7, 11, 18, "Run {0}% faster.", (ref BoostMods m, float v) => m.speed *= 1 + v * .01f));
            var fast = P(PerkKind.Stats, "fly", "FAST SHOTS", "Icon_Booster", 11, 18, 31, "Your shots fly {0}% faster.", (ref BoostMods m, float v) => { m.shotSpeed *= 1 + v * .01f; m.flight /= 1 + v * .01f; });
            fast.fits = Shoots;
            list.Add(fast);
            list.Add(P(PerkKind.Stats, "big", "BIG SHOTS", "Icon_Bomb_Bomb", 15, 25, 42, "Your shots are {0}% bigger.", (ref BoostMods m, float v) => { m.shotSize *= 1 + v * .01f; m.shardSize *= 1 + v * .01f; m.blast *= 1 + v * .005f; m.patchSize *= 1 + v * .005f; m.holeSize *= 1 + v * .006f; }));
            list.Add(P(PerkKind.Stats, "vampire", "VAMPIRE", "Icon_Tooth", 15, 25, 42, "{0}% of your damage heals you.", (ref BoostMods m, float v) => m.lifeSteal += v * .01f));
            var far = P(PerkKind.Stats, "far", "LONG SHOT", "PU_LongShot", 18, 30, 50, "The farther away they stand, the harder you hit: up to {0}% more.", (ref BoostMods m, float v) => m.far += v * .01f);
            far.most = 2;
            list.Add(far);
            var hot = P(PerkKind.Stats, "hot", "HOT BLOOD", "Icon_Energy_Yellow", 25, 45, 80, "Your ulti charges {0}% faster.", (ref BoostMods m, float v) => m.ultiCharge *= 1 + v * .01f);
            hot.when = h => h.ulti;
            list.Add(hot);

            // ---- another body, another way to play
            var giant = P(PerkKind.Body, "giant", "BIG BOY", "Icon_Food_Meat", 24, 40, 66, "{0}% more health, but you are {1}% bigger.", (ref BoostMods m, float v) => { m.health *= 1 + v * .01f; m.size *= 1 + v * .0036f; });
            giant.also = v => Mathf.Round(v * .36f);
            list.Add(giant);
            var tiny = P(PerkKind.Body, "tiny", "SMALL FRY", "Icon_Egg", 11, 17, 26, "{0}% smaller and {1}% faster.", (ref BoostMods m, float v) => { m.size *= 1 - v * .01f; m.speed *= 1 + v * .006f; });
            tiny.also = v => Mathf.Round(v * .6f);
            list.Add(tiny);
            var glass = P(PerkKind.Body, "glass", "GLASS CANNON", "Icon_Bomb_Dynamite", 23, 38, 64, "{0}% more damage, but {1}% less health.", (ref BoostMods m, float v) => { m.damage *= 1 + v * .01f; m.shardDamage *= 1 + v * .01f; m.health *= 1 - v * .0035f; });
            glass.also = v => Mathf.Round(v * .35f);
            list.Add(glass);
            var thorns = P(PerkKind.Body, "thorns", "THORNS", "Icon_GearWheels", 24, 40, 66, "Whoever hits you takes {0}% of it too.", (ref BoostMods m, float v) => m.thorns += v * .01f);
            thorns.most = 2;
            list.Add(thorns);
            var rage = P(PerkKind.Body, "rage", "RAGE", "PU_Rage", 30, 50, 80, "Below half your health you hit {0}% harder.", (ref BoostMods m, float v) => m.rage += v * .01f);
            rage.most = 2;
            list.Add(rage);
            var heat = P(PerkKind.Body, "heat", "HOT HAND", "PU_HotHand", 9, 15, 25, "Every hit makes you {0}% stronger until the fight is over, five times at most.", (ref BoostMods m, float v) => m.heat += v * .01f);
            heat.most = 2;
            list.Add(heat);
            var twin = P(PerkKind.Body, "twin", "DOUBLE SHOT", "PU_TwoShots", 0, 40, 0, "You always throw two at once. Each one is {0}% weaker.", (ref BoostMods m, float v) => { m.twin = true; m.damage *= 1 - v * .01f; m.shardDamage *= 1 - v * .01f; });
            twin.most = 1;
            twin.fits = Shoots;
            twin.when = h => h.Sum("triple") <= 0f;         // one of the two is enough
            list.Add(twin);
            var treat = P(PerkKind.Body, "treat", "TRIPLE TREAT", "PU_ThreeShots", 6, 4, 0, "", (ref BoostMods m, float v) => m.threeEvery = BoostMods.Sooner(m.threeEvery, Mathf.RoundToInt(v)));
            treat.most = 1;
            treat.fits = Shoots;
            treat.say = v => "Every " + (v > 5 ? "6th" : "4th") + " throw is three at once.";
            treat.when = h => h.Sum("triple") <= 0f;        // (then they are all three at once)
            list.Add(treat);
            var doctor = P(PerkKind.Body, "doctor", "TEAM DOCTOR", "Icon_Emergency_Bag", 25, 40, 65, "{0}% of your damage heals your partner.");
            doctor.most = 2;
            list.Add(doctor);
            var last = P(PerkKind.Body, "last", "LAST ONE STANDING", "Icon_Crown", 32, 52, 90, "Your partner is down? {0}% more damage and speed, and health back.");
            last.most = 1;
            list.Add(last);
            var pockets = P(PerkKind.Body, "ammo", "FULL POCKETS", "Icon_Bag", 0, 1, 2, "Carry {0} more in your hand.", (ref BoostMods m, float v) => m.ammo += Mathf.RoundToInt(v));
            pockets.most = 2;
            pockets.say = v => v < 2 ? "Carry one more throw in your hand." : "Carry two more throws in your hand.";
            list.Add(pockets);
            var lucky = P(PerkKind.Body, "free", "LUCKY THROW", "Icon_Dice", 6, 4, 3, "A free throw follows every {0}. one.", (ref BoostMods m, float v) => m.freeThrowEvery = m.freeThrowEvery > 0 ? Mathf.Min(m.freeThrowEvery, Mathf.RoundToInt(v)) : Mathf.RoundToInt(v));
            lucky.most = 1;
            lucky.say = v => "A free throw follows every " + (v > 5 ? "6th" : v > 3 ? "4th" : "3rd") + " one.";
            lucky.when = h => h.Sum(FreeThrow) <= 0f;       // (their own card does it more often)
            list.Add(lucky);
            var second = P(PerkKind.Body, "phoenix", "REVIVE", "Icon_Potion01_Red", 0, 40, 100, "");
            second.say = v => "Once a fight you come back to life with " + (v < 100 ? Mathf.RoundToInt(v) + "% health." : "all your health.");
            second.most = 1;
            list.Add(second);

            var bubble = P(PerkKind.Body, "bubble", "BUBBLE", "Icon_Gem_Pearl", 0, 1, 2, "");
            bubble.most = 2;
            bubble.say = v => v < 2 ? "The first hit of every fight does nothing to you." : "The first two hits of every fight do nothing to you.";
            list.Add(bubble);
            var hunter = P(PerkKind.Body, "hunter", "TROPHY HUNTER", "Icon_Trophy", 4, 7, 12, "Every K.O. makes you {0}% stronger until the match is over.");
            hunter.most = 1;
            list.Add(hunter);

            // ---- what falls from the sky. Nothing does until somebody picks it.
            // (Each of these three only once, or the same card came back in another colour again and again: the user, 26 Dec 2026.)
            var boxes = P(PerkKind.Boxes, "boxes", "BOX DROP", "PU_LuckyBox", 11, 8, 5, "A boost box falls on your side every {0} s.");
            boxes.most = 1;
            list.Add(boxes);
            var traps = P(PerkKind.Boxes, "traps", "TRAPPER", "Icon_Bomb_LandMine", 11, 8, 5, "A trap opens on their side every {0} s.");
            traps.most = 1;
            list.Add(traps);
            var snacks = P(PerkKind.Boxes, "snacks", "SNACK DROP", "PU_HealBox", 12, 9, 6, "A box that heals you falls on your side every {0} s.");
            snacks.most = 1;
            snacks.fits = d => d.Allows(BonusType.Heal);
            list.Add(snacks);
            var longer = P(PerkKind.Boxes, "long", "LONG BOOSTS", "Icon_Hourglass", 45, 80, 140, "Boosts from boxes last {0}% longer.", (ref BoostMods m, float v) => m.boostTime *= 1 + v * .01f);
            longer.when = h => h.team.Has("boxes") || h.team.Has("head");      // no use without boosts
            list.Add(longer);
            var head = P(PerkKind.Boxes, "head", "HEAD START", "Icon_Gift", 1, 2, 3, "Begin every fight with {0} random boost(s).");
            head.most = 1;
            head.say = v => v < 2 ? "Begin every fight with a random boost." : "Begin every fight with " + v + " random boosts.";
            list.Add(head);
            var money = P(PerkKind.Boxes, "money", "MONEY TALKS", "PU_Money", 4, 7, 12, "You hit {0}% harder for every 100 tokens in your pocket (" + BrawlHero.MostHundreds + "00 at most).");
            money.most = 1;
            list.Add(money);
            list.Add(P(PerkKind.Boxes, Mystery, "MYSTERY CARD", "PU_Mystery", 0, 1, 0, "Nobody knows what is in it. A rare card, or with luck a prism!"));
            var bank = P(PerkKind.Boxes, "bank", "PIGGY BANK", "Icon_Golds", 35, 60, 100, "{0} more tokens after every round.");
            bank.most = 2;
            list.Add(bank);

            // ---- only as a prism
            var beast = P(PerkKind.Prism, "beast", "CHAINED BEAST", "PU_UltiTrap", 0, 0, 1, "You start every fight in chains and grow. Hold out and you break free as a giant.");
            beast.most = 1;
            beast.when = h => BrawlMatch.Now == null || !BrawlMatch.Now.Somebody("beast");
            list.Add(beast);
            var triple = P(PerkKind.Prism, "triple", "TRIPLE SHOT", "Icon_Star_Red", 0, 0, 40, "You always throw three at once. Each one is {0}% weaker.", (ref BoostMods m, float v) => { m.damage *= 1 - v * .01f; m.shardDamage *= 1 - v * .01f; });
            triple.most = 1;
            triple.fits = Shoots;
            triple.when = h => h.Sum("twin") <= 0f;
            list.Add(triple);
            var echo = P(PerkKind.Prism, "echo", "ECHO", "PU_Echo", 0, 0, 40, "Every throw comes a second time right after it, with {0}% of the damage.", (ref BoostMods m, float v) => { m.again = Mathf.Max(m.again, v * .01f); m.echo = Mathf.Max(m.echo, v * .01f); });
            echo.most = 1;
            list.Add(echo);
            var full = P(PerkKind.Prism, "full", "READY TO BLOW", "Icon_Energy_Green", 0, 0, 1, "Your ulti is full at the start of every fight.");
            full.most = 1;
            full.when = h => h.ulti;
            list.Add(full);
            return list.ToArray();
        }

        // ---- what only one hero can have: his own boosts from the way up, and his ulti

        static readonly string[] Everybodys = { "Icon_Stopwatch", "Icon_Food_Meat", "Icon_Boots", "Icon_Shield" };
        static readonly Dictionary<ChampionDef, Perk[]> _own = new Dictionary<ChampionDef, Perk[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => _own.Clear();

        /// <summary>A hero's own boosts set their numbers, because he normally has one per step. Here they come on top of everything else.</summary>
        static Perk.Act OnTop(BoostOption o) => (ref BoostMods m, float v) =>
        {
            var own = BoostMods.None;
            o.tweak(ref own);
            m.Add(own);
        };

        const string FreeThrow = "own free";
        /// <summary>Whoever takes this one gets another card instead (Surprise).</summary>
        public const string Mystery = "mystery";
        const float SurprisePrism = 0.4f;

        struct Better { public string text; public Perk.Act act; }

        /// <summary>
        /// The heroes' own boosts come with the small numbers of the other matches. Here such a card costs as much as every other one of its
        /// strength, and these did less than the card that everybody can get for that price, or even for half of it: FREE THROW, a prism, was
        /// the rare LUCKY THROW (the user saw it, 26 Dec 2026). What only one hero can have has to be better than what everybody can have.
        /// Next to each: what everybody gets for the same tokens.
        /// </summary>
        static readonly Dictionary<string, Better> WorthMore = new Dictionary<string, Better>
        {
            { "FREE THROW", new Better { text = "A free cleaver follows every 2nd throw.", act = (ref BoostMods m, float v) => m.freeThrowEvery = 2 } },            // LUCKY THROW: every 3rd
            { "LITTLE SISTER", new Better { text = "A free bee follows every 2nd throw.", act = (ref BoostMods m, float v) => m.freeThrowEvery = 2 } },
            { "SHARPENED", new Better { text = "Quills hit 35% harder.", act = (ref BoostMods m, float v) => m.damage *= 1.35f } },                                 // POWER: 29%
            { "BIG STING", new Better { text = "Bees sting 35% harder.", act = (ref BoostMods m, float v) => m.damage *= 1.35f } },
            { "SHARP SHARDS", new Better { text = "Shards hit 45% harder.", act = (ref BoostMods m, float v) => m.shardDamage *= 1.45f } },
            { "AFTERSHOCK", new Better { text = "A second beam follows in the same place, with 40% of the damage.", act = (ref BoostMods m, float v) => m.echo = Mathf.Max(m.echo, 0.4f) } },
            { "MEGA BLAST", new Better { text = "Blasts are 25% wider.", act = (ref BoostMods m, float v) => m.blast *= 1.25f } },                                  // BIG SHOTS: 21%
            { "WIDE HOLE", new Better { text = "Black holes are 35% wider.", act = (ref BoostMods m, float v) => m.holeSize *= 1.35f } },                           // BIG SHOTS: 25%
            { "FAST RANG", new Better { text = "The boomerang flies 25% faster.", act = (ref BoostMods m, float v) => m.shotSpeed *= 1.25f } },                     // FAST SHOTS: 18%
            { "FAST SNOW", new Better { text = "Snowballs fly 25% faster.", act = (ref BoostMods m, float v) => m.shotSpeed *= 1.25f } },
            { "SHORT FUSE", new Better { text = "Bombs land 18% sooner.", act = (ref BoostMods m, float v) => m.flight *= 0.82f } },                                // FAST SHOTS: 15%
            { "QUICK DROP", new Better { text = "Bombs land another 18% sooner.", act = (ref BoostMods m, float v) => m.flight *= 0.82f } },
        };

        public static Perk[] Own(int hero)
        {
            var def = Champions.Get(hero);
            if (def == null) return new Perk[0];
            if (_own.TryGetValue(def, out var made)) return made;
            var list = new List<Perk>();
            for (int step = 0; step < Boosts.Steps; step++)
            {
                var options = Boosts.Of(def, step);
                for (int i = 0; i < options.Length; i++)
                {
                    var o = options[i];
                    if (step == Boosts.UltiStep)
                    {
                        // the first one is there with the ulti; Quill has none, his is a boost like the others
                        if (i > 0) continue;
                        list.Add(new Perk { kind = PerkKind.Hero, id = "ulti", name = o.name, icon = o.icon, text = def.noUlti ? o.text : "ULTI! " + o.text, v = new float[] { 0, 1, 0 }, most = 1, hero = def,
                            ulti = !def.noUlti, price = UltiPrice, act = o.tweak == null ? null : OnTop(o) });
                        continue;
                    }
                    if (o.tweak == null || Array.IndexOf(Everybodys, o.icon) >= 0) continue;
                    bool best = step == Boosts.Steps - 1;
                    var own = new Perk { kind = PerkKind.Hero, id = "own" + step + i, name = o.name, icon = o.icon, text = o.text, v = best ? new float[] { 0, 0, 1 } : new float[] { 0, 1, 0 }, most = 1, hero = def,
                        act = OnTop(o) };
                    if (WorthMore.TryGetValue(o.name, out var better)) { own.text = better.text; own.act = better.act; }
                    if (o.name == "FREE THROW" || o.name == "LITTLE SISTER") own.id = FreeThrow;
                    // what is about boxes is of no use where none fall
                    if (Array.IndexOf(BoxIcons, o.icon) >= 0) own.when = h => h.team.Has("boxes") || h.team.Has("head");
                    list.Add(own);
                }
            }
            // (at the end: phones tell each other a card by its place in this list)
            list.AddRange(OnlyHere(def));
            return _own[def] = list.ToArray();
        }

        static readonly string[] BoxIcons = { "PU_BoxBreaker", "PU_LuckyBox" };

        // ---- what a hero can only get here: one or two cards each that change the way he plays

        /// <summary>
        /// The user's idea (25 Dec 2026), after a match as Bombo with bigger blasts, three bombs at once and a quick ulti: every hero should
        /// have picks that can turn a match into something like that. A rare one costs like every rare card, a prism like every prism.
        /// They only change numbers that the heroes' own boosts change, too, so every phone works them out the same way.
        /// </summary>
        static Perk Rare(ChampionDef def, string id, string name, string icon, string text, Perk.Act act) =>
            new Perk { kind = PerkKind.Hero, id = id, name = name, icon = icon, text = text, v = new float[] { 0, 1, 0 }, most = 1, hero = def, act = act };

        static Perk Top(ChampionDef def, string id, string name, string icon, string text, Perk.Act act) =>
            new Perk { kind = PerkKind.Hero, id = id, name = name, icon = icon, text = text, v = new float[] { 0, 0, 1 }, most = 1, hero = def, act = act };

        /// <summary>Their pictures (HitMaster > Art > Refresh the pictures of the Arena mode collects them).</summary>
        public static readonly string[] HeroIcons =
        {
            "Icon_Battle", "Icon_Food_Can", "Icon_Pumkin", "Icon_Potion02_Red", "Icon_Horsesheos", "Icon_Flippers", "Icon_Gem04_Octagon_Purple", "Icon_Gem01_Pruple",
            "Icon_Missile", "Icon_Gem03_Diamond_Blue", "Icon_Gem02_Hexagon_Blue", "Icon_Timer", "Icon_Potion02_Purple", "Icon_Food_Pizza", "Icon_Laurel", "Icon_Nut",
            "Icon_Shovel", "Icon_Friends", "Icon_Target", "Icon_Bolt",
        };

        static Perk[] OnlyHere(ChampionDef d)
        {
            switch (d.kind)
            {
                case ShotKind.Straight:     // Chopper: a hail of cleavers, or one that nothing stops
                    return new[]
                    {
                        Rare(d, "grinder", "MEAT GRINDER", "Icon_Food_Can", "Carry two more cleavers and reload 25% faster. Each one hits 20% weaker.", (ref BoostMods m, float v) => { m.ammo += 2; m.reload *= .75f; m.damage *= .8f; }),
                        Top(d, "cut", "CUT THROUGH", "Icon_Battle", "Cleavers cut right through heroes and boxes.", (ref BoostMods m, float v) => m.pierce = true),
                    };
                case ShotKind.Fire:         // Blaze: the whole island burns
                    return new[]
                    {
                        Rare(d, "thrower", "FLAMETHROWER", "Icon_Potion02_Red", "Carry two more fireballs. Each one hits 15% weaker.", (ref BoostMods m, float v) => { m.ammo += 2; m.damage *= .85f; }),
                        Top(d, "starter", "FIRESTARTER", "Icon_Pumkin", "Every fireball sets the ground on fire, and four fires burn at once.", (ref BoostMods m, float v) => { m.alwaysFire = true; m.moreFires += 2; }),
                    };
                case ShotKind.Boomerang:    // Boomer: always one in the air
                    return new[]
                    {
                        Rare(d, "bigrang", "BIG RANG", "Icon_Flippers", "Boomerangs are 50% bigger and hit 30% harder on the way back.", (ref BoostMods m, float v) => { m.shotSize *= 1.5f; m.returnDamage *= 1.3f; }),
                        Top(d, "juggler", "JUGGLER", "Icon_Horsesheos", "Carry two more boomerangs.", (ref BoostMods m, float v) => m.ammo += 2),
                    };
                case ShotKind.Splitter:     // Prism: shards everywhere, or a bolt that needs no split
                    return new[]
                    {
                        Rare(d, "lance", "PRISM LANCE", "Icon_Gem01_Pruple", "The bolt itself hits 60% harder and flies 25% faster.", (ref BoostMods m, float v) => { m.damage *= 1.6f; m.shotSpeed *= 1.25f; }),
                        Top(d, "ring", "KALEIDOSCOPE", "Icon_Gem04_Octagon_Purple", "Every bolt bursts into eight shards, all around.", (ref BoostMods m, float v) => m.ring = true),
                    };
                case ShotKind.Lob:          // Bombo: (his other cards are his own boosts)
                    return new[]
                    {
                        Rare(d, "carpet", "CARPET BOMBER", "Icon_Missile", "Carry two more bombs. Blasts are 12% smaller.", (ref BoostMods m, float v) => { m.ammo += 2; m.blast *= .88f; }),
                    };
                case ShotKind.Frost:        // Frost: freeze them, then break them
                    return new[]
                    {
                        Rare(d, "snowfight", "SNOWBALL FIGHT", "Icon_Gem02_Hexagon_Blue", "Carry three more snowballs. Each one hits 15% weaker.", (ref BoostMods m, float v) => { m.ammo += 3; m.damage *= .85f; }),
                        Rare(d, "frostbite", "FROSTBITE", "Icon_Timer", "Every snowball that hits slows for 1.5 s.", (ref BoostMods m, float v) => m.hitSlow = Mathf.Max(m.hitSlow, 1.5f)),
                        Top(d, "shatter", "SHATTER", "Icon_Gem03_Diamond_Blue", "Hits on frozen or stunned heroes do triple damage.", (ref BoostMods m, float v) => m.stunDamage *= 3f),
                    };
                case ShotKind.Void:         // Gulp: nobody walks out of it
                    return new[]
                    {
                        Rare(d, "helping", "THIRD HELPING", "Icon_Food_Pizza", "Carry one more black hole and reload 20% faster.", (ref BoostMods m, float v) => { m.ammo += 1; m.reload *= .8f; }),
                        Top(d, "singular", "SINGULARITY", "Icon_Potion02_Purple", "Black holes are 30% wider and pull 60% harder.", (ref BoostMods m, float v) => { m.holeSize *= 1.3f; m.holePull *= 1.6f; }),
                    };
                case ShotKind.Quills:       // Quill: a shotgun
                    return new[]
                    {
                        Rare(d, "quickdraw", "QUICK DRAW", "Icon_Timer", "Reload 30% faster, and quills fly 20% faster.", (ref BoostMods m, float v) => { m.reload *= .7f; m.shotSpeed *= 1.2f; }),
                        Top(d, "porcupine", "PORCUPINE", "Icon_Laurel", "Four more quills in every throw. Each one hits 45% weaker.", (ref BoostMods m, float v) => { m.extraQuills += 4; m.damage *= .55f; }),
                    };
                case ShotKind.Roller:       // Rollo: boulders and mud
                {
                    var mud = Rare(d, "mudfactory", "MUD FACTORY", "Icon_Shovel", "MUD BOMB is ready twice as fast.", (ref BoostMods m, float v) => m.ultiCharge *= 2f);
                    mud.when = h => h.ulti;
                    return new[]
                    {
                        mud,
                        Top(d, "avalanche", "AVALANCHE", "Icon_Nut", "Balls are 35% bigger and grow three times as fast.", (ref BoostMods m, float v) => { m.shotSize *= 1.35f; m.grow *= .33f; }),
                    };
                }
                case ShotKind.Seeker:       // Buzzy: a cloud of bees
                    return new[]
                    {
                        Rare(d, "killer", "KILLER BEES", "Icon_Target", "Bees turn 40% sharper and fly 20% faster.", (ref BoostMods m, float v) => { m.turn *= 1.4f; m.shotSpeed *= 1.2f; }),
                        Top(d, "hive", "BEEHIVE", "Icon_Friends", "Carry three more bees and reload 30% faster. Each one stings 25% weaker.", (ref BoostMods m, float v) => { m.ammo += 3; m.reload *= .7f; m.damage *= .75f; }),
                    };
                case ShotKind.Beam:         // Volt: no more standing still
                    return new[]
                    {
                        Rare(d, "battery", "SPARE BATTERY", "Icon_Food_Can", "Carry a second charge.", (ref BoostMods m, float v) => m.ammo += 1),
                        Top(d, "overcharge", "OVERCHARGE", "Icon_Bolt", "Charge twice as fast, and run at full speed while you charge.", (ref BoostMods m, float v) => { m.charge *= .5f; m.chargeWalk = Mathf.Max(m.chargeWalk, 1f); }),
                    };
            }
            return new Perk[0];
        }

        // ---- dealing

        /// <summary>This hero can have it, and it is of use to him with what he has.</summary>
        public static bool Open(BrawlHero h, Perk p) => h.Count(p) < p.most && (p.fits == null || p.fits(h.Def)) && (p.when == null || p.when(h));

        /// <summary>The better ones come more often from round to round.</summary>
        static PerkTier DrawTier(int round)
        {
            float x = Random.value, prism = Mathf.Min(0.24f, 0.05f + 0.025f * round), rare = Mathf.Min(0.42f, 0.26f + 0.02f * round);
            return x < prism ? PerkTier.Prism : x < prism + rare ? PerkTier.Rare : PerkTier.Common;
        }

        /// <summary>
        /// One card for this hero. 'only' = the round's kind, nothing = everything can come (but not what is only for prism rounds, see Big).
        /// 'not' = what lies there already. 'plain' = no prism.
        /// </summary>
        public static PerkOffer Draw(BrawlHero h, PerkKind? only, int round, IEnumerable<PerkOffer> not, bool plain = false)
        {
            var there = new HashSet<Perk>();
            if (not != null) foreach (var o in not) if (o != null) there.Add(o.perk);
            var pool = new List<Perk>();
            var own = Own(h.Hero);
            for (int turn = 0; turn < 8; turn++)
            {
                var tier = only == PerkKind.Prism ? PerkTier.Prism : DrawTier(round);
                if (turn > 4) tier = (PerkTier)(turn % 3);
                if (plain && tier == PerkTier.Prism) tier = PerkTier.Rare;
                pool.Clear();
                foreach (var p in All)
                    if (p.In(tier) && p.kind != PerkKind.Prism && (only == null || only == PerkKind.Prism || p.kind == only) && !there.Contains(p) && Open(h, p)) Put(pool, h, p, 1);
                if (only == null || only == PerkKind.Hero || only == PerkKind.Prism)
                    foreach (var p in own)
                        if (p.In(tier) && !there.Contains(p) && Open(h, p))
                            Put(pool, h, p, !p.ulti ? 1 : only == PerkKind.Hero ? 4 : 2);     // the ulti is what everybody waits for
                if (pool.Count > 0) return new PerkOffer { perk = pool[Random.Range(0, pool.Count)], tier = tier };
            }
            // a hero has everything of this kind: anything else
            return only != null ? Draw(h, null, round, not) : new PerkOffer { perk = All[Random.Range(0, 4)], tier = PerkTier.Common };
        }

        /// <summary>Into the drawing pot. What he has already comes half as often as something new: more variety from round to round.</summary>
        static void Put(List<Perk> pool, BrawlHero h, Perk p, int times)
        {
            if (h.Count(p) == 0) times *= 2;
            for (int i = 0; i < times; i++) pool.Add(p);
        }

        /// <summary>What was in the MYSTERY CARD: anything this hero can have, his own cards too, but nothing common.</summary>
        public static PerkOffer Surprise(BrawlHero h, int round, IEnumerable<PerkOffer> not)
        {
            var there = new HashSet<Perk>();
            if (not != null) foreach (var o in not) if (o != null) there.Add(o.perk);
            var pool = new List<Perk>();
            bool prism = Random.value < SurprisePrism;
            for (int turn = 0; turn < 2; turn++, prism = !prism)
            {
                var tier = prism ? PerkTier.Prism : PerkTier.Rare;
                foreach (var p in All) if (p.In(tier) && p.kind != PerkKind.Prism && p.id != Mystery && !there.Contains(p) && Open(h, p)) Put(pool, h, p, 1);
                foreach (var p in Own(h.Hero)) if (p.In(tier) && !there.Contains(p) && Open(h, p)) Put(pool, h, p, 1);
                if (pool.Count > 0) return new PerkOffer { perk = pool[Random.Range(0, pool.Count)], tier = tier };
            }
            return new PerkOffer { perk = All[Random.Range(0, 4)], tier = PerkTier.Rare };
        }

        public static PerkOffer[] Deal(BrawlHero h, PerkKind? only, int round)
        {
            var three = new PerkOffer[3];
            if (only == PerkKind.Prism)
            {
                // two prisms, one of them maybe something that exists only here, and one card that costs less
                int big = Random.Range(0, 3);
                three[big] = Big(h);
                three[(big + Random.Range(1, 3)) % 3] = Draw(h, null, round, three, true);
            }
            // in the round of the boxes there is always a box or a trap to choose
            if (only == PerkKind.Boxes) three[Random.Range(0, 3)] = One(h, Random.value < 0.5f ? "boxes" : "traps", round);
            for (int i = 0; i < 3; i++) if (three[i] == null) three[i] = Draw(h, only, round, three);
            return three;
        }

        /// <summary>What exists only in prism rounds: now and then the chained beast, more often one of the others, or nothing.</summary>
        static PerkOffer Big(BrawlHero h)
        {
            bool beast = Random.value < BeastChance;
            if (!beast && Random.value > SpecialChance) return null;
            var pool = new List<Perk>();
            foreach (var p in All) if (p.kind == PerkKind.Prism && p.id == "beast" == beast && Open(h, p)) pool.Add(p);
            return pool.Count > 0 ? new PerkOffer { perk = pool[Random.Range(0, pool.Count)], tier = PerkTier.Prism } : null;
        }

        static PerkOffer One(BrawlHero h, string id, int round)
        {
            foreach (var p in All)
            {
                if (p.id != id || !Open(h, p)) continue;
                var tier = DrawTier(round);
                return new PerkOffer { perk = p, tier = p.In(tier) ? tier : PerkTier.Rare };
            }
            return null;
        }

        // ---- bots

        /// <summary>How much a bot wants this card.</summary>
        public static float Taste(BrawlHero h, PerkOffer o)
        {
            float worth = o.tier == PerkTier.Common ? 1f : o.tier == PerkTier.Rare ? 1.7f : 2.7f;
            if (o.perk.ulti) worth *= 1.5f;
            if (o.perk.hero != null) worth *= 1.15f;
            if (o.perk.id == "money") worth *= 0.2f;        // they spend what they have
            return worth * Random.Range(0.7f, 1.35f);
        }
    }
}
