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
        /// <summary>Goals this match completed, ready to show ("Finish 2 duels: +1 pack").</summary>
        public string goals;
    }

    public enum PassRewardKind { Coins, Gems, Pack, Cards }

    /// <summary>
    /// Everything the player owns and has done outside a match: coins, gems, hero cards and levels, packs,
    /// daily and weekly goals, the shop's daily stock and the rank pass. Trophies live in PlayerRank.
    /// Kept on this device (PlayerPrefs, one JSON) until there are accounts and a server to hold it,
    /// so every number here is a playtest value and can be changed freely.
    /// Rewards come from the same matches that count for rank: for now, matches against bots.
    /// </summary>
    public static class PlayerProfile
    {
        [Serializable]
        class Data
        {
            public string name = "PLAYER";
            public int coins = 100, gems = 20, xp, packs, packProgress, focusHero;
            public int[] chests = new int[4];
            public int[] heroLevel = new int[0], heroCards = new int[0];
            public string day = "", week = "";
            public int dayFinishes, dayHits, weekFinishes, bundlesBought;
            public bool dayFinishPaid, dayHitsPaid, weekPaid, giftTaken;
            public int passXp, passClaimed;
        }

        // ---- tuning
        public const int MaxLevel = 10;
        /// <summary>Hero level at which the ulti button appears.</summary>
        public const int UltiLevel = 2;
        /// <summary>Health and damage gained per hero level (share of the level 1 value).</summary>
        public const float StatPerLevel = 0.02f;
        static readonly int[] CardCosts = { 5, 10, 15, 20, 30, 40, 60, 80, 100 };
        public const int CoinsPerCard = 10;
        public const int FinishCoins = 30, WinCoins = 15, FinishXp = 40, WinXp = 20;
        public const int PackEvery = 3, PackFocusCards = 6, PackRandomCards = 4, SpareCardCoins = 10;
        public const int DailyFinishGoal = 2, DailyHitGoal = 8, DailyHitCoins = 50, WeeklyFinishGoal = 10, WeeklyPacks = 2;
        public const int BundleCards = 5, BundleCoins = 100, BundlesPerDay = 2, GiftCoins = 25;
        public const int PackGems = 30, CoinPileGems = 40, CoinPile = 500;
        public const int XpPerLevel = 250, PassXpPerTier = 100, PassTiers = 12;

        const string Key = "hm.profile";
        static Data _d;
        public static event Action Changed;

        static Data D
        {
            get
            {
                if (_d == null)
                {
                    string json = PlayerPrefs.GetString(Key, "");
                    _d = string.IsNullOrEmpty(json) ? new Data() : JsonUtility.FromJson<Data>(json) ?? new Data();
                    if (string.IsNullOrEmpty(json)) _d.heroCards = new[] { CardCosts[0] }; // a new player can make the first upgrade at once
                }
                int n = Mathf.Max(1, Champions.Count);
                if (_d.heroLevel.Length < n) Array.Resize(ref _d.heroLevel, n);
                if (_d.heroCards.Length < n) Array.Resize(ref _d.heroCards, n);
                for (int i = 0; i < n; i++) _d.heroLevel[i] = Mathf.Clamp(_d.heroLevel[i], 1, MaxLevel);
                Roll();
                return _d;
            }
        }

        static void Save()
        {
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

        // ---- days and weeks (local time)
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
            if (_d.day != Today)
            {
                _d.day = Today;
                _d.dayFinishes = _d.dayHits = _d.bundlesBought = 0;
                _d.dayFinishPaid = _d.dayHitsPaid = _d.giftTaken = false;
            }
            if (_d.week != ThisWeek)
            {
                _d.week = ThisWeek;
                _d.weekFinishes = 0;
                _d.weekPaid = false;
            }
        }

        public static TimeSpan UntilTomorrow => DateTime.Now.Date.AddDays(1) - DateTime.Now;
        public static int DaysLeftThisWeek => 7 - ((int)DateTime.Now.DayOfWeek + 6) % 7;

        // ---- wallet and account
        public static string Name => D.name;
        public static int Coins => D.coins;
        public static int Gems => D.gems;
        public static int Packs => D.packs;
        public static int PackProgress => D.packProgress;
        public static int AccountLevel => 1 + D.xp / XpPerLevel;
        public static float AccountProgress01 => D.xp % XpPerLevel / (float)XpPerLevel;

        // ---- heroes
        public static int Level(int hero) => hero >= 0 && hero < D.heroLevel.Length ? D.heroLevel[hero] : 1;
        public static int Cards(int hero) => hero >= 0 && hero < D.heroCards.Length ? D.heroCards[hero] : 0;
        /// <summary>Cards for the step from this level to the next (0 at the top level).</summary>
        public static int CardCost(int level) => level >= 1 && level < MaxLevel ? CardCosts[level - 1] : 0;
        public static int CoinCost(int level) => CardCost(level) * CoinsPerCard;
        public static float StatScale(int level) => 1f + StatPerLevel * (Mathf.Clamp(level, 1, MaxLevel) - 1);
        public static bool HasUlti(int hero) => Level(hero) >= UltiLevel;
        public static bool EnoughCards(int hero) => Level(hero) < MaxLevel && Cards(hero) >= CardCost(Level(hero));
        public static bool CanUpgrade(int hero) => EnoughCards(hero) && Coins >= CoinCost(Level(hero));
        public static bool AnyUpgrade()
        {
            for (int i = 0; i < Champions.Count; i++)
                if (CanUpgrade(i)) return true;
            return false;
        }

        public static bool Upgrade(int hero)
        {
            if (!CanUpgrade(hero)) return false;
            int level = Level(hero);
            D.heroCards[hero] -= CardCost(level);
            _d.coins -= CoinCost(level);
            _d.heroLevel[hero] = level + 1;
            Save();
            return true;
        }

        /// <summary>Cards that can still be used (a hero at the top level needs none).</summary>
        static int Room(int hero)
        {
            int need = 0;
            for (int l = Level(hero); l < MaxLevel; l++) need += CardCost(l);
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
            hero = UnityEngine.Random.Range(0, Champions.Count);
            coins = ChestCoins(tier);
            cards = AddCards(hero, ChestCards(tier), ref coins);
            _d.coins += coins;
            Save();
            return true;
        }

        // ---- packs
        public static int FocusHero
        {
            get => Mathf.Clamp(D.focusHero, 0, Mathf.Max(0, Champions.Count - 1));
            set { D.focusHero = value; Save(); }
        }

        /// <summary>Opens one pack: most cards go to the chosen hero, the rest to random heroes. Returns cards per hero.</summary>
        public static int[] OpenPack(int focus, out int spareCoins)
        {
            spareCoins = 0;
            int n = Mathf.Max(1, Champions.Count);
            var got = new int[n];
            if (D.packs <= 0) return got;
            _d.packs--;
            focus = Mathf.Clamp(focus, 0, n - 1);
            got[focus] += AddCards(focus, PackFocusCards, ref spareCoins);
            for (int i = 0; i < PackRandomCards; i++)
            {
                int hero = UnityEngine.Random.Range(0, n);
                got[hero] += AddCards(hero, 1, ref spareCoins);
            }
            _d.coins += spareCoins;
            Save();
            return got;
        }

        // ---- matches and goals
        public static int DayFinishes => D.dayFinishes;
        public static int DayHits => D.dayHits;
        public static int WeekFinishes => D.weekFinishes;
        public static bool DayFinishPaid => D.dayFinishPaid;
        public static bool DayHitsPaid => D.dayHitsPaid;
        public static bool WeekPaid => D.weekPaid;

        /// <summary>Books a finished match that counts (win or lose): coins, XP, pack progress, goals and pass XP.</summary>
        public static MatchReward GrantMatch(bool won, int hits)
        {
            var d = D;
            var r = new MatchReward { granted = true };
            r.coins = FinishCoins + (won ? WinCoins : 0);
            r.xp = r.passXp = FinishXp + (won ? WinXp : 0);
            d.coins += r.coins;
            d.xp += r.xp;
            d.passXp = Mathf.Min(d.passXp + r.passXp, PassTiers * PassXpPerTier);
            if (++d.packProgress >= PackEvery)
            {
                d.packProgress = 0;
                d.packs++;
                r.packsEarned++;
            }
            r.packProgress = d.packProgress;

            d.dayFinishes++;
            d.weekFinishes++;
            d.dayHits += Mathf.Max(0, hits);
            string goals = "";
            if (!d.dayFinishPaid && d.dayFinishes >= DailyFinishGoal)
            {
                d.dayFinishPaid = true;
                d.packs++;
                goals += "Daily goal: +1 pack\n";
            }
            if (!d.dayHitsPaid && d.dayHits >= DailyHitGoal)
            {
                d.dayHitsPaid = true;
                d.coins += DailyHitCoins;
                goals += "Daily goal: +" + DailyHitCoins + " coins\n";
            }
            if (!d.weekPaid && d.weekFinishes >= WeeklyFinishGoal)
            {
                d.weekPaid = true;
                d.packs += WeeklyPacks;
                goals += "Weekly goal: +" + WeeklyPacks + " packs\n";
            }
            r.goals = goals.TrimEnd('\n');
            Save();
            return r;
        }

        // ---- shop
        public static int BundlesLeft => Mathf.Max(0, BundlesPerDay - D.bundlesBought);
        public static bool GiftReady => !D.giftTaken;

        public static bool TakeGift()
        {
            if (!GiftReady) return false;
            _d.giftTaken = true;
            _d.coins += GiftCoins;
            Save();
            return true;
        }

        /// <summary>A known number of cards for one hero, for coins. A few a day.</summary>
        public static bool BuyBundle(int hero)
        {
            if (BundlesLeft <= 0 || D.coins < BundleCoins || Room(hero) <= 0) return false;
            int spare = 0;
            _d.coins -= BundleCoins;
            _d.bundlesBought++;
            AddCards(hero, BundleCards, ref spare);
            _d.coins += spare;
            Save();
            return true;
        }

        public static bool BuyPack()
        {
            if (D.gems < PackGems) return false;
            _d.gems -= PackGems;
            _d.packs++;
            Save();
            return true;
        }

        public static bool BuyCoins()
        {
            if (D.gems < CoinPileGems) return false;
            _d.gems -= CoinPileGems;
            _d.coins += CoinPile;
            Save();
            return true;
        }

        // ---- rank pass (a season track filled by playing; rewards are claimed by hand)
        public static int PassXp => D.passXp;
        /// <summary>Tiers reached so far (0..PassTiers).</summary>
        public static int PassTier => Mathf.Min(PassTiers, D.passXp / PassXpPerTier);
        public static float PassProgress01 => PassTier >= PassTiers ? 1f : D.passXp % PassXpPerTier / (float)PassXpPerTier;
        /// <summary>Tiers whose free reward was collected (they are claimed in order).</summary>
        public static int PassClaimed => D.passClaimed;
        public static int PassToClaim => Mathf.Max(0, PassTier - D.passClaimed);

        /// <summary>The free reward of a tier (1..PassTiers).</summary>
        public static void PassReward(int tier, out PassRewardKind kind, out int amount)
        {
            if (tier % 4 == 0) { kind = PassRewardKind.Pack; amount = 1; }
            else if (tier % 4 == 2) { kind = PassRewardKind.Gems; amount = 10; }
            else if (tier % 4 == 3) { kind = PassRewardKind.Cards; amount = 5; }
            else { kind = PassRewardKind.Coins; amount = 60 + 10 * tier; }
        }

        /// <summary>Collects the next unclaimed tier. Cards go to the focus hero. False when there is nothing to collect.</summary>
        public static bool ClaimPass(out PassRewardKind kind, out int amount)
        {
            kind = PassRewardKind.Coins;
            amount = 0;
            if (PassToClaim <= 0) return false;
            int tier = _d.passClaimed + 1;
            PassReward(tier, out kind, out amount);
            switch (kind)
            {
                case PassRewardKind.Coins: _d.coins += amount; break;
                case PassRewardKind.Gems: _d.gems += amount; break;
                case PassRewardKind.Pack: _d.packs += amount; break;
                default:
                    int spare = 0;
                    AddCards(FocusHero, amount, ref spare);
                    _d.coins += spare;
                    break;
            }
            _d.passClaimed = tier;
            Save();
            return true;
        }
    }
}
