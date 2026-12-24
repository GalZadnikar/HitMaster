using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The season pass: 30 tiers that are filled by playing. Everyone gets the left column, the premium pass opens the right one.
    // Rewards are claimed by hand. It is meant to last the whole month: about six duels a day, see TierXp.
    public static partial class PlayerProfile
    {
        public const int PassTiers = 30;

        /// <summary>
        /// Season XP for each step. A finished duel gives 40, a won one 60, so 50 on average: 180 duels for all of it.
        /// The first tiers come quickly (every third duel), the last ones take a day and a half each.
        /// </summary>
        static int TierXp(int tier) => tier <= 5 ? 150 : tier <= 15 ? 250 : tier <= 25 ? 350 : 450;

        /// <summary>For players who have the prize hero already.</summary>
        const int HeroInstead = 2000;

        struct Prize
        {
            public PassRewardKind kind;
            public int amount;
            public Prize(PassRewardKind kind, int amount) { this.kind = kind; this.amount = amount; }
        }
        static Prize Coin(int n) => new Prize(PassRewardKind.Coins, n);
        static Prize Gem(int n) => new Prize(PassRewardKind.Gems, n);
        static Prize Pack(int n) => new Prize(PassRewardKind.Pack, n);
        static Prize Card(int n) => new Prize(PassRewardKind.Cards, n);
        /// <summary>-1: the hero or the skin of this season (see Season).</summary>
        static Prize Star(PassRewardKind kind) => new Prize(kind, -1);

        // Every fifth tier is a good one, and it gets better towards the end. Both columns together with their best prize last.
        static readonly Prize[] FreeTrack =
        {
            Coin(50), Card(5), Pack(1), Coin(100), Pack(2),
            Coin(100), Card(5), Gem(5), Coin(125), Gem(15),
            Card(6), Pack(1), Coin(150), Card(6), Pack(3),
            Coin(150), Gem(5), Card(8), Pack(1), Coin(500),
            Card(8), Gem(5), Coin(200), Pack(1), Pack(4),
            Coin(250), Card(10), Gem(15), Pack(2), Star(PassRewardKind.Hero),
        };
        static readonly Prize[] PremiumTrack =
        {
            Star(PassRewardKind.Look), Coin(200), Pack(2), Card(10), Gem(40),
            Coin(250), Pack(2), Card(10), Gem(20), Coin(800),
            Pack(2), Card(12), Coin(300), Gem(25), new Prize(PassRewardKind.Skin, 1),
            Coin(350), Pack(2), Card(14), Gem(25), Pack(6),
            Coin(400), Card(15), Gem(30), Pack(3), Gem(100),
            Coin(500), Card(20), Pack(4), Coin(1000), Star(PassRewardKind.Look),
        };

        // ---- how far the player is

        /// <summary>Season XP needed from the start to reach this tier.</summary>
        public static int PassXpAt(int tier)
        {
            int sum = 0;
            for (int t = 1; t <= Mathf.Min(tier, PassTiers); t++) sum += TierXp(t);
            return sum;
        }

        static int TierAt(int xp)
        {
            int tier = 0;
            while (tier < PassTiers && xp >= TierXp(tier + 1)) xp -= TierXp(++tier);
            return tier;
        }

        /// <summary>After the last tier the season goes on: a pack for every this many XP (17 to 25 duels).</summary>
        public const int PassExtraXp = 1000;
        /// <summary>Packs earned that way so far this season.</summary>
        static int PassExtras => Mathf.Max(0, D.passXp - PassXpAt(PassTiers)) / PassExtraXp;
        public static bool PassDone => PassTier >= PassTiers;

        public static int PassXp => D.passXp;
        /// <summary>Tiers reached so far (0..PassTiers).</summary>
        public static int PassTier => TierAt(D.passXp);
        /// <summary>XP inside the running tier, and what it needs.</summary>
        public static int PassHave => PassDone ? (_d.passXp - PassXpAt(PassTiers)) % PassExtraXp : D.passXp - PassXpAt(PassTier);
        public static int PassNeed => PassDone ? PassExtraXp : TierXp(PassTier + 1);
        public static float PassProgress01 => PassHave / (float)PassNeed;

        /// <summary>The player owns this season's premium pass.</summary>
        public static bool PremiumPass => D.premium;

        /// <summary>
        /// Call this once the store has confirmed the purchase of the premium pass. Rewards of tiers already reached
        /// can be claimed right away. It lasts for the running season.
        /// </summary>
        public static void UnlockPremium(bool owned = true)
        {
            D.premium = owned;
            Save();
        }

        // ---- the rewards

        public static bool PassTaken(int tier, bool premium) => ((premium ? D.passPaid : D.passFree) >> (tier - 1) & 1) == 1;
        public static bool PassReady(int tier, bool premium) => tier >= 1 && tier <= PassTier && (!premium || PremiumPass) && !PassTaken(tier, premium);

        /// <summary>Rewards waiting to be claimed.</summary>
        public static int PassToClaim
        {
            get
            {
                int n = 0;
                for (int t = PassTier; t >= 1; t--) n += (PassReady(t, false) ? 1 : 0) + (PassReady(t, true) ? 1 : 0);
                return n;
            }
        }

        /// <summary>
        /// The reward of a tier (1..PassTiers) in the free or the premium column. Cards: as many as the hero you play gets.
        /// A prize the player has from somewhere else becomes coins or gems.
        /// </summary>
        public static void PassReward(int tier, bool premium, out PassRewardKind kind, out int amount) => PassReward(Season.Number, tier, premium, PassTaken(tier, premium), out kind, out amount);

        /// <summary>The hero or the skin (as a look) that belongs to this tier, whether the player has it already or not. -1 = the tier has none.</summary>
        public static int PassStar(int tier, bool premium)
        {
            var kind = (premium ? PremiumTrack : FreeTrack)[Mathf.Clamp(tier, 1, PassTiers) - 1].kind;
            return kind == PassRewardKind.Hero ? Season.Hero : kind == PassRewardKind.Look ? Season.SkinOf(Season.Number, tier == PassTiers) : -1;
        }

        static void PassReward(int season, int tier, bool premium, bool taken, out PassRewardKind kind, out int amount)
        {
            var prize = (premium ? PremiumTrack : FreeTrack)[Mathf.Clamp(tier, 1, PassTiers) - 1];
            kind = prize.kind;
            amount = prize.amount;
            if (kind == PassRewardKind.Cards) amount = CardAmount(amount, FocusHero);
            else if (kind == PassRewardKind.Hero)
            {
                amount = Season.HeroOf(season);
                if (amount >= 0 && (taken || !Owned(amount))) return;
                kind = PassRewardKind.Coins;
                amount = HeroInstead;
            }
            else if (kind == PassRewardKind.Look)
            {
                amount = Season.SkinOf(season, tier == PassTiers);
                var skin = amount >= 0 ? Skins.Get(amount) : null;
                if (skin != null && (taken || !SkinOwned(skin))) return;
                kind = PassRewardKind.Gems;
                amount = skin != null ? skin.Price : 150;
            }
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

        // ---- a season ends

        /// <summary>Rewards of the last season that were given out at its end because nobody had claimed them. The menu says so once.</summary>
        public static int LateSeason;

        /// <summary>A new season starts from nothing. What was reached in the old one and not claimed is given out first.</summary>
        static void RollSeason()
        {
            int now = Season.Number;
            if (_d.season == now || Champions.Count == 0) return;
            int was = _d.season, tier = TierAt(_d.passXp), free = _d.passFree, paid = _d.passPaid;
            bool premium = _d.premium;
            _d.season = now;    // first, because what follows reads the profile again
            _d.passXp = _d.passClaimed = _d.passFree = _d.passPaid = 0;
            _d.premium = false;
            // progress from before there were seasons had other tiers and other rewards: it only starts over
            for (int t = 1; was > 0 && t <= tier; t++)
                foreach (bool right in new[] { false, true })
                {
                    if ((right && !premium) || ((right ? paid : free) >> (t - 1) & 1) == 1) continue;
                    PassReward(was, t, right, false, out var kind, out int amount);
                    Give(kind, amount);
                    LateSeason++;
                }
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_d));
        }
    }
}
