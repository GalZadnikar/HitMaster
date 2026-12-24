using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The quests page, in the same parts as the rank and season pages: a banner, a list that scrolls, CLAIM ALL.
    internal static partial class ProLobby
    {
        /// <summary>In the order of QuestGoal.</summary>
        static readonly string[] QuestPictures =
        {
            "Icon_Battle", "Icon_Crown", "Icon_Target", "Icon_Sword", "Icon_BoxingGloves", "Icon_Booster", "Icon_Hammer", "Icon_Star_Red", "Icon_Clan", "Icon_Shield", "Icon_Cards",
            "Assets/_Project/Art/Breakwater/Calendar.png",      // drawn by Tools/draw_calendar.py
        };

        static Sprite[] QuestSprites()
        {
            var sprites = new Sprite[QuestPictures.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                bool own = QuestPictures[i].StartsWith("Assets/");
                if (own) AsSprite(QuestPictures[i]);
                sprites[i] = Spr(own ? QuestPictures[i] : "Icon_ItemIcons/128/" + QuestPictures[i]);
            }
            return sprites;
        }

        static void MenuQuests(Transform page)
        {
            var back = Rays(page, "Back", Hex("2b67a8"));
            back.rectTransform.offsetMin = new Vector2(0, -300);
            back.rectTransform.offsetMax = new Vector2(0, 300);
            back.raycastTarget = true;

            // ---- how far today is, and the bonus for all of it
            var banner = Plate(page, "Banner", Top, 0, -300, 1032, 250, Hex("27429f"), Hex("142566"), 0, 0, 8, 8, 6);
            var scroll = Img(banner.transform, "Picture", "Icon_ItemIcons/256/Icon_Quest", Middle, -392, 6, 246, 246);
            scroll.gameObject.AddComponent<UiFloat>();
            Txt(banner.transform, "Title", "DAILY QUESTS", 74, Middle, -26, 66, 500, 88, Color.white, Left);
            Txt(banner.transform, "Note", "FINISH ALL 5 FOR A BONUS", 34, Middle, -26, 6, 500, 44, Sky, Left);
            var bar = Bar(banner.transform, "Bar", Middle, -26, -62, 500, 64, "Slider/Slider_Level01_Fill_Yellow", .4f);
            Txt(bar, "Count", "2 / 5", 40, Middle, 0, 1, 400, 52);
            var bonus = ClaimCell(banner.transform, "Bonus", 372, 0, 248, 206);
            Img(bonus, "Icon", "UI_Etc/ResourceBar_Icon_Gem_Purple", Middle, -52, 34, 100, 108).preserveAspect = true;
            Txt(bonus, "Amount", "5", 76, Middle, 52, 34, 110, 90, Yellow);
            Txt(bonus, "Name", "BONUS", 36, Middle, 0, -56, 220, 46, Soft);
            ClaimLabel(bonus, 0, -54, 212, 72, 40);
            Collected(bonus, 0, 32, 130);

            // ---- the quests
            var content = PlainList(page, 446, 236, 14);
            ShopHead(content, "Today", "TODAY", null, true);
            ShopHead(content, "Week", "THIS WEEK", null, true);
            ShopHead(content, "Month", "THIS MONTH", null, true);
            var row = ClaimCell(content, "Row", 0, 0, 1032, 152);
            var tile = Frame(row, "Tile", Middle, -430, 4, 122, 118, Hex("0a1440"));
            Img(tile.transform, "Picture", "Icon_ItemIcons/128/Icon_Battle", Middle, 0, 0, 106, 106).preserveAspect = true;
            var title = Txt(row, "Title", "FINISH 2 DUELS", 48, Middle, -58, 41, 590, 58, Color.white, Left);
            title.enableAutoSizing = true;
            title.fontSizeMin = 30;
            title.fontSizeMax = 48;
            var have = Bar(row, "Bar", Middle, -58, -28, 590, 54, "Slider/Slider_Level01_Fill_Yellow", .5f);
            Txt(have, "Count", "0 / 2", 36, Middle, 0, 1, 460, 46);
            ClaimLabel(row, -58, -29, 590, 68, 44);
            Frame(row, "Prize", Middle, 378, 4, 244, 118, Hex("0a1440"));
            Img(row, "Icon", "UI_Etc/ResourceBar_Icon_Coin", Middle, 316, 5, 98, 98).preserveAspect = true;
            Txt(row, "Amount", "50", 56, Middle, 426, 5, 126, 70, Yellow);
            Collected(row, 378, 6, 112);
            row.gameObject.SetActive(false);

            var all = Img(page, "Claim", "Button/Button01_225_Green", Bottom, 0, 122, 1032, 166);
            Press(all);
            Txt(all.transform, "Label", "CLAIM ALL", 70, Middle, 0, 8, 960, 88);
        }

        /// <summary>A navy cell that turns gold and glows while its reward waits (MetaMenu.PaintClaim).</summary>
        static Transform ClaimCell(Transform parent, string name, float x, float y, float w, float h)
        {
            var cell = Img(parent, name, "Button/Button_Square06_Navy", Middle, x, y, w, h);
            Press(cell);
            cell.gameObject.AddComponent<CanvasGroup>();
            Img(cell.transform, "Ready", "Frame/CardFrame07_Focus", Middle, 0, 2, w + 34, h + 32).type = Image.Type.Sliced;
            return cell.transform;
        }

        /// <summary>
        /// What a cell gets once its reward was collected (MetaMenu.Taken): a shade in the cell's own shape over everything in it, so it
        /// is dark but solid, and a bright check mark on top, beside the reward or in its place.
        /// </summary>
        static void Collected(Transform cell, float x, float y, float size, float dark = .7f)
        {
            var own = cell.GetComponent<Image>();
            var shade = Img(cell, "Shade", null, Middle, 0, 0, own.rectTransform.sizeDelta.x, own.rectTransform.sizeDelta.y, new Color(.012f, .035f, .13f, dark));
            shade.sprite = own.sprite;
            shade.type = Image.Type.Sliced;
            shade.preserveAspect = false;
            shade.gameObject.SetActive(false);
            Img(cell, "Done", "UI_Etc/Toggle01_Check_Green", Middle, x, y, size, size);
        }

        static void ClaimLabel(Transform cell, float x, float y, float w, float h, int size)
        {
            var claim = Img(cell, "Claim", "Button/Button01_175_Green", Middle, x, y, w, h);
            Txt(claim.transform, "Label", "CLAIM", size, Middle, 0, 4, w - 20, h - 14);
            var alive = claim.gameObject.AddComponent<UiAlive>();
            alive.breathe = .035f;
            alive.shakeDegrees = 0;
        }

        /// <summary>A list that scrolls between 'top' and 'bottom'.</summary>
        static RectTransform PlainList(Transform page, float top, float bottom, float spacing)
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
            list.padding = new RectOffset(0, 0, 14, 40);
            list.spacing = spacing;
            list.childAlignment = TextAnchor.UpperCenter;
            list.childControlWidth = list.childControlHeight = list.childForceExpandWidth = list.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;
            return content;
        }
    }
}
