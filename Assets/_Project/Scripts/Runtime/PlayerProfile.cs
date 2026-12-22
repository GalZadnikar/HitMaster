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
        /// <summary>What came on top of the match: daily goals and wins, one line each.</summary>
        public RewardLine[] bonus;
        /// <summary>Goals this match completed, ready to show ("Finish 2 duels: +1 pack").</summary>
        public string goals;
    }

    public struct RewardLine
    {
        public string name;
        public PassRewardKind kind;
        public int amount;
    }

    public enum PassRewardKind
    {
        Coins, Gems, Pack, Cards,
        /// <summary>A hero skin. Counted for now, handed out once there are skins.</summary>
        Skin,
    }

    /// <summary>What a hero gains on the way up. Each one is switched on at a hero level (shown as POWER).</summary>
    public enum BoostKind { Ulti, QuickHands, LightFeet, Supercharge }

    public struct Boost
    {
        public BoostKind kind;
        public int level;
        public string name, text;
    }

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
            public int dayFinishes, dayHits, weekFinishes, bundlesBought, dayWins;
            public bool dayFinishPaid, dayHitsPaid, weekPaid, giftTaken;
            public int passXp, passClaimed, passFree, passPaid, passSkins, roadTaken;
            public bool premium;
            public string flag = "";
            /// <summary>Hero whose picture the player shows (-1 = the one they play).</summary>
            public int avatar = -1;
            public int matches, wins, bestStreak;
            public bool dealTaken, starterOwned;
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
                _d.dayFinishes = _d.dayHits = _d.bundlesBought = _d.dayWins = 0;
                _d.dayFinishPaid = _d.dayHitsPaid = _d.giftTaken = _d.dealTaken = false;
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
        public static int AvatarHero => D.avatar >= 0 && D.avatar < Champions.Count ? D.avatar : Champions.Selected;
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
        /// <summary>Cards for the step from this level to the next (0 at the top level).</summary>
        public static int CardCost(int level) => level >= 1 && level < MaxLevel ? CardCosts[level - 1] : 0;
        public static int CoinCost(int level) => CardCost(level) * CoinsPerCard;
        public static float StatScale(int level) => 1f + StatPerLevel * (Mathf.Clamp(level, 1, MaxLevel) - 1);
        public static bool HasUlti(int hero) => Level(hero) >= UltiLevel;

        // ---- power: one number for how strong a hero is. All heroes start at 100; boosts unlock at a power.
        public const int BasePower = 100, PowerPerLevel = 25;
        public static int PowerAt(int level) => BasePower + PowerPerLevel * (Mathf.Clamp(level, 1, MaxLevel) - 1);
        public static int Power(int hero) => PowerAt(Level(hero));

        public const float QuickHandsReload = 0.9f, LightFeetSpeed = 1.06f, SuperchargeNeed = 0.8f;
        public static readonly Boost[] Boosts =
        {
            new Boost { kind = BoostKind.Ulti, level = UltiLevel, name = "ULTI", text = "Land hits to charge it, then throw one huge shot." },
            new Boost { kind = BoostKind.QuickHands, level = 4, name = "QUICK HANDS", text = "Ammo reloads 10% faster." },
            new Boost { kind = BoostKind.LightFeet, level = 6, name = "LIGHT FEET", text = "Runs 6% faster." },
            new Boost { kind = BoostKind.Supercharge, level = 8, name = "SUPERCHARGE", text = "The ulti needs 20% less damage to charge." },
        };
        public static bool HasBoost(int level, BoostKind kind)
        {
            foreach (var b in Boosts) if (b.kind == kind) return level >= b.level;
            return false;
        }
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

        // ---- daily wins: the first wins of a day each pay something
        public const int DailyWinSteps = 5;
        /// <summary>Wins today that paid (0..DailyWinSteps).</summary>
        public static int DayWins => D.dayWins;
        public static void DailyWinReward(int step, out PassRewardKind kind, out int amount)
        {
            switch (step)
            {
                case 0: kind = PassRewardKind.Coins; amount = 20; break;
                case 1: kind = PassRewardKind.Cards; amount = 2; break;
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
                default:
                    int spare = 0;
                    AddCards(FocusHero, amount, ref spare);
                    _d.coins += spare;
                    break;
            }
        }

        public static string RewardName(PassRewardKind kind, int amount) => "+" + amount + " " + (kind == PassRewardKind.Coins ? "coins"
            : kind == PassRewardKind.Gems ? "gems" : kind == PassRewardKind.Pack ? (amount == 1 ? "pack" : "packs") : kind == PassRewardKind.Skin ? "hero skin" : "cards");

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

            d.matches++;
            if (won) d.wins++;
            d.bestStreak = Mathf.Max(d.bestStreak, PlayerRank.Streak);
            var bonus = new System.Collections.Generic.List<RewardLine>();
            d.dayFinishes++;
            d.weekFinishes++;
            d.dayHits += Mathf.Max(0, hits);
            string goals = "";
            if (!d.dayFinishPaid && d.dayFinishes >= DailyFinishGoal)
            {
                d.dayFinishPaid = true;
                d.packs++;
                goals += "Daily goal: +1 pack\n";
                bonus.Add(new RewardLine { name = "DAILY GOAL", kind = PassRewardKind.Pack, amount = 1 });
            }
            if (!d.dayHitsPaid && d.dayHits >= DailyHitGoal)
            {
                d.dayHitsPaid = true;
                d.coins += DailyHitCoins;
                goals += "Daily goal: +" + DailyHitCoins + " coins\n";
                bonus.Add(new RewardLine { name = "DAILY GOAL", kind = PassRewardKind.Coins, amount = DailyHitCoins });
            }
            if (!d.weekPaid && d.weekFinishes >= WeeklyFinishGoal)
            {
                d.weekPaid = true;
                d.packs += WeeklyPacks;
                goals += "Weekly goal: +" + WeeklyPacks + " packs\n";
                bonus.Add(new RewardLine { name = "WEEKLY GOAL", kind = PassRewardKind.Pack, amount = WeeklyPacks });
            }
            if (won && d.dayWins < DailyWinSteps)
            {
                DailyWinReward(d.dayWins, out var kind, out int amount);
                Give(kind, amount);
                d.dayWins++;
                goals += "Daily win " + d.dayWins + ": " + RewardName(kind, amount) + "\n";
                bonus.Add(new RewardLine { name = "DAILY WIN " + d.dayWins, kind = kind, amount = amount });
            }
            r.goals = goals.TrimEnd('\n');
            r.bonus = bonus.ToArray();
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

        public static bool NeedsCards(int hero) => Room(hero) > 0;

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
                // never the hero you play: their cards are the bundle beside it
                int count = Mathf.Max(1, Champions.Count), hero = DateTime.Now.DayOfYear % count;
                return hero == Champions.Selected ? (hero + 1) % count : hero;
            }
        }
        public static bool DealOpen => !D.dealTaken && Room(DealHero) > 0;
        public static bool BuyDeal()
        {
            if (!DealOpen || D.coins < DealCoins) return false;
            int spare = 0;
            _d.coins -= DealCoins;
            _d.dealTaken = true;
            AddCards(DealHero, DealCards, ref spare);
            _d.coins += spare;
            Save();
            return true;
        }

        // ---- the starter pack, for real money once there is a store. Everything here is a placeholder to tune.
        public const int StarterCoins = 500, StarterGems = 50, StarterPacks = 3, StarterCards = 20, StarterHero = 1;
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
            AddCards(StarterHero, StarterCards, ref spare);
            _d.coins += spare;
            Save();
        }

        // ---- rank pass (a season track filled by playing; rewards are claimed by hand)
        public static int PassXp => D.passXp;
        /// <summary>Tiers reached so far (0..PassTiers).</summary>
        public static int PassTier => Mathf.Min(PassTiers, D.passXp / PassXpPerTier);
        public static float PassProgress01 => PassTier >= PassTiers ? 1f : D.passXp % PassXpPerTier / (float)PassXpPerTier;

        // Two columns: everyone gets the free rewards, the premium ones need the pass. Each tier is claimed on its own.
        /// <summary>The player owns this season's premium pass.</summary>
        public static bool PremiumPass => D.premium;

        /// <summary>
        /// Call this once the store has confirmed the purchase of the premium pass. Rewards of tiers already reached
        /// can be claimed right away.
        /// </summary>
        public static void UnlockPremium(bool owned = true)
        {
            D.premium = owned;
            Save();
        }

        static int FreeTaken
        {
            get
            {
                // older saves only counted how many were claimed, in order
                if (D.passClaimed > 0)
                {
                    _d.passFree |= (1 << _d.passClaimed) - 1;
                    _d.passClaimed = 0;
                }
                return _d.passFree;
            }
        }

        public static bool PassTaken(int tier, bool premium) => ((premium ? D.passPaid : FreeTaken) >> (tier - 1) & 1) == 1;
        public static bool PassReady(int tier, bool premium) => tier >= 1 && tier <= PassTier && (!premium || PremiumPass) && !PassTaken(tier, premium);

        /// <summary>Rewards waiting to be claimed.</summary>
        public static int PassToClaim
        {
            get
            {
                int n = 0;
                for (int t = 1; t <= PassTier; t++) n += (PassReady(t, false) ? 1 : 0) + (PassReady(t, true) ? 1 : 0);
                return n;
            }
        }

        /// <summary>The reward of a tier (1..PassTiers) in the free or the premium column.</summary>
        public static void PassReward(int tier, bool premium, out PassRewardKind kind, out int amount)
        {
            if (premium)
            {
                if (tier % 6 == 0) { kind = PassRewardKind.Skin; amount = 1; }
                else if (tier % 6 == 1) { kind = PassRewardKind.Gems; amount = 20 + tier; }
                else if (tier % 6 == 2) { kind = PassRewardKind.Coins; amount = 200 + 25 * tier; }
                else if (tier % 6 == 3) { kind = PassRewardKind.Cards; amount = 15; }
                else if (tier % 6 == 4) { kind = PassRewardKind.Pack; amount = 2; }
                else { kind = PassRewardKind.Coins; amount = 300 + 25 * tier; }
                return;
            }
            if (tier % 4 == 0) { kind = PassRewardKind.Pack; amount = 1; }
            else if (tier % 4 == 2) { kind = PassRewardKind.Gems; amount = 10; }
            else if (tier % 4 == 3) { kind = PassRewardKind.Cards; amount = 5; }
            else { kind = PassRewardKind.Coins; amount = 60 + 10 * tier; }
        }

        /// <summary>Collects one reward. Cards go to the focus hero. False when it is not ready.</summary>
        public static bool ClaimPass(int tier, bool premium, out PassRewardKind kind, out int amount)
        {
            PassReward(tier, premium, out kind, out amount);
            if (!PassReady(tier, premium)) return false;
            Give(kind, amount);
            if (premium) _d.passPaid |= 1 << (tier - 1);
            else _d.passFree |= 1 << (tier - 1);
            Save();
            return true;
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
            Give(Road[index].kind, Road[index].amount);
            _d.roadTaken |= 1 << index;
            Save();
            return true;
        }
    }
}
