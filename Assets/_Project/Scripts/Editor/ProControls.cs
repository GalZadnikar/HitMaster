using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // What is on the screen while a match runs, in the menu's style: the two sticks, the ulti button, the words over the fighters,
    // the score bars' labels, the shade at the bottom, and the window behind the MENU button.
    // The pictures are drawn by Tools/draw_controls.py. Run it again after "Refresh Breakwater UI" or "Add Ulti Button and Rank".
    internal static partial class ProLobby
    {
        const string ControlArt = "Assets/_Project/Art/Breakwater/Controls/", PowerArt = "Assets/_Project/Art/Breakwater/PowerUps/";

        [MenuItem("HitMaster/Build Match Controls (sticks, ulti, words, match menu)")]
        public static void BuildMatchControls()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            var lobby = Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include);
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !match || !lobby || !feel)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to build the match controls.");
                return;
            }
            foreach (string file in System.IO.Directory.GetFiles(ControlArt, "*.png")) AsControl(file.Replace('\\', '/'));
            BuildSticks(match);
            BuildPopups(feel);
            BuildScoreLabels(match, lobby);
            BuildMatchSheet(match, lobby);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Small round pictures that are drawn at about half their size: smooth when made smaller, no compression blocks.</summary>
        static void AsControl(string path)
        {
            var import = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!import) return;
            import.textureType = TextureImporterType.Sprite;
            import.spriteImportMode = SpriteImportMode.Single;
            import.alphaIsTransparency = true;
            import.mipmapEnabled = true;
            import.wrapMode = TextureWrapMode.Clamp;
            import.filterMode = FilterMode.Trilinear;
            import.textureCompression = TextureImporterCompression.CompressedHQ;
            import.SaveAndReimport();
        }

        static Image Control(Transform parent, string name, string picture, float x, float y, float size)
        {
            var image = Img(parent, name, ControlArt + picture + ".png", Middle, x, y, size, size);
            image.preserveAspect = true;
            return image;
        }

        static void Empty(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.DestroyImmediate(t.GetChild(i).gameObject);
            if (t.TryGetComponent<Image>(out var old)) Object.DestroyImmediate(old);
        }

        static RawImage Drawn(Transform parent, string name, string shader, float size)
        {
            var image = Box(parent, name, Middle, 0, 0, size, size).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            string path = ControlArt + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(Shader.Find(shader)), path);
            mat.shader = Shader.Find(shader);
            image.material = mat;
            return image;
        }

        // ------------------------------------------------------------------ sticks and ulti

        static void BuildSticks(MatchManager match)
        {
            var player = match.playerController;
            var sticks = player.sticks;
            var root = sticks.transform;
            if (!root.TryGetComponent<ControlsLook>(out var look)) look = root.gameObject.AddComponent<ControlsLook>();
            look.sticks = sticks;
            look.player = player;

            // ---- the shade under the thumbs goes on to the real edge of the screen (iPhones keep a strip free for the home bar)
            var shade = root.Find("Shade") as RectTransform;
            if (shade)
            {
                shade.pivot = new Vector2(.5f, shade.localScale.y < 0 ? 1 : 0);     // it is the top shade, mirrored
                shade.anchoredPosition = Vector2.zero;
                if (!shade.TryGetComponent<UiBleedTop>(out var bleed)) bleed = shade.gameObject.AddComponent<UiBleedTop>();
                bleed.bottom = true;
                bleed.height = 445;
            }

            // ---- move
            var move = sticks.move.baseRect;
            Empty(move);
            Control(move, "Base", "StickBase_Move", 0, 0, 326);
            look.moveBeam = Control(move, "Beam", "StickBeam", 0, 0, 326);
            sticks.move.knob = Control(move, "Knob", "StickKnob_Move", 0, 0, 158).rectTransform;

            // ---- aim
            var aim = sticks.aim.baseRect;
            Empty(aim);
            var reload = Box(aim, "Reload", Middle, 0, 0, 378, 378);
            look.reload = reload.gameObject.AddComponent<CanvasGroup>();
            look.reload.alpha = 0;
            Control(reload, "Track", "ReloadTrack", 0, 0, 378);
            look.reloadFill = Control(reload, "Fill", "ReloadFill", 0, 0, 378);
            Radial(look.reloadFill);
            Control(aim, "Base", "StickBase_Aim", 0, 0, 326);
            look.aimBeam = Control(aim, "Beam", "StickBeam", 0, 0, 326);
            look.aimKnob = Control(aim, "Knob", "StickKnob_Aim", 0, 0, 158);
            sticks.aim.knob = look.aimKnob.rectTransform;
            look.knobReady = look.aimKnob.sprite;
            look.knobOff = Spr(ControlArt + "StickKnob_Off.png");
            look.aimIcon = Img(look.aimKnob.transform, "Icon", null, Middle, 0, 1, 66, 66, look.iconColor);
            look.aimIcon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Breakwater/LeagueUI/Cleaver.png");
            look.aimIcon.preserveAspect = true;
            look.aimCross = Img(look.aimKnob.transform, "Cross", "IconMisc/Icon_PictoIcon_Close", Middle, 0, 1, 50, 50, Color.white);
            look.aimCross.enabled = false;
            sticks.cooldownRing = null;     // the ring above took its place

            // ---- ulti
            const float size = 240;
            var ulti = sticks.ulti.baseRect;
            Empty(ulti);
            ulti.anchorMin = ulti.anchorMax = new Vector2(1, 0);
            ulti.anchoredPosition = new Vector2(-490, 160);
            ulti.sizeDelta = new Vector2(204, 204);
            look.ulti = ulti;
            look.aura = Drawn(ulti, "UltiAura", "HitMaster/UI Aura", 372);
            look.aura.material.SetFloat("_Inner", .52f);
            look.aura.material.SetFloat("_High", .46f);
            look.aura.enabled = false;
            look.rays = Control(ulti, "Rays", "UltiRays", 0, 0, 380);
            look.wave = Control(ulti, "Wave", "UltiWave", 0, 0, 236);
            look.wave.enabled = false;
            var body = Box(ulti, "Body", Middle, 0, 0, size, size);
            look.core = Drawn(body, "UltiCore", "HitMaster/UI Ulti", size * .62f);
            look.gloss = Control(body, "Gloss", "UltiGloss", 0, 0, size * .59f);
            look.gloss.color = new Color(1, 1, 1, .42f);
            look.frame = Control(body, "Frame", "UltiFrame", 0, 0, size);
            look.frameReady = Control(body, "FrameReady", "UltiFrameReady", 0, 0, size);
            look.charge = Control(body, "Charge", "UltiCharge", 0, 0, size);
            Radial(look.charge);
            look.twinkle = Box(body, "Twinkle", Middle, 0, 0, 150, 150).gameObject.AddComponent<UiTwinkle>();
            look.twinkle.raycastTarget = false;
            look.twinkle.color = Hex("fff6c8");
            look.twinkle.count = 6;
            look.twinkle.size = 21;
            look.twinkle.band = 26;
            var plate = Plate(ulti, "Percent", Middle, 0, -97, 92, 40, Hex("6a4bb0"), Hex("35206e"), 7, 7, 0, 0, 4);
            look.percentPlate = plate.gameObject.AddComponent<CanvasGroup>();
            look.percent = Txt(plate.transform, "Number", "0%", 32, Middle, 0, 1, 90, 40);
            look.burst = Box(ulti, "Burst", Middle, 0, 0, 100, 100).gameObject.AddComponent<UiBurst>();
            look.burst.raycastTarget = false;
            look.burst.count = 30;
            look.burst.reach = 330;
            look.burst.size = 17;
            look.burst.fall = 240;
            look.burst.life = .8f;
            var word = Txt(ulti, "Word", "ULTI!", 58, Middle, 0, 152, 260, 70, Hex("ffe45c"));
            word.gameObject.SetActive(false);
            look.word = word.rectTransform;
            // the thumb button only shows while the ulti is being aimed
            var knob = Control(ulti, "Knob", "StickKnob_Ulti", 0, 0, 104);
            var thumb = knob.gameObject.AddComponent<CanvasGroup>();
            thumb.alpha = 0;
            look.ultiThumb = thumb;
            sticks.ulti.knob = knob.rectTransform;
            sticks.ulti.radius = 96;
            sticks.ultiFill = null;
            sticks.ultiReadyMark = null;
            sticks.ultiChargingAlpha = 1f;      // its look says that it isn't ready, it needn't be faint as well
            sticks.ultiPulse = 0f;
            sticks.idleAlpha = .86f;

            // the pictures of the ultis, in the order of ShotKind
            var kinds = System.Enum.GetValues(typeof(ShotKind));
            look.ultiPictures = new Texture[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                string icon = Boosts.Of(new ChampionDef { kind = (ShotKind)i }, Boosts.UltiStep)[0].icon;
                look.ultiPictures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(PowerArt + icon + ".png");
            }
            // Buzzy's other one is no hero's kind of shot
            look.ultiPictures[(int)ShotKind.Guard] = AssetDatabase.LoadAssetAtPath<Texture2D>(PowerArt + "PU_UltiSister.png");
            look.core.texture = look.ultiPictures[0];
            foreach (Transform t in root) if (t.TryGetComponent<CanvasGroup>(out var g)) { g.blocksRaycasts = false; g.interactable = false; }
            EditorUtility.SetDirty(look);
            EditorUtility.SetDirty(sticks);
        }

        static void Radial(Image ring)
        {
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 1;
        }

        // ------------------------------------------------------------------ words over the fighters

        /// <summary>The popup's text in the menu's lettering (MISS, -30, DENIED!...).</summary>
        internal static void PopupLetters(DamagePopup popup)
        {
            var go = popup.gameObject;
            foreach (var edge in go.GetComponents<Shadow>()) Object.DestroyImmediate(edge, true);
            if (go.TryGetComponent<Text>(out var old)) Object.DestroyImmediate(old, true);
            if (!go.TryGetComponent<TextMeshProUGUI>(out var text)) text = go.AddComponent<TextMeshProUGUI>();
            text.font = Font(72);
            text.fontSize = 74;
            text.text = "-25";
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            popup.label = text;
        }

        static void BuildPopups(GameFeel feel)
        {
            string path = AssetDatabase.GetAssetPath(feel.popupPrefab);
            using (var edit = new PrefabUtility.EditPrefabContentsScope(path))
                PopupLetters(edit.prefabContentsRoot.GetComponent<DamagePopup>());
            // over the health bars: a number that hides behind one can't be read
            var hud = feel.popupLayer.parent.Find("HUD");
            if (hud && feel.popupLayer.GetSiblingIndex() < hud.GetSiblingIndex()) feel.popupLayer.SetSiblingIndex(hud.GetSiblingIndex());
            EditorUtility.SetDirty(feel);
        }

        // ------------------------------------------------------------------ the score bars

        static void BuildScoreLabels(MatchManager match, LobbyMenu lobby)
        {
            var hud = match.hudRoot.transform;
            TMP_Text Word(string name, string value, int size, float x, float y, float w, TextAlignmentOptions align, Color color)
            {
                var old = hud.Find(name);
                int place = old ? old.GetSiblingIndex() : hud.childCount;
                if (old) Object.DestroyImmediate(old.gameObject);
                var text = Txt(hud, name, value, size, Top, x, y, w, 60, color, align);
                text.transform.SetSiblingIndex(place);
                return text;
            }
            Word("VsText", "VS", 64, 0, -84, 140, TextAlignmentOptions.Center, Yellow);
            match.court.blue = Word("YouLabel", "YOU", 38, -430, -142, 120, Left, Color.white);
            // in a duel the opponent's name stands here
            match.court.red = Word("EnemyLabel", TeamCourt.Foe, 38, 350, -142, 280, TextAlignmentOptions.Right, Color.white);
            match.court.red.enableAutoSizing = true;
            match.court.red.fontSizeMin = 24;
            match.court.red.fontSizeMax = 38;
            EditorUtility.SetDirty(match.court);

            // the round lamps: a dark setting around the light, instead of a thin white line
            foreach (var pips in new[] { match.playerPips, match.enemyPips })
                for (int i = 0; i < pips.Length; i++)
                {
                    var pip = pips[i];
                    if (!pip) continue;
                    // next to MENU, from there outwards: the names get the room to the edge
                    pip.rectTransform.anchoredPosition = new Vector2((pips == match.playerPips ? -1 : 1) * (120 + i * 48), -142);
                    pip.sprite = Spr("Frame/BasicFrame_Circle77");
                    pip.rectTransform.sizeDelta = new Vector2(34, 34);
                    var rim = pip.transform.Find("Rim");
                    if (rim) Object.DestroyImmediate(rim.gameObject);
                    var edge = pip.GetComponent<Outline>();
                    if (edge) Object.DestroyImmediate(edge);
                    // the setting is drawn first: it is an own object right before the lamp
                    string name = pip.name + " setting";
                    Clear(hud, name);
                    var dark = Img(hud, name, "Frame/BasicFrame_Circle77", Top, pip.rectTransform.anchoredPosition.x, pip.rectTransform.anchoredPosition.y, 46, 46, Hex("0a1026"));
                    dark.transform.SetSiblingIndex(pip.transform.GetSiblingIndex());
                    var follow = dark.gameObject.AddComponent<UiShownWith>();
                    follow.other = pip.gameObject;
                }
            match.emptyPipColor = Hex("26376e");

            // the MENU button
            var leave = lobby.leaveButton;
            var image = leave.GetComponent<Image>();
            image.sprite = Spr("Button/Button_Square06_Navy");
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            ((RectTransform)leave.transform).sizeDelta = new Vector2(164, 74);
            ((RectTransform)leave.transform).anchoredPosition = new Vector2(0, -156);
            for (int i = leave.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(leave.transform.GetChild(i).gameObject);
            Txt(leave.transform, "Label", "MENU", 36, Middle, 0, 4, 150, 50);
            if (!leave.TryGetComponent<UiPress>(out _)) leave.gameObject.AddComponent<UiPress>();
            EditorUtility.SetDirty(match);
        }

        // ------------------------------------------------------------------ the window behind MENU

        static void BuildMatchSheet(MatchManager match, LobbyMenu lobby)
        {
            var canvas = match.victory.transform.parent;
            Clear(canvas, "MatchSheet");
            var root = Stretch(canvas, "MatchSheet");
            root.SetSiblingIndex(match.victory.transform.GetSiblingIndex());    // over the fight and the hero picker, under the result
            var view = root.gameObject.AddComponent<MatchSheet>();
            view.match = match;
            view.lobby = lobby;
            view.net = Object.FindFirstObjectByType<NetSession>(FindObjectsInactive.Include);
            var panel = Stretch(root, "Panel");
            Dimmer(panel);
            var page = SafePage(panel, 1300);
            var sheet = Frame(page, "Sheet", Middle, 0, 20, 860, 850, Panel);
            sheet.raycastTarget = true;
            Txt(sheet.transform, "Title", "PAUSED", 84, Top, 0, -84, 660, 96, Yellow);
            var close = Img(sheet.transform, "Close", "Button/Button01_175_Red", TopRight, -72, -72, 92, 88);
            Press(close);
            Img(close.transform, "Icon", "IconMisc/Icon_PictoIcon_Close", Middle, 0, 4, 42, 42);

            // how it stands
            var score = Plate(sheet.transform, "Score", Top, 0, -196, 480, 92, Hex("16224f"), Hex("0a0f26"), 0, 0, 12, 12, 5);
            Txt(score.transform, "You", "YOU", 34, Middle, -158, 0, 110, 44, Sky);
            Txt(score.transform, "Mine", "0", 70, Middle, -52, 2, 70, 84);
            Txt(score.transform, "Dash", ":", 54, Middle, 0, 5, 30, 70);
            Txt(score.transform, "Theirs", "0", 70, Middle, 52, 2, 70, 84);
            Txt(score.transform, "They", "ENEMY", 34, Middle, 156, 0, 120, 44, Hex("ff8a78"));

            var go = Img(sheet.transform, "Go", "Button/Button01_225_Green", Top, 0, -362, 720, 176);
            Press(go);
            Txt(go.transform, "Label", "KEEP FIGHTING", 76, Middle, 0, 8, 680, 92);
            Shine(go.transform, "Button/Button01_225_Green", 13, .45f);

            var haptic = Img(sheet.transform, "Haptic", "Button/Button_Square06_Navy", Top, 0, -528, 720, 112);
            Press(haptic);
            Img(haptic.transform, "Icon", "IconMisc/Icon_PictoIcon_Haptic", Middle, -292, 4, 60, 60).preserveAspect = true;
            Txt(haptic.transform, "Label", "VIBRATION", 48, Middle, -96, 4, 300, 60, Color.white, Left);
            var toggle = Img(haptic.transform, "Switch", "Button/Button01_175_Green", Middle, 256, 4, 160, 76);
            toggle.type = Image.Type.Sliced;
            Txt(haptic.transform, "State", "ON", 42, Middle, 256, 7, 150, 54);
            view.switchOn = Spr("Button/Button01_175_Green");
            view.switchOff = Spr("Button/Button01_175_Gray");

            var give = Img(sheet.transform, "Give", "Button/Button01_175_Red", Top, 0, -716, 720, 168);
            Press(give);
            // a white flag: giving up, at a glance (Tools/draw_white_flag.py; until 25 Dec 2026 a door stood here)
            AsSprite(WhiteFlag);
            Img(give.transform, "Flag", WhiteFlag, Middle, -276, 6, 96, 96).preserveAspect = true;
            Txt(give.transform, "Label", "SURRENDER", 66, Middle, 20, 26, 520, 80);
            var cost = Txt(give.transform, "Cost", "Counts as a loss", 30, Middle, 0, -32, 680, 40);
            cost.enableAutoSizing = true;
            cost.fontSizeMin = 20;
            cost.fontSizeMax = 30;
            AddPressFeel(panel);
            panel.gameObject.SetActive(false);
            lobby.matchSheet = view;
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(lobby);
        }
    }
}
