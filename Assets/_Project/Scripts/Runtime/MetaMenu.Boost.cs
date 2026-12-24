using System.Collections;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The power-ups of the hero that is looked at: four steps on top, below them the one that is chosen, with one or two big cards.
    // Picking one is a reward: the card bursts, the hero lights up, and the picture flies to its place on the hero's page.
    // The window is made by ProMeta (MenuBoost), the cards by ProLevelUp (OptionCard).
    public partial class MetaMenu
    {
        const string BoostPanel = "Boost/Panel/", BoostTray = BoostPanel + "Tray/";
        static readonly Color BlueHigh = new Color(0.3f, 0.62f, 1f), BlueLow = new Color(0.09f, 0.25f, 0.76f), VioletHigh = new Color(0.72f, 0.44f, 1f), VioletLow = new Color(0.32f, 0.12f, 0.7f),
            UltiHigh = new Color(0.47f, 0.19f, 0.72f), UltiLow = new Color(0.14f, 0.04f, 0.32f), DimHigh = new Color(0.16f, 0.25f, 0.56f), DimLow = new Color(0.08f, 0.13f, 0.34f);
        bool _picking;

        /// <summary>From the badges on the hero's page. One that waits to be picked opens like a present.</summary>
        void OpenBoost(int step)
        {
            if (_leveling || _picking) return;
            if (PlayerProfile.Owned(_viewed) && PlayerProfile.StepOpen(_viewed, step) && Boosts.Chosen(Champions.Get(_viewed), PlayerProfile.LoadoutOf(_viewed), step) == 0)
            {
                StartCoroutine(PickWaiting(_viewed, step));
                return;
            }
            _boost = step;
            PaintBoost();
            Show("Boost", true);
        }

        void LookAtStep(int step)
        {
            if (_picking) return;
            _boost = step;
            Haptics.Play(HapticKind.Light);
            PaintBoost();
        }

        void CloseBoost()
        {
            if (!_picking) Show("Boost", false);
        }

        /// <summary>Books the option and dresses the hero in it. The page repaints itself.</summary>
        void PickBoost(int option)
        {
            if (!PlayerProfile.PickBoost(_viewed, _boost, option)) return;
            if (Hero != null)
            {
                ShowHero(_viewed);
                Hero.Punch(0.22f, 0.4f);
            }
            if (Net != null && _viewed == Selected) Net.SendMyHero();
        }

        void TapOption(int option)
        {
            var def = Champions.Get(_viewed);
            string card = BoostTray + "O" + (option - 1);
            if (_picking) return;
            if (!PlayerProfile.Owned(_viewed)) { Refuse(card, "Unlock " + def.displayName + " first"); return; }
            if (!PlayerProfile.StepOpen(_viewed, _boost)) { Refuse(card, "Opens at power " + PlayerProfile.PowerAt(Boosts.Levels[_boost])); return; }
            int now = Boosts.Chosen(def, PlayerProfile.LoadoutOf(_viewed), _boost);
            if (now == option || Boosts.Single(def, _boost))
            {
                if (RewardFly.Instance != null) RewardFly.Instance.Kick(T(card), 0.05f);
                Haptics.Play(HapticKind.Light);
                return;
            }
            StartCoroutine(Picked(card, option, now == 0));
        }

        /// <summary>The card that was picked bursts. The first time the window makes room for the hero, who wears it now.</summary>
        IEnumerator Picked(string card, int option, bool first)
        {
            _picking = true;
            PickBoost(option);
            string other = BoostTray + "O" + (2 - option);
            Celebrate(card, BoostPanel + "Burst");
            float stay = first ? 0.85f : 0.45f;
            for (float t = 0f; t < stay; t += Dt)
            {
                PaintPicked(card, other, t);
                yield return null;
            }
            Size(card, 1f);
            Size(other, 1f);
            Glare(card + "/Flash", Color.white, 0f);
            _picking = false;
            if (!first) yield break;
            Show("Boost", false);
            Wear(_boost);
        }

        /// <summary>Stars, sound and a stamp for the card that was just picked.</summary>
        void Celebrate(string card, string burst)
        {
            Transform at = T(card + "/Icon"), stars = T(burst);
            if (at && stars && stars.TryGetComponent<UiBurst>(out var fire))
            {
                stars.position = at.position;
                fire.Fire(Golden, Violet);
            }
            if (RewardFly.Instance != null) RewardFly.Instance.Stamp(T(card + "/Check"));
            Haptics.Play(HapticKind.Success);
            if (packOpening == null) return;
            Sound(packOpening.burst, 0.55f, 1.2f);
            Sound(packOpening.chime, 0.7f, 1.5f);
        }

        /// <summary>The picked card jumps and flashes, the other one steps back.</summary>
        void PaintPicked(string card, string other, float t)
        {
            Size(card, 1f + 0.15f * Mathf.Exp(-5.5f * t) * Mathf.Cos(17f * t) + 0.03f * Ease(t / 0.3f));
            Size(other, 1f - 0.07f * Ease(t / 0.2f));
            Glare(card + "/Flash", Color.white, 0.85f * Mathf.Pow(1f - Mathf.Clamp01(t / 0.32f), 2f));
        }

        /// <summary>The hero puts it on: light and stars around him, and the picture flies to its place at the side.</summary>
        void Wear(int step)
        {
            string badge = "Hero/Boosts/B" + step;
            var def = Champions.Get(_viewed);
            var option = Boosts.Of(def, step)[Mathf.Max(0, Boosts.Chosen(def, PlayerProfile.LoadoutOf(_viewed), step) - 1)];
            Effects(powerEffects);
            if (Hero != null) Hero.Punch(0.42f, 0.55f);
            CheerNow();
            Haptics.Play(HapticKind.Heavy);
            if (packOpening != null) Sound(packOpening.burst, 0.6f, 1.1f);
            Vector2 middle = Vector2.zero;
            var stars = T("Hero/Burst") as RectTransform;
            if (stars)
            {
                if (Hero != null) UiUtil.WorldToOverlay(_view, (RectTransform)stars.parent, Hero.transform.position + Vector3.up * 1.05f, out middle);
                stars.anchoredPosition = middle;
                if (stars.TryGetComponent<UiBurst>(out var fire)) fire.Fire(Golden, Violet);
            }
            var fly = RewardFly.Instance;
            if (fly == null || !T(badge)) return;
            fly.Send(BoostIcon(option), stars ? stars.position : T(badge).position, T(badge), 1, 190f, left =>
            {
                fly.Kick(T(badge), 0.55f);
                Haptics.Play(HapticKind.Medium);
                if (packOpening != null) Sound(packOpening.chime, 0.6f, 1.3f);
            });
        }

        // ------------------------------------------------------------------ painting

        /// <summary>One step: locked (the power it takes), open with nothing picked (a red dot), or the picture of what was picked.</summary>
        void BoostBadge(string path, int step, ChampionDef def, int hero)
        {
            bool open = PlayerProfile.StepOpen(hero, step);
            int option = Boosts.Chosen(def, PlayerProfile.LoadoutOf(hero), step);
            Show(path + "/On", option > 0);
            Show(path + "/Need", !open);
            Show(path + "/Alert", open && option == 0 && PlayerProfile.Owned(hero));
            Txt(path + "/Need/Number", PlayerProfile.PowerAt(Boosts.Levels[step]).ToString());
            Pic(path + "/Icon", BoostIcon(Boosts.Of(def, step)[Mathf.Max(0, option - 1)]));
            Tint(path + "/Icon", option > 0 ? Color.white : new Color(0.5f, 0.55f, 0.72f, 0.8f));
        }

        void PaintBoost()
        {
            var def = Champions.Get(_viewed);
            bool own = PlayerProfile.Owned(_viewed);
            Txt(BoostPanel + "Title", def.displayName.ToUpperInvariant() + "'S POWER-UPS");
            for (int i = 0; i < Boosts.Steps; i++)
            {
                BoostBadge(BoostPanel + "B" + i, i, def, _viewed);
                Show(BoostPanel + "B" + i + "/Focus", i == _boost);
                Size(BoostPanel + "B" + i, i == _boost ? 1.12f : 0.92f);
                bool open = own && PlayerProfile.StepOpen(_viewed, i);
                Paint(BoostPanel + "L" + i, open ? new Color(0.86f, 0.36f, 1f) : new Color(0.1f, 0.15f, 0.36f), open ? new Color(0.6f, 0.18f, 0.9f) : new Color(0.07f, 0.1f, 0.26f));
            }
            // the tray belongs to the step above it: its arrow points there
            bool ulti = _boost == Boosts.UltiStep && !def.noUlti;
            Color high = ulti ? new Color(0.36f, 0.15f, 0.58f) : new Color(0.13f, 0.216f, 0.5f), low = ulti ? new Color(0.12f, 0.05f, 0.28f) : new Color(0.078f, 0.133f, 0.353f);
            foreach (string arrow in new[] { BoostPanel + "Arrow", BoostTray + "Arrow" })
            {
                if (T(arrow) is RectTransform a && T(BoostPanel + "B" + _boost) is RectTransform badge) a.anchoredPosition = new Vector2(badge.anchoredPosition.x, a.anchoredPosition.y);
                Paint(arrow, high, high);
            }
            Paint(BoostPanel + "Tray", high, low);

            var options = Boosts.Of(def, _boost);
            int picked = Boosts.Chosen(def, PlayerProfile.LoadoutOf(_viewed), _boost);
            bool ready = own && PlayerProfile.StepOpen(_viewed, _boost), two = options.Length > 1;
            Txt(BoostPanel + "Sub", two ? "PICK ONE OF TWO. SWITCH ANY TIME, FOR FREE." : "ONCE IT IS OPEN, IT WORKS IN EVERY MATCH.");
            Show(BoostTray + "Or", two);
            Show(BoostTray + "Ulti", ulti);
            for (int i = 0; i < 2; i++)
            {
                string card = BoostTray + "O" + i;
                Show(card, i < options.Length);
                if (i >= options.Length || !(T(card) is RectTransform box)) continue;
                box.anchoredPosition = new Vector2(two ? (i == 0 ? -232f : 232f) : 0f, box.anchoredPosition.y);
                PaintOption(card, options[i], i, ulti, ready && picked == i + 1, ready && two && picked > 0);
                Show(card + "/Pick", ready && two && picked != i + 1);
                Txt(card + "/Pick/Label", picked == 0 ? "PICK" : "SWITCH");
                Show(card + "/Active", ready && picked == i + 1);
                Show(card + "/Need", !ready);
                Txt(card + "/Need/Label", own ? "POWER " + PlayerProfile.PowerAt(Boosts.Levels[_boost]) : "LOCKED");
                Tint(card + "/Icon", ready || own ? Color.white : new Color(0.7f, 0.74f, 0.9f));
            }
        }

        /// <summary>One card: picture, name, what it does. 'on' = it is the one that counts; 'beaten' = the hero has the other one. 'option' null = only the card itself.</summary>
        void PaintOption(string card, BoostOption option, int side, bool ulti, bool on, bool beaten)
        {
            Show(card + "/Aura", on);
            Show(card + "/Glow", on);
            Show(card + "/Check", on);
            Color high = ulti ? UltiHigh : side == 0 ? BlueHigh : VioletHigh, low = ulti ? UltiLow : side == 0 ? BlueLow : VioletLow;
            if (beaten && !on) { high = DimHigh; low = DimLow; }
            Paint(card + "/Plate", high, low);
            Glare(card + "/Window/Rays", Color.white, beaten && !on ? 0.05f : 0.2f);
            Glare(card + "/Light", Color.white, beaten && !on ? 0.12f : 0.5f);
            Glare(card + "/Flash", Color.white, 0f);
            Show(card + "/Pick", false);
            Show(card + "/Active", false);
            Show(card + "/Need", false);
            if (option == null) return;
            Pic(card + "/Icon", BoostIcon(option));
            Tint(card + "/Icon", Color.white);
            Txt(card + "/Name", option.name);
            Txt(card + "/Body", option.text);
        }
    }
}
