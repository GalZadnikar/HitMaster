using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The ulti button next to the aim stick, and the rank (trophies and league) in the menu and on the result screen.
    // Icons come from the GUI Pro - Casual Game pack; bars and panels are the Breakwater ones so these screens stay in one style.
    internal static partial class LeagueStyle
    {
        const string ProSprites = "Assets/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprites/Components/";
        static readonly Color UltiColor = C("c98bff");

        static Sprite ProSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(ProSprites + path + ".png");

        static Image ProImage(Transform parent, string name, string path, float x, float y, float w, float h, float anchor = .5f)
        {
            var image = Child<Image>(parent, name);
            Layout(image.transform, x, y, w, h, anchor);
            image.sprite = ProSprite(path);
            image.color = Color.white;
            image.type = image.sprite && image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = image.type == Image.Type.Simple;
            return image;
        }

        static void BuildUlti(MatchManager match)
        {
            var sticks = match.playerController.sticks;
            var aim = sticks.aim.baseRect;
            var controls = sticks.transform;
            var found = controls.Find("UltiStick");
            RectTransform rect;
            if (found) rect = (RectTransform)found;
            else
            {
                rect = Object.Instantiate(aim, controls);
                rect.name = "UltiStick";
                var cross = rect.Find("Knob/Crosshair");
                if (cross) Object.DestroyImmediate(cross.gameObject);
            }
            // bottom right, left of the aim stick's home and a little lower: a short reach for the right thumb
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = new Vector2(-482f, 150f);
            rect.sizeDelta = new Vector2(176f, 176f);
            rect.localScale = Vector3.one;
            rect.GetComponent<Image>().color = C("140a2ecc");

            var rim = rect.Find("Rim").GetComponent<Image>();
            ((RectTransform)rim.transform).sizeDelta = new Vector2(176f, 176f);
            rim.color = C("6a4a94");

            // the old cooldown ring becomes the charge ring: it fills clockwise from the top as hits land
            var ringT = rect.Find("Charge") ?? rect.Find("CooldownRing");
            ringT.name = "Charge";
            var ring = ringT.GetComponent<Image>();
            ((RectTransform)ringT).sizeDelta = new Vector2(206f, 206f);
            ring.color = UltiColor;
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;

            var knob = (RectTransform)rect.Find("Knob");
            knob.sizeDelta = new Vector2(96f, 96f);
            knob.GetComponent<Image>().color = UltiColor;
            var iconT = knob.Find("Icon") ?? knob.Find("Aim");
            iconT.name = "Icon";
            var icon = iconT.GetComponent<Image>();
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Textures/T_IconSpecial.png") ?? icon.sprite;
            icon.color = Ink;
            ((RectTransform)iconT).sizeDelta = new Vector2(62f, 62f);

            var ready = TextAt(rect, "Ready", "ULTI!", 0, 122, 220, 54, 38, Color.white);
            Type(ready, display, 38, C("e9d1ff"), 3);
            ready.gameObject.SetActive(false);

            var group = rect.GetComponent<CanvasGroup>();
            if (!group) group = rect.gameObject.AddComponent<CanvasGroup>();
            sticks.ulti.baseRect = rect;
            sticks.ulti.knob = knob;
            sticks.ulti.group = group;
            sticks.ulti.radius = 84f;
            sticks.ultiFill = ring;
            sticks.ultiReadyMark = ready.gameObject;
            EditorUtility.SetDirty(sticks);

            foreach (var indicator in Object.FindObjectsByType<AimIndicator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                indicator.ultiColor = new Color(UltiColor.r, UltiColor.g, UltiColor.b, 0.95f);
                EditorUtility.SetDirty(indicator);
            }
        }

        /// <summary>League name, trophies and the bar to the next league, laid out left to right inside 'panel'.</summary>
        static RankBadge RankRow(Transform panel, float width, bool result)
        {
            float left = -width * .5f;
            var cup = ProImage(panel, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_l", left + 64, 2, 96, 80);
            var league = TextAt(panel, "League", "BRONZE", 0, 0, 100, 44, result ? 36 : 34, Gold);
            Type(league, display, result ? 36 : 34, Gold, 2);
            league.alignment = TextAnchor.MiddleLeft;
            league.horizontalOverflow = HorizontalWrapMode.Overflow;

            var bar = ImageAt(panel, "Bar", "Slot", 0, 0, 100, 30, Ink);
            bar.pixelsPerUnitMultiplier = 1.6f;
            var inner = bar.transform.Find("Inner") as RectTransform;
            if (!inner)
            {
                inner = new GameObject("Inner", typeof(RectTransform)).GetComponent<RectTransform>();
                inner.gameObject.layer = bar.gameObject.layer;
                inner.SetParent(bar.transform, false);
            }
            inner.anchorMin = Vector2.zero;
            inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(4, 4);
            inner.offsetMax = new Vector2(-4, -4);
            var fill = Child<Image>(inner, "Fill");
            SetArt(fill, "Health", Gold, 2);
            var fr = fill.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = new Vector2(.3f, 1f);
            fr.pivot = new Vector2(0f, .5f);
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            var range = TextAt(bar.transform, "Range", "0 / 150", 0, 1, 300, 34, 23, Color.white);
            Type(range, bold, 23, Color.white, 2);
            range.horizontalOverflow = HorizontalWrapMode.Overflow;
            range.verticalOverflow = VerticalWrapMode.Overflow;

            Text delta = null;
            if (result)
            {
                // trophy | league | bar | change
                Layout(league.transform, left + 232, 0, 230, 50);
                Layout(bar.transform, 52, 0, 330, 34);
                delta = TextAt(panel, "Delta", "+30", width * .5f - 118, 0, 220, 70, 50, Color.white);
                Type(delta, display, 50, Color.white, 3);
                delta.resizeTextForBestFit = true;
                delta.resizeTextMinSize = 20;
                delta.resizeTextMaxSize = 50;
                delta.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            else
            {
                // trophy | league over bar
                float textLeft = left + 124;
                float room = width - 148;
                Layout(league.transform, textLeft + room * .5f, 22, room, 46);
                Layout(bar.transform, textLeft + room * .5f, -22, room, 32);
                var old = panel.Find("Delta");
                if (old) Object.DestroyImmediate(old.gameObject);
            }

            var badge = panel.GetComponent<RankBadge>();
            if (!badge) badge = panel.gameObject.AddComponent<RankBadge>();
            badge.league = new UiLabel { text = league };
            badge.range = new UiLabel { text = range };
            badge.trophies = new UiLabel();
            badge.delta = new UiLabel { text = delta };
            badge.leagueTint = new Graphic[] { league, fill };
            badge.fill = fr;
            badge.icon = cup.rectTransform;
            badge.showCurrent = !result;
            EditorUtility.SetDirty(badge);
            return badge;
        }

        static void BuildRank(MatchManager match, LobbyMenu lobby)
        {
            // menu: top left, across from the settings gear
            var menu = lobby.menuPanel.transform;
            var chip = ImageAt(menu, "Rank", "PanelDark", 232, -94, 404, 124);
            chip.rectTransform.anchorMin = chip.rectTransform.anchorMax = new Vector2(0f, 1f);
            RankRow(chip.transform, 404, false);

            // result screen: a strip between the stats and the buttons, which move down a little to make room
            var result = match.victory;
            var t = result.root.transform.Find("SafeArea");
            var strip = ImageAt(t, "Rank", "PanelDark", 0, -482, 920, 90);
            result.rank = RankRow(strip.transform, 920, true);

            // what the match paid out: coins, account XP and progress to the next pack
            var pay = ImageAt(t, "Rewards", "PanelDark", 0, -576, 920, 84);
            ProImage(pay.transform, "Coin", "UI_Etc/ResourceBar_Icon_Coin", -392, 0, 56, 60);
            result.rewardCoins = TextAt(pay.transform, "Coins", "+45", -290, 0, 150, 50, 40, Gold);
            ProImage(pay.transform, "Star", "IconMisc/Icon_ImageIcon_Star01_s", -150, 2, 50, 50);
            result.rewardXp = TextAt(pay.transform, "Xp", "+60 XP", -20, 0, 210, 50, 40, Color.white);
            ProImage(pay.transform, "Chest", "IconMisc/Icon_ChestIcon_Blue02_m", 160, 2, 78, 66);
            result.rewardPack = TextAt(pay.transform, "Pack", "PACK 1 / 3", 320, 0, 250, 50, 36, C("6fe3ff"));
            foreach (var text in new[] { result.rewardCoins, result.rewardXp, result.rewardPack })
            {
                Type(text, display, text.fontSize, text.color, 2);
                text.alignment = TextAnchor.MiddleLeft;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            result.rewards = pay.gameObject;

            Layout(result.playAgain.transform, 0, -700, 650, 140);
            Layout(result.menu.transform, 0, -840, 450, 110);
            EditorUtility.SetDirty(result);
        }

        static void Meta(MatchManager match, LobbyMenu lobby)
        {
            BuildUlti(match);
            BuildRank(match, lobby);
        }

        [MenuItem("HitMaster/Add Ulti Button and Rank")]
        public static void AddMeta()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var match = Object.FindFirstObjectByType<MatchManager>();
            if (Application.isPlaying || scene.path != "Assets/_Project/Scenes/Breakwater.unity" || !match) return;
            display = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Rubik-BoldItalic.ttf");
            bold = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Rubik-Bold.ttf");
            regular = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Rubik-Regular.ttf");
            Meta(match, Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include));
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
