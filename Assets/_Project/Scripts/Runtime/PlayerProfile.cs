using System;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>What one finished match paid out (shown on the result screen).</summary>
    public struct MatchReward
    {
        public bool granted;
        public int coins, xp, passXp;
        /// <summary>Finishes towards the next pack after this match (0..PackEvery-1) and packs earned by it.</summary>
        public int packProgress, packsEarned;
        /// <summary>What came on top of the match: daily wins (already paid), stars of the event and finished quests (to claim), one line each.</summary>
        public RewardLine[] bonus;
        /// <summary>The daily win of this match, ready to show ("Daily win 2: +2 cards").</summary>
        public string goals;
    }

    public struct RewardLine
    {
        public string name;
        public PassRewardKind kind;
        public int amount;
        /// <summary>Not paid yet: it waits on the quests page to be claimed.</summary>
        public bool later;
    }

    public enum PassRewardKind
    {
        Coins, Gems, Pack, Cards,
        /// <summary>A hero skin of the player's choice (see PlayerProfile.SkinTickets).</summary>
        Skin,
        /// <summary>One certain hero: the amount is his index.</summary>
        Hero,
        /// <summary>One certain skin: the amount is the look (see Skins).</summary>
        Look,
        /// <summary>Stars of the event: they are counted, not given (see PlayerProfile.Event).</summary>
        Stars,
        /// <summary>XP: only on the result screen, for a win streak. It is never a prize.</summary>
        Xp,
    }

    /// <summary>
    /// Everything the player owns and has done outside a match: coins, gems, hero cards and levels, packs,
    /// daily, weekly and monthly quests, the shop's daily stock and the rank pass. Trophies live in PlayerRank.
    /// Kept on this device (PlayerPrefs, one JSON) until there are accounts and a server to hold it,
    /// so every number here is a playtest value and can be changed freely.
    /// Rewards come from the same matches that count for rank: for now, matches against bots.
    /// </summary>
    public static partial class PlayerProfile
    {
        [Serializable]
        class Data
        {
            public string name = "PLAYER";
            public int coins = 100, gems = 20, xp, packs, packProgress, focusHero;
            public int[] chests = new int[4];
            public int[] heroLevel = new int[0], heroCards = new int[0];
            public string day = "", week = "", month = "";
            public int bundlesBought, dayWins;
            public bool giftTaken;
            /// <summary>Which of the seven daily gifts comes next.</summary>
            public int giftStep;
            // the three goals from before there were quests: only read once, to carry their progress over
            public int dayFinishes, dayHits, weekFinishes;
            public bool dayFinishPaid, dayHitsPaid, weekPaid;
            public QuestSheet daily = new QuestSheet(), weekly = new QuestSheet(), monthly = new QuestSheet();
            public int passXp, passClaimed, passFree, passPaid, passSkins, roadTaken;
            public bool premium;
            /// <summary>The season that the pass numbers above belong to. 0 = from before there were seasons.</summary>
            public int season;
            /// <summary>The event: which opening of it these stars belong to, how many there are, a bit per claimed prize, and the day of the last first win.</summary>
            public int eventNumber, eventStars, eventTaken;
            public string eventDay = "";
            public string flag = "";
            /// <summary>Hero whose picture the player shows (-1 = the one they play).</summary>
            public int avatar = -1;
            public int matches, wins, bestStreak;
            public bool dealTaken, starterOwned;
            /// <summary>Today's free hero pack is gone.</summary>
            public bool packTaken;
            /// <summary>Id of the shop's skin of the day.</summary>
            public string daySkin = "";
            /// <summary>0 = saved before heroes had to be unlocked.</summary>
            public int version;
            public bool[] heroOwned = new bool[0];
            /// <summary>Boosts picked per hero (two bits per step, see Loadout).</summary>
            public int[] heroPicks = new int[0];
            /// <summary>What is in each hero's three boxes (see BoxBonuses.Code), and how many of the choices the player has looked at.</summary>
            public int[] heroBoxSet = new int[0], heroBoxSeen = new int[0];
            /// <summary>Ids of the skins the player has, and the one each hero wears (empty = the default one).</summary>
            public string[] skins = new string[0], worn = new string[0];
            public bool tutorialDone;
            /// <summary>The word about spikes was shown.</summary>
            public bool trapTip;
        }
        const int SaveVersion = 1;

        // ---- tuning
        public const int MaxLevel = 10;
        /// <summary>Hero level at which the ulti button appears.</summary>
        public static int UltiLevel => Boosts.Levels[Boosts.UltiStep];
        /// <summary>
        /// Health and damage gained per hero level (share of the level 1 value): +45% at the top. Two levels more win about 6 of 10
        /// duels between equal players; a player who is one league better still wins 6 of 10 with two levels less.
        /// </summary>
        public const float StatPerLevel = 0.05f;
        /// <summary>Coins for each step from level 1 to 10, the same for every rarity. (Cards per step depend on it, see Rarities.)</summary>
        static readonly int[] CoinCosts = { 50, 100, 150, 200, 300, 500, 900, 2000, 4000 };
        /// <summary>Cards of their first hero a new player starts with: enough for the first upgrade.</summary>
        public const int FirstCards = 5;
        public const int FinishCoins = 30, WinCoins = 15, FinishXp = 40, WinXp = 20;
        public const int PackEvery = 3, PackCards = 10, SpareCardCoins = 5;
        /// <summary>Every pack also has some coins: usually a few, now and then a pile. About 22 on average.</summary>
        const int PackCoinsFrom = 10, PackCoinsTo = 28, PackPileFrom = 45, PackPileTo = 60;
        const float PackPileChance = 0.1f;
        /// <summary>How likely 0, 1, 2, 3 or 4 of a pack's cards are for heroes that are still locked (percent). Two on average.</summary>
        static readonly int[] LockedCards = { 10, 25, 30, 25, 10 };
        /// <summary>A locked hero saves up cards for this level at most, so a new hero has a good start but not a finished one.</summary>
        public const int SavedLevel = 5;
        public const int BundleCards = 5, BundleCoins = 100, BundlesPerDay = 2;
        public const int PackGems = 30, CoinPileGems = 40, CoinPile = 500;
        public const int XpPerLevel = 250;

        const string Key = "hm.profile";
        static Data _d;
        /// <summary>The frame in which the date was looked at. A page reads the profile a few hundred times: once is enough.</summary>
        static int _rolled = -1;
        public static event Action Changed;

        static Data D
        {
            get
            {
                if (_d == null)
                {
                    string json = PlayerPrefs.GetString(Key, "");
                    _d = string.IsNullOrEmpty(json) ? new Data { version = SaveVersion } : JsonUtility.FromJson<Data>(json) ?? new Data { version = SaveVersion };
                    if (_d.daily == null) _d.daily = new QuestSheet();
                    if (_d.weekly == null) _d.weekly = new QuestSheet();
                    if (_d.monthly == null) _d.monthly = new QuestSheet();
                    if (_d.skins == null) _d.skins = new string[0];
                    _rolled = -1;
                }
                int n = Mathf.Max(1, Champions.Count);
                if (_d.heroLevel.Length < n) Array.Resize(ref _d.heroLevel, n);
                if (_d.heroCards.Length < n) Array.Resize(ref _d.heroCards, n);
                if (_d.heroOwned.Length < n) Array.Resize(ref _d.heroOwned, n);
                if (_d.heroPicks == null || _d.heroPicks.Length < n) Array.Resize(ref _d.heroPicks, n);
                if (_d.heroBoxSet == null || _d.heroBoxSet.Length < n) Array.Resize(ref _d.heroBoxSet, n);
                if (_d.heroBoxSeen == null || _d.heroBoxSeen.Length < n) Array.Resize(ref _d.heroBoxSeen, n);
                for (int i = 0; i < n; i++) _d.heroLevel[i] = Mathf.Clamp(_d.heroLevel[i], 1, MaxLevel);
                if (_d.version < SaveVersion && Champions.Count > 0)
                {
                    // from before heroes had to be unlocked: whoever played then keeps all of those heroes
                    for (int i = 0; i < n; i++) _d.heroOwned[i] = Champions.Get(i).rarity != Rarity.Legendary;
                    _d.tutorialDone = true;
                    _d.version = SaveVersion;
                }
                if (!_silent && (_rolled != Time.frameCount || string.IsNullOrEmpty(_d.day) || string.IsNullOrEmpty(_d.week) || string.IsNullOrEmpty(_d.month)))
                {
                    _rolled = Time.frameCount;
                    Roll();
                }
                return _d;
            }
        }

        /// <summary>While the debug panel plays hundreds of matches at once: nothing is written, and the days pass only when it says so.</summary>
        static bool _silent;

        static void Save()
        {
            if (_silent) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_d));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Forgets everything (testing).</summary>
        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(Key);
            _d = null;
            Changed?.Invoke();
        }

        // ---- days, weeks and months (local time)
        static string ThisMonth => DateTime.Now.ToString("yyyy-MM");
        static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        static string ThisWeek
        {
            get
            {
                var monday = DateTime.Now.Date.AddDays(-(((int)DateTime.Now.DayOfWeek + 6) % 7));
                return monday.ToString("yyyy-MM-dd");
            }
        }

        static void Roll()
        {
            bool newDay = _d.day != Today, newWeek = _d.week != ThisWeek, newMonth = _d.month != ThisMonth, firstMonth = string.IsNullOrEmpty(_d.month);
            _d.month = ThisMonth;
            if (newDay)
            {
                _d.day = Today;
                _d.dayFinishes = _d.dayHits = _d.bundlesBought = _d.dayWins = 0;
                _d.dayFinishPaid = _d.dayHitsPaid = _d.giftTaken = _d.dealTaken = _d.packTaken = false;
                _d.daySkin = "";
            }
            if (newWeek)
            {
                _d.week = ThisWeek;
                _d.weekFinishes = 0;
                _d.weekPaid = false;
            }
            if (newDay || newWeek || newMonth || _d.daily.quests.Length == 0 || _d.weekly.quests.Length == 0 || _d.monthly.quests.Length == 0) RollQuests(newDay, newWeek, newMonth, firstMonth);
            RollSeason();
            RollEvent();
        }

        public static TimeSpan UntilTomorrow => DateTime.Now.Date.AddDays(1) - DateTime.Now;
        public static int DaysLeftThisWeek => 7 - ((int)DateTime.Now.DayOfWeek + 6) % 7;
        /// <summary>Today counts, too.</summary>
        public static int DaysLeftThisMonth => DateTime.DaysInMonth(DateTime.Now.Year, DateTime.Now.Month) - DateTime.Now.Day + 1;

        // ---- wallet and account
        public static string Name => D.name;
        public const string DefaultName = "PLAYER";
        public const int NameMin = 3, NameMax = 12;

        /// <summary>Keeps what the game can show: letters without accents, digits and a few signs, no double spaces.</summary>
        public static string CleanName(string typed)
        {
            var clean = new System.Text.StringBuilder();
            foreach (char c in (typed ?? "").Normalize(System.Text.NormalizationForm.FormD))
            {
                bool fits = c < 128 && (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == '!');
                bool space = c == ' ' && clean.Length > 0 && clean[clean.Length - 1] != ' ';
                if ((fits || space) && clean.Length < NameMax) clean.Append(char.ToUpperInvariant(c));
            }
            return clean.ToString().Trim();
        }

        /// <summary>False when the name is too short; nothing changes then.</summary>
        public static bool SetName(string typed)
        {
            string name = CleanName(typed);
            if (name.Length < NameMin) return false;
            D.name = name;
            Save();
            return true;
        }

        /// <summary>Country code of the player's flag ("si"), empty when none is chosen.</summary>
        public static string Flag
        {
            get => D.flag ?? "";
            set { D.flag = value ?? ""; Save(); }
        }

        /// <summary>Hero whose picture stands for the player; -1 = always the one they play.</summary>
        public static int Avatar
        {
            get => D.avatar;
            set { D.avatar = value; Save(); }
        }
        public static int AvatarHero => D.avatar >= 0 && D.avatar < Champions.Count && Champions.Visible(D.avatar) ? D.avatar : Champions.Selected;
        public static int Matches => D.matches;
        public static int Wins => D.wins;
        public static int BestStreak => D.bestStreak;
        public static int Coins => D.coins;
        public static int Gems => D.gems;
        public static int Packs => D.packs;
        public static int PackProgress => D.packProgress;
        public static int AccountLevel => 1 + D.xp / XpPerLevel;
        public static float AccountProgress01 => D.xp % XpPerLevel / (float)XpPerLevel;

        // ---- heroes
        public static int Level(int hero) => hero >= 0 && hero < D.heroLevel.Length ? D.heroLevel[hero] : 1;
        public static int Cards(int hero) => hero >= 0 && hero < D.heroCards.Length ? D.heroCards[hero] : 0;
        /// <summary>Cards for the step from this level to the next (0 at the top level). Rarer heroes need fewer, but get far fewer.</summary>
        public static int CardCost(int hero, int level) => level >= 1 && level < MaxLevel ? Rarities.Of(hero).cards[level - 1] : 0;
        public static int CoinCost(int level) => level >= 1 && level < MaxLevel ? CoinCosts[level - 1] : 0;

        // ---- which heroes the player has
        public static bool Owned(int hero) => D != null && Has(hero);
        /// <summary>The same without looking at the calendar first. A hero who is not released yet is nobody's.</summary>
        static bool Has(int hero) => hero >= 0 && hero < _d.heroOwned.Length && _d.heroOwned[hero] && Champions.Visible(hero);
        public static int OwnedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < D.heroOwned.Length; i++) if (Has(i)) n++;
                return n;
            }
        }
        public static int FirstOwned
        {
            get
            {
                for (int i = 0; i < D.heroOwned.Length; i++) if (Has(i)) return i;
                return 0;
            }
        }
        public static int UnlockCost(int hero) => Rarities.Of(hero).unlock;
        public static bool CanUnlock(int hero) => !Owned(hero) && Champions.Visible(hero) && !Season.IsPrize(hero) && Coins >= UnlockCost(hero);

        public static bool Unlock(int hero)
        {
            if (!CanUnlock(hero)) return false;
            D.coins -= UnlockCost(hero);
            _d.heroOwned[hero] = true;
            Save();
            return true;
        }

        /// <summary>A number of cards as it is meant for a common hero, for this one: rarer heroes get fewer (and need fewer).</summary>
        public static int CardAmount(int amount, int hero) =>
            Mathf.Max(1, Mathf.RoundToInt(amount * Rarities.Of(hero).packCards / (float)Rarities.Of(Rarity.Common).packCards));

        /// <summary>One of the player's heroes at random, common ones more often. 'except' = never this one (-1 = any). -1 when there is none.</summary>
        static int DrawHero(int except, bool withRoom)
        {
            int all = 0;
            for (int turn = 0; turn < 2; turn++)
            {
                int roll = turn == 0 ? 0 : UnityEngine.Random.Range(0, all);
                for (int i = 0; i < Champions.Count; i++)
                {
                    if (i == except || !Has(i) || (withRoom && Room(i) <= 0)) continue;
                    if (turn == 0) all += Rarities.Of(i).weight;
                    else if ((roll -= Rarities.Of(i).weight) < 0) return i;
                }
                if (all == 0) return -1;
            }
            return -1;
        }

        /// <summary>Cards a hero that is still locked can take until it has saved enough for SavedLevel.</summary>
        static int SavingRoom(int hero)
        {
            int need = 0;
            for (int l = 1; l < SavedLevel; l++) need += CardCost(hero, l);
            return Mathf.Max(0, need - Cards(hero));
        }

        /// <summary>One of the heroes the player doesn't have yet, common ones more often. -1 when none of them needs more cards.</summary>
        static int DrawLocked()
        {
            int all = 0, prize = Season.Hero; // the hero of the season only comes from the pass, and so do his cards
            for (int i = 0; i < Champions.Count; i++) if (Champions.Visible(i) && !_d.heroOwned[i] && i != prize && SavingRoom(i) > 0) all += Rarities.Of(i).weight;
            if (all == 0) return -1;
            int roll = UnityEngine.Random.Range(0, all);
            for (int i = 0; i < Champions.Count; i++)
                if (Champions.Visible(i) && !_d.heroOwned[i] && i != prize && SavingRoom(i) > 0 && (roll -= Rarities.Of(i).weight) < 0) return i;
            return -1;
        }

        static int LockedCardsInPack()
        {
            int roll = UnityEngine.Random.Range(0, 100);
            for (int n = 0; n < LockedCards.Length; n++) if ((roll -= LockedCards[n]) < 0) return n;
            return 0;
        }

        // ---- the tutorial: a new player tries a common hero in it and keeps that hero
        public static bool NeedsTutorial => !D.tutorialDone;
        public static void FinishTutorial(int hero)
        {
            if (D.tutorialDone) return;
            _d.tutorialDone = true;
            hero = Mathf.Clamp(hero, 0, Mathf.Max(0, Champions.Count - 1));
            _d.heroOwned[hero] = true;
            _d.heroCards[hero] += FirstCards;
            _d.focusHero = hero;
            Champions.Selected = hero;
            Save();
        }

        /// <summary>True once: a new player meets spikes for the first time.</summary>
        public static bool TakeTrapTip()
        {
            if (D.trapTip || _d.matches >= 3) return false;
            _d.trapTip = true;
            Save();
            return true;
        }

        public static float StatScale(int level) => 1f + StatPerLevel * (Mathf.Clamp(level, 1, MaxLevel) - 1);

        // ---- power: one number for how strong a hero is. All heroes start at 100; boost steps open at a power.
        public const int BasePower = 100, PowerPerLevel = 25;
        public static int PowerAt(int level) => BasePower + PowerPerLevel * (Mathf.Clamp(level, 1, MaxLevel) - 1);
        public static int Power(int hero) => PowerAt(Level(hero));

        // ---- boosts: what they are is in Boosts.cs, here is what the player picked
        public static Loadout LoadoutOf(int hero)
        {
            bool known = hero >= 0 && hero < D.heroPicks.Length;
            return new Loadout { level = Level(hero), picks = known ? _d.heroPicks[hero] : 0, boxes = known ? _d.heroBoxSet[hero] : 0 };
        }
        public static bool StepOpen(int hero, int step) => Level(hero) >= Boosts.Levels[step];

        /// <summary>Picks an option (1 or 2) on a step that is open. It can be changed at any time, for free.</summary>
        public static bool PickBoost(int hero, int step, int option)
        {
            if (!Owned(hero) || !StepOpen(hero, step) || Boosts.Single(Champions.Get(hero), step)) return false;
            _d.heroPicks[hero] = (_d.heroPicks[hero] & ~(3 << (step * 2))) | (Mathf.Clamp(option, 1, 2) << (step * 2));
            Save();
            return true;
        }

        /// <summary>The first open step of this hero where nothing is picked yet, or -1.</summary>
        public static int StepToPick(int hero)
        {
            if (!Owned(hero)) return -1;
            var with = LoadoutOf(hero);
            var def = Champions.Get(hero);
            for (int step = 0; step < Boosts.Steps; step++) if (StepOpen(hero, step) && Boosts.Chosen(def, with, step) == 0) return step;
            return -1;
        }

        /// <summary>The next upgrade of this hero opens a boost step, whether the player can pay for it yet or not.</summary>
        public static bool NextIsBoost(int hero) => Owned(hero) && Level(hero) < MaxLevel && Boosts.StepAt(Level(hero) + 1) >= 0;
        /// <summary>A power-up is one tap away: the next upgrade brings one and can be paid, or one is open and nothing is picked yet.</summary>
        public static bool BoostWaits(int hero) => (NextIsBoost(hero) && CanUpgrade(hero)) || StepToPick(hero) >= 0;
        /// <summary>For how many heroes that is so: the number on the HEROES button.</summary>
        public static int BoostsWaiting
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Champions.Count; i++) if (BoostWaits(i)) n++;
                return n;
            }
        }

        // ---- the bonus boxes: what may be in them is in BoxBonuses.cs, here is what the player picked
        /// <summary>Sets up the hero's three boxes. It can be changed at any time, for free.</summary>
        public static bool PickBoxes(int hero, int[] choices)
        {
            var with = LoadoutOf(hero);
            int code = BoxBonuses.Code(choices[0], choices[1], choices[2]);
            if (!Owned(hero) || code == 0) return false;
            foreach (int choice in choices) if (!BoxBonuses.IsOpen(choice, with)) return false;
            _d.heroBoxSet[hero] = code;
            Save();
            return true;
        }

        /// <summary>A bonus was opened for this hero's boxes and the player has not looked at it yet.</summary>
        public static bool BoxNews(int hero) => Owned(hero) && BoxBonuses.Open(Champions.Get(hero), LoadoutOf(hero)) > Mathf.Max(BoxBonuses.AtStart, _d.heroBoxSeen[hero]);
        public static void BoxLookedAt(int hero)
        {
            if (!BoxNews(hero)) return;
            _d.heroBoxSeen[hero] = BoxBonuses.Open(Champions.Get(hero), LoadoutOf(hero));
            Save();
        }

        public static bool EnoughCards(int hero) => Owned(hero) && Level(hero) < MaxLevel && Cards(hero) >= CardCost(hero, Level(hero));
        public static bool CanUpgrade(int hero) => EnoughCards(hero) && Coins >= CoinCost(Level(hero));

        public static bool Upgrade(int hero)
        {
            if (!CanUpgrade(hero)) return false;
            int level = Level(hero);
            D.heroCards[hero] -= CardCost(hero, level);
            _d.coins -= CoinCost(level);
            _d.heroLevel[hero] = level + 1;
            Save();
            return true;
        }

        /// <summary>Cards that can still be used (a hero at the top level needs none).</summary>
        static int Room(int hero)
        {
            int need = 0;
            for (int l = Level(hero); l < MaxLevel; l++) need += CardCost(hero, l);
            return Mathf.Max(0, need - Cards(hero));
        }

        /// <summary>Adds cards; whatever the hero can no longer use becomes coins. Returns the cards actually kept.</summary>
        static int AddCards(int hero, int count, ref int spareCoins)
        {
            int keep = Mathf.Min(count, Room(hero));
            _d.heroCards[hero] += keep;
            spareCoins += (count - keep) * SpareCardCoins;
            return keep;
        }

        // ---- single-tap chests. Persist consumption and both rewards in the same save.
        static readonly int[] ChestValues = { 25, 50, 90, 350 };
        public static int ChestCoins(RewardOpening.Tier tier) => ChestValues[(int)tier];
        public static int ChestCards(RewardOpening.Tier tier) => tier == RewardOpening.Tier.Legendary ? 6 : (int)tier + 1;
        public static int ChestCount(RewardOpening.Tier tier)
        {
            var data = D;
            if (data.chests == null || data.chests.Length < ChestValues.Length)
                Array.Resize(ref data.chests, ChestValues.Length);
            return data.chests[(int)tier];
        }

        public static void GrantChest(RewardOpening.Tier tier)
        {
            int count = ChestCount(tier);
            _d.chests[(int)tier] = count + 1;
            Save();
        }

        public static bool TryOpenChest(RewardOpening.Tier tier, out int coins, out int hero, out int cards)
        {
            coins = cards = 0;
            hero = -1;
            if (Champions.Count == 0 || ChestCount(tier) <= 0) return false;
            _d.chests[(int)tier]--;
            hero = Mathf.Max(0, DrawHero(-1, false));
            coins = ChestCoins(tier);
            cards = AddCards(hero, CardAmount(ChestCards(tier), hero), ref coins);
            _d.coins += coins;
            Save();
            return true;
        }

        // ---- packs
        public static int FocusHero
        {
            get => Owned(D.focusHero) ? _d.focusHero : FirstOwned;
            set { D.focusHero = value; Save(); }
        }

        /// <summary>
        /// Opens one pack or several at once. Returns the cards per hero in all of them together; 'coins' = the coins in them, and those
        /// for cards nobody can use any more.
        /// </summary>
        public static int[] OpenPacks(int focus, int count, out int coins)
        {
            coins = 0;
            var got = new int[Mathf.Max(1, Champions.Count)];
            count = Mathf.Min(count, D.packs);
            if (count <= 0) return got;
            focus = Owned(focus) ? focus : FirstOwned;
            for (int i = 0; i < count; i++) TakePack(focus, got, ref coins);
            _d.coins += coins;
            Save();
            return got;
        }

        /// <summary>
        /// What is in one pack. How many cards the chosen hero gets depends on its rarity. A few of the others are for heroes that
        /// are still locked (none to four, by chance): they wait there until the hero is unlocked. The rest goes to the
        /// player's other heroes, the common ones more often.
        /// </summary>
        static void TakePack(int focus, int[] got, ref int coins)
        {
            _d.packs--;
            coins += UnityEngine.Random.value < PackPileChance ? UnityEngine.Random.Range(PackPileFrom, PackPileTo + 1) : UnityEngine.Random.Range(PackCoinsFrom, PackCoinsTo + 1);
            int own = Rarities.Of(focus).packCards;
            got[focus] += AddCards(focus, own, ref coins);
            int locked = Mathf.Min(LockedCardsInPack(), PackCards - own);
            for (int i = own; i < PackCards; i++)
            {
                int hero = i < own + locked ? DrawLocked() : -1;
                if (hero < 0) hero = DrawHero(focus, true);
                if (hero < 0) hero = DrawHero(focus, false);
                if (hero < 0) hero = focus; // the only hero there is
                got[hero] += AddCards(hero, 1, ref coins);
            }
        }

        // ---- daily wins: the first wins of a day each pay something
        public const int DailyWinSteps = 5;
        /// <summary>Wins today that paid (0..DailyWinSteps).</summary>
        public static int DayWins => D.dayWins;
        public static void DailyWinReward(int step, out PassRewardKind kind, out int amount)
        {
            switch (step)
            {
                case 0: kind = PassRewardKind.Coins; amount = 20; break;
                case 1: kind = PassRewardKind.Cards; amount = CardAmount(2, FocusHero); break;
                case 2: kind = PassRewardKind.Gems; amount = 3; break;
                case 3: kind = PassRewardKind.Coins; amount = 40; break;
                default: kind = PassRewardKind.Pack; amount = 1; break;
            }
        }

        static void Give(PassRewardKind kind, int amount)
        {
            switch (kind)
            {
                case PassRewardKind.Coins: _d.coins += amount; break;
                case PassRewardKind.Gems: _d.gems += amount; break;
                case PassRewardKind.Pack: _d.packs += amount; break;
                case PassRewardKind.Skin: _d.passSkins += amount; break;
                case PassRewardKind.Xp: _d.xp += amount; _d.passXp += amount; break;
                case PassRewardKind.Hero:
                    if (amount >= 0 && amount < _d.heroOwned.Length) _d.heroOwned[amount] = true; // no cards with him, like with every unlocked hero
                    break;
                case PassRewardKind.Look:
                    var skin = Skins.Get(amount);
                    if (skin != null && !SkinOwned(skin)) AddSkin(skin);
                    break;
                default:
                    int spare = 0;
                    AddCards(FocusHero, amount, ref spare);
                    _d.coins += spare;
                    break;
            }
        }

        public static string RewardName(PassRewardKind kind, int amount)
        {
            switch (kind)
            {
                case PassRewardKind.Coins: return "+" + amount.ToString("N0") + " coins";
                case PassRewardKind.Gems: return "+" + amount + " gems";
                case PassRewardKind.Pack: return "+" + amount + (amount == 1 ? " pack" : " packs");
                case PassRewardKind.Xp: return "+" + amount + " XP";
                case PassRewardKind.Skin: return "+" + amount + " free hero skin" + (amount == 1 ? "" : "s");
                case PassRewardKind.Hero: return "New hero: " + Champions.Get(amount).displayName;
                case PassRewardKind.Look: var skin = Skins.Get(amount); return "New skin: " + (skin != null ? skin.displayName + " " : "") + Champions.Get(amount).displayName;
                default: return "+" + amount + " cards";
            }
        }

        // ---- matches
        /// <summary>
        /// From three wins in a row on (when the fire starts to burn) every win pays more XP: 5 for each win of the row, 50 at most.
        /// Only XP, no coins: coins buy levels, so they would make whoever wins anyway stronger and stronger. XP fills the season pass.
        /// </summary>
        public const int StreakXpPerWin = 5, StreakXpMost = 50;
        public static int StreakXp(int streak) => streak < PlayerRank.StreakShown ? 0 : Mathf.Min(StreakXpMost, streak * StreakXpPerWin);

        /// <summary>
        /// Books a finished match that counts (win or lose): coins, XP, pack progress, pass XP, the win streak, the daily win, the event's stars
        /// and quests. 'streak' = wins in a row with this one, if it is not the player's own (the simulation).
        /// </summary>
        public static MatchReward GrantMatch(bool won, MatchStats stats, bool crew, int hero, bool inEvent = false, int streak = -1)
        {
            var d = D;
            var r = new MatchReward { granted = true };
            r.coins = FinishCoins + (won ? WinCoins : 0);
            r.xp = r.passXp = FinishXp + (won ? WinXp : 0);
            if (streak < 0) streak = PlayerRank.Streak;
            int hot = won ? StreakXp(streak) : 0;   // it comes as a line of its own, on top of r.xp
            d.coins += r.coins;
            d.xp += r.xp + hot;
            int extras = PassExtras;
            d.passXp += r.passXp + hot;
            if (++d.packProgress >= PackEvery)
            {
                d.packProgress = 0;
                d.packs++;
                r.packsEarned++;
            }
            r.packProgress = d.packProgress;

            d.matches++;
            if (won) d.wins++;
            d.bestStreak = Mathf.Max(d.bestStreak, PlayerRank.Streak);
            var bonus = new System.Collections.Generic.List<RewardLine>();
            string goals = "";
            if (won && d.dayWins < DailyWinSteps)
            {
                DailyWinReward(d.dayWins, out var kind, out int amount);
                Give(kind, amount);
                d.dayWins++;
                goals += "Daily win " + d.dayWins + ": " + RewardName(kind, amount) + "\n";
                bonus.Add(new RewardLine { name = "DAILY WIN " + d.dayWins, kind = kind, amount = amount });
            }
            if (hot > 0) bonus.Add(new RewardLine { name = "WIN STREAK " + streak, kind = PassRewardKind.Xp, amount = hot });
            if (inEvent) bonus.Add(AddStars(won));
            extras = PassExtras - extras;
            if (extras > 0)
            {
                d.packs += extras;
                bonus.Add(new RewardLine { name = "SEASON BONUS", kind = PassRewardKind.Pack, amount = extras });
            }
            CountQuests(won, stats, crew, hero, bonus);
            r.goals = goals.TrimEnd('\n');
            r.bonus = bonus.ToArray();
            Save();
            return r;
        }

        /// <summary>
        /// Coins and XP of the Arena mode: so much for every round the player's team was in (a fight or a rest), and on top for its place
        /// (1 to 4). A round takes about as long as a duel, and a match five to nine of them, so it pays by its length (the user's wish,
        /// 25 Dec 2026; before it was 120 / 80 / 55 / 35 coins by place alone, whatever the length). A little less a minute than duels,
        /// which also bring trophies, quests and packs. The mode stands on its own: no trophies, no quests, no pack progress.
        /// </summary>
        public const int BrawlRoundCoins = 22, BrawlRoundXp = 25;
        static readonly int[] BrawlCoins = { 70, 40, 20, 0 }, BrawlXp = { 60, 35, 15, 0 };
        /// <summary>What a place is worth on top of the rounds.</summary>
        public static int BrawlPlaceCoins(int place) => BrawlCoins[Mathf.Clamp(place - 1, 0, 3)];

        public static MatchReward GrantBrawl(int place, int rounds)
        {
            var d = D;
            int i = Mathf.Clamp(place - 1, 0, 3);
            rounds = Mathf.Clamp(rounds, 1, 12);
            int coins = BrawlRoundCoins * rounds + BrawlCoins[i], xp = BrawlRoundXp * rounds + BrawlXp[i];
            var r = new MatchReward { granted = true, coins = coins, xp = xp, passXp = xp, packProgress = d.packProgress, bonus = new RewardLine[0], goals = "" };
            d.coins += r.coins;
            d.xp += r.xp;
            int extras = PassExtras;
            d.passXp += r.passXp;
            d.packs += Mathf.Max(0, PassExtras - extras);
            Save();
            return r;
        }

        // ---- shop
        public static int BundlesLeft => Mathf.Max(0, BundlesPerDay - D.bundlesBought);
        public static bool GiftReady => !D.giftTaken;

        /// <summary>
        /// The daily gifts get better for seven days, then they start again. Whoever misses a day goes on where he was: it is a reason
        /// to come back tomorrow, not a punishment.
        /// </summary>
        static readonly Prize[] Gifts = { Coin(25), Card(4), Coin(50), Gem(3), Coin(75), Gem(5), Pack(2) };
        public static int GiftDays => Gifts.Length;
        /// <summary>The gift that waits (0 = the first day), or tomorrow's once today's is taken.</summary>
        public static int GiftStep => D.giftStep % Gifts.Length;
        public static void GiftReward(int step, out PassRewardKind kind, out int amount)
        {
            var gift = Gifts[(step % Gifts.Length + Gifts.Length) % Gifts.Length];
            kind = gift.kind;
            amount = kind == PassRewardKind.Cards ? CardAmount(gift.amount, FocusHero) : gift.amount;
        }

        public static bool TakeGift()
        {
            if (!GiftReady) return false;
            GiftReward(GiftStep, out var kind, out int amount);
            _d.giftTaken = true;
            _d.giftStep = (GiftStep + 1) % Gifts.Length;
            Give(kind, amount);
            Save();
            return true;
        }

        public static bool NeedsCards(int hero) => Room(hero) > 0;
        public static int BundleAmount(int hero) => CardAmount(BundleCards, hero);
        public static int DealAmount => CardAmount(DealCards, DealHero);

        /// <summary>A known number of cards for one hero, for coins. A few a day.</summary>
        public static bool BuyBundle(int hero)
        {
            if (BundlesLeft <= 0 || D.coins < BundleCoins || Room(hero) <= 0) return false;
            int spare = 0;
            _d.coins -= BundleCoins;
            _d.bundlesBought++;
            AddCards(hero, BundleAmount(hero), ref spare);
            _d.coins += spare;
            Save();
            return true;
        }

        /// <summary>One hero pack a day is free (the user's wish, 26 Dec 2026). After that it costs gems, like before.</summary>
        public static bool FreePackReady => !D.packTaken;
        public static bool TakeFreePack()
        {
            if (!FreePackReady) return false;
            _d.packTaken = true;
            _d.packs++;
            Save();
            return true;
        }

        /// <summary>Something in the shop costs nothing right now.</summary>
        public static bool ShopHasFree => GiftReady || FreePackReady;

        /// <summary>Packs for gems: one, or three a little cheaper.</summary>
        public const int PackTrio = 3, PackTrioGems = 80;
        public static bool BuyPacks(int count, int gems)
        {
            if (D.gems < gems) return false;
            _d.gems -= gems;
            _d.packs += count;
            Save();
            return true;
        }

        /// <summary>Coins for gems, small to large.</summary>
        public static readonly int[] CoinPiles = { CoinPile, 1300, 3000 }, CoinPilePrices = { CoinPileGems, 95, 200 };
        public static bool BuyCoins(int size)
        {
            if (D.gems < CoinPilePrices[size]) return false;
            _d.gems -= CoinPilePrices[size];
            _d.coins += CoinPiles[size];
            Save();
            return true;
        }

        /// <summary>The deal of the day: a bigger stack of cards for a hero that changes every day. Once a day.</summary>
        public const int DealCards = 12, DealCoins = 180;
        public static int DealHero
        {
            get
            {
                // one of your heroes, but not the one you play: their cards are the bundle beside it
                return HeroOfDay(DateTime.Now.DayOfYear, Champions.Selected);
            }
        }
        /// <summary>One of the player's heroes, another one every day; not 'except' unless it is the only one.</summary>
        static int HeroOfDay(int day, int except)
        {
            int n = Mathf.Max(1, Champions.Count);
            for (int i = 0; i < n; i++)
            {
                int hero = (day + i) % n;
                if (hero != except && Has(hero)) return hero;
            }
            return except;
        }

        public static bool DealOpen => !D.dealTaken && Room(DealHero) > 0;
        public static bool BuyDeal()
        {
            if (!DealOpen || D.coins < DealCoins) return false;
            int spare = 0;
            _d.coins -= DealCoins;
            _d.dealTaken = true;
            AddCards(DealHero, DealAmount, ref spare);
            _d.coins += spare;
            Save();
            return true;
        }

        // ---- the starter pack, for real money once there is a store. Everything here is a placeholder to tune.
        // Its hero is Prism: Blaze is the prize of the season pass, so he can't be bought.
        public const int StarterCoins = 500, StarterGems = 50, StarterPacks = 3, StarterCards = 20, StarterHero = 3;
        public static bool StarterOwned => D.starterOwned;
        /// <summary>Call this once the store has confirmed the purchase.</summary>
        public static void GrantStarter()
        {
            if (D.starterOwned) return;
            int spare = 0;
            _d.starterOwned = true;
            _d.coins += StarterCoins;
            _d.gems += StarterGems;
            _d.packs += StarterPacks;
            // the hero itself, or cards for players who have it already
            if (!Owned(StarterHero)) _d.heroOwned[StarterHero] = true;
            else AddCards(StarterHero, CardAmount(StarterCards, StarterHero), ref spare);
            _d.coins += spare;
            Save();
        }

        // ---- rank rewards: one at every milestone, counted by the most trophies ever, so losing never takes one away
        public struct Milestone
        {
            public int trophies;
            public PassRewardKind kind;
            public int amount;
            public Milestone(int trophies, PassRewardKind kind, int amount)
            {
                this.trophies = trophies;
                this.kind = kind;
                this.amount = amount;
            }
        }

        /// <summary>In order. The start of every league (150, 400, 800, 1300, 2000) has a big one.</summary>
        public static readonly Milestone[] Road =
        {
            new Milestone(50, PassRewardKind.Coins, 50),
            new Milestone(100, PassRewardKind.Cards, 5),
            new Milestone(150, PassRewardKind.Pack, 1),
            new Milestone(200, PassRewardKind.Coins, 75),
            new Milestone(260, PassRewardKind.Gems, 5),
            new Milestone(330, PassRewardKind.Cards, 8),
            new Milestone(400, PassRewardKind.Pack, 2),
            new Milestone(500, PassRewardKind.Coins, 150),
            new Milestone(600, PassRewardKind.Gems, 10),
            new Milestone(700, PassRewardKind.Cards, 12),
            new Milestone(800, PassRewardKind.Pack, 3),
            new Milestone(950, PassRewardKind.Coins, 250),
            new Milestone(1100, PassRewardKind.Gems, 15),
            new Milestone(1300, PassRewardKind.Pack, 4),
            new Milestone(1500, PassRewardKind.Cards, 20),
            new Milestone(1750, PassRewardKind.Gems, 25),
            new Milestone(2000, PassRewardKind.Pack, 5),
        };

        /// <summary>The next milestone for this many trophies (-1 when all are reached), and the range its bar covers.</summary>
        public static int RoadStep(int trophies, out int from, out int to)
        {
            from = 0;
            for (int i = 0; i < Road.Length; i++)
            {
                to = Road[i].trophies;
                if (trophies < to) return i;
                from = to;
            }
            to = from;
            return -1;
        }

        /// <summary>A milestone with its cards counted for the hero you play.</summary>
        public static Milestone RoadAt(int index)
        {
            var step = Road[index];
            if (step.kind == PassRewardKind.Cards) step.amount = CardAmount(step.amount, FocusHero);
            return step;
        }

        public static bool RoadTaken(int index) => (D.roadTaken >> index & 1) == 1;
        public static bool RoadReady(int index) => index >= 0 && index < Road.Length && PlayerRank.Best >= Road[index].trophies && !RoadTaken(index);
        public static int RoadToClaim
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Road.Length; i++) if (RoadReady(i)) n++;
                return n;
            }
        }

        public static bool ClaimRoad(int index)
        {
            if (!RoadReady(index)) return false;
            var step = RoadAt(index);
            Give(step.kind, step.amount);
            _d.roadTaken |= 1 << index;
            Save();
            return true;
        }
    }
}
