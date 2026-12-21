using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The real main menu in the Breakwater scene (GUI Pro - Casual Game style): home, heroes, shop, quests, rank + pass.
    // Home follows one grid: 24 px margins, a top bar, a column of three equal buttons on each side of the hero, and
    // mode / invite / PLAY at the bottom. The other pages share the same top bar with a back button.
    // It is built inside the old start screen's panel, so it shows and hides with it; MetaMenu finds everything by name.
    internal static partial class ProLobby
    {
        const string GameScene = "Assets/_Project/Scenes/Breakwater.unity";
        static readonly Color Panel = Hex("0c173c"), Row = Hex("16275af0"), Purple = Hex("c98bff");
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

        /// <summary>Everything clickable in the menu gives way a little under the finger.</summary>
        static void AddPressFeel(Transform root)
        {
            foreach (var b in root.GetComponentsInChildren<Button>(true))
                if (b.transition != Selectable.Transition.None && !b.GetComponent<UiPress>()) b.gameObject.AddComponent<UiPress>();
        }

        /// <summary>How far the pages other than home are moved up: they were laid out under a title that is now in the top bar.</summary>
        const float PageShift = 190f;
        const string StageName = "Menu Stage";
        const string CardArt = "Assets/_Project/Art/Breakwater/HeroCards/";

        static Material StageMaterial(string name, bool floor)
        {
            string path = "Assets/_Project/Art/Breakwater/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("HitMaster/Menu Stage"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find("HitMaster/Menu Stage");
            mat.SetFloat("_Floor", floor ? 1 : 0);
            mat.SetColor("_Top", Hex("1428b4"));
            mat.SetColor("_Mid", Hex("0f6cff"));
            mat.SetColor("_Low", Hex("20dcff"));
            mat.SetColor("_Near", Hex("1236b0"));
            mat.SetFloat("_Pattern", .06f);
            mat.SetVector("_Hero", new Vector4(0, 0, -5.9f, 0));
            const string icons = "Assets/_Project/Art/Breakwater/LeagueUI/";
            mat.SetTexture("_IconA", AssetDatabase.LoadAssetAtPath<Texture2D>(icons + "Cleaver.png"));
            mat.SetTexture("_IconB", AssetDatabase.LoadAssetAtPath<Texture2D>(icons + "Bomb.png"));
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        static MenuStage BuildStage()
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == StageName) Object.DestroyImmediate(root);
            var go = new GameObject(StageName);
            var stage = go.AddComponent<MenuStage>();
            Renderer Quad(string name, Vector3 position, Vector3 angles, bool floor)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = name;
                q.transform.SetParent(go.transform, false);
                q.transform.localPosition = position;
                q.transform.localEulerAngles = angles;
                q.transform.localScale = new Vector3(40, 40, 1);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = StageMaterial(floor ? "MenuFloor" : "MenuWall", floor);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return r;
            }
            stage.wall = Quad("Wall", new Vector3(0, 19, -2.6f), Vector3.zero, false);
            stage.floor = Quad("Floor", new Vector3(0, .014f, -22.6f), new Vector3(90, 0, 0), true);
            go.SetActive(false);
            return stage;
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

            // a camera of its own for the hero in the menu (a copy of the champion screen's one; MetaMenu places it)
            var source = lobby.championSelect != null ? lobby.championSelect.previewCamera : null;
            if (source != null)
            {
                var found = source.transform.parent.Find("CM_Lobby");
                var cam = found ? found.gameObject : Object.Instantiate(source, source.transform.parent);
                cam.name = "CM_Lobby";
                cam.transform.SetPositionAndRotation(menu.homeCamera, Quaternion.Euler(menu.homePitch, 0f, 0f));
                cam.SetActive(false);
                menu.heroCamera = cam;
            }
            menu.stage = BuildStage();

            MenuHome(Stretch(meta, "Home"));
            MenuHeroes(Stretch(meta, "Heroes"));
            MenuShop(Stretch(meta, "Shop", top: -PageShift));
            MenuQuests(Stretch(meta, "Quests", top: -PageShift));
            MenuRank(Stretch(meta, "Rank", top: -PageShift));
            MenuTop(Stretch(meta, "Top"));
            MenuModes(Stretch(meta, "Modes"));
            var sheet = Stretch(meta, "Invite");
            MenuInvite(sheet);
            menu.invite = sheet.gameObject.AddComponent<InviteSheet>();
            menu.invite.lobby = lobby;
            lobby.invite = menu.invite;
            sheet.gameObject.SetActive(false);
            MenuPopup(Stretch(meta, "Popup"));
            var toast = Frame(meta, "Toast", Bottom, 0, 470, 760, 84, Hex("071030f5"));
            Txt(toast.transform, "Text", "", 34, Middle, 0, 2, 720, 60, Yellow);
            AddPressFeel(meta);

            EditorUtility.SetDirty(menu);
            EditorUtility.SetDirty(lobby);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void MenuTop(Transform top)
        {
            var profile = Frame(top, "Profile", TopLeft, 236, -86, 424, 124, Navy);
            Press(profile);
            Img(profile.transform, "Avatar back", "Frame/ProfileFrame01_Inner_Blue", Middle, -148, 0, 98, 98);
            Img(profile.transform, "Avatar", null, Middle, -148, 2, 94, 94).preserveAspect = true;
            Img(profile.transform, "Avatar ring", "Frame/ProfileFrame01_Border", Middle, -148, 0, 110, 114);
            var level = Img(profile.transform, "Level", "Slider/Slider_Level01_Badge_Blue", Middle, -106, -36, 44, 50);
            Txt(level.transform, "Number", "1", 25, Middle, 0, 2, 44, 34);
            Txt(profile.transform, "Name", "PLAYER", 40, Middle, 60, 27, 290, 48, Color.white, Left);
            Img(profile.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, -62, -25, 46, 39);
            Txt(profile.transform, "Trophies", "0", 34, Middle, 10, -24, 90, 42, Yellow, Left);
            var league = Bar(profile.transform, "League", Middle, 122, -25, 144, 34, "Slider/Slider_Level01_Fill_Yellow", .3f);
            Txt(league, "Name", "BRONZE", 22, Middle, 0, 1, 136, 30);

            // the other pages: back and the page's name, in the same place
            var back = Img(top, "Back", null, TopLeft, 236, -86, 424, 124, new Color(0, 0, 0, 0));
            Press(back);
            var arrow = Img(back.transform, "Button", "Button/Button01_175_Blue", Middle, -152, 0, 120, 112);
            Img(arrow.transform, "Icon", "IconMisc/Icon_PictoIcon_Back", Middle, 0, 5, 56, 52);
            Txt(back.transform, "Title", "HEROES", 62, Middle, 66, 2, 290, 76, Color.white, Left);
            back.gameObject.SetActive(false);

            MenuWallet(top, "Coins", -471, "UI_Etc/ResourceBar_Icon_Coin", "UI_Etc/ResourceBar_Btn_Single_Green");
            MenuWallet(top, "Gems", -241, "UI_Etc/ResourceBar_Icon_Gem_Purple", "UI_Etc/ResourceBar_Btn_Single_Purple");
            var gear = Img(top, "Settings", "Button/Button_Square03_Navy", TopRight, -72, -86, 96, 96);
            Press(gear);
            Img(gear.transform, "Icon", "IconMisc/Icon_PictoIcon_Setting", Middle, 0, 4, 54, 56);
        }

        static void MenuWallet(Transform top, string name, float x, string icon, string plus)
        {
            var pill = Img(top, name, "UI_Etc/ResourceBar_Bg", TopRight, x, -86, 196, 62, Hex("0a1638f0"));
            Press(pill);
            Img(pill.transform, "Icon", icon, Middle, -84, 2, 60, 66);
            Txt(pill.transform, "Amount", "0", 34, Middle, -4, 1, 104, 46);
            var add = Img(pill.transform, "Add", plus, Middle, 76, 0, 48, 52);
            Img(add.transform, "Plus", "UI_Etc/ResourceBar_Btn_Icon_Add", Middle, 0, 2, 24, 24);
        }

        const float TileW = 164, TileH = 124, TileStep = 184;

        /// <summary>One button of a side column: the icon stands out over its top edge, the label sits at its foot.</summary>
        static void SideTile(Transform home, string name, bool right, int row, string icon, float iw, float ih, string label)
        {
            float x = 24 + TileW * .5f;
            var tile = Img(home, name, "Button/Button_Square06_Navy", right ? TopRight : TopLeft, right ? -x : x, -278 - row * TileStep, TileW, TileH);
            Press(tile);
            Img(tile.transform, "Icon", icon, Middle, 0, 34, iw, ih);
            Txt(tile.transform, "Label", label, 30, Middle, 0, -32, TileW - 8, 38);
            AlertDot(tile.transform, right ? -70 : 70, 56).gameObject.SetActive(false);
        }

        static void MenuHome(Transform home)
        {
            // ---- the hero's name and level, over its head and between the two columns
            var plate = Box(home, "HeroName", Top, 0, -224, 640, 100);
            plate.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Txt(plate, "Name", "CHOPPER", 88, Middle, 0, 0, 640, 100);
            var row = Img(home, "HeroLevel", null, Top, 0, -318, 460, 92, new Color(0, 0, 0, 0));
            Press(row);
            var cards = Bar(row.transform, "Cards", Middle, 8, 0, 270, 48, "Slider/Slider_Level01_Fill_Blue", .5f);
            Txt(cards, "Count", "0 / 5", 30, Middle, 12, 1, 200, 40);
            var badge = Img(row.transform, "Level", "Slider/Slider_Level01_Badge_Blue", Middle, -142, 2, 80, 90);
            Txt(badge.transform, "Number", "1", 44, Middle, 0, 4, 74, 56);
            var up = Img(row.transform, "Upgrade", "Button/Button01_175_Green", Middle, 184, 0, 74, 70);
            Img(up.transform, "Arrow", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 4, 18, 32).rectTransform.localEulerAngles = new Vector3(0, 0, 90);

            // ---- left: places to go. right: what you are working towards
            SideTile(home, "Shop", false, 0, "Icon_ItemIcons/128/Icon_Shop", 112, 112, "SHOP");
            SideTile(home, "Heroes", false, 1, "Icon_ItemIcons/128/Icon_Cards", 112, 112, "HEROES");
            SideTile(home, "Quests", false, 2, "Icon_ItemIcons/128/Icon_Quest", 112, 112, "QUESTS");
            SideTile(home, "Rank", true, 0, "Icon_ItemIcons/128/Icon_Trophy", 112, 112, "RANK");
            SideTile(home, "Pack", true, 1, "IconMisc/Icon_ChestIcon_Blue02_m", 124, 106, "PACK");
            SideTile(home, "Gift", true, 2, "Icon_ItemIcons/128/Icon_Gift", 112, 112, "FREE!");

            // ---- what you play, who with, and PLAY
            var mode = Frame(home, "Mode", Bottom, 0, 322, 1032, 128, Navy);
            Press(mode);
            Img(mode.transform, "Icon", "IconMisc/Icon_ImageIcon_Knife_Battle", Middle, -440, 2, 100, 92);
            Txt(mode.transform, "Name", "QUICK DUEL", 50, Middle, -140, 22, 460, 58, Color.white, Left);
            Txt(mode.transform, "Note", "1v1", 32, Middle, -140, -28, 460, 40, Sky, Left);
            Img(mode.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 236, 0, 60, 50);
            Txt(mode.transform, "Reward", "+30", 42, Middle, 322, 0, 100, 50, Yellow, Left);
            var change = Img(mode.transform, "Change", "Button/Button01_175_Yellow", Middle, 448, 0, 96, 98);
            Img(change.transform, "Icon", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 4, 26, 46);

            var invite = Img(home, "Invite", "Button/Button01_175_Blue", Bottom, -342, 138, 348, 200);
            Press(invite);
            Img(invite.transform, "Icon", "Icon_ItemIcons/128/Icon_Friends", Middle, 0, 44, 132, 132);
            var plus = Img(invite.transform, "Badge", "UI_Etc/ResourceBar_Btn_Single_Green", Middle, 66, 78, 52, 56);
            Img(plus.transform, "Plus", "UI_Etc/ResourceBar_Btn_Icon_Add", Middle, 0, 2, 26, 26);
            Txt(invite.transform, "Label", "INVITE", 52, Middle, 0, -48, 320, 62);

            var play = Img(home, "Play", "Button/Button01_225_Yellow", Bottom, 184, 138, 664, 200);
            Press(play);
            Txt(play.transform, "Label", "PLAY", 128, Middle, 0, 10, 600, 140);
            var shape = Img(play.transform, "Shine", "Button/Button01_225_Yellow", Middle, 0, 0, 0, 0);
            shape.rectTransform.anchorMin = Vector2.zero;
            shape.rectTransform.anchorMax = Vector2.one;
            shape.rectTransform.sizeDelta = Vector2.zero;
            shape.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var light = Stretch(shape.transform, "Light", bottom: 14).gameObject.AddComponent<UiShine>();
            light.color = new Color(1, 1, .92f, .6f);
            light.width = .5f;
            light.raycastTarget = false;
        }

        static void MenuHeroes(Transform page)
        {
            // ---- right of the live hero: who it is and what it does
            var info = Frame(page, "Info", TopRight, -288, -442, 528, 560, Hex("0c173cd8"));
            Txt(info.transform, "Name", "CHOPPER", 68, Top, 0, -56, 480, 78, Color.white, Left);
            Img(info.transform, "Ability", null, Top, -216, -122, 48, 48, Yellow).preserveAspect = true;
            Txt(info.transform, "Trait", "RAPID FIRE", 36, Top, 34, -122, 420, 44, Yellow, Left);
            string[] names = { "HEALTH", "DAMAGE", "AMMO", "RELOAD" };
            string[] icons = { "Icon_Heart", "Icon_Sword", "Icon_Missile", "Icon_Timer" };
            for (int i = 0; i < names.Length; i++)
            {
                var row = Frame(info.transform, "S" + i, Top, 0, -190 - i * 68, 488, 60, Row);
                Img(row.transform, "Icon", "Icon_ItemIcons/128/" + icons[i], Middle, -210, 0, 52, 52);
                Txt(row.transform, "Key", names[i], 28, Middle, -88, 0, 170, 36, Soft, Left);
                Txt(row.transform, "Value", "100", 34, Middle, 116, 0, 230, 42, Color.white, TextAlignmentOptions.Right);
            }
            var shot = Txt(info.transform, "Shot", "", 28, Bottom, 0, 58, 480, 84, Color.white, TextAlignmentOptions.Center);
            shot.textWrappingMode = TextWrappingModes.Normal;

            // ---- level, cards and the upgrade button in one strip
            var detail = Frame(page, "Detail", Bottom, 0, 888, 1032, 140, Panel);
            var badge = Img(detail.transform, "Level", "Slider/Slider_Level01_Badge_Blue", Middle, -440, 2, 100, 112);
            Txt(badge.transform, "Number", "1", 54, Middle, 0, 5, 90, 66);
            Txt(detail.transform, "Ulti", "", 28, Middle, -140, 34, 460, 36, Purple, Left);
            var bar = Bar(detail.transform, "Cards", Middle, -140, -20, 460, 52, "Slider/Slider_Level01_Fill_Blue", .5f);
            Txt(bar, "Count", "0 / 5", 32, Middle, 0, 1, 300, 42);
            Img(detail.transform, "Card icon", "Icon_ItemIcons/128/Icon_Cards", Middle, 96, -18, 72, 72);
            var up = BigButton(detail.transform, "Upgrade", "Green", Middle, 326, 0, 344, 116, "UPGRADE", 40);
            ((RectTransform)up.transform.Find("Label")).anchoredPosition = new Vector2(0, 26);
            Img(up.transform, "Coin", "UI_Etc/ResourceBar_Icon_Coin", Middle, -46, -18, 42, 46);
            Txt(up.transform, "Cost", "50", 36, Middle, 30, -17, 110, 44, Color.white, Left);

            // ---- the roster
            for (int i = 0; i < 6; i++) HeroCard(page, i, (i % 3 - 1) * 348f, 612 - (i / 3) * 398f);
        }

        /// <summary>A portrait card: the art fills it, name and card count sit in their own band below.</summary>
        static void HeroCard(Transform page, int i, float x, float y)
        {
            const float w = 336, h = 382, art = 276;
            var champions = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include);
            string hero = champions && i < champions.list.Length ? champions.list[i].displayName : "Hero";

            var card = Img(page, "Card" + i, "Button/Button_Square06_Navy", Bottom, x, y, w, h);
            Press(card);
            var window = Img(card.transform, "Art", "Frame/PanelFrame01_Round_Bg", Top, 0, -art * .5f - 9, w - 18, art);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var rays = Stretch(window.transform, "Rays").gameObject.AddComponent<HeroBackdrop>();
            rays.color = HeroBackdrop.ColorOf(i);
            rays.raycastTarget = false;
            var face = Img(window.transform, "Face", null, Middle, 0, 0, w - 18, w - 18);
            face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardArt + hero + ".png");
            if (!face.sprite && champions && i < champions.list.Length) face.sprite = champions.list[i].portrait;
            face.preserveAspect = true;

            Txt(card.transform, "Name", hero.ToUpperInvariant(), 42, Bottom, 0, 74, w - 24, 50);
            var bar = Bar(card.transform, "Cards", Bottom, 0, 34, w - 48, 36, "Slider/Slider_Level01_Fill_Blue", .5f);
            Txt(bar, "Count", "0 / 5", 25, Middle, 0, 1, 220, 32);
            var badge = Img(card.transform, "Level", "Slider/Slider_Level01_Badge_Blue", TopLeft, 44, -48, 72, 82);
            Txt(badge.transform, "Number", "1", 40, Middle, 0, 4, 66, 50);
            var up = Img(card.transform, "Upgrade", "Button/Button01_175_Green", Bottom, w * .5f - 34, 40, 58, 58);
            Img(up.transform, "Arrow", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 3, 15, 27).rectTransform.localEulerAngles = new Vector3(0, 0, 90);

            var selected = Img(card.transform, "Selected", "Frame/CardFrame07_Focus", Middle, 0, 4, w + 38, h + 30);
            selected.type = Image.Type.Sliced;
            Img(selected.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -52, -48, 64, 64);
        }

        /// <summary>A page that fills the screen under the top bar.</summary>
        static RectTransform Page(Transform page, float height)
        {
            var panel = Frame(page, "Panel", Middle, 0, 0, 0, 0, Panel);
            var r = panel.rectTransform;
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(24, -(PageShift + 160 + height));
            r.offsetMax = new Vector2(-24, -(PageShift + 160));
            panel.raycastTarget = true;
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
            Page(page, 1010);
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
            Page(page, 860);
            Txt(page, "Daily", "TODAY", 38, Top, -150, -410, 660, 46, Sky, Left);
            QuestRow(page, 0, -530, "Icon_ItemIcons/128/Icon_Battle", "FINISH " + PlayerProfile.DailyFinishGoal + " DUELS", "+1", "IconMisc/Icon_ChestIcon_Blue02_m");
            QuestRow(page, 1, -716, "Icon_ItemIcons/128/Icon_Target", "LAND " + PlayerProfile.DailyHitGoal + " HITS", "+" + PlayerProfile.DailyHitCoins, "UI_Etc/ResourceBar_Icon_Coin");
            Txt(page, "Weekly", "THIS WEEK", 38, Top, -150, -850, 660, 46, Sky, Left);
            QuestRow(page, 2, -970, "Icon_ItemIcons/128/Icon_Crown", "FINISH " + PlayerProfile.WeeklyFinishGoal + " DUELS", "+" + PlayerProfile.WeeklyPacks, "IconMisc/Icon_ChestIcon_Blue02_m");
            Txt(page, "Note", "Win or lose, every finished duel counts.\nRewards are added on their own.", 30, Top, 0, -1130, 900, 90, Soft);
        }

        static void MenuRank(Transform page)
        {
            Page(page, 1330);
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

        /// <summary>A sheet over the menu: dark panel, title, and a cross in its corner.</summary>
        static Image Sheet(Transform parent, float h, string title)
        {
            Dimmer(parent);
            var panel = Frame(parent, "Panel", Middle, 0, -20, 980, h, Panel);
            panel.raycastTarget = true;
            Txt(panel.transform, "Title", title, 62, Top, -40, -76, 800, 76);
            var close = Img(panel.transform, "Close", "Button/Button01_175_Red", TopRight, -72, -72, 92, 88);
            Press(close);
            Img(close.transform, "Icon", "IconMisc/Icon_PictoIcon_Close", Middle, 0, 4, 42, 42);
            return panel;
        }

        static void MenuModes(Transform modes)
        {
            var panel = Sheet(modes, 800, "CHOOSE MODE");
            string[] names = { "QUICK DUEL", "CREW BATTLE" };
            string[] notes = { "1v1  ·  first to 2 K.O.s", "2v2 with a bot partner" };
            string[] icons = { "IconMisc/Icon_ImageIcon_Knife_Battle", "Icon_ItemIcons/128/Icon_Clan" };
            for (int i = 0; i < names.Length; i++)
            {
                var row = Img(panel.transform, "M" + i, "Button/Button_Square06_Navy", Top, 0, -236 - i * 194, 900, 174);
                Press(row);
                var on = Img(row.transform, "On", "Button/Button01_175_Sky", Middle, 0, 0, 900, 174);
                Img(on.transform, "Check", "UI_Etc/Toggle01_Check_Green", Middle, 378, 8, 84, 84);
                Img(row.transform, "Icon", icons[i], Middle, -358, 8, 116, 112);
                Txt(row.transform, "Name", names[i], 52, Middle, 60, 34, 640, 60, Color.white, Left);
                Txt(row.transform, "Note", notes[i], 30, Middle, 60, -22, 640, 38, Soft, Left);
            }
            var arena = Frame(panel.transform, "Arena", Top, 0, -632, 900, 150, Row);
            Img(arena.transform, "Icon", "Icon_ItemIcons/128/Icon_Map", Middle, -358, 0, 108, 108);
            Txt(arena.transform, "Key", "ARENA", 28, Middle, -170, 0, 200, 38, Soft, Left);
            Txt(arena.transform, "Name", "RANDOM", 44, Middle, 150, 0, 330, 54);
            foreach (int side in new[] { -1, 1 })
            {
                var b = Img(arena.transform, side < 0 ? "Previous" : "Next", "Button/Button01_175_Blue", Middle, side < 0 ? -58 : 372, 0, 92, 98);
                Press(b);
                Img(b.transform, "Icon", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 4, 24, 42).rectTransform.localEulerAngles = new Vector3(0, 0, side < 0 ? 180 : 0);
            }
            Txt(panel.transform, "Hint", "Win trophies in both. Leaving early counts as a loss.", 26, Bottom, 0, 46, 900, 36, Soft);
        }

        /// <summary>Play with a friend: a room code to send, and a box for a code you got.</summary>
        static void MenuInvite(Transform invite)
        {
            var panel = Sheet(invite, 1240, "PLAY WITH A FRIEND");
            string[] formats = { "1v1 DUEL", "2v2 CREW" };
            for (int i = 0; i < 2; i++)
            {
                var f = Img(panel.transform, "F" + i, "Button/Button_Square06_Navy", Top, i == 0 ? -229 : 229, -204, 442, 116);
                Press(f);
                var on = Img(f.transform, "On", "Button/Button01_175_Sky", Middle, 0, 0, 442, 116);
                Img(on.transform, "Check", "UI_Etc/Toggle01_Check_Green", Middle, 176, 6, 60, 60);
                Txt(f.transform, "Label", formats[i], 44, Middle, 0, 5, 420, 56);
            }

            var room = Frame(panel.transform, "Room", Top, 0, -528, 900, 490, Row);
            Txt(room.transform, "Title", "SEND THIS CODE TO A FRIEND", 38, Top, 0, -48, 860, 48, Sky);
            for (int i = 0; i < 6; i++)
            {
                var cell = Frame(room.transform, "L" + i, Top, (i - 2.5f) * 138, -166, 126, 150, Deep);
                Txt(cell.transform, "Letter", "", 92, Middle, 0, 4, 120, 120);
            }
            var status = Txt(room.transform, "Status", "Making a room...", 30, Top, 0, -290, 850, 76);
            status.textWrappingMode = TextWrappingModes.Normal;
            BigButton(room.transform, "Copy", "Blue", Bottom, 0, 86, 410, 124, "COPY CODE", 44);
            BigButton(room.transform, "Share", "Green", Bottom, 0, 86, 410, 124, "SHARE", 48);
            BigButton(room.transform, "Start", "Yellow", Bottom, 0, 86, 410, 124, "START", 52);
            BigButton(room.transform, "Again", "Blue", Bottom, 0, 86, 410, 124, "TRY AGAIN", 44);
            Txt(panel.transform, "Keep", "Keep the game open: a room closes after a minute away.", 26, Top, 0, -800, 900, 36, Soft);

            var join = Frame(panel.transform, "Join", Top, 0, -946, 900, 220, Row);
            Txt(join.transform, "Title", "GOT A CODE?", 38, Top, 0, -42, 860, 48, Sky);
            Txt(join.transform, "Error", "", 28, Bottom, 0, 22, 860, 36, Hex("ff9c8a"));
            CodeField(join.transform, "Field", -140, -20, 560, 104);
            BigButton(join.transform, "Go", "Green", Middle, 298, -20, 252, 112, "JOIN", 50);

            var near = Img(panel.transform, "Nearby", null, Bottom, 0, 98, 900, 74, new Color(0, 0, 0, 0));
            Press(near);
            Txt(near.transform, "Label", "On the same Wi-Fi? Find games nearby  >", 32, Middle, 0, 0, 880, 44);
            Txt(panel.transform, "Hint", "Friend matches are friendly: no trophies, everyone at level 1.", 26, Bottom, 0, 38, 900, 36, Soft);
        }

        static void CodeField(Transform parent, string name, float x, float y, float w, float h)
        {
            var back = Frame(parent, name, Middle, x, y, w, h, Deep);
            back.raycastTarget = true;
            var area = Stretch(back.transform, "Text Area", 24, 8, 24, 8);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI Line(string n, string value, Color color)
            {
                var t = Txt(area, n, value, 54, Middle, 0, 0, 0, 0, color);
                t.rectTransform.anchorMin = Vector2.zero;
                t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.sizeDelta = Vector2.zero;
                return t;
            }
            var hint = Line("Placeholder", "TYPE IT HERE", new Color(.6f, .7f, .9f, .55f));
            var text = Line("Text", "", Color.white);
            var field = back.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = back;
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = hint;
            field.fontAsset = text.font;
            field.pointSize = 54;
            field.characterLimit = 12;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.contentType = TMP_InputField.ContentType.Custom;
            field.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            field.caretColor = Color.white;
            field.customCaretColor = true;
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
