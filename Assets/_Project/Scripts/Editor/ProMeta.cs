using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The real main menu in the Breakwater scene (GUI Pro - Casual Game style): home, heroes, shop, quests, rank + pass.
    // It is built inside the old start screen's panel, so it shows and hides with it; MetaMenu finds everything by name.
    internal static partial class ProLobby
    {
        const string GameScene = "Assets/_Project/Scenes/Breakwater.unity";
        static readonly Color Panel = Hex("0c173cf5"), Row = Hex("16275af0"), Purple = Hex("c98bff");
        const TextAlignmentOptions Left = TextAlignmentOptions.Left;

        static RectTransform Stretch(Transform parent, string name, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            var r = Box(parent, name, Middle, 0, 0, 0, 0);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(-right, -top);
            return r;
        }

        static Image Frame(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h, Color tint) =>
            Img(parent, name, "Frame/BasicFrame_Round20", anchor, x, y, w, h, tint);

        static Image AlertDot(Transform parent, float x, float y)
        {
            var dot = Img(parent, "Alert", "UI_Etc/Alert_Text_s_Red", Middle, x, y, 54, 54);
            Txt(dot.transform, "Count", "!", 28, Middle, 0, 1, 50, 40);
            return dot;
        }

        static Image BigButton(Transform parent, string name, string color, Vector2 anchor, float x, float y, float w, float h, string label, int size)
        {
            var b = Img(parent, name, "Button/Button01_175_" + color, anchor, x, y, w, h);
            Press(b);
            Txt(b.transform, "Label", label, size, Middle, 0, 6, w - 30, h - 20);
            return b;
        }

        [MenuItem("HitMaster/Build Main Menu (GUI Pro)")]
        public static void BuildMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var lobby = Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !lobby)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to build the main menu.");
                return;
            }
            var panel = lobby.menuPanel.transform;
            var old = panel.Find("Meta");
            if (old) Object.DestroyImmediate(old.gameObject);
            var meta = Stretch(panel, "Meta");
            var menu = meta.gameObject.AddComponent<MetaMenu>();
            menu.lobby = lobby;
            menu.logo = lobby.root.transform.Find("SafeArea/Breakwater League")?.gameObject;
            menu.coinIcon = Spr("UI_Etc/ResourceBar_Icon_Coin");
            menu.gemIcon = Spr("UI_Etc/ResourceBar_Icon_Gem_Purple");
            menu.packIcon = Spr("IconMisc/Icon_ChestIcon_Blue02_m");
            menu.cardIcon = Spr("Icon_ItemIcons/128/Icon_Cards");
            menu.opponent = lobby.match != null && lobby.match.enemy != null ? lobby.match.enemy.gameObject : null;

            // a camera of its own for the hero in the menu (a copy of the champion screen's one, pulled back)
            var source = lobby.championSelect != null ? lobby.championSelect.previewCamera : null;
            if (source != null)
            {
                var found = source.transform.parent.Find("CM_Lobby");
                var cam = found ? found.gameObject : Object.Instantiate(source, source.transform.parent);
                cam.name = "CM_Lobby";
                cam.transform.SetPositionAndRotation(new Vector3(0f, 2.9f, -14.6f), Quaternion.Euler(13f, 0f, 0f));
                cam.SetActive(false);
                menu.heroCamera = cam;
            }

            // the tab bar's background runs to the bottom edge
            var bar = Img(meta, "Tab bar", "Frame/BasicFrame_Square", Bottom, 0, 0, 0, 0, Hex("0a1436"));
            bar.rectTransform.anchorMin = new Vector2(0, 0);
            bar.rectTransform.anchorMax = new Vector2(1, 0);
            bar.rectTransform.pivot = new Vector2(.5f, 0);
            bar.rectTransform.anchoredPosition = new Vector2(0, -300);
            bar.rectTransform.sizeDelta = new Vector2(0, 476);

            MenuHome(Stretch(meta, "Home"));
            MenuHeroes(Stretch(meta, "Heroes"));
            MenuShop(Stretch(meta, "Shop"));
            MenuQuests(Stretch(meta, "Quests"));
            MenuRank(Stretch(meta, "Rank"));
            MenuTop(Stretch(meta, "Top"));
            MenuTabs(Stretch(meta, "Tabs"));
            MenuModes(Stretch(meta, "Modes"));
            MenuPopup(Stretch(meta, "Popup"));
            var toast = Frame(meta, "Toast", Bottom, 0, 720, 760, 84, Hex("071030f5"));
            Txt(toast.transform, "Text", "", 34, Middle, 0, 2, 720, 60, Yellow);

            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void MenuTop(Transform top)
        {
            var profile = Frame(top, "Profile", TopLeft, 252, -100, 456, 136, Navy);
            Press(profile);
            Img(profile.transform, "Avatar back", "Frame/ProfileFrame01_Inner_Blue", Middle, -160, 0, 108, 108);
            Img(profile.transform, "Avatar", null, Middle, -160, 2, 104, 104).preserveAspect = true;
            Img(profile.transform, "Avatar ring", "Frame/ProfileFrame01_Border", Middle, -160, 0, 122, 126);
            var level = Img(profile.transform, "Level", "Slider/Slider_Level01_Badge_Blue", Middle, -112, -40, 46, 52);
            Txt(level.transform, "Number", "1", 26, Middle, 0, 2, 44, 34);
            Txt(profile.transform, "Name", "PLAYER", 44, Middle, 34, 30, 230, 50, Color.white, Left);
            Img(profile.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, -58, -28, 50, 42);
            Txt(profile.transform, "Trophies", "0", 36, Middle, 30, -27, 120, 44, Yellow, Left);
            var league = Bar(profile.transform, "League", Middle, 140, -28, 150, 34, "Slider/Slider_Level01_Fill_Yellow", .3f);
            Txt(league, "Name", "BRONZE", 22, Middle, 0, 1, 140, 30);
            Img(profile.transform, "More", "IconMisc/Icon_PictoIcon_Next01", Middle, 206, 30, 18, 32, Soft);

            MenuWallet(top, "Coins", -392, "UI_Etc/ResourceBar_Icon_Coin", "UI_Etc/ResourceBar_Btn_Single_Green");
            MenuWallet(top, "Gems", -142, "UI_Etc/ResourceBar_Icon_Gem_Purple", "UI_Etc/ResourceBar_Btn_Single_Purple");
            var gear = Img(top, "Settings", "Button/Button_Square03_Navy", TopRight, -78, -196, 96, 96);
            Press(gear);
            Img(gear.transform, "Icon", "IconMisc/Icon_PictoIcon_Setting", Middle, 0, 4, 54, 56);
        }

        static void MenuWallet(Transform top, string name, float x, string icon, string plus)
        {
            var pill = Img(top, name, "UI_Etc/ResourceBar_Bg", TopRight, x, -70, 224, 64, Hex("0a1638f0"));
            Press(pill);
            Img(pill.transform, "Icon", icon, Middle, -96, 2, 66, 72);
            Txt(pill.transform, "Amount", "0", 38, Middle, -4, 1, 120, 48);
            var add = Img(pill.transform, "Add", plus, Middle, 88, 0, 52, 56);
            Img(add.transform, "Plus", "UI_Etc/ResourceBar_Btn_Icon_Add", Middle, 0, 2, 26, 26);
        }

        static void MenuHome(Transform home)
        {
            var pack = Frame(home, "Pack", TopLeft, 252, -248, 456, 116, Navy);
            Press(pack);
            Img(pack.transform, "Chest", "IconMisc/Icon_ChestIcon_Blue02_m", Middle, -164, 2, 108, 92);
            Txt(pack.transform, "Title", "NEXT PACK", 32, Middle, 50, 28, 290, 40, Sky, Left);
            for (int i = 0; i < 3; i++)
            {
                var pip = Img(pack.transform, "P" + i, "Slider/Slider_Level01_Bg", Middle, -70 + i * 56, -22, 50, 26, Deep);
                Img(pip.transform, "On", "Slider/Slider_Level01_Bg", Middle, 0, 0, 44, 20, Green);
            }
            Txt(pack.transform, "Hint", "3 MORE DUELS", 22, Middle, 150, -22, 160, 34, Yellow);
            AlertDot(pack.transform, 214, 48);

            var friends = Img(home, "Friends", "Button/Button_Square03_Navy", TopRight, -186, -196, 96, 96);
            Press(friends);
            Img(friends.transform, "Icon", "IconMisc/Icon_MenuIcon04_Friends", Middle, 0, 4, 66, 58);

            var plate = Box(home, "HeroName", Top, 0, -372, 700, 110);
            plate.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Txt(plate, "Name", "CHOPPER", 88, Middle, 0, 8, 700, 100);
            Txt(plate, "Trait", "RAPID FIRE", 32, Middle, 0, -54, 400, 38, Sky);

            var row = Img(home, "HeroLevel", null, Bottom, 0, 596, 620, 100, new Color(0, 0, 0, 0));
            Press(row);
            var cards = Bar(row.transform, "Cards", Middle, -18, 0, 360, 50, "Slider/Slider_Level01_Fill_Blue", .5f);
            Txt(cards, "Count", "0 / 5", 32, Middle, 14, 1, 240, 40);
            var badge = Img(row.transform, "Level", "Slider/Slider_Level01_Badge_Blue", Middle, -206, 2, 88, 98);
            Txt(badge.transform, "Number", "1", 50, Middle, 0, 4, 80, 60);
            Img(row.transform, "Card icon", "Icon_ItemIcons/128/Icon_Cards", Middle, 176, 2, 68, 68);
            var up = Img(row.transform, "Upgrade", "Button/Button01_175_Green", Middle, 262, 0, 96, 84);
            Img(up.transform, "Arrow", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 4, 22, 40).rectTransform.localEulerAngles = new Vector3(0, 0, 90);

            var mode = Frame(home, "Mode", Bottom, 0, 478, 560, 92, Navy);
            Press(mode);
            Img(mode.transform, "Icon", "IconMisc/Icon_ImageIcon_Knife_Battle", Middle, -216, 2, 74, 68);
            Txt(mode.transform, "Name", "QUICK DUEL", 42, Middle, -24, 2, 290, 50, Color.white, Left);
            Txt(mode.transform, "Format", "1v1", 32, Middle, 158, 1, 90, 40, Sky);
            Img(mode.transform, "Change", "IconMisc/Icon_PictoIcon_Next01", Middle, 236, 0, 22, 40, Soft);

            var play = Img(home, "Play", "Button/Button01_225_Yellow", Bottom, 0, 326, 620, 196);
            Press(play);
            play.gameObject.AddComponent<UiPulse>();
            Txt(play.transform, "Label", "PLAY", 118, Middle, -34, 14, 420, 130);
            Img(play.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 196, 26, 56, 48);
            Txt(play.transform, "Reward", "+30", 40, Middle, 198, -22, 110, 46);
        }

        static void MenuHeroes(Transform page)
        {
            var panel = Frame(page, "Panel", Bottom, 0, 0, 0, 0, Panel);
            panel.rectTransform.anchorMin = new Vector2(0, 0);
            panel.rectTransform.anchorMax = new Vector2(1, 0);
            panel.rectTransform.pivot = new Vector2(.5f, 0);
            panel.rectTransform.anchoredPosition = new Vector2(0, 190);
            panel.rectTransform.sizeDelta = new Vector2(-40, 800);
            panel.raycastTarget = true;

            var detail = Box(page, "Detail", Bottom, 0, 880, 1000, 190);
            Txt(detail, "Name", "CHOPPER", 56, Middle, -190, 54, 600, 64, Color.white, Left);
            Txt(detail, "Stats", "", 30, Middle, -190, -4, 600, 40, Soft, Left);
            Txt(detail, "Ulti", "", 28, Middle, -190, -50, 600, 36, Soft, Left);
            var up = BigButton(detail, "Upgrade", "Green", Middle, 318, 4, 340, 150, "UPGRADE", 40);
            ((RectTransform)up.transform.Find("Label")).anchoredPosition = new Vector2(0, 30);
            Img(up.transform, "Coin", "UI_Etc/ResourceBar_Icon_Coin", Middle, -50, -22, 46, 50);
            Txt(up.transform, "Cost", "50", 38, Middle, 24, -22, 120, 44, Color.white, Left);

            for (int i = 0; i < 6; i++)
            {
                float x = (i % 3 - 1) * 334f, y = 630 - (i / 3) * 276f;
                var card = Img(page, "Card" + i, "Button/Button_Square06_Navy", Bottom, x, y, 320, 262);
                Press(card);
                var sel = Img(card.transform, "Selected", "Button/Button01_175_Blue", Middle, 0, 0, 320, 262);
                Img(sel.transform, "Check", "UI_Etc/Toggle01_Check_Green", Middle, -128, 100, 60, 60);
                Img(card.transform, "Face", null, Middle, -70, 30, 150, 150).preserveAspect = true;
                Txt(card.transform, "Name", "HERO", 36, Middle, 70, 62, 170, 44);
                var badge = Img(card.transform, "Level", "Slider/Slider_Level01_Badge_Blue", Middle, 70, 4, 64, 72);
                Txt(badge.transform, "Number", "1", 38, Middle, 0, 3, 60, 46);
                var cards = Bar(card.transform, "Cards", Middle, 0, -86, 270, 40, "Slider/Slider_Level01_Fill_Blue", .5f);
                Txt(cards, "Count", "0 / 5", 26, Middle, 0, 1, 220, 34);
                AlertDot(card.transform, 136, 108);
            }
        }

        /// <summary>A page that fills the space between the top bar and the tab bar.</summary>
        static RectTransform Page(Transform page, string title)
        {
            var panel = Frame(page, "Panel", Middle, 0, 0, 0, 0, Panel);
            var r = panel.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(20, 190);
            r.offsetMax = new Vector2(-20, -260);
            panel.raycastTarget = true;
            Txt(page, "Title", title, 64, Top, 0, -318, 800, 76);
            return r;
        }

        static Image ShopTile(Transform page, string name, float x, float y, float w, string icon, float iw, float ih, string title, string price, string priceIcon, string color)
        {
            var tile = Img(page, name, "Button/Button_Square06_Navy", Top, x, y, w, 250);
            Press(tile);
            if (icon != null) Img(tile.transform, "Icon", icon, Middle, 0, 46, iw, ih);
            Txt(tile.transform, "Title", title, 28, Middle, 0, -34, w - 20, 36, Soft);
            var buy = Img(tile.transform, "Price", "Button/Button01_175_" + color, Middle, 0, -86, w - 40, 62);
            if (priceIcon != null) Img(buy.transform, "Icon", priceIcon, Middle, -46, 3, 40, 44);
            Txt(buy.transform, "Amount", price, 30, Middle, priceIcon != null ? 18 : 0, 3, w - 60, 40);
            return tile;
        }

        static void MenuShop(Transform page)
        {
            Page(page, "SHOP");
            Txt(page, "H1", "TODAY", 36, Top, -330, -404, 300, 44, Sky, Left);
            var gift = ShopTile(page, "Gift", -330, -560, 310, "IconMisc/Icon_ImageIcon_Gift_Blue", 130, 130, "DAILY GIFT", "FREE", null, "Green");
            gift.transform.Find("Price/Amount").name = "State";
            gift.transform.Find("Price/State").SetParent(gift.transform, true);
            var bundle = ShopTile(page, "Bundle", 165, -560, 650, null, 0, 0, "", PlayerProfile.BundleCoins.ToString(), "UI_Etc/ResourceBar_Icon_Coin", "Blue");
            Img(bundle.transform, "Face", null, Middle, -210, 40, 150, 150).preserveAspect = true;
            Img(bundle.transform, "Cards", "Icon_ItemIcons/128/Icon_Cards", Middle, -120, 0, 80, 80);
            Txt(bundle.transform, "Left", "2 LEFT TODAY", 26, Middle, 90, 20, 380, 34, Yellow);
            var title = (RectTransform)bundle.transform.Find("Title");
            title.anchoredPosition = new Vector2(90, 66);
            title.sizeDelta = new Vector2(400, 44);
            title.GetComponent<TMP_Text>().fontSize = 34;
            title.GetComponent<TMP_Text>().color = Color.white;

            Txt(page, "H2", "FOR GEMS", 36, Top, -330, -724, 300, 44, Sky, Left);
            ShopTile(page, "Pack", -250, -880, 470, "IconMisc/Icon_ChestIcon_Gold01_l", 170, 144, "BREAKWATER PACK  ·  10 CARDS", PlayerProfile.PackGems.ToString(), "UI_Etc/ResourceBar_Icon_Gem_Purple", "Purple");
            ShopTile(page, "CoinPile", 250, -880, 470, "Icon_ItemIcons/128/Icon_Golds", 130, 130, PlayerProfile.CoinPile + " COINS", PlayerProfile.CoinPileGems.ToString(), "UI_Etc/ResourceBar_Icon_Gem_Purple", "Purple");

            Txt(page, "H3", "GEMS", 36, Top, -330, -1044, 300, 44, Sky, Left);
            string[] amounts = { "80", "500", "1,200" };
            string[] icons = { "ShopItem_Gem_Purple_1", "ShopItem_Gem_Purple_3", "ShopItem_Gem_Purple_5" };
            for (int i = 0; i < 3; i++)
            {
                var tile = ShopTile(page, "Soon" + i, (i - 1) * 334, -1200, 310, "Icon_ShopItems/" + icons[i], 150, 130, amounts[i] + " GEMS", "SOON", null, "Gray");
                tile.color = new Color(1, 1, 1, .6f);
                tile.GetComponent<Button>().interactable = false;
            }
        }

        static void QuestRow(Transform page, int index, float y, string icon, string title, string reward, string rewardIcon)
        {
            var row = Frame(page, "Q" + index, Top, 0, y, 980, 170, Row);
            Img(row.transform, "Icon", icon, Middle, -400, 0, 120, 120);
            Txt(row.transform, "Title", title, 40, Middle, -90, 36, 460, 50, Color.white, Left);
            var bar = Bar(row.transform, "Bar", Middle, -90, -30, 460, 46, "Slider/Slider_Level01_Fill_Yellow", .5f);
            Txt(bar, "Count", "0 / 2", 28, Middle, 0, 1, 300, 38);
            var prize = Frame(row.transform, "Reward", Middle, 340, 0, 240, 130, Deep);
            Img(prize.transform, "Icon", rewardIcon, Middle, -60, 0, 84, 84);
            Txt(prize.transform, "Amount", reward, 40, Middle, 50, 0, 130, 50, Yellow);
            var done = Img(row.transform, "Done", "UI_Etc/Toggle01_Check_Green", Middle, 446, 56, 64, 64);
            done.gameObject.SetActive(false);
        }

        static void MenuQuests(Transform page)
        {
            Page(page, "QUESTS");
            Txt(page, "Daily", "TODAY", 38, Top, -150, -410, 660, 46, Sky, Left);
            QuestRow(page, 0, -530, "Icon_ItemIcons/128/Icon_Battle", "FINISH " + PlayerProfile.DailyFinishGoal + " DUELS", "+1", "IconMisc/Icon_ChestIcon_Blue02_m");
            QuestRow(page, 1, -716, "Icon_ItemIcons/128/Icon_Target", "LAND " + PlayerProfile.DailyHitGoal + " HITS", "+" + PlayerProfile.DailyHitCoins, "UI_Etc/ResourceBar_Icon_Coin");
            Txt(page, "Weekly", "THIS WEEK", 38, Top, -150, -850, 660, 46, Sky, Left);
            QuestRow(page, 2, -970, "Icon_ItemIcons/128/Icon_Crown", "FINISH " + PlayerProfile.WeeklyFinishGoal + " DUELS", "+" + PlayerProfile.WeeklyPacks, "IconMisc/Icon_ChestIcon_Blue02_m");
            Txt(page, "Note", "Win or lose, every finished duel counts.\nRewards are added on their own.", 30, Top, 0, -1130, 900, 90, Soft);
        }

        static void MenuRank(Transform page)
        {
            Page(page, "RANK");
            var league = Frame(page, "League", Top, 0, -470, 980, 180, Row);
            Img(league.transform, "Cup", "IconMisc/Icon_ImageIcon_Trophy_l", Middle, -390, 0, 150, 122);
            Txt(league.transform, "Name", "BRONZE", 60, Middle, -70, 40, 460, 66, Yellow, Left);
            var bar = Bar(league.transform, "Bar", Middle, -40, -36, 520, 50, "Slider/Slider_Level01_Fill_Yellow", .3f);
            Txt(bar, "Count", "0 / 150", 30, Middle, 0, 1, 400, 40);
            Txt(league.transform, "Next", "150 to Silver", 30, Middle, 360, -36, 240, 40, Soft);

            var ladder = Box(page, "Ladder", Top, 0, -640, 980, 130);
            for (int i = 0; i < PlayerRank.Leagues.Length; i++)
            {
                var l = PlayerRank.Leagues[i];
                var slot = Box(ladder, "L" + i, Middle, (i - 2.5f) * 162, 0, 156, 130);
                var here = Frame(slot, "Here", Middle, 0, 0, 156, 130, Hex("2a4a9a"));
                here.gameObject.SetActive(false);
                var cup = Img(slot, "Cup", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 0, 22, 70, 60);
                Txt(slot, "Name", l.name.ToUpperInvariant(), 22, Middle, 0, -24, 150, 28, l.color);
                Txt(slot, "From", l.from.ToString("N0"), 22, Middle, 0, -48, 150, 28, Soft);
            }

            var pass = Box(page, "Pass", Top, 0, -1210, 980, 980);
            Txt(pass, "Title", "RANK PASS  <color=#C9DCFF><size=60%>SEASON 1</size></color>", 54, Top, -170, -40, 620, 64, Color.white, Left);
            Txt(pass, "Tier", "TIER 0 / 12", 34, Top, 330, -40, 300, 44, Yellow);
            var xp = Bar(pass, "Bar", Top, 0, -104, 960, 46, "Slider/Slider_Level01_Fill_Blue", .2f);
            Txt(xp, "Count", "0 / 100 XP", 28, Middle, 0, 1, 400, 38);
            Txt(pass, "Free", "FREE", 26, Top, -40, -152, 300, 32, Sky);
            Txt(pass, "Premium", "PREMIUM  ·  SOON", 26, Top, 330, -152, 300, 32, Purple);
            for (int i = 0; i < 5; i++)
            {
                var row = Frame(pass, "T" + i, Top, 0, -224 - i * 112, 960, 104, Row);
                var num = Img(row.transform, "Badge", "Slider/Slider_Level01_Badge_Yellow", Middle, -410, 0, 76, 84);
                Txt(row.transform, "Number", "1", 40, Middle, -410, 3, 70, 50);
                Img(row.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, -270, 0, 76, 76);
                Txt(row.transform, "Amount", "70", 38, Middle, -110, 0, 220, 46, Color.white, Left);
                Txt(row.transform, "State", "LOCKED", 28, Middle, 70, 0, 170, 36, Soft);
                var lockPlate = Frame(row.transform, "Premium", Middle, 330, 0, 270, 84, Deep);
                Img(lockPlate.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_s", Middle, -90, 0, 40, 50);
                Txt(lockPlate.transform, "What", i % 2 == 0 ? "Hero skin" : "20 gems", 28, Middle, 30, 0, 180, 36, Purple);
            }
            BigButton(pass, "Claim", "Green", Top, 0, -850, 520, 130, "CLAIM", 50);
        }

        static void MenuTabs(Transform tabs)
        {
            string[] names = { "SHOP", "HEROES", "BATTLE", "QUESTS", "RANK" };
            string[] icons = { "Icon_Shop", "Icon_Cards", "Icon_Battle", "Icon_Quest", "Icon_Trophy" };
            for (int i = 0; i < names.Length; i++)
            {
                var tab = Img(tabs, "Tab" + i, "Button/Button_Square06_Navy", Bottom, (i - 2) * 210f, 86, 196, 148);
                Press(tab);
                var focus = Img(tab.transform, "Focus", "Button/Button01_175_Blue", Middle, 0, 14, 214, 184);
                focus.gameObject.SetActive(i == 2);
                Img(tab.transform, "Icon", "Icon_ItemIcons/128/" + icons[i], Middle, 0, 24, 92, 92);
                Txt(tab.transform, "Label", names[i], 28, Middle, 0, -46, 190, 36);
                AlertDot(tab.transform, 74, 58).gameObject.SetActive(false);
            }
        }

        static Image Dimmer(Transform parent)
        {
            var dim = Img(parent, "Dim", null, Middle, 0, 0, 0, 0, Hex("030924c8"));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = new Vector2(0, -400);
            dim.rectTransform.offsetMax = new Vector2(0, 400);
            Press(dim).transition = Selectable.Transition.None;
            return dim;
        }

        static void MenuModes(Transform modes)
        {
            Dimmer(modes);
            var panel = Frame(modes, "Panel", Middle, 0, -40, 940, 1010, Panel);
            panel.raycastTarget = true;
            Txt(panel.transform, "Title", "CHOOSE MODE", 64, Top, 0, -70, 800, 76);
            string[] names = { "QUICK DUEL", "CREW BATTLE", "HOST A FRIEND", "JOIN A FRIEND" };
            string[] notes = { "1v1  ·  first to 2 K.O.s  ·  trophies", "2v2 with a bot partner  ·  trophies", "Create a room and share the code", "Enter a code or find a Wi-Fi game" };
            string[] icons = { "IconMisc/Icon_ImageIcon_Knife_Battle", "Icon_ItemIcons/128/Icon_Clan", "IconMisc/Icon_MenuIcon04_Friends", "Icon_ItemIcons/128/Icon_Key_Gold" };
            for (int i = 0; i < names.Length; i++)
            {
                var row = Img(panel.transform, "M" + i, i < 2 ? "Button/Button01_175_Blue" : "Button/Button_Square06_Navy", Top, 0, -230 - i * 196, 860, 176);
                Press(row);
                Img(row.transform, "Icon", icons[i], Middle, -340, 8, 110, 110);
                Txt(row.transform, "Name", names[i], 50, Middle, 60, 34, 640, 58, Color.white, Left);
                Txt(row.transform, "Note", notes[i], 28, Middle, 60, -22, 640, 36, Soft, Left);
            }
            Txt(panel.transform, "Hint", "Friend matches are friendly: no trophies, everyone at level 1.", 26, Bottom, 0, 50, 860, 36, Soft);
        }

        static void MenuPopup(Transform popup)
        {
            Dimmer(popup);
            var panel = Frame(popup, "Panel", Middle, 0, 20, 860, 760, Panel);
            panel.raycastTarget = true;
            Img(panel.transform, "Glow", "Popup/Common_Popup_Glow", Top, 0, -60, 700, 200, new Color(1, 1, 1, .5f));
            Txt(panel.transform, "Title", "TITLE", 76, Top, 0, -86, 780, 90, Yellow);
            var body = Txt(panel.transform, "Body", "", 40, Middle, 0, 10, 760, 400);
            body.lineSpacing = 18;
            BigButton(panel.transform, "Ok", "Green", Bottom, 0, 100, 420, 130, "OK", 52);
        }
    }
}
