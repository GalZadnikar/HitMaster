using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // Arena mode: the round of free cards, and the shop at the base with its three offers, the tokens, the clock and READY.
    public partial class BrawlUi
    {
        /// <summary>One card, free or for sale.</summary>
        class Card
        {
            public RectTransform root;
            public CanvasGroup group;
            public Image edge, inner, glow, icon, price, swap, key;
            public TMP_Text tier, name, text, cost, more;
            public HeroFace face;
            public GameObject faceBox, moreBox;
            public PerkOffer offer;
            public float kick, w, h;
        }

        Card MakeCard(Transform parent, float w, float h, float x, float y, bool shop, Action tap, Action swap)
        {
            var c = new Card { w = w, h = h };
            c.root = Box(parent, "Card", w, h, x, y);
            c.group = c.root.gameObject.AddComponent<CanvasGroup>();
            c.edge = Key(c.root, "Edge", K.plate, w, h, 0f, 0f, null, 0f, tap);
            c.inner = Art(c.edge.transform, "Inner", K.plate, w - 14f, h - 14f, 0f, 0f, Navy);
            float up = h * 0.5f;
            c.tier = Letters(c.edge.transform, "", shop ? 27f : 32f, 0f, up - 34f, w - 40f, Color.white);
            float pic = shop ? 118f : 168f, picY = up - (shop ? 116f : 160f);
            c.glow = Art(c.edge.transform, "Glow", K.glow, pic * 2f, pic * 2f, 0f, picY, Color.white);
            c.icon = Art(c.edge.transform, "Icon", null, pic, pic, 0f, picY, Color.white);
            c.name = Letters(c.edge.transform, "", shop ? 36f : 44f, 0f, picY - pic * 0.5f - (shop ? 30f : 44f), w - 34f, Color.white, null, 0f, 20f);
            float textY = shop ? picY - pic * 0.5f - 102f : picY - pic * 0.5f - 158f;
            c.text = Letters(c.edge.transform, "", shop ? 27f : 32f, 0f, textY, w - 40f, Soft, null, shop ? 104f : 168f, 17f);
            if (shop)
            {
                c.price = Art(c.edge.transform, "Price", K.skin.green, w - 40f, 88f, 0f, -up + 58f, Color.white);
                Art(c.price.transform, "Token", K.token, 50f, 50f, -56f, 5f, Color.white);
                c.cost = Letters(c.price.transform, "", 46f, 26f, 4f, 130f, Color.white);
            }
            var face = Face(c.edge.transform, shop ? 92f : 118f, -w * 0.5f + (shop ? 44f : 56f), up - (shop ? 62f : 86f), Gold);
            c.face = face;
            c.faceBox = face.gameObject;
            var more = Box(c.edge.transform, "More", 74f, 40f, w * 0.5f - 46f, shop ? picY - 44f : picY - 66f);
            Art(more, "Plate", K.plate, 74f, 40f, 0f, 0f, Deep);
            c.more = Letters(more, "", 26f, 0f, 1f, 70f, Color.white);
            c.moreBox = more.gameObject;
            // swap: a small round key on the corner in the shop, a wider one under a free card
            if (shop)
            {
                c.swap = Key(c.root, "Swap", K.round, 70f, 70f, w * 0.5f - 34f, up - 30f, null, 0f, swap);
                c.swap.color = new Color(0.2f, 0.5f, 0.95f);
                Art(c.swap.transform, "Arrow", K.swap, 44f, 44f, 0f, 0f, Color.white);
            }
            else
            {
                c.swap = Key(c.root, "Swap", K.skin.blue, 196f, 92f, 0f, -up - 66f, null, 0f, swap);
                Art(c.swap.transform, "Arrow", K.swap, 46f, 46f, -56f, 4f, Color.white);
                Letters(c.swap.transform, "SWAP", 36f, 26f, 4f, 120f, Color.white);
            }
            return c;
        }

        void Fill(Card c, PerkOffer o, bool kick)
        {
            c.offer = o;
            if (kick) c.kick = 1f;
            if (o == null) return;
            c.tier.text = Perks.TierName(o.tier);
            c.icon.sprite = K.Icon(o.perk.icon);
            c.name.text = o.perk.name;
            c.text.text = o.perk.Text(o.tier);
            c.faceBox.SetActive(o.perk.hero != null);
            if (o.perk.hero != null) c.face.Show(Skins.Dress(_m.me.look));
            int have = _m.me.Count(o.perk);
            c.moreBox.SetActive(have > 0);
            c.more.text = "HAVE " + have;
            c.more.fontSize = 20f;
            if (c.cost != null) c.cost.text = o.Price.ToString();
        }

        void TintCard(Card c)
        {
            if (c.offer == null) return;
            var tint = TierColor(c.offer.tier);
            c.edge.color = tint;
            c.inner.color = Color.Lerp(Navy, tint, 0.13f);
            c.tier.color = Color.Lerp(tint, Color.white, 0.25f);
            c.glow.color = new Color(tint.r, tint.g, tint.b, c.offer.tier == PerkTier.Prism ? 0.6f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f) : 0.42f);
        }

        // ------------------------------------------------------------------ the shop

        RectTransform _shop, _own, _side;
        TMP_Text _tokens, _clock, _clockHead, _readyWord, _watchWord;
        Image _ready, _train, _watch, _toShop;
        readonly Card[] _offers = new Card[3];
        readonly List<GameObject> _ownIcons = new List<GameObject>();
        float _shopUp, _shownTokens;
        bool _shopOn;
        const float ShopH = 640f;

        void MakeShop()
        {
            _shop = Box(_safe, "Shop", 1080f, ShopH, 0f, 0f, Low);
            _shop.pivot = new Vector2(0.5f, 0f);
            var back = Art(_shop, "Back", K.plate, 1180f, ShopH + 700f, 0f, -350f, Navy);
            back.raycastTarget = true;
            Art(_shop, "Line", K.plate, 1180f, 10f, 0f, ShopH * 0.5f - 4f, _m.teams[0].color);
            float head = ShopH * 0.5f - 68f;
            Art(_shop, "Token", K.token, 78f, 78f, -470f, head, Color.white);
            _tokens = Letters(_shop, "0", 62f, -336f, head, 170f, Color.white);
            _tokens.alignment = TextAlignmentOptions.Left;
            _clockHead = Letters(_shop, "NEXT FIGHT", 28f, -40f, head + 28f, 360f, Soft, null, 0f, 18f);
            _clock = Letters(_shop, "", 56f, -40f, head - 16f, 360f, Color.white, null, 0f, 26f);
            _ready = Key(_shop, "Ready", K.skin.green, 270f, 104f, 386f, head, null, 0f, () => { _m.GetReady(); RefreshShop(); });
            _readyWord = Letters(_ready.transform, "READY", 50f, 0f, 5f, 240f, Color.white, null, 0f, 24f);
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                _offers[i] = MakeCard(_shop, 336f, 486f, (i - 1) * 350f, -66f, true, () => BuyOffer(n), () => { if (_m.SwapOffer(n)) { Fill(_offers[n], _m.me.shop[n], true); RefreshShop(); } });
            }
            // what the hero has so far: a row of small pictures over the shop
            _own = Box(_safe, "Own", 1040f, 70f, 0f, ShopH + 44f, Low);

            _side = Box(_safe, "Side", 0f, 0f, -84f, ShopH + 170f, new Vector2(1f, 0f));
            _watch = Key(_side, "Watch", K.skin.blue, 150f, 132f, 0f, 150f, null, 0f, WatchThem);
            Art(_watch.transform, "Eye", K.eye, 76f, 76f, 0f, 20f, Color.white);
            _watchWord = Letters(_watch.transform, "WATCH", 28f, 0f, -34f, 140f, Color.white);
            _train = Key(_side, "Train", K.skin.blue, 150f, 132f, 0f, 0f, null, 0f, () => Train(true));
            Art(_train.transform, "Dummy", K.dummy, 78f, 78f, 0f, 20f, Color.white);
            Letters(_train.transform, "TRAIN", 28f, 0f, -34f, 140f, Color.white);
            // while training the same place leads back
            _toShop = Key(_side, "To the shop", K.skin.yellow, 150f, 132f, 0f, 0f, null, 0f, () => Train(false));
            Art(_toShop.transform, "Shop", K.shop, 78f, 78f, 0f, 20f, Color.white);
            Letters(_toShop.transform, "SHOP", 28f, 0f, -34f, 140f, Color.white);
            Shop(false);
            _shopUp = 0f;
            PlaceShop();
        }

        public bool ShopOn => _shopOn;

        public void Shop(bool on)
        {
            _shopOn = on;
            Training = false;
            if (on)
            {
                for (int i = 0; i < 3; i++) Fill(_offers[i], _m.me.shop != null ? _m.me.shop[i] : null, true);
                RefreshOwn();
            }
            RefreshShop();
        }

        void Train(bool on)
        {
            Training = on;
            _m.Trained();
            RefreshShop();
        }

        void WatchThem()
        {
            if (_m.Watching != null) _m.Watch(null);
            else _m.Watch(_m.OtherFight);
            RefreshShop();
        }

        void BuyOffer(int i)
        {
            if (!_m.AtBase || _m.me.shop == null) return;
            var o = _m.me.shop[i];
            if (_m.me.tokens < o.Price)
            {
                _offers[i].kick = -1f;
                Haptics.Play(HapticKind.Fail);
                return;
            }
            var from = _offers[i].icon.rectTransform;
            var sprite = _offers[i].icon.sprite;
            if (!_m.Buy(i)) return;
            Haptics.Play(HapticKind.Success);
            StartCoroutine(FlyIcon(sprite, from.position, from.rect.width));
            Fill(_offers[i], _m.me.shop[i], true);
            RefreshOwn();
            RefreshShop();
        }

        /// <summary>The picture of what was bought flies up to the hero.</summary>
        IEnumerator FlyIcon(Sprite sprite, Vector3 from, float size)
        {
            var im = Art(_root, "Bought", sprite, size, size, 0f, 0f, Color.white);
            im.rectTransform.position = from;
            Vector2 a = im.rectTransform.anchoredPosition, b = a + new Vector2(0f, 420f);
            var cam = Camera.main;
            if (cam != null && _m.me.body != null && UiUtil.WorldToOverlay(cam, _root, _m.me.body.transform.position + Vector3.up, out Vector2 at)) b = at;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.42f)
            {
                float k = Ease(t);
                im.rectTransform.anchoredPosition = Vector2.Lerp(a, b, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 90f);
                im.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, k);
                yield return null;
            }
            Destroy(im.gameObject);
        }

        /// <summary>Everything he has, the newest on the right.</summary>
        void RefreshOwn()
        {
            foreach (var go in _ownIcons) Destroy(go);
            _ownIcons.Clear();
            var seen = new List<BrawlHero.Owned>();
            var many = new List<int>();
            foreach (var o in _m.me.owned)
            {
                int at = seen.FindIndex(x => x.perk == o.perk);
                if (at >= 0) { many[at]++; if (o.tier > seen[at].tier) seen[at] = o; }
                else { seen.Add(o); many.Add(1); }
            }
            int n = seen.Count;
            float step = Mathf.Min(74f, 1000f / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                var box = Box(_own, "Has", 66f, 66f, (i - (n - 1) * 0.5f) * step, 0f);
                Art(box, "Edge", K.round, 66f, 66f, 0f, 0f, TierColor(seen[i].tier));
                Art(box, "Inner", K.round, 58f, 58f, 0f, 0f, Navy);
                Art(box, "Icon", K.Icon(seen[i].perk.icon), 46f, 46f, 0f, 0f, Color.white);
                if (many[i] > 1) Letters(box, "x" + many[i], 26f, 18f, -20f, 60f, Gold);
                else if (seen[i].perk.id == "hunter" && _m.me.hunted > 0) Letters(box, "+" + Mathf.RoundToInt(_m.me.Hunt) + "%", 24f, 6f, -22f, 80f, Gold);
                _ownIcons.Add(box.gameObject);
            }
        }

        void RefreshShop()
        {
            if (_shop == null) return;
            bool open = _shopOn && !Training && _m.Watching == null;
            var other = _m.OtherFight;
            for (int i = 0; i < 3; i++)
            {
                var c = _offers[i];
                if (c.offer == null) continue;
                bool can = _m.me.tokens >= c.offer.Price;
                c.price.sprite = can ? K.skin.green : K.gray;
                c.cost.color = can ? Color.white : new Color(1f, 0.6f, 0.58f);
                c.swap.gameObject.SetActive(!c.offer.swapped);
            }
            bool here = _shopOn && _m.Watching == null;
            _watch.gameObject.SetActive(_shopOn && other != null || _m.Watching != null);
            _watchWord.text = _m.Watching != null ? "BACK" : "WATCH";
            _train.gameObject.SetActive(here && !Training);
            _toShop.gameObject.SetActive(here && Training);
            _own.gameObject.SetActive(open);
            _ready.sprite = _m.Ready ? K.gray : K.skin.green;
            _readyWord.text = _m.Ready ? "WAITING" : "READY";
        }

        void PlaceShop() => _shop.anchoredPosition = new Vector2(0f, Mathf.Lerp(-ShopH - 260f, 0f, Ease(_shopUp)));

        BrawlFight _otherSeen;
        int _saidTokens = -1, _saidClock = -2;

        void TickShop(float dt)
        {
            bool open = _shopOn && !Training && _m.Watching == null;
            float to = open ? 1f : 0f;
            if (!Mathf.Approximately(_shopUp, to))
            {
                _shopUp = Mathf.MoveTowards(_shopUp, to, dt / 0.28f);
                PlaceShop();
            }
            if (_shop.gameObject.activeSelf != _shopUp > 0f) _shop.gameObject.SetActive(_shopUp > 0f);
            if (_m.OtherFight != _otherSeen) { _otherSeen = _m.OtherFight; RefreshShop(); }
            if (!_shopOn) return;
            _shownTokens = Mathf.MoveTowards(_shownTokens, _m.me.tokens, dt * Mathf.Max(200f, Mathf.Abs(_m.me.tokens - _shownTokens) * 5f));
            int have = Mathf.RoundToInt(_shownTokens);
            if (have != _saidTokens) { _saidTokens = have; _tokens.text = have.ToString(); }
            bool rests = _m.FightOf(_m.me.team) == null && _m.fights.Count > 0 && _m.OtherFight != null;
            bool waits = _m.OtherFight != null && (_m.clock <= 5.01f || _m.Ready) || rests;
            int left = Mathf.CeilToInt(_m.clock);
            _clockHead.text = waits ? "THE OTHERS ARE" : "NEXT FIGHT IN";
            int say = waits ? -1 : left;
            if (say != _saidClock) { _saidClock = say; _clock.text = waits ? "STILL FIGHTING" : left.ToString(); }
            _clock.color = !waits && left <= 5 ? Bad : Color.white;
            _ready.gameObject.SetActive(!rests);
            for (int i = 0; i < 3; i++)
            {
                var c = _offers[i];
                TintCard(c);
                Kick(c, dt);
            }
        }

        static void Kick(Card c, float dt)
        {
            float k = c.kick;
            c.kick = Mathf.MoveTowards(c.kick, 0f, dt / 0.32f);
            // new: it pops up. Too dear: it shakes its head
            c.root.localScale = Vector3.one * (k > 0f ? Mathf.Lerp(0.6f, 1f, Bounce(1f - k)) : 1f);
            c.edge.rectTransform.anchoredPosition = new Vector2(k < 0f ? Mathf.Sin(k * 26f) * 14f * -k : 0f, 0f);
        }

        // ------------------------------------------------------------------ three free cards

        RectTransform _table;
        CanvasGroup _tableGroup;
        TMP_Text _cardTitle, _cardNote;
        RectTransform _timeFill;
        readonly Card[] _cards = new Card[3];
        float _tableIn;
        int _taken = -1;
        float _takenFor;

        void MakeCards()
        {
            _table = Stretch(Box(_root, "Cards", 0f, 0f, 0f, 0f));
            _tableGroup = _table.gameObject.AddComponent<CanvasGroup>();
            var dim = Art(_table, "Dim", null, 4000f, 4000f, 0f, 0f, new Color(Deep.r, Deep.g, Deep.b, 0.88f));
            dim.raycastTarget = true;
            Art(_table, "Light", K.glow, 1700f, 1100f, 0f, 60f, new Color(0.25f, 0.45f, 1f, 0.35f));
            var all = Box(_table, "All", 0f, 0f, 0f, -80f);
            _cardTitle = Letters(all, "", 92f, 0f, 520f, 1000f, Color.white, null, 0f, 50f);
            _cardNote = Letters(all, "CHOOSE ONE", 42f, 0f, 438f, 900f, Gold);
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                _cards[i] = MakeCard(all, 338f, 620f, (i - 1) * 352f, 60f, false, () => { if (_taken < 0 && _tableIn > 0.6f) _m.TakeCard(n); }, () => { if (_taken < 0 && _m.SwapCard(n)) { Fill(_cards[n], _m.Cards[n], true); _cards[n].swap.gameObject.SetActive(false); } });
            }
            Art(all, "Time back", K.plate, 620f, 34f, 0f, -430f, Navy);
            var fill = Art(all, "Time", K.plate, 608f, 24f, 0f, -430f, Gold);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = new Vector2(-304f, -430f);
            _timeFill = fill.rectTransform;
            _table.gameObject.SetActive(false);
        }

        public void Deal()
        {
            _table.gameObject.SetActive(true);
            _tableIn = 0f;
            _taken = -1;
            var kind = Perks.RoundOf(_m.round - 1);
            _cardTitle.text = Perks.Title(kind);
            for (int i = 0; i < 3; i++)
            {
                Fill(_cards[i], _m.Cards[i], false);
                _cards[i].swap.gameObject.SetActive(true);
                _cards[i].group.alpha = 0f;
                _cards[i].root.localScale = Vector3.one;
                _cards[i].kick = 0f;
            }
        }

        public void CardTaken(int i)
        {
            _taken = i;
            _takenFor = 0f;
            Haptics.Play(HapticKind.Success);
            RefreshOwn();
        }

        void TickCards(float dt)
        {
            if (!_table.gameObject.activeSelf) return;
            _tableIn += dt;
            _tableGroup.alpha = Mathf.Clamp01(_tableIn / 0.2f);
            _timeFill.sizeDelta = new Vector2(Mathf.Max(20f, 608f * Mathf.Clamp01(_m.CardTime / 12f)), 24f);
            for (int i = 0; i < 3; i++)
            {
                var c = _cards[i];
                TintCard(c);
                if (_taken >= 0) continue;
                float t = (_tableIn - 0.12f - 0.1f * i) / 0.3f;
                c.group.alpha = Mathf.Clamp01(t * 2f);
                if (t < 1f) { c.root.anchoredPosition = new Vector2((i - 1) * 352f, 60f - 160f * (1f - Bounce(t))); continue; }
                c.root.anchoredPosition = new Vector2((i - 1) * 352f, 60f + Mathf.Sin(Time.unscaledTime * 1.7f + i * 1.3f) * 7f);
                Kick(c, dt);
            }
            if (_taken < 0) return;
            _takenFor += dt;
            for (int i = 0; i < 3; i++)
            {
                var c = _cards[i];
                if (i == _taken)
                {
                    float k = Ease(_takenFor / 0.25f);
                    c.root.anchoredPosition = Vector2.Lerp(new Vector2((i - 1) * 352f, 60f), new Vector2(0f, 60f), k);
                    c.root.localScale = Vector3.one * (1f + 0.22f * k);
                    c.group.alpha = Mathf.Clamp01((0.75f - _takenFor) / 0.2f);
                }
                else c.group.alpha = Mathf.Clamp01(1f - _takenFor / 0.15f);
                c.swap.gameObject.SetActive(false);
            }
            _tableGroup.alpha = Mathf.Clamp01((0.8f - _takenFor) / 0.22f);
            if (_takenFor > 0.8f) _table.gameObject.SetActive(false);
        }
    }
}
