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
            Again(home, "Mode", home.childCount, () => HomeMode(home));
            Again(menu.transform, "Modes", menu.transform.childCount, () => MenuModes(Stretch(menu.transform, "Modes")));
            var popup = menu.transform.Find("Popup");
            Again(menu.transform, "Warp", popup ? popup.GetSiblingIndex() : menu.transform.childCount, () => MenuWarp(menu.transform));
            menu.transform.Find("Modes").gameObject.SetActive(false);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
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
            // an event has begun that the player has not looked at yet
            var tag = Plate(mode.transform, "New", Middle, 300, 62, 214, 46, Hex("ff5fd6"), Hex("b02bff"), 8, 0, 0, 8, 5);
            Txt(tag.transform, "Label", "NEW EVENT!", 34, Middle, 0, 1, 200, 40);
            tag.rectTransform.localEulerAngles = new Vector3(0, 0, 2);
            tag.gameObject.AddComponent<UiPulse>().amount = .09f;
            tag.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ the window

        static void MenuModes(Transform modes)
        {
            AsSprite(WarpShot);
            var panel = Sheet(modes, 1196, "CHOOSE MODE");
            EventCard(panel.transform, -336);
            string[] names = { "QUICK DUEL", "CREW BATTLE" };
            string[] notes = { "1v1  ·  first to 2 K.O.s", "2v2 with a bot partner" };
            string[] icons = { "IconMisc/Icon_ImageIcon_Knife_Battle", "Icon_ItemIcons/128/Icon_Clan" };
            for (int i = 0; i < names.Length; i++)
            {
                var row = Img(panel.transform, "M" + i, "Button/Button_Square06_Navy", Top, 0, -634 - i * 188, 900, 170);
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
            var arena = Frame(panel.transform, "Arena", Top, 0, -1008, 900, 140, Row);
            arena.gameObject.AddComponent<CanvasGroup>();
            Img(arena.transform, "Icon", "Icon_ItemIcons/128/Icon_Map", Middle, -358, 0, 108, 108);
            Txt(arena.transform, "Key", "ARENA", 28, Middle, -170, 0, 200, 38, Soft, Left);
            Txt(arena.transform, "Name", "RANDOM", 44, Middle, 150, 0, 330, 54);
            foreach (int side in new[] { -1, 1 })
            {
                var b = Img(arena.transform, side < 0 ? "Previous" : "Next", "Button/Button01_175_Blue", Middle, side < 0 ? -58 : 372, 0, 92, 98);
                Press(b);
                Img(b.transform, "Icon", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 4, 24, 42).rectTransform.localEulerAngles = new Vector3(0, 0, side < 0 ? 180 : 0);
            }
            Txt(panel.transform, "Hint", "Win trophies in every mode. Leaving early counts as a loss.", 26, Bottom, 0, 56, 900, 36, Soft);

            var burst = Box(panel.transform, "Burst", Top, 0, -336, 100, 100).gameObject.AddComponent<UiBurst>();
            burst.raycastTarget = false;
            burst.count = 60;
            burst.size = 34;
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
            Img(card.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 16, -144, 60, 50);
            Txt(card.transform, "Reward", "+15", 48, Middle, 100, -144, 100, 58, Yellow, Left);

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
            Img(closed.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_l", Middle, 312, 0, 120, 140);
            closed.gameObject.SetActive(false);

            // ---- chosen: the check on its corner (and the edge turns green, see MetaMenu.PaintEvent)
            var on = Box(card.transform, "On", Middle, 0, 0, w, h);
            Img(on, "Check", "UI_Etc/Toggle01_Check_Green", Middle, w * .5f - 34, h * .5f - 30, 118, 118);
            on.gameObject.SetActive(false);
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
