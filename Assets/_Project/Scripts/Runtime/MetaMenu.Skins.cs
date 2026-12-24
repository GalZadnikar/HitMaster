using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // The skins of the hero that is looked at. A tap on one puts it on the hero right away, to look at it; it is only kept with WEAR IT.
    // The page is made by ProSkins (HitMaster > Skins > Refresh skins page).
    public partial class MetaMenu
    {
        const string SkinCards = "Skins/View/Content/";

        HeroTouch _skinTouch;
        /// <summary>The hero in the skin that is being looked at.</summary>
        int _tryLook;

        bool SkinsOpen { get { var t = T("Skins"); return t && t.gameObject.activeSelf; } }

        void WireSkins()
        {
            _skinTouch = Touch("Skins/Touch", CheerNow);
            Click("Skins/Wear", WearTried);
        }

        void CheerNow() { if (_cheer == null && isActiveAndEnabled) _cheer = StartCoroutine(Cheer()); }

        /// <summary>Opens the skins of a hero (also from the debug panel).</summary>
        public void OpenSkins(int hero)
        {
            if (_tab != HeroPage || _viewed != hero) ViewHero(hero);
            OpenSkins();
        }

        void OpenSkins()
        {
            _tryLook = Skins.Worn(_viewed);
            BuildSkinCards();
            Show("Hero", false);
            Show("Skins", true);
            Txt("Top/Back/Title", "SKINS");
            FitPage("Skins", 1580f);
            Refresh();
            var view = T("Skins/View");
            if (view) view.GetComponent<ScrollRect>().horizontalNormalizedPosition = 0f;
        }

        void CloseSkins(bool back)
        {
            if (!SkinsOpen) return;
            Show("Skins", false);
            if (_tryLook != Skins.Worn(_viewed) && Hero != null) ShowHero(_viewed);
            if (!back) return;
            Show("Hero", true);
            Txt("Top/Back/Title", Titles[HeroPage]);
            Refresh();
        }

        void BuildSkinCards()
        {
            var content = T(SkinCards.TrimEnd('/'));
            var template = T(SkinCards + "Card");
            var soon = T(SkinCards + "Soon");
            if (!content || !template) return;
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var old = content.GetChild(i);
                if (old == template || old == soon) continue;
                old.gameObject.SetActive(false);
                old.SetParent(null, false);
                Destroy(old.gameObject);
            }
            var skins = Skins.Of(_viewed);
            for (int i = 0; i <= skins.Length; i++)
            {
                int skin = i, look = Skins.Look(_viewed, i);
                var card = Instantiate(template, content);
                card.name = "S" + i;
                card.gameObject.SetActive(true);
                if (i > 0) card.GetComponent<RarityFrame>().Show(skins[i - 1].tier);
                else card.GetComponent<RarityFrame>().Plain(upgradeMissing);
                HeroBackdrop.On(card.Find("Art/Rays"), look);
                HeroPop.On(card, Skins.Dress(look));
                Txt(SkinCards + "S" + i + "/Name", i == 0 ? "DEFAULT" : skins[i - 1].displayName.ToUpperInvariant());
                card.GetComponent<Button>().onClick.AddListener(() => TrySkin(skin));
            }
            if (!soon) return;
            soon.gameObject.SetActive(skins.Length < 4);
            soon.SetAsLastSibling();
        }

        void TrySkin(int skin)
        {
            int look = Skins.Look(_viewed, skin);
            bool other = look != _tryLook;
            _tryLook = look;
            if (Hero != null && other)
            {
                Hero.loadout = PlayerProfile.LoadoutOf(_viewed);
                Hero.SetChampion(look);
                Hero.Punch(0.22f, 0.4f);
                Haptics.Play(HapticKind.Light);
            }
            else CheerNow();
            Refresh();
        }

        void PaintSkins()
        {
            var tried = Skins.Get(_tryLook);
            var def = Champions.Get(_viewed);
            int worn = Skins.Worn(_viewed), tickets = PlayerProfile.SkinTickets;
            Txt("Skins/Name", (tried != null ? tried.displayName : def.displayName).ToUpperInvariant());
            Txt("Skins/Note", tried != null ? tried.note : "The hero as you know it.");
            Show("Skins/Tier", tried != null);
            if (tried != null) T("Skins/Tier").GetComponent<RarityFrame>().Show(tried.tier);

            var skins = Skins.Of(_viewed);
            for (int i = 0; i <= skins.Length; i++)
            {
                string card = SkinCards + "S" + i;
                int look = Skins.Look(_viewed, i);
                bool own = i == 0 || PlayerProfile.SkinOwned(skins[i - 1]);
                Show(card + "/Selected", look == _tryLook);
                Show(card + "/Check", look == worn);
                bool won = !own && GameEvent.IsPrize(skins[i - 1]);          // the last prize of the event
                bool prize = won || (!own && Season.IsPrize(skins[i - 1])); // comes with the premium pass, not for gems
                Show(card + "/Price", !own && !prize);
                Show(card + "/Mine", own || prize);
                Txt(card + "/Mine", prize ? "<color=#FFD63A>" + (won ? GameEvent.Name : "SEASON PASS") + "</color>" : look == worn ? "<color=#5CF07A>WORN</color>" : "YOURS");
                if (!own) Txt(card + "/Price/Amount", skins[i - 1].Price.ToString());
            }

            // ---- one button: wear it, or get it first
            bool mine = PlayerProfile.SkinOwned(tried), on = _tryLook == worn, hero = PlayerProfile.Owned(_viewed);
            bool rich = tickets > 0 || tried == null || PlayerProfile.Gems >= tried.Price;
            bool only = !mine && GameEvent.IsPrize(tried), season = only || (!mine && Season.IsPrize(tried));
            Txt("Skins/Wear/Label", only ? "WIN IT IN " + GameEvent.Name : season ? "IN THE PREMIUM PASS" : !hero ? "UNLOCK " + def.displayName.ToUpperInvariant() + " FIRST" : on ? "WORN" : mine ? "WEAR IT" : "GET IT");
            bool price = hero && !mine && !season;
            Show("Skins/Wear/Gems", price);
            var label = T("Skins/Wear/Label") as RectTransform;
            if (label) label.anchoredPosition = new Vector2(0f, price ? 36f : 8f);
            if (price)
            {
                Pic("Skins/Wear/Gems/Icon", tickets > 0 ? skinIcon : gemIcon);
                Txt("Skins/Wear/Gems/Count", tickets > 0 ? "FREE SKIN x" + tickets : (rich ? "" : "<color=#FFB3A6>") + tried.Price.ToString("N0"));
            }
            Pic("Skins/Wear", season ? purpleButton : !hero || on || (price && !rich) ? upgradeMissing : mine ? seasonGold : upgradeReady);
            Show("Skins/Wear/Shine", season || (hero && !on && (mine || rich)));
        }

        void WearTried()
        {
            var skin = Skins.Get(_tryLook);
            if (!PlayerProfile.SkinOwned(skin) && GameEvent.IsPrize(skin))
            {
                if (GameEvent.Open) HowToWinIt();
                else Refuse("Skins/Wear", GameEvent.Name + " is back in " + GameEvent.Clock);
                return;
            }
            if (!PlayerProfile.SkinOwned(skin) && Season.IsPrize(skin))
            {
                ShowTab(Pass);
                ScrollTo("Pass/View", skin.id == Season.Current.firstSkin ? 0 : PlayerProfile.PassTiers, PlayerProfile.PassTiers);
                if (!PlayerProfile.PremiumPass) OpenOffer();
                return;
            }
            if (!PlayerProfile.Owned(_viewed)) { Refuse("Skins/Wear", "Unlock " + Champions.Get(_viewed).displayName + " first"); return; }
            if (_tryLook == Skins.Worn(_viewed)) { CheerNow(); return; }
            if (PlayerProfile.SkinOwned(skin)) { Wear(); return; }
            bool ticket = PlayerProfile.SkinTickets > 0;
            if (!ticket && PlayerProfile.Gems < skin.Price)
            {
                Refuse("Skins/Wear", (skin.Price - PlayerProfile.Gems).ToString("N0") + " more gems for " + skin.displayName);
                return;
            }
            var tier = SkinTiers.Of(skin.tier);
            Popup("GET " + skin.displayName.ToUpperInvariant() + "?", "<color=#" + ColorUtility.ToHtmlStringRGB(tier.color) + ">" + tier.name + " SKIN</color> for " + Champions.Get(_viewed).displayName + "\n\n"
                + (ticket ? "It uses your <color=#FFD63A>free skin</color> from the season pass." : "It costs <color=#D98BFF>" + skin.Price.ToString("N0") + " gems</color>."),
                "GET IT", () => { if (PlayerProfile.BuySkin(skin)) { Wear(); Toast(skin.displayName.ToUpperInvariant() + " is yours!"); } });
        }

        void Wear()
        {
            PlayerProfile.WearSkin(_viewed, Skins.SkinIn(_tryLook)); // the page repaints itself
            if (Net != null && _viewed == Selected) Net.SendMyHero();
            Haptics.Play(HapticKind.Success);
            if (Hero != null) Hero.Punch(0.3f, 0.45f);
            CheerNow();
        }
    }
}
