using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Hero cards for the menus and the match screens, all drawn by CardShape. Two kinds in one style:
    // HeroCard = the card out of a pack with its blade and field, where there is something to read (heroes page, loading screen);
    // PictureCard = nearly all picture, where the look is what counts (skins, season pass, picker after a K.O., result).
    // The user's rule (24 Dec 2026): the cut corners, dots and colours are a style, not one card that is forced on every screen.
    internal static partial class ProLobby
    {
        /// <summary>The sizes of a card. Everything that is not given follows from its width, like on the large card out of a pack (620 wide).</summary>
        struct CardSize
        {
            public float w, h;
            /// <summary>Height of the blade's upper edge at the left end, from the card's lower edge.</summary>
            public float left;
            /// <summary>Detail: 1 = as thick as on the large card.</summary>
            public float k;
            public float blade;
            /// <summary>How far the head may reach over the window's upper edge, and the weapon over the card's side.</summary>
            public float above, over;
            /// <summary>The blade climbs this much per pixel (the large card: 0.139).</summary>
            public float climb;
        }

        /// <summary>
        /// The card with its background, the hero and the blade with the word of the rarity: children "Selected" (optional), "Art/Rays",
        /// "Pop/Face", "Blade", "Rarity", "Gems", "Shine" and "Stars", dressed by HeroBackdrop.On, HeroPop.On and RarityFrame.On.
        /// 'team' = the frame has this colour for good, only the blade shows the rarity.
        /// </summary>
        static CardShape HeroCard(Transform parent, string name, Vector2 anchor, float x, float y, CardSize size, CardInk? team = null, bool focus = false, bool rare = true)
        {
            float k = size.k > 0 ? size.k : size.w / 620f, climb = size.climb > 0 ? size.climb : .139f;
            var card = Box(parent, name, anchor, x, y, size.w, size.h).gameObject.AddComponent<CardShape>();
            card.raycastTarget = false;
            card.cut = 64 * k;
            card.round = 26 * k;
            card.line = Mathf.Max(3.5f, 8 * k);
            card.rim = 20 * k;
            card.gap = Mathf.Max(3f, 7 * k);
            card.lip = 9 * k;
            card.foot = 13 * k;
            card.left = size.left;
            card.right = size.left + size.w * climb;
            card.blade = size.blade > 0 ? size.blade : 62 * k;
            card.frame = team ?? CardInk.Step(0);
            card.slash = CardInk.Step(0);
            if (focus)
            {
                var light = Part(card, "Selected", CardPart.Kind.Focus);
                light.color = Hex("6fe9ff");
            }

            // from under the blade's lower end up to the frame
            float low = card.left - 34 * k;
            var art = Stretch(card.transform, "Art", card.Edge, low, card.Edge, card.Edge);
            var rays = Stretch(art, "Rays").gameObject.AddComponent<HeroBackdrop>();
            rays.color = HeroBackdrop.ColorOf(0);
            rays.raycastTarget = false;
            rays.comic = true;
            rays.card = card;
            var stand = Stretch(card.transform, "Pop", card.Edge, low, card.Edge, card.Edge);
            var face = Img(stand, "Face", null, Bottom, 0, 0, 100, 100);
            face.rectTransform.pivot = new Vector2(.5f, 0);
            face.preserveAspect = true;
            face.gameObject.AddComponent<HeroCut>().card = card;
            var pop = stand.gameObject.AddComponent<HeroPop>();
            pop.window = stand;
            pop.above = size.above;
            pop.over = size.over;

            var blade = Part(card, "Blade", CardPart.Kind.Blade);
            float b = card.Scale;
            var look = card.gameObject.AddComponent<RarityFrame>();
            look.card = card;
            look.blade = blade;
            look.bladeOnly = team != null;
            blade.cuts = card.Edge + 26 * b;
            if (rare)
            {
                look.label = Txt(card.transform, "Rarity", "COMMON", Mathf.RoundToInt(52 * b), Middle, 0, 0, size.w * .6f, 66 * b, Color.white, Left);
                look.label.rectTransform.pivot = new Vector2(0, .5f);
                look.label.gameObject.AddComponent<TextLean>().lean = .12f;
                Ride(card, look.label.rectTransform, card.Edge + 22 * b, 32 * b);
            }
            Part(card, "Gems", CardPart.Kind.Gems);
            Legendary(card, look, size.w);
            return card;
        }

        struct PictureSize
        {
            public float w, h;
            /// <summary>Where the hero's picture begins over the card's lower edge; up to there the shade is quite dark, and it ends at 'fade'.</summary>
            public float feet, fade;
            /// <summary>Detail: 1 = as thick as on the large card.</summary>
            public float k;
            public float above, over;
        }

        /// <summary>
        /// A card that is nearly all picture: a thin frame in the colour of the rarity (or of the team), the comic picture, the hero as large
        /// as the card allows, and a soft shade at his feet for a name. Children: "Selected" (optional), "Art/Rays", "Pop/Face", "Fade", "Shine", "Stars".
        /// </summary>
        static CardShape PictureCard(Transform parent, string name, Vector2 anchor, float x, float y, PictureSize size, CardInk? team = null, bool focus = false)
        {
            float k = size.k > 0 ? size.k : size.w / 620f;
            var card = Box(parent, name, anchor, x, y, size.w, size.h).gameObject.AddComponent<CardShape>();
            card.raycastTarget = false;
            card.cut = 60 * k;
            card.round = 26 * k;
            card.line = Mathf.Max(3.5f, 7 * k);
            card.rim = 15 * k;
            card.gap = Mathf.Max(2.5f, 5 * k);
            card.lip = 8 * k;
            card.foot = 12 * k;
            card.left = card.right = card.blade = 0;
            card.frame = card.slash = team ?? CardInk.Step(0);
            if (focus) Part(card, "Selected", CardPart.Kind.Focus).color = Hex("6fe9ff");
            var art = Stretch(card.transform, "Art", card.Edge, card.Edge, card.Edge, card.Edge);
            var rays = Stretch(art, "Rays").gameObject.AddComponent<HeroBackdrop>();
            rays.color = HeroBackdrop.ColorOf(0);
            rays.raycastTarget = false;
            rays.comic = true;
            rays.card = card;
            var stand = Stretch(card.transform, "Pop", card.Edge, size.feet, card.Edge, card.Edge);
            var face = Img(stand, "Face", null, Bottom, 0, 0, 100, 100);
            face.rectTransform.pivot = new Vector2(.5f, 0);
            face.preserveAspect = true;
            face.gameObject.AddComponent<HeroCut>().card = card;
            var pop = stand.gameObject.AddComponent<HeroPop>();
            pop.window = stand;
            pop.above = size.above;
            pop.over = size.over;
            pop.smallest = 1.06f;
            pop.largest = 1.5f;
            pop.weapon = .3f;       // the face comes first
            var shade = Part(card, "Fade", CardPart.Kind.Fade);
            shade.solid = size.feet;
            shade.high = size.fade;
            var look = card.gameObject.AddComponent<RarityFrame>();
            look.card = card;
            look.bladeOnly = team != null;
            Legendary(card, look, size.w);
            return card;
        }

        /// <summary>What only legendary ones have: two sparks that run around the frame, a light that slides over the card, stars on its edge.</summary>
        static void Legendary(CardShape card, RarityFrame look, float w)
        {
            var shine = Stretch(card.transform, "Shine").gameObject.AddComponent<CardShine>();
            shine.card = card;
            shine.color = new Color(1, 1, .92f, .2f);
            shine.width = .2f;
            shine.round = 2.6f;
            shine.raycastTarget = false;
            var glitter = Stretch(card.transform, "Stars").gameObject.AddComponent<UiTwinkle>();
            glitter.color = Hex("fff3c4");
            glitter.size = Mathf.Clamp(w * .085f, 14, 34);
            glitter.raycastTarget = false;
            look.legendary = new[] { shine.gameObject, glitter.gameObject };
            shine.gameObject.SetActive(false);
            glitter.gameObject.SetActive(false);
        }

        /// <summary>A line in the shade at the foot of a picture card.</summary>
        static TextMeshProUGUI PictureText(CardShape card, string name, string value, int size, float y, Color? color = null)
        {
            var text = Txt(card.transform, name, value, size, Bottom, 0, y, card.rectTransform.sizeDelta.x - card.Edge * 2 - 10, size * 1.25f, color);
            text.enableAutoSizing = true;
            text.fontSizeMin = size * .55f;
            text.fontSizeMax = size;
            return text;
        }

        static CardPart Part(CardShape card, string name, CardPart.Kind kind)
        {
            var part = Stretch(card.transform, name).gameObject.AddComponent<CardPart>();
            part.kind = kind;
            part.card = card;
            part.raycastTarget = false;
            return part;
        }

        /// <summary>Lies on the blade or runs along with it: from its upper left end this far along and down.</summary>
        static void Ride(CardShape card, RectTransform what, float along, float down)
        {
            ArrayUtility.Add(ref card.riders, new CardShape.Rider { what = what, along = along, down = down });
            card.Settle();
        }

        /// <summary>The hero's name under the blade, leaning like the logo. 'down' = from the blade's lower edge to its middle.</summary>
        static TextMeshProUGUI CardName(CardShape card, int size, float w, float down, float inset = 0)
        {
            var name = Txt(card.transform, "Name", "HERO", size, Middle, 0, 0, w, size * 1.2f, Color.white, Left);
            name.enableAutoSizing = true;
            name.fontSizeMin = size * .5f;
            name.fontSizeMax = size;
            name.rectTransform.pivot = new Vector2(0, .5f);
            name.gameObject.AddComponent<TextLean>();
            Ride(card, name.rectTransform, card.Edge + 12 + inset, card.blade + down);
            return name;
        }

        /// <summary>
        /// The one bar at the foot of a hero's card, for everything there is to say: "Fill" and "Count" for his cards, "Price" for a hero the
        /// player does not have, and a sign at its left end: "Arrow", "Star" (with "Boost", what moves then), "Lock" or "Ticket".
        /// MetaMenu.PaintBar switches between them.
        /// </summary>
        static RectTransform CardBar(Transform parent, float x, float y, float w, float h)
        {
            var bar = Bar(parent, "Cards", Bottom, x, y, w, h, BarFills[0], .5f);
            var boost = Stretch(bar, "Boost", 3, 3, 3, 3).gameObject.AddComponent<UiPowerUp>();
            boost.color = Hex("e88bff");
            boost.raycastTarget = false;
            boost.bar = bar;
            boost.word = Txt(bar, "Count", "0 / 5", 28, Middle, 6, 1, w - 40, h);
            var price = Stretch(bar, "Price", h * .5f);     // the middle of what the lock leaves free
            Centred(price, "UI_Etc/ResourceBar_Icon_Coin", h * .86f, "900", 30, Color.white, 0);
            price.GetComponent<HorizontalLayoutGroup>().spacing = 8;

            var arrow = Box(bar, "Arrow", Vector2.up * .5f, 4, 2, h * 1.06f, h * 1.24f).gameObject.AddComponent<UiArrow>();
            arrow.color = Hex("7dff3f");
            arrow.low = Hex("1fae17");
            arrow.raycastTarget = false;
            arrow.gameObject.AddComponent<UiFloat>().tilt = 0;
            arrow.GetComponent<UiFloat>().up = 3;
            arrow.GetComponent<UiFloat>().speed = .9f;
            boost.star = Img(bar, "Star", "Icon_ItemIcons/128/Icon_Star", Vector2.up * .5f, 4, 2, h * 1.7f, h * 1.7f).rectTransform;
            Padlock(bar, h);
            Img(bar, "Coin", "UI_Etc/ResourceBar_Icon_Coin", Vector2.up * .5f, 4, 2, h * 1.48f, h * 1.48f);     // he can be bought
            Img(bar, "Ticket", PassTicket, Vector2.up * .5f, 8, 2, h * 1.36f, h * 1.16f).preserveAspect = true;
            return bar;
        }

        /// <summary>The lock at the left end of a bar, as large as the arrow of an upgrade.</summary>
        static UiLock Padlock(Transform bar, float h)
        {
            var padlock = Box(bar, "Lock", Vector2.up * .5f, 4, 3, h * 1.04f, h * 1.26f).gameObject.AddComponent<UiLock>();
            padlock.raycastTarget = false;
            return padlock;
        }
        static readonly string[] BarFills = { "Slider/Slider_Level01_Fill_Blue", "Slider/Slider_Level01_Fill_Green", "Slider/Slider_Level01_Fill_White", "Slider/Slider_Level01_Fill_Yellow" };

        /// <summary>Small yellow words at the right end of the blade, in the place of its cuts: who plays the hero, or which hero it is.</summary>
        static TextMeshProUGUI BladeNote(CardShape card, string name, string value, float w)
        {
            float b = card.Scale;
            var note = Txt(card.transform, name, value, Mathf.RoundToInt(48 * b), Middle, 0, 0, w, 62 * b, Yellow, TextAlignmentOptions.Right);
            note.enableAutoSizing = true;
            note.fontSizeMin = 14;
            note.fontSizeMax = Mathf.RoundToInt(48 * b);
            note.rectTransform.pivot = new Vector2(1, .5f);
            note.gameObject.AddComponent<TextLean>().lean = .12f;
            var look = card.GetComponent<RarityFrame>();
            look.cuts = false;
            look.blade.cuts = 0;
            Ride(card, note.rectTransform, card.rectTransform.rect.width - card.Edge - 12 * b, 32 * b);
            return note;
        }

        /// <summary>
        /// Where the picture ends above and at both sides, in parts of it, and which side of him a card may cut off: the one without a weapon.
        /// </summary>
        internal static void Measure(string path, out float head, out Vector2 sides)
        {
            head = HeadOf(path);
            sides = new Vector2(0, 1);
            if (!System.IO.File.Exists(path)) return;
            var picture = new Texture2D(2, 2);
            picture.LoadImage(System.IO.File.ReadAllBytes(path));
            var pixels = picture.GetPixels32();
            int w = picture.width, h = picture.height;
            Object.DestroyImmediate(picture);
            bool Solid(int x)
            {
                int n = 0;
                for (int y = h / 6; y < h; y++) if (pixels[y * w + x].a > 128) n++;    // sparks of a spell don't count
                return n >= 10;
            }
            for (int x = 0; x < w; x++) if (Solid(x)) { sides.x = x / (float)w; break; }
            for (int x = w - 1; x >= 0; x--) if (Solid(x)) { sides.y = (x + 1f) / w; break; }
        }

        internal static void MeasureSkin(HeroSkin skin)
        {
            Measure(HitMasterBuilder.SkinCardDir + skin.id + ".png", out skin.cardHead, out skin.cardSides);
            skin.faceHead = HeadOf(HitMasterBuilder.SkinCardDir + skin.id + "_face.png");
        }

        /// <summary>The measures of all heroes and skins for their cards and round pictures. Build Main Menu runs it too.</summary>
        [MenuItem("HitMaster/Art/Measure the hero pictures for the cards")]
        public static void MeasureHeroes()
        {
            var roster = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include);
            if (roster)
            {
                for (int i = 0; i < roster.list.Length; i++)
                {
                    var def = roster.list[i];
                    Measure(CardArt + def.displayName + ".png", out def.cardHead, out def.cardSides);
                    def.faceHead = HeadOf("Assets/_Project/Art/Breakwater/LeagueUI/" + def.displayName + ".png");
                    // Frost throws with the other hand; the legendary floats in the middle
                    def.cardCut = i == 5 ? -1 : def.rarity == Rarity.Legendary ? 0 : 1;
                }
                EditorUtility.SetDirty(roster);
            }
            var book = AssetDatabase.LoadAssetAtPath<SkinBook>(HitMasterBuilder.BookPath);
            if (!book) return;
            foreach (var skin in book.list) MeasureSkin(skin);
            EditorUtility.SetDirty(book);
            AssetDatabase.SaveAssetIfDirty(book);
        }
    }
}
