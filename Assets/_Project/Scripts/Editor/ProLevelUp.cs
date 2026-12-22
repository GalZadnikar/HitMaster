using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // What happens on the screen when a hero is upgraded (MetaMenu.LevelUp plays it), and the window with his bonus boxes
    // (MetaMenu.Box fills it).
    internal static partial class ProLobby
    {
        const string LevelFx = "Assets/Epic Toon FX/Prefabs/Interactive/Level Up/";

        /// <summary>Only the upgrade screen and the bonus box window, without building the whole menu again.</summary>
        [MenuItem("HitMaster/Refresh Upgrade Screens")]
        public static void RefreshUpgrades()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var menu = Object.FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !menu)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to refresh the upgrade screens.");
                return;
            }
            void Again(string name, string before, System.Action<Transform> build)
            {
                var old = menu.transform.Find(name);
                int place = old ? old.GetSiblingIndex() : menu.transform.Find(before).GetSiblingIndex();
                if (old) Object.DestroyImmediate(old.gameObject);
                var made = Stretch(menu.transform, name);
                build(made);
                AddPressFeel(made);
                made.SetSiblingIndex(place);
            }
            Again("Box", "Skins", MenuBox);
            Again("LevelUp", "Popup", MenuLevelUp);
            DressUpgrades(menu);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void DressUpgrades(MetaMenu menu)
        {
            menu.purpleButton = Spr("Button/Button01_225_Purple");
            menu.boxIcon = Spr("Icon_ItemIcons/128/Icon_Chest");
            menu.boostStar = Spr("Icon_ItemIcons/128/Icon_Star");
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (feel && feel.itemTagPrefab) menu.bonusIcons = (Sprite[])feel.itemTagPrefab.bonusIcons.Clone();
            GameObject Fx(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(LevelFx + name + ".prefab");
            menu.levelEffects = new[] { Fx("Cylinder/LevelupCylinderYellow"), Fx("Nova/LevelupNovaYellow") };
            menu.powerEffects = new[] { Fx("Cylinder/LevelupCylinderPurple"), Fx("Nova/LevelupNovaPurple"), Fx("Nova/LevelupNovaYellow") };
        }

        /// <summary>The level as slanted fields, a star in each one that opens a power-up.</summary>
        static void LevelPips(Transform parent, float x, float y, float w, float h)
        {
            var pips = Box(parent, "Pips", Middle, x, y, w, h + 4);
            float step = w / PlayerProfile.MaxLevel;
            for (int i = 0; i < PlayerProfile.MaxLevel; i++)
            {
                var pip = Plate(pips, "P" + i, Middle, (i - (PlayerProfile.MaxLevel - 1) * .5f) * step, 0, step - 8, h, Color.white, Color.white, -5, 5, 5, -5, 3);
                if (Boosts.StepAt(i + 1) >= 0) Img(pip.transform, "Star", "Icon_ItemIcons/128/Icon_Star", Middle, 0, 1, h * 1.02f, h * 1.02f).preserveAspect = true;
            }
        }

        /// <summary>
        /// One card to pick: a big picture in rays of light, name, what it does, and at its foot PICK, ACTIVE or the power it takes.
        /// A golden edge and a check mark when it is the one. MetaMenu.PaintOption gives it its colours.
        /// </summary>
        static void OptionCard(Transform parent, string name, Vector2 anchor, float x, float y)
        {
            const float w = 440, h = 664;
            var card = Img(parent, name, null, anchor, x, y, w, h, new Color(0, 0, 0, 0));
            Press(card);
            var aura = Img(card.transform, "Aura", "Popup/Common_Popup_Glow", Middle, 0, 0, w + 190, h + 210, new Color(1f, .8f, .25f, .6f));
            aura.type = Image.Type.Simple;
            aura.preserveAspect = false;
            Plate(card.transform, "Glow", Middle, 0, 0, w + 34, h + 34, Hex("fff27a"), Hex("ffae1f"), 0, 0, 0, 0, 5);
            Plate(card.transform, "Plate", Middle, 0, 0, w, h, Hex("4a9dff"), Hex("1b3fc2"), 0, 0, 0, 0, 6);
            var window = Box(card.transform, "Window", Middle, 0, 152, w, h - 304);
            window.gameObject.AddComponent<RectMask2D>();
            var rays = Img(window, "Rays", Effects + "fx_rotate_line.png", Middle, 0, 0, 720, 720, new Color(1, 1, 1, .2f));
            rays.type = Image.Type.Simple;
            rays.gameObject.AddComponent<UiSpin>();
            var light = Img(card.transform, "Light", "Popup/Common_Popup_Glow", Middle, 0, 160, 420, 420, new Color(1, 1, 1, .5f));
            light.type = Image.Type.Simple;
            Img(card.transform, "Icon", "Icon_ItemIcons/128/Icon_Star_Red", Middle, 0, 166, 246, 246).preserveAspect = true;
            Plate(card.transform, "Ribbon", Middle, 0, -18, w, 84, Hex("0d1536"), Hex("0a0f26"), 0, 0, 0, 0, 0);
            var label = Txt(card.transform, "Name", "BOOST", 50, Middle, 0, -17, 420, 66, Yellow);
            label.enableAutoSizing = true;
            label.fontSizeMin = 30;
            label.fontSizeMax = 50;
            var body = Txt(card.transform, "Body", "", 34, Middle, 0, -132, 400, 128);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 26;
            body.fontSizeMax = 34;
            var pick = Img(card.transform, "Pick", "Button/Button01_175_Green", Middle, 0, -262, 330, 104);
            Txt(pick.transform, "Label", "PICK", 52, Middle, 0, 5, 300, 66);
            var active = Plate(card.transform, "Active", Middle, 0, -262, 330, 84, Hex("0d1536"), Hex("0a0f26"), 10, 10, 10, 10, 5);
            Img(active.transform, "Icon", "UI_Etc/Toggle01_Check_Green", Middle, -112, 4, 66, 66);
            Txt(active.transform, "Label", "ACTIVE", 46, Middle, 30, 1, 230, 58, Hex("5cf07a"));
            var need = Plate(card.transform, "Need", Middle, 0, -262, 330, 84, Hex("0d1536"), Hex("0a0f26"), 10, 10, 10, 10, 5);
            Img(need.transform, "Icon", "IconMisc/Icon_ImageIcon_Lock01_m", Middle, -118, 4, 50, 72).preserveAspect = true;
            Txt(need.transform, "Label", "POWER 200", 42, Middle, 28, 1, 240, 56, Hex("d98bff"));
            Img(card.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -30, -26, 100, 100);
            Plate(card.transform, "Flash", Middle, 0, 0, w, h, Color.white, Color.white, 0, 0, 0, 0, 0).color = new Color(1, 1, 1, 0);
        }

        // ------------------------------------------------------------------ the upgrade

        static void MenuLevelUp(Transform page)
        {
            // everything that is only light must let taps through
            Image Light(Transform parent, string name, string sprite, float w, float h, Color tint)
            {
                var image = Img(parent, name, sprite, Middle, 0, 0, w, h, tint);
                image.type = Image.Type.Simple;
                image.preserveAspect = sprite != null;
                return image;
            }
            void Cover(Image image)
            {
                image.rectTransform.anchorMin = Vector2.zero;
                image.rectTransform.anchorMax = Vector2.one;
                image.rectTransform.offsetMin = new Vector2(-20, -400);
                image.rectTransform.offsetMax = new Vector2(20, 400);
            }

            var tap = Img(page, "Tap", null, Middle, 0, 0, 0, 0, new Color(0, 0, 0, 0));
            Cover(tap);
            Press(tap).transition = Selectable.Transition.None;

            // the hero stands in the middle, so only the top and the foot of the screen get dark
            var shade = Stretch(page, "Shade");
            shade.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var night = Hex("0a0f33");
            var clear = new Color(night.r, night.g, night.b, 0);
            var high = Plate(shade, "Top", Top, 0, -230, 1400, 900, night, clear, 0, 0, 0, 0, 0);
            var low = Plate(shade, "Low", Bottom, 0, 290, 1400, 900, night, clear, 0, 0, 0, 0, 0);
            low.rectTransform.localEulerAngles = new Vector3(0, 0, 180);
            high.color = low.color = new Color(night.r, night.g, night.b, .94f);

            Box(page, "Core", Middle, 0, 0, 10, 10);
            Light(page, "Glow", "Popup/Common_Popup_Glow", 900, 900, Color.clear).preserveAspect = false;
            Cover(Img(page, "Dark", null, Middle, 0, 0, 0, 0, Color.clear));
            Light(page, "Ring", Effects + "fx_circle_blur.png", 760, 760, Color.clear);

            // ---- level, power and what it gives
            var info = Stretch(page, "Info");
            info.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Txt(info, "Name", "CHOPPER", 54, Top, 0, -138, 800, 66, Soft);
            var title = Txt(info, "Title", "LEVEL 2!", 210, Top, 0, -252, 1040, 220, Yellow);
            title.enableAutoSizing = true;
            title.fontSizeMin = 110;
            title.fontSizeMax = 190;
            var power = Box(info, "Power", Top, 0, -408, 700, 130);
            Img(power, "Icon", "Icon_ItemIcons/128/Icon_Energy_Yellow", Middle, -178, 0, 124, 124);
            Txt(power, "Number", "125", 120, Middle, 4, 0, 260, 136);
            Txt(power, "Gain", "+25", 72, Middle, 222, 0, 200, 86, Hex("5cf07a"));
            LevelPips(info, 0, 0, 760, 46);
            var bar = (RectTransform)info.Find("Pips");
            bar.anchorMin = bar.anchorMax = Top;
            bar.anchoredPosition = new Vector2(0, -516);

            string[] keys = { "HEALTH", "DAMAGE" }, icons = { "Icon_Heart", "Icon_Sword" };
            Color[] tints = { Hex("5cf07a"), Hex("ff7f8d") };
            for (int i = 0; i < 2; i++)
            {
                var row = Box(info, "S" + i, Bottom, 0, 446 - i * 134, 920, 120);
                row.gameObject.AddComponent<CanvasGroup>();
                Plate(row, "Plate", Middle, 0, 0, 900, 114, Hex("27429f"), Hex("142566"), 14, 0, 0, 14, 6);
                Img(row, "Icon", "Icon_ItemIcons/128/" + icons[i], Middle, -370, 4, 118, 118);
                Txt(row, "Key", keys[i], 46, Middle, -190, 0, 230, 60, tints[i], Left);
                Txt(row, "Old", "100", 50, Middle, 8, 0, 160, 64, Hex("9db4f0"), TextAlignmentOptions.Right);
                Img(row, "Arrow", "IconMisc/Icon_PictoIcon_Next01", Middle, 124, 0, 22, 38, Hex("9db4f0"));
                Txt(row, "New", "105", 72, Middle, 230, 0, 170, 84);
                var chip = Plate(row, "Gain", Middle, 376, 0, 128, 64, Hex("5cf07a"), Hex("23b552"), 8, 0, 0, 8, 4);
                Txt(chip.transform, "Label", "+5", 46, Middle, 0, 1, 122, 56);
            }
            var next = Plate(info, "Next", Bottom, 0, 184, 700, 70, Hex("0a0f26"), Hex("0a0f26"), 14, 14, -2, -2, 4);
            Img(next.transform, "Icon", "Icon_ItemIcons/128/Icon_Star", Middle, -322, 4, 84, 84);
            Txt(next.transform, "Label", "NEXT POWER-UP AT LEVEL 3", 38, Middle, 30, 1, 600, 52, Hex("d98bff"));

            // ---- what is inside: a lock that breaks, and two cards to pick from
            var gift = Stretch(page, "Gift");
            Light(gift, "Rays", Effects + "fx_rotate_line.png", 1700, 1700, Color.clear);
            Light(gift, "Glow", "Popup/Common_Popup_Glow", 1000, 1000, Color.clear).preserveAspect = false;
            var badge = Box(gift, "Badge", Middle, 0, 90, 118, 138);
            Img(badge, "Hex", "Frame/StageFrame_Single_Bg_d", Middle, 0, 0, 118, 138);
            Img(badge, "On", "Frame/StageFrame_Single_Bg_n_Purple", Middle, 0, 0, 118, 138);
            Img(badge, "Icon", "Icon_ItemIcons/128/Icon_Star", Middle, 0, 6, 84, 84).preserveAspect = true;
            Img(badge, "Lock", "IconMisc/Icon_ImageIcon_Lock01_m", Middle, 0, -20, 62, 92).preserveAspect = true;
            var head = Txt(gift, "Title", "NEW POWER-UP!", 120, Middle, 0, 610, 1040, 140, Yellow);
            head.enableAutoSizing = true;
            head.fontSizeMin = 70;
            head.fontSizeMax = 120;
            var sub = Txt(gift, "Sub", "PICK ONE", 64, Middle, 0, 506, 980, 76);
            sub.enableAutoSizing = true;
            sub.fontSizeMin = 36;
            sub.fontSizeMax = 64;
            OptionCard(gift, "O0", Middle, -236, -236);
            OptionCard(gift, "O1", Middle, 236, -236);
            foreach (string card in new[] { "O0", "O1" }) gift.Find(card).gameObject.AddComponent<CanvasGroup>();
            // MetaMenu.LevelUp moves these itself, so they get no press feel of their own (see AddPressFeel)
            var ok = Img(gift, "Ok", "Button/Button01_175_Green", Middle, 0, -668, 460, 140);
            Press(ok);
            Txt(ok.transform, "Label", "GREAT!", 60, Middle, 0, 6, 430, 80);
            foreach (var b in gift.GetComponentsInChildren<Button>(true)) b.transition = Selectable.Transition.None;
            Txt(gift, "Note", "", 36, Middle, 0, -630, 900, 48, Soft);

            Txt(page, "Hint", "TAP TO CONTINUE", 46, Bottom, 0, 92, 800, 60).gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var burst = Box(page, "Burst", Middle, 0, 0, 100, 100).gameObject.AddComponent<UiBurst>();
            burst.raycastTarget = false;
            Cover(Img(page, "Flash", null, Middle, 0, 0, 0, 0, Color.clear));
            page.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ the bonus boxes

        const string BeachPhoto = "Assets/_Project/Art/Breakwater/BoxBeach.png", BeachMaterial = "Assets/_Project/Art/Breakwater/BoxBeach.mat",
            BoxShadowMaterial = "Assets/_Project/Art/Breakwater/BoxShadow.mat", BoxPrefab = "Assets/_Project/Art/Breakwater/Bonus Chest.prefab";
        const float BoxViewW = 924, BoxViewH = 590;

        static void MenuBox(Transform page)
        {
            var panel = Sheet(page, 1480, "BOXES");
            var title = panel.transform.Find("Title").GetComponent<TMP_Text>();
            title.enableAutoSizing = true;
            title.fontSizeMin = 40;
            title.fontSizeMax = 62;
            var sub = Txt(panel.transform, "Sub", "THESE 3 BOXES FALL ON YOUR SIDE IN A MATCH", 36, Top, 0, -148, 900, 48, Sky);
            sub.enableAutoSizing = true;
            sub.fontSizeMin = 26;
            sub.fontSizeMax = 36;

            // ---- the beach with the three boxes
            const float viewY = -186 - BoxViewH / 2;
            Plate(panel.transform, "Edge", Top, 0, viewY, BoxViewW, BoxViewH, Hex("e3b57a"), Hex("e3b57a"), 0, 0, 0, 0, 8);
            var view = Box(panel.transform, "View", Top, 0, viewY, BoxViewW, BoxViewH);
            view.gameObject.AddComponent<RawImage>().raycastTarget = false;
            view.gameObject.AddComponent<RectMask2D>();
            var stage = view.gameObject.AddComponent<BoxStage>();
            stage.box = AssetDatabase.LoadAssetAtPath<BonusBox>(BoxPrefab);
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>(BeachPhoto)) PhotographBeach();
            stage.beach = BoxMaterial(BeachMaterial, "Universal Render Pipeline/Unlit");
            stage.beach.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BeachPhoto));
            stage.shadow = BoxMaterial(BoxShadowMaterial, "HitMaster/Flat Shadow");
            stage.tags = new RectTransform[BoxBonuses.Slots];
            for (int i = 0; i < BoxBonuses.Slots; i++)
            {
                float x = BoxStage.SlotX(i, BoxViewH);
                var hit = Img(view, "B" + i, null, Middle, x, 0, 290, BoxViewH, new Color(0, 0, 0, 0));
                Press(hit).transition = Selectable.Transition.None;
                var tag = stage.tags[i] = Box(view, "T" + i, Middle, 0, 0, 132, 132);
                var plate = Plate(tag, "Plate", Middle, 0, 0, 116, 116, Hex("1b2b66"), Hex("0c1536"), 0, 0, 0, 0, 6);
                plate.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
                plate.rectTransform.sizeDelta = new Vector2(92, 92);
                Img(tag, "Icon", null, Middle, 0, 0, 92, 92).preserveAspect = true;
                var name = Plate(view, "N" + i, Bottom, x, 46, 272, 62, Hex("21337a"), Hex("121c4a"), 10, 0, 0, 10, 5);
                var label = Txt(name.transform, "Label", "HEALING", 38, Middle, 0, 1, 246, 52);
                label.enableAutoSizing = true;
                label.fontSizeMin = 22;
                label.fontSizeMax = 38;
            }

            // ---- the tray for the chosen box; the arrow is there twice: under its edge, and over it without an edge of its own
            Color high = Hex("21377f"), low = Hex("14225a");
            const float trayY = -186 - BoxViewH - 40;
            var under = Plate(panel.transform, "Arrow", Top, 0, trayY, 50, 50, high, high, 0, 0, 0, 0, 6);
            under.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            var tray = Plate(panel.transform, "Tray", Top, 0, trayY - 308, 940, 616, high, low, 0, 0, 0, 0, 6);
            var over = Plate(tray.transform, "Arrow", Top, 0, 0, 50, 50, high, high, 0, 0, 0, 0, 0);
            over.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            Txt(tray.transform, "Name", "HEALING", 54, Top, 0, -54, 880, 64);
            var body = Txt(tray.transform, "Body", "", 34, Top, 0, -124, 860, 84);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 26;
            body.fontSizeMax = 34;
            Txt(tray.transform, "Hint", "TAP TO CHANGE IT", 34, Top, 0, -196, 880, 44, Yellow);
            for (int i = 0; i < 6; i++)
            {
                var card = Img(tray.transform, "C" + i, "Button/Button_Square06_Navy", Top, (i % 3 - 1) * 304, -314 - i / 3 * 184, 292, 170);
                Press(card);
                Img(card.transform, "On", "Button/Button01_175_Yellow", Middle, 0, 0, 292, 170);
                Img(card.transform, "Icon", null, Middle, -90, 4, 96, 96).preserveAspect = true;
                var name = Txt(card.transform, "Name", "SPEED", 32, Middle, 56, 2, 168, 90);
                name.textWrappingMode = TextWrappingModes.Normal;
                name.enableAutoSizing = true;
                name.fontSizeMin = 20;
                name.fontSizeMax = 32;
                Img(card.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -20, -16, 62, 62);
                Img(card.transform, "Used", "Icon_ItemIcons/128/Icon_Chest", TopRight, -26, -20, 66, 66);
                var need = Img(card.transform, "Need", "Slider/Slider_Level01_Bg", Middle, 56, -44, 136, 46, Hex("0a0f26"));
                Img(need.transform, "Lock", "IconMisc/Icon_ImageIcon_Lock01_s", Middle, -40, 2, 28, 38);
                Txt(need.transform, "Number", "175", 32, Middle, 18, 0, 84, 40, Hex("d98bff"));
                var fresh = Plate(card.transform, "New", TopRight, -44, -8, 96, 42, Hex("ff5a6e"), Hex("d3243f"), 8, 0, 0, 8, 4);
                Txt(fresh.transform, "Label", "NEW", 28, Middle, 0, 1, 90, 36);
            }
            Img(panel.transform, "Fly", null, Middle, 0, 0, 96, 96).preserveAspect = true;
            page.gameObject.SetActive(false);
        }

        static Material BoxMaterial(string path, string shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>The player's side of the beach as the boxes' window sees it, without anybody on it.</summary>
        [MenuItem("HitMaster/Art/Photograph the beach for the boxes")]
        public static void PhotographBeach()
        {
            var arenas = Object.FindFirstObjectByType<StageSelector>(FindObjectsInactive.Include);
            if (Application.isPlaying || !arenas || arenas.Current != 0) { Debug.LogWarning("Open " + GameScene + " with the beach, not in Play mode."); return; }
            var off = new System.Collections.Generic.List<GameObject>();
            var on = new System.Collections.Generic.List<GameObject>();
            void Hide(Component c) { if (c.gameObject.activeSelf) { off.Add(c.gameObject); c.gameObject.SetActive(false); } }
            foreach (var s in Object.FindObjectsByType<MenuStage>(FindObjectsSortMode.None)) Hide(s);
            foreach (var f in Object.FindObjectsByType<Fighter>(FindObjectsSortMode.None)) Hide(f);
            foreach (var part in arenas.stages[0].scenery) if (part && !part.activeSelf) { on.Add(part); part.SetActive(true); }

            var eye = new GameObject("Beach photo") { hideFlags = HideFlags.HideAndDontSave };
            var cam = eye.AddComponent<Camera>();
            cam.enabled = false;
            cam.allowHDR = false;
            cam.farClipPlane = 300;
            BoxStage.Aim(cam, new Vector3(0, 0, -5.6f));
            int w = Mathf.RoundToInt(BoxViewW * 1.25f), h = Mathf.RoundToInt(BoxViewH * 1.25f);
            var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            var photo = new Texture2D(w, h, TextureFormat.RGB24, false);
            photo.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(eye);
            Object.DestroyImmediate(target);
            foreach (var g in off) g.SetActive(true);
            foreach (var g in on) g.SetActive(false);

            System.IO.File.WriteAllBytes(BeachPhoto, photo.EncodeToPNG());
            Object.DestroyImmediate(photo);
            AssetDatabase.ImportAsset(BeachPhoto);
            var import = (TextureImporter)AssetImporter.GetAtPath(BeachPhoto);
            import.mipmapEnabled = false;
            import.wrapMode = TextureWrapMode.Clamp;
            import.npotScale = TextureImporterNPOTScale.None;
            import.maxTextureSize = 2048;
            import.SaveAndReimport();
        }
    }
}
