using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The real main menu in the Breakwater scene (GUI Pro - Casual Game style): home, heroes, shop, quests, rank + pass.
    // Home follows one grid: 24 px margins, a top bar, a column of buttons on each side of the heroes, and daily wins,
    // mode, invite and PLAY at the bottom. The other pages share the same top bar with a back button.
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
            go.AddComponent<PartyStage>();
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
            menu.skinIcon = Spr("Icon_PictoIcons/128/Pictoicon_Cloth");
            menu.upgradeReady = Spr("Button/Button01_225_Green");
            menu.upgradeMissing = Spr("Button/Button01_225_Gray");
            menu.arrowReady = Spr("Button/Button01_175_Green");
            menu.arrowMissing = Spr("Button/Button01_175_Gray");
            menu.opponent = lobby.match != null && lobby.match.enemy != null ? lobby.match.enemy.gameObject : null;

            // a camera of its own for the hero in the menu (a copy of the champion screen's one; MetaMenu places it)
            var source = lobby.championSelect != null ? lobby.championSelect.previewCamera : null;
            if (source != null)
            {
                var found = source.transform.parent.Find("CM_Lobby");
                var cam = found ? found.gameObject : Object.Instantiate(source, source.transform.parent);
                cam.name = "CM_Lobby";
                cam.transform.SetPositionAndRotation(new Vector3(0f, 1.95f, -12.15f), Quaternion.Euler(9.6f, 0f, 0f));
                cam.SetActive(false);
                menu.heroCamera = cam;
            }
            menu.stage = BuildStage();
            menu.party = menu.stage.GetComponent<PartyStage>();

            // the roster's big pictures (HitMaster > Art > Photograph heroes for the cards)
            var roster = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include);
            foreach (var def in roster.list) def.cardArt = AssetDatabase.LoadAssetAtPath<Sprite>(CardArt + def.displayName + ".png");
            EditorUtility.SetDirty(roster);

            MenuHome(Stretch(meta, "Home"));
            MenuRoster(Stretch(meta, "Heroes"));
            MenuHero(Stretch(meta, "Hero"));
            MenuShop(Stretch(meta, "Shop", top: -PageShift));
            MenuQuests(Stretch(meta, "Quests", top: -PageShift));
            MenuRank(Stretch(meta, "Rank", top: -PageShift));
            MenuPass(Stretch(meta, "Pass"));
            MenuTop(Stretch(meta, "Top"));
            MenuModes(Stretch(meta, "Modes"));
            MenuBoost(Stretch(meta, "Boost"));
            MenuSkins(Stretch(meta, "Skins"));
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
            var xp = Bar(profile.transform, "Xp", Middle, 58, -25, 280, 36, "Slider/Slider_Level01_Fill_Blue", .3f);
            Txt(xp, "Count", "LEVEL 1", 24, Middle, 0, 1, 240, 30);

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

        const float TileW = 164, TileH = 124;

        /// <summary>One button of a side column: the icon stands out over its top edge, the label sits at its foot.</summary>
        static void SideTile(Transform home, string name, bool right, float y, string icon, float iw, float ih, string label)
        {
            float x = 24 + TileW * .5f;
            var tile = Img(home, name, "Button/Button_Square06_Navy", right ? TopRight : TopLeft, right ? -x : x, y, TileW, TileH);
            Press(tile);
            Img(tile.transform, "Icon", icon, Middle, 0, 34, iw, ih);
            Txt(tile.transform, "Label", label, 30, Middle, 0, -32, TileW - 8, 38);
            AlertDot(tile.transform, right ? -70 : 70, 56).gameObject.SetActive(false);
        }

        /// <summary>A button-shaped window, with a light sliding over it once in a while.</summary>
        static UiShine Shine(Transform button, string sprite, float bottom, float alpha)
        {
            var shape = Img(button, "Shine", sprite, Middle, 0, 0, 0, 0);
            shape.rectTransform.anchorMin = Vector2.zero;
            shape.rectTransform.anchorMax = Vector2.one;
            shape.rectTransform.sizeDelta = Vector2.zero;
            shape.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var light = Stretch(shape.transform, "Light", bottom: bottom).gameObject.AddComponent<UiShine>();
            light.color = new Color(1, 1, .92f, alpha);
            light.width = .5f;
            light.raycastTarget = false;
            return light;
        }

        /// <summary>A plate with slanted sides, a dark outline and a gradient (see UiShape). Insets: top left, top right, bottom left, bottom right.</summary>
        static UiShape Plate(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h, Color top, Color low,
                             float tl, float tr, float bl, float br, float outline)
        {
            var shape = Box(parent, name, anchor, x, y, w, h).gameObject.AddComponent<UiShape>();
            shape.color = top;
            shape.bottom = low;
            shape.topLeft = tl;
            shape.topRight = tr;
            shape.bottomLeft = bl;
            shape.bottomRight = br;
            shape.outline = outline;
            shape.raycastTarget = false;
            return shape;
        }

        static HeroTouch TouchArea(Transform parent, string name)
        {
            var area = Stretch(parent, name);
            var image = area.gameObject.AddComponent<Image>();
            image.color = new Color(0, 0, 0, 0);
            return area.gameObject.AddComponent<HeroTouch>();
        }

        /// <summary>The burning number for a win streak.</summary>
        static RectTransform Streak(Transform parent, Vector2 anchor, float x, float y, float size)
        {
            var box = Box(parent, "Streak", anchor, x, y, size, size * 1.4f);
            var flame = Box(box, "Flame", Middle, 0, 0, size, size * 1.4f);
            flame.pivot = new Vector2(.5f, 0);              // it stretches up from its base
            flame.anchoredPosition = new Vector2(0, -size * .7f);
            var image = flame.gameObject.AddComponent<RawImage>();
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Breakwater/WinStreak.png");
            image.raycastTarget = false;
            flame.gameObject.AddComponent<UiSheet>().stretch = .06f;
            var number = Txt(box, "Number", "3", Mathf.RoundToInt(size * .56f), Middle, -size * .02f, -size * .22f, size * .86f, size * .7f);
            number.enableAutoSizing = true;                 // room for two digits
            number.fontSizeMin = 20;
            number.fontSizeMax = size * .56f;
            return box;
        }

        static Image PowerPill(Transform parent, Vector2 anchor, float x, float y, float w, float h, int size)
        {
            var pill = Img(parent, "Power", "Slider/Slider_Level01_Bg", anchor, x, y, w, h, Hex("2b1a5cf5"));
            Img(pill.transform, "Icon", "Icon_ItemIcons/128/Icon_Energy_Yellow", Middle, -w * .5f + h * .52f, 1, h * 1.08f, h * 1.08f);
            Txt(pill.transform, "Number", "100", size, Middle, h * .36f, 1, w - h, h, Yellow);
            return pill;
        }

        static void MenuHome(Transform home)
        {
            // ---- drag to turn the hero, tap to open the roster (under everything else)
            var touch = (RectTransform)TouchArea(home, "Touch").transform;
            touch.offsetMin = new Vector2(0, 530);
            touch.offsetMax = new Vector2(0, -370);
            var tags = Stretch(home, "Tags");
            for (int i = 0; i < 4; i++)
            {
                var tag = Txt(tags, "T" + i, "FRIEND", 34, Middle, 0, 0, 340, 44);
                Txt(tag.transform, "Sub", "READY", 24, Middle, 0, -32, 200, 30, Sky);
                tag.gameObject.SetActive(false);
            }

            // ---- the rank: badge, trophies, and a bar that ends in the next reward. The biggest thing up here
            var rank = Plate(home, "Rank", Top, 0, -262, 640, 176, Hex("27429f"), Hex("142566"), 0, 0, 10, 10, 6);
            rank.raycastTarget = true;
            rank.gameObject.AddComponent<Button>().targetGraphic = rank;
            Img(rank.transform, "Badge", null, Middle, -232, 6, 226, 226).preserveAspect = true;
            Txt(rank.transform, "Name", "BRONZE", 46, Middle, 4, 44, 260, 56, Color.white, Left);
            Img(rank.transform, "Cup", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 166, 44, 66, 56);
            Txt(rank.transform, "Trophies", "0", 54, Middle, 262, 44, 110, 64, Yellow, Left);
            var road = Bar(rank.transform, "Bar", Middle, 58, -34, 368, 56, "Slider/Slider_Level01_Fill_Yellow", .4f);
            Txt(road, "Count", "0 / 50", 34, Middle, -14, 1, 320, 44);
            var reward = Img(rank.transform, "Reward", "Frame/BasicFrame_Round20", Middle, 256, -34, 104, 96, Hex("0a1440"));
            var glowing = Img(reward.transform, "Ready", "Frame/CardFrame07_Focus", Middle, 0, 0, 134, 126);
            glowing.type = Image.Type.Sliced;
            Img(reward.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, 0, 10, 62, 62).preserveAspect = true;
            Txt(reward.transform, "Amount", "50", 28, Middle, 0, -30, 100, 34);
            var waiting = Img(rank.transform, "Claim", "Button/Button01_175_Green", Middle, 256, -92, 130, 48);
            Txt(waiting.transform, "Label", "CLAIM", 28, Middle, 0, 3, 120, 36);
            AlertDot(rank.transform, 312, 78).gameObject.SetActive(false);

            // ---- who you play, small: a tap opens the hero
            var row = Img(home, "HeroLevel", null, Top, 0, -402, 460, 62, new Color(0, 0, 0, 0));
            Press(row);
            Txt(row.transform, "Name", "CHOPPER", 46, Middle, -122, 0, 220, 56, Color.white, TextAlignmentOptions.Right);
            PowerPill(row.transform, Middle, 74, 0, 142, 50, 36);
            var up = Img(row.transform, "Upgrade", "Button/Button01_175_Green", Middle, 182, 0, 58, 56);
            Img(up.transform, "Arrow", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 3, 15, 27).rectTransform.localEulerAngles = new Vector3(0, 0, 90);

            // ---- left: places to go. right: what you are working towards
            SideTile(home, "Shop", false, -278, "Icon_ItemIcons/128/Icon_Shop", 112, 112, "SHOP");
            SideTile(home, "Heroes", false, -462, "Icon_ItemIcons/128/Icon_Cards", 112, 112, "HEROES");
            SideTile(home, "Quests", true, -278, "Icon_ItemIcons/128/Icon_Quest", 112, 112, "QUESTS");
            SideTile(home, "Pack", true, -462, "IconMisc/Icon_ChestIcon_Blue02_m", 124, 106, "PACK");
            SideTile(home, "Gift", true, -646, "Icon_ItemIcons/128/Icon_Gift", 112, 112, "FREE!");

            // ---- the season, and next to it the daily wins: a small badge under the hero
            SeasonBadge(home);
            var daily = Box(home, "Daily", Bottom, 134, 470, 560, 108);
            var tab = Plate(daily, "Tab", Middle, 0, 76, 300, 52, Hex("0a0f26"), Hex("0a0f26"), 22, 22, 0, 0, 5);
            var title = Txt(tab.transform, "Title", "DAILY WINS", 36, Middle, 0, 1, 280, 46, Yellow);
            var bar = Plate(daily, "Bar", Middle, 0, 0, 560, 100, Hex("2f63ee"), Hex("1b3dba"), 0, 0, 10, 10, 6);
            bar.raycastTarget = true;
            var tap = daily.gameObject.AddComponent<Button>();
            tap.targetGraphic = bar;
            for (int i = 0; i < PlayerProfile.DailyWinSteps; i++)
            {
                var slot = Box(daily, "D" + i, Middle, (i - 2) * 106, 0, 98, 88);
                Plate(slot, "Back", Middle, 0, 0, 98, 88, Hex("1f46c8"), Hex("16339a"), 0, 0, 0, 0, 0);
                var next = Plate(slot, "Next", Middle, 0, 0, 98, 88, Hex("8fc4ff"), Hex("4f8dff"), -3, -3, 0, 0, 4);
                next.outlineColor = Color.white;
                Img(slot, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, 0, 8, 64, 64).preserveAspect = true;
                Txt(slot, "Amount", "20", 32, Middle, 0, -28, 96, 40);
                Img(slot, "Done", "UI_Etc/Toggle01_Check_Green", Middle, 0, 0, 70, 70);
            }

            // ---- what you play, who with, and PLAY
            var mode = Frame(home, "Mode", Bottom, 0, 322, 1032, 128, Navy);
            Press(mode);
            Img(mode.transform, "Icon", "IconMisc/Icon_ImageIcon_Knife_Battle", Middle, -440, 2, 100, 92);
            Txt(mode.transform, "Name", "QUICK DUEL", 50, Middle, -140, 22, 460, 58, Color.white, Left);
            Txt(mode.transform, "Note", "1v1", 32, Middle, -140, -28, 460, 40, Sky, Left);
            Img(mode.transform, "Trophy", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 236, 0, 60, 50);
            Txt(mode.transform, "Reward", "+30", 38, Middle, 296, 0, 180, 50, Yellow, TextAlignmentOptions.Right).rectTransform.pivot = new Vector2(.5f, .5f);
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
            Shine(play.transform, "Button/Button01_225_Yellow", 14, .6f);

            // ---- three wins in a row or more: a fire burns on PLAY
            var streak = Streak(home, Bottom, 440, 156, 136);
            streak.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            streak.gameObject.SetActive(false);
        }

        /// <summary>The season pass on the home screen. Season art and rewards come later; it opens the rank pass for now.</summary>
        static void SeasonBadge(Transform home)
        {
            const float w = 236, h = 190;
            var badge = Img(home, "Season", "Frame/CardFrame08_Single_Purple", Bottom, -540 + 24 + w * .5f, 500, w, h);
            Press(badge);
            var window = Img(badge.transform, "Window", "Frame/PanelFrame01_Round_Bg", Middle, 0, 4, w - 16, h - 20);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var rays = Stretch(window.transform, "Rays").gameObject.AddComponent<HeroBackdrop>();
            rays.color = Hex("ff3fa4");
            rays.raycastTarget = false;
            // the hero stands out over the top edge; the dark band below hides where the picture ends
            var hero = Img(badge.transform, "Hero", null, Middle, -26, 62, 214, 214);
            hero.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardArt + "Blaze.png");
            hero.preserveAspect = true;
            var ticket = Img(badge.transform, "Ticket", "IconMisc/Icon_ImageIcon_Pass02", Middle, 70, 36, 104, 84);
            ticket.gameObject.AddComponent<UiFloat>();
            var band = Img(badge.transform, "Band", "Frame/BasicFrame_Round20", Bottom, 0, 48, w - 14, 82, Hex("2a0f55"));
            Txt(badge.transform, "Label", "NEW SEASON!", 34, Bottom, 0, 68, w, 42, Yellow);
            var bar = Bar(badge.transform, "Bar", Bottom, 0, 32, w - 40, 28, "Slider/Slider_Level01_Fill_Yellow", .3f);
            Txt(badge.transform, "Tier", "TIER 0", 21, Bottom, 0, 33, w - 40, 28);
            Shine(badge.transform, "Frame/CardFrame08_Single_Purple", 10, .45f).every = 6f;
            AlertDot(badge.transform, 104, 86).gameObject.SetActive(false);
        }

        /// <summary>All heroes in a list that scrolls. MetaMenu makes one card per champion from the two templates.</summary>
        static void MenuRoster(Transform page)
        {
            var view = Stretch(page, "View", top: 158);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();   // drags between the cards scroll too
            hit.color = new Color(0, 0, 0, 0);
            var content = Box(view, "Content", Top, 0, 0, 0, 0);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(336, 424);
            grid.spacing = new Vector2(12, 18);
            grid.padding = new RectOffset(0, 0, 26, 60);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;

            var card = CardBase(content, "Card", out var window);
            var rays = Stretch(window, "Rays").gameObject.AddComponent<HeroBackdrop>();
            rays.color = HeroBackdrop.ColorOf(0);
            rays.raycastTarget = false;
            Img(window, "Face", null, Middle, 0, 0, 326, 326).preserveAspect = true;
            Txt(card.transform, "Name", "HERO", 44, Bottom, 0, 78, 312, 52);
            var bar = Bar(card.transform, "Cards", Bottom, 0, 36, 288, 38, "Slider/Slider_Level01_Fill_Blue", .5f);
            Txt(bar, "Count", "0 / 5", 26, Middle, 0, 1, 220, 32);
            PowerPill(card.transform, TopLeft, 78, -38, 126, 46, 34);
            var up = Img(card.transform, "Upgrade", "Button/Button01_175_Green", Bottom, 134, 42, 58, 58);
            Img(up.transform, "Arrow", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 3, 15, 27).rectTransform.localEulerAngles = new Vector3(0, 0, 90);
            var selected = Img(card.transform, "Selected", "Frame/CardFrame07_Focus", Middle, 0, 4, 374, 454);
            selected.type = Image.Type.Sliced;
            Img(selected.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -58, -290, 74, 74);
            card.gameObject.SetActive(false);

            var soon = CardBase(content, "Soon", out var dark);
            soon.color = new Color(.62f, .68f, .82f);
            var gloom = Stretch(dark, "Rays").gameObject.AddComponent<HeroBackdrop>();
            gloom.color = Hex("3a4a86");
            gloom.raycastTarget = false;
            Txt(dark, "Mark", "?", 210, Middle, 0, 6, 300, 260, Hex("8fa6e8"));
            Img(soon.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_m", TopRight, -48, -56, 46, 70);
            Txt(soon.transform, "Name", "COMING SOON", 36, Bottom, 0, 60, 312, 46, Soft);
            soon.gameObject.SetActive(false);
        }

        static Image CardBase(Transform parent, string name, out Transform window)
        {
            var card = Img(parent, name, "Button/Button_Square06_Navy", Middle, 0, 0, 336, 424);
            Press(card);
            var art = Img(card.transform, "Art", "Frame/PanelFrame01_Round_Bg", Top, 0, -164, 318, 310);
            art.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            window = art.transform;
            return card;
        }

        static readonly string[] BoostIcons = { "Icon_Star_Red", "Icon_Hourglass", "Icon_Boots", "Icon_Booster" };

        /// <summary>
        /// One hero, as big as on the home screen. Only what matters is large: its power, its stats and UPGRADE, next to SELECT.
        /// Boosts and skins are small badges at the sides that open their own window.
        /// </summary>
        static void MenuHero(Transform page)
        {
            var touch = (RectTransform)TouchArea(page, "Touch").transform;
            touch.offsetMin = new Vector2(0, 570);
            touch.offsetMax = new Vector2(0, -160);

            // ---- who it is
            Txt(page, "Name", "CHOPPER", 104, Top, 0, -232, 700, 116);
            var trait = Txt(page, "Trait", "RAPID FIRE", 40, Top, 0, -310, 600, 48, Yellow);
            Img(trait.transform, "Icon", null, Middle, -170, 0, 52, 52, Yellow).preserveAspect = true;
            var shot = Txt(page, "Shot", "", 30, Top, 0, -374, 620, 76, Color.white);
            shot.textWrappingMode = TextWrappingModes.Normal;

            // ---- boosts and skins: small, at the sides
            var boosts = Box(page, "Boosts", TopRight, -92, -720, 150, 700);
            for (int i = 0; i < PlayerProfile.Boosts.Length; i++) BoostBadge(boosts, i, Middle, 0, 246 - i * 164, 1f);
            var skins = Img(page, "Skins", "Button/Button_Square06_Navy", TopLeft, 98, -540, 136, 136);
            Press(skins);
            Img(skins.transform, "Icon", "Icon_PictoIcons/128/Pictoicon_Cloth", Middle, 0, 18, 78, 78, Sky).preserveAspect = true;
            Txt(skins.transform, "Label", "SKINS", 28, Middle, 0, -38, 130, 36);

            // ---- the one panel: power, then what it gives
            var power = Frame(page, "Power", Bottom, 0, 402, 1032, 286, Hex("0a1440e6"));
            Img(power.transform, "Icon", "Icon_ItemIcons/128/Icon_Energy_Yellow", Middle, -448, 72, 118, 118);
            Txt(power.transform, "Key", "POWER", 46, Middle, -286, 90, 190, 56, Color.white, Left);
            Txt(power.transform, "Level", "LEVEL 1 / 10", 26, Middle, -286, 46, 190, 34, Soft, Left);
            Txt(power.transform, "Number", "100", 92, Middle, -36, 72, 280, 104, Yellow, Left);
            var pips = Box(power.transform, "Pips", Middle, 310, 72, 380, 40);
            float step = 380f / PlayerProfile.MaxLevel;
            for (int i = 0; i < PlayerProfile.MaxLevel; i++)
                Plate(pips, "P" + i, Middle, (i - (PlayerProfile.MaxLevel - 1) * .5f) * step, 0, step - 8, 36, Color.white, Color.white, -5, 5, 5, -5, 3);
            string[] names = { "HEALTH", "DAMAGE", "RELOAD" }, icons = { "Icon_Heart", "Icon_Sword", "Icon_Timer" };
            Color[] tints = { Hex("5cf07a"), Hex("ff7f8d"), Hex("ffd63a") };
            for (int i = 0; i < 3; i++)
            {
                var cell = Frame(power.transform, "S" + i, Middle, (i - 1) * 336, -68, 324, 110, Hex("1d2f74"));
                Img(cell.transform, "Icon", "Icon_ItemIcons/128/" + icons[i], Middle, -114, 0, 82, 82);
                Txt(cell.transform, "Key", names[i], 28, Middle, 48, 26, 220, 36, tints[i], Left);
                Txt(cell.transform, "Value", "100", 44, Middle, 48, -16, 220, 54, Color.white, Left);
            }

            // ---- the two things to do
            var select = Img(page, "Select", "Button/Button01_225_Yellow", Bottom, -318, 138, 396, 190);
            Press(select);
            Txt(select.transform, "Label", "SELECT", 66, Middle, 0, 8, 370, 84);
            var up = Img(page, "Upgrade", "Button/Button01_225_Green", Bottom, 204, 138, 624, 190);
            Press(up);
            Txt(up.transform, "Label", "UPGRADE", 74, Middle, 0, 36, 580, 86);
            var cards = Box(up.transform, "Cards", Middle, -118, -38, 220, 60);
            Img(cards, "Icon", "Icon_ItemIcons/128/Icon_Cards", Middle, -62, 0, 66, 66);
            Txt(cards, "Count", "0/5", 46, Middle, 46, 0, 140, 56, Color.white, Left);
            var coins = Box(up.transform, "Coins", Middle, 118, -38, 220, 60);
            Img(coins, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, -58, 0, 54, 58);
            Txt(coins, "Count", "50", 46, Middle, 46, 0, 140, 56, Color.white, Left);
            Shine(up.transform, "Button/Button01_225_Green", 13, .45f);
        }

        /// <summary>One boost: its icon, and the power it needs while it is locked.</summary>
        static Image BoostBadge(Transform parent, int i, Vector2 anchor, float x, float y, float size, bool withFocus = false)
        {
            var hex = Img(parent, "B" + i, null, anchor, x, y, 118 * size, 138 * size, new Color(0, 0, 0, 0));
            Press(hex);
            if (withFocus) Plate(hex.transform, "Focus", Middle, 0, -14, 214, 236, Hex("3a78ff"), Hex("2257d8"), 0, 0, 0, 0, 0);
            Img(hex.transform, "Hex", "Frame/StageFrame_Single_Bg_d", Middle, 0, 0, 118 * size, 138 * size);
            var on = Img(hex.transform, "On", i == 0 ? "Frame/StageFrame_Single_Bg_n_Purple" : "Frame/StageFrame_Single_Bg_n_Yellow", Middle, 0, 0, 118 * size, 138 * size);
            Img(hex.transform, "Icon", "Icon_ItemIcons/128/" + BoostIcons[i], Middle, 0, 8 * size, 80 * size, 80 * size);
            var need = Img(hex.transform, "Need", "Slider/Slider_Level01_Bg", Middle, 0, -52 * size, 116 * size, 40 * size, Hex("0a0f26"));
            Img(need.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_s", Middle, -36 * size, 2, 28 * size, 38 * size);
            Txt(need.transform, "Number", "125", Mathf.RoundToInt(30 * size), Middle, 16 * size, 0, 80 * size, 38 * size, Hex("d98bff"));
            return hex;
        }

        /// <summary>What a boost does and the power it takes.</summary>
        static void MenuBoost(Transform page)
        {
            var panel = Sheet(page, 1060, "HERO");
            for (int i = 0; i < PlayerProfile.Boosts.Length; i++)
            {
                float x = (i - 1.5f) * 226;
                var hex = BoostBadge(panel.transform, i, Top, x, -260, 1.12f, true);
                Txt(hex.transform, "Name", "BOOST", 28, Middle, 0, -108, 220, 36);
            }
            Picture(panel.transform, -272, -640, 380, 430);
            var text = Box(panel.transform, "Text", Top, 196, -640, 520, 430);
            Txt(text, "Name", "BOOST", 58, Middle, 0, 110, 520, 70, Yellow);
            var body = Txt(text, "Body", "", 38, Middle, 0, -30, 500, 200);
            body.textWrappingMode = TextWrappingModes.Normal;
            var state = Plate(panel.transform, "State", Bottom, 0, 106, 620, 84, Hex("0a0f26"), Hex("0a0f26"), 10, 10, 0, 0, 4);
            Img(state.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_m", Middle, -300, 4, 62, 94);
            Txt(state.transform, "Label", "UNLOCKS AT POWER 125", 38, Middle, 14, 1, 560, 50);
        }

        /// <summary>Room for skins: the default one, and places for the next.</summary>
        static void MenuSkins(Transform page)
        {
            var panel = Sheet(page, 1060, "SKINS");
            Picture(panel.transform, 0, -420, 520, 470);
            Txt(panel.transform, "Name", "HERO", 56, Top, 0, -704, 700, 68);
            for (int i = 0; i < 5; i++)
            {
                var slot = Img(panel.transform, "S" + i, "Button/Button_Square06_Navy", Bottom, (i - 2) * 182, 166, 172, 200, i == 0 ? Color.white : new Color(.7f, .75f, .88f));
                Press(slot);
                if (i == 0)
                {
                    Img(slot.transform, "Face", null, Middle, 0, 22, 134, 134).preserveAspect = true;
                    Img(slot.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -20, -18, 56, 56);
                }
                else Img(slot.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_m", Middle, 0, 20, 58, 88);
                Txt(slot.transform, "Label", i == 0 ? "DEFAULT" : "SOON", 28, Bottom, 0, 30, 166, 36, i == 0 ? Color.white : Soft);
            }
        }

        /// <summary>The hero's picture on its coloured rays ("Rays" and "Face").</summary>
        static void Picture(Transform panel, float x, float y, float w, float h)
        {
            var window = Img(panel, "Window", "Frame/PanelFrame01_Round_Bg", Top, x, y, w, h);
            var rays = Box(panel, "Rays", Top, x, y, w - 12, h - 12).gameObject.AddComponent<HeroBackdrop>();
            rays.raycastTarget = false;
            float size = Mathf.Min(w, h) - 12;
            Img(panel, "Face", null, Top, x, y - (h - size) * .5f + 6, size, size).preserveAspect = true;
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

        /// <summary>
        /// The rank: where you are, all six leagues, and the road of rewards that scrolls. MetaMenu makes the rows.
        /// </summary>
        static void MenuRank(Transform page)
        {
            var back = Rays(page, "Back", Hex("33509c"));
            back.rectTransform.offsetMin = new Vector2(0, -300);
            back.rectTransform.offsetMax = new Vector2(0, 300);
            back.raycastTarget = true;

            var banner = Plate(page, "Banner", Top, 0, -310, 1032, 270, Hex("27429f"), Hex("142566"), 0, 0, 8, 8, 6);
            Img(banner.transform, "Badge", null, Middle, -372, 2, 316, 316).preserveAspect = true;
            Txt(banner.transform, "Name", "BRONZE", 84, Middle, 20, 68, 460, 96, Color.white, Left);
            Img(banner.transform, "Cup", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 306, 68, 92, 78);
            Txt(banner.transform, "Trophies", "0", 76, Middle, 436, 68, 150, 90, Yellow, Left);
            var bar = Bar(banner.transform, "Bar", Middle, 96, -56, 620, 68, "Slider/Slider_Level01_Fill_Yellow", .4f);
            Txt(bar, "Count", "120 TO SILVER", 38, Middle, -16, 1, 520, 50);
            Img(banner.transform, "Next", null, Middle, 424, -54, 170, 170).preserveAspect = true;

            var ladder = Box(page, "Ladder", Top, 0, -532, 1032, 150);
            for (int i = 0; i < PlayerRank.Leagues.Length; i++)
            {
                var l = PlayerRank.Leagues[i];
                var slot = Box(ladder, "L" + i, Middle, (i - 2.5f) * 172, 0, 166, 150);
                Frame(slot, "Here", Middle, 0, 0, 166, 150, Hex("2f55c4")).gameObject.SetActive(false);
                Img(slot, "Badge", null, Middle, 0, 24, 116, 116).sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Resources/Ranks/" + l.name + ".png");
                Txt(slot, "Name", l.name.ToUpperInvariant(), 24, Middle, 0, -36, 160, 30, l.color);
                Txt(slot, "From", l.from.ToString("N0"), 22, Middle, 0, -60, 150, 28, Soft);
            }

            const float rowHeight = 150;
            var content = ScrollList(page, 620, 236, 12, rowHeight, -322, out _);
            var row = Box(content, "Row", Middle, 0, 0, 1032, rowHeight);
            Txt(row, "Trophies", "50", 42, Middle, -450, 0, 130, 54, Yellow, TextAlignmentOptions.Right);
            var dot = Img(row, "Dot", "Frame/BasicFrame_Circle77", Middle, -322, 0, 54, 54, Hex("0f1a55"));
            Img(dot.transform, "On", "Frame/BasicFrame_Circle77", Middle, 0, 0, 38, 38, Yellow);
            Img(row, "League", null, Middle, -322, 0, 176, 176).preserveAspect = true;
            var cell = Img(row, "Cell", "Button/Button_Square06_Navy", Middle, 146, 0, 740, 140);
            Press(cell);
            cell.gameObject.AddComponent<CanvasGroup>();
            var ready = Img(cell.transform, "Ready", "Frame/CardFrame07_Focus", Middle, 0, 2, 774, 172);
            ready.type = Image.Type.Sliced;
            Txt(cell.transform, "Name", "SILVER", 50, Middle, -196, 4, 290, 62, Color.white, Left);
            Img(cell.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, 10, 5, 100, 100).preserveAspect = true;
            Txt(cell.transform, "Amount", "50", 54, Middle, 136, 6, 130, 68, Color.white, Left);
            var claim = Img(cell.transform, "Claim", "Button/Button01_175_Green", Middle, 272, 6, 168, 88);
            Txt(claim.transform, "Label", "CLAIM", 40, Middle, 0, 4, 150, 52);
            Img(cell.transform, "Done", "UI_Etc/Toggle01_Check_Green", Middle, 280, 6, 90, 90);
            row.gameObject.SetActive(false);

            var all = Img(page, "Claim", "Button/Button01_225_Green", Bottom, 0, 122, 1032, 166);
            Press(all);
            Txt(all.transform, "Label", "CLAIM ALL", 70, Middle, 0, 8, 960, 88);
        }

        /// <summary>A list that scrolls between 'top' and 'bottom', with the progress line ("Track" and "Fill") behind its rows.</summary>
        static RectTransform ScrollList(Transform page, float top, float bottom, float spacing, float rowHeight, float lineX, out ScrollRect scroll)
        {
            var view = Stretch(page, "View", bottom: bottom, top: top);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Box(view, "Content", Top, 0, 0, 0, 0);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            var list = content.gameObject.AddComponent<VerticalLayoutGroup>();
            list.padding = new RectOffset(0, 0, 18, 30);
            list.spacing = spacing;
            list.childAlignment = TextAnchor.UpperCenter;
            list.childControlWidth = list.childControlHeight = false;
            list.childForceExpandWidth = list.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;

            // from the middle of the first row to the middle of the last
            var track = Img(content, "Track", "Slider/Slider_Level01_Bg", Middle, 0, 0, 30, 0, Hex("0f1a55"));
            track.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            track.rectTransform.anchorMin = new Vector2(.5f, 0);
            track.rectTransform.anchorMax = new Vector2(.5f, 1);
            track.rectTransform.offsetMin = new Vector2(lineX - 15, 30 + rowHeight * .5f);
            track.rectTransform.offsetMax = new Vector2(lineX + 15, -18 - rowHeight * .5f);
            var fill = Img(track.transform, "Fill", "Frame/BasicFrame_Round12", Middle, 0, 0, 0, 0, Yellow);
            fill.rectTransform.anchorMin = new Vector2(0, .5f);
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(6, 0);
            fill.rectTransform.offsetMax = new Vector2(-6, 0);
            return content;
        }

        /// <summary>
        /// The season pass: a banner with the progress, then one row per tier that scrolls. Left column free, right column
        /// premium, the tiers on a line between them. MetaMenu makes the rows from the template.
        /// </summary>
        static void MenuPass(Transform page)
        {
            var back = Rays(page, "Back", Hex("4a3fa6"));
            back.rectTransform.offsetMin = new Vector2(0, -300);
            back.rectTransform.offsetMax = new Vector2(0, 300);
            back.raycastTarget = true;

            // ---- the season and how far you are
            var banner = Img(page, "Banner", "Frame/CardFrame08_Single_Purple", Top, 0, -316, 1032, 280);
            var window = Img(banner.transform, "Window", "Frame/PanelFrame01_Round_Bg", Middle, 0, 4, 1012, 256);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Rays(window.transform, "Rays", Hex("d8408f"));
            var hero = Img(banner.transform, "Hero", null, Middle, 356, 38, 330, 330);
            hero.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardArt + "Blaze.png");
            hero.preserveAspect = true;
            Img(banner.transform, "Ticket", "IconMisc/Icon_ImageIcon_Pass_Golden", Middle, 160, 48, 150, 130).gameObject.AddComponent<UiFloat>();
            Txt(banner.transform, "Season", "SEASON 1", 40, Middle, -250, 96, 480, 50, Sky, Left);
            Txt(banner.transform, "Title", "NEW SEASON!", 80, Middle, -210, 36, 560, 92, Yellow, Left);
            var band = Frame(banner.transform, "Band", Bottom, 0, 50, 1012, 84, Hex("1d0f45e8"));
            var bar = Bar(banner.transform, "Bar", Bottom, 40, 50, 820, 52, "Slider/Slider_Level01_Fill_Yellow", .3f);
            Txt(bar, "Count", "0 / 100 XP", 32, Middle, 0, 1, 500, 42);
            var badge = Img(banner.transform, "Tier", "Slider/Slider_Level01_Badge_Yellow", Bottom, -432, 56, 104, 116);
            Txt(badge.transform, "Number", "0", 56, Middle, 0, 5, 96, 68);

            // ---- the two columns
            var heads = Box(page, "Heads", Top, 0, -508, 1032, 76);
            var free = Plate(heads, "Free", Middle, -290, 0, 440, 68, Hex("3f8cff"), Hex("2a63dd"), 0, 0, 12, 12, 5);
            Txt(free.transform, "Label", "FREE", 42, Middle, 0, 1, 400, 52);
            var paid = Plate(heads, "Premium", Middle, 290, 0, 440, 68, Hex("ffcf45"), Hex("f59a1e"), 0, 0, 12, 12, 5);
            paid.raycastTarget = true;
            paid.gameObject.AddComponent<Button>().targetGraphic = paid;
            Txt(paid.transform, "Label", "PREMIUM", 42, Middle, 0, 1, 400, 52);
            Img(paid.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_s", Middle, 168, 2, 36, 48);

            const float rowHeight = 176;
            var content = ScrollList(page, 556, 236, 14, rowHeight, 0, out _);
            var row = Box(content, "Row", Middle, 0, 0, 1032, rowHeight);
            PassCell(row, "Free", -290, false);
            PassCell(row, "Paid", 290, true);
            var number = Img(row, "Badge", "Slider/Slider_Level01_Badge_Blue", Middle, 0, 0, 100, 112);
            Img(number.transform, "On", "Slider/Slider_Level01_Badge_Yellow", Middle, 0, 0, 100, 112);
            Txt(number.transform, "Number", "1", 50, Middle, 0, 5, 92, 62);
            row.gameObject.SetActive(false);

            var claim = Img(page, "Claim", "Button/Button01_225_Green", Bottom, -262, 122, 508, 166);
            Press(claim);
            Txt(claim.transform, "Label", "CLAIM ALL", 58, Middle, 0, 8, 480, 74);
            var buy = Img(page, "Premium", "Button/Button01_225_Yellow", Bottom, 262, 122, 508, 166);
            Press(buy);
            Img(buy.transform, "Ticket", "IconMisc/Icon_ImageIcon_Pass_Golden", Middle, -176, 8, 116, 100).preserveAspect = true;
            Txt(buy.transform, "Label", "GET\nPREMIUM", 48, Middle, 56, 8, 330, 120);
            Shine(buy.transform, "Button/Button01_225_Yellow", 12, .5f);
        }

        static void PassCell(Transform row, string name, float x, bool premium)
        {
            var cell = Img(row, name, premium ? "Button/Button01_175_Purple" : "Button/Button_Square06_Navy", Middle, x, 0, 440, 168);
            Press(cell);
            cell.gameObject.AddComponent<CanvasGroup>();
            var ready = Img(cell.transform, "Ready", "Frame/CardFrame07_Focus", Middle, 0, 2, 474, 200);
            ready.type = Image.Type.Sliced;
            Img(cell.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, -112, 6, 116, 116).preserveAspect = true;
            Txt(cell.transform, "Amount", "70", 58, Middle, 66, 8, 230, 74);
            var claim = Img(cell.transform, "Claim", "Button/Button01_175_Green", Bottom, 0, 6, 190, 58);
            Txt(claim.transform, "Label", "CLAIM", 32, Middle, 0, 3, 180, 42);
            Img(cell.transform, "Done", "UI_Etc/Toggle01_Check_Green", Middle, 150, 6, 100, 100);
            Img(cell.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_s", TopRight, -34, -36, 38, 50);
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

        /// <summary>Play with friends: who is in, a room code to send, and a box for a code you got.</summary>
        static void MenuInvite(Transform invite)
        {
            var panel = Sheet(invite, 1330, "PLAY WITH FRIENDS");
            string[] ways = { "ONLINE", "SAME WI-FI" };
            for (int i = 0; i < 2; i++)
            {
                var f = Img(panel.transform, "F" + i, "Button/Button_Square06_Navy", Top, i == 0 ? -229 : 229, -196, 442, 104);
                Press(f);
                var on = Img(f.transform, "On", "Button/Button01_175_Sky", Middle, 0, 0, 442, 104);
                Img(on.transform, "Check", "UI_Etc/Toggle01_Check_Green", Middle, 180, 6, 56, 56);
                Txt(f.transform, "Label", ways[i], 42, Middle, 0, 5, 420, 54);
            }

            var party = Frame(panel.transform, "Party", Top, 0, -370, 900, 210, Row);
            for (int i = 0; i < NetSession.MaxTeamPlayers; i++)
            {
                var p = Box(party.transform, "P" + i, Middle, (i - 1.5f) * 214, 14, 200, 180);
                Img(p, "Back", "Frame/ProfileFrame01_Inner_Blue", Middle, 0, 8, 120, 120, i == 0 ? Color.white : new Color(.6f, .68f, .9f));
                Img(p, "Face", null, Middle, 0, 10, 112, 112).preserveAspect = true;
                Img(p, "Plus", "UI_Etc/ResourceBar_Btn_Icon_Add", Middle, 0, 8, 48, 48, Soft);
                Img(p, "Ring", "Frame/ProfileFrame01_Border", Middle, 0, 8, 134, 138);
                Txt(p, "Name", "", 26, Middle, 0, -80, 210, 34);
            }

            var room = Frame(panel.transform, "Room", Top, 0, -738, 900, 466, Row);
            Txt(room.transform, "Title", "SEND THIS CODE TO FRIENDS", 36, Top, 0, -48, 860, 46, Sky);
            for (int i = 0; i < 6; i++)
            {
                var cell = Frame(room.transform, "L" + i, Top, (i - 2.5f) * 138, -158, 126, 142, Deep);
                Txt(cell.transform, "Letter", "", 92, Middle, 0, 4, 120, 120);
            }
            Txt(room.transform, "Address", "", 72, Top, 0, -158, 860, 90);
            var status = Txt(room.transform, "Status", "Making a room...", 29, Top, 0, -274, 850, 74);
            status.textWrappingMode = TextWrappingModes.Normal;
            BigButton(room.transform, "Copy", "Blue", Bottom, 0, 84, 410, 120, "COPY CODE", 44);
            BigButton(room.transform, "Share", "Green", Bottom, 222, 84, 410, 120, "SHARE", 48);
            BigButton(room.transform, "Again", "Blue", Bottom, 0, 84, 410, 120, "TRY AGAIN", 44);
            Txt(panel.transform, "Keep", "Keep the game open: a room closes after a minute away.", 26, Top, 0, -994, 900, 36, Soft);

            var join = Frame(panel.transform, "Join", Top, 0, -1132, 900, 226, Row);
            Txt(join.transform, "Title", "GOT A CODE?", 36, Top, 0, -40, 860, 46, Sky);
            Txt(join.transform, "Error", "", 28, Bottom, 0, 24, 860, 36, Hex("ff9c8a"));
            CodeField(join.transform, "Field", -140, -16, 560, 104);
            BigButton(join.transform, "Go", "Green", Middle, 298, -16, 252, 112, "JOIN", 50);
            BigButton(join.transform, "Leave", "Red", Middle, 0, -14, 420, 104, "LEAVE PARTY", 42).gameObject.SetActive(false);
            for (int i = 0; i < 2; i++) BigButton(join.transform, "G" + i, "Green", Middle, i == 0 ? -218 : 218, -16, 416, 108, "JOIN", 34).gameObject.SetActive(false);
            Txt(panel.transform, "Hint", "Friend matches are friendly: no trophies, everyone at level 1.", 26, Bottom, 0, 44, 900, 36, Soft);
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
