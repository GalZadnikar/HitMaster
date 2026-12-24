using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Builds the main screen in the GUI Pro - Casual Game style, on a copy of the "Sunset Lobby" in the
    /// BreakwaterLobbyPreview scene (the original is kept, switched off, to compare).
    /// Everything is anchored to an edge inside the safe area: top = who you are and what you have,
    /// middle = the hero, bottom = play and the tab bar. Run it again to rebuild the copy from scratch.
    /// </summary>
    internal static partial class ProLobby
    {
        const string ScenePath = "Assets/_Project/Scenes/BreakwaterLobbyPreview.unity";
        const string Sprites = "Assets/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprites/Components/";
        const string Fonts = "Assets/Layer Lab/GUI Pro-CasualGame/ResourcesData/Fonts/LilitaOne-Regular Outline {0} SDF.asset";
        const string Preview = "Assets/_Project/Art/LobbyPreview/";
        const string OriginalName = "Sunset Lobby";
        const string CopyName = "Lobby GUI Pro";
        static readonly int[] FontSizes = { 32, 40, 50, 54, 64, 72, 120, 210 };

        static readonly Color Navy = Hex("0e1b45f0"), Deep = Hex("071030"), Sky = Hex("6fe3ff"), Yellow = Hex("ffd63a"),
            Green = Hex("4be06a"), Soft = Hex("c9dcff");
        static readonly Vector2 TopLeft = new Vector2(0, 1), TopRight = new Vector2(1, 1), Top = new Vector2(.5f, 1),
            Bottom = new Vector2(.5f, 0), Middle = new Vector2(.5f, .5f);

        static Color Hex(string v) { ColorUtility.TryParseHtmlString("#" + v, out var c); return c; }
        /// <summary>The hero pack's own picture (Tools/draw_hero_pack.py), wherever a pack is a reward.</summary>
        const string PackArt = "Assets/_Project/Art/Breakwater/HeroPack.png";
        static Sprite Spr(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path.StartsWith("Assets/") ? path : Sprites + path + ".png");

        static TMP_FontAsset Font(int size)
        {
            int best = FontSizes[0];
            foreach (int s in FontSizes)
                if (Mathf.Abs(s - size) < Mathf.Abs(best - size)) best = s;
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(string.Format(Fonts, best));
        }

        static RectTransform Box(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = Vector2.one * .5f;
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        static Image Img(Transform parent, string name, string sprite, Vector2 anchor, float x, float y, float w, float h, Color? tint = null)
        {
            var r = Box(parent, name, anchor, x, y, w, h);
            var image = r.gameObject.AddComponent<Image>();
            image.sprite = sprite != null ? Spr(sprite) : null;
            image.color = tint ?? Color.white;
            image.type = image.sprite && image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = image.sprite && image.type == Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        static TextMeshProUGUI Txt(Transform parent, string name, string value, int size, Vector2 anchor, float x, float y, float w, float h,
                                   Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var r = Box(parent, name, anchor, x, y, w, h);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font(size);
            t.fontSize = size;
            t.text = value;
            t.color = color ?? Color.white;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Button Press(Graphic image)
        {
            image.raycastTarget = true;
            var b = image.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            var colors = b.colors;
            colors.pressedColor = new Color(.82f, .82f, .82f);
            b.colors = colors;
            return b;
        }

        /// <summary>A bar that fills from the left: dark track, coloured fill.</summary>
        static RectTransform Bar(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h, string fill, float amount)
        {
            var track = Img(parent, name, "Slider/Slider_Level01_Bg", anchor, x, y, w, h, Deep);
            var f = Img(track.transform, "Fill", fill, Middle, 0, 0, 0, 0);
            var r = f.rectTransform;
            r.anchorMin = new Vector2(0, 0);
            r.anchorMax = new Vector2(Mathf.Clamp01(amount), 1);
            r.offsetMin = new Vector2(3, 3);
            r.offsetMax = new Vector2(-3, -3);
            return track.rectTransform;
        }

        static void Dot(Transform parent, float x, float y, string count)
        {
            var dot = Img(parent, "Alert", "UI_Etc/Alert_Text_s_Red", Middle, x, y, 54, 54);
            Txt(dot.transform, "Count", count, 28, Middle, 0, 1, 50, 40);
        }

        [MenuItem("HitMaster/Build GUI Pro Lobby (preview scene)")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != ScenePath)
            {
                Debug.LogWarning("Open " + ScenePath + " (not in Play mode) to build the GUI Pro lobby.");
                return;
            }
            GameObject original = null, old = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == OriginalName) original = root;
                if (root.name == CopyName) old = root;
            }
            if (original == null) { Debug.LogWarning("No '" + OriginalName + "' in the scene."); return; }
            if (old != null) Object.DestroyImmediate(old);

            original.SetActive(true);
            var copy = Object.Instantiate(original);
            copy.name = CopyName;
            original.SetActive(false);
            copy.SetActive(true);

            Stage(copy.transform);
            var canvas = copy.transform.Find("Main Menu");
            for (int i = canvas.childCount - 1; i >= 0; i--) Object.DestroyImmediate(canvas.GetChild(i).gameObject);
            var showcase = copy.GetComponentInChildren<LobbyShowcase>(true);
            BuildScreen(canvas, showcase);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        /// <summary>The 3D part of the copy: bright daytime like the arena, and the hero framed whole.</summary>
        static void Stage(Transform copy)
        {
            foreach (var renderer in copy.Find("Tide Court").GetComponentsInChildren<MeshRenderer>(true))
            {
                var source = renderer.sharedMaterial;
                if (source == null || source.shader.name.IndexOf("Tide", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                string path = Preview + source.name.Replace(" Day", "") + " Day.mat";
                var day = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (day == null)
                {
                    day = new Material(source);
                    AssetDatabase.CreateAsset(day, path);
                }
                day.SetFloat("_Day", 1f);
                EditorUtility.SetDirty(day);
                renderer.sharedMaterial = day;
            }
            var showcase = copy.GetComponentInChildren<LobbyShowcase>(true);
            showcase.hero.localScale *= 0.84f;   // both gloves inside the screen
            showcase.lookHeight = 0.5f;          // the hero sits a little above the middle, clear of the play button
            EditorUtility.SetDirty(showcase);
        }

        static void BuildScreen(Transform canvas, LobbyShowcase showcase)
        {
            // the tab bar's background runs to the very bottom of the screen, under the home bar
            var bar = Img(canvas, "Tab bar", "Frame/BasicFrame_Square", Bottom, 0, 0, 0, 0, Hex("0a1436"));
            bar.rectTransform.anchorMin = new Vector2(0, 0);
            bar.rectTransform.anchorMax = new Vector2(1, 0);
            bar.rectTransform.pivot = new Vector2(.5f, 0);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0, 176);
            var edge = Img(bar.transform, "Edge", "Frame/BasicFrame_Square", Top, 0, 0, 0, 0, Hex("2a4a9a"));
            edge.rectTransform.anchorMin = new Vector2(0, 1);
            edge.rectTransform.anchorMax = new Vector2(1, 1);
            edge.rectTransform.sizeDelta = new Vector2(0, 6);

            var safe = Box(canvas, "Safe area", Middle, 0, 0, 0, 0);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.sizeDelta = Vector2.zero;
            safe.gameObject.AddComponent<SafeArea>();

            TopBar(safe);
            Hero(safe, showcase);
            Play(safe);
            Tabs(safe);
        }

        static void TopBar(Transform safe)
        {
            // ---- who you are + your rank (one place, tap for the trophy road)
            var profile = Img(safe, "Profile", "Frame/BasicFrame_Round20", TopLeft, 252, -100, 456, 136, Navy);
            Press(profile);
            Img(profile.transform, "Avatar back", "Frame/ProfileFrame01_Inner_Blue", Middle, -160, 0, 108, 108);
            var face = Img(profile.transform, "Avatar", null, Middle, -160, 2, 104, 104);
            face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Breakwater/LeagueUI/Chopper.png");
            face.preserveAspect = true;
            Img(profile.transform, "Avatar ring", "Frame/ProfileFrame01_Border", Middle, -160, 0, 122, 126);
            Txt(profile.transform, "Name", "KAI", 44, Middle, 20, 30, 230, 50, Color.white, TextAlignmentOptions.Left);
            Img(profile.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, -74, -28, 50, 42);
            Txt(profile.transform, "Trophies", "1,250", 36, Middle, 16, -27, 130, 44, Yellow, TextAlignmentOptions.Left);
            var league = Bar(profile.transform, "League", Middle, 134, -28, 150, 34, "Slider/Slider_Level01_Fill_Yellow", .62f);
            Txt(league, "Name", "GOLD", 24, Middle, 0, 1, 140, 30);
            Img(profile.transform, "More", "IconMisc/Icon_PictoIcon_Next01", Middle, 206, 30, 18, 32, Soft);

            // ---- what you have
            Wallet(safe, "Coins", -392, "UI_Etc/ResourceBar_Icon_Coin", "240", "UI_Etc/ResourceBar_Btn_Single_Green");
            Wallet(safe, "Gems", -142, "UI_Etc/ResourceBar_Icon_Gem_Purple", "35", "UI_Etc/ResourceBar_Btn_Single_Purple");

            // ---- next pack: what it is and what fills it
            var pack = Img(safe, "Next pack", "Frame/BasicFrame_Round20", TopLeft, 252, -248, 456, 116, Navy);
            Press(pack);
            Img(pack.transform, "Chest", "IconMisc/Icon_ChestIcon_Blue02_m", Middle, -164, 2, 108, 92);
            Txt(pack.transform, "Title", "NEXT PACK", 32, Middle, 50, 28, 290, 40, Sky, TextAlignmentOptions.Left);
            for (int i = 0; i < 3; i++)
            {
                var pip = Img(pack.transform, "Win " + (i + 1), "Slider/Slider_Level01_Bg", Middle, -70 + i * 56, -22, 50, 26, Deep);
                if (i < 2) Img(pip.transform, "On", "Slider/Slider_Level01_Bg", Middle, 0, 0, 44, 20, Green);
            }
            Txt(pack.transform, "Hint", "WIN 1 MORE", 24, Middle, 146, -22, 150, 34, Yellow);

            // ---- small buttons on the right
            Square(safe, "Friends", -186, -196, "IconMisc/Icon_MenuIcon04_Friends", 66, 58, null);
            Square(safe, "Settings", -78, -196, "IconMisc/Icon_PictoIcon_Setting", 54, 56, null);
        }

        static void Wallet(Transform safe, string name, float x, string icon, string amount, string plus)
        {
            var pill = Img(safe, name, "UI_Etc/ResourceBar_Bg", TopRight, x, -70, 224, 64, Hex("0a1638f0"));
            Press(pill);
            Img(pill.transform, "Icon", icon, Middle, -96, 2, 66, 72);
            Txt(pill.transform, "Amount", amount, 38, Middle, -4, 1, 120, 48);
            var add = Img(pill.transform, "Add", plus, Middle, 88, 0, 52, 56);
            Img(add.transform, "Plus", "UI_Etc/ResourceBar_Btn_Icon_Add", Middle, 0, 2, 26, 26);
        }

        static Image Square(Transform safe, string name, float x, float y, string icon, float iw, float ih, string alert)
        {
            var b = Img(safe, name, "Button/Button_Square03_Navy", TopRight, x, y, 96, 96);
            Press(b);
            Img(b.transform, "Icon", icon, Middle, 0, 4, iw, ih);
            if (alert != null) Dot(b.transform, 36, 38, alert);
            return b;
        }

        static void Hero(Transform safe, LobbyShowcase showcase)
        {
            var plate = Box(safe, "Hero name", Top, 0, -372, 700, 110);
            var group = plate.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Txt(plate, "Name", "CHOPPER", 88, Middle, 0, 8, 700, 100);
            Txt(plate, "Trait", "RAPID FIRE", 32, Middle, 0, -54, 400, 38, Sky);
            if (showcase != null)
            {
                showcase.nameplate = group;
                EditorUtility.SetDirty(showcase);
            }

            // ---- hero level: cards to the next level, and the button that spends them
            var row = Box(safe, "Hero level", Bottom, 0, 596, 620, 96);
            Bar(row, "Cards", Middle, -18, 0, 360, 50, "Slider/Slider_Level01_Fill_Blue", .6f);
            Txt(row.Find("Cards"), "Count", "12 / 20", 32, Middle, 14, 1, 240, 40);
            var badge = Img(row, "Level", "Slider/Slider_Level01_Badge_Blue", Middle, -206, 2, 88, 98);
            Txt(badge.transform, "Number", "4", 50, Middle, 0, 4, 80, 60);
            Img(row, "Card icon", "Icon_ItemIcons/128/Icon_Cards", Middle, 176, 2, 68, 68);
            var up = Img(row, "Upgrade", "Button/Button01_175_Green", Middle, 262, 0, 96, 84, new Color(1, 1, 1, .45f));
            Img(up.transform, "Arrow", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 4, 22, 40).rectTransform.localEulerAngles = new Vector3(0, 0, 90);
        }

        static void Play(Transform safe)
        {
            // ---- the mode sits on top of PLAY as one unit, with a chevron: it is a button
            var mode = Img(safe, "Mode", "Frame/BasicFrame_Round20", Bottom, 0, 478, 560, 92, Navy);
            Press(mode);
            Img(mode.transform, "Icon", "IconMisc/Icon_ImageIcon_Knife_Battle", Middle, -216, 2, 74, 68);
            Txt(mode.transform, "Name", "QUICK DUEL", 42, Middle, -24, 2, 280, 50, Color.white, TextAlignmentOptions.Left);
            Txt(mode.transform, "Format", "1v1", 32, Middle, 150, 1, 90, 40, Sky);
            Img(mode.transform, "Change", "IconMisc/Icon_PictoIcon_Next01", Middle, 236, 0, 22, 40, Soft);

            // ---- the one loud thing on the screen
            var play = Img(safe, "Play", "Button/Button01_225_Yellow", Bottom, 0, 326, 620, 196);
            Press(play);
            play.gameObject.AddComponent<UiPulse>();
            Txt(play.transform, "Label", "PLAY", 118, Middle, -34, 14, 420, 130);
            Img(play.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 196, 26, 56, 48);
            Txt(play.transform, "Reward", "+30", 40, Middle, 198, -22, 110, 46);
        }

        static void Tabs(Transform safe)
        {
            string[] names = { "SHOP", "HEROES", "BATTLE", "QUESTS", "RANK" };
            string[] icons = { "Icon_Shop", "Icon_Cards", "Icon_Battle", "Icon_Quest", "Icon_Trophy" };
            string[] alerts = { null, "1", null, "2", null };
            for (int i = 0; i < names.Length; i++)
            {
                bool here = i == 2;
                float x = (i - 2) * 210f;
                var tab = Img(safe, "Tab " + names[i], here ? "Button/Button01_175_Blue" : "Button/Button_Square06_Navy", Bottom,
                              x, here ? 100 : 86, here ? 214 : 196, here ? 184 : 148);
                Press(tab);
                Img(tab.transform, "Icon", "Icon_ItemIcons/128/" + icons[i], Middle, 0, here ? 26 : 20, here ? 110 : 88, here ? 110 : 88);
                Txt(tab.transform, "Label", names[i], here ? 34 : 28, Middle, 0, here ? -54 : -46, 190, 36, here ? Color.white : Soft);
                if (alerts[i] != null) Dot(tab.transform, 74, 58, alerts[i]);
            }
        }
    }
}
