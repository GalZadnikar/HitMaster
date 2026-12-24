using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // What comes out of a pack or chest, in the style of the menu (GUI Pro). The cards wait face down in a row on top.
    // Each one flies to the middle, turns over, and takes over the screen in its hero's colour: the hero jumps out of the
    // frame, the amount counts up and runs into the bar towards the next upgrade. At the end all of them side by side.
    // Everything here is laid out 1080 wide, like the menu ("table" is scaled to fit the opening's own 720 canvas).
    public sealed partial class RewardOpening
    {
        /// <summary>Pictures and lettering, filled in by the editor (HitMaster > Dress Pack Opening).</summary>
        [Serializable]
        public class Skin
        {
            public TMP_FontAsset[] fonts = new TMP_FontAsset[0];
            [Tooltip("The size each font is made for: its outline is right at that size.")]
            public int[] fontSizes = new int[0];
            public Sprite cardBack, frame, window, plate, glow, rays, ring, star, bar, fill, fillReady, cards, coins, arrow, green, blue, yellow, purple, padlock;
        }
        public Skin skin = new Skin();

        const float CardW = 620, CardH = 800, SlotW = 118, SlotH = 152;
        static readonly Color Gold = Ink("FFB21F"), Deep = Ink("0A0F2E"), Soft = Ink("C9DCFF");

        sealed class CardView
        {
            public Drop drop;
            public Color color;
            public RectTransform root, body, front, back, face, title, get, icon, meter, fill, arrow, ready;
            public TMP_Text amount, count, note;
            public Image fillArt;
            public int shown = -1;
            public bool Meter => drop.hero >= 0 && drop.need > 0;
            public bool Full => Meter && drop.had + drop.quantity >= drop.need;
        }

        RectTransform table, tray, grid, buttons, ringArt, glowArt, raysArt;
        CardView view;
        readonly List<RectTransform> slots = new(), minis = new();
        readonly List<float> miniBorn = new();
        readonly List<CardView> summary = new();
        float arriveFor, flipAt, impactAt, settleAt, countFor, bump, flood;
        bool struck, settled, lastBig;
        int packsLeft, popped;
        Color spark = Color.white, tint = Color.white;
        /// <summary>The player chose OPEN NEXT on the last page.</summary>
        public bool Again { get; private set; }

        float Half => Mathf.Max(1280, 720 / lens.aspect) * .75f;
        float TopEdge => Half - (Screen.height - Screen.safeArea.yMax) / Mathf.Max(1, Screen.height) * Half * 2;
        float LowEdge => -Half + Screen.safeArea.yMin / Mathf.Max(1, Screen.height) * Half * 2;

        // ------------------------------------------------------------------ building blocks

        TMP_Text Letters(Transform parent, string value, float size, float x, float y, float w, Color color, float drawnAt = 0)
        {
            var txt = Box(parent, "Text", w, size * 1.25f, x, y).gameObject.AddComponent<TextMeshProUGUI>();
            if (drawnAt <= 0) drawnAt = size;
            for (int i = 0, best = -1; i < skin.fonts.Length && i < skin.fontSizes.Length; i++)
                if (best < 0 || Mathf.Abs(skin.fontSizes[i] - drawnAt) < Mathf.Abs(skin.fontSizes[best] - drawnAt))
                {
                    best = i;
                    txt.font = skin.fonts[i];
                }
            txt.fontSize = size;
            txt.alignment = TextAlignmentOptions.Center;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.raycastTarget = false;
            txt.color = color;
            txt.text = value;
            return txt;
        }

        static Image Art(Transform parent, string name, Sprite sprite, float w, float h, float x, float y, Color color)
        {
            var im = Box(parent, name, w, h, x, y).gameObject.AddComponent<Image>();
            im.sprite = sprite;
            im.color = color;
            im.raycastTarget = false;
            bool sliced = sprite && sprite.border != Vector4.zero;
            im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            im.preserveAspect = !sliced;
            return im;
        }

        /// <summary>The card's frame shows the rarity, the light around it the hero.</summary>
        static Color FrameOf(Drop drop) => Color.Lerp(DressOf(drop) != null ? SkinTiers.Of(DressOf(drop).tier).color : drop.hero >= 0 ? Rarities.Of(drop.hero).color : Gold, Color.white, .1f);
        /// <summary>The skin this card brings, null when it is anything else.</summary>
        static HeroSkin DressOf(Drop drop) => drop.Unlock ? Skins.Get(drop.hero) : null;
        static Color ColorOf(Drop drop) => drop.hero >= 0 ? HeroBackdrop.ColorOf(drop.hero) : Gold;

        void BuildTable()
        {
            table = Box(hud, "Table", 1080, 1920);
            table.localScale = Vector3.one / 1.5f;
            raysArt = Art(table, "Rays", skin.rays, 1700, 1700, 0, 70, Color.clear).rectTransform;
            glowArt = Art(table, "Glow", skin.glow, 1500, 1500, 0, 70, Color.clear).rectTransform;
            ringArt = Art(table, "Ring", skin.ring, 900, 900, 0, 70, Color.clear).rectTransform;
            tray = Box(table, "Tray", 1080, 200);
            grid = Box(table, "Cards", 1, 1);
            buttons = Box(table, "Buttons", 1080, 200);
        }

        CardView Build(Transform parent, Drop drop, bool withBack)
        {
            var v = new CardView { drop = drop, color = ColorOf(drop) };
            v.root = Box(parent, "Card", CardW, CardH);
            v.body = Box(v.root, "Body", CardW, CardH);
            v.front = Box(v.body, "Front", CardW, CardH);
            Art(v.front, "Frame", skin.frame, CardW, CardH, 0, 0, FrameOf(drop));
            const float low = -76, tall = 452, wide = 572;
            var window = Art(v.front, "Window", skin.window, wide, tall, 0, low + tall / 2, Color.white);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var back = Box(window.transform, "Rays", wide, tall).gameObject.AddComponent<HeroBackdrop>();
            back.color = v.color;
            if (drop.hero >= 0) back.Show(drop.hero);
            back.raycastTarget = false;
            Art(window.transform, "Light", skin.glow, 620, 620, 0, 0, new Color(1, 1, 1, .32f));
            // the picture is as wide as the window, so only the head stands out of the card
            bool hero = drop.hero >= 0;
            v.face = Art(v.front, "Face", drop.portrait, hero ? wide : 470, hero ? wide : 420, 0, 0, Color.white).rectTransform;
            v.face.pivot = new Vector2(.5f, 0);
            v.face.anchoredPosition = new Vector2(0, hero ? low : low + 16);
            Art(v.front, "Foot", skin.plate, wide, 286, 0, low - 143, Deep);
            v.title = Box(v.front, "Title", wide, 100, 0, low - (hero ? 72 : 58));
            var name = Letters(v.title, drop.title.ToUpperInvariant(), 92, 0, 0, wide - 30, Color.white);
            name.enableAutoSizing = true;
            name.fontSizeMin = 40;
            name.fontSizeMax = 92;
            v.get = Box(v.front, "Get", wide, 170, 0, low - (hero ? 200 : 194));
            v.icon = Art(v.get, "Icon", hero ? skin.cards : coinIcon, 124, 124, 0, 0, Color.white).rectTransform;
            v.amount = Letters(v.get, "", 150, 0, 0, 400, Ink("FFD63A"));
            if (hero)
            {
                // how rare the hero is, on the seam between its picture and its name
                var info = Rarities.Of(drop.hero);
                var dress = DressOf(drop);
                string rank = info.name;
                Color light = info.color, dark = info.dark;
                if (dress != null)
                {
                    // a skin: its kind, and whose it is
                    var kind = SkinTiers.Of(dress.tier);
                    rank = kind.name + " " + dress.hero.ToUpperInvariant();
                    light = kind.color;
                    dark = kind.dark;
                }
                var plate = Box(v.front, "Rarity", 330, 58, 0, low + 2).gameObject.AddComponent<UiShape>();
                plate.topLeft = plate.bottomRight = 14;
                plate.color = light;
                plate.bottom = Color.Lerp(light, dark, .55f);
                plate.raycastTarget = false;
                var word = Letters(plate.transform, rank, 44, 0, 1, 310, Color.white);
                word.enableAutoSizing = true;
                word.fontSizeMin = 24;
                word.fontSizeMax = 44;
                if (Champions.Get(drop.hero).rarity == Rarity.Legendary)
                {
                    var stars = Box(v.front, "Stars", CardW, CardH).gameObject.AddComponent<UiTwinkle>();
                    stars.color = Ink("FFF3C4");
                    stars.count = 11;
                    stars.size = 54;
                    stars.raycastTarget = false;
                }
            }
            var gloss = Art(v.front, "Gloss", skin.frame, CardW, CardH, 0, 0, Color.white);
            gloss.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var shine = Box(gloss.transform, "Shine", CardW, CardH).gameObject.AddComponent<UiShine>();
            shine.color = new Color(1, 1, .94f, .34f);
            shine.width = .22f;
            shine.lean = .3f;
            shine.every = 2.4f;
            shine.raycastTarget = false;

            if (v.Meter)
            {
                v.meter = Box(v.root, "Meter", CardW, 84, 0, -CardH / 2 - 78);
                var track = Art(v.meter, "Track", skin.bar, CardW, 80, 0, 0, Deep).rectTransform;
                v.fillArt = Art(track, "Fill", skin.fill, 0, 0, 0, 0, Color.white);
                v.fill = v.fillArt.rectTransform;
                v.fill.anchorMin = Vector2.zero;
                v.fill.offsetMin = new Vector2(4, 4);
                v.fill.offsetMax = new Vector2(-4, -4);
                v.count = Letters(track, "", 50, 0, 1, 460, Color.white);
                v.arrow = Art(v.meter, "Arrow", skin.green, 104, 100, CardW / 2 - 14, 0, Color.white).rectTransform;
                Art(v.arrow, "Up", skin.arrow, 28, 50, 0, 5, Color.white).rectTransform.localEulerAngles = Vector3.forward * 90;
                v.note = Letters(v.root, "", 42, 0, -CardH / 2 - 158, CardW, Soft);
                bool boost = PlayerProfile.NextIsBoost(drop.hero); // this upgrade brings a power-up
                v.ready = Art(v.root, "Ready", boost && skin.purple ? skin.purple : skin.green, boost ? 600 : 540, 92, 0, -CardH / 2 - 172, Color.white).rectTransform;
                Letters(v.ready, boost ? "POWER-UP READY!" : "UPGRADE READY!", 52, 0, 5, 580, Color.white);
                v.arrow.gameObject.SetActive(false);
                v.ready.gameObject.SetActive(false);
            }
            else if (drop.locked)
            {
                // cards for a hero the player doesn't have yet
                if (skin.padlock) Art(v.front, "Lock", skin.padlock, 104, 156, CardW / 2 - 78, CardH / 2 - 92, Color.white);
                int saved = drop.had + drop.quantity;
                v.note = Letters(v.root, withBack ? "LOCKED HERO:  <color=#FFD63A>" + saved + (saved == 1 ? " CARD" : " CARDS") + " SAVED</color>" : "LOCKED", 42, 0, -CardH / 2 - 60, CardW + 200, Soft);
            }
            if (withBack) v.back = Art(v.body, "Back", skin.cardBack, CardW, CardH, 0, 0, Color.white).rectTransform;
            return v;
        }

        /// <summary>Amount and bar with this many of the cards added.</summary>
        void Put(CardView v, int count)
        {
            if (v.shown == count) return;
            v.shown = count;
            v.amount.text = v.drop.Unlock ? (DressOf(v.drop) != null ? "NEW SKIN!" : "NEW HERO!") : "+" + count.ToString("N0");
            if (v.drop.Unlock)
            {
                v.icon.gameObject.SetActive(false);
                v.amount.fontSize = 100;
                return;
            }
            float w = v.amount.preferredWidth, all = w + 124 + 18;
            v.icon.anchoredPosition = new Vector2(62 - all / 2, 0);
            v.amount.rectTransform.anchoredPosition = new Vector2(all / 2 - w / 2, 0);
            if (!v.Meter) return;
            int have = v.drop.had + count, need = v.drop.need;
            v.fill.anchorMax = new Vector2(Mathf.Clamp(have / (float)need, .09f, 1), 1);
            v.fillArt.sprite = have >= need ? skin.fillReady : skin.fill;
            v.count.text = have + " / " + need;
            v.note.text = have >= need ? "" : need - have + " MORE TO UPGRADE";
        }

        // ------------------------------------------------------------------ the row on top

        Vector2 Slot(int i)
        {
            float step = Mathf.Min(140, 1040f / Mathf.Max(1, drops.Count));
            return new Vector2((i - (drops.Count - 1) * .5f) * step, 0);
        }

        void ClearTable()
        {
            foreach (var part in new[] { tray, grid, buttons })
                foreach (Transform child in part) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            slots.Clear();
            minis.Clear();
            miniBorn.Clear();
            summary.Clear();
            view = null;
            flood = 0;
        }

        void DealTray()
        {
            for (int i = 0; i < drops.Count; i++)
            {
                var at = Slot(i);
                slots.Add(Art(tray, "Waiting", skin.cardBack, SlotW, SlotH, at.x, at.y, Color.white).rectTransform);
            }
        }

        /// <summary>The card just seen shrinks back into its place, now face up.</summary>
        void Keep(CardView v, int slot)
        {
            var mini = Art(tray, "Seen", skin.frame, SlotW, SlotH, 0, 0, FrameOf(v.drop));
            var window = Art(mini.transform, "Window", skin.window, SlotW - 14, SlotH - 24, 0, 5, Color.white);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var back = Box(window.transform, "Rays", SlotW, SlotH).gameObject.AddComponent<HeroBackdrop>();
            back.color = v.color;
            if (v.drop.hero >= 0) back.Show(v.drop.hero);
            Art(window.transform, "Face", v.drop.portrait, 140, 140, 0, 6, Color.white);
            Letters(mini.transform, "+" + v.drop.quantity, 44, 0, -SlotH / 2 + 24, SlotW + 30, Ink("FFD63A"));
            minis.Add(mini.rectTransform);
            miniBorn.Add(clock);
            v.root.gameObject.SetActive(false);
            Destroy(v.root.gameObject);
        }

        // ------------------------------------------------------------------ one card

        void ShowCard()
        {
            if (index == 0) DealTray();
            age = 0;
            advance = 10;
            phase = Phase.Reveal;
            view = Build(grid, drops[index], true);
            // the best one comes last and keeps you waiting a moment
            lastBig = (drops.Count > 1 && index == drops.Count - 1) || view.drop.Unlock;
            arriveFor = .3f;
            flipAt = arriveFor + (lastBig ? .7f : .06f);
            impactAt = flipAt + .15f;
            countFor = Mathf.Clamp(view.drop.quantity * .1f, .2f, .8f);
            settleAt = impactAt + .3f + countFor + .12f;
            struck = settled = false;
            bump = 10;
            slots[index].gameObject.SetActive(false);
            status.text = heading.text = counter.text = "";
            hint.text = "";
            Play(chime, .7f);
            AnimateCards();
        }

        void AnimateReveal()
        {
            float t = age, after = t - impactAt;
            if (!struck && after >= 0)
            {
                struck = true;
                advance = 0;
                spark = tint = view.color;
                Play(burst, lastBig ? 1f : 1.15f + .05f * index);
                sound.PlayOneShot(impact, .5f);
                if (lastBig) fanfareSource.PlayOneShot(fanfare, .5f);
                Haptics.Play(lastBig ? HapticKind.Heavy : HapticKind.Medium);
            }

            // ---- in from the row, a held breath, over it goes
            float come = Ease(t / arriveFor), wait = Mathf.Clamp01((t - arriveFor) / Mathf.Max(.01f, flipAt - arriveFor));
            float strain = lastBig && !struck ? wait * wait : 0;
            float turn = Mathf.SmoothStep(0, 1, (t - flipAt) / .26f);
            float punch = struck ? .13f * Mathf.Exp(-8 * after) * Mathf.Cos(20 * after) : 0;
            float sway = Mathf.Clamp01(after * 2);
            var home = new Vector2(0, 70);
            view.root.anchoredPosition = Vector2.Lerp(tray.anchoredPosition + Slot(index), home, come) + Vector2.up * (Mathf.Sin(clock * 2.1f) * 7 * sway);
            view.root.localScale = Vector3.one * (Mathf.Lerp(SlotW / CardW, 1.04f, come) + .1f * strain + .06f * turn + punch);
            view.body.localRotation = Quaternion.Euler(Mathf.Cos(clock * 1.3f) * 3 * sway, (turn < .5f ? 180 * turn : 180 * (turn - 1)) + Mathf.Sin(clock * 1.6f) * 6 * sway,
                -14 * (1 - come) + Mathf.Sin(t * 74) * 2.4f * strain);
            view.back.gameObject.SetActive(turn < .5f);
            view.front.gameObject.SetActive(turn >= .5f);

            // ---- hero, name, amount, bar: one after the other
            float jump = Bounce((after - .02f) / .36f);
            view.face.localScale = new Vector3(Mathf.Max(.01f, .55f + .45f * jump), Mathf.Max(.01f, jump * (1 + .012f * Mathf.Sin(clock * 3))), 1);
            view.title.localScale = Vector3.one * Mathf.Max(.01f, Bounce((after - .12f) / .26f));
            float counted = Mathf.Clamp01((after - .3f) / countFor);
            int show = after < .3f ? 0 : view.drop.Unlock ? 1 : Mathf.Clamp(Mathf.CeilToInt(view.drop.quantity * counted), 1, view.drop.quantity);
            if (show != view.shown)
            {
                bool tick = show > 0 && bump > .06f;
                Put(view, show);
                if (tick)
                {
                    bump = 0;
                    Play(chime, 1 + .5f * counted);
                    Haptics.Play(HapticKind.Light);
                }
            }
            bump += Time.unscaledDeltaTime;
            view.get.localScale = Vector3.one * (show == 0 ? .01f : 1 + .28f * Mathf.Clamp01(1 - bump / .16f));
            if (view.Meter)
            {
                view.meter.localScale = Vector3.one * Mathf.Max(.01f, Bounce((after - .2f) / .26f));
                view.note.alpha = Mathf.Clamp01((after - .35f) * 5);
            }
            else if (view.note) view.note.alpha = Mathf.Clamp01((after - .35f) * 5);
            if (!settled && t >= settleAt)
            {
                settled = true;
                hint.text = "TAP TO CONTINUE";
                if (view.Full)
                {
                    view.ready.gameObject.SetActive(true);
                    view.arrow.gameObject.SetActive(true);
                    Play(chime, 1.6f);
                    Haptics.Play(HapticKind.Success);
                }
            }
            if (settled && view.Full)
            {
                float s = t - settleAt;
                view.ready.localScale = Vector3.one * (s < .2f ? Mathf.Lerp(2.1f, 1, Ease(s / .2f)) : 1 + .025f * Mathf.Sin(clock * 6));
                view.arrow.localScale = Vector3.one * Mathf.Max(.01f, Bounce(s / .3f));
                view.arrow.anchoredPosition = new Vector2(CardW / 2 - 14, 7 * Mathf.Abs(Mathf.Sin(clock * 4)));
            }

            // ---- light: a glow that gives the colour away, then a ring and the whole screen
            float light = struck ? .75f + .1f * Mathf.Sin(clock * 3) : .8f * strain;
            Paint(glowArt, Color.Lerp(view.color, Color.white, .45f), light);
            Paint(raysArt, Color.Lerp(view.color, Color.white, .6f), struck ? .34f * Mathf.Clamp01(after * 4) : 0);
            raysArt.localRotation = Quaternion.Euler(0, 0, clock * -11);
            raysArt.localScale = Vector3.one * (1 + .25f * Mathf.Exp(-5 * Mathf.Max(0, after)));
            Paint(ringArt, Color.Lerp(view.color, Color.white, .7f), struck ? 1 - Ease(after / .5f) : 0);
            ringArt.localScale = Vector3.one * (.5f + 1.9f * Ease(after / .5f));
            flood = struck ? Mathf.Lerp(.25f, 1, Ease(after / .3f)) : Mathf.MoveTowards(flood, .2f, Time.unscaledDeltaTime * 3);
        }

        static void Paint(RectTransform what, Color color, float alpha)
        {
            color.a = alpha;
            what.GetComponent<Image>().color = color;
        }

        // ------------------------------------------------------------------ all of them

        void Summary()
        {
            ClearTable();
            phase = Phase.Summary;
            age = advance = 0;
            popped = 0;
            spark = tint = Ink("3F6BFF");
            flood = 1;
            int n = drops.Count, cards = 0;
            foreach (var d in drops) if (d.hero >= 0) cards += d.quantity;
            heading.text = cards > 0 ? cards + (cards == 1 ? " CARD!" : " CARDS!") : "REWARDS";
            status.text = "YOU GOT";
            counter.text = "";
            hint.text = preview ? "OPEN AGAIN" : "";
            controls.gameObject.SetActive(preview);

            int cols = n <= 1 ? 1 : n <= 4 ? 2 : 3, rows = Mathf.Max(1, Mathf.CeilToInt(n / (float)cols));
            const float cellW = 672, cellH = 1050;
            float scale = Mathf.Min(.82f, 1050 / (cols * cellW), (TopEdge - LowEdge - 590) / (rows * cellH));
            for (int i = 0; i < n; i++)
            {
                var v = Build(grid, drops[i], false);
                Put(v, v.drop.quantity);
                if (v.note && !drops[i].locked) v.note.text = "";
                if (v.Full) v.arrow.gameObject.SetActive(true);
                int line = i / cols, here = Mathf.Min(cols, n - line * cols);
                v.root.anchoredPosition = new Vector2((i % cols - (here - 1) * .5f) * cellW, ((rows - 1) * .5f - line) * cellH + 10) * scale;
                v.root.localScale = Vector3.one * .001f;
                v.shown = -2 - i; // painted for good
                summary.Add(v);
            }
            summaryScale = scale;
            if (!preview) DealButtons();
            Play(burst, 1.25f);
            Haptics.Play(HapticKind.Success);
        }
        float summaryScale;

        /// <summary>In the same places as INVITE and PLAY on the home screen.</summary>
        void DealButtons()
        {
            void Button(string label, Sprite sprite, float x, float w, float size)
            {
                var b = Art(buttons, label, sprite, w, 176, x, 0, Color.white);
                Letters(b.transform, label, size, 0, 8, w - 30, Color.white);
            }
            if (packsLeft > 0)
            {
                Button("DONE", skin.blue, -342, 348, 66);
                Button("OPEN NEXT  (" + packsLeft + ")", skin.yellow, 184, 664, 76);
            }
            else Button("CONTINUE", skin.green, 0, 664, 84);
        }

        /// <summary>Which button is under the finger: -1 none, 0 the first, 1 the second. 'p' in the 720 canvas.</summary>
        int ButtonAt(Vector2 p)
        {
            p = p * 1.5f - buttons.anchoredPosition;
            for (int i = 0; i < buttons.childCount; i++)
            {
                var b = (RectTransform)buttons.GetChild(i);
                if (!b.gameObject.activeSelf) continue;
                if (Mathf.Abs(p.x - b.anchoredPosition.x) < b.sizeDelta.x / 2 + 10 && Mathf.Abs(p.y) < b.sizeDelta.y / 2 + 16) return b.name.StartsWith("OPEN") ? 1 : 0;
            }
            return -1;
        }

        void AnimateSummary()
        {
            for (int i = 0; i < summary.Count; i++)
            {
                float t = age - .1f * i;
                var v = summary[i];
                v.root.localScale = Vector3.one * Mathf.Max(.001f, summaryScale * Bounce(t / .34f));
                v.body.localRotation = Quaternion.Euler(0, Mathf.Sin(clock * 1.4f + i) * 4, 0);
                if (v.arrow && v.arrow.gameObject.activeSelf) v.arrow.anchoredPosition = new Vector2(CardW / 2 - 14, 9 * Mathf.Abs(Mathf.Sin(clock * 4)));
                if (t < 0 || popped != i) continue;
                popped++;
                Play(chime, .95f + .1f * i);
                Haptics.Play(HapticKind.Light);
            }
            buttons.localScale = Vector3.one * Mathf.Max(.001f, Bounce((age - .1f * summary.Count - .1f) / .3f));
            Paint(glowArt, Color.white, 0);
            Paint(raysArt, Color.white, 0);
            Paint(ringArt, Color.white, 0);
            flood = 1;
        }

        // ------------------------------------------------------------------ every frame

        void AnimateCards()
        {
            bool open = phase == Phase.Reveal || phase == Phase.Summary;
            table.gameObject.SetActive(open);
            if (!open) { flood = 0; tint = accents[tier]; spark = accents[tier]; }
            else
            {
                tray.anchoredPosition = new Vector2(0, TopEdge - 110);
                buttons.anchoredPosition = new Vector2(0, LowEdge + 150);
                table.anchoredPosition = advance < .28f && phase == Phase.Reveal ? new Vector2(Mathf.Sin(clock * 91), Mathf.Cos(clock * 77)) * (11 * (1 - advance / .28f)) : Vector2.zero;
                if (phase == Phase.Reveal && view != null) AnimateReveal();
                else if (phase == Phase.Summary) AnimateSummary();
                float drop = Ease((index > 0 ? 1 : age / .3f));
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].gameObject.activeSelf) slots[i].localScale = Vector3.one * drop;
                for (int i = 0; i < minis.Count; i++)
                {
                    float k = Ease((clock - miniBorn[i]) / .34f), land = clock - miniBorn[i] - .3f;
                    minis[i].anchoredPosition = Vector2.Lerp(new Vector2(0, 70) - tray.anchoredPosition, Slot(i), k);
                    minis[i].localScale = Vector3.one * (Mathf.Lerp(CardW / SlotW * 1.1f, 1, k) + (land > 0 && land < .18f ? .16f * Mathf.Sin(land / .18f * Mathf.PI) : 0));
                }
            }
            sky.SetFloat("_Flood", flood);
            if (open) sky.SetColor("_Tint", tint);
        }
    }
}
