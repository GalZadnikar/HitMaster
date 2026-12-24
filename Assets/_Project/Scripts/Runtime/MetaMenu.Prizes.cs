using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // The event's prizes: a button on the home screen below the packs, with the time that is left, and the window it opens. Stars come
    // from every duel of the event (PlayerProfile.Event). Built by ProModes (HitMaster > Refresh Mode Window).
    public partial class MetaMenu
    {
        const string EventTile = "Home/Event", PrizePage = "Prizes/Panel/";

        void WirePrizes()
        {
            Click(EventTile, OpenPrizes);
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
            GameEvent.Seen();
            Show("Prizes", true);
            PaintPrizes();
            StartCoroutine(PopUp(PrizePage.TrimEnd('/')));
        }

        void ClosePrizes() => Show("Prizes", false);

        /// <summary>A window comes in a little too big and settles.</summary>
        IEnumerator PopUp(string path)
        {
            var panel = T(path);
            if (panel == null) yield break;
            for (float t = 0f; t < 1f && panel.gameObject.activeInHierarchy; t += Time.unscaledDeltaTime / 0.26f)
            {
                panel.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, Overshoot(t));
                yield return null;
            }
            panel.localScale = Vector3.one;
        }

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

        /// <summary>CLAIM ALL while something waits, otherwise straight into a duel of the event.</summary>
        void PrizeButton()
        {
            if (PlayerProfile.EventToClaim == 0) { PlayEvent(); return; }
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

        void PlayEvent()
        {
            if (Guest) { Toast("The host picks the mode"); return; }
            if (InParty && _partySize > 2) { Toast(GameEvent.Name + " is for two players"); return; }
            ClosePrizes();
            if (_mode != Special || InParty)
            {
                Keep(Special);
                Refresh();
            }
            Play();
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
            OpenPrizes();
        }

        // ---- painting

        void PaintPrizes()
        {
            int stars = PlayerProfile.EventStars, next = PlayerProfile.EventNext, ready = PlayerProfile.EventToClaim;
            bool open = GameEvent.Open && GameEvent.Unlocked;
            int look = Skins.Find(GameEvent.Skin);
            var skin = look > 0 ? Skins.Get(look) : null;
            PaintEventTile(open, ready, skin);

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
                bool taken = PlayerProfile.EventTaken(i), can = PlayerProfile.EventReady(i);
                Txt(cell + "/Need/Count", PlayerProfile.EventNeed(i).ToString());
                if (i == PlayerProfile.EventSteps - 1) { PaintLastPrize(cell, kind, amount, can, taken); continue; }
                Pic(cell + "/Icon", Icon(kind));
                if (T(cell + "/Icon") is RectTransform picture) picture.sizeDelta = Vector2.one * (kind == PassRewardKind.Pack ? 122f : 96f);
                Txt(cell + "/Amount", kind == PassRewardKind.Pack ? "x" + amount : amount.ToString("N0"));
                Pic(cell, can ? goldCell : navyCell);
                Show(cell + "/Ready", can);
                Show(cell + "/Claim", can);
                bool gone = Taken(cell, taken);
                Show(cell + "/Amount", !can && !gone);
                if (T(cell + "/Need") is Transform need && need.TryGetComponent<CanvasGroup>(out var fade)) fade.alpha = gone ? 0.5f : 1f;
            }
            Txt(PrizePage + "Go/Label", ready > 0 ? "CLAIM ALL  (" + ready + ")" : "PLAY " + GameEvent.Name);
            Pic(PrizePage + "Go", ready > 0 ? upgradeReady : seasonGold);
        }

        /// <summary>The skin on its own golden card. When it is won it stays as bright as it is, with a check mark; whoever had it before gets gems.</summary>
        void PaintLastPrize(string cell, PassRewardKind kind, int amount, bool can, bool taken)
        {
            var card = T(cell);
            if (card == null) return;
            var skin = kind == PassRewardKind.Look ? Skins.Get(amount) : null;
            var tier = skin != null ? skin.tier : SkinTier.Ultra;
            Show(cell + "/Pop", skin != null);
            Show(cell + "/Icon", skin == null);
            HeroBackdrop.On(card.Find("Art/Rays"), skin != null ? amount : Mathf.Max(0, Skins.Find(GameEvent.Skin)));
            if (card.TryGetComponent<RarityFrame>(out var frame)) frame.Show(tier);
            if (skin != null) HeroPop.On(card, Skins.Dress(amount));
            Txt(cell + "/Name", skin != null ? skin.displayName.ToUpperInvariant() : amount.ToString("N0"));
            Txt(cell + "/Note", skin != null ? SkinTiers.Of(tier).name + " SKIN" : "GEMS");
            Show(cell + "/Name", !can);
            Show(cell + "/Note", !can);
            Show(cell + "/Claim", can);
            Show(cell + "/Selected", can);
            Show(cell + "/Check", taken && !_stampLater.Contains(cell));
        }

        /// <summary>
        /// The button on the home screen. It is only there while the event is, and not in a party of three or four: they can't play it,
        /// and one of them stands there.
        /// </summary>
        void PaintEventTile(bool open, int ready, HeroSkin skin)
        {
            var tile = T(EventTile);
            if (tile == null) return;
            open &= _partySize <= 2;
            bool comes = open && !tile.gameObject.activeSelf;
            Show(EventTile, open);
            if (!open) return;
            if (comes && _tab == Home) tile.localScale = Vector3.one * 0.6f; // UiPress lets it grow
            // it always looks the same and stays still; prizes that wait are only a number on it
            bool face = skin != null && !PlayerProfile.SkinOwned(skin); // whoever has him already sees the gate
            Pic(EventTile + "/Icon", face ? skin.portrait : eventIcon);
            if (T(EventTile + "/Icon") is RectTransform picture) picture.sizeDelta = Vector2.one * (face ? 152f : 134f);
            Txt(EventTile + "/Label", GameEvent.Name);
            Txt(EventTile + "/Time", GameEvent.Clock);
            Paint(EventTile + "/Front/Clock", GameEvent.Ending ? lateTop : tileTop, GameEvent.Ending ? lateLow : tileLow);
            Alert(EventTile + "/Alert", ready > 0 ? ready.ToString() : null);
            Show(EventTile + "/New", ready == 0 && GameEvent.News);
        }

        void PaintStars(string bar, int stars, int next)
        {
            int from = next > 0 ? PlayerProfile.EventNeed(next - 1) : 0;
            Bar(bar + "/Bar/Fill", next < 0 ? 1f : (stars - from) / (float)Mathf.Max(1, PlayerProfile.EventNeed(next) - from));
            Txt(bar + "/Bar/Count", next < 0 ? "ALL PRIZES WON" : stars + " / " + PlayerProfile.EventNeed(next));
        }
    }
}
