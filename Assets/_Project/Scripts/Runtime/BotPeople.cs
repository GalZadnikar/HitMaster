using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>What kind of player somebody is outside a match: how far he is, and what he spent.</summary>
    public enum BotKind
    {
        /// <summary>Has what most players have at this rank.</summary>
        Regular,
        /// <summary>Plays now and then: a little behind with everything.</summary>
        Casual,
        /// <summary>One hero and nothing else: a level more, well played, never changed.</summary>
        Fan,
        /// <summary>A new account with good thumbs: low level, hard to hit.</summary>
        Climber,
        /// <summary>Bought something: a skin, or a hero earlier than others.</summary>
        Buyer,
        /// <summary>Bought a lot: the legendary hero long before anybody could have him, and always a skin to show. No better player for it.</summary>
        Collector,
    }

    /// <summary>How somebody's form changes with the score.</summary>
    public enum BotForm
    {
        Steady,
        /// <summary>Takes the first round lightly. After the first K.O. he tries hard.</summary>
        SlowStarter,
        /// <summary>Starts strong and gets careless in the lead.</summary>
        Cocky,
        /// <summary>Loses his nerve when he is behind: throws a lot and aims badly.</summary>
        Nervous,
        /// <summary>Best when it counts, at one all.</summary>
        Cool,
    }

    /// <summary>
    /// Somebody a bot plays: a made-up person with a name, a flag, a rank near the player's and a history that fits to it, so heroes,
    /// levels, power-ups and skins grow along with the player's own. See BotPeople for who comes when.
    /// </summary>
    [Serializable]
    public class BotPerson
    {
        public string name, flag;
        public BotKind kind;
        public BotForm form;
        public BotStyle style;
        /// <summary>What he has and picks is drawn from this, so he is the same person the next time.</summary>
        public int seed;
        /// <summary>How well he plays compared with others of his rank, and how he compares in trophies.</summary>
        public float talent;
        public int trophies;
        public int main;
        /// <summary>Level of his best hero, and the skin number per hero he owns one for (0 = none).</summary>
        public int level;
        public int[] skins = new int[0];
        /// <summary>Which match this was, to know how long ago it is.</summary>
        public int met;

        /// <summary>0 to 1, always the same for this person and this question.</summary>
        float Dice(int question) => (float)new System.Random(seed * 31 + question * 7919).NextDouble();

        /// <summary>He has this hero by now.</summary>
        public bool Has(int hero)
        {
            if (hero == main) return true;
            if (!Champions.Visible(hero)) return false;
            return BotPeople.HasBy(hero, trophies, kind, Dice(100 + hero));
        }

        /// <summary>His best hero, the others a level or two lower.</summary>
        public int LevelOf(int hero) => hero == main ? level : Mathf.Max(1, level - 1 - Mathf.FloorToInt(Dice(200 + hero) * 1.99f));

        /// <summary>His hero with the power-ups and box bonuses he picked. Beginners leave the boxes as they are.</summary>
        public Loadout LoadoutOf(int hero)
        {
            var dice = new System.Random(seed * 13 + hero * 101);
            int own = LevelOf(hero), a = dice.Next(BoxBonuses.Most), b = (a + dice.Next(1, BoxBonuses.Most)) % BoxBonuses.Most, c;
            do c = dice.Next(BoxBonuses.Most); while (c == a || c == b);
            bool changed = own >= 4 && dice.NextDouble() < (kind == BotKind.Casual ? 0.3 : 0.7);
            return new Loadout { level = own, picks = Loadout.Friendly(dice.Next(1 << Boosts.Steps)).picks, boxes = changed ? BoxBonuses.Code(a, b, c) : 0 };
        }

        /// <summary>The hero as he dressed it.</summary>
        public int LookOf(int hero)
        {
            int skin = hero >= 0 && hero < skins.Length ? skins[hero] : 0;
            if (Skins.BotsAlways && skin == 0) return Skins.ForBot(hero);
            return Skins.Look(hero, skin <= Skins.Of(hero).Length ? skin : 0);
        }

        /// <summary>
        /// Who he comes back with after a K.O. A fan never changes; somebody who gets serious now takes his best hero; the others
        /// try something else now and then.
        /// </summary>
        public int Next(int now, bool serious)
        {
            if (kind == BotKind.Fan || Champions.Count < 2) return now;
            if (serious && now != main && Random.value < 0.75f) return main;
            if (Random.value > (kind == BotKind.Casual ? 0.5f : 0.35f)) return now;
            var some = new List<int>();
            for (int i = 0; i < Champions.Count; i++) if (i != now && Has(i)) some.Add(i);
            return some.Count > 0 ? some[Random.Range(0, some.Count)] : now;
        }

        /// <summary>The hero he starts with: his best one, or something for fun if he takes the first round lightly.</summary>
        public int First(int except = -1)
        {
            bool fun = form == BotForm.SlowStarter && kind != BotKind.Fan && kind != BotKind.Collector && Random.value < 0.4f;
            if (!fun && main != except) return main;
            var some = new List<int>();
            for (int i = 0; i < Champions.Count; i++) if (i != main && i != except && Has(i)) some.Add(i);
            return some.Count > 0 ? some[Random.Range(0, some.Count)] : main;
        }

        /// <summary>What the score does to him, as a part of the whole range of skill (a league is worth 0.15 to 0.2).</summary>
        public float FormAt(int own, int theirs)
        {
            bool start = own == 0 && theirs == 0, even = own == theirs, ahead = own > theirs;
            switch (form)
            {
                case BotForm.SlowStarter: return start ? -0.13f : ahead ? 0.03f : 0.12f;
                case BotForm.Cocky: return start ? 0.06f : ahead ? -0.12f : even ? 0.08f : 0f;
                case BotForm.Nervous: return start ? 0.02f : ahead ? 0.05f : even ? -0.04f : -0.1f;
                case BotForm.Cool: return start ? -0.03f : even ? 0.12f : ahead ? 0f : 0.05f;
                default: return start || even ? 0f : ahead ? -0.02f : 0.03f;
            }
        }

        /// <summary>How likely he is to say something, compared with others.</summary>
        public float Talks => form == BotForm.Cocky ? 1.9f : form == BotForm.Nervous ? 1.3f : form == BotForm.Cool ? 0.5f : 1f;
    }

    /// <summary>
    /// Who sits on the other phone. Most people are about as far as the player: same rank, similar levels, the heroes one has by then.
    /// One in five is ahead of the curve, because he bought something: that is how the player sees what else there is (the legendary
    /// hero, a skin, the season's skins). Some come back days later and are further on by then.
    /// </summary>
    public static class BotPeople
    {
        /// <summary>How often each kind comes, in the order of BotKind.</summary>
        static readonly int[] KindWeights = { 44, 14, 14, 8, 14, 6 };
        /// <summary>The same for BotForm.</summary>
        static readonly int[] FormWeights = { 24, 36, 14, 12, 14 };
        /// <summary>Somebody who is ahead shows up at least this often (matches), but not before this one.</summary>
        const int ShowEvery = 6, ShowFrom = 4;
        /// <summary>Chance to meet somebody again, and how many are remembered.</summary>
        const float AgainChance = 0.14f;
        const int Remembered = 10;
        /// <summary>No best hero is further than this from the player's, so an upgrade helps but never decides.</summary>
        const int MostLevelsApart = 2;

        // ---- how far somebody is at a rank. From HitMaster > Balance > Progression report: X = trophies, Y = value.
        static readonly Vector2[] LevelAt = { new Vector2(0, 1), new Vector2(30, 2.4f), new Vector2(60, 3.5f), new Vector2(100, 5), new Vector2(150, 6), new Vector2(330, 7.4f), new Vector2(580, 8.2f), new Vector2(1000, 9), new Vector2(1800, 9.8f), new Vector2(2300, 10) };
        static readonly Vector2[] SkinAt = { new Vector2(0, 0), new Vector2(150, 0.05f), new Vector2(400, 0.2f), new Vector2(800, 0.38f), new Vector2(1300, 0.55f), new Vector2(2000, 0.75f) };

        [Serializable]
        class Book { public BotPerson[] people = new BotPerson[0]; public int matches, shown; }
        internal const string Key = "hm.people";
        static Book _book;

        /// <summary>For the debug panel: only this kind comes (-1 = whoever).</summary>
        public static int Only = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh()
        {
            _book = null;
            Only = -1;
        }

        static Book B
        {
            get
            {
                if (_book != null) return _book;
                try { _book = JsonUtility.FromJson<Book>(PlayerPrefs.GetString(Key, "")); }
                catch (ArgumentException) { }
                if (_book == null) _book = new Book();
                if (_book.people == null) _book.people = new BotPerson[0];
                return _book;
            }
        }

        /// <summary>What is saved changed (debug panel: another player's progress).</summary>
        internal static void Reread() => _book = null;

        // ------------------------------------------------------------------ who comes

        /// <summary>
        /// The people for one match: the opponent, and in a crew battle the teammate and the second opponent.
        /// 'trophies' and 'mine' = the player's trophies and the level of the hero he plays.
        /// </summary>
        public static BotPerson[] Invite(int count, int trophies, int mine, bool inEvent)
        {
            B.matches++;
            var came = new BotPerson[count];
            for (int i = 0; i < count; i++)
            {
                bool mate = count > 1 && i == 1;
                BotPerson p = null;
                if (i == 0 && Only < 0 && Random.value < AgainChance) p = Again(trophies, mine);
                came[i] = p ?? Somebody(trophies, mine, mate, inEvent);
                for (int k = 0; k < i; k++) if (came[k].name == came[i].name) came[i].name = NewName(came[i].flag);
            }
            Remember(came[0]);
            return came;
        }

        /// <summary>Seven others for the Arena mode. Only names, flags, styles and heroes count there, so nobody is remembered.</summary>
        public static BotPerson[] Crowd(int count, int trophies)
        {
            var came = new BotPerson[count];
            for (int i = 0; i < count; i++)
            {
                came[i] = Somebody(trophies, 1, i == 0, false);
                for (int k = 0; k < i; k++) if (came[k].name == came[i].name) came[i].name = NewName(came[i].flag);
            }
            return came;
        }

        static BotPerson Somebody(int trophies, int mine, bool mate, bool inEvent)
        {
            var p = new BotPerson { main = -1, seed = Random.Range(1, 1000000), kind = Draw(mate), form = (BotForm)Pick(FormWeights), style = EnemyAI.RandomStyle() };
            p.flag = NewFlag();
            p.name = NewName(p.flag);
            p.talent = (Random.value + Random.value - 1f) * 0.12f + (p.kind == BotKind.Fan ? 0.04f : p.kind == BotKind.Climber ? 0.1f : p.kind == BotKind.Casual ? -0.05f : p.kind == BotKind.Collector ? -0.05f : p.kind == BotKind.Buyer ? -0.02f : 0f);
            if (mate) p.talent = Mathf.Max(p.talent, 0f); // nobody wants to lose because of the partner
            Rank(p, trophies);
            p.main = Main(p);
            p.level = Level(p, mine);
            Dress(p, inEvent);
            return p;
        }

        static BotKind Draw(bool mate)
        {
            if (Only >= 0) return (BotKind)Only;
            var book = B;
            var kind = (BotKind)Pick(KindWeights);
            bool ahead = kind == BotKind.Buyer || kind == BotKind.Collector;
            if (mate) return ahead ? BotKind.Regular : kind;
            if (book.matches < ShowFrom) return ahead || kind == BotKind.Climber ? BotKind.Regular : kind; // the first ones are like the player
            if (!ahead && book.matches - book.shown >= ShowEvery)
            {
                kind = Random.value < 0.35f ? BotKind.Collector : BotKind.Buyer;
                ahead = true;
            }
            if (kind == BotKind.Climber && PlayerRank.Losses > 0) kind = BotKind.Regular; // not on top of a loss
            if (ahead) book.shown = book.matches;
            return kind;
        }

        /// <summary>Somebody who was here before, not in the last few matches. He has played on in the meantime, like the player.</summary>
        static BotPerson Again(int trophies, int mine)
        {
            var book = B;
            var some = Array.FindAll(book.people, p => p != null && book.matches - p.met > 4 && Champions.Visible(p.main));
            if (some.Length < 3) return null;
            var old = some[Random.Range(0, some.Length)];
            Rank(old, trophies);
            old.level = Mathf.Max(Mathf.Min(old.level, mine + MostLevelsApart), Level(old, mine));
            // now and then there is something new to show
            if (Random.value < 0.4f) Dress(old, false);
            return old;
        }

        static void Remember(BotPerson p)
        {
            var book = B;
            p.met = book.matches;
            var list = new List<BotPerson>(book.people);
            list.RemoveAll(o => o == null || o == p || o.name == p.name);
            list.Add(p);
            while (list.Count > Remembered) list.RemoveAt(0);
            book.people = list.ToArray();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(book));
        }

        // ------------------------------------------------------------------ what they have

        /// <summary>A better player also stands higher.</summary>
        static void Rank(BotPerson p, int trophies) => p.trophies = Mathf.Max(0, Mathf.RoundToInt(trophies / 10f + p.talent * 50f + Random.Range(-1.5f, 1.5f)) * 10);

        /// <summary>
        /// Halfway between the player's hero and what this rank usually has, one more or less by chance. So an upgrade makes the next
        /// matches easier, and a higher rank brings stronger heroes. The very first opponents are never ahead.
        /// </summary>
        static int Level(BotPerson p, int mine)
        {
            float extra = p.kind == BotKind.Fan || p.kind == BotKind.Collector ? 0.8f : p.kind == BotKind.Buyer ? 0.5f : p.kind == BotKind.Casual ? -0.7f : p.kind == BotKind.Climber ? -1.6f : 0f;
            int level = Mathf.RoundToInt((mine + Along(LevelAt, p.trophies)) * 0.5f + extra + Random.Range(-0.9f, 0.9f));
            bool easy = PlayerRank.Best < PlayerRank.SafeTrophies || PlayerRank.Losses >= 2;
            return Mathf.Clamp(Mathf.Clamp(level, mine - MostLevelsApart, easy ? mine : mine + MostLevelsApart), 1, PlayerProfile.MaxLevel);
        }

        /// <summary>
        /// Somebody of this kind has this hero at this many trophies. 'dice' is his own luck. Commons first, the rare ones in the first
        /// week, the epic ones towards the end of a month, the legendary one much later, unless he bought them.
        /// </summary>
        public static bool HasBy(int hero, int trophies, BotKind kind, float dice)
        {
            var def = Champions.Get(hero);
            float luck = Mathf.Lerp(0.7f, 1.4f, dice);
            bool prize = Season.IsPrize(hero);
            switch (def.rarity)
            {
                case Rarity.Common: return trophies >= 30 * luck;
                case Rarity.Rare: return trophies >= 160 * luck;
                case Rarity.Epic:
                    if (!prize && (kind == BotKind.Buyer || kind == BotKind.Collector)) return dice < 0.8f;   // the starter pack
                    return trophies >= (prize ? 700 : 480) * luck;
                default: return kind == BotKind.Collector || trophies >= 1700 * luck;
            }
        }

        /// <summary>His hero: one he can have by now, often a common one. Whoever bought a special one also plays it.</summary>
        static int Main(BotPerson p)
        {
            var some = new List<int>();
            var weights = new List<int>();
            for (int i = 0; i < Champions.Count; i++)
            {
                if (!Champions.Visible(i) || !p.Has(i)) continue;
                int weight = Rarities.Of(i).weight;
                if (p.kind == BotKind.Collector) weight = Champions.Get(i).rarity == Rarity.Legendary ? 60 : Champions.Get(i).rarity == Rarity.Epic ? 14 : 1;
                else if (p.kind == BotKind.Buyer) weight = Champions.Get(i).rarity >= Rarity.Epic ? 14 : 4;
                some.Add(i);
                weights.Add(weight);
            }
            if (some.Count > 0) return some[Pick(weights.ToArray())];
            // a beginner: one of the heroes everybody starts with
            for (int i = 0; i < Champions.Count; i++) if (Champions.Visible(i) && Tutorial.ForBeginners(i)) some.Add(i);
            return some.Count > 0 ? some[Random.Range(0, some.Count)] : 0;
        }

        /// <summary>Which skins he has. Whoever pays wears the ones everybody looks at.</summary>
        static void Dress(BotPerson p, bool inEvent)
        {
            if (p.skins.Length != Champions.Count) Array.Resize(ref p.skins, Champions.Count);
            bool pays = p.kind == BotKind.Buyer || p.kind == BotKind.Collector;
            float chance = pays ? 1f : p.kind == BotKind.Climber ? 0f : Along(SkinAt, p.trophies) * (p.kind == BotKind.Casual ? 0.5f : p.kind == BotKind.Fan ? 1.6f : 1f);
            for (int hero = 0; hero < p.skins.Length; hero++)
            {
                if (p.skins[hero] > 0 || !p.Has(hero) || Random.value > (hero == p.main ? chance : chance * 0.4f)) continue;
                var list = Skins.Of(hero);
                var weights = new int[list.Length];
                int all = 0;
                for (int i = 0; i < list.Length; i++) all += weights[i] = Wants(list[i], pays);
                if (all > 0) p.skins[hero] = 1 + Pick(weights);
            }
            // the event's skin can be seen on others once somebody can have it, most of all in the event itself
            int astro = Skins.Find(GameEvent.Skin);
            if (astro > 0 && GameEvent.PrizeAround && p.Has(Skins.HeroIn(astro)) && Random.value < (inEvent ? 0.3f : 0.07f)) p.skins[Skins.HeroIn(astro)] = Skins.SkinIn(astro);
        }

        static int Wants(HeroSkin skin, bool pays)
        {
            if (GameEvent.IsPrize(skin)) return 0;
            if (Season.IsPrize(skin))
            {
                // with the premium pass: the first skin at once, the last one only when somebody can have got there
                bool last = skin.id == Season.Current.lastSkin;
                return !pays || (last && Season.Left.TotalDays > Season.Days - 9) ? 0 : 6;
            }
            switch (skin.tier)
            {
                case SkinTier.Style: return pays ? 1 : 6;
                case SkinTier.Deluxe: return 3;
                case SkinTier.Funny: return pays ? 4 : 2;
                default: return pays ? 4 : 1;
            }
        }

        // ------------------------------------------------------------------ names and flags

        /// <summary>Country codes with first names people have there. The player's own country comes up more often.</summary>
        static readonly string[] Places =
        {
            "si:LUKA NIK ZAN EVA TIM JAKA MATIC ANA NEJC TEO", "hr:IVAN LANA MARKO PETRA JOSIP", "rs:MILOS JOVAN SARA STEFAN", "de:LEON FINN MIA LUCA JONAS LENA PAUL",
            "at:FELIX MAX LAURA", "ch:NOAH LIA", "it:MATTEO GIULIA LEO MARCO SOFIA", "fr:HUGO LEA JULES MANON THEO", "es:PABLO LUCIA HUGO MARTA DANI", "pt:TIAGO INES RUI",
            "br:JOAO BIA PEDRO GABI CAIO LARA", "mx:DIEGO XIMENA EMILIO", "ar:TOMI VALEN MATEO", "co:JUAN SARA", "us:TYLER JAKE EMMA MASON ZOE LOGAN AVA", "us:NOAH RYAN CHLOE", "ca:OWEN LIAM MAYA",
            "gb:OLLY HARRY EVIE ALFIE", "ie:SEAN AOIFE", "nl:DAAN SEM FLEUR", "be:LOTTE ARTHUR", "pl:KUBA OLA JANEK ZUZA", "cz:JAKUB TEREZA", "sk:ADAM NINA", "hu:BENCE ANNA", "ro:ANDREI IOANA",
            "bg:GEORGI MIRA", "gr:NIKOS ELENI", "tr:EMRE ELIF CAN DENIZ", "se:ELSA OSKAR", "no:EMIL NORA", "dk:FREJA MADS", "fi:ONNI AINO", "ua:DANYLO SOFIIA", "in:ARJUN RIYA AARAV", "id:BUDI PUTRI",
            "ph:MIGUEL ANGEL", "vn:MINH LINH", "th:NONG BEAM", "jp:HARU YUKI REN AOI", "kr:MINJUN JIWOO", "au:COOPER RUBY", "za:LIAM ZOE", "ma:YASSINE", "eg:OMAR NOUR",
        };
        static readonly string[] Nicks =
        {
            "ZIPPY", "NUGGET", "TOFU", "MOMO", "PICKLES", "WAFFLES", "BISCUIT", "TURBO", "NOODLE", "PEPPER", "NOVA", "KIKO", "ROCKO", "BLITZ", "PIXEL", "COCO", "GIZMO", "RAPTOR", "ECHO", "SPARKY",
            "TACO", "MANGO", "YETI", "FALCON", "ROGUE", "VIPER", "GOBLIN", "BANJO", "COMET", "PANDA", "OTTER", "KRAKEN", "MOCHI", "JINX", "RIPTIDE", "SAUSAGE", "BUBBLES", "TITAN", "WOMBAT", "DODGER",
        };
        static readonly string[] Jokes =
        {
            "LAGLORD", "1HP HERO", "MOM SAID HI", "PLZ NO BOX", "AFK TOAST", "WIFI THIEF", "SLEEPY CAT", "NOT A BOX", "OOPS", "MISSED YOU", "TWO THUMBS", "LAST LIFE", "ICE TEA", "HIT ME", "NO AIM", "LEFT SHOE", "SIR SPLASH",
            "DR. DODGE", "MR POTATO", "BIG TUNA", "SORRY!", "TRY HARD", "EZ PEASY", "SUNDAY PRO", "GRANDMA_77",
        };
        static readonly string[] Fronts = { "MR ", "ITS ", "THE ", "IM ", "XX", "LIL ", "PRO ", "KING ", "BIG ", "DARK ", "RED ", "ICE " };

        static string NewFlag()
        {
            string own = PlayerProfile.Flag;
            if (own.Length > 0 && Random.value < 0.22f) return own;
            return Places[Random.Range(0, Places.Length)].Substring(0, 2);
        }

        /// <summary>A name like people give themselves: a first name from their country or a nickname, often with something added.</summary>
        static string NewName(string flag)
        {
            float roll = Random.value;
            if (roll < 0.1f) return Jokes[Random.Range(0, Jokes.Length)];
            string name = Nicks[Random.Range(0, Nicks.Length)];
            if (roll < 0.62f)
            {
                var here = Array.FindAll(Places, p => p.StartsWith(flag + ":"));
                if (here.Length > 0)
                {
                    var names = here[Random.Range(0, here.Length)].Substring(3).Split(' ');
                    name = names[Random.Range(0, names.Length)];
                }
            }
            float more = Random.value;
            if (more < 0.24f) name += Random.Range(7, 100).ToString("00");
            else if (more < 0.31f) name += "_" + Random.Range(1, 100);
            else if (more < 0.42f) name = Fronts[Random.Range(0, Fronts.Length)] + name;
            else if (more < 0.46f) name += "!";
            else if (more < 0.5f) name = "X" + name + "X";
            else if (more < 0.54f) name += ".TV";
            else if (more < 0.6f) name += " " + (char)('A' + Random.Range(0, 26)) + ".";
            return name.Length <= PlayerProfile.NameMax ? name : name.Substring(0, PlayerProfile.NameMax).TrimEnd();
        }

        // ------------------------------------------------------------------ small things

        static int Pick(int[] weights)
        {
            int all = 0;
            foreach (int w in weights) all += w;
            int roll = Random.Range(0, Mathf.Max(1, all));
            for (int i = 0; i < weights.Length; i++) if ((roll -= weights[i]) < 0) return i;
            return 0;
        }

        static float Along(Vector2[] curve, float x)
        {
            for (int i = 1; i < curve.Length; i++)
                if (x <= curve[i].x) return Mathf.Lerp(curve[i - 1].y, curve[i].y, Mathf.InverseLerp(curve[i - 1].x, curve[i].x, x));
            return curve[curve.Length - 1].y;
        }
    }
}
