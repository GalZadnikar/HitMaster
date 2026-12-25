using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The screens around and during a match, in the same GUI Pro style as the main menu:
    // loading + countdown (two versions), hero pick after a K.O., quick chat, and the result.
    internal static partial class ProLobby
    {
        const string StageArt = "Assets/_Project/Art/Breakwater/StageCards/";

        [MenuItem("HitMaster/Build Match Screens (GUI Pro)")]
        public static void BuildMatchScreens()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !match)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to build the match screens.");
                return;
            }
            BuildResult(match.victory);
            BuildKnockout(match, match.respawnPicker);
            BuildIntro(match);
            BuildBanner(match);
            BuildShade(match);
            var chat = Object.FindFirstObjectByType<EmoteChatView>(FindObjectsInactive.Include);
            if (chat) BuildChat(chat);
            BuildFly(match);
            EdgePictures();
            EditorUtility.SetDirty(match);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        /// <summary>The face of an opponent who is beside the picture (closer 2v2 cameras, see EdgeFaces).</summary>
        [MenuItem("HitMaster/Art/Pictures for the closer 2v2 camera")]
        static void EdgePictures()
        {
            foreach (var camera in Object.FindObjectsByType<CameraShake>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                camera.edgeArrow = Spr("IconMisc/Icon_PictoIcon_Next01");
                camera.edgeField = Spr("Frame/ProfileFrame01_Inner_Blue");
                camera.edgeRing = Spr("Frame/ProfileFrame01_Border");
                EditorUtility.SetDirty(camera);
                EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
            }
        }

        /// <summary>The dark shade behind the bars at the top goes on to the real edge of the screen, behind a camera cutout.</summary>
        static void BuildShade(MatchManager match)
        {
            var shade = match.hudRoot.transform.Find("Shade");
            if (shade && !shade.GetComponent<UiBleedTop>()) shade.gameObject.AddComponent<UiBleedTop>();
        }

        static void Clear(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old) Object.DestroyImmediate(old.gameObject);
        }

        /// <summary>A full screen with a page inside the safe area that shrinks on short screens.</summary>
        static RectTransform SafePage(Transform root, float needed)
        {
            var safe = Stretch(root, "Safe");
            safe.gameObject.AddComponent<SafeArea>();
            var page = Stretch(safe, "Page");
            page.gameObject.AddComponent<UiFit>().needed = needed;
            return page;
        }

        /// <summary>The picture between the two teams goes from edge to edge, also on tablets.</summary>
        internal static void WideBand(RectTransform band, RectTransform window, RectTransform picture, params RectTransform[] lines)
        {
            void Across(RectTransform r, float more = 0)
            {
                r.anchorMin = new Vector2(0, .5f);
                r.anchorMax = new Vector2(1, .5f);
                r.sizeDelta = new Vector2(more, r.sizeDelta.y);
            }
            Across(band, 40);   // a little over the edge
            Across(window);
            foreach (var line in lines) Across(line);
            var cover = picture.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectRatio = 1120f / 436;
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }

        static HeroBackdrop Rays(Transform parent, string name, Color color)
        {
            var rays = Stretch(parent, name).gameObject.AddComponent<HeroBackdrop>();
            rays.color = color;
            rays.raycastTarget = false;
            return rays;
        }

        /// <summary>A picture that is cut by the window at the sides and below, with its head over the window's top edge.</summary>
        static HeroPop PopOut(Transform card, RectTransform window, float above)
        {
            var mask = Img(card, "Pop", "Frame/PanelFrame01_Round_Bg", Middle, 0, 0, 0, 0);
            var r = mask.rectTransform;
            r.anchorMin = window.anchorMin;
            r.anchorMax = window.anchorMax;
            r.offsetMin = window.offsetMin;
            r.offsetMax = window.offsetMax + Vector2.up * (above + 110);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var face = Img(mask.transform, "Face", null, Bottom, 0, 0, 100, 100);
            face.rectTransform.pivot = new Vector2(.5f, 0);
            face.preserveAspect = true;
            var pop = mask.gameObject.AddComponent<HeroPop>();
            pop.window = window;
            pop.above = above;
            return pop;
        }

        /// <summary>The window of a hero card ("Art" with "Rays") and the hero standing in it ("Pop" with "Face").</summary>
        static Transform HeroWindow(Transform card, Vector2 anchor, float x, float y, float w, float h, float above)
        {
            var art = Img(card, "Art", "Frame/PanelFrame01_Round_Bg", anchor, x, y, w, h);
            art.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Rays(art.transform, "Rays", HeroBackdrop.ColorOf(0)).comic = true;
            PopOut(card, art.rectTransform, above);
            return art.transform;
        }

        // ------------------------------------------------------------------ result

        static void BuildResult(VictoryScreen screen)
        {
            Clear(screen.transform, "Panel");
            var panel = Stretch(screen.transform, "Panel");
            var view = panel.gameObject.AddComponent<ResultView>();
            view.coinIcon = Spr("UI_Etc/ResourceBar_Icon_Coin");
            view.gemIcon = Spr("UI_Etc/ResourceBar_Icon_Gem_Purple");
            view.packIcon = Spr(PackArt);
            view.cardIcon = Spr("Icon_ItemIcons/128/Icon_Cards");
            AsSprite(WarpStar);
            view.starIcon = Spr(WarpStar);
            Rays(panel, "Back", Hex("2168ff")).raycastTarget = true;
            var page = SafePage(panel, 1880);

            // ---- title
            var title = Box(page, "Title", Top, 0, -132, 900, 210);
            Img(title, "Win", "Label/Title_Flag01_Blue", Middle, 0, 0, 900, 214).type = Image.Type.Simple;
            Img(title, "Lose", "Label/Title_Flag01_Red", Middle, 0, 0, 900, 214).type = Image.Type.Simple;
            Txt(title, "Text", "VICTORY!", 124, Middle, 0, 18, 860, 150, Yellow);

            // ---- the heroes, the score between them
            foreach (string name in new[] { "Me0", "Me1", "Foe0", "Foe1" })
            {
                bool mine = name[0] == 'M';
                // nearly all picture; the frame shows the team
                var card = PictureCard(page, name, Top, 0, -462, new PictureSize { w = 392, h = 400, k = .62f, feet = 52, fade = 168, above = 38, over = 14 }, mine ? CardInk.Mine : CardInk.Theirs);
                PictureText(card, "Name", "HERO", 56, 78);
                PictureText(card, "Who", "YOU", 32, 38, Yellow);
                // on the corner, so the head has the top edge to itself
                Img(card.transform, "Crown", "Icon_ItemIcons/128/Icon_Crown", TopLeft, 38, -8, 108, 108).rectTransform.localEulerAngles = new Vector3(0, 0, 16);
            }
            var score = Plate(page, "Score", Top, 0, -462, 176, 104, Hex("0a0f26"), Hex("0a0f26"), 14, 14, 0, 0, 6);
            Txt(score.transform, "Mine", "2", 82, Middle, -46, 2, 80, 96, Sky);
            Txt(score.transform, "Dash", ":", 62, Middle, 0, 6, 30, 80);
            Txt(score.transform, "Theirs", "1", 82, Middle, 46, 2, 80, 96, Hex("ff8a78"));

            // ---- rank: what this match gave or took, right under the result
            var rank = Plate(page, "Rank", Top, 0, -782, 1032, 190, Hex("27429f"), Hex("142566"), 0, 0, 8, 8, 6);
            var ranked = Stretch(rank.transform, "Ranked");
            Img(ranked, "Badge", null, Middle, -408, 4, 240, 240).preserveAspect = true;
            Txt(ranked, "Name", "BRONZE", 50, Middle, -140, 46, 280, 60, Color.white, Left);
            Img(ranked, "Cup", "IconMisc/Icon_ImageIcon_Trophy_m", Middle, 60, 46, 70, 60);
            Txt(ranked, "Trophies", "0", 60, Middle, 190, 46, 180, 72, Yellow, Left);
            var bar = Bar(ranked, "Bar", Middle, -26, -42, 510, 58, "Slider/Slider_Level01_Fill_Yellow", .4f);
            Txt(bar, "Count", "30 / 50", 34, Middle, -14, 1, 440, 44);
            var reward = Img(ranked, "Reward", "Frame/BasicFrame_Round20", Middle, 240, -38, 100, 94, Hex("0a1440"));
            var gold = Img(reward.transform, "Gold", "Frame/CardFrame07_Focus", Middle, 0, 0, 130, 124);
            gold.type = Image.Type.Sliced;
            gold.preserveAspect = false;
            Img(reward.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, 0, 11, 60, 60).preserveAspect = true;
            Txt(reward.transform, "Amount", "50", 28, Middle, 0, -29, 96, 34);
            Txt(ranked, "Delta", "+30", 104, Middle, 402, 8, 220, 120);
            // hangs off the lower edge, clear of the reward's amount
            var got = Img(ranked, "Got", "Button/Button01_175_Green", Middle, 240, -112, 236, 50);
            Txt(got.transform, "Label", "NEW REWARD!", 30, Middle, 0, 3, 220, 38);
            Txt(rank.transform, "Friendly", "FRIENDLY MATCH: NO RANK POINTS", 40, Middle, 0, 0, 960, 50, Soft);

            // ---- the match in numbers: yours on the left, theirs on the right, one full row each
            var stats = Frame(page, "Stats", Top, 0, -1138, 1032, 460, Navy);
            string[] rows = { "DAMAGE", "HITS", "ACCURACY", "BOOSTERS", "DENIED", "TRAPS HIT" };
            string[] icons = { "Icon_Sword", "Icon_Target", "Icon_Star", "Icon_Booster", "Icon_Shield", "Icon_Energy_Yellow" };
            for (int i = 0; i < rows.Length; i++)
            {
                var row = Frame(stats.transform, "R" + i, Top, 0, -46 - i * 74, 1000, 67, i % 2 == 0 ? Row : Hex("0f1d4af0"));
                Txt(row.transform, "Mine", "0", 48, Middle, -400, 0, 180, 58);
                Img(row.transform, "Icon", "Icon_ItemIcons/128/" + icons[i], Middle, -150, 0, 58, 58);
                Txt(row.transform, "Key", rows[i], 34, Middle, 30, 0, 280, 44, Soft);
                Txt(row.transform, "Theirs", "0", 48, Middle, 400, 0, 180, 58);
            }
            rank.rectTransform.SetAsLastSibling(); // its "new reward" tag hangs over the numbers

            // ---- earned
            var earned = Box(page, "Earned", Top, 0, -1436, 1032, 112);
            string[] keys = { "Coins", "Xp", "Pack" };
            string[] pictures = { "UI_Etc/ResourceBar_Icon_Coin", "Icon_ItemIcons/128/Icon_Star", PackArt };
            for (int i = 0; i < 3; i++)
            {
                var cell = Frame(earned, keys[i], Middle, (i - 1) * 348, 0, 336, 112, Navy);
                Img(cell.transform, "Icon", pictures[i], Middle, -92, 0, i == 2 ? 104 : 86, i == 2 ? 104 : 86).preserveAspect = true;
                Txt(cell.transform, "Count", "+20", 56, Middle, 52, 0, 200, 68, i == 0 ? Yellow : Color.white);
            }
            // the daily win and quests this match finished, one plate each
            var bonus = Box(page, "Bonus", Top, 0, -1558, 1032, 96);
            for (int i = 0; i < 4; i++)
            {
                var line = Plate(bonus, "B" + i, Middle, 0, 0, 330, 90, Hex("33b765"), Hex("1b8a4b"), 0, 0, 8, 8, 5);
                Txt(line.transform, "Name", "DAILY GOAL", 27, Middle, 34, 21, 240, 34);
                Txt(line.transform, "Amount", "+40", 42, Middle, 34, -16, 240, 50, Yellow);
                Img(line.transform, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, -116, 0, 78, 78).preserveAspect = true;
            }

            Streak(page, Top, 440, -146, 158);
            Txt(page, "Hurry", "TAP TO SKIP", 34, Bottom, 0, 120, 600, 46, Soft);

            // ---- the same two places as INVITE and PLAY on the home screen
            var menu = Img(page, "Menu", "Button/Button01_175_Blue", Bottom, -342, 138, 348, 190);
            var home = Press(menu);
            Img(menu.transform, "Icon", "IconMisc/Icon_PictoIcon_Home", Middle, 0, 34, 84, 84).preserveAspect = true;
            Txt(menu.transform, "Label", "HOME", 50, Middle, 0, -48, 320, 60);
            var again = Img(page, "Again", "Button/Button01_225_Yellow", Bottom, 184, 138, 664, 190);
            var repeat = Press(again);
            Txt(again.transform, "Label", "PLAY AGAIN", 88, Middle, 0, 9, 640, 110);
            Shine(again.transform, "Button/Button01_225_Yellow", 13, .6f);
            // over everything while the rewards come in: a tap jumps to the end
            var skip = Stretch(panel, "Skip").gameObject.AddComponent<Image>();
            skip.color = new Color(0, 0, 0, 0);
            skip.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            // ---- a new league: a moment of its own, over everything
            var promo = Stretch(panel, "Promo");
            Rays(promo, "Rays", Hex("33509c")).raycastTarget = true;
            var stop = promo.Find("Rays").gameObject.AddComponent<Button>();
            stop.transition = Selectable.Transition.None;
            var glow = Img(promo, "Glow", "Popup/Common_Popup_Glow", Middle, 0, 120, 1200, 1200, new Color(1f, .95f, .7f, .55f));
            glow.preserveAspect = true;
            Img(promo, "Badge", null, Middle, 0, 120, 760, 760).preserveAspect = true;
            Txt(promo, "Title", "RANK UP!", 130, Middle, 0, 620, 1000, 150, Yellow);
            Txt(promo, "Name", "SILVER", 150, Middle, 0, -330, 1000, 170);
            Txt(promo, "Hint", "A new reward waits on your rank road", 40, Middle, 0, -460, 1000, 54, Soft);
            Txt(promo, "Tap", "TAP TO CONTINUE", 44, Bottom, 0, 200, 900, 60);
            promo.gameObject.SetActive(false);
            AddPressFeel(panel);

            screen.root = panel.gameObject;
            screen.view = view;
            screen.playAgain = repeat;
            screen.menu = home;
            screen.rank = null;
            screen.rewards = null;
            screen.title = screen.score = screen.playerName = screen.enemyName = screen.rewardCoins = screen.rewardXp = screen.rewardPack = null;
            screen.playerPortrait = screen.enemyPortrait = screen.crest = null;
            screen.playerValues = screen.enemyValues = new Text[0];
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(screen);
        }

        // ------------------------------------------------------------------ hero pick after a K.O.

        [MenuItem("HitMaster/Refresh K.O. Screen (hero pick)")]
        public static void RefreshKnockout()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !match)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to refresh the hero pick after a K.O.");
                return;
            }
            BuildKnockout(match, match.respawnPicker);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void BuildKnockout(MatchManager match, RespawnPicker picker)
        {
            Clear(picker.transform, "Panel");
            var panel = Stretch(picker.transform, "Panel");
            var view = panel.gameObject.AddComponent<KnockoutView>();
            view.match = match;
            var shade = Stretch(panel, "Shade").gameObject.AddComponent<Image>();
            shade.color = new Color(.02f, .04f, .16f, .45f);
            var page = SafePage(panel, 1500);

            // the panel grows out of the bottom edge; the arena stays visible above it (its height: MatchManager.Lifted)
            var sheet = Plate(page, "Sheet", Bottom, 0, 535, 1200, 1130, Hex("1d3aa8"), Hex("0c1a58"), 26, 26, 0, 0, 7);
            sheet.raycastTarget = true;
            var under = Plate(sheet.transform, "Under", Bottom, 0, -150, 1200, 320, Hex("0c1a58"), Hex("0c1a58"), 0, 0, 0, 0, 0);
            under.rectTransform.SetAsFirstSibling();
            Txt(sheet.transform, "Title", "PICK YOUR HERO", 60, Top, 0, -134, 1000, 72);
            Txt(sheet.transform, "Text", "", 32, Top, 0, -196, 1000, 42);

            var clock = Box(sheet.transform, "Clock", Top, 0, 0, 200, 200);
            Img(clock, "Back", "Frame/BasicFrame_Circle77", Middle, 0, 0, 196, 196, Hex("0a0f26"));
            var ring = Img(clock, "Ring", "Frame/BasicFrame_Circle77", Middle, 0, 0, 176, 176, Yellow);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            Img(clock, "Core", "Frame/BasicFrame_Circle77", Middle, 0, 0, 144, 144, Hex("1b3dba"));
            Txt(clock, "Number", "5", 104, Middle, 0, 3, 150, 130);

            var frame = Box(sheet.transform, "View", Bottom, 0, 542, 1036, 648);
            frame.gameObject.AddComponent<RectMask2D>();
            var hit = frame.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Box(frame, "Content", new Vector2(0, .5f), 0, 0, 0, 724);
            content.pivot = new Vector2(0, .5f);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(330, 322);
            grid.spacing = new Vector2(14, 42);      // room for the heads
            grid.padding = new RectOffset(9, 9, 34, 12);
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            grid.constraintCount = 2;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = frame.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = frame;
            scroll.vertical = false;

            // nearly all picture: five seconds are enough to find a face, not to read
            var card = PictureCard(content, "Card", Middle, 0, 0, new PictureSize { w = 330, h = 322, k = .56f, feet = 34, fade = 128, above = 28, over = 2 }, focus: true);
            Press(card);
            PictureText(card, "Name", "HERO", 48, 46);
            PowerPill(card.transform, TopLeft, 82, -222, 122, 44, 33);
            Img(card.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -38, -36, 80, 80);
            card.gameObject.SetActive(false);

            // a tap on a hero only picks him, this brings the player back
            var go = Box(sheet.transform, "Ready", Bottom, 0, 126, 600, 122);
            BigButton(go, "Key", "Green", Middle, 0, 0, 600, 122, "READY", 64);
            AddPressFeel(panel);

            picker.root = panel.gameObject;
            picker.view = view;
            picker.countdown = picker.description = null;
            picker.progress = null;
            picker.cards = new Button[0];
            picker.selections = new GameObject[0];
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(picker);
        }

        // ------------------------------------------------------------------ quick chat

        static void BuildChat(EmoteChatView view)
        {
            var root = view.transform;
            foreach (string name in new[] { "Bubbles", "OpenButton", "Panel" }) Clear(root, name);

            // ---- what floats over the fighters
            var bubbles = Stretch(root, "Bubbles");
            var bubble = Box(bubbles, "BubbleTemplate", Middle, 0, 0, 320, 124);
            var tail = Img(bubble, "Arrow", "Frame/BubbleFrame01_White_Arrow", Bottom, 0, 2, 26, 60);
            tail.rectTransform.localEulerAngles = new Vector3(0, 0, 90);
            tail.preserveAspect = false;
            var back = Img(bubble, "Back", "Frame/BubbleFrame01_White_Bg", Middle, 0, 4, 320, 116);
            var icon = Img(bubble, "Icon", null, Middle, 0, 6, 110, 110);
            icon.preserveAspect = true;
            var words = Txt(bubble, "Label", "", 46, Middle, 0, 10, 290, 84);
            words.enableAutoSizing = true;
            words.fontSizeMin = 22;
            words.fontSizeMax = 46;
            var b = bubble.gameObject.AddComponent<EmoteBubble>();
            b.background = back;
            b.arrow = tail;
            b.icon = icon;
            b.text = words;
            b.animated = SheetPlayer(bubble, 0, 0, EmoteSize);     // (200 until 25 Dec 2026: the user wanted it a bit smaller)
            b.mineColor = Hex("2f86ff");
            b.othersColor = Hex("ff5757");
            bubble.gameObject.SetActive(false);

            // ---- the button at the side
            var open = Img(root, "OpenButton", null, new Vector2(0, .5f), 95, -150, 130, 130);
            var opener = Press(open);
            LeagueStyle.ChatOpenButton(open);
            var group = open.gameObject.AddComponent<CanvasGroup>();

            // ---- the panel
            var panel = Frame(root, "Panel", Bottom, 0, 810, 1032, 760, Hex("0c1a4af5"));
            panel.raycastTarget = true;
            Img(panel.transform, "Chat", "IconMisc/Icon_ImageIcon_Chat", Top, -440, -68, 84, 78);
            Txt(panel.transform, "Title", "QUICK CHAT", 60, Top, -188, -66, 400, 74, Color.white, Left);
            var mute = Img(panel.transform, "MuteButton", "Button/Button01_175_Blue", Top, 326, -66, 104, 92);
            var muter = Press(mute);
            var on = Img(mute.transform, "On", "IconMisc/Icon_PictoIcon_Sound_on", Middle, 0, 5, 56, 52);
            var off = Img(mute.transform, "Off", "IconMisc/Icon_PictoIcon_Sound_off", Middle, 0, 5, 60, 54);
            var close = Img(panel.transform, "CloseButton", "Button/Button01_175_Red", Top, 444, -66, 100, 92);
            var closer = Press(close);
            Img(close.transform, "Icon", "IconMisc/Icon_PictoIcon_Close", Middle, 0, 5, 42, 42);

            var emotes = ChatGrid(panel.transform, "Emotes", -126, 5, 188, 158);
            var emote = Img(emotes, "EmoteButtonTemplate", "Button/Button_Square06_Navy", Middle, 0, 0, 188, 158);
            var emoteButton = Press(emote);
            var caption = Txt(emote.transform, "Label", "", 34, Middle, 0, 4, 170, 60);
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 20;
            caption.fontSizeMax = 34;
            Img(emote.transform, "Icon", null, Middle, 0, 6, 120, 120).preserveAspect = true;
            SheetPlayer(emote.transform, 0, 6, 132);
            emote.gameObject.SetActive(false);

            var phrases = ChatGrid(panel.transform, "Phrases", -486, 3, 322, 112);
            var phrase = Img(phrases, "PhraseButtonTemplate", "Button/Button01_175_Sky", Middle, 0, 0, 322, 112);
            var phraseButton = Press(phrase);
            var line = Txt(phrase.transform, "Label", "", 40, Middle, 0, 6, 296, 70);
            line.enableAutoSizing = true;
            line.fontSizeMin = 24;
            line.fontSizeMax = 40;
            phrase.gameObject.SetActive(false);
            AddPressFeel(root);

            view.openButton = opener;
            view.openGroup = group;
            view.panel = panel.gameObject;
            view.emoteGrid = emotes;
            view.phraseGrid = phrases;
            view.emoteButtonTemplate = emoteButton;
            view.phraseButtonTemplate = phraseButton;
            view.muteButton = muter;
            view.muteLabel = null;
            view.soundOn = on.gameObject;
            view.soundOff = off.gameObject;
            view.closeButton = closer;
            view.bubbleLayer = bubbles;
            view.bubbleTemplate = b;
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(view);
        }

        static RectTransform ChatGrid(Transform panel, string name, float y, int columns, float w, float h)
        {
            const float gap = 14;
            var box = Box(panel, name, Top, 0, y, columns * w + (columns - 1) * gap, h * 2 + gap);
            box.pivot = new Vector2(.5f, 1);
            var grid = box.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(w, h);
            grid.spacing = new Vector2(gap, gap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperCenter;
            return box;
        }

        /// <summary>How big an emote is over the head of whoever sent it.</summary>
        const float EmoteSize = 170;

        static EmoteSheetPlayer SheetPlayer(Transform parent, float x, float y, float size)
        {
            var box = Box(parent, "Anim", Middle, x, y, size, size);
            var image = box.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            var player = box.gameObject.AddComponent<EmoteSheetPlayer>();
            var so = new SerializedObject(player);
            var field = so.FindProperty("image");
            if (field != null) field.objectReferenceValue = image;
            so.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        // ------------------------------------------------------------------ FIGHT!, K.O.!

        static void BuildBanner(MatchManager match)
        {
            var hud = match.hudRoot.transform;
            Clear(hud, "Banner");
            var old = match.bannerText.rectTransform;
            var banner = Txt(hud, "Banner", "FIGHT!", 210, old.anchorMin, old.anchoredPosition.x, old.anchoredPosition.y, 1060, 300);
            banner.enableAutoSizing = true;
            banner.fontSizeMin = 100;
            banner.fontSizeMax = 210;
            // in front of the bars over the fighters
            var bars = hud.Find("HealthBars");
            int front = bars ? bars.GetSiblingIndex() + 1 : match.bannerText.transform.GetSiblingIndex() + 1;
            banner.transform.SetSiblingIndex(front);
            banner.gameObject.SetActive(false);
            match.bannerText.gameObject.SetActive(false);
            match.banner = banner;

            // what a K.O. means, right under it
            Clear(hud, "Notice");
            var notice = Txt(hud, "Notice", "ONE MORE K.O. TO WIN", 62, old.anchorMin, old.anchoredPosition.x, old.anchoredPosition.y - 138, 800, 80);
            notice.enableAutoSizing = true;
            notice.fontSizeMin = 40;
            notice.fontSizeMax = 62;
            notice.transform.SetSiblingIndex(banner.transform.GetSiblingIndex() + 1);
            notice.gameObject.SetActive(false);
            match.notice = notice;

            // 2v2: the word beside the respawns (the round lamps under the bars), on their outer side
            TMP_Text Lives(string name, float x, TextAlignmentOptions align)
            {
                Clear(hud, name);
                var word = Txt(hud, name, "RESPAWNS", 28, Top, x, -142, 170, 40, Color.white, align);
                word.gameObject.SetActive(false);
                return word;
            }
            match.playerLives = Lives("Lives_Player", -283, TextAlignmentOptions.Right);
            match.enemyLives = Lives("Lives_Enemy", 283, Left);

            // ---- over a fallen fighter: a clock until they are back
            Clear(hud, "Returns");
            var returns = Stretch(hud, "Returns");
            returns.SetSiblingIndex(banner.transform.GetSiblingIndex());
            var tags = returns.gameObject.AddComponent<ReturnTags>();
            tags.match = match;
            var tag = Box(returns, "Tag", Middle, 0, 0, 344, 104);
            Plate(tag, "Plate", Middle, 26, 0, 292, 84, Hex("16224f"), Hex("0a0f26"), 0, 0, 10, 10, 5);
            var clock = Box(tag, "Clock", Middle, -120, 0, 104, 104);
            Img(clock, "Back", "Frame/BasicFrame_Circle77", Middle, 0, 0, 104, 104, Hex("0a0f26"));
            var ring = Img(clock, "Ring", "Frame/BasicFrame_Circle77", Middle, 0, 0, 92, 92, Yellow);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            Img(clock, "Core", "Frame/BasicFrame_Circle77", Middle, 0, 0, 72, 72, Hex("16224f"));
            Txt(clock, "Number", "5", 54, Middle, 0, 2, 90, 68);
            Txt(tag, "Name", "CHOPPER", 40, Middle, 52, 18, 210, 48);
            Txt(tag, "Note", "IS COMING BACK", 26, Middle, 52, -20, 210, 34, Yellow);
            tag.gameObject.SetActive(false);

            // ---- the spot on the ground under boxes and heroes that fall from the sky
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (feel)
            {
                feel.dropShadow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Breakwater/Contact.mat");
                var team = match.player.transform.Find("TeamRing");
                if (team) feel.dropRing = team.GetComponent<Renderer>().sharedMaterial;
                EditorUtility.SetDirty(feel);
            }
        }

        // ------------------------------------------------------------------ loading and countdown

        static void BuildIntro(MatchManager match)
        {
            var canvas = match.victory.transform.parent;
            Clear(canvas, "MatchIntro");
            var root = Stretch(canvas, "MatchIntro");
            root.SetAsLastSibling(); // it closes over the menu and the result too
            var intro = root.gameObject.AddComponent<MatchIntro>();
            intro.match = match;
            intro.net = Object.FindFirstObjectByType<NetSession>(FindObjectsInactive.Include);
            intro.stages = Object.FindFirstObjectByType<StageSelector>(FindObjectsInactive.Include);
            foreach (var stage in intro.stages.stages)
                stage.preview = AssetDatabase.LoadAssetAtPath<Sprite>(StageArt + stage.title + ".png");
            EditorUtility.SetDirty(intro.stages);

            // a camera for version B: like the match camera, without its shake and follow
            var shake = Object.FindFirstObjectByType<CameraShake>(FindObjectsInactive.Include);
            intro.matchCamera = shake.transform;
            Clear(shake.transform.parent, "CM_Intro");
            var source = Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include).championSelect.previewCamera;
            var cam = Object.Instantiate(source, shake.transform.parent);
            cam.name = "CM_Intro";
            cam.transform.SetPositionAndRotation(shake.transform.position, shake.transform.rotation);
            cam.SetActive(false);
            intro.introCamera = cam;

            // ---- A and C: versus cards
            var cards = Stretch(root, "Cards");
            foreach (bool mine in new[] { false, true })
            {
                var half = Stretch(cards, mine ? "Mine" : "Theirs");
                half.anchorMin = new Vector2(0, mine ? 0 : .5f);
                half.anchorMax = new Vector2(1, mine ? .5f : 1);
                half.offsetMin = half.offsetMax = Vector2.zero;
                Rays(half, "Back", mine ? Hex("1f6bff") : Hex("e8323f")).raycastTarget = true;
                // the row sits in the middle of what is left of the half beside the picture
                Box(half, "Row", Middle, 0, mine ? -124 : 82, 1040, 620);
            }
            var stageBand = Box(cards, "Stage", Middle, 0, 0, 1120, 400);
            var window = Img(stageBand, "Window", "Frame/BasicFrame_Square", Middle, 0, 0, 1120, 384, Hex("0a0f26"));
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var picture = Img(window.transform, "Picture", null, Middle, 0, 10, 1120, 436);
            picture.preserveAspect = false;
            var lineTop = Img(stageBand, "Line top", "Frame/BasicFrame_Square", Middle, 0, 196, 1120, 10, Hex("0a0f26"));
            var lineLow = Img(stageBand, "Line low", "Frame/BasicFrame_Square", Middle, 0, -196, 1120, 10, Hex("0a0f26"));
            WideBand(stageBand, window.rectTransform, picture.rectTransform, lineTop.rectTransform, lineLow.rectTransform);
            var plate = Plate(stageBand, "Plate", Middle, 0, -180, 720, 96, Hex("0a0f26"), Hex("16224f"), 20, 20, -4, -4, 6);
            Txt(stageBand, "Name", "BREAKWATER", 66, Middle, 0, -180, 700, 80, Yellow);
            var pill = Plate(stageBand, "Pill", Middle, 0, 190, 640, 56, Hex("0a0f26"), Hex("0a0f26"), -4, -4, 14, 14, 5);
            Txt(stageBand, "Mode", "QUICK DUEL", 32, Middle, 0, 190, 620, 42);
            var versus = Txt(cards, "Vs", "VS", 210, Middle, 0, 26, 500, 240, Yellow);
            versus.rectTransform.localEulerAngles = new Vector3(0, 0, 5);

            // the same card as on the heroes page; its frame shows the team, the blade the rarity and the hero, the name is the player's
            var card = HeroCard(cards, "Card", Middle, 0, 0, new CardSize { w = 440, h = 620, left = 268, k = .62f, blade = 46, above = 40, over = 18 }, CardInk.Mine);
            BladeNote(card, "Hero", "HERO", 190);
            CardName(card, 56, 296, 38);
            // rank and power side by side: what you are up against
            var info = Box(card.transform, "Info", Bottom, 0, 128, 392, 80);
            var level = Frame(info, "Rank", Middle, -99, 0, 194, 80, Hex("0a1440d8"));
            Img(level.transform, "Badge", null, Middle, -54, 2, 100, 100).preserveAspect = true;
            Txt(level.transform, "Number", "0", 42, Middle, 40, 0, 104, 54, Yellow);
            var power = Frame(info, "Power", Middle, 99, 0, 194, 80, Hex("2b1a5ce6"));
            Img(power.transform, "Icon", "Icon_ItemIcons/128/Icon_Energy_Yellow", Middle, -56, 0, 72, 72);
            Txt(power.transform, "Number", "100", 42, Middle, 34, 0, 110, 54);
            var load = Bar(card.transform, "Load", Bottom, -12, 55, 0, 48, "Slider/Slider_Level01_Fill_White", 0f);
            load.anchorMin = new Vector2(0, 0);
            load.anchorMax = new Vector2(1, 0);
            load.sizeDelta = new Vector2(-84, 48);
            Txt(load, "Count", "0%", 34, Middle, 0, 1, 260, 44);
            var bot = Plate(card.transform, "Bot", new Vector2(1, 0), -76, 352, 84, 42, Hex("0a0f26"), Hex("0a0f26"), 6, 0, 0, 6, 0);
            Txt(bot.transform, "Label", "BOT", 26, Middle, 0, 0, 80, 34, Soft);
            FlagImg(card.transform, "Flag", new Vector2(1, 0), -70, 222, 84, 63);     // beside the name; the picture stays free
            card.gameObject.SetActive(false);
            cards.gameObject.SetActive(false);

            // ---- B and C: heroes drop in
            var curtain = Stretch(root, "Curtain").gameObject.AddComponent<Image>();
            curtain.color = Hex("0d1752");
            var drop = Stretch(root, "Drop");
            var tags = Stretch(drop, "Tags");
            var safe = Stretch(drop, "Safe");
            safe.gameObject.AddComponent<SafeArea>();
            var title = Plate(safe, "Title", Top, 0, -124, 820, 176, Hex("2f63ee"), Hex("1735a8"), 0, 0, 34, 34, 7);
            Txt(title.transform, "Name", "BREAKWATER", 92, Middle, 0, 24, 780, 110, Yellow);
            Txt(title.transform, "Mode", "QUICK DUEL", 34, Middle, 0, -54, 780, 44);
            var tag = Plate(drop, "Tag", Middle, 0, 0, 264, 104, Hex("2a73ff"), Hex("143dc0"), 0, 0, 8, 8, 5);
            Wide(Txt(tag.transform, "Name", "PLAYER", 38, Middle, 0, 20, 0, 46), 10, 20);
            // the rank stands out at the left end, the name takes the rest
            var word = (RectTransform)tag.transform.Find("Name");
            word.offsetMin = new Vector2(62, word.offsetMin.y);
            Img(tag.transform, "Badge", null, new Vector2(0, .5f), 14, 16, 104, 104).preserveAspect = true;
            var progress = Bar(tag.transform, "Load", Middle, 0, -24, 224, 34, "Slider/Slider_Level01_Fill_White", 0f);
            Txt(progress, "Count", "0%", 25, Middle, 0, 1, 200, 32);
            tag.gameObject.SetActive(false);
            drop.gameObject.SetActive(false);
            curtain.gameObject.SetActive(false);

            var count = Txt(root, "Count", "3", 210, Middle, 0, 180, 600, 460, Color.white);
            count.fontSize = 420;
            count.gameObject.SetActive(false);

            // ---- C: the clock in the gap between the islands
            var ready = Box(root, "Ready", Middle, 0, 214, 700, 300);
            var face2 = Box(ready, "Clock", Middle, 0, 30, 190, 190);
            Img(face2, "Back", "Frame/BasicFrame_Circle77", Middle, 0, 0, 190, 190, Hex("0a0f26"));
            var ring = Img(face2, "Ring", "Frame/BasicFrame_Circle77", Middle, 0, 0, 172, 172, Yellow);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            Img(face2, "Core", "Frame/BasicFrame_Circle77", Middle, 0, 0, 140, 140, Hex("1b3dba"));
            Txt(face2, "Number", "3", 110, Middle, 0, 3, 150, 130);
            var hint = Plate(ready, "Hint", Middle, 0, -98, 470, 60, Hex("0e1b45"), Hex("0a1233"), 0, 0, 14, 14, 5);
            Txt(hint.transform, "Label", "GET IN POSITION!", 42, Middle, 0, 1, 450, 52, Yellow);
            ready.gameObject.SetActive(false);
            match.intro = intro;
            EditorUtility.SetDirty(intro);
        }

        /// <summary>The layer rewards fly in, over all screens.</summary>
        static void BuildFly(MatchManager match)
        {
            var canvas = match.victory.transform.parent;
            Clear(canvas, "RewardFly");
            var layer = Stretch(canvas, "RewardFly");
            layer.SetAsLastSibling();
            layer.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            layer.gameObject.AddComponent<RewardFly>().flash = Spr("Frame/BasicFrame_Round20");
        }

        /// <summary>A line of text as wide as its parent that gets smaller when it doesn't fit.</summary>
        static void Wide(TextMeshProUGUI text, float margin, float smallest)
        {
            var r = text.rectTransform;
            r.anchorMin = new Vector2(0, r.anchorMin.y);
            r.anchorMax = new Vector2(1, r.anchorMax.y);
            r.sizeDelta = new Vector2(-margin * 2, r.sizeDelta.y);
            text.enableAutoSizing = true;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = smallest;
        }
    }
}
