using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The ways around in the menu. BACK is at the bottom on the left of every page, where the thumb is, and goes one step back. On the pages
    // of one hero HOME is beside it. Nothing of that is at the top any more (players didn't find it there). And on the home screen HEROES,
    // beside PLAY, with INVITE at the side in its old place.
    // BuildMenu calls PageKeys at its end; the menu item does the same to a menu that is there already.
    internal static partial class ProLobby
    {
        const float KeyLeft = 24, KeyRight = 1056, KeyWide = 128, KeyGap = 10;

        [MenuItem("HitMaster/Refresh Menu Keys (back, home, heroes)")]
        public static void RefreshKeys()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var menu = Object.FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !menu)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to refresh the keys of the menu.");
                return;
            }
            PageKeys(menu.transform);
            var home = menu.transform.Find("Home");
            foreach (string name in new[] { "Heroes", "Heroes glow", "Invite" }) Clear(home, name);     // (there was a glow until 25 Dec)
            HeroesKeys(menu);
            HomeInvite(home);
            HomeHeroes(home);
            // in the same order as BuildMenu makes them
            home.Find("Invite").SetSiblingIndex(home.Find("Shop").GetSiblingIndex() + 1);
            home.Find("Heroes").SetSiblingIndex(home.Find("Play").GetSiblingIndex() + 1);
            foreach (string name in new[] { "Heroes", "Invite" }) AddPressFeel(home.Find(name));
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        /// <summary>From 'left' to 'right' in a row of keys at the bottom (0 to 1080 across the page).</summary>
        static void Span(Transform key, float left, float right, float y, float h)
        {
            var r = (RectTransform)key;
            r.anchorMin = r.anchorMax = Bottom;
            r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = new Vector2(right - left, h);
            r.anchoredPosition = new Vector2((left + right) * .5f - 540, y);
        }

        static void PageKey(Transform page, string name, string icon, string word, int place, float y, float h)
        {
            Clear(page, name);
            var key = Img(page, name, "Button/Button01_225_Blue", Bottom, 0, y, KeyWide, h);
            float left = KeyLeft + place * (KeyWide + KeyGap);
            Span(key.transform, left, left + KeyWide, y, h);
            Press(key);
            Img(key.transform, "Icon", "IconMisc/" + icon, Middle, 0, 22, 62, 62).preserveAspect = true;
            Txt(key.transform, "Label", word, 29, Middle, 0, -h * .5f + 40, KeyWide - 12, 38);
            AddPressFeel(key.transform);
        }

        /// <summary>The first free place in the row, right of BACK (and HOME).</summary>
        static float After(int keys) => KeyLeft + keys * (KeyWide + KeyGap);

        static void PageKeys(Transform meta)
        {
            void Back(string page, float y, float h) => PageKey(meta.Find(page), "BackKey", "Icon_PictoIcon_Back", "BACK", 0, y, h);
            void Home(string page, float y, float h) => PageKey(meta.Find(page), "HomeKey", "Icon_PictoIcon_Home", "HOME", 1, y, h);

            // ---- the pages of one hero: back, home, and what there is to do
            var hero = meta.Find("Hero");
            Back("Hero", 138, 190);
            Home("Hero", 138, 190);
            float from = After(2), split = from + 284;
            Span(hero.Find("Select"), from, split, 138, 190);
            Fit(hero.Find("Select/Label"), 236, 62, 36);
            Span(hero.Find("Upgrade"), split + KeyGap, KeyRight, 138, 190);
            Span(hero.Find("Upgrade glow"), split + KeyGap - 53, KeyRight + 53, 138, 296);
            float wide = KeyRight - split - KeyGap;
            var up = hero.Find("Upgrade");
            Fit(up.Find("Label"), wide - 70, 70, 40);
            foreach (string side in new[] { "Cards", "Coins" })
            {
                bool left = side == "Cards";
                var box = (RectTransform)up.Find(side);
                box.anchoredPosition = new Vector2(left ? -109 : 109, box.anchoredPosition.y);
                box.sizeDelta = new Vector2(208, 60);
                ((RectTransform)box.Find("Icon")).anchoredPosition = new Vector2(-74, 0);
                var count = (RectTransform)box.Find("Count");
                count.sizeDelta = new Vector2(138, 56);
                count.anchoredPosition = new Vector2(left ? 32 : 28, 0);
                Fit(count, 138, 44, 28);
            }
            Fit(up.Find("Prize"), wide - 60, 36, 20);
            var ribbon = up.Find("New").GetComponent<UiShape>();
            ribbon.rectTransform.sizeDelta = new Vector2(wide - 26, 58);
            ((RectTransform)ribbon.transform.Find("Star")).anchoredPosition = new Vector2(-(wide - 26) * .5f + 14, 6);
            Fit(ribbon.transform.Find("Label"), wide - 100, 36, 24);

            Back("Skins", 138, 190);
            Home("Skins", 138, 190);
            Span(meta.Find("Skins/Wear"), from, KeyRight, 138, 190);
            Fit(meta.Find("Skins/Wear/Label"), KeyRight - from - 80, 74, 40);

            // ---- lists with a key of their own at the bottom
            foreach (string page in new[] { "Quests", "Rank" })
            {
                Back(page, 122, 166);
                Span(meta.Find(page + "/Claim"), After(1), KeyRight, 122, 166);
                Fit(meta.Find(page + "/Claim/Label"), 840, 70, 44);
            }
            Back("Pass", 122, 166);
            float half = (KeyRight - After(1) - KeyGap) * .5f;
            Span(meta.Find("Pass/Claim"), After(1), After(1) + half, 122, 166);
            Fit(meta.Find("Pass/Claim/Label"), half - 24, 58, 34);
            Span(meta.Find("Pass/Premium"), KeyRight - half, KeyRight, 122, 166);
            ((RectTransform)meta.Find("Pass/Premium/Ticket")).anchoredPosition = new Vector2(-half * .5f + 78, 8);
            var words = (RectTransform)meta.Find("Pass/Premium/Label");
            words.anchoredPosition = new Vector2(52, 8);
            Fit(words, half - 140, 48, 30);

            // ---- lists that run to the bottom: the key floats over them, and the last row can be pulled up above it
            foreach (string page in new[] { "Heroes", "Shop" })
            {
                var at = meta.Find(page);
                foreach (string part in new[] { "Foot shade", "Foot" }) Clear(at, part);
                // dark behind the key, and soft above it (that plate is upside down: a plate can only fade towards its lower edge)
                var shade = Plate(at, "Foot shade", Bottom, 0, 190, 3000, 260, Hex("0b1548f5"), Hex("0b154800"), 0, 0, 0, 0, 0);
                shade.rectTransform.localEulerAngles = new Vector3(0, 0, 180);
                Plate(at, "Foot", Bottom, 0, -140, 3000, 400, Hex("0b1548f5"), Hex("0b1548ff"), 0, 0, 0, 0, 0);
                Back(page, 122, 166);
                var list = at.Find("View/Content").GetComponent<LayoutGroup>();
                list.padding.bottom = page == "Shop" ? 270 : 230;
                EditorUtility.SetDirty(list);
            }

            // ---- on top only the name of the page
            var top = meta.Find("Top");
            Clear(top, "All");
            var name = top.Find("Back");
            Clear(name, "Button");
            if (name.TryGetComponent<Button>(out var button)) Object.DestroyImmediate(button);
            if (name.TryGetComponent<UiPress>(out var press)) Object.DestroyImmediate(press);
            if (name.TryGetComponent<Image>(out var field)) field.raycastTarget = false;
            var title = (RectTransform)name.Find("Title");
            title.anchoredPosition = new Vector2(4, 2);
            title.sizeDelta = new Vector2(408, 76);
        }

        /// <summary>A text of at most this size that gets smaller when it is too long.</summary>
        static void Fit(Transform text, float w, float most, float least)
        {
            var t = text.GetComponent<TMP_Text>();
            t.rectTransform.sizeDelta = new Vector2(w, t.rectTransform.sizeDelta.y);
            t.enableAutoSizing = true;
            t.fontSizeMin = least;
            t.fontSizeMax = most;
            t.textWrappingMode = t.text.Contains("\n") ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            EditorUtility.SetDirty(t);
        }

        /// <summary>INVITE is a side button like SHOP and QUESTS. It says PARTY 2/4 or ROOM OPEN too (MetaMenu.PaintParty).</summary>
        static void HomeInvite(Transform home)
        {
            SideTile(home, "Invite", false, SideLow, "Icon_ItemIcons/128/Icon_Friends", 112, 112, "INVITE");
            Fit(home.Find("Invite/Label"), TileW - 26, 30, 20);
        }

        /// <summary>Chopper's card before two others, flat like the icon set (Tools/draw_heroes_icon.py).</summary>
        const string HeroesIcon = "Assets/_Project/Art/Breakwater/LeagueUI/HeroesIcon.png";

        static void HeroesKeys(MetaMenu menu)
        {
            menu.heroesKey = Spr("Button/Button01_225_Blue");
            menu.heroesKeyUp = Spr("Button/Button01_225_Purple");
        }

        /// <summary>
        /// HEROES, the second largest key of the home screen: beside PLAY, where the thumb is. While a power-up waits for one of the heroes it
        /// turns pink, says so and calls (MetaMenu.PaintHome). No light around it: at the edge of the screen that only looked blurred.
        /// </summary>
        static void HomeHeroes(Transform home)
        {
            const float w = 348, h = 200;
            AsSprite(HeroesIcon);
            var key = Img(home, "Heroes", "Button/Button01_225_Blue", Bottom, -342, 138, w, h);
            Press(key);
            // the cards stand out over the upper edge, their feet are behind the word
            var icon = Img(key.transform, "Icon", HeroesIcon, Middle, 0, 27, 233, 175);
            Txt(key.transform, "Label", "HEROES", 52, Middle, 0, -52, 320, 62);
            Fit(key.transform.Find("Label"), w - 40, 52, 36);       // "POWER-UP!" is longer than "HEROES"
            AlertDot(key.transform, 158, 86).gameObject.SetActive(false);
            var calls = key.gameObject.AddComponent<UiAlive>();     // a power-up waits for one of them
            calls.hop = icon.rectTransform;
            calls.on = false;
        }
    }
}
