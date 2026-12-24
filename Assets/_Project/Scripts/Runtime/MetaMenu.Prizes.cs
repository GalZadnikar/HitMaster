using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // The event's prizes: a strip under its card in the mode window, and a window of their own behind it. Stars come from every duel
    // of the event (PlayerProfile.Event). Built by ProModes (HitMaster > Refresh Mode Window).
    public partial class MetaMenu
    {
        const string PrizeStrip = "Modes/Panel/Stars", PrizePage = "Prizes/Panel/";

        void WirePrizes()
        {
            Click(PrizeStrip, OpenPrizes);
            Click("Prizes/Dim", ClosePrizes);
            Click(PrizePage + "Close", ClosePrizes);
            Click(PrizePage + "Show", LookAtEventSkin);
            Click(PrizePage + "Go", PrizeButton);
            for (int i = 0; i < PlayerProfile.EventSteps; i++)
            {
                int step = i;
                Click(PrizePage + "S" + i, () => TapPrize(step));
            }
        }

        void OpenPrizes()
        {
            if (_jumping) return;
            if (!GameEvent.Open) { Toast(GameEvent.Name + " is back in " + GameEvent.Clock); return; }
            if (!GameEvent.Unlocked) { Toast(LockedEvent); return; }
            Show("Prizes", true);
            PaintPrizes();
        }

        void ClosePrizes() => Show("Prizes", false);

        static string LockedEvent
        {
            get
            {
                int left = GameEvent.FromDuels - PlayerProfile.Matches;
                return "Finish " + left + (left == 1 ? " more duel" : " more duels") + " to open " + GameEvent.Name;
            }
        }

        // ---- claiming

        void TapPrize(int step)
        {
            PlayerProfile.EventReward(step, out var kind, out int amount);
            if (PlayerProfile.EventReady(step))
            {
                Claim(PrizePage + "S" + step, kind, amount, () => PlayerProfile.ClaimEvent(step));
                if (IsStar(kind)) StartCoroutine(ShowEventSkin(amount));
            }
            else if (IsStar(kind)) LookAtEventSkin();
            else if (PlayerProfile.EventTaken(step)) Toast("Already claimed");
            else Toast((PlayerProfile.EventNeed(step) - PlayerProfile.EventStars) + " more stars for this one");
        }

        /// <summary>CLAIM ALL while something waits, otherwise straight into the event.</summary>
        void PrizeButton()
        {
            if (PlayerProfile.EventToClaim == 0)
            {
                ClosePrizes();
                PickEvent();
                return;
            }
            var got = new List<Claimed>();
            int skin = 0;
            for (int i = 0; i < PlayerProfile.EventSteps; i++)
            {
                if (!PlayerProfile.EventReady(i)) continue;
                int step = i;
                PlayerProfile.EventReward(i, out var kind, out int amount);
                if (IsStar(kind))
                {
                    // on its own, after the others
                    if (PlayerProfile.ClaimEvent(step)) skin = amount;
                    continue;
                }
                got.Add(new Claimed { cell = PrizePage + "S" + i, kind = kind, amount = amount, take = () => PlayerProfile.ClaimEvent(step) });
            }
            if (got.Count > 0) ClaimMany(got, "Prizes/Panel", "Play the event to get stars");
            if (skin > 0) StartCoroutine(ShowEventSkin(skin, got.Count > 0 ? 1.4f : 0f));
        }

        /// <summary>It turns over on the whole screen; then it is there to be put on.</summary>
        IEnumerator ShowEventSkin(int look, float after = 0.45f)
        {
            yield return new WaitForSecondsRealtime(after);
            bool done = false;
            ShowNewHero(look, () => done = true);
            while (!done) yield return null;
            ClosePrizes();
            CloseModes();
            if (!PlayerProfile.Owned(Skins.HeroIn(look))) yield break;
            OpenSkins(Skins.HeroIn(look));
            TrySkin(Skins.SkinIn(look));
        }

        void LookAtEventSkin()
        {
            int look = Skins.Find(GameEvent.Skin);
            if (look <= 0) return;
            ClosePrizes();
            CloseModes();
            OpenSkins(Skins.HeroIn(look));
            TrySkin(Skins.SkinIn(look));
        }

        /// <summary>From the skin's own page: how to get it.</summary>
        void HowToWinIt()
        {
            ShowTab(Home);
            OpenModes();
            OpenPrizes();
        }

        // ---- painting

        void PaintPrizes()
        {
            int stars = PlayerProfile.EventStars, next = PlayerProfile.EventNext, ready = PlayerProfile.EventToClaim;
            bool open = GameEvent.Open && GameEvent.Unlocked;
            int look = Skins.Find(GameEvent.Skin);
            var skin = look > 0 ? Skins.Get(look) : null;
            Alert(Bar1 + "Alert", ready > 0 && !Guest ? ready.ToString() : null);

            // ---- the strip: how far, what comes next, and what waits at the end
            if (IsOn("Modes"))
            {
                Show(PrizeStrip, true);
                var group = T(PrizeStrip);
                if (group && group.TryGetComponent<CanvasGroup>(out var fade)) fade.alpha = open ? 1f : 0.55f;
                Pic(PrizeStrip, ready > 0 ? goldCell : paidCell);
                Txt(PrizeStrip + "/Label", ready > 0 ? (ready == 1 ? "A PRIZE WAITS!" : ready + " PRIZES WAIT!") : "WARP STARS");
                PaintStars(PrizeStrip, stars, next);
                Alive(PrizeStrip, ready > 0);
                Show(PrizeStrip + "/Next", next >= 0);
                if (next >= 0)
                {
                    PlayerProfile.EventReward(next, out var kind, out int amount);
                    Pic(PrizeStrip + "/Next/Icon", Icon(kind, amount));
                    Txt(PrizeStrip + "/Next/Amount", IsStar(kind) ? "" : kind == PassRewardKind.Pack ? "x" + amount : amount.ToString());
                }
                Show(PrizeStrip + "/Goal", skin != null);
                if (skin != null) Pic(PrizeStrip + "/Goal/Face", skin.portrait);
            }

            // ---- the window
            if (!IsOn("Prizes")) return;
            if (!open) { ClosePrizes(); return; }
            Txt(PrizePage + "Clock/Label", "ENDS IN " + GameEvent.Clock);
            PaintClock(PrizePage + "Clock");
            Show(PrizePage + "Show", skin != null);
            if (skin != null)
            {
                Txt(PrizePage + "Show/Name", skin.displayName.ToUpperInvariant());
                Txt(PrizePage + "Show/For", "SKIN FOR " + Champions.Get(look).displayName.ToUpperInvariant());
                Txt(PrizePage + "Show/Note", skin.note);
                Pic(PrizePage + "Show/Picture", skin.cardArt != null ? skin.cardArt : skin.portrait);
                Show(PrizePage + "Show/Check", PlayerProfile.SkinOwned(skin));
            }
            PaintStars(PrizePage + "Have", stars, next);
            Txt(PrizePage + "Have/Stars", stars.ToString());
            Txt(PrizePage + "Rule2/Label", PlayerProfile.EventFirstWin ? "FIRST WIN TODAY" : "FIRST WIN: DONE");
            for (int i = 0; i < PlayerProfile.EventSteps; i++)
            {
                string cell = PrizePage + "S" + i;
                PlayerProfile.EventReward(i, out var kind, out int amount);
                bool taken = PlayerProfile.EventTaken(i), can = PlayerProfile.EventReady(i), star = IsStar(kind);
                Txt(cell + "/Need/Count", PlayerProfile.EventNeed(i).ToString());
                Pic(cell + "/Icon", Icon(kind, amount));
                if (T(cell + "/Icon") is RectTransform picture)
                {
                    picture.sizeDelta = Vector2.one * (star ? 150f : kind == PassRewardKind.Pack ? 122f : 96f);
                    picture.anchoredPosition = new Vector2(0f, star ? 16f : 10f);
                }
                Txt(cell + "/Amount", star ? "SKIN" : kind == PassRewardKind.Pack ? "x" + amount : amount.ToString("N0"));
                Pic(cell, can ? goldCell : star ? paidCell : navyCell);
                Show(cell + "/Ready", can);
                Show(cell + "/Claim", can);
                Show(cell + "/Amount", !can);
                Show(cell + "/Done", taken && !_stampLater.Contains(cell));
                var group = T(cell);
                if (group && group.TryGetComponent<CanvasGroup>(out var fade)) fade.alpha = taken ? 0.55f : can || i == next || star ? 1f : 0.85f;
            }
            Txt(PrizePage + "Go/Label", ready > 0 ? "CLAIM ALL  (" + ready + ")" : "PLAY " + GameEvent.Name);
            Pic(PrizePage + "Go", ready > 0 ? upgradeReady : seasonGold);
        }

        void PaintStars(string bar, int stars, int next)
        {
            int from = next > 0 ? PlayerProfile.EventNeed(next - 1) : 0;
            Bar(bar + "/Bar/Fill", next < 0 ? 1f : (stars - from) / (float)Mathf.Max(1, PlayerProfile.EventNeed(next) - from));
            Txt(bar + "/Bar/Count", next < 0 ? "ALL PRIZES WON" : stars + " / " + PlayerProfile.EventNeed(next));
        }
    }
}
