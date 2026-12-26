using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Everything the Arena mode shows on the screen, made from code with the menu's letters and pictures (BrawlKit). It lies in the match's
    /// canvas over the sticks. This part: the teams on top, the words in the middle, the gates between base and fight, and the small helpers.
    /// Other parts: BrawlUi.Cards.cs (the base: cards, tokens, clock), BrawlUi.Pages.cs (loading, result, the match menu and the quick chat).
    /// </summary>
    public partial class BrawlUi : MonoBehaviour
    {
        BrawlMatch _m;
        BrawlKit K => _m.kit;
        RectTransform _root, _safe;

        static readonly Color Navy = new Color(0.055f, 0.085f, 0.25f), Deep = new Color(0.03f, 0.05f, 0.16f), Gold = new Color(1f, 0.84f, 0.23f), Soft = new Color(0.74f, 0.83f, 1f),
            Bad = new Color(1f, 0.33f, 0.3f);


        public static Color TierColor(PerkTier tier)
        {
            if (tier == PerkTier.Common) return new Color(0.42f, 0.66f, 0.95f);
            if (tier == PerkTier.Rare) return new Color(1f, 0.72f, 0.16f);
            // a prism glides from violet to pink and back, never into the gold of a rare one or the blue of a common one
            return Color.Lerp(Color.HSVToRGB(0.73f + 0.2f * Mathf.PingPong(Time.unscaledTime * 0.4f, 1f), 0.66f, 1f), Color.white, 0.1f);
        }

        public static BrawlUi Put(BrawlMatch m)
        {
            var canvas = m.match.hudRoot.GetComponentInParent<Canvas>(true).rootCanvas;
            var go = new GameObject("Arena UI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            go.layer = canvas.gameObject.layer;
            var ui = go.AddComponent<BrawlUi>();
            ui._m = m;
            ui._root = (RectTransform)go.transform;
            ui._root.SetParent(canvas.transform, false);
            Stretch(ui._root);
            ui._root.SetAsLastSibling();
            ui._safe = Stretch(Box(ui._root, "Safe", 0, 0, 0, 0));
            ui._safe.gameObject.AddComponent<SafeArea>();
            ui.MakePoison();
            ui.MakePlates();
            ui.MakeCards();
            ui.MakeBanner();
            ui.MakeGates();
            ui.MakePages();
            return ui;
        }

        // ------------------------------------------------------------------ small helpers

        static RectTransform Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1f), Low = new Vector2(0.5f, 0f);

        static RectTransform Box(Transform parent, string name, float w, float h, float x, float y, Vector2? anchor = null)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.gameObject.layer = parent.gameObject.layer;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor ?? Mid;
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static Image Art(Transform parent, string name, Sprite sprite, float w, float h, float x, float y, Color color, Vector2? anchor = null)
        {
            var im = Box(parent, name, w, h, x, y, anchor).gameObject.AddComponent<Image>();
            im.sprite = sprite;
            im.color = color;
            im.raycastTarget = false;
            bool sliced = sprite && sprite.border != Vector4.zero;
            im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            im.preserveAspect = !sliced && sprite != null;
            return im;
        }

        TMP_Text Letters(Transform parent, string text, float size, float x, float y, float w, Color color, Vector2? anchor = null, float h = 0f, float least = 0f)
        {
            var t = Box(parent, "Text", w, h > 0f ? h : size * 1.3f, x, y, anchor).gameObject.AddComponent<TextMeshProUGUI>();
            var skin = K.skin;
            for (int i = 0, best = -1; i < skin.fonts.Length && i < skin.fontSizes.Length; i++)
                if (best < 0 || Mathf.Abs(skin.fontSizes[i] - size) < Mathf.Abs(skin.fontSizes[best] - size))
                {
                    best = i;
                    t.font = skin.fonts[i];
                }
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.raycastTarget = false;
            t.textWrappingMode = h > size * 1.6f ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            if (least > 0f)
            {
                t.enableAutoSizing = true;
                t.fontSizeMin = least;
                t.fontSizeMax = size;
            }
            t.text = text;
            return t;
        }

        /// <summary>A button in the menu's look: colour, one line of text and what it does.</summary>
        Image Key(Transform parent, string name, Sprite sprite, float w, float h, float x, float y, string label, float size, Action tap, Vector2? anchor = null)
        {
            var im = Art(parent, name, sprite, w, h, x, y, Color.white, anchor);
            im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Haptics.Play(HapticKind.Light); tap(); });
            im.gameObject.AddComponent<UiPress>();
            if (!string.IsNullOrEmpty(label)) Letters(im.transform, label, size, 0f, h * 0.045f, w - 26f, Color.white, null, 0f, size * 0.6f);
            return im;
        }

        /// <summary>A hero in a round frame, like the ones in the menu.</summary>
        HeroFace Face(Transform parent, float size, float x, float y, Color ring)
        {
            var frame = Box(parent, "Face", size, size, x, y);
            float inside = size * 0.92f;
            var round = Art(frame, "Field", K.faceField, inside, inside, 0f, 0f, Color.white);
            round.gameObject.AddComponent<Mask>();
            var picture = Art(round.transform, "Picture", null, inside, inside, 0f, 0f, Color.white, Low);
            picture.rectTransform.pivot = Low;
            picture.preserveAspect = true;
            picture.enabled = false;
            Art(frame, "Ring", K.faceRing, size, size * 258f / 248f, 0f, -size * 5f / 248f, ring);
            var face = frame.gameObject.AddComponent<HeroFace>();
            face.picture = picture;
            return face;
        }

        static float Bounce(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return Mathf.Max(0.001f, 1f + 2.7f * t * t * t + 1.7f * t * t);
        }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        // ------------------------------------------------------------------ the four teams

        class Plate
        {
            public BrawlTeam team;
            public int place;
            public RectTransform root;
            public Image edge, back, bar, chip;
            public TMP_Text hp, fire, tag;
            public GameObject fireBox, skullBox, tagBox;
            public CanvasGroup group;
            public float shown = BrawlTeam.Full, slow = BrawlTeam.Full, shake, wait;
            public int said = -1;
        }
        /// <summary>The player's own team first (BrawlMatch.order).</summary>
        readonly Plate[] _plates = new Plate[4];
        TMP_Text _info;
        RectTransform _top;
        /// <summary>(The line with the round stands right under the teams since 25 Dec 2026: the bar with the pictures of all rounds between them is gone, the user's wish.)</summary>
        const float PlateW = 254f, PlateH = 142f, InfoY = -238f;

        void MakePlates()
        {
            _top = Box(_safe, "Teams", 1080f, PlateH, 0f, -104f, Top);
            for (int i = 0; i < 4; i++)
            {
                var t = _m.order[i];
                var p = _plates[i] = new Plate { team = t, place = i };
                p.root = Box(_top, t.name, PlateW, PlateH, (i - 1.5f) * (PlateW + 10f), 0f);
                p.group = p.root.gameObject.AddComponent<CanvasGroup>();
                p.edge = Art(p.root, "Edge", K.plate, PlateW, PlateH, 0f, 0f, t.color);
                p.back = Art(p.root, "Back", K.plate, PlateW - 10f, PlateH - 10f, 0f, 0f, Navy);
                for (int s = 0; s < 2; s++) Face(p.root, 78f, -85f + s * 54f, 22f, Color.Lerp(t.color, Color.white, 0.25f)).Show(Skins.Dress(t.heroes[s].look));
                p.hp = Letters(p.root, "100", 50f, 52f, 22f, 100f, Color.white, null, 0f, 30f);
                Art(p.root, "Bar", K.plate, PlateW - 28f, 30f, 0f, -45f, Deep);
                p.chip = Fill(p.root, "Chip", new Color(1f, 1f, 1f, 0.9f));
                p.bar = Fill(p.root, "Fill", t.color);
                // the burning number of the menu's PLAY button, on the corner next to the health
                var fire = Box(p.root, "Fire", 60f, 84f, PlateW * 0.5f - 12f, PlateH * 0.5f - 18f);
                var flame = Box(fire, "Flame", 60f, 84f, 0f, -42f);
                flame.pivot = new Vector2(0.5f, 0f);
                var sheet = flame.gameObject.AddComponent<RawImage>();
                sheet.texture = K.flames;
                sheet.raycastTarget = false;
                flame.gameObject.AddComponent<UiSheet>().stretch = 0.06f;
                p.fire = Letters(fire, "2", 36f, -1f, -14f, 52f, Color.white);
                p.fireBox = fire.gameObject;
                // on the empty end of the health bar: there is little left whenever it shows
                var skull = Box(p.root, "Danger", 62f, 62f, PlateW * 0.5f - 34f, -46f);
                Art(skull, "Round", K.round, 58f, 58f, 0f, 0f, Bad);
                Art(skull, "Skull", K.skull, 42f, 42f, 0f, 1f, Color.white);
                p.skullBox = skull.gameObject;
                var tag = Box(p.root, "Tag", 104f, 34f, 0f, -PlateH * 0.5f - 6f);
                Art(tag, "Plate", K.plate, 104f, 36f, 0f, 0f, i == 0 ? Gold : Bad);
                p.tag = Letters(tag, i == 0 ? "YOU" : "NEXT", 27f, 0f, 1f, 100f, Color.white);
                p.tagBox = tag.gameObject;
            }
            _info = Letters(_safe, "", 30f, 0f, InfoY, 900f, Soft, Top);
        }

        Image Fill(Transform parent, string name, Color color)
        {
            var im = Art(parent, name, K.plate, PlateW - 34f, 24f, 0f, -45f, color);
            im.rectTransform.pivot = new Vector2(0f, 0.5f);
            im.rectTransform.anchoredPosition = new Vector2(-(PlateW - 34f) * 0.5f, -45f);
            return im;
        }

        static void SetFill(Image im, float part)
        {
            im.enabled = part > 0.005f;
            im.rectTransform.sizeDelta = new Vector2(Mathf.Max(20f, (PlateW - 34f) * Mathf.Clamp01(part)), 24f);
        }

        /// <summary>A team lost health: its plate shakes and the number runs down.</summary>
        public void Hit(BrawlTeam team, int amount)
        {
            var p = _plates[_m.PlaceOf(team)];
            p.shake = 1f;
            p.wait = 0.5f;
            StartCoroutine(Fly(p, amount));
            Refresh();
        }

        IEnumerator Fly(Plate p, int amount)
        {
            var t = Letters(p.root, "-" + amount, 64f, 40f, -10f, 200f, Bad);
            for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime / 1.3f)
            {
                t.rectTransform.anchoredPosition = new Vector2(40f, -20f - 90f * a);
                t.rectTransform.localScale = Vector3.one * (a < 0.18f ? Bounce(a / 0.18f) * 1.1f : 1.1f);
                t.alpha = Mathf.Clamp01((1f - a) * 3f);
                yield return null;
            }
            Destroy(t.gameObject);
        }

        /// <summary>Who is next, who burns, who could be out: after every change.</summary>
        public void Refresh()
        {
            var next = _m.Next(_m.me.team);
            for (int i = 0; i < 4; i++)
            {
                var p = _plates[i];
                var t = p.team;
                p.group.alpha = !t.Out ? 1f : t == next || i == 0 ? 0.85f : 0.55f;
                p.edge.color = t.Out ? new Color(0.25f, 0.28f, 0.4f) : t.color;
                p.fireBox.SetActive(!t.Out && t.OnFire);
                p.fire.text = t.streak.ToString();
                p.skullBox.SetActive(_m.InDanger(t));
                p.tagBox.SetActive(i == 0 || t == next);
            }
            _info.text = "ROUND " + _m.round + (_m.Over ? "" : "  \u00b7  " + (_m.Haunted(_m.me.team) ? "GHOST FIGHT, NO HEALTH LOST" : _m.me.team.Out ? "YOU ARE A GHOST" : "LOSERS LOSE " + BrawlMatch.LossIn(_m.round)));
            RefreshCards();
        }

        public static string Place(int place) => place == 1 ? "1ST" : place == 2 ? "2ND" : place == 3 ? "3RD" : "4TH";

        void TickPlates(float dt)
        {
            var next = _m.Next(_m.me.team);
            foreach (var p in _plates)
            {
                p.shake = Mathf.MoveTowards(p.shake, 0f, dt * 2.2f);
                p.root.anchoredPosition = new Vector2((p.place - 1.5f) * (PlateW + 10f) + Mathf.Sin(Time.unscaledTime * 61f) * 13f * p.shake * p.shake, Mathf.Sin(Time.unscaledTime * 47f) * 8f * p.shake * p.shake);
                if (p.wait > 0f) p.wait -= dt;
                else p.shown = Mathf.MoveTowards(p.shown, p.team.hp, dt * 42f);
                p.slow = Mathf.MoveTowards(p.slow, p.shown, dt * (p.slow - p.shown > 1f ? 30f : 200f));
                // its health, or its place once it is out
                int say = !p.team.Out || p.shown > 0.5f ? Mathf.CeilToInt(p.shown - 0.01f) : -10 - p.team.place;
                if (say != p.said)
                {
                    p.said = say;
                    p.hp.text = say >= 0 ? say.ToString() : p.team.place > 0 ? Place(p.team.place) : "OUT";
                }
                SetFill(p.bar, p.team.hp / (float)BrawlTeam.Full);
                SetFill(p.chip, p.shown / BrawlTeam.Full);
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                if (p.skullBox.activeSelf) p.skullBox.transform.localScale = Vector3.one * (0.94f + 0.14f * beat);
                if (p.place > 0 && p.tagBox.activeSelf) p.tag.text = _m.AtBase ? "NEXT" : "VS";
                if (!p.team.Out) p.edge.color = p.team == next ? Color.Lerp(p.team.color, Color.white, 0.25f + 0.55f * beat) : p.team.color;
            }
        }

        // ------------------------------------------------------------------ poison gas

        CanvasGroup _poison;
        bool _warned;

        /// <summary>Green light along the edge of the screen, for as long as the player stands in the gas.</summary>
        void MakePoison() => _poison = PoisonEdge.On(_root, PoisonEdge.Green);     // (the same one as in every other match, see MatchGas)

        /// <summary>The line under the teams counts down to the gas.</summary>
        void TickGas(float dt)
        {
            var fight = _m.Watching ?? (_m.AtBase ? null : _m.FightOf(_m.me.team));
            float left = fight != null && fight.live && !fight.done ? BrawlGas.After - fight.time : 99f;
            bool warn = left < 5f;
            if (warn)
            {
                _info.text = left > 0f ? "POISON GAS IN " + Mathf.CeilToInt(left) : "STAY OUT OF THE GAS!";
                _info.color = GameFeel.PoisonColor;
                float beat = left > 0f ? Mathf.Repeat(left, 1f) : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                _info.rectTransform.localScale = Vector3.one * (1.35f + (left > 0f ? 0.25f * beat * beat : 0.06f * beat));
                _info.rectTransform.anchoredPosition = new Vector2(0f, InfoY - 32f);   // clear of the number under the round
            }
            else if (_warned)
            {
                _info.color = Soft;
                _info.rectTransform.localScale = Vector3.one;
                _info.rectTransform.anchoredPosition = new Vector2(0f, InfoY);
                Refresh();
            }
            _warned = warn;

            var own = _m.me.body;
            bool inside = warn && left <= 0f && _m.Watching == null && own != null && own.IsAlive && BrawlGas.At(own.transform.position);
            _poison.alpha = Mathf.MoveTowards(_poison.alpha, inside ? 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7f) : 0f, dt * 4f);
        }

        // ------------------------------------------------------------------ words in the middle

        TMP_Text _word, _line;
        Coroutine _saying;

        void MakeBanner()
        {
            _word = Letters(_root, "", 118f, 0f, 150f, 1060f, Color.white, null, 0f, 60f);
            _line = Letters(_root, "", 46f, 0f, 48f, 1020f, Gold, null, 0f, 26f);
            _word.gameObject.SetActive(false);
            _line.gameObject.SetActive(false);
        }

        public void Banner(string text, Color color, float seconds, string under = null)
        {
            if (_saying != null) StopCoroutine(_saying);
            _saying = StartCoroutine(Say(text, color, seconds, under));
        }

        IEnumerator Say(string text, Color color, float seconds, string under)
        {
            _word.gameObject.SetActive(true);
            _line.gameObject.SetActive(!string.IsNullOrEmpty(under));
            _word.text = text;
            _line.text = under ?? "";
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float n = t / seconds, alpha = n < 0.78f ? 1f : 1f - (n - 0.78f) / 0.22f;
                _word.rectTransform.localScale = Vector3.one * (t < 0.1f ? Mathf.Lerp(2f, 0.92f, t / 0.1f) : t < 0.18f ? Mathf.Lerp(0.92f, 1f, (t - 0.1f) / 0.08f) : 1f);
                _word.color = new Color(color.r, color.g, color.b, alpha);
                float late = Mathf.Clamp01((t - 0.2f) / 0.15f);
                _line.alpha = Mathf.Min(alpha, late);
                _line.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, late);
                yield return null;
            }
            _word.gameObject.SetActive(false);
            _line.gameObject.SetActive(false);
            _saying = null;
        }

        // ------------------------------------------------------------------ the gates

        RectTransform _gateTop, _gateLow, _matchUp;
        Image _gateTopArt, _gateLowArt;
        CanvasGroup _matchUpGroup;
        const float Lean = 7f;

        void MakeGates()
        {
            _gateTopArt = Art(_root, "Gate top", null, 2600f, 2200f, 0f, 0f, Navy);
            _gateLowArt = Art(_root, "Gate low", null, 2600f, 2200f, 0f, 0f, Navy);
            _gateTop = _gateTopArt.rectTransform;
            _gateLow = _gateLowArt.rectTransform;
            foreach (var g in new[] { _gateTopArt, _gateLowArt })
            {
                g.raycastTarget = true;
                g.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Lean);
                bool top = g == _gateTopArt;
                Art(g.transform, "Edge", null, 2600f, 16f, 0f, top ? -1092f : 1092f, Color.white);
                g.gameObject.SetActive(false);
            }
            _matchUp = Stretch(Box(_root, "Match up", 0f, 0f, 0f, 0f));
            _matchUpGroup = _matchUp.gameObject.AddComponent<CanvasGroup>();
            _matchUpGroup.blocksRaycasts = false;
            _matchUp.gameObject.SetActive(false);
        }

        /// <summary>0 = closed, 1 = open.</summary>
        void SetGates(float open)
        {
            float away = 1100f + open * (_root.rect.height * 0.5f + 260f);
            var up = Quaternion.Euler(0f, 0f, Lean) * Vector3.up;
            _gateTop.anchoredPosition = up * away;
            _gateLow.anchoredPosition = -up * away;
        }

        IEnumerator MoveGates(bool close, float seconds)
        {
            _gateTop.gameObject.SetActive(true);
            _gateLow.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                SetGates(close ? 1f - t * t : t * t);
                yield return null;
            }
            SetGates(close ? 0f : 1f);
            if (close) Haptics.Play(HapticKind.Medium);
            else
            {
                _gateTop.gameObject.SetActive(false);
                _gateLow.gameObject.SetActive(false);
            }
        }

        /// <summary>Plain gates, on the way back to the base.</summary>
        public IEnumerator Curtain(bool close)
        {
            if (close) { _gateTopArt.color = Navy; _gateLowArt.color = Color.Lerp(Navy, _m.me.team.color, 0.25f); }
            yield return MoveGates(close, BrawlMatch.Auto ? 0.05f : 0.26f);
        }

        /// <summary>The gates close and show who fights whom; then they open on the arena.</summary>
        public IEnumerator Versus(bool close)
        {
            bool fast = BrawlMatch.Auto;
            if (!close)
            {
                float until = Time.unscaledTime + (fast ? 0.05f : 1.35f);
                while (Time.unscaledTime < until) yield return null;
                _matchUp.gameObject.SetActive(false);
                yield return MoveGates(false, fast ? 0.05f : 0.26f);
                yield break;
            }
            var mine = _m.me.team;
            var foe = _m.Next(mine);
            BrawlTeam low = mine, top = foe;
            if (foe == null && _m.pairs.Count > 0) { low = _m.pairs[0][0]; top = _m.pairs[0][1]; }
            _gateTopArt.color = Gate(top);
            _gateLowArt.color = Gate(low);
            yield return MoveGates(true, fast ? 0.05f : 0.24f);
            foreach (Transform old in _matchUp) Destroy(old.gameObject);
            _matchUp.gameObject.SetActive(true);
            float half = _root.rect.height * 0.5f;
            foreach (int s in new[] { 1, -1 })
            {
                var c = (s > 0 ? top : low).Out ? Pale : (s > 0 ? top : low).color;
                Art(_matchUp, "Rays", K.ray, 1500f, 1500f, 0f, s * half * 0.47f, new Color(1f, 1f, 1f, 0.10f)).gameObject.AddComponent<UiSpin>();
                Art(_matchUp, "Glow", K.glow, 1200f, 760f, 0f, s * half * 0.47f, new Color(c.r, c.g, c.b, 0.55f));
            }
            Side(top, half * 0.47f, top == foe && _m.InDanger(top));
            Side(low, -half * 0.47f, _m.InDanger(low));
            var vs = Letters(_matchUp, "VS", 190f, 0f, 0f, 500f, Gold);
            bool haunted = low.Out || top.Out;
            Letters(_matchUp, foe != null ? "ROUND " + _m.round : _m.Alive == 2 ? "THE FINAL" : "YOU REST THIS ROUND", 60f, 0f, half - 250f, 1000f, Color.white);
            Letters(_matchUp, haunted ? "GHOST FIGHT: NOBODY LOSES HEALTH" : "LOSERS LOSE " + BrawlMatch.LossIn(_m.round), 40f, 0f, half - 316f, 1000f, haunted ? Gold : Soft);
            foreach (var pair in _m.pairs)
                if (foe != null && System.Array.IndexOf(pair, mine) < 0)
                    Letters(_matchUp, "ALSO FIGHTING:  " + pair[0].name + "  VS  " + pair[1].name, 34f, 0f, -half + 200f, 1000f, Soft);
            for (float t = 0f; t < 1f && !fast; t += Time.unscaledDeltaTime / 0.22f)
            {
                _matchUpGroup.alpha = Mathf.Clamp01(t * 2f);
                vs.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, Ease(t));
                yield return null;
            }
            _matchUpGroup.alpha = 1f;
            vs.rectTransform.localScale = Vector3.one;
        }

        /// <summary>The colour of a team that is out and fights as ghosts.</summary>
        static readonly Color Pale = new Color(0.62f, 0.76f, 1f);
        static Color Gate(BrawlTeam t) => t.Out ? new Color(0.16f, 0.21f, 0.38f) : Color.Lerp(t.color, Deep, 0.38f);

        void Side(BrawlTeam t, float y, bool danger)
        {
            for (int s = 0; s < 2; s++)
            {
                var h = t.heroes[s];
                float x = s == 0 ? -215f : 215f;
                var face = Face(_matchUp, 300f, x, y + 20f, Color.Lerp(t.Out ? Pale : t.color, Color.white, 0.45f));
                face.Show(Skins.Dress(h.look));
                if (t.Out) face.picture.color = new Color(Pale.r, Pale.g, Pale.b, 0.62f);
                Letters(_matchUp, h.you ? "YOU" : h.name, 46f, x, y - 162f, 400f, h.you ? Gold : t.Out ? Pale : Color.white, null, 0f, 26f);
            }
            if (t.Out)
            {
                Art(_matchUp, "Skull", K.skull, 96f, 96f, 0f, y + 62f, Pale);
                Letters(_matchUp, "OUT", 58f, 0f, y - 14f, 200f, Color.white);
                Letters(_matchUp, "ALREADY", 28f, 0f, y - 58f, 200f, Pale);
                return;
            }
            Letters(_matchUp, t.hp.ToString(), 74f, 0f, y + 40f, 200f, Color.white);
            Letters(_matchUp, "HEALTH", 28f, 0f, y - 14f, 200f, Soft);
            if (!danger) return;
            Art(_matchUp, "Round", K.round, 92f, 92f, 0f, y - 86f, Bad);
            Art(_matchUp, "Skull", K.skull, 66f, 66f, 0f, y - 84f, Color.white);
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            TickPlates(dt);
            TickGas(dt);
            TickCards(dt);
            TickPages(dt);
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) AskToLeave();   // also the phone's back button
        }
    }
}
