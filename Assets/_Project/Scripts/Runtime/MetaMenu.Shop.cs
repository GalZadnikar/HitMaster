using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // The shop page. Coins and gems are real; everything that costs money is a placeholder until there is a store.
    public partial class MetaMenu
    {
        /// <summary>Gems for money. The store's own prices replace the texts later.</summary>
        public static readonly int[] GemPiles = { 80, 500, 1200 };
        static readonly string[] GemPrices = { "$0.99", "$4.99", "$9.99" };
        /// <summary>The same prices as numbers, to work out how much more a bigger pile gives.</summary>
        public static readonly float[] GemCents = { 99, 499, 999 };
        const string StarterPrice = "$1.99";
        const string Shelf = "Shop/View/Content/";

        void WireShop()
        {
            Click(Shelf + "Starter", BuyStarter);
            Click(Shelf + "Daily/Gift", TakeGift);
            Click(Shelf + "Daily/Deal", BuyDeal);
            Click(Shelf + "Daily/Bundle", BuyBundle);
            Click(Shelf + "SkinDay", BuyDaySkin);
            Click(Shelf + "PackRow/Pack0", () => BuyPacks(0, 1, PlayerProfile.PackGems));
            Click(Shelf + "PackRow/Pack1", () => BuyPacks(1, PlayerProfile.PackTrio, PlayerProfile.PackTrioGems));
            for (int i = 0; i < 3; i++)
            {
                int size = i;
                Click(Shelf + "CoinRow/Coins" + i, () => BuyCoins(size));
                Click(Shelf + "GemRow/Gems" + i, () => BuyGems(size));
            }
        }

        void PaintShop(int hero, ChampionDef def)
        {
            var until = PlayerProfile.UntilTomorrow;
            Txt(Shelf + "TodayHead/Timer/Text", "NEW IN " + (until.Hours > 0 ? until.Hours + "H " : "") + until.Minutes + "M");
            Show(Shelf + "Starter", !PlayerProfile.StarterOwned);
            Txt(Shelf + "Starter/Price/Amount", StarterPrice);
            // the pack brings the hero itself; players who have it already get cards for it
            bool hasStar = PlayerProfile.Owned(PlayerProfile.StarterHero);
            Pic(Shelf + "Starter/I3/Icon", hasStar ? cardIcon : Champions.Get(PlayerProfile.StarterHero).portrait);
            Txt(Shelf + "Starter/I3/Amount", hasStar ? "x" + PlayerProfile.CardAmount(PlayerProfile.StarterCards, PlayerProfile.StarterHero) : "HERO");
            for (int i = 0; i < GemPiles.Length; i++) Txt(Shelf + "GemRow/Gems" + i + "/Price/Amount", GemPrices[i]);

            // seven gifts, a better one every day; after today's is taken the card shows tomorrow's
            bool gift = PlayerProfile.GiftReady;
            PlayerProfile.GiftReward(PlayerProfile.GiftStep, out var what, out int many);
            Pic(Shelf + "Daily/Gift/Get/Icon", Icon(what));
            Txt(Shelf + "Daily/Gift/Get/Amount", what == PassRewardKind.Pack ? "x" + many : many.ToString());
            Txt(Shelf + "Daily/Gift/Tag/Label", "DAY " + (PlayerProfile.GiftStep + 1) + " OF " + PlayerProfile.GiftDays);
            Offer("Daily/Gift", gift, gift ? "FREE" : "TOMORROW", true);
            if (T(Shelf + "Daily/Gift/Price") is Transform wants && wants.TryGetComponent<UiAlive>(out var eager)) eager.on = gift;
            Show(Shelf + "Daily/Gift/Glints", gift);
            PaintDaySkin();
            if (shopStage != null)
            {
                shopStage.Show(0, PlayerProfile.StarterOwned ? -1 : PlayerProfile.StarterHero, Hero);
                shopStage.Show(1, PlayerProfile.DaySkin > 0 ? PlayerProfile.DaySkin : -1, Hero);
            }

            var star = Champions.Get(PlayerProfile.DealHero);
            HeroPop.On(T(Shelf + "Daily/Deal"), star);
            HeroBackdrop.On(T(Shelf + "Daily/Deal/Window/Rays"), PlayerProfile.DealHero);
            Pic(Shelf + "Daily/Deal", rarityFrames[Mathf.Min((int)star.rarity, rarityFrames.Length - 1)]);
            Txt(Shelf + "Daily/Deal/Get/Amount", "x" + PlayerProfile.DealAmount);
            Txt(Shelf + "Daily/Deal/Title", star.displayName.ToUpperInvariant());
            Offer("Daily/Deal", PlayerProfile.DealOpen, PlayerProfile.DealOpen ? PlayerProfile.DealCoins.ToString() : "SOLD OUT", PlayerProfile.Coins >= PlayerProfile.DealCoins);

            HeroPop.On(T(Shelf + "Daily/Bundle"), def);
            HeroBackdrop.On(T(Shelf + "Daily/Bundle/Window/Rays"), hero);
            Pic(Shelf + "Daily/Bundle", rarityFrames[Mathf.Min((int)def.rarity, rarityFrames.Length - 1)]);
            Txt(Shelf + "Daily/Bundle/Get/Amount", "x" + PlayerProfile.BundleAmount(hero));
            Txt(Shelf + "Daily/Bundle/Title", def.displayName.ToUpperInvariant());
            int left = PlayerProfile.BundlesLeft;
            Txt(Shelf + "Daily/Bundle/Tag/Label", left > 0 ? left + " LEFT TODAY" : "NEW TOMORROW");
            Offer("Daily/Bundle", left > 0, left > 0 ? PlayerProfile.BundleCoins.ToString() : "SOLD OUT", PlayerProfile.Coins >= PlayerProfile.BundleCoins);

            Price("PackRow/Pack0", PlayerProfile.Gems >= PlayerProfile.PackGems);
            Price("PackRow/Pack1", PlayerProfile.Gems >= PlayerProfile.PackTrioGems);
            for (int i = 0; i < 3; i++) Price("CoinRow/Coins" + i, PlayerProfile.Gems >= PlayerProfile.CoinPilePrices[i]);
        }

        void PaintDaySkin()
        {
            const string card = Shelf + "SkinDay";
            int look = PlayerProfile.DaySkin;
            var skin = Skins.Get(look);
            Show(card, skin != null);
            if (skin == null) return;
            var tier = SkinTiers.Of(skin.tier);
            bool mine = PlayerProfile.SkinOwned(skin), rich = PlayerProfile.Gems >= PlayerProfile.DaySkinPrice(skin);
            HeroBackdrop.On(T(card + "/Window/Rays"), look);
            Txt(card + "/Title", skin.displayName.ToUpperInvariant());
            Txt(card + "/Kind", "<color=#" + ColorUtility.ToHtmlStringRGB(tier.color) + ">" + tier.name + " SKIN</color> FOR " + Champions.Get(look).displayName.ToUpperInvariant());
            Txt(card + "/Note", skin.note);
            Show(card + "/Off", !mine);
            Show(card + "/Was", !mine);
            Txt(card + "/Was/Amount", skin.Price.ToString());
            Txt(card + "/Price/Amount", mine ? "YOURS" : PlayerProfile.DaySkinPrice(skin).ToString());
            Show(card + "/Price/Icon", !mine);
            Tint(card + "/Price/Amount", mine || rich ? Color.white : new Color(1f, 0.7f, 0.64f));
            Pic(card + "/Price", mine ? arrowMissing : rich ? arrowReady : arrowMissing);
        }

        void BuyDaySkin()
        {
            const string card = Shelf + "SkinDay";
            int look = PlayerProfile.DaySkin, hero = Skins.HeroIn(look);
            var skin = Skins.Get(look);
            if (skin == null) return;
            int price = PlayerProfile.DaySkinPrice(skin);
            if (PlayerProfile.SkinOwned(skin)) { OpenSkins(hero); return; }
            if (PlayerProfile.Gems < price) { Refuse(card, (price - PlayerProfile.Gems).ToString("N0") + " more gems for " + skin.displayName); return; }
            var tier = SkinTiers.Of(skin.tier);
            Popup("GET " + skin.displayName.ToUpperInvariant() + "?", "<color=#" + ColorUtility.ToHtmlStringRGB(tier.color) + ">" + tier.name + " SKIN</color> for " + Champions.Get(hero).displayName + "\n\n"
                + "It costs <color=#D98BFF>" + price.ToString("N0") + " gems</color> today.", "GET IT", () =>
                {
                    if (!PlayerProfile.BuyDaySkin()) return;
                    PlayerProfile.WearSkin(hero, Skins.SkinIn(look));
                    if (Net != null && hero == Selected) Net.SendMyHero();
                    Haptics.Play(HapticKind.Success);
                    Toast(skin.displayName.ToUpperInvariant() + " is yours!");
                    OpenSkins(hero);
                });
        }

        /// <summary>An offer that can run out for today.</summary>
        void Offer(string path, bool open, string price, bool affordable)
        {
            path = Shelf + path;
            var card = T(path);
            if (card && card.TryGetComponent<CanvasGroup>(out var group)) group.alpha = open ? 1f : 0.55f;
            Txt(path + "/Price/Amount", price);
            Show(path + "/Price/Icon", open); // the text moves to the middle by itself
            Price(path.Substring(Shelf.Length), affordable);
        }

        /// <summary>A price you can't pay is grey, like the upgrade button.</summary>
        void Price(string path, bool affordable)
        {
            Tint(Shelf + path + "/Price/Amount", affordable ? Color.white : new Color(1f, 0.7f, 0.64f));
            if (path != "Daily/Gift") Pic(Shelf + path + "/Price", affordable ? arrowReady : arrowMissing);
        }

        void TakeGift()
        {
            PlayerProfile.GiftReward(PlayerProfile.GiftStep, out var kind, out int amount);
            if (PlayerProfile.GiftReady) Claim(Shelf + "Daily/Gift", kind, amount, PlayerProfile.TakeGift);
            else Refuse(Shelf + "Daily/Gift", "Next gift in " + PlayerProfile.UntilTomorrow.Hours + "h " + PlayerProfile.UntilTomorrow.Minutes + "m");
        }

        void BuyDeal()
        {
            string card = Shelf + "Daily/Deal";
            if (!PlayerProfile.DealOpen) Refuse(card, "A new hero tomorrow");
            else if (PlayerProfile.Coins < PlayerProfile.DealCoins) Refuse(card, "Not enough coins");
            else
            {
                string hero = Champions.Get(PlayerProfile.DealHero).displayName;
                int cards = PlayerProfile.DealAmount;
                Claim(card, PassRewardKind.Cards, cards, PlayerProfile.BuyDeal);
                Toast("+" + cards + " " + hero + " cards");
            }
        }

        void BuyBundle()
        {
            string card = Shelf + "Daily/Bundle";
            int hero = Selected;
            if (PlayerProfile.BundlesLeft <= 0) { Refuse(card, "Sold out for today"); return; }
            if (PlayerProfile.Coins < PlayerProfile.BundleCoins) { Refuse(card, "Not enough coins"); return; }
            if (!PlayerProfile.NeedsCards(hero)) { Refuse(card, "This hero needs no more cards"); return; }
            int cards = PlayerProfile.BundleAmount(hero);
            Claim(card, PassRewardKind.Cards, cards, () => PlayerProfile.BuyBundle(hero));
            Toast("+" + cards + " " + Champions.Get(hero).displayName + " cards");
        }

        void BuyPacks(int index, int count, int gems)
        {
            string card = Shelf + "PackRow/Pack" + index;
            if (PlayerProfile.Gems < gems) { Refuse(card, "Not enough gems"); return; }
            Claim(card, PassRewardKind.Pack, count, () => PlayerProfile.BuyPacks(count, gems));
            Toast(count == 1 ? "Pack added. Open it on the home screen!" : count + " packs added. Open them on the home screen!");
        }

        void BuyCoins(int size)
        {
            string card = Shelf + "CoinRow/Coins" + size;
            if (PlayerProfile.Gems < PlayerProfile.CoinPilePrices[size]) { Refuse(card, "Not enough gems"); return; }
            Claim(card, PassRewardKind.Coins, PlayerProfile.CoinPiles[size], () => PlayerProfile.BuyCoins(size));
        }

        /// <summary>The store goes here: on a confirmed purchase add GemPiles[size] gems.</summary>
        void BuyGems(int size) => Popup("GEMS", GemPiles[size].ToString("N0") + " gems for " + GemPrices[size] + "\n\n<color=#FFD63A>COMING SOON</color>", "OK");

        /// <summary>The store goes here: on a confirmed purchase call PlayerProfile.GrantStarter().</summary>
        void BuyStarter() => Popup("STARTER PACK", PlayerProfile.StarterCoins + " coins\n" + PlayerProfile.StarterGems + " gems\n" + PlayerProfile.StarterPacks + " hero packs\n" +
            (PlayerProfile.Owned(PlayerProfile.StarterHero) ? PlayerProfile.CardAmount(PlayerProfile.StarterCards, PlayerProfile.StarterHero) + " " + Champions.Get(PlayerProfile.StarterHero).displayName + " cards"
                : "the hero " + Champions.Get(PlayerProfile.StarterHero).displayName) + "\n\n<color=#FFD63A>COMING SOON</color>", "OK");
    }
}
