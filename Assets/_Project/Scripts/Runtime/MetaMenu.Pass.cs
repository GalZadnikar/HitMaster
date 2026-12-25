using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // The season pass: the season with its clock, the prizes everybody plays for, and one row per tier, free on the left and
    // premium on the right. The page is made by ProMeta (MenuPass), the rows here from its template.
    public partial class MetaMenu
    {
        const string PrizeFree = "Pass/Heads/Free/Prize", PrizePaid = "Pass/Heads/Premium/P";
        static readonly Color ClockCalm = new Color(0.44f, 0.89f, 1f), ClockLate = new Color(1f, 0.42f, 0.36f);

        /// <summary>One certain hero or skin, not a number of things.</summary>
        static bool IsStar(PassRewardKind kind) => kind == PassRewardKind.Hero || kind == PassRewardKind.Look;

        static Sprite HeroArt(int hero)
        {
            var def = Champions.Get(hero);
            return def == null ? null : def.cardArt != null ? def.cardArt : def.portrait;
        }

        void WirePass()
        {
            Click("Pass/Claim", ClaimAll);
            Click("Pass/Premium", OpenOffer);
            Click(PrizeFree, LookAtPrizeHero);
            for (int i = 0; i < 3; i++)
            {
                int which = i;
                Click(PrizePaid + i, () => { if (PlayerProfile.PremiumPass) LookAtSkin(which); else OpenOffer(); });
                Click("Offer/Panel/P" + i, () => LookAtSkin(which));
            }
            Click("Offer/Dim", CloseOffer);
            Click("Offer/Panel/Close", CloseOffer);
            Click("Offer/Panel/Buy", BuyPremium);
            BuildPass();
        }

        /// <summary>One row per tier from the template, however many tiers a season has. The last one is bigger.</summary>
        void BuildPass()
        {
            var template = T(Tiers + "Row");
            var last = T(Tiers + "Last");
            if (!template) return;
            for (int i = 1; i <= PlayerProfile.PassTiers; i++)
            {
                int tier = i;
                bool end = i == PlayerProfile.PassTiers && last;
                var row = Instantiate(end ? last : template, template.parent);
                row.name = "Tier" + i;
                row.gameObject.SetActive(true);
                Txt(Tiers + "Tier" + i + "/Badge/Number", i.ToString());
                foreach (bool premium in new[] { false, true })
                {
                    bool paid = premium;
                    string cell = Tiers + "Tier" + i + (paid ? "/Paid" : "/Free");
                    Show(cell + "/Good", i % 5 == 0 || (paid && i == 1)); // a light behind the ones worth waiting for
                    Click(cell, () => ClaimTier(tier, paid));
                }
            }
        }

        void ScrollPass()
        {
            int at = PlayerProfile.PassTier - 1;
            for (int i = PlayerProfile.PassTiers; i >= 1; i--) if (PlayerProfile.PassReady(i, false) || PlayerProfile.PassReady(i, true)) at = i - 1;
            ScrollTo("Pass/View", at, PlayerProfile.PassTiers);
        }

        /// <summary>To the pass, at its last tier: there waits the hero who can't be bought.</summary>
        void LookAtPrize()
        {
            ShowTab(Pass);
            ScrollTo("Pass/View", PlayerProfile.PassTiers, PlayerProfile.PassTiers);
        }

        void LookAtPrizeHero() { if (Season.Hero >= 0) ViewHero(Season.Hero); }

        /// <summary>The skins of the premium pass in the order of the pictures: at the start, one of your choice, at the end.</summary>
        void LookAtSkin(int which)
        {
            if (which == 1) { Toast("Pick any skin of any hero, for free"); return; }
            int look = Season.SkinOf(Season.Number, which == 2);
            if (look < 0) return;
            CloseOffer();
            OpenSkins(Skins.HeroIn(look));
            TrySkin(Skins.SkinIn(look));
        }

        // ---- claiming

        void ClaimTier(int tier, bool premium)
        {
            PlayerProfile.PassReward(tier, premium, out var kind, out int amount);
            string cell = Tiers + "Tier" + tier + (premium ? "/Paid" : "/Free");
            if (PlayerProfile.PassReady(tier, premium))
            {
                Claim(cell, kind, amount, () => PlayerProfile.ClaimPass(tier, premium, out _, out _));
                if (IsStar(kind)) StartCoroutine(ShowStars(new List<Claimed> { new Claimed { kind = kind, amount = amount } }));
            }
            else if (premium && !PlayerProfile.PremiumPass) OpenOffer();
            else if (kind == PassRewardKind.Hero) ViewHero(amount);
            else if (kind == PassRewardKind.Look) { OpenSkins(Skins.HeroIn(amount)); TrySkin(Skins.SkinIn(amount)); }
            else if (PlayerProfile.PassTaken(tier, premium)) Toast("Already claimed");
            else Toast((PlayerProfile.PassXpAt(tier) - PlayerProfile.PassXp).ToString("N0") + " XP more to tier " + tier);
        }

        void ClaimAll()
        {
            var got = new List<Claimed>();
            for (int i = 1; i <= PlayerProfile.PassTiers; i++)
                foreach (bool paid in new[] { false, true })
                {
                    if (!PlayerProfile.PassReady(i, paid)) continue;
                    int tier = i;
                    bool premium = paid;
                    PlayerProfile.PassReward(tier, premium, out var kind, out int amount);
                    got.Add(new Claimed { cell = Tiers + "Tier" + tier + (premium ? "/Paid" : "/Free"), kind = kind, amount = amount, take = () => PlayerProfile.ClaimPass(tier, premium, out _, out _) });
                }
            ClaimMany(got, "Pass/View", "Play duels to reach the next tier");
        }

        /// <summary>New heroes and skins turn over on the whole screen, one after the other. Then a new skin is there to be tried on.</summary>
        IEnumerator ShowStars(List<Claimed> stars)
        {
            yield return new WaitForSecondsRealtime(0.45f);
            int look = -1;
            foreach (var star in stars)
            {
                bool done = false;
                ShowNewHero(star.amount, () => done = true);
                while (!done) yield return null;
                if (star.kind == PassRewardKind.Look) look = star.amount;
            }
            if (look < 0 || _tab != Pass || !PlayerProfile.Owned(Skins.HeroIn(look))) yield break;
            OpenSkins(Skins.HeroIn(look));
            TrySkin(Skins.SkinIn(look));
        }

        // ---- the premium pass

        void OpenOffer()
        {
            if (PlayerProfile.PremiumPass) { Toast("You have the premium pass"); return; }
            Show("Offer", true);
            PaintOffer();
        }

        void CloseOffer() => Show("Offer", false);

        /// <summary>The store goes here: on a confirmed purchase call PlayerProfile.UnlockPremium().</summary>
        void BuyPremium() => Refuse("Offer/Panel/Buy", "The premium pass is coming soon");

        void PaintOffer()
        {
            if (!T("Offer") || !T("Offer").gameObject.activeSelf) return;
            for (int i = 0; i < 3; i++) PaintPrize("Offer/Panel/P" + i, i);
            int coins = 0, gems = 0, packs = 0, cards = 0;
            for (int tier = 1; tier <= PlayerProfile.PassTiers; tier++)
            {
                PlayerProfile.PassReward(tier, true, out var kind, out int amount);
                if (kind == PassRewardKind.Coins) coins += amount;
                else if (kind == PassRewardKind.Gems) gems += amount;
                else if (kind == PassRewardKind.Pack) packs += amount;
                else if (kind == PassRewardKind.Cards) cards += amount;
            }
            Txt("Offer/Panel/I0/Amount", coins.ToString("N0"));
            Txt("Offer/Panel/I1/Amount", gems.ToString("N0"));
            Txt("Offer/Panel/I2/Amount", "x" + packs);
            Txt("Offer/Panel/I3/Amount", "x" + cards);
        }

        /// <summary>One of the three skins of the premium pass on a small card.</summary>
        void PaintPrize(string card, int which)
        {
            var t = T(card);
            if (!t) return;
            int look = which == 1 ? -1 : Season.SkinOf(Season.Number, which == 2);
            var skin = look >= 0 ? Skins.Get(look) : null;
            Show(card + "/Pop", skin != null);
            Show(card + "/Any", skin == null);
            Txt(card + "/Name", skin != null ? skin.displayName.ToUpperInvariant() : "YOUR PICK");
            if (t.TryGetComponent<RarityFrame>(out var frame))
            {
                if (skin != null) frame.Show(skin.tier);
                else frame.Plain(null);
            }
            if (skin == null) return;
            HeroBackdrop.On(t.Find("Art/Rays"), look);
            HeroPop.On(t, Skins.Dress(look));
        }

        // ---- painting

        int _seasonShown;

        /// <summary>Twice a second, and with every repaint.</summary>
        void PaintSeasonClock()
        {
            if (_seasonShown != Season.Number)
            {
                // the first time, or a new season began while the menu was open
                bool began = _seasonShown != 0;
                _seasonShown = Season.Number;
                if (began) { Refresh(); return; }
            }
            if (_tab != Pass) return;
            string clock = Season.Clock;
            var colour = Season.Ending ? ClockLate : ClockCalm;
            Txt("Pass/Banner/Clock/Label", (Season.Ending ? "ENDS IN " : "") + clock + (Season.Ending ? "" : " LEFT"));
            Tint("Pass/Banner/Clock/Label", colour);
        }

        /// <summary>The left edge and the width of CLAIM ALL while GET PREMIUM is beside it.</summary>
        Vector2? _claimHalf;

        void PaintPass()
        {
            int tier = PlayerProfile.PassTier, ready = PlayerProfile.PassToClaim, prize = Season.Hero;
            bool all = tier >= PlayerProfile.PassTiers, premium = PlayerProfile.PremiumPass;
            Txt("Pass/Banner/Season", "SEASON " + Season.Number);
            Txt("Pass/Banner/Title", Season.Current.name);
            Txt("Pass/Banner/Tier/Number", tier.ToString());
            Bar("Pass/Banner/Bar/Fill", PlayerProfile.PassProgress01);
            Txt("Pass/Banner/Bar/Count", (all ? "BONUS PACK:  " : "") + PlayerProfile.PassHave.ToString("N0") + " / " + PlayerProfile.PassNeed.ToString("N0") + " XP");
            Pic("Pass/Banner/Hero", HeroArt(prize));
            PaintSeasonClock();

            // ---- what waits at the end, and which skins premium brings
            if (prize >= 0 && T(PrizeFree))
            {
                HeroBackdrop.On(T(PrizeFree + "/Art/Rays"), prize);
                HeroPop.On(T(PrizeFree), Champions.Get(prize));
                RarityFrame.On(T(PrizeFree), prize);
                Txt(PrizeFree + "/Name", Champions.Get(prize).displayName.ToUpperInvariant());
                Show(PrizeFree + "/Check", PlayerProfile.Owned(prize));
            }
            for (int i = 0; i < 3; i++)
            {
                PaintPrize(PrizePaid + i, i);
                Show(PrizePaid + i + "/Check", PlayerProfile.PassTaken(i == 0 ? 1 : i == 1 ? 15 : PlayerProfile.PassTiers, true) || (i != 1 && Season.SkinOf(Season.Number, i == 2) >= 0 && PlayerProfile.SkinOwned(Skins.Get(Season.SkinOf(Season.Number, i == 2)))));
            }
            Show("Pass/Heads/Premium/Lock", !premium);

            for (int i = 1; i <= PlayerProfile.PassTiers; i++)
            {
                string row = Tiers + "Tier" + i;
                Show(row + "/Badge/On", i <= tier);
                PaintCell(row + "/Free", i, false, true);
                PaintCell(row + "/Paid", i, true, premium);
            }
            PaintTrack(tier, all);
            Txt("Pass/Claim/Label", ready > 0 ? "CLAIM ALL  (" + ready + ")" : "CLAIM ALL");
            Pic("Pass/Claim", ready > 0 ? upgradeReady : upgradeMissing);
            Show("Pass/Premium", !premium);
            // the two keys share the row beside BACK. With nothing left to sell the claim key has all of it
            if (T("Pass/Claim") is RectTransform claim && T("Pass/Premium") is RectTransform buy)
            {
                if (_claimHalf == null) _claimHalf = new Vector2(claim.anchoredPosition.x - claim.sizeDelta.x * 0.5f, claim.sizeDelta.x);
                float left = _claimHalf.Value.x, wide = premium ? buy.anchoredPosition.x + buy.sizeDelta.x * 0.5f - left : _claimHalf.Value.y;
                claim.sizeDelta = new Vector2(wide, claim.sizeDelta.y);
                claim.anchoredPosition = new Vector2(left + wide * 0.5f, claim.anchoredPosition.y);
            }
            PaintOffer();
        }

        /// <summary>The yellow line reaches to the badge of the tier you are at, and on towards the next one.</summary>
        void PaintTrack(int tier, bool all)
        {
            var track = T(Tiers + "Track") as RectTransform;
            var fill = T(Tiers + "Track/Fill") as RectTransform;
            if (!track || !fill) return;
            float Down(int i) // 0 at the first badge, 1 at the last
            {
                var row = T(Tiers + "Tier" + Mathf.Clamp(i, 1, PlayerProfile.PassTiers)) as RectTransform;
                return row ? Mathf.InverseLerp(track.rect.yMax, track.rect.yMin, track.InverseTransformPoint(row.position).y) : 0f;
            }
            if (_tab == Pass) Canvas.ForceUpdateCanvases();
            float at = tier < 1 ? 0f : all ? 1f : Mathf.Lerp(Down(tier), Down(tier + 1), PlayerProfile.PassProgress01);
            fill.anchorMin = new Vector2(0f, 1f - at);
        }

        void PaintCell(string cell, int tier, bool premium, bool open)
        {
            bool taken = PlayerProfile.PassTaken(tier, premium), ready = PlayerProfile.PassReady(tier, premium);
            PlayerProfile.PassReward(tier, premium, out var kind, out int amount); // cards depend on the hero you play
            bool star = IsStar(kind), last = tier == PlayerProfile.PassTiers;
            int belongs = star ? amount : PlayerProfile.PassStar(tier, premium);     // the hero or skin of this tier
            bool instead = !star && belongs >= 0;                                    // the player has it: coins or gems in its place
            Pic(cell + "/Icon", instead ? (kind == PassRewardKind.Coins ? coinPile : gemPile) : Icon(kind, amount));
            Txt(cell + "/Amount", kind == PassRewardKind.Hero ? Champions.Get(amount).displayName.ToUpperInvariant() : kind == PassRewardKind.Look ? Skins.Get(amount).displayName.ToUpperInvariant()
                : kind == PassRewardKind.Skin ? "ANY SKIN" : kind == PassRewardKind.Pack ? "x" + amount : amount.ToString("N0"));
            Show(cell + "/Kind", star || instead);
            if (star) Txt(cell + "/Kind", kind == PassRewardKind.Hero ? "NEW HERO" : Champions.Get(amount).displayName.ToUpperInvariant() + " SKIN");
            if (instead) Txt(cell + "/Kind", (Skins.SkinIn(belongs) > 0 ? Skins.Get(belongs).displayName : Champions.Get(belongs).displayName).ToUpperInvariant() + " IS YOURS");
            var picture = T(cell + "/Icon") as RectTransform;
            if (picture && (star || instead))
            {
                // a hero or a skin stands on the cell's lower edge, a pile of coins lies in the middle
                float high = ((RectTransform)picture.parent).rect.height, size = star ? Mathf.Min(high * 0.92f, last ? 236f : 212f) : last ? 206f : 128f;
                picture.sizeDelta = new Vector2(size, size);
                picture.anchoredPosition = new Vector2(last ? -106f : -112f, star ? (size - high) * 0.5f + (last ? 16f : 9f) : 6f);
            }
            if (last && belongs >= 0) HeroBackdrop.On(T(cell + "/Window/Rays"), belongs);
            var words = T(cell + "/Amount") as RectTransform;
            if (words) words.anchoredPosition = new Vector2(words.anchoredPosition.x, star || instead ? -14f : 8f);
            Pic(cell, ready ? goldCell : premium ? paidCell : navyCell);
            Show(cell + "/Ready", ready);
            Show(cell + "/Claim", ready);
            Taken(cell, taken);
            Show(cell + "/Lock", !open);
        }
    }
}
