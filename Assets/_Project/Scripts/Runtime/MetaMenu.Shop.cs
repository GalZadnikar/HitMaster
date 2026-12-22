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
        const string StarterPrice = "$1.99";
        const string Shelf = "Shop/View/Content/";

        void WireShop()
        {
            Click(Shelf + "Starter", BuyStarter);
            Click(Shelf + "Daily/Gift", TakeGift);
            Click(Shelf + "Daily/Deal", BuyDeal);
            Click(Shelf + "Daily/Bundle", BuyBundle);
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
            for (int i = 0; i < GemPiles.Length; i++) Txt(Shelf + "GemRow/Gems" + i + "/Price/Amount", GemPrices[i]);

            bool gift = PlayerProfile.GiftReady;
            Offer("Daily/Gift", gift, gift ? "FREE" : "TOMORROW", true);

            var star = Champions.Get(PlayerProfile.DealHero);
            Pic(Shelf + "Daily/Deal/Window/Face", star.cardArt != null ? star.cardArt : star.portrait);
            Tint(Shelf + "Daily/Deal/Window/Rays", HeroBackdrop.ColorOf(PlayerProfile.DealHero));
            Txt(Shelf + "Daily/Deal/Title", star.displayName.ToUpperInvariant());
            Offer("Daily/Deal", PlayerProfile.DealOpen, PlayerProfile.DealOpen ? PlayerProfile.DealCoins.ToString() : "SOLD OUT", PlayerProfile.Coins >= PlayerProfile.DealCoins);

            Pic(Shelf + "Daily/Bundle/Window/Face", def.cardArt != null ? def.cardArt : def.portrait);
            Tint(Shelf + "Daily/Bundle/Window/Rays", HeroBackdrop.ColorOf(hero));
            Txt(Shelf + "Daily/Bundle/Title", def.displayName.ToUpperInvariant());
            int left = PlayerProfile.BundlesLeft;
            Txt(Shelf + "Daily/Bundle/Tag/Label", left > 0 ? left + " LEFT" : "TOMORROW");
            Offer("Daily/Bundle", left > 0, left > 0 ? PlayerProfile.BundleCoins.ToString() : "SOLD OUT", PlayerProfile.Coins >= PlayerProfile.BundleCoins);

            Price("PackRow/Pack0", PlayerProfile.Gems >= PlayerProfile.PackGems);
            Price("PackRow/Pack1", PlayerProfile.Gems >= PlayerProfile.PackTrioGems);
            for (int i = 0; i < 3; i++) Price("CoinRow/Coins" + i, PlayerProfile.Gems >= PlayerProfile.CoinPilePrices[i]);
        }

        /// <summary>An offer that can run out for today.</summary>
        void Offer(string path, bool open, string price, bool affordable)
        {
            path = Shelf + path;
            var card = T(path);
            if (card && card.TryGetComponent<CanvasGroup>(out var group)) group.alpha = open ? 1f : 0.55f;
            Txt(path + "/Price/Amount", price);
            var icon = T(path + "/Price/Icon");
            if (icon)
            {
                icon.gameObject.SetActive(open);
                var text = T(path + "/Price/Amount") as RectTransform;
                if (text) text.anchoredPosition = new Vector2(open ? 24f : 0f, text.anchoredPosition.y);
            }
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
            if (PlayerProfile.GiftReady) Claim(Shelf + "Daily/Gift", PassRewardKind.Coins, PlayerProfile.GiftCoins, PlayerProfile.TakeGift);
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
                Claim(card, PassRewardKind.Cards, PlayerProfile.DealCards, PlayerProfile.BuyDeal);
                Toast("+" + PlayerProfile.DealCards + " " + hero + " cards");
            }
        }

        void BuyBundle()
        {
            string card = Shelf + "Daily/Bundle";
            int hero = Selected;
            if (PlayerProfile.BundlesLeft <= 0) { Refuse(card, "Sold out for today"); return; }
            if (PlayerProfile.Coins < PlayerProfile.BundleCoins) { Refuse(card, "Not enough coins"); return; }
            if (!PlayerProfile.NeedsCards(hero)) { Refuse(card, "This hero needs no more cards"); return; }
            Claim(card, PassRewardKind.Cards, PlayerProfile.BundleCards, () => PlayerProfile.BuyBundle(hero));
            Toast("+" + PlayerProfile.BundleCards + " " + Champions.Get(hero).displayName + " cards");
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
            PlayerProfile.StarterCards + " " + Champions.Get(PlayerProfile.StarterHero).displayName + " cards\n\n<color=#FFD63A>COMING SOON</color>", "OK");
    }
}
