using System.Collections;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The bonus boxes of the hero that is looked at: the three boxes that fall on his side in a match stand on the beach (BoxStage).
    // Tap a box, then tap what should be in it. What is in another box already changes places with it.
    // The window is made by ProLevelUp (HitMaster > Refresh Upgrade Screens).
    public partial class MetaMenu
    {
        [Header("Bonus boxes")]
        [Tooltip("One per BonusType, in that order (white, they get their colour here).")]
        public Sprite[] bonusIcons = new Sprite[0];
        public Sprite boxIcon, boostStar;

        const string BoxPanel = "Box/Panel/", BoxTray = BoxPanel + "Tray/";
        const int BoxChoices = 6;
        readonly int[] _inBox = new int[BoxBonuses.Slots];
        int _boxAt, _boxNew = BoxChoices;
        BoxStage _boxes;
        Coroutine _boxFly;

        void WireBox()
        {
            for (int i = 0; i < BoxBonuses.Slots; i++)
            {
                int slot = i;
                Click(BoxPanel + "View/B" + i, () => ChooseBox(slot));
            }
            for (int i = 0; i < BoxChoices; i++)
            {
                int choice = i;
                Click(BoxTray + "C" + i, () => TapChoice(choice));
            }
            Click("Box/Dim", CloseBox);
            Click(BoxPanel + "Close", CloseBox);
            var view = T(BoxPanel + "View");
            if (!view || !view.TryGetComponent(out _boxes)) return;
            _boxes.Turned = PaintTag;
            _boxes.Landed = i =>
            {
                if (packOpening != null) Sound(packOpening.impact, 0.3f, 1.15f + 0.08f * i);
                Haptics.Play(HapticKind.Light);
            };
        }

        Sprite BonusIcon(BonusType type, ChampionDef def) =>
            type == BonusType.Special && def != null && def.specialIcon != null ? def.specialIcon : (int)type < bonusIcons.Length ? bonusIcons[(int)type] : null;
        static Color BonusColor(BonusType type, ChampionDef def) => type == BonusType.Special && def != null && def.specialIcon != null ? def.color : Bonus.Color(type);

        /// <summary>What is in one of the three boxes.</summary>
        BonusType InBox(int slot)
        {
            var choices = BoxBonuses.Choices(Champions.Get(_viewed));
            return choices[Mathf.Clamp(_inBox[slot], 0, choices.Length - 1)];
        }
        Color BoxColor(int slot) => BonusColor(InBox(slot), Champions.Get(_viewed));

        void OpenBox()
        {
            var def = Champions.Get(_viewed);
            BoxBonuses.Picked(def, PlayerProfile.LoadoutOf(_viewed), _inBox);
            _boxAt = 0;
            // what was opened since the last visit is marked this once
            _boxNew = PlayerProfile.BoxNews(_viewed) ? BoxBonuses.Open(def, PlayerProfile.LoadoutOf(_viewed)) - 1 : BoxChoices;
            PlayerProfile.BoxLookedAt(_viewed);
            Show(BoxPanel + "Fly", false);
            for (int i = 0; i < BoxBonuses.Slots; i++) PaintTag(i);
            PaintBox();
            Show("Box", true);
            if (_boxes == null) return;
            _boxes.Choose(0);
            _boxes.Drop(BoxColor);
        }

        void CloseBox()
        {
            LandFly();
            Show("Box", false);
        }

        /// <summary>The badge over a box.</summary>
        void PaintTag(int slot)
        {
            string icon = BoxPanel + "View/T" + slot + "/Icon";
            Pic(icon, BonusIcon(InBox(slot), Champions.Get(_viewed)));
            Tint(icon, BoxColor(slot));
        }

        void PaintBox()
        {
            var def = Champions.Get(_viewed);
            var with = PlayerProfile.LoadoutOf(_viewed);
            var choices = BoxBonuses.Choices(def);
            bool own = PlayerProfile.Owned(_viewed);
            string who = def.displayName.ToUpperInvariant();
            Txt(BoxPanel + "Title", who + "'S BOXES");

            for (int i = 0; i < BoxBonuses.Slots; i++)
            {
                string plate = BoxPanel + "View/N" + i;
                bool on = i == _boxAt;
                Txt(plate + "/Label", BoxBonuses.Name(InBox(i), def));
                Paint(plate, on ? new Color(1f, 0.84f, 0.23f) : new Color(0.13f, 0.2f, 0.47f), on ? new Color(1f, 0.6f, 0.12f) : new Color(0.07f, 0.11f, 0.29f));
            }

            // ---- the tray belongs to the chosen box: its arrow points there
            var view = T(BoxPanel + "View") as RectTransform;
            float x = view ? BoxStage.SlotX(_boxAt, view.rect.height) : 0f;
            foreach (string arrow in new[] { BoxPanel + "Arrow", BoxTray + "Arrow" }) if (T(arrow) is RectTransform r) r.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
            var now = InBox(_boxAt);
            Txt(BoxTray + "Name", BoxBonuses.Name(now, def));
            Tint(BoxTray + "Name", BonusColor(now, def));
            Txt(BoxTray + "Body", Hero != null ? BoxBonuses.Text(now, def, Hero) : "");
            Txt(BoxTray + "Hint", own ? "TAP ONE TO PUT IT IN THIS BOX" : "UNLOCK " + who + " TO CHANGE HIS BOXES");

            int all = Mathf.Min(choices.Length, BoxChoices);
            for (int i = 0; i < BoxChoices; i++)
            {
                string card = BoxTray + "C" + i;
                Show(card, i < all);
                if (i >= all) continue;
                bool open = BoxBonuses.IsOpen(i, with), here = i == _inBox[_boxAt], other = !here && System.Array.IndexOf(_inBox, i) >= 0;
                int row = i / 3, inRow = Mathf.Min(3, all - row * 3);
                Place(card, new Vector2((i % 3 - (inRow - 1) * 0.5f) * 304f, ((RectTransform)T(card)).anchoredPosition.y));
                Pic(card + "/Icon", BonusIcon(choices[i], def));
                Tint(card + "/Icon", open ? BonusColor(choices[i], def) : new Color(0.42f, 0.47f, 0.66f));
                Txt(card + "/Name", BoxBonuses.Name(choices[i], def));
                Tint(card + "/Name", open ? Color.white : new Color(0.62f, 0.68f, 0.86f));
                Place(card + "/Name", new Vector2(56f, open ? 2f : 22f));
                Show(card + "/On", here);
                Show(card + "/Check", here);
                Show(card + "/Used", other);
                Show(card + "/Need", !open);
                Txt(card + "/Need/Number", PlayerProfile.PowerAt(BoxBonuses.OpenLevel(i)).ToString());
                Show(card + "/New", open && i == _boxNew && !here && !other);
            }
        }

        void ChooseBox(int slot)
        {
            if (slot != _boxAt) LandFly();
            _boxAt = slot;
            if (_boxes != null) _boxes.Choose(slot);
            Haptics.Play(HapticKind.Light);
            PaintBox();
        }

        void TapChoice(int choice)
        {
            var def = Champions.Get(_viewed);
            string card = BoxTray + "C" + choice;
            if (!PlayerProfile.Owned(_viewed)) { Refuse(card, "Unlock " + def.displayName + " first"); return; }
            if (!BoxBonuses.IsOpen(choice, PlayerProfile.LoadoutOf(_viewed))) { Refuse(card, "Opens at power " + PlayerProfile.PowerAt(BoxBonuses.OpenLevel(choice))); return; }
            LandFly();
            if (_inBox[_boxAt] == choice)
            {
                if (_boxes != null) _boxes.Choose(_boxAt);
                Haptics.Play(HapticKind.Light);
                return;
            }
            int other = System.Array.IndexOf(_inBox, choice);
            if (other >= 0) _inBox[other] = _inBox[_boxAt]; // the two change places
            _inBox[_boxAt] = choice;
            PlayerProfile.PickBoxes(_viewed, _inBox);
            PaintBox();
            if (Net != null && _viewed == Selected) Net.SendMyHero();
            _boxFly = StartCoroutine(PutIn(card, _boxAt, other));
        }

        /// <summary>The picture flies from its card into the box, which jumps and comes down with it.</summary>
        IEnumerator PutIn(string card, int slot, int other)
        {
            const string fly = BoxPanel + "Fly";
            Haptics.Play(HapticKind.Light);
            Transform picture = T(fly), from = T(card + "/Icon"), to = T(BoxPanel + "View/T" + slot);
            if (picture && from && to)
            {
                Pic(fly, BonusIcon(InBox(slot), Champions.Get(_viewed)));
                Tint(fly, BoxColor(slot));
                Show(fly, true);
                Vector3 a = from.position, b = to.position - (to.position - from.position).normalized * 20f;
                for (float t = 0f; t < 1f; t += Mathf.Min(0.05f, Time.unscaledDeltaTime) / 0.24f)
                {
                    picture.position = Vector3.LerpUnclamped(a, b, t * t);
                    picture.localScale = Vector3.one * (1f + 0.5f * Mathf.Sin(t * Mathf.PI));
                    yield return null;
                }
                Show(fly, false);
            }
            _boxFly = null;
            if (packOpening != null) Sound(packOpening.chime, 0.5f, 1.25f);
            Haptics.Play(HapticKind.Medium);
            if (_boxes == null) { PaintTag(slot); if (other >= 0) PaintTag(other); yield break; }
            _boxes.Change(slot, BoxColor(slot));
            if (other >= 0) _boxes.Change(other, BoxColor(other));
        }

        /// <summary>Something else was tapped while a picture was in the air: everything is where it belongs at once.</summary>
        void LandFly()
        {
            if (_boxFly == null) return;
            StopCoroutine(_boxFly);
            _boxFly = null;
            Show(BoxPanel + "Fly", false);
            for (int i = 0; i < BoxBonuses.Slots; i++)
            {
                PaintTag(i);
                if (_boxes != null) _boxes.Set(i, BoxColor(i));
            }
        }
    }
}
