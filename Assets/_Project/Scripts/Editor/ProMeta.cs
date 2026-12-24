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
        /// <summary>The season pass looks the same everywhere: the ticket with the skull.</summary>
        const string PassTicket = "IconMisc/Icon_ImageIcon_Pass02";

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
            var dot = Img(parent, "Alert", "UI_Etc/Alert_Text_s_Red", Middle, x, y, 72, 72);     // (a third of the picture is only its glow)
            Txt(dot.transform, "Count", "!", 34, Middle, 0, 1, 64, 46);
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
            mat.SetTexture("_Clouds", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Breakwater/CardClouds.png"));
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
            AsSprite(PackArt);
            AsSprite(BoxPicture);
            menu.coinIcon = Spr("UI_Etc/ResourceBar_Icon_Coin");
            menu.coinPile = Spr("Icon_ShopItems/ShopItem_Coin_5");
            menu.gemPile = Spr("Icon_ShopItems/ShopItem_Gem_Purple_5");
            menu.gemIcon = Spr("UI_Etc/ResourceBar_Icon_Gem_Purple");
            menu.packIcon = Spr(PackArt);
            menu.cardIcon = Spr("Icon_ItemIcons/128/Icon_Cards");
            menu.skinIcon = Spr("Icon_PictoIcons/128/Pictoicon_Cloth");
            menu.boostIcons = BoostSprites();
            menu.upgradeReady = Spr("Button/Button01_225_Green");
            menu.upgradeMissing = Spr("Button/Button01_225_Gray");
            menu.arrowReady = Spr("Button/Button01_175_Green");
            menu.arrowMissing = Spr("Button/Button01_175_Gray");
            menu.goldCell = Spr("Button/Button01_175_Yellow");
            menu.barFills = System.Array.ConvertAll(BarFills, Spr);
            menu.rarityFrames = System.Array.ConvertAll(RarityFrames, name => Spr("Button/Button01_225_" + name));
            menu.navyCell = Spr("Button/Button_Square06_Navy");
            AsSprite(WarpIcon);
            menu.eventIcon = Spr(WarpIcon);
            ModeIcons(menu);
            menu.paidCell = Spr("Button/Button01_175_Purple");
            menu.seasonFrame = Spr("Frame/CardFrame08_Single_Purple");
            menu.seasonGold = Spr("Button/Button01_225_Yellow");
            menu.questIcons = QuestSprites();
            menu.packOpening = DressOpening();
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
            MeasureHeroes();

            MenuHome(Stretch(meta, "Home"));
            MenuRoster(Stretch(meta, "Heroes"));
            MenuHero(Stretch(meta, "Hero"));
            MenuShop(menu, Stretch(meta, "Shop"));
            MenuQuests(Stretch(meta, "Quests"));
            MenuRank(Stretch(meta, "Rank"));
            MenuPass(Stretch(meta, "Pass"));
            MenuTop(Stretch(meta, "Top"));
            MenuModes(Stretch(meta, "Modes"));
            MenuPrizes(Stretch(meta, "Prizes"));
            MenuBoost(Stretch(meta, "Boost"));
            MenuBox(Stretch(meta, "Box"));
            MenuSkins(Stretch(meta, "Skins"));
            var sheet = Stretch(meta, "Invite");
            MenuInvite(sheet);
            menu.invite = sheet.gameObject.AddComponent<InviteSheet>();
            menu.invite.lobby = lobby;
            lobby.invite = menu.invite;
            sheet.gameObject.SetActive(false);
            MenuPlayer(Stretch(meta, "Player"));
            MenuFlags(Stretch(meta, "Flags"));
            MenuLevelUp(Stretch(meta, "LevelUp"));
            DressUpgrades(menu);
            MenuWarp(meta);
            var offer = Stretch(meta, "Offer");
            MenuOffer(offer);
            offer.gameObject.SetActive(false);
            MenuPopup(Stretch(meta, "Popup"));
            var toast = Frame(meta, "Toast", Bottom, 0, 470, 760, 84, Hex("071030f5"));
            var words = Txt(toast.transform, "Text", "", 34, Middle, 0, 2, 720, 60, Yellow);
            words.enableAutoSizing = true;      // all rewards of a season in one line
            words.fontSizeMin = 20;
            words.fontSizeMax = 34;
            AddPressFeel(meta);

            // the DEBUG button only shows while it knows the home screen
            var debug = Object.FindFirstObjectByType<DebugMenu>(FindObjectsInactive.Include);
            if (debug)
            {
                debug.menu = menu;
                EditorUtility.SetDirty(debug);
            }

            EditorUtility.SetDirty(menu);
            EditorUtility.SetDirty(lobby);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        /// <summary>How high the head reaches in a hero's picture (0 to 1): the first row from the top with a good piece of hero in it.</summary>
        internal static float HeadOf(string path)
        {
            if (!System.IO.File.Exists(path)) return .85f;
            var picture = new Texture2D(2, 2);
            picture.LoadImage(System.IO.File.ReadAllBytes(path));
            var pixels = picture.GetPixels32();
            int w = picture.width, h = picture.height;
            Object.DestroyImmediate(picture);
            for (int y = h - 1; y >= 0; y--)
            {
                int solid = 0;
                for (int x = w / 4; x < w; x++) if (pixels[y * w + x].a > 128) solid++;   // sparks of a spell at the side don't count
                if (solid >= 10) return (y + 1f) / h;
            }
            return .85f;
        }

        static void MenuTop(Transform top)
        {
            var profile = Frame(top, "Profile", TopLeft, 236, -86, 424, 124, Navy);
            Press(profile);
            Avatar(profile.transform, "Avatar", Middle, -148, 1, 110);
            var level = Img(profile.transform, "Level", "Slider/Slider_Level01_Badge_Blue", Middle, -106, -36, 44, 50);
            Txt(level.transform, "Number", "1", 25, Middle, 0, 2, 44, 34);
            var who = Txt(profile.transform, "Name", "PLAYER", 40, Middle, 22, 27, 212, 48, Color.white, Left);
            who.enableAutoSizing = true;
            who.fontSizeMin = 24;
            who.fontSizeMax = 40;
            FlagImg(profile.transform, "Flag", Middle, 171, 27, 56, 42);
            var xp = Bar(profile.transform, "Xp", Middle, 58, -25, 280, 36, "Slider/Slider_Level01_Fill_Blue", .3f);
            Txt(xp, "Count", "LEVEL 1", 24, Middle, 0, 1, 240, 30);

            // the other pages: back and the page's name, in the same place
            var back = Img(top, "Back", null, TopLeft, 236, -86, 424, 124, new Color(0, 0, 0, 0));
            Press(back);
            var arrow = Img(back.transform, "Button", "Button/Button01_175_Blue", Middle, -152, 0, 120, 112);
            Img(arrow.transform, "Icon", "IconMisc/Icon_PictoIcon_Back", Middle, 0, 5, 56, 52);
            // on a hero's page the button goes straight to the main menu, and the one beside it to all heroes
            Img(arrow.transform, "Home", "IconMisc/Icon_PictoIcon_Home", Middle, 0, 6, 56, 64).gameObject.SetActive(false);
            Txt(back.transform, "Title", "HEROES", 62, Middle, 66, 2, 290, 76, Color.white, Left);
            back.gameObject.SetActive(false);
            var all = Img(top, "All", "Button/Button01_175_Blue", TopLeft, 298, -86, 288, 112);
            Press(all);
            Img(all.transform, "Icon", "Icon_ItemIcons/128/Icon_Cards", Middle, -92, 5, 80, 80).preserveAspect = true;
            Txt(all.transform, "Label", "HEROES", 42, Middle, 40, 5, 180, 56);
            all.gameObject.SetActive(false);

            MenuWallet(top, "Coins", -475, "UI_Etc/ResourceBar_Icon_Coin", 76, 83, "UI_Etc/ResourceBar_Btn_Single_Green");
            MenuWallet(top, "Gems", -236, "UI_Etc/ResourceBar_Icon_Gem_Purple", 68, 81.6f, "UI_Etc/ResourceBar_Btn_Single_Purple");
            var gear = Img(top, "Settings", "Button/Button_Square03_Navy", TopRight, -72, -86, 96, 96);
            Press(gear);
            Img(gear.transform, "Icon", "IconMisc/Icon_PictoIcon_Setting", Middle, 0, 4, 54, 56);

            // where cards and packs fly to: slides in under the wallet when some are claimed
            var bag = Img(top, "Bag", "UI_Etc/ResourceBar_Bg", TopRight, -150, -172, 252, 84, Hex("0a1638"));
            Img(bag.transform, "Icon", "Icon_ItemIcons/128/Icon_Cards", Middle, -78, 2, 88, 88).preserveAspect = true;
            Txt(bag.transform, "Amount", "+5", 48, Middle, 36, 1, 150, 60, Yellow);
            bag.gameObject.SetActive(false);
        }

        static RawImage FlagImg(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var flag = Box(parent, name, anchor, x, y, w, h).gameObject.AddComponent<RawImage>();
            flag.raycastTarget = false;
            flag.enabled = false;
            return flag;
        }

        /// <summary>
        /// Coins or gems: a plate, the coin larger than it and standing out evenly above, below and to the left, and the + inside with the
        /// same edge on three sides. The soft shadow at the foot of the coin, the gem and the button is part of their pictures but
        /// doesn't count for the middle: that is where they hung too high before.
        /// </summary>
        static void MenuWallet(Transform top, string name, float x, string icon, float iconW, float iconH, string plus)
        {
            const float w = 200, h = 62, edge = 7, button = h - edge * 2;
            var pill = Img(top, name, "UI_Etc/ResourceBar_Bg", TopRight, x, -86, w, h, Hex("0a1638f0"));
            Press(pill);
            pill.raycastPadding = new Vector4(-36, -22, -6, -22);       // the thumb may hit the coin, or a little beside it
            const float shadow = .085f;     // of the coin's and the gem's picture
            Img(pill.transform, "Icon", icon, Middle, -w * .5f + 4, -iconH * shadow * .5f, iconW, iconH);
            var amount = Txt(pill.transform, "Amount", "0", 34, Middle, (iconW * .5f + 4 - button - edge) * .5f, 1, w - iconW * .5f - 4 - button - edge - 8, 46);
            amount.enableAutoSizing = true;     // six digits
            amount.fontSizeMin = 20;
            amount.fontSizeMax = 34;
            const float foot = 4f / 49f * button;
            var add = Img(pill.transform, "Add", plus, Middle, w * .5f - edge - button * .5f, -foot * .5f, button, button + foot);
            Img(add.transform, "Plus", "UI_Etc/ResourceBar_Btn_Icon_Add", Middle, 0, foot * .5f + 1, 26, 26);
        }

        /// <summary>
        /// A hero's picture in a circle (see HeroFace): the field cuts it, and the ring lies over the cut. 'size' = how wide the ring is.
        /// </summary>
        static HeroFace Avatar(Transform parent, string name, Vector2 anchor, float x, float y, float size, Color? field = null, Color? ring = null)
        {
            var frame = Box(parent, name, anchor, x, y, size, size);
            float inside = size * .92f;
            var round = Img(frame, "Field", "Frame/ProfileFrame01_Inner_Blue", Middle, 0, 0, inside, inside, field);
            round.gameObject.AddComponent<Mask>();
            var picture = Img(round.transform, "Picture", null, Bottom, 0, 0, inside, inside);
            picture.rectTransform.pivot = new Vector2(.5f, 0);
            picture.preserveAspect = true;
            picture.enabled = false;
            // a little of the ring's picture is only its shadow
            Img(frame, "Ring", "Frame/ProfileFrame01_Border", Middle, 0, -size * 5 / 248f, size, size * 258 / 248f, ring);
            var face = frame.gameObject.AddComponent<HeroFace>();
            face.picture = picture;
            return face;
        }

        const float TileW = 164, TileH = 124;
        /// <summary>The two rows of side buttons, from the middle of the screen.</summary>
        const float SideHigh = 372, SideLow = 204;

        /// <summary>One button of a side column: the icon stands out over its top edge, the label sits at its foot.</summary>
        static void SideTile(Transform home, string name, bool right, float y, string icon, float iw, float ih, string label)
        {
            float x = 24 + TileW * .5f;
            var tile = Img(home, name, "Button/Button_Square06_Navy", new Vector2(right ? 1 : 0, .5f), right ? -x : x, y, TileW, TileH);
            Press(tile);
            Img(tile.transform, "Icon", icon, Middle, 0, 34, iw, ih);
            Txt(tile.transform, "Label", label, 30, Middle, 0, -32, TileW - 8, 38);
            AlertDot(tile.transform, right ? -70 : 70, 56).gameObject.SetActive(false);
        }

        /// <summary>Light sliding over a slanted plate.</summary>
        static UiShine PlateShine(UiShape plate, float alpha)
        {
            var size = plate.rectTransform.sizeDelta;
            var shape = Plate(plate.transform, "Shine", Middle, 0, 0, size.x, size.y, Color.white, Color.white, plate.topLeft, plate.topRight, plate.bottomLeft, plate.bottomRight, 0);
            shape.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var light = Stretch(shape.transform, "Light").gameObject.AddComponent<UiShine>();
            light.color = new Color(1, 1, .92f, alpha);
            light.width = .3f;
            light.every = 2.4f;
            light.raycastTarget = false;
            return light;
        }

        /// <summary>A soft golden light behind a button; UiAlive makes it pulse while there is something to claim.</summary>
        static CanvasGroup Glow(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var glow = Img(parent, name, "Frame/ItemFrame05_White3_Glow", anchor, x, y, w, h, Hex("ffc62e"));
            glow.type = Image.Type.Sliced;
            glow.preserveAspect = false;
            var group = glow.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            return group;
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
            touch.offsetMax = new Vector2(0, -400);
            var tags = Stretch(home, "Tags");
            for (int i = 0; i < 4; i++)
            {
                var tag = Txt(tags, "T" + i, "FRIEND", 34, Middle, 0, 0, 340, 44);
                Txt(tag.transform, "Sub", "READY", 24, Middle, 0, -32, 200, 30, Sky);
                tag.gameObject.SetActive(false);
            }

            // ---- the rank: badge, trophies, and a bar that ends in the next reward. It turns gold when one can be claimed
            var rankGlow = Glow(home, "Rank glow", Top, 0, -264, 720, 264);
            var rank = Plate(home, "Rank", Top, 0, -264, 600, 150, Hex("27429f"), Hex("142566"), 0, 0, 10, 10, 6);
            rank.raycastTarget = true;
            rank.gameObject.AddComponent<Button>().targetGraphic = rank;
            PlateShine(rank, .55f).transform.parent.gameObject.SetActive(false);
            Img(rank.transform, "Badge", null, Middle, -216, 5, 198, 198).preserveAspect = true;
            Txt(rank.transform, "Name", "BRONZE", 42, Middle, 2, 38, 250, 52, Color.white, Left);
            Img(rank.transform, "Cup", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 152, 38, 58, 50);
            Txt(rank.transform, "Trophies", "0", 48, Middle, 240, 38, 104, 58, Yellow, Left);
            var road = Bar(rank.transform, "Bar", Middle, 46, -30, 330, 50, "Slider/Slider_Level01_Fill_Yellow", .4f);
            Txt(road, "Count", "0 / 50", 32, Middle, -8, 1, 300, 42);
            var waiting = Img(rank.transform, "Claim", "Button/Button01_175_Green", Middle, 40, -32, 338, 72);
            Txt(waiting.transform, "Label", "CLAIM REWARD", 40, Middle, 0, 4, 320, 52);
            var reward = Img(rank.transform, "Reward", "Frame/BasicFrame_Round20", Middle, 244, -32, 92, 86, Hex("0a1440"));
            Img(reward.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, 0, 10, 58, 58).preserveAspect = true;
            Txt(reward.transform, "Amount", "50", 27, Middle, 0, -27, 90, 34);
            AlertDot(rank.transform, 296, 70).gameObject.SetActive(false);
            var rankAlive = rank.gameObject.AddComponent<UiAlive>();
            rankAlive.glow = rankGlow;
            rankAlive.hop = reward.rectTransform;
            rankAlive.on = false;

            // ---- who you play, small: a tap opens the hero
            var row = Img(home, "HeroLevel", null, Top, 0, -388, 460, 62, new Color(0, 0, 0, 0));
            Press(row);
            Txt(row.transform, "Name", "CHOPPER", 46, Middle, -122, 0, 220, 56, Color.white, TextAlignmentOptions.Right);
            PowerPill(row.transform, Middle, 74, 0, 142, 50, 36);
            var up = Img(row.transform, "Upgrade", "Button/Button01_175_Green", Middle, 182, 0, 58, 56);
            Img(up.transform, "Arrow", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 3, 15, 27).rectTransform.localEulerAngles = new Vector3(0, 0, 90);

            // ---- left: places to go. right: what you are working towards. Beside the hero, not at the top
            SideTile(home, "Shop", false, SideHigh, "Icon_ItemIcons/128/Icon_Shop", 112, 112, "SHOP");
            var heroGlow = Glow(home, "Heroes glow", new Vector2(0, .5f), 24 + TileW * .5f, SideLow, TileW + 96, TileH + 96);
            heroGlow.GetComponent<Image>().color = Hex("d98bff");
            SideTile(home, "Heroes", false, SideLow, "Icon_ItemIcons/128/Icon_Cards", 112, 112, "HEROES");
            var heroes = home.Find("Heroes");
            var word = heroes.Find("Label").GetComponent<TMP_Text>();
            word.enableAutoSizing = true;       // "POWER-UP!" is longer than "HEROES"
            word.rectTransform.sizeDelta = new Vector2(TileW - 26, 38);
            word.fontSizeMin = 20;
            word.fontSizeMax = 30;
            var calls = heroes.gameObject.AddComponent<UiAlive>();  // a power-up waits for one of them
            calls.glow = heroGlow;
            calls.hop = (RectTransform)heroes.Find("Icon");
            calls.on = false;
            SideTile(home, "Quests", true, SideHigh, "Icon_ItemIcons/128/Icon_Quest", 112, 112, "QUESTS");
            SideTile(home, "Pack", true, SideLow, PackArt, 118, 118, "PACK");
            var pack = (RectTransform)home.Find("Pack/Icon");
            pack.anchoredPosition = new Vector2(0, 47); // this picture has no empty edge
            // a pack to open: the tile turns gold, the pack jumps and sparkles until somebody opens it. (No light around it: it only looked blurred.)
            var glitter = Box(home.Find("Pack"), "Stars", Middle, 0, 47, 130, 130).gameObject.AddComponent<UiTwinkle>();
            glitter.color = Hex("fff3c4");
            glitter.size = 26;
            glitter.raycastTarget = false;
            home.Find("Pack/Label").SetAsLastSibling();     // no star over the word and the number
            home.Find("Pack/Alert").SetAsLastSibling();
            var eager = home.Find("Pack").gameObject.AddComponent<UiAlive>();
            eager.hop = pack;
            eager.hopHigh = 22;
            eager.hopTurn = 11;
            eager.hopGrow = .12f;
            eager.breathe = .035f;
            eager.shakeEvery = 1.9f;
            eager.on = false;
            HomeEvent(home);
            var free = Plate(home.Find("Shop"), "Free", Middle, 62, 62, 96, 42, Hex("5cf07a"), Hex("23b552"), 8, 0, 0, 8, 4);
            Txt(free.transform, "Label", "FREE", 30, Middle, 0, 1, 90, 38);
            free.gameObject.SetActive(false);

            // ---- the season as wide as INVITE below it, the daily wins centred over PLAY
            SeasonBadge(home);
            var daily = Box(home, "Daily", Bottom, 184, 468, 640, 108);    // its bottom edge is on one line with the season button
            var tab = Plate(daily, "Tab", Middle, 0, 77, 320, 54, Hex("0a0f26"), Hex("0a0f26"), 22, 22, 0, 0, 5);
            var title = Txt(tab.transform, "Title", "DAILY WINS", 38, Middle, 0, 1, 300, 48, Yellow);
            var bar = Plate(daily, "Bar", Middle, 0, 0, 640, 104, Hex("2f63ee"), Hex("1b3dba"), 0, 0, 10, 10, 6);
            bar.raycastTarget = true;
            var tap = daily.gameObject.AddComponent<Button>();
            tap.targetGraphic = bar;
            for (int i = 0; i < PlayerProfile.DailyWinSteps; i++)
            {
                var slot = Box(daily, "D" + i, Middle, (i - 2) * 122, 0, 114, 92);
                Plate(slot, "Back", Middle, 0, 0, 114, 92, Hex("1f46c8"), Hex("16339a"), 0, 0, 0, 0, 0);
                var next = Plate(slot, "Next", Middle, 0, 0, 114, 92, Hex("8fc4ff"), Hex("4f8dff"), -3, -3, 0, 0, 4);
                next.outlineColor = Color.white;
                Img(slot, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, 0, 8, 64, 64).preserveAspect = true;
                Txt(slot, "Amount", "20", 32, Middle, 0, -28, 96, 40);
                Img(slot, "Done", "UI_Etc/Toggle01_Check_Green", Middle, 0, 0, 70, 70);
            }

            // ---- what you play, who with, and PLAY
            HomeMode(home);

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

        /// <summary>The season pass on the home screen. It turns gold, with a CLAIM button, while a tier's reward waits.</summary>
        static void SeasonBadge(Transform home)
        {
            const float w = 348, h = 190;
            var glow = Glow(home, "Season glow", Bottom, -342, 497, w + 110, h + 110);
            var badge = Img(home, "Season", "Frame/CardFrame08_Single_Purple", Bottom, -342, 497, w, h);
            badge.type = Image.Type.Sliced;
            badge.preserveAspect = false;
            Press(badge);
            var window = Img(badge.transform, "Window", "Frame/PanelFrame01_Round_Bg", Middle, 0, 5, w - 20, h - 24);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var rays = Stretch(window.transform, "Rays").gameObject.AddComponent<HeroBackdrop>();
            rays.color = Hex("ff3fa4");
            rays.raycastTarget = false;
            // the hero stands out over the top edge; the dark band below hides where the picture ends
            SeasonHero(badge.transform);
            var ticket = Img(badge.transform, "Ticket", PassTicket, Middle, 80, 38, 136, 110);
            ticket.gameObject.AddComponent<UiFloat>();
            Img(badge.transform, "Band", "Frame/BasicFrame_Round20", Bottom, 0, 52, w - 18, 84, Hex("2a0f55"));
            Txt(badge.transform, "Label", "NEW SEASON!", 44, Bottom, 0, 71, w, 52, Yellow);
            var bar = Bar(badge.transform, "Bar", Bottom, 0, 33, w - 48, 32, "Slider/Slider_Level01_Fill_Yellow", .3f);
            Txt(bar, "Tier", "TIER 0", 24, Middle, 0, 1, w - 60, 32);
            var claim = Img(badge.transform, "Claim", "Button/Button01_175_Green", Bottom, 0, 46, w - 40, 78);
            Txt(claim.transform, "Label", "CLAIM", 46, Middle, 0, 4, w - 60, 58);
            claim.gameObject.SetActive(false);
            Shine(badge.transform, "Frame/CardFrame08_Single_Purple", 10, .45f).every = 4f;
            AlertDot(badge.transform, 160, 86).gameObject.SetActive(false);
            var alive = badge.gameObject.AddComponent<UiAlive>();
            alive.glow = glow;
            alive.shakeEvery = 3.1f;
            alive.on = false;
        }

        /// <summary>Blaze on the season button: his picture with an empty hand, the living fire, and the claws in front of it.</summary>
        static void SeasonHero(Transform badge)
        {
            const float size = 214;
            var old = badge.Find("Hero");
            int place = old ? old.GetSiblingIndex() : badge.childCount;
            if (old) Object.DestroyImmediate(old.gameObject);
            var hero = Img(badge, "Hero", null, Middle, -84, 60, size, size);
            hero.transform.SetSiblingIndex(place);
            hero.preserveAspect = true;
            AsSprite(HeroCards.SeasonFolder + "Blaze.png");
            AsSprite(HeroCards.SeasonFolder + "Claws.png");
            hero.sprite = Spr(HeroCards.SeasonFolder + "Blaze.png");

            var at = JsonUtility.FromJson<HeroCards.FirePlace>(System.IO.File.ReadAllText(HeroCards.SeasonFolder + "fire.json"));
            var fire = Box(hero.transform, "Fire", Middle, (at.x - .5f) * size, (at.y - .5f) * size, at.size * size, at.size * size).gameObject.AddComponent<RawImage>();
            fire.raycastTarget = false;
            string path = HeroCards.SeasonFolder + "Fire.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("HitMaster/UI Fire"));
                AssetDatabase.CreateAsset(mat, path);
            }
            fire.material = mat;
            var claws = Img(hero.transform, "Claws", null, Middle, 0, 0, size, size);
            claws.sprite = Spr(HeroCards.SeasonFolder + "Claws.png");
            claws.preserveAspect = true;
        }

        /// <summary>Puts new season pictures on the button without building the whole menu again.</summary>
        [MenuItem("HitMaster/Refresh Season Button")]
        public static void RefreshSeason()
        {
            var menu = Object.FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            if (Application.isPlaying || !menu) { Debug.LogWarning("Open " + GameScene + " (not in Play mode) first."); return; }
            SeasonHero(menu.transform.Find("Home/Season"));
            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        }

        /// <summary>Only the page with all heroes, without building the whole menu again.</summary>
        [MenuItem("HitMaster/Refresh Heroes Page")]
        public static void RefreshRoster()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var menu = Object.FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            var old = menu ? menu.transform.Find("Heroes") : null;
            if (Application.isPlaying || scene.path != GameScene || !old)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to refresh the heroes page.");
                return;
            }
            int place = old.GetSiblingIndex();
            bool on = old.gameObject.activeSelf;
            Object.DestroyImmediate(old.gameObject);
            var page = Stretch(menu.transform, "Heroes");
            MenuRoster(page);
            AddPressFeel(page);
            page.SetSiblingIndex(place);
            page.gameObject.SetActive(on);
            menu.barFills = System.Array.ConvertAll(BarFills, Spr);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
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
            grid.cellSize = new Vector2(336, 446);
            grid.spacing = new Vector2(12, 48);      // room for the heads
            grid.padding = new RectOffset(0, 0, 60, 60);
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

            // the same card as in a pack: his name under the blade, below it what he still needs
            const float cardW = 336, cardH = 446;
            var card = HeroCard(content, "Card", Middle, 0, 0, new CardSize { w = cardW, h = cardH, left = 162, above = 26, over = 2 }, focus: true);
            Press(card);
            var root = card.transform;
            CardName(card, 50, 250, 32);
            CardBar(root, -7, 45, 250, 42);
            PowerPill(root, TopLeft, 86, -236, 122, 44, 33);   // at the feet: faces and weapons stay free
            // cards that wait for a hero who is still locked: the same pill in the same place
            var saved = Img(root, "Saved", "Slider/Slider_Level01_Bg", TopLeft, 86, -236, 122, 44, Hex("12172af5"));
            Img(saved.transform, "Icon", "Icon_ItemIcons/128/Icon_Cards", Middle, -38, 1, 48, 48);
            Txt(saved.transform, "Number", "12", 33, Middle, 16, 1, 78, 44, Sky);
            Img(root, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -40, -40, 82, 82);
            card.gameObject.SetActive(false);

            // the same card in the shade, with a question mark instead of a hero
            var soon = HeroCard(content, "Soon", Middle, 0, 0, new CardSize { w = cardW, h = cardH, left = 162 }, CardInk.Shade, rare: false);
            soon.slash = CardInk.Shade;
            Press(soon);
            Object.DestroyImmediate(soon.transform.Find("Pop").gameObject);
            soon.transform.Find("Art/Rays").GetComponent<HeroBackdrop>().color = Hex("3a4a86");
            var mark = Txt(soon.transform, "Mark", "?", 190, Top, 0, -146, 300, 240, Hex("8fa6e8"));
            mark.transform.SetSiblingIndex(1);
            var next = CardName(soon, 50, 250, 32);
            next.text = "NEW HERO";
            next.color = Soft;
            var wait = Img(soon.transform, "Cards", "Slider/Slider_Level01_Bg", Bottom, -7, 45, 250, 42, Deep);
            Txt(wait.transform, "Count", "COMING SOON", 28, Middle, 10, 1, 210, 42, Hex("8fa6e8"));
            Padlock(wait.transform, 42);
            soon.gameObject.SetActive(false);
        }

        static readonly string[] RarityFrames = { "Green", "Blue", "Purple", "Yellow" };

        /// <summary>
        /// The rarity of the hero on a card: the frame's colour (if 'frame' is the card's own picture), a plate with the word,
        /// and for legendary heroes a light that slides over the card and stars along its edge.
        /// </summary>
        static RarityFrame RarityLook(Transform card, Image frame, Vector2 anchor, float x, float y, float w, float h, int size, bool stars = true)
        {
            var look = card.gameObject.AddComponent<RarityFrame>();
            look.frame = frame;
            if (frame)
            {
                look.frames = new Sprite[RarityFrames.Length];
                for (int i = 0; i < RarityFrames.Length; i++) look.frames[i] = Spr("Button/Button01_225_" + RarityFrames[i]);
            }
            look.plate = Plate(card, "Rarity", anchor, x, y, w, h, Color.white, Color.white, 10, 0, 0, 10, 4);
            look.label = Txt(look.plate.transform, "Label", "COMMON", size, Middle, 0, 1, w - 14, h);
            look.label.enableAutoSizing = true;
            look.label.fontSizeMin = 14;
            look.label.fontSizeMax = size;
            if (!stars) return look;
            var shine = Shine(card, frame ? "Button/Button01_225_Yellow" : "Frame/PanelFrame01_Round_Bg", 0, .42f);
            shine.every = 2.8f;
            shine.width = .26f;
            var glitter = Stretch(card, "Stars").gameObject.AddComponent<UiTwinkle>();
            glitter.color = Hex("fff3c4");
            glitter.size = Mathf.Clamp(((RectTransform)card).sizeDelta.x * .085f, 14, 34);
            glitter.raycastTarget = false;
            look.legendary = new[] { shine.transform.parent.gameObject, glitter.gameObject };
            return look;
        }

        static Sprite[] BoostSprites() => System.Array.ConvertAll(Boosts.Icons, name => Spr(name.StartsWith("PU_") ? "Assets/_Project/Art/Breakwater/PowerUps/" + name + ".png" : "Icon_ItemIcons/128/" + name));

        /// <summary>Only the boost badges on the hero page and the boost window, without building the whole menu again.</summary>
        [MenuItem("HitMaster/Refresh Boost Window")]
        public static void RefreshBoosts()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var menu = Object.FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !menu)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to refresh the boost window.");
                return;
            }
            menu.boostIcons = BoostSprites();
            void Again(Transform parent, string name, System.Func<Transform> build)
            {
                var old = parent.Find(name);
                int place = old ? old.GetSiblingIndex() : parent.childCount;
                if (old) Object.DestroyImmediate(old.gameObject);
                var made = build();
                made.SetSiblingIndex(place);
                AddPressFeel(made);
            }
            var hero = menu.transform.Find("Hero");
            Again(hero, "Boosts", () => HeroBoosts(hero));
            Again(menu.transform, "Boost", () =>
            {
                var window = Stretch(menu.transform, "Boost");
                MenuBoost(window);
                return window;
            });
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static Transform HeroBoosts(Transform page)
        {
            var boosts = Box(page, "Boosts", TopRight, -92, -720, 150, 700);
            for (int i = 0; i < Boosts.Steps; i++) BoostBadge(boosts, i, Middle, 0, 246 - i * 164, 1f);
            return boosts;
        }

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
            var rare = Box(page, "Rarity", TopLeft, 150, -226, 236, 58);
            RarityLook(rare, null, Middle, 0, 0, 236, 58, 40, false);
            var trait = Txt(page, "Trait", "RAPID FIRE", 40, Top, 0, -310, 600, 48, Yellow);
            Img(trait.transform, "Icon", null, Middle, -170, 0, 52, 52, Yellow).preserveAspect = true;
            var shot = Txt(page, "Shot", "", 30, Top, 0, -374, 620, 76, Color.white);
            shot.textWrappingMode = TextWrappingModes.Normal;

            // ---- boosts and skins: small, at the sides
            HeroBoosts(page);
            var skins = Img(page, "Skins", "Button/Button_Square06_Navy", TopLeft, 98, -540, 136, 136);
            Press(skins);
            Img(skins.transform, "Icon", "Icon_PictoIcons/128/Pictoicon_Cloth", Middle, 0, 18, 78, 78, Sky).preserveAspect = true;
            Txt(skins.transform, "Label", "SKINS", 28, Middle, 0, -38, 130, 36);
            var count = Plate(skins.transform, "Count", Middle, 52, 56, 62, 50, Yellow, Hex("ff9a1f"), 8, 0, 0, 8, 5);   // how many skins this hero has
            Txt(count.transform, "Label", "3", 38, Middle, 0, 1, 58, 46);
            var box = Img(page, "Box", "Button/Button_Square06_Navy", TopLeft, 98, -704, 136, 136);
            Press(box);
            Img(box.transform, "Icon", BoxPicture, Middle, 0, 20, 98, 98).preserveAspect = true;
            Txt(box.transform, "Label", "BOXES", 28, Middle, 0, -38, 130, 36);
            AlertDot(box.transform, 58, 58).gameObject.SetActive(false);

            // ---- the hero before and the one after, without going back to the list
            foreach (bool next in new[] { false, true })
            {
                var turn = Img(page, next ? "Next" : "Prev", "Button/Button_Square06_Navy", new Vector2(next ? 1 : 0, 0), next ? -72 : 72, 636, 104, 116);
                Press(turn);
                Img(turn.transform, "Icon", next ? "IconMisc/Icon_PictoIcon_Next02" : "IconMisc/Icon_PictoIcon_Prev02", Middle, next ? 3 : -3, 4, 38, 66).preserveAspect = true;
            }

            // ---- the one panel: power, then what it gives
            var power = Frame(page, "Power", Bottom, 0, 402, 1032, 286, Hex("0a1440e6"));
            Img(power.transform, "Icon", "Icon_ItemIcons/128/Icon_Energy_Yellow", Middle, -448, 72, 118, 118);
            Txt(power.transform, "Key", "POWER", 46, Middle, -286, 90, 190, 56, Color.white, Left);
            Txt(power.transform, "Level", "LEVEL 1 / 10", 26, Middle, -286, 46, 190, 34, Soft, Left);
            Txt(power.transform, "Number", "100", 92, Middle, -36, 72, 280, 104, Yellow, Left);
            LevelPips(power.transform, 310, 72, 380, 36);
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
            var light = Glow(page, "Upgrade glow", Bottom, 204, 138, 730, 296);
            light.GetComponent<Image>().color = Hex("d98bff");
            var up = Img(page, "Upgrade", "Button/Button01_225_Green", Bottom, 204, 138, 624, 190);
            Press(up);
            Txt(up.transform, "Label", "UPGRADE", 74, Middle, 0, 36, 580, 86);
            var cards = Box(up.transform, "Cards", Middle, -118, -38, 220, 60);
            Img(cards, "Icon", "Icon_ItemIcons/128/Icon_Cards", Middle, -62, 0, 66, 66);
            Txt(cards, "Count", "0/5", 46, Middle, 46, 0, 140, 56, Color.white, Left);
            var coins = Box(up.transform, "Coins", Middle, 118, -38, 220, 60);
            Img(coins, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, -58, 0, 54, 58);
            Txt(coins, "Count", "50", 46, Middle, 46, 0, 140, 56, Color.white, Left);
            var prize = Txt(up.transform, "Prize", "WIN BLAZE AT TIER 30, FOR FREE", 36, Middle, 0, -38, 570, 50, Yellow);
            prize.gameObject.SetActive(false);
            Shine(up.transform, "Button/Button01_225_Green", 13, .45f);
            // the upgrade that brings a power-up: a golden ribbon, and the whole button is alive
            var news = Plate(up.transform, "New", Middle, 0, 104, 470, 58, Yellow, Hex("ff9a1f"), 10, 0, 0, 10, 5);
            Img(news.transform, "Star", "Icon_ItemIcons/128/Icon_Star", Middle, -222, 6, 84, 84);
            Txt(news.transform, "Label", "BRINGS A POWER-UP!", 38, Middle, 20, 1, 400, 50);
            var alive = up.gameObject.AddComponent<UiAlive>();
            alive.glow = light;
            alive.hop = (RectTransform)news.transform.Find("Star");
            alive.breathe = .03f;
            alive.on = false;
            // stars around the hero when he puts on a power-up
            Box(page, "Burst", Middle, 0, 0, 100, 100).gameObject.AddComponent<UiBurst>().raycastTarget = false;
        }

        /// <summary>One boost step: the picture of what was picked, the power it needs while it is locked, a red dot while nothing is picked.</summary>
        static Image BoostBadge(Transform parent, int i, Vector2 anchor, float x, float y, float size, bool withFocus = false)
        {
            var hex = Img(parent, "B" + i, null, anchor, x, y, 118 * size, 138 * size, new Color(0, 0, 0, 0));
            Press(hex);
            if (withFocus)
            {
                var focus = Img(hex.transform, "Focus", "Popup/Common_Popup_Glow", Middle, 0, 0, 330 * size, 330 * size, new Color(1f, .86f, .35f, .75f));
                focus.type = Image.Type.Simple;
            }
            Img(hex.transform, "Hex", "Frame/StageFrame_Single_Bg_d", Middle, 0, 0, 118 * size, 138 * size);
            Img(hex.transform, "On", i == Boosts.UltiStep ? "Frame/StageFrame_Single_Bg_n_Purple" : "Frame/StageFrame_Single_Bg_n_Yellow", Middle, 0, 0, 118 * size, 138 * size);
            Img(hex.transform, "Icon", "Icon_ItemIcons/128/Icon_Star_Red", Middle, 0, 8 * size, 80 * size, 80 * size);
            var need = Img(hex.transform, "Need", "Slider/Slider_Level01_Bg", Middle, 0, -52 * size, 116 * size, 40 * size, Hex("0a0f26"));
            Img(need.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_s", Middle, -36 * size, 2, 28 * size, 38 * size);
            Txt(need.transform, "Number", "125", Mathf.RoundToInt(30 * size), Middle, 16 * size, 0, 80 * size, 38 * size, Hex("d98bff"));
            AlertDot(hex.transform, 44 * size, 50 * size);
            return hex;
        }

        /// <summary>The four steps on top, and below them the options of the one that is looked at: two to pick from, or the ulti.</summary>
        static void MenuBoost(Transform page)
        {
            var panel = Sheet(page, 1196, "POWER-UPS");
            var title = panel.transform.Find("Title").GetComponent<TMP_Text>();
            title.enableAutoSizing = true;
            title.fontSizeMin = 40;
            title.fontSizeMax = 62;
            Txt(panel.transform, "Sub", "PICK ONE OF TWO. SWITCH ANY TIME, FOR FREE.", 34, Top, 0, -146, 900, 46, Sky);

            // ---- the way up: four badges on a line that fills
            for (int i = 0; i < Boosts.Steps; i++)
                Plate(panel.transform, "L" + i, Top, (i - 1.5f) * 226 - (i == 0 ? 0 : 113), -270, i == 0 ? 60 : 226, 20, Hex("1a2858"), Hex("121b42"), 0, 0, 0, 0, 5);
            for (int i = 0; i < Boosts.Steps; i++) BoostBadge(panel.transform, i, Top, (i - 1.5f) * 226, -270, 1.12f, true);
            // MetaMenu.Boost sizes badges and cards itself, so they get no press feel of their own

            // ---- the tray of the step that is looked at; the arrow is there twice, like in the boxes' window
            Color high = Hex("21377f"), low = Hex("14225a");
            var under = Plate(panel.transform, "Arrow", Top, 0, -384, 50, 50, high, high, 0, 0, 0, 0, 6);
            under.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            var tray = Plate(panel.transform, "Tray", Top, 0, -768, 940, 768, high, low, 0, 0, 0, 0, 6);
            var over = Plate(tray.transform, "Arrow", Top, 0, 0, 50, 50, high, high, 0, 0, 0, 0, 0);
            over.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            for (int i = 0; i < 2; i++) OptionCard(tray.transform, "O" + i, Middle, i == 0 ? -232 : 232, 0);
            var or = Box(tray.transform, "Or", Middle, 0, 146, 100, 100);
            Plate(or, "Plate", Middle, 0, 0, 78, 78, Hex("ffd63a"), Hex("ff9a1f"), 0, 0, 0, 0, 6).rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            Txt(or, "Label", "OR", 44, Middle, 0, 1, 90, 56);
            var ulti = Plate(tray.transform, "Ulti", Middle, -212, 296, 178, 64, Hex("ff6fc8"), Hex("c2278c"), 10, 0, 0, 10, 6);
            Txt(ulti.transform, "Label", "ULTI", 46, Middle, 0, 1, 170, 56);
            var burst = Box(panel.transform, "Burst", Middle, 0, 0, 100, 100).gameObject.AddComponent<UiBurst>();
            burst.raycastTarget = false;
            foreach (var b in panel.GetComponentsInChildren<Button>(true)) if (b.name != "Close") b.transition = Selectable.Transition.None;
            page.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ shop

        /// <summary>
        /// The shop scrolls: the starter pack, today's gift and deals, the skin of the day, packs, coins and gems. MetaMenu.Shop paints it,
        /// ShopStage puts living heroes on the two big cards, UiEnter lets everything pop up when the page opens.
        /// Prices in money are placeholders until there is a store.
        /// </summary>
        static void MenuShop(MetaMenu menu, Transform page)
        {
            var back = Rays(page, "Back", Hex("3a49b8"));
            back.rectTransform.offsetMin = new Vector2(0, -300);
            back.rectTransform.offsetMax = new Vector2(0, 300);
            back.raycastTarget = true;
            var dust = Stretch(page, "Motes").gameObject.AddComponent<UiMotes>();
            dust.color = new Color(.85f, .92f, 1, .4f);
            dust.raycastTarget = false;
            var view = Stretch(page, "View", top: 158, bottom: -46);
            view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 40);    // cards fade out under the top bar
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Box(view, "Content", Top, 0, 0, 0, 0);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            var list = content.gameObject.AddComponent<VerticalLayoutGroup>();
            list.padding = new RectOffset(0, 0, 58, 116);
            list.spacing = 18;
            list.childAlignment = TextAnchor.UpperCenter;
            list.childControlWidth = list.childControlHeight = list.childForceExpandWidth = list.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;
            const string coin = "UI_Etc/ResourceBar_Icon_Coin", gem = "UI_Etc/ResourceBar_Icon_Gem_Purple", cards = "Icon_ItemIcons/128/Icon_Cards";

            // ---- the starter pack: everything a new player wants, once
            var starter = OfferCard(content, "Starter", 0, 1032, 486, "Yellow");
            var window = Window(starter, Hex("ff3f8e"), 14, 24, 1032, 486);
            Sunburst(window, -322, 30, 1000, new Color(1, .93f, .7f, .38f));
            Img(starter, "Glow", "Popup/Common_Popup_Glow", Middle, -322, 26, 560, 520, new Color(1, .9f, .5f, .55f)).preserveAspect = false;
            // a slanted plate for the text; he stands in front of its edge
            var cover = Plate(starter, "Side", Middle, 182, 5, 648, 448, Hex("6a1f96"), Hex("3a0f66"), 46, 0, -10, 0, 0);
            cover.outlineColor = Hex("3a0f66");
            Stand(starter, -322, -156, 330, Hex("ff8ac0"), Hex("b01f63"));
            var alive = Living(starter, "Hero", -322, 38, 420, 520);
            Txt(starter, "Title", "STARTER PACK", 82, Middle, 206, 166, 580, 98, Yellow);
            var once = Plate(starter, "Once", Middle, 206, 97, 330, 46, Hex("3b0f5e"), Hex("2a0a45"), 12, 12, 0, 0, 4);
            Txt(once.transform, "Label", "ONE TIME ONLY", 32, Middle, 0, 1, 320, 42);
            string[] what = { coin, gem, PackArt, cards };
            string[] many = { PlayerProfile.StarterCoins.ToString(), PlayerProfile.StarterGems.ToString(), "x" + PlayerProfile.StarterPacks, "HERO" };
            for (int i = 0; i < 4; i++)
            {
                var item = Frame(starter, "I" + i, Middle, 206 + (i - 1.5f) * 144, -5, 136, 142, Hex("260a45"));
                Img(item.transform, "Icon", what[i], Middle, 0, 22, i == 2 ? 100 : 84, i == 2 ? 100 : 84).preserveAspect = true;
                Txt(item.transform, "Amount", many[i], 46, Middle, 0, -45, 134, 56, Yellow);
            }
            var pay = Img(starter, "Price", "Button/Button01_175_Green", Middle, 206, -150, 568, 112);
            Txt(pay.transform, "Amount", "", 60, Middle, 0, 5, 380, 76);
            Shine(pay.transform, "Button/Button01_175_Green", 8, .6f);
            pay.gameObject.AddComponent<UiPulse>().amount = .025f;

            // ---- new every day
            ShopHead(content, "Today", "TODAY", "Icon_ItemIcons/128/Icon_Stopwatch", true);
            var row = Box(content, "Daily", Middle, 0, 0, 1032, 560 + HeadRoom);
            var gift = Offer(row, "Gift", -348, 336, 560, "Green", Hex("1fae5e"), "DAILY GIFT", "EVERY DAY", Hex("1c7d3a"), Hex("125a2a"));
            Sunburst(gift.Find("Window"), 0, 0, 520, new Color(.8f, 1, .8f, .4f));
            var box = Img(gift, "Icon", "IconMisc/Icon_ImageIcon_Gift_Blue", Middle, 0, 168, 224, 224);
            Glints(gift, 0, 168, 250, 210, 6, 24, new Color(1, 1, .8f));
            Get(gift, 336, coin, "25");     // another one every day, see PlayerProfile.Gifts
            Collected(gift, 0, 168, 150, .58f);
            var take = PriceTag(gift, 336, "FREE", null, "Yellow");
            // the box hops while it waits, and the button breathes
            var wants = take.gameObject.AddComponent<UiAlive>();
            wants.hop = box.rectTransform;
            wants.hopHigh = 22;
            wants.hopTurn = 7;
            wants.hopGrow = .06f;
            wants.breathe = .035f;
            wants.shakeDegrees = 1.6f;
            var deal = HeroOffer(row, "Deal", 0, 336, 560, "HERO OF THE DAY", Hex("ff5c5c"), Hex("c92a3f"));
            PlateShine(deal.Find("Tag").GetComponent<UiShape>(), .5f).every = 5;
            Get(deal, 336, cards, "x" + PlayerProfile.DealCards, false);
            PriceTag(deal, 336, PlayerProfile.DealCoins.ToString(), coin, "Green");
            var bundle = HeroOffer(row, "Bundle", 348, 336, 560, "2 LEFT TODAY", Hex("2a3f8f"), Hex("182a66"));
            Get(bundle, 336, cards, "x" + PlayerProfile.BundleCards, false);
            PriceTag(bundle, 336, PlayerProfile.BundleCoins.ToString(), coin, "Green");

            // ---- a skin that is cheaper today, worn by its hero
            var skin = OfferCard(content, "SkinDay", 0, 1032, 440, "Purple");
            window = Window(skin, Hex("7a3df0"), 14, 24, 1032, 440);
            Sunburst(window, 318, 20, 1000, new Color(1, 1, 1, .3f));
            Img(skin, "Glow", "Popup/Common_Popup_Glow", Middle, 318, 20, 560, 500, new Color(1, 1, 1, .4f)).preserveAspect = false;
            cover = Plate(skin, "Side", Middle, -182, 5, 648, 402, Hex("2a1f7a"), Hex("170f4a"), 0, 46, 0, -10, 0);
            cover.outlineColor = Hex("170f4a");
            Stand(skin, 318, -148, 330, Hex("c9a2ff"), Hex("5a2fb0"));
            var model = Living(skin, "Hero", 318, 40, 420, 500);
            var tag = Plate(skin, "Tag", Middle, -272, 146, 400, 52, Hex("ffb21f"), Hex("ff7a1f"), 0, 18, 0, 0, 4);
            Txt(tag.transform, "Label", "SKIN OF THE DAY", 36, Middle, -4, 1, 380, 46);
            PlateShine(tag, .6f).every = 4;
            var name = Txt(skin, "Title", "SKIN", 84, Middle, -212, 72, 528, 96, Color.white, Left);
            name.enableAutoSizing = true;
            name.fontSizeMin = 44;
            name.fontSizeMax = 84;
            Txt(skin, "Kind", "", 34, Middle, -212, 14, 528, 44, Color.white, Left);
            var note = Txt(skin, "Note", "", 28, Middle, -212, -38, 520, 74, new Color(.85f, .88f, 1), Left);
            note.textWrappingMode = TextWrappingModes.Normal;
            note.enableAutoSizing = true;
            note.fontSizeMin = 20;
            note.fontSizeMax = 28;
            var was = Box(skin, "Was", Middle, -414, -134, 170, 90);
            Img(was, "Icon", gem, Middle, -44, 0, 46, 46).preserveAspect = true;
            Txt(was, "Amount", "150", 46, Middle, 26, 0, 100, 60, new Color(1, 1, 1, .7f));
            Img(was, "Line", "Frame/BasicFrame_Square", Middle, 0, 0, 150, 7, Hex("ff4a5c")).rectTransform.localEulerAngles = new Vector3(0, 0, 9);
            var cost = Img(skin, "Price", "Button/Button01_175_Green", Middle, -150, -136, 340, 104);
            Centred(cost.transform, gem, 58, "120", 56, Color.white, 8);
            Shine(cost.transform, "Button/Button01_175_Green", 8, .5f);
            Sticker(skin, "Off", 128, 146, "-" + Mathf.RoundToInt(PlayerProfile.DaySkinOff * 100) + "%", Hex("ff5c5c"), Hex("d3203a"), 11);

            // ---- packs
            ShopHead(content, "Packs", "HERO PACKS", PackArt, false);
            row = Box(content, "PackRow", Middle, 0, 0, 1032, 560 + HeadRoom);
            for (int i = 0; i < 2; i++)
            {
                bool one = i == 0;
                var pack = Offer(row, "Pack" + i, one ? -261 : 261, 510, 560, one ? "Blue" : "Purple", one ? Hex("2f7bff") : Hex("9a3df0"),
                    one ? "HERO PACK" : PlayerProfile.PackTrio + " HERO PACKS", one ? "MOST FOR YOUR HERO" : "BEST VALUE", one ? Hex("2a3f8f") : Hex("ff5c5c"), one ? Hex("182a66") : Hex("c92a3f"));
                Sunburst(pack.Find("Window"), 0, 0, 720, new Color(1, 1, 1, one ? .26f : .34f));
                if (!one)
                    foreach (int side in new[] { -1, 1 })
                    {
                        var wing = Img(pack, "Side" + side, PackArt, Middle, side * 128, 160, 232, 232);
                        wing.rectTransform.localEulerAngles = new Vector3(0, 0, 7 - side * 13); // the picture itself leans 7 degrees
                        Sway(wing, 7, 1.6f, side < 0 ? .3f : .62f);
                    }
                var front = Img(pack, "Icon", PackArt, Middle, 0, 172, 272, 272);
                if (!one) front.rectTransform.localEulerAngles = new Vector3(0, 0, 7);
                Sway(front, 9, 2.2f, one ? .15f : 0);
                Glints(pack, 0, 172, one ? 330 : 460, 250, one ? 5 : 8, 26, Color.white);
                Get(pack, 510, cards, "x" + PlayerProfile.PackCards * (one ? 1 : PlayerProfile.PackTrio) + " <size=68%>CARDS</size>");
                PriceTag(pack, 510, (one ? PlayerProfile.PackGems : PlayerProfile.PackTrioGems).ToString(), gem, "Green");
                if (!one) PlateShine(pack.Find("Tag").GetComponent<UiShape>(), .5f).every = 4;
            }

            // ---- coins for gems, gems for money. A bigger pile gives more for the same price: the sticker says how much
            string[] sizes = { "HANDFUL", "PILE", "VAULT" };
            ShopHead(content, "Coins", "COINS", coin, false);
            row = Box(content, "CoinRow", Middle, 0, 0, 1032, 470 + HeadRoom * .5f);
            for (int i = 0; i < 3; i++)
            {
                var pile = Offer(row, "Coins" + i, (i - 1) * 348, 336, 470, "Yellow", Hex("ff9d1f"), sizes[i], null);
                Pile(pile, "Icon_ShopItems/ShopItem_Coin_" + new[] { 1, 3, 5 }[i], i, new Color(1, 1, .75f));
                Get(pile, 336, coin, PlayerProfile.CoinPiles[i].ToString("N0"));
                PriceTag(pile, 336, PlayerProfile.CoinPilePrices[i].ToString(), gem, "Green");
                More(pile, PlayerProfile.CoinPiles[i] / (float)PlayerProfile.CoinPilePrices[i], PlayerProfile.CoinPiles[0] / (float)PlayerProfile.CoinPilePrices[0]);
            }
            ShopHead(content, "Gems", "GEMS", gem, false);
            row = Box(content, "GemRow", Middle, 0, 0, 1032, 470 + HeadRoom * .5f);
            for (int i = 0; i < 3; i++)
            {
                var pile = Offer(row, "Gems" + i, (i - 1) * 348, 336, 470, "Purple", Hex("b03df0"), sizes[i], null);
                Pile(pile, "Icon_ShopItems/ShopItem_Gem_Purple_" + new[] { 1, 3, 5 }[i], i, new Color(1, .85f, 1));
                Get(pile, 336, gem, MetaMenu.GemPiles[i].ToString("N0"));
                PriceTag(pile, 336, "", null, "Green");
                More(pile, MetaMenu.GemPiles[i] / MetaMenu.GemCents[i], MetaMenu.GemPiles[0] / MetaMenu.GemCents[0]);
            }

            // ---- the living heroes, and the order in which everything comes in
            var stage = page.gameObject.AddComponent<ShopStage>();
            stage.view = view;
            stage.seats = new[]
            {
                new ShopStage.Seat { picture = alive, heading = -14, side = -1.3f },
                new ShopStage.Seat { picture = model, heading = 14, side = 1.3f },
            };
            menu.shopStage = stage;
            var parts = new System.Collections.Generic.List<RectTransform>();
            foreach (RectTransform part in content)
                if (part.GetComponent<Button>() || part.name.EndsWith("Head")) parts.Add(part);
                else foreach (RectTransform card in part) parts.Add(card);
            page.gameObject.AddComponent<UiEnter>().parts = parts.ToArray();
        }

        /// <summary>Slow rays of light behind something special, inside a window.</summary>
        static void Sunburst(Transform window, float x, float y, float size, Color color)
        {
            var rays = Box(window, "Sunburst", Middle, x, y, size, size).gameObject.AddComponent<UiSunburst>();
            color.a *= .5f;     // the comic picture behind it says the same
            rays.color = color;
            // its light is where the thing stands
            if (window.Find("Rays").TryGetComponent<HeroBackdrop>(out var back)) back.shift = new Vector2(x, y) * (-2f / Mathf.Min(((RectTransform)window).sizeDelta.x, ((RectTransform)window).sizeDelta.y));
            rays.raycastTarget = false;
        }

        /// <summary>What a living hero stands on.</summary>
        static void Stand(Transform card, float x, float y, float w, Color top, Color side)
        {
            var stand = Box(card, "Stand", Middle, x, y, w, w * .27f).gameObject.AddComponent<UiStand>();
            stand.color = top;
            stand.side = side;
            stand.raycastTarget = false;
        }

        /// <summary>The picture of a hero who really stands there (see ShopStage).</summary>
        static RawImage Living(Transform card, string name, float x, float y, float w, float h)
        {
            var picture = Box(card, name, Middle, x, y, w, h).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            picture.enabled = false;
            return picture;
        }

        /// <summary>Little stars that light up on a picture.</summary>
        static void Glints(Transform card, float x, float y, float w, float h, int count, float size, Color color)
        {
            var stars = Box(card, "Glints", Middle, x, y, w, h).gameObject.AddComponent<UiTwinkle>();
            stars.inside = true;
            stars.count = count;
            stars.size = size;
            stars.life = 2.2f;
            stars.color = color;
            stars.raycastTarget = false;
        }

        static void Sway(Image picture, float up, float tilt, float phase)
        {
            var sway = picture.gameObject.AddComponent<UiFloat>();
            sway.up = up;
            sway.tilt = tilt;
            sway.speed = .32f;
            sway.phase = phase;
        }

        /// <summary>A pile of coins or gems in its window.</summary>
        static void Pile(Transform card, string picture, int size, Color glints)
        {
            Sunburst(card.Find("Window"), 0, 0, 520, new Color(1, 1, 1, .16f + .1f * size));
            Img(card, "Icon", picture, Middle, 0, 138, 236, 200).preserveAspect = true;
            Glints(card, 0, 138, 220, 170, 3 + size * 2, 20 + size * 4, glints);
        }

        /// <summary>A sticker for a pile that gives more for its price than the smallest one.</summary>
        static void More(Transform card, float value, float least)
        {
            int more = Mathf.RoundToInt((value / least - 1) * 100);
            if (more > 0) Sticker(card, "More", 104, 214, "+" + more + "%", Hex("ff5c5c"), Hex("d3203a"), -9);
        }

        static void Sticker(Transform card, string name, float x, float y, string text, Color top, Color low, float lean)
        {
            var sticker = Plate(card, name, Middle, x, y, 128, 58, top, low, 8, 0, 0, 8, 5);
            sticker.rectTransform.localEulerAngles = new Vector3(0, 0, lean);
            Txt(sticker.transform, "Label", text, 42, Middle, 0, 1, 120, 52);
        }

        /// <summary>A section's name on a slanted plate with its picture, and a line to the right edge.</summary>
        static Transform ShopHead(Transform content, string name, string label, string icon, bool timer)
        {
            var head = Box(content, name + "Head", Middle, 0, 0, 1032, 84);
            Img(head, "Line", "Frame/BasicFrame_Square", Middle, 120, -12, 780, 6, Hex("ffffff30"));
            var plate = Plate(head, "Plate", new Vector2(0, .5f), icon != null ? 214 : 200, -8, icon != null ? 420 : 392, 66, Hex("1c3380"), Hex("0a1233"), 0, 22, 0, 0, 5);
            Txt(plate.transform, "Label", label, 46, Middle, icon != null ? 30 : -4, 1, icon != null ? 300 : 370, 56, Yellow);
            if (icon != null) Img(plate.transform, "Icon", icon, Middle, -164, 4, 92, 92).preserveAspect = true;
            if (!timer) return head;
            var clock = Plate(head, "Timer", new Vector2(1, .5f), -166, -8, 324, 52, Hex("0e1b45"), Hex("0a1233"), 18, 0, 0, 0, 4);
            Img(clock.transform, "Icon", "Icon_ItemIcons/128/Icon_Stopwatch", Middle, -128, 1, 58, 58);
            Txt(clock.transform, "Text", "NEW IN 5H", 32, Middle, 20, 1, 250, 42);
            return head;
        }

        /// <summary>Space over a row of offers, for what stands out of the cards.</summary>
        const float HeadRoom = 44;

        static Transform OfferCard(Transform parent, string name, float x, float w, float h, string frame)
        {
            var card = Img(parent, name, "Button/Button01_225_" + frame, Bottom, x, h * .5f, w, h);
            Press(card);
            card.gameObject.AddComponent<CanvasGroup>();
            return card.transform;
        }

        static Transform Window(Transform card, Color rays, float head, float foot, float w, float h)
        {
            var window = Img(card, "Window", "Frame/PanelFrame01_Round_Bg", Middle, 0, (foot - head) * .5f, w - 28, h - foot - head);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Rays(window.transform, "Rays", rays).comic = true;
            return window.transform;
        }

        /// <summary>
        /// A card in the shop. From top to bottom: the picture in its window, standing out over the top edge, then each in a
        /// row of its own a small tag (optional), the name, how much you get (Get) and the price (PriceTag).
        /// </summary>
        static Transform Offer(Transform parent, string name, float x, float w, float h, string frame, Color rays, string title, string tag, Color tagTop = default, Color tagLow = default)
        {
            var card = OfferCard(parent, name, x, w, h, frame);
            Window(card, rays, 14, tag != null ? 316 : 268, w, h);
            if (tag != null)
            {
                var plate = Plate(card, "Tag", Bottom, 0, 287, w - 52, 40, tagTop, tagLow, 0, 0, 10, 10, 4);
                Txt(plate.transform, "Label", tag, 30, Middle, 0, 1, w - 76, 38);
            }
            var line = Txt(card, "Title", title, 50, Bottom, 0, 233, w - 32, 58);
            line.enableAutoSizing = true;
            line.fontSizeMin = 28;
            line.fontSizeMax = 50;
            return card;
        }

        /// <summary>Cards of a hero: his picture fills the card down to the price, the words stand on a shade at his feet.</summary>
        static Transform HeroOffer(Transform parent, string name, float x, float w, float h, string tag, Color tagTop, Color tagLow)
        {
            var card = OfferCard(parent, name, x, w, h, "Blue");
            var window = (RectTransform)Window(card, Hex("2f7bff"), 14, 116, w, h);
            var pop = PopOut(card, window, 46);
            pop.largest = 1.45f;
            // the shade lies in the hero's mask, so it has the window's round corners (upside down: a plate can only fade towards its lower edge)
            var shade = Plate(pop.transform, "Shade", Bottom, 0, 132, w - 28, 264, Hex("0b1138f2"), Hex("0b113800"), 0, 0, 0, 0, 0);
            shade.rectTransform.localEulerAngles = new Vector3(0, 0, 180);
            var plate = Plate(card, "Tag", Bottom, 0, 268, w - 52, 40, tagTop, tagLow, 0, 0, 10, 10, 4);
            Txt(plate.transform, "Label", tag, 30, Middle, 0, 1, w - 76, 38);
            var line = Txt(card, "Title", "HERO", 54, Bottom, 0, 217, w - 32, 62);
            line.enableAutoSizing = true;
            line.fontSizeMin = 28;
            line.fontSizeMax = 54;
            return card;
        }

        /// <summary>What you get: the second thing to see after the picture.</summary>
        static void Get(Transform card, float w, string icon, string amount, bool plate = true)
        {
            var strip = Frame(card, "Get", Bottom, 0, 158, w - 32, 82, plate ? Hex("10183f") : new Color(0, 0, 0, 0));
            Centred(strip.transform, icon, 74, amount, 64, Yellow, 0);
        }

        static Image PriceTag(Transform card, float w, string price, string icon, string color)
        {
            var tag = Img(card, "Price", "Button/Button01_175_" + color, Bottom, 0, 65, w - 32, 90);
            Centred(tag.transform, icon, 52, price, 50, Color.white, 8);
            return tag;
        }

        /// <summary>"Icon" and "Amount" side by side, always in the middle, also when the icon is switched off.</summary>
        static void Centred(Transform strip, string icon, float iconSize, string text, int size, Color color, int lift)
        {
            var line = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            line.childAlignment = TextAnchor.MiddleCenter;
            line.spacing = 12;
            line.padding = new RectOffset(0, 0, 0, lift);
            line.childControlWidth = true;
            line.childControlHeight = line.childForceExpandWidth = line.childForceExpandHeight = false;
            if (icon != null)
            {
                var picture = Img(strip, "Icon", icon, Middle, 0, 0, iconSize, iconSize);
                picture.preserveAspect = true;
                var fixedSize = picture.gameObject.AddComponent<LayoutElement>();
                fixedSize.minWidth = fixedSize.preferredWidth = iconSize;
            }
            Txt(strip, "Amount", text, size, Middle, 0, 0, 100, size * 1.25f, color);
        }

        // ------------------------------------------------------------------ who you are: name, flag, picture, numbers

        static void MenuPlayer(Transform player)
        {
            var panel = Sheet(player, 1180, "YOUR PROFILE");
            var card = Frame(panel.transform, "Card", Top, 0, -262, 900, 220, Row);
            Avatar(card.transform, "Avatar", Middle, -336, 2, 190);
            CodeField(card.transform, "Name", -12, 40, 420, 100);
            var name = card.transform.Find("Name").GetComponent<TMP_InputField>();
            name.characterLimit = PlayerProfile.NameMax;
            name.contentType = TMP_InputField.ContentType.Custom;
            name.pointSize = 46;
            name.textComponent.fontSize = 46;
            name.textViewport.offsetMax = new Vector2(-66, -8);   // room for the pen
            name.placeholder.GetComponent<TMP_Text>().text = "YOUR NAME";
            Img(card.transform, "Pen", "IconMisc/Icon_PictoIcon_Edit", Middle, 164, 40, 44, 44, Sky).preserveAspect = true;
            Txt(card.transform, "Note", "TAP THE NAME TO CHANGE IT", 26, Middle, -12, -48, 420, 36, Soft);
            var flag = Img(card.transform, "Flag", "Button/Button01_175_Blue", Middle, 328, 6, 200, 172);
            Press(flag);
            FlagImg(flag.transform, "Picture", Middle, 0, 26, 128, 96);
            Img(flag.transform, "None", "Icon_PictoIcons/128/Pictoicon_Flag_0", Middle, 0, 26, 84, 84, Sky);
            Txt(flag.transform, "Label", "FLAG", 34, Middle, 0, -50, 190, 44);

            Txt(panel.transform, "Pick", "YOUR PICTURE", 34, Top, 0, -412, 860, 44, Sky);
            var view = Box(panel.transform, "Faces", Top, 0, -516, 900, 156);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Box(view, "Content", new Vector2(0, .5f), 0, 0, 0, 156);
            content.pivot = new Vector2(0, .5f);
            var line = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            line.spacing = 14;
            line.padding = new RectOffset(8, 8, 0, 0);
            line.childAlignment = TextAnchor.MiddleLeft;
            line.childControlWidth = line.childControlHeight = line.childForceExpandWidth = line.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            var face = Avatar(content, "Face", Middle, 0, 0, 138, ring: Hex("4f6cc4"));
            var area = face.gameObject.AddComponent<Image>();
            area.color = new Color(0, 0, 0, 0);
            Press(area);
            // the one that is shown has a golden ring and a check mark
            var on = Img(face.transform, "On", "Frame/ProfileFrame01_Border", Middle, 0, -3, 146, 146 * 258 / 248f, Hex("ffd63a"));
            Img(on.transform, "Check", "UI_Etc/Toggle01_Check_Green", Middle, 48, -44, 58, 64);
            face.gameObject.SetActive(false);

            string[] names = { "RANK", "BEST RANK", "LEVEL", "WINS", "WIN RATE", "BEST STREAK" };
            string[] icons = { null, null, "Icon_ItemIcons/128/Icon_Star", "Icon_ItemIcons/128/Icon_Crown", "Icon_ItemIcons/128/Icon_Target", "Icon_ItemIcons/128/Icon_Energy_Yellow" };
            for (int i = 0; i < names.Length; i++)
            {
                var cell = Frame(panel.transform, "S" + i, Top, (i % 3 - 1) * 304, -712 - i / 3 * 184, 292, 172, Row);
                Img(cell.transform, "Icon", icons[i], Middle, -88, 4, i < 2 ? 116 : 84, i < 2 ? 116 : 84).preserveAspect = true;
                Txt(cell.transform, "Value", "0", 50, Middle, 48, 20, 180, 60);
                Txt(cell.transform, "Key", names[i], 26, Middle, 48, -34, 180, 34, Soft);
            }
            BigButton(panel.transform, "Done", "Green", Bottom, 0, 96, 420, 124, "DONE", 54);
            player.gameObject.SetActive(false);
        }

        /// <summary>All flags in a grid that scrolls, with a search box. MetaMenu fills it the first time it opens.</summary>
        static void MenuFlags(Transform flags)
        {
            var panel = Sheet(flags, 1480, "CHOOSE YOUR FLAG");
            CodeField(panel.transform, "Search", 0, 0, 900, 96);
            var search = (RectTransform)panel.transform.Find("Search");
            search.anchorMin = search.anchorMax = Top;
            search.anchoredPosition = new Vector2(0, -192);
            var field = search.GetComponent<TMP_InputField>();
            field.placeholder.GetComponent<TMP_Text>().text = "SEARCH A COUNTRY";
            field.characterLimit = 24;
            var view = Box(panel.transform, "View", Middle, 0, -112, 920, 1200);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Box(view, "Content", Top, 0, 0, 0, 0);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(214, 188);
            grid.spacing = new Vector2(12, 12);
            grid.padding = new RectOffset(0, 0, 8, 30);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;
            var cell = Img(content, "Cell", "Button/Button_Square06_Navy", Middle, 0, 0, 214, 188);
            Press(cell);
            FlagImg(cell.transform, "Picture", Middle, 0, 22, 132, 99);
            Img(cell.transform, "None", "Icon_PictoIcons/128/Pictoicon_Flag_0", Middle, 0, 22, 84, 84, Sky);
            var label = Txt(cell.transform, "Name", "", 26, Middle, 0, -58, 200, 36);
            label.enableAutoSizing = true;
            label.fontSizeMin = 16;
            label.fontSizeMax = 26;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var on = Img(cell.transform, "On", "Frame/CardFrame07_Focus", Middle, 0, 2, 246, 220);
            on.type = Image.Type.Sliced;
            cell.gameObject.SetActive(false);
            flags.gameObject.SetActive(false);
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
            Txt(row, "Trophies", "50", 42, Middle, -470, 0, 120, 54, Yellow, TextAlignmentOptions.Right);
            var dot = Img(row, "Dot", "Frame/BasicFrame_Circle77", Middle, -322, 0, 54, 54, Hex("0f1a55"));
            Img(dot.transform, "On", "Frame/BasicFrame_Circle77", Middle, 0, 0, 38, 38, Yellow);
            Img(row, "League", null, Middle, -322, 0, 148, 148).preserveAspect = true;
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
            Breathe(claim);
            Collected(cell.transform, 280, 6, 90);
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

            // ---- the season: its name, the time left and how far you are
            var banner = Img(page, "Banner", "Frame/CardFrame08_Single_Purple", Top, 0, -304, 1032, 256);
            var window = Img(banner.transform, "Window", "Frame/PanelFrame01_Round_Bg", Middle, 0, 4, 1012, 232);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var pink = Rays(window.transform, "Rays", Hex("d8408f"));
            pink.comic = true;
            pink.shift = new Vector2(-3.1f, 0);     // the light is behind the hero
            var hero = Img(banner.transform, "Hero", null, Middle, 372, 26, 284, 284);
            hero.preserveAspect = true;
            var pass = Img(banner.transform, "Ticket", PassTicket, Middle, 180, 40, 128, 110);
            pass.preserveAspect = true;
            pass.gameObject.AddComponent<UiFloat>();
            Txt(banner.transform, "Season", "SEASON 1", 40, Middle, -392, 88, 200, 50, Sky, Left);
            var clock = Plate(banner.transform, "Clock", Middle, -152, 88, 270, 48, Hex("1d0f45e8"), Hex("1d0f45e8"), 10, 0, 0, 10, 0);
            Txt(clock.transform, "Label", "29d 11h LEFT", 32, Middle, 0, 1, 250, 42, Sky);
            var title = Txt(banner.transform, "Title", "HEAT WAVE", 76, Middle, -190, 26, 600, 88, Yellow, Left);
            title.enableAutoSizing = true;
            title.fontSizeMin = 44;
            title.fontSizeMax = 76;
            Frame(banner.transform, "Band", Bottom, 0, 48, 1012, 80, Hex("1d0f45e8"));
            var bar = Bar(banner.transform, "Bar", Bottom, 40, 48, 820, 50, "Slider/Slider_Level01_Fill_Yellow", .3f);
            Txt(bar, "Count", "0 / 150 XP", 32, Middle, 0, 1, 500, 42);
            var badge = Img(banner.transform, "Tier", "Slider/Slider_Level01_Badge_Yellow", Bottom, -432, 54, 104, 116);
            Txt(badge.transform, "Number", "0", 56, Middle, 0, 5, 96, 68);

            // ---- the two columns, each with what is worth playing for
            const float headH = 300;
            var heads = Box(page, "Heads", Top, 0, -442 - headH * .5f, 1032, headH);
            var free = PassHead(heads, "Free", -345, 330, headH, "Blue", Hex("0b3a86c0"), "FREE");
            PrizeCard(free, "Prize", 0, 290, "NEW HERO, TIER 30");
            var paid = PassHead(heads, "Premium", 171, 690, headH, "Yellow", Hex("9a4a06b8"), "PREMIUM");
            Img(paid, "Ticket", PassTicket, Top, -168, -34, 74, 64).preserveAspect = true;
            Img(paid, "Lock", "IconMisc/Icon_ImageIcon_Lock01_s", Top, 148, -33, 36, 48);
            for (int i = 0; i < 3; i++) PrizeCard(paid, "P" + i, (i - 1) * 218, 208, PrizeNotes[i]);
            Shine(paid, "Frame/CardFrame06_Bg_Yellow", 10, .4f).every = 3.6f;

            const float rowHeight = 168, lastHeight = 268;
            var content = ScrollList(page, 442 + headH + 10, 236, 14, rowHeight, 0, out _);
            PassRow(content, "Row", rowHeight, 1f);
            PassRow(content, "Last", lastHeight, 1.5f);
            // the line ends at the last badge, and that row is higher
            var track = (RectTransform)content.Find("Track");
            track.offsetMin = new Vector2(track.offsetMin.x, 30 + lastHeight * .5f);

            var claim = Img(page, "Claim", "Button/Button01_225_Green", Bottom, -262, 122, 508, 166);
            Press(claim);
            Txt(claim.transform, "Label", "CLAIM ALL", 58, Middle, 0, 8, 480, 74);
            var buy = Img(page, "Premium", "Button/Button01_225_Yellow", Bottom, 262, 122, 508, 166);
            Press(buy);
            Img(buy.transform, "Ticket", PassTicket, Middle, -176, 8, 116, 100).preserveAspect = true;
            Txt(buy.transform, "Label", "GET\nPREMIUM", 48, Middle, 56, 8, 330, 120);
            Shine(buy.transform, "Button/Button01_225_Yellow", 12, .5f);
        }

        /// <summary>
        /// The top of a column of the pass: a frame with its name in the bar along the top, and light behind the pictures, like the
        /// cards in the shop.
        /// </summary>
        static Transform PassHead(Transform heads, string name, float x, float w, float h, string color, Color tray, string label)
        {
            const float thick = .62f;  // the frame's edge and its bar are drawn this much smaller in the picture
            var frame = Img(heads, name, "Frame/CardFrame06_Bg_" + color, Middle, x, 0, w, h);
            frame.type = Image.Type.Sliced;
            frame.preserveAspect = false;
            frame.pixelsPerUnitMultiplier = thick;
            // a quiet tray: the cards on it bring the colours
            Img(frame.transform, "Window", "Frame/PanelFrame01_Round_Bg", Middle, 0, -22, w - 18, h - 78, tray);
            Txt(frame.transform, "Label", label, 46, Top, 0, -32, w - 40, 56);
            return frame.transform;
        }

        /// <summary>The tier each of the three premium skins waits at (see PlayerProfile.PremiumTrack).</summary>
        static readonly string[] PrizeNotes = { "TIER 1", "TIER 15", "TIER 30" };

        /// <summary>A picture of a hero or a skin with its name and where it waits. MetaMenu.Pass fills it.</summary>
        static CardShape PrizeCard(Transform parent, string name, float x, float w, string note)
        {
            const float h = 208;
            // nearly all picture; the frame shows how rare it is
            var card = PictureCard(parent, name, Middle, x, -23, new PictureSize { w = w, h = h, k = .42f, feet = 34, fade = 104, above = 16, over = -2 });
            Press(card);
            // no certain skin: any one the player likes
            var any = Img(card.transform, "Any", PassTicket, Top, 0, -78, 164, 142);
            any.preserveAspect = true;
            any.transform.SetSiblingIndex(card.transform.Find("Fade").GetSiblingIndex());
            any.gameObject.SetActive(false);
            PictureText(card, "Name", "HERO", 36, 50);
            PictureText(card, "Note", note, 24, 23, Yellow);
            Img(card.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -26, -24, 56, 56).gameObject.SetActive(false);
            return card;
        }

        static void PassRow(Transform content, string name, float height, float grow)
        {
            var row = Box(content, name, Middle, 0, 0, 1032, height);
            PassCell(row, "Free", -290, false, height - 8, grow);
            PassCell(row, "Paid", 290, true, height - 8, grow);
            float size = grow > 1f ? 1.25f : 1f;
            var number = Img(row, "Badge", "Slider/Slider_Level01_Badge_Blue", Middle, 0, 0, 100 * size, 112 * size);
            Img(number.transform, "On", "Slider/Slider_Level01_Badge_Yellow", Middle, 0, 0, 100 * size, 112 * size);
            Txt(number.transform, "Number", "1", (int)(50 * size), Middle, 0, 5, 92 * size, 62 * size);
            row.gameObject.SetActive(false);
        }

        /// <summary>What the premium pass brings, all of it on one sheet.</summary>
        static void MenuOffer(Transform offer)
        {
            var panel = Sheet(offer, 1120, "PREMIUM PASS").transform;
            Txt(panel, "Lead", "THREE SKINS", 46, Top, 0, -170, 860, 56, Yellow);
            for (int i = 0; i < 3; i++)
            {
                var card = PrizeCard(panel, "P" + i, (i - 1) * 296, 280, PrizeNotes[i]);
                card.rectTransform.anchoredPosition = new Vector2(card.rectTransform.anchoredPosition.x, 226);
                card.transform.localScale = Vector3.one * 1.02f;
            }
            Txt(panel, "More", "AND ON TOP OF THE FREE REWARDS", 38, Middle, 0, 66, 860, 48, Sky);
            string[] what = { "UI_Etc/ResourceBar_Icon_Coin", "UI_Etc/ResourceBar_Icon_Gem_Purple", PackArt, "Icon_ItemIcons/128/Icon_Cards" };
            for (int i = 0; i < 4; i++)
            {
                var item = Frame(panel, "I" + i, Middle, (i - 1.5f) * 220, -58, 204, 176, Hex("0b1640"));
                Img(item.transform, "Icon", what[i], Middle, 0, 26, 104, 104).preserveAspect = true;
                Txt(item.transform, "Amount", "0", 46, Middle, 0, -56, 196, 56, Yellow);
            }
            var note = Txt(panel, "Note", "All season long, and for tiers already reached.", 34, Middle, 0, -206, 820, 90, Soft);
            note.textWrappingMode = TextWrappingModes.Normal;
            var buy = Img(panel, "Buy", "Button/Button01_225_Yellow", Bottom, 0, 150, 640, 176);
            Press(buy);
            Img(buy.transform, "Ticket", PassTicket, Middle, -226, 8, 122, 104).preserveAspect = true;
            Txt(buy.transform, "Label", "COMING SOON", 60, Middle, 56, 8, 440, 80);
            Shine(buy.transform, "Button/Button01_225_Yellow", 12, .5f);
        }

        static void PassCell(Transform row, string name, float x, bool premium, float height, float grow)
        {
            var cell = Img(row, name, premium ? "Button/Button01_175_Purple" : "Button/Button_Square06_Navy", Middle, x, 0, 440, height);
            Press(cell);
            cell.gameObject.AddComponent<CanvasGroup>();
            var ready = Img(cell.transform, "Ready", "Frame/CardFrame07_Focus", Middle, 0, 2, 474, height + 32);
            ready.type = Image.Type.Sliced;
            float icon = 112 * grow;
            bool last = grow > 1f;
            if (last)
            {
                // the end of the season: the prize stands in the light, like on its card
                var window = Img(cell.transform, "Window", "Frame/PanelFrame01_Round_Bg", Middle, 0, 5, 440 - 26, height - 34);
                window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                Rays(window.transform, "Rays", premium ? Hex("ff5a2a") : Hex("11b7d3")).comic = true;
            }
            // a light behind the rewards worth waiting for
            var good = Img(cell.transform, "Good", "Popup/Common_Popup_Glow", Middle, -112, 6, icon * 1.75f, icon * 1.6f, new Color(1, .86f, .4f, .55f));
            good.preserveAspect = false;
            Img(cell.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, -112, 6, icon, icon).preserveAspect = true;
            if (last)
            {
                // the words stand on a slanted plate that also covers the edge of the picture
                var side = Plate(cell.transform, "Side", Middle, 98, 5, 216, 150, premium ? Hex("5b1f9e") : Hex("1a3a8f"), premium ? Hex("35106b") : Hex("0f2260"), 24, 0, 0, 0, 0);
                side.outlineColor = premium ? Hex("35106b") : Hex("0f2260");
            }
            var amount = Txt(cell.transform, "Amount", "70", (int)(58 * Mathf.Min(grow, 1.2f)), Middle, last ? 110 : 76, 8, last ? 166 : 246, 78);
            amount.enableAutoSizing = true;
            amount.fontSizeMin = 30;
            amount.fontSizeMax = amount.fontSize;
            var kind = Txt(cell.transform, "Kind", "NEW HERO", last ? 34 : 30, Middle, last ? 110 : 76, 38, last ? 172 : 176, 44, Yellow); // ends before the lock in the corner
            kind.enableAutoSizing = true;
            kind.fontSizeMin = 18;
            kind.fontSizeMax = kind.fontSize;
            var claim = Img(cell.transform, "Claim", "Button/Button01_175_Green", Bottom, 0, 6, 190, 58);
            Txt(claim.transform, "Label", "CLAIM", 32, Middle, 0, 3, 180, 42);
            Breathe(claim);
            Collected(cell.transform, 150, 6, 100);
            Img(cell.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_s", TopRight, -34, -36, 38, 50);
        }

        /// <summary>A CLAIM label that breathes, so the eye finds it in the list.</summary>
        static void Breathe(Image claim)
        {
            var alive = claim.gameObject.AddComponent<UiAlive>();
            alive.breathe = .07f;
            alive.shakeDegrees = 0;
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
                Avatar(p, "Face", Middle, 0, 10, 136, i == 0 ? Color.white : new Color(.6f, .68f, .9f));
                Img(p, "Plus", "UI_Etc/ResourceBar_Btn_Icon_Add", Middle, 0, 8, 48, 48, Soft);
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
            Img(panel.transform, "Glow", "Popup/Common_Popup_Glow", Top, 0, -60, 760, 300, new Color(1, 1, 1, .28f)).preserveAspect = false;
            Txt(panel.transform, "Title", "TITLE", 76, Top, 0, -86, 780, 90, Yellow);
            var body = Txt(panel.transform, "Body", "", 40, Middle, 0, 10, 760, 400);
            body.lineSpacing = 18;
            BigButton(panel.transform, "Ok", "Green", Bottom, 0, 100, 420, 130, "OK", 52);
        }
    }
}
