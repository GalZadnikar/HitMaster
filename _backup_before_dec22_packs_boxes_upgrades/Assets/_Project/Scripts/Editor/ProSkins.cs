using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The skins page of a hero: the hero himself in the middle wears what is tapped, the skins stand in a row below him.
    // MetaMenu.Skins fills it.
    internal static partial class ProLobby
    {
        /// <summary>Only the skins page, without building the whole menu again.</summary>
        [MenuItem("HitMaster/Skins/Refresh skins page")]
        public static void RefreshSkins()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var menu = Object.FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !menu)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to refresh the skins page.");
                return;
            }
            var old = menu.transform.Find("Skins");
            int place = old ? old.GetSiblingIndex() : menu.transform.Find("Boost").GetSiblingIndex() + 1;
            if (old) Object.DestroyImmediate(old.gameObject);
            var page = Stretch(menu.transform, "Skins");
            MenuSkins(page);
            AddPressFeel(page);
            page.SetSiblingIndex(place);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void MenuSkins(Transform page)
        {
            var touch = (RectTransform)TouchArea(page, "Touch").transform;
            touch.offsetMin = new Vector2(0, 590);
            touch.offsetMax = new Vector2(0, -160);

            // ---- what is on the hero right now
            var name = Txt(page, "Name", "GRANNY", 104, Top, 0, -232, 1000, 116);
            name.enableAutoSizing = true;
            name.fontSizeMin = 60;
            name.fontSizeMax = 104;
            var tier = Box(page, "Tier", Top, 0, -318, 250, 56);
            RarityLook(tier, null, Middle, 0, 0, 250, 56, 40, false);
            var note = Txt(page, "Note", "", 34, Top, 0, -392, 800, 84);
            note.textWrappingMode = TextWrappingModes.Normal;

            // ---- the row of skins; it scrolls sideways when there are more
            const float cardW = 208, cardH = 288, high = 420;
            Frame(page, "Tray", Bottom, 0, high - 14, 1064, 330, Hex("0a1440e6"));
            var view = Box(page, "View", Bottom, 0, high, 1048, 372);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Box(view, "Content", new Vector2(0, .5f), 0, 0, 0, 0);
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, .5f);
            var row = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 1;
            row.padding = new RectOffset(2, 2, 26, 0);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = row.childForceExpandWidth = row.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.scrollSensitivity = 40;

            var card = Img(content, "Card", "Button/Button01_225_Green", Middle, 0, 0, cardW, cardH);
            Press(card);
            var focus = Img(card.transform, "Selected", "Frame/CardFrame07_Focus", Middle, 0, 3, cardW + 26, cardH + 22);
            focus.type = Image.Type.Sliced;
            HeroWindow(card.transform, Top, 0, -95, cardW - 18, 172, 24);
            Frame(card.transform, "Foot", Bottom, 0, 62, cardW - 20, 104, Hex("0b1640"));
            var label = Txt(card.transform, "Name", "SKIN", 32, Bottom, 0, 82, cardW - 32, 42);
            label.enableAutoSizing = true;
            label.fontSizeMin = 20;
            label.fontSizeMax = 32;
            Txt(card.transform, "Mine", "YOURS", 28, Bottom, 0, 40, cardW - 32, 36, Soft);
            var price = Box(card.transform, "Price", Bottom, 0, 40, 140, 40);
            Img(price, "Icon", "UI_Etc/ResourceBar_Icon_Gem_Purple", Middle, -38, 1, 36, 40).preserveAspect = true;
            Txt(price, "Amount", "40", 34, Middle, 22, 0, 90, 42);
            RarityLook(card.transform, card, Top, 0, -178, 136, 28, 22);
            Img(card.transform, "Check", "UI_Etc/Toggle01_Check_Green", TopRight, -30, -26, 58, 58);
            card.gameObject.SetActive(false);

            var soon = Img(content, "Soon", "Button/Button_Square06_Navy", Middle, 0, 0, cardW, cardH, new Color(.62f, .68f, .82f));
            Txt(soon.transform, "Mark", "?", 120, Middle, 0, 34, 180, 150, Hex("8fa6e8"));
            Txt(soon.transform, "Name", "SOON", 32, Bottom, 0, 62, cardW - 20, 44, Soft);
            soon.gameObject.SetActive(false);

            // ---- one button: wear it, or get it
            var wear = Img(page, "Wear", "Button/Button01_225_Yellow", Bottom, 0, 138, 720, 190);
            Press(wear);
            var text = Txt(wear.transform, "Label", "WEAR IT", 74, Middle, 0, 8, 670, 86);
            text.enableAutoSizing = true;
            text.fontSizeMin = 40;
            text.fontSizeMax = 74;
            var gems = Box(wear.transform, "Gems", Middle, 0, -38, 400, 60);
            var strip = gems.gameObject.AddComponent<HorizontalLayoutGroup>();
            strip.spacing = 12;
            strip.childAlignment = TextAnchor.MiddleCenter;
            strip.childControlWidth = strip.childControlHeight = strip.childForceExpandWidth = strip.childForceExpandHeight = false;
            Img(gems, "Icon", "UI_Etc/ResourceBar_Icon_Gem_Purple", Middle, 0, 0, 52, 56).preserveAspect = true;
            var count = Txt(gems, "Count", "150", 48, Middle, 0, 0, 140, 60, Color.white, Left);
            count.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            Shine(wear.transform, "Button/Button01_225_Yellow", 13, .45f);
            page.gameObject.SetActive(false);
        }
    }
}
