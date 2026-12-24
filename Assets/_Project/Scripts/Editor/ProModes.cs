using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // CHOOSE MODE: the event on top as a big living card with its clock and a little film of its rule, then the two modes that
    // are always there, then the arena. And the bar on the home screen that opens it. What they do is in MetaMenu.Modes.
    internal static partial class ProLobby
    {
        const string WarpShot = "Assets/_Project/Art/Breakwater/WarpShot.png", WarpIcon = "Assets/_Project/Art/Breakwater/WarpIcon.png";

        /// <summary>Only the mode window, the bar on the home screen and the flight through the gate, without building the whole menu again.</summary>
        [MenuItem("HitMaster/Refresh Mode Window")]
        public static void RefreshModes()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var menu = Object.FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !menu)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to refresh the mode window.");
                return;
            }
            void Again(Transform parent, string name, int place, System.Action build)
            {
                var old = parent.Find(name);
                if (old)
                {
                    place = old.GetSiblingIndex();
                    Object.DestroyImmediate(old.gameObject);
                }
                build();
                var made = parent.Find(name);
                made.SetSiblingIndex(place);
                AddPressFeel(made);
            }
            var home = menu.transform.Find("Home");
            Again(home, "Event", home.Find("Pack").GetSiblingIndex() + 1, () => HomeEvent(home));
            Again(home, "Mode", home.childCount, () => HomeMode(home));
            Again(menu.transform, "Modes", menu.transform.childCount, () => MenuModes(Stretch(menu.transform, "Modes")));
            Again(menu.transform, "Prizes", menu.transform.Find("Modes").GetSiblingIndex() + 1, () => MenuPrizes(Stretch(menu.transform, "Prizes")));
            var popup = menu.transform.Find("Popup");
            Again(menu.transform, "Warp", popup ? popup.GetSiblingIndex() : menu.transform.childCount, () => MenuWarp(menu.transform));
            menu.transform.Find("Modes").gameObject.SetActive(false);
            menu.transform.Find("Prizes").gameObject.SetActive(false);
            menu.eventIcon = Spr(WarpIcon);
            ModeIcons(menu);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        /// <summary>The two signs of the bar on the home screen.</summary>
        static void ModeIcons(MetaMenu menu)
        {
            menu.duelIcon = Spr("IconMisc/Icon_ImageIcon_Knife_Battle");
            menu.arenaIcon = Spr("Icon_ItemIcons/128/Icon_Crown");
        }

        static Material WarpMaterial()
        {
            const string path = "Assets/_Project/Art/Breakwater/UiWarp.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(Shader.Find("HitMaster/UI Warp")), path);
            return mat;
        }

        static UiWarp Warp(Transform parent, string name, Vector2 centre, float zoom, float strength)
        {
            var warp = Stretch(parent, name).gameObject.AddComponent<UiWarp>();
            warp.material = WarpMaterial();
            warp.centre = centre;
            warp.zoom = zoom;
            warp.strength = strength;
            warp.raycastTarget = false;
            return warp;
        }

        /// <summary>A window with round corners that shows the flight through a gate.</summary>
        static Transform WarpWindow(Transform parent, string name, float w, float h, Vector2 centre, float zoom, float strength)
        {
            var window = Img(parent, name, "Frame/BasicFrame_Round20", Middle, 0, 0, w, h);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Warp(window.transform, "Light", centre, zoom, strength);
            return window.transform;
        }

        static UiShape Clock(Transform parent, string name, float x, float y, float w, float h, int size)
        {
            var plate = Plate(parent, name, Middle, x, y, w, h, Hex("33198f"), Hex("1c0d54"), 10, 0, 0, 10, 4);
            Img(plate.transform, "Icon", "Icon_ItemIcons/128/Icon_Stopwatch", Middle, -w * .5f + h * .52f, 3, h * 1.22f, h * 1.22f);
            var text = Txt(plate.transform, "Label", "ENDS IN 6d 23h", size, Middle, h * .42f, 1, w - h * 1.25f, h);
            text.enableAutoSizing = true;       // BACK IN and longer times
            text.fontSizeMin = size * .6f;
            text.fontSizeMax = size;
            return plate;
        }

        // ------------------------------------------------------------------ home screen

        static void HomeMode(Transform home)
        {
            AsSprite(WarpIcon);
            var mode = Frame(home, "Mode", Bottom, 0, 322, 1032, 128, Navy);
            Press(mode);
            // the event is chosen: the bar itself flies through the gate
            var space = Box(mode.transform, "Space", Middle, 0, 0, 1032, 128);
            Img(space, "Edge", "Frame/BasicFrame_Round20", Middle, 0, 0, 1040, 136, Hex("b46bff"));
            WarpWindow(space, "Window", 1028, 124, new Vector2(.075f, .5f), .62f, .55f);
            space.gameObject.SetActive(false);
            Img(mode.transform, "Icon", "IconMisc/Icon_ImageIcon_Knife_Battle", Middle, -440, 2, 100, 92);
            Img(mode.transform, "Gate", WarpIcon, Middle, -438, 8, 146, 146).gameObject.SetActive(false);
            Txt(mode.transform, "Name", "QUICK DUEL", 50, Middle, -140, 22, 460, 58, Color.white, Left);
            Txt(mode.transform, "Note", "1v1", 32, Middle, -140, -28, 460, 40, Sky, Left);
            Clock(mode.transform, "Clock", 72, 24, 262, 48, 30).gameObject.SetActive(false);
            Img(mode.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 262, 0, 60, 50);
            Txt(mode.transform, "Reward", "+15", 38, Middle, 296, 0, 180, 50, Yellow, TextAlignmentOptions.Right).rectTransform.pivot = new Vector2(.5f, .5f);
            var change = Img(mode.transform, "Change", "Button/Button01_175_Yellow", Middle, 448, 0, 96, 98);
            Img(change.transform, "Icon", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 4, 26, 46);
        }

        /// <summary>
        /// The event on the home screen, below the packs, for as long as it is open: what can be won, its name and the time that is left.
        /// A tap opens its prizes. It always looks the same and stays still, unlike the other buttons (the user's wish): prizes that wait
        /// are only a red number.
        /// </summary>
        static void HomeEvent(Transform home)
        {
            AsSprite(WarpIcon);
            const float h = 178;
            var tile = Img(home, "Event", "Button/Button_Square06_Navy", new Vector2(1, .5f), -24 - TileW * .5f, SideLow - TileH * .5f - 44 - h * .5f, TileW, h);
            Press(tile);
            // the only tile with something moving behind it: the light of the gate
            var space = Box(tile.transform, "Space", Middle, 0, 0, TileW, h);
            Img(space, "Edge", "Frame/BasicFrame_Round20", Middle, 0, 0, TileW + 2, h + 2, Hex("cf8bff"));
            WarpWindow(space, "Window", TileW - 8, h - 8, new Vector2(.5f, .68f), .8f, .8f);

            // whoever can be won looks out over the top edge; the dark foot hides where his picture ends
            var icon = Img(tile.transform, "Icon", WarpIcon, Middle, 0, 57, 152, 152);
            icon.preserveAspect = true;
            var front = Img(tile.transform, "Front", "Frame/BasicFrame_Round20", Middle, 0, 0, TileW - 8, h - 8);
            front.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Plate(front.transform, "Foot", Middle, 0, -50, TileW, 78, Hex("2c1068"), Hex("1d0a4a"), 0, 0, 0, 0, 0);
            Plate(front.transform, "Clock", Middle, 0, -66, TileW, 44, Hex("4a22c4"), Hex("33178f"), 0, 0, 0, 0, 0);
            var name = Txt(tile.transform, "Label", GameEvent.Name, 30, Middle, 0, -26, TileW - 14, 38);
            name.enableAutoSizing = true;
            name.fontSizeMin = 20;
            name.fontSizeMax = 30;
            Img(tile.transform, "Watch", "Icon_ItemIcons/128/Icon_Stopwatch", Middle, -52, -62, 50, 50);
            var time = Txt(tile.transform, "Time", "6d 23h", 30, Middle, 22, -65, 98, 40);
            time.enableAutoSizing = true;
            time.fontSizeMin = 18;
            time.fontSizeMax = 30;

            // it has begun and the player has not looked at it yet
            var fresh = Plate(tile.transform, "New", Middle, 36, 97, 92, 42, Hex("ff5fd6"), Hex("b02bff"), 8, 0, 0, 8, 4);
            Txt(fresh.transform, "Label", "NEW!", 30, Middle, 0, 1, 84, 38);
            fresh.gameObject.AddComponent<UiPulse>().amount = .09f;
            fresh.gameObject.SetActive(false);

            AlertDot(tile.transform, -70, 83).gameObject.SetActive(false);
            tile.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ the window

        static void MenuModes(Transform modes)
        {
            AsSprite(WarpShot);
            AsSprite(WarpStar);
            var panel = Sheet(modes, 1449, "CHOOSE MODE");
            EventCard(panel.transform, -336);
            ArenaCard(panel.transform, -667);
            string[] names = { "QUICK DUEL", "CREW BATTLE" };
            string[] notes = { "1v1  ·  first to 2 K.O.s", "2v2 with a bot partner" };
            string[] icons = { "IconMisc/Icon_ImageIcon_Knife_Battle", "Icon_ItemIcons/128/Icon_Clan" };
            for (int i = 0; i < names.Length; i++)
            {
                var row = Img(panel.transform, "M" + i, "Button/Button_Square06_Navy", Top, 0, -887 - i * 188, 900, 170);
                Press(row);
                row.gameObject.AddComponent<CanvasGroup>();
                var on = Img(row.transform, "On", "Button/Button01_175_Sky", Middle, 0, 0, 900, 170);
                Img(on.transform, "Check", "UI_Etc/Toggle01_Check_Green", Middle, 378, 8, 84, 84);
                Img(row.transform, "Icon", icons[i], Middle, -358, 8, 116, 112);
                Txt(row.transform, "Name", names[i], 52, Middle, 60, 34, 640, 60, Color.white, Left);
                Txt(row.transform, "Note", notes[i], 30, Middle, 60, -22, 640, 38, Soft, Left);
                Img(row.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 178, 34, 60, 50);
                Txt(row.transform, "Reward", "+" + PlayerRank.WinTrophies(i == 1), 48, Middle, 262, 34, 100, 58, Yellow, Left);
            }
            var arena = Frame(panel.transform, "Arena", Top, 0, -1261, 900, 140, Row);
            arena.gameObject.AddComponent<CanvasGroup>();
            Img(arena.transform, "Icon", "Icon_ItemIcons/128/Icon_Map", Middle, -358, 0, 108, 108);
            Txt(arena.transform, "Key", "MAP", 28, Middle, -170, 0, 200, 38, Soft, Left);
            var map = Txt(arena.transform, "Name", "RANDOM", 44, Middle, 150, 0, 330, 54);
            map.enableAutoSizing = true;
            map.fontSizeMin = 22;
            map.fontSizeMax = 44;
            foreach (int side in new[] { -1, 1 })
            {
                var b = Img(arena.transform, side < 0 ? "Previous" : "Next", "Button/Button01_175_Blue", Middle, side < 0 ? -58 : 372, 0, 92, 98);
                Press(b);
                Img(b.transform, "Icon", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 4, 24, 42).rectTransform.localEulerAngles = new Vector3(0, 0, side < 0 ? 180 : 0);
            }
            Txt(panel.transform, "Hint", "Trophies in duels, crew battles and the event. Leaving early counts as a loss.", 26, Bottom, 0, 56, 900, 36, Soft);

            var burst = Box(panel.transform, "Burst", Top, 0, -336, 100, 100).gameObject.AddComponent<UiBurst>();
            burst.raycastTarget = false;
            burst.count = 60;
            burst.size = 34;
        }

        internal const string ArenaPhoto = "Assets/_Project/Art/Breakwater/ArenaCard.png";

        /// <summary>The Arena mode: a photo of its base with everybody in it (HitMaster > Art > Photograph the base).</summary>
        static void ArenaCard(Transform panel, float y)
        {
            const float w = 900, h = 236;
            AsSprite(ArenaPhoto);
            var card = Img(panel, "M2", null, Top, 0, y, w, h, new Color(0, 0, 0, 0));
            Press(card);
            card.gameObject.AddComponent<CanvasGroup>();
            Img(card.transform, "Shadow", "Frame/BasicFrame_Round20", Middle, 0, -7, w + 8, h + 10, Hex("0b0524"));
            Img(card.transform, "Edge", "Frame/BasicFrame_Round20", Middle, 0, 0, w + 4, h + 4, Hex("ffca3e"));
            var window = Img(card.transform, "Window", "Frame/BasicFrame_Round20", Middle, 0, 0, w - 12, h - 12, Hex("1b1c62"));
            window.gameObject.AddComponent<Mask>();
            var photo = Img(window.transform, "Photo", ArenaPhoto, Middle, 160, 0, 568, h - 12);
            photo.preserveAspect = false;
            Txt(card.transform, "Name", "ARENA", 92, Middle, -240, 34, 380, 104, Color.white, Left);
            Txt(card.transform, "Note", "2v2v2v2  ·  last team standing", 32, Middle, -178, -44, 500, 42, Color.white, Left);
            Txt(card.transform, "More", "New cards every round", 28, Middle, -178, -82, 500, 36, Sky, Left);
            var tag = Plate(card.transform, "Tag", Middle, 372, 92, 128, 50, Hex("ff5a5f"), Hex("e02a4b"), 0, 10, 0, 10, 5);
            Txt(tag.transform, "Label", "NEW", 36, Middle, 0, 1, 120, 44);
            var closed = Img(card.transform, "Closed", "Frame/BasicFrame_Round20", Middle, 0, 0, w, h, Hex("0a0626b8"));
            closed.gameObject.SetActive(false);
            var on = Box(card.transform, "On", Middle, 0, 0, w, h);
            Img(on, "Check", "UI_Etc/Toggle01_Check_Green", Middle, w * .5f - 40, -h * .5f + 46, 104, 104);
            on.gameObject.SetActive(false);
        }

        /// <summary>The event: light rushing past behind it, its clock, and the rule as a film. It is the only card that moves.</summary>
        static void EventCard(Transform panel, float y)
        {
            const float w = 916, h = 392;
            var card = Img(panel, "Event", null, Top, 0, y, w, h, new Color(0, 0, 0, 0));
            Press(card);
            card.gameObject.AddComponent<CanvasGroup>();
            var glow = Img(card.transform, "Glow", "Frame/ItemFrame05_White3_Glow", Middle, 0, 0, w + 104, h + 104, Hex("c45cff"));
            glow.type = Image.Type.Sliced;
            glow.preserveAspect = false;
            var pulse = glow.gameObject.AddComponent<UiPulse>();
            pulse.amount = .022f;
            pulse.speed = .7f;
            Img(card.transform, "Shadow", "Frame/BasicFrame_Round20", Middle, 0, -7, w + 8, h + 10, Hex("0b0524"));
            Img(card.transform, "Edge", "Frame/BasicFrame_Round20", Middle, 0, 0, w + 4, h + 4, Hex("cf8bff"));
            var window = WarpWindow(card.transform, "Window", w - 14, h - 14, new Vector2(.815f, .5f), .92f, .85f);

            // ---- what it is
            var tag = Plate(card.transform, "Tag", Middle, -352, 148, 164, 58, Hex("ff62d2"), Hex("a92bff"), 0, 12, 0, 12, 5);
            Txt(tag.transform, "Label", "EVENT", 42, Middle, -4, 1, 150, 50);
            Clock(card.transform, "Clock", -98, 148, 306, 58, 36);
            var name = Txt(card.transform, "Name", GameEvent.Name, 96, Middle, -152, 48, 560, 110, Color.white, Left);
            name.enableAutoSizing = true;
            name.fontSizeMin = 60;
            name.fontSizeMax = 100;
            Txt(card.transform, "Line", GameEvent.Line.Replace(", ", ",\n"), 38, Middle, -152, -48, 560, 96, Hex("8ff3ff"), Left);
            Txt(card.transform, "Note", "1v1  ·  first to 2 K.O.s", 32, Middle, -262, -146, 340, 42, Soft, Left);
            // what a win brings: trophies as everywhere, and the event's own stars
            Img(card.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, -56, -144, 56, 47);
            Txt(card.transform, "Reward", "+15", 44, Middle, 18, -144, 84, 54, Yellow, Left);
            Img(card.transform, "Star", WarpStar, Middle, 88, -143, 54, 54).preserveAspect = true;
            Txt(card.transform, "Stars", "+" + PlayerProfile.WinStars, 44, Middle, 148, -144, 60, 54, Yellow, Left);

            EventFilm(card.transform, 312, 0, 252, h - 46);

            // ---- a light over all of it once in a while
            var shine = Img(card.transform, "Shine", "Frame/BasicFrame_Round20", Middle, 0, 0, w - 14, h - 14);
            shine.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var light = Stretch(shine.transform, "Light").gameObject.AddComponent<UiShine>();
            light.color = new Color(1, .82f, 1, .22f);
            light.width = .3f;
            light.every = 3.2f;
            light.raycastTarget = false;

            // ---- it is over: in the shade, with a lock
            var closed = Img(card.transform, "Closed", "Frame/BasicFrame_Round20", Middle, 0, 0, w, h, Hex("0a0626b8"));
            Img(closed.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_l", Middle, 312, 12, 120, 140);
            Txt(closed.transform, "Why", "", 38, Middle, 312, -88, 260, 50, Yellow);
            closed.gameObject.SetActive(false);

            // ---- chosen: the check on its corner (and the edge turns green, see MetaMenu.PaintEvent)
            var on = Box(card.transform, "On", Middle, 0, 0, w, h);
            Img(on, "Check", "UI_Etc/Toggle01_Check_Green", Middle, w * .5f - 34, h * .5f - 30, 118, 118);
            on.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ the event's prizes

        const string WarpStar = "Assets/_Project/Art/Breakwater/WarpStar.png";

        /// <summary>
        /// The event's prizes: the skin that exists nowhere else on top, how to get stars, and the eight steps. Three in a row, and the
        /// last one has a card of its own that is as high as two rows.
        /// </summary>
        static void MenuPrizes(Transform prizes)
        {
            AsSprite(WarpStar);
            const float cellW = 292, cellH = 158, gapX = 12, gapY = 16, firstRow = -868;
            int last = PlayerProfile.EventSteps - 1, rows = Mathf.Max(3, 1 + Mathf.CeilToInt((last - 3) / 2f));
            float foot = -firstRow + (rows - 1) * (cellH + gapY) + cellH * .5f;
            var panel = Sheet(prizes, foot + 198, "WARP PRIZES").transform;

            // ---- the skin, in the light of the gate
            var show = Img(panel, "Show", null, Top, 0, -350, 916, 420, new Color(0, 0, 0, 0));
            Press(show);
            Img(show.transform, "Edge", "Frame/BasicFrame_Round20", Middle, 0, 0, 920, 424, Hex("cf8bff"));
            WarpWindow(show.transform, "Window", 902, 406, new Vector2(.74f, .5f), .92f, .85f);
            var picture = Img(show.transform, "Picture", null, Middle, 226, 24, 452, 452);
            picture.preserveAspect = true;
            var only = Plate(show.transform, "Only", Middle, -292, 150, 270, 58, Hex("ff62d2"), Hex("a92bff"), 0, 14, 0, 14, 5);
            Txt(only.transform, "Label", "ONLY HERE!", 42, Middle, -2, 1, 256, 50);
            var name = Txt(show.transform, "Name", "ASTRO", 104, Middle, -180, 58, 500, 116, Color.white, Left);
            name.enableAutoSizing = true;
            name.fontSizeMin = 60;
            name.fontSizeMax = 104;
            Txt(show.transform, "For", "SKIN FOR BOOMER", 40, Middle, -180, -20, 500, 50, Hex("8ff3ff"), Left);
            var note = Txt(show.transform, "Note", "", 30, Middle, -196, -78, 468, 72, Soft, Left);
            note.textWrappingMode = TextWrappingModes.Normal;
            Img(show.transform, "Check", "UI_Etc/Toggle01_Check_Green", Middle, 408, 158, 110, 110);
            Clock(panel, "Clock", -262, -500, 346, 58, 36);
            var clock = (RectTransform)panel.Find("Clock");
            clock.anchorMin = clock.anchorMax = Top;
            clock.anchoredPosition = new Vector2(-262, -508);

            // ---- the stars so far
            var have = Box(panel, "Have", Top, 0, -626, 900, 110);
            Img(have, "Star", WarpStar, Middle, -392, 2, 118, 118).preserveAspect = true;
            Txt(have, "Stars", "0", 64, Middle, -286, 0, 130, 78, Yellow);
            var bar = Bar(have, "Bar", Middle, 112, 0, 640, 66, "Slider/Slider_Level01_Fill_Yellow", .4f);
            Txt(bar, "Count", "0 / 5", 42, Middle, 0, 1, 600, 54);

            // ---- what brings stars
            string[] rules = { "WIN", "LOSE", "FIRST WIN TODAY" };
            int[] stars = { PlayerProfile.WinStars, PlayerProfile.LossStars, PlayerProfile.FirstWinStars };
            float[] wide = { 232, 232, 416 };
            float x = -450;
            for (int i = 0; i < 3; i++)
            {
                var rule = Plate(panel, "Rule" + i, Top, x + wide[i] * .5f, -728, wide[i], 62, Hex("1c3380"), Hex("0a1233"), 10, 10, 10, 10, 4);
                Txt(rule.transform, "Label", rules[i], 32, Middle, -44, 1, wide[i] - 110, 42);
                Txt(rule.transform, "Plus", "+" + stars[i], 38, Middle, wide[i] * .5f - 76, 1, 60, 46, Yellow);
                Img(rule.transform, "Star", WarpStar, Middle, wide[i] * .5f - 32, 2, 50, 50).preserveAspect = true;
                x += wide[i] + 10;
            }

            // ---- the steps: a full row, then two beside the last prize, which stands at the end of the way
            for (int i = 0; i < last; i++)
            {
                int row = i < 3 ? 0 : 1 + (i - 3) / 2, col = i < 3 ? i : (i - 3) % 2;
                PrizeCell(panel, "S" + i, (col - 1) * (cellW + gapX), firstRow - row * (cellH + gapY), cellW, cellH);
            }
            float high = (rows - 1) * (cellH + gapY) - gapY;
            LastPrize(panel, "S" + last, cellW + gapX, firstRow - cellH * .5f - gapY - high * .5f, cellW, high);
            BigButton(panel, "Go", "Yellow", Bottom, 0, 106, 620, 138, "PLAY WARP DUEL", 56);
            prizes.gameObject.SetActive(false);
        }

        /// <summary>How many stars it takes, on the upper edge of a prize.</summary>
        static void StarsNeeded(Transform cell, float y, float w, float h, Color top, Color low, Color ink)
        {
            var need = Plate(cell, "Need", Middle, 0, y, w, h, top, low, 10, 10, 10, 10, 4);
            need.gameObject.AddComponent<CanvasGroup>();
            Img(need.transform, "Star", WarpStar, Middle, -w * .26f, 2, h * .96f, h * .96f).preserveAspect = true;
            Txt(need.transform, "Count", "5", Mathf.RoundToInt(h * .76f), Middle, w * .17f, 1, w * .56f, h * .92f, ink);
        }

        /// <summary>One step: the reward at the left, and beside it how much of it, CLAIM, or the check mark.</summary>
        static void PrizeCell(Transform panel, string name, float x, float y, float w, float h)
        {
            var cell = Img(panel, name, "Button/Button_Square06_Navy", Top, x, y, w, h);
            Press(cell);
            Img(cell.transform, "Ready", "Frame/CardFrame07_Focus", Middle, 0, 2, w + 32, h + 30).type = Image.Type.Sliced;
            Img(cell.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, -w * .23f, -8, 96, 96).preserveAspect = true;
            var amount = Txt(cell.transform, "Amount", "50", 60, Middle, w * .2f, -8, w * .5f, 74, Yellow);
            amount.enableAutoSizing = true;
            amount.fontSizeMin = 34;
            amount.fontSizeMax = 60;
            var claim = Img(cell.transform, "Claim", "Button/Button01_175_Green", Middle, w * .19f, -10, 158, 76);
            Txt(claim.transform, "Label", "CLAIM", 40, Middle, 0, 4, 144, 52);
            Breathe(claim);
            Collected(cell.transform, w * .2f, -8, 96);
            StarsNeeded(cell.transform, h * .5f - 9, 122, 44, Hex("3a1f8f"), Hex("1d0f55"), Color.white);
        }

        /// <summary>
        /// The last prize is what all of it is for, so it doesn't look like a step: a card in the gold of the best skins with sparks around
        /// its frame, a sky that lives, and him standing out of it, in a light that breathes. MetaMenu.PaintLastPrize fills it.
        /// </summary>
        static void LastPrize(Transform panel, string name, float x, float y, float w, float h)
        {
            var glow = Img(panel, "Last glow", "Frame/ItemFrame05_White3_Glow", Top, x, y, w + 92, h + 92, Hex("ffb02e"));
            glow.transform.SetSiblingIndex(panel.Find("S0").GetSiblingIndex());     // behind the steps, too
            glow.type = Image.Type.Sliced;
            glow.preserveAspect = false;
            var pulse = glow.gameObject.AddComponent<UiPulse>();
            pulse.amount = .035f;
            pulse.speed = .6f;
            var card = PictureCard(panel, name, Top, x, y, new PictureSize { w = w, h = h, k = .56f, feet = 64, fade = 176, above = 10, over = 2 }, focus: true);
            Press(card);
            card.transform.Find("Art/Rays").GetComponent<HeroBackdrop>().sky = true;
            // whoever has the skin already gets gems
            var gems = Img(card.transform, "Icon", "Icon_ShopItems/ShopItem_Gem_Purple_5", Middle, 0, 26, 210, 180);
            gems.preserveAspect = true;
            gems.transform.SetSiblingIndex(card.transform.Find("Fade").GetSiblingIndex());
            gems.gameObject.SetActive(false);
            PictureText(card, "Name", "ASTRO", 66, 78);
            PictureText(card, "Note", "ULTRA SKIN", 32, 35, Yellow);
            var claim = Img(card.transform, "Claim", "Button/Button01_175_Green", Bottom, 0, 54, 226, 84);
            Txt(claim.transform, "Label", "CLAIM", 48, Middle, 0, 4, 206, 60);
            Breathe(claim);
            StarsNeeded(card.transform, h * .5f - 8, 148, 54, Hex("ffe15a"), Hex("ff9d1f"), Color.white);
            Img(card.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -26, -44, 96, 107);
        }

        /// <summary>
        /// Two halves of an arena in a tall window, a gate at each end. You are at the bottom and throw down; it comes out at
        /// the top, behind the other one (UiWarpLoop).
        /// </summary>
        static void EventFilm(Transform card, float x, float y, float w, float h)
        {
            var loop = Box(card, "Loop", Middle, x, y, w, h);
            Img(loop, "Edge", "Frame/BasicFrame_Round20", Middle, 0, 0, w + 10, h + 10, Hex("0b0524"));
            var window = Img(loop, "Window", "Frame/BasicFrame_Round20", Middle, 0, 0, w, h, Hex("1a0f4c"));
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var t = window.transform;
            float half = h * .5f;
            Plate(t, "Theirs", Middle, 0, half * .46f, w * .80f, half * .66f, Hex("8a3f86"), Hex("6d3078"), 14, 14, 0, 0, 5).outlineColor = Hex("ff5a55");
            Plate(t, "Mine", Middle, 0, -half * .46f, w * .80f, half * .66f, Hex("3c62c4"), Hex("2c4aa0"), 0, 0, 14, 14, 5).outlineColor = Hex("38b4ff");
            Image Gate(string name, float at)
            {
                var gate = Img(t, name, "Frame/BasicFrame_Round12", Middle, 0, at, w * .86f, 14, Hex("f08bff8c"));
                gate.type = Image.Type.Sliced;
                gate.preserveAspect = false;
                return gate;
            }
            var lower = Gate("Lower", -half + 14);
            var upper = Gate("Upper", half - 14);
            var shot = Img(t, "Shot", WarpShot, Middle, 0, 0, 74, 74);
            var foe = Img(t, "Foe", null, Middle, 0, half * .42f, 116, 116);
            var you = Img(t, "You", null, Middle, 0, -half * .40f, 122, 122);
            foe.preserveAspect = you.preserveAspect = true;
            var star = Img(t, "Star", "IconMisc/Icon_ImageIcon_Star01_m", Middle, 34, half * .42f + 40, 78, 78);
            star.preserveAspect = true;
            var film = loop.gameObject.AddComponent<UiWarpLoop>();
            film.you = you.rectTransform;
            film.foe = foe.rectTransform;
            film.shot = shot.rectTransform;
            film.lower = lower;
            film.upper = upper;
            film.star = star.rectTransform;
        }

        /// <summary>The whole screen flies through the gate when the event is chosen. It reaches past the safe area.</summary>
        static void MenuWarp(Transform meta)
        {
            var warp = Warp(meta, "Warp", new Vector2(.5f, .6f), 1f, 1f);
            warp.rectTransform.offsetMin = new Vector2(0, -400);
            warp.rectTransform.offsetMax = new Vector2(0, 400);
            warp.raycastTarget = true;          // nothing can be tapped meanwhile
            warp.gameObject.SetActive(false);
        }
    }
}
