using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // Arena mode: the screen at the base. It is the training ground, and three cards lie over it until the player hides them (or can't pay
    // any of them). In the first round one card is free, later each has a price; a new one comes for one that was bought, and every place
    // can be swapped once a round.
    //   With cards: the bar with tokens, clock and READY is the upper edge of the table and comes and goes with it.
    //   Training  : the base fills the screen like a match. The clock hangs under the teams, READY and CARDS stand in a row over the sticks.
    public partial class BrawlUi
    {
        /// <summary>One card on the table.</summary>
        class Card
        {
            public RectTransform root;
            public CanvasGroup group;
            public Image edge, inner, glow, icon, price, swap, token;
            public TMP_Text tier, name, text, cost, more;
            public HeroFace face;
            public GameObject faceBox, moreBox;
            public PerkOffer offer;
            public float kick;
            /// <summary>A mystery card: it turns over (1..0), and until then it shows what was in it.</summary>
            public float turn, until;
            public PerkOffer inside;
        }
        const float ShowsInside = 1.9f;

        const float CardW = 338f, CardH = 484f, CardStep = 352f, CardY = 450f, DockY = 800f, TableH = 744f;
        /// <summary>How far the table slides down until nothing of it is left. While he trains: the row of keys over the sticks, his cards above it, the clock on top.</summary>
        const float Slide = 930f, RowY = 466f, RowH = 112f, ShowW = 330f, ReadyW = 290f, RowGap = 30f, OwnY = 586f, TimerY = -306f;

        Card MakeCard(Transform parent, float x, Action tap, Action swap)
        {
            const float w = CardW, h = CardH, up = CardH * 0.5f, pic = 122f, picY = up - 116f;
            var c = new Card { root = Box(parent, "Card", w, h, x, CardY, Low) };
            c.group = c.root.gameObject.AddComponent<CanvasGroup>();
            c.edge = Key(c.root, "Edge", K.plate, w, h, 0f, 0f, null, 0f, tap);
            var on = c.edge.transform;
            c.inner = Art(on, "Inner", K.plate, w - 14f, h - 14f, 0f, 0f, Navy);
            c.tier = Letters(on, "", 27f, 0f, up - 34f, w - 40f, Color.white);
            c.glow = Art(on, "Glow", K.glow, pic * 2f, pic * 2f, 0f, picY, Color.white);
            c.icon = Art(on, "Icon", null, pic, pic, 0f, picY, Color.white);
            c.name = Letters(on, "", 37f, 0f, picY - pic * 0.5f - 30f, w - 34f, Color.white, null, 0f, 20f);
            c.text = Letters(on, "", 27f, 0f, picY - pic * 0.5f - 104f, w - 36f, Soft, null, 108f, 17f);
            c.price = Art(on, "Price", K.skin.green, w - 40f, 86f, 0f, -up + 56f, Color.white);
            c.token = Art(c.price.transform, "Token", K.token, 50f, 50f, -56f, 5f, Color.white);
            c.cost = Letters(c.price.transform, "", 46f, 26f, 4f, 200f, Color.white);
            c.face = Face(on, 92f, -w * 0.5f + 44f, up - 62f, Gold);
            c.faceBox = c.face.gameObject;
            var more = Box(on, "More", 74f, 40f, w * 0.5f - 46f, picY - 44f);
            Art(more, "Plate", K.plate, 74f, 40f, 0f, 0f, Deep);
            c.more = Letters(more, "", 20f, 0f, 1f, 70f, Color.white);
            c.moreBox = more.gameObject;
            c.swap = Key(c.root, "Swap", K.skin.blue, 210f, 78f, 0f, -up - 50f, null, 0f, swap);
            Art(c.swap.transform, "Arrow", K.swap, 42f, 42f, -66f, 4f, Color.white);
            Letters(c.swap.transform, "REROLL", 30f, 20f, 4f, 130f, Color.white);
            return c;
        }

        void Fill(Card c, PerkOffer o, bool kick)
        {
            c.offer = o;
            c.turn = c.until = 0f;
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
            c.token.enabled = !_m.Free;
            c.cost.text = _m.Free ? "FREE" : o.Price.ToString();
            c.cost.rectTransform.anchoredPosition = new Vector2(_m.Free ? 0f : 26f, 4f);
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

        static void Kick(Card c, float dt)
        {
            float k = c.kick;
            c.kick = Mathf.MoveTowards(c.kick, 0f, dt / 0.32f);
            // new: it pops up. Too dear: it shakes its head. A mystery card turns over
            float size = k > 0f ? Mathf.Lerp(0.6f, 1f, Bounce(1f - k)) : 1f;
            c.root.localScale = new Vector3(size * (c.turn > 0f ? Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(c.turn * Mathf.PI))) : 1f), size, size);
            c.edge.rectTransform.anchoredPosition = new Vector2(k < 0f ? Mathf.Sin(k * 26f) * 14f * -k : 0f, 0f);
        }

        // ------------------------------------------------------------------ building it

        RectTransform _table, _dock, _own, _side, _timer, _timerEdge, _timerBack;
        CanvasGroup _timerGroup;
        TMP_Text _tableTitle, _tokens, _clock, _clockHead, _readyWord, _watchWord, _showTokens, _badgeWord, _timerHead, _timerNumber;
        Image _ready, _watch, _show, _hide;
        GameObject _badge;
        /// <summary>A friend's face at READY. Green and with a check it says that he is waiting.</summary>
        class Mate
        {
            public BrawlHero hero;
            public RectTransform box;
            public Image ring;
            public GameObject tick;
            public float kick;
        }
        readonly List<Mate> _mates = new List<Mate>();
        /// <summary>The bonus for a round without buying: it lies next to HIDE CARDS until he buys something.</summary>
        CanvasGroup _save;
        TMP_Text _saved;
        float _savedAt = -10f;
        readonly Card[] _cards = new Card[3];
        readonly List<GameObject> _ownIcons = new List<GameObject>();
        bool _home, _open, _wantShow;
        float _tableUp, _hereUp, _showIn, _readyX, _openFor, _shownTokens, _closeAt, _ownShift;

        void MakeCards()
        {
            // ---- the table: it slides in from below
            _table = Box(_safe, "Table", 1080f, TableH, 0f, 0f, Low);
            _table.pivot = new Vector2(0.5f, 0f);
            Art(_table, "Back", K.plate, 1180f, TableH + 700f, 0f, -350f, Navy).raycastTarget = true;
            _tableTitle = Letters(_table, "", 38f, 0f, 716f, 1000f, Gold, Low, 0f, 22f);
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                _cards[i] = MakeCard(_table, (i - 1) * CardStep, () => TakeCard(n), () => Reroll(n));
            }
            _hide = Key(_table, "Hide", K.skin.blue, 400f, 92f, 0f, 62f, "HIDE CARDS", 40f, () => Open(false), Low);
            var save = Box(_table, "Save", 316f, 84f, 371f, 62f, Low);
            _save = save.gameObject.AddComponent<CanvasGroup>();
            _save.blocksRaycasts = false;
            _save.alpha = 0f;
            Art(save, "Edge", K.plate, 316f, 84f, 0f, 0f, new Color(Gold.r, Gold.g, Gold.b, 0.55f));
            Art(save, "Back", K.plate, 308f, 76f, 0f, 0f, Deep);
            Art(save, "Pig", K.piggy, 52f, 52f, -120f, 0f, Gold);
            Letters(save, "BUY NOTHING:", 25f, 28f, 17f, 210f, Soft, null, 0f, 16f);
            Letters(save, "+" + BrawlMatch.SaveTokens + " NEXT ROUND", 28f, 28f, -15f, 212f, Gold, null, 0f, 18f);

            // ---- the upper edge of the table: tokens, clock, and the place where READY stands meanwhile
            _dock = Box(_safe, "Dock", 1080f, 116f, 0f, DockY, Low);
            Art(_dock, "Edge", K.plate, 1064f, 118f, 0f, 0f, _m.me.team.color).raycastTarget = true;
            Art(_dock, "Back", K.plate, 1052f, 106f, 0f, 0f, Navy);
            Art(_dock, "Token", K.token, 76f, 76f, -466f, 0f, Color.white);
            _tokens = Letters(_dock, "0", 60f, -336f, 0f, 170f, Color.white);
            _tokens.alignment = TextAlignmentOptions.Left;
            _saved = Letters(_dock, "+" + BrawlMatch.SaveTokens + " SAVED", 40f, -390f, 76f, 300f, Gold);
            _saved.alpha = 0f;
            _clockHead = Letters(_dock, "NEXT FIGHT IN", 27f, -20f, 27f, 380f, Soft, null, 0f, 18f);
            _clock = Letters(_dock, "", 54f, -20f, -17f, 380f, Color.white, null, 0f, 26f);

            // ---- READY is one key for both: it glides from the bar to its place over the sticks and back (PlaceTable)
            _ready = Key(_safe, "Ready", K.skin.green, ReadyW, RowH, 0f, -RowH, null, 0f, () => { _m.GetReady(); RefreshCards(); }, Low);
            _readyWord = Letters(_ready.transform, "READY", 50f, 0f, 4f, 236f, Color.white, null, 0f, 22f);
            ShowMates();

            // ---- while he trains: the way back to the cards, with the tokens he has for them
            _show = Key(_safe, "Show", K.skin.yellow, ShowW, RowH, 0f, RowY, null, 0f, () => Open(true), Low);
            for (int i = 0; i < 3; i++)
            {
                // a fan of three cards
                var mini = Art(_show.transform, "Mini", K.plate, 50f, 68f, -98f + (i - 1) * 25f, 5f - Mathf.Abs(i - 1) * 6f, Color.white);
                mini.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (1 - i) * 14f);
                Art(mini.transform, "Face", K.plate, 39f, 57f, 0f, 0f, i == 0 ? new Color(0.25f, 0.55f, 1f) : i == 1 ? new Color(0.72f, 0.32f, 1f) : new Color(1f, 0.5f, 0.12f));
            }
            Letters(_show.transform, "CARDS", 44f, 50f, 25f, 200f, Color.white, null, 0f, 26f);
            Art(_show.transform, "Token", K.token, 40f, 40f, 8f, -19f, Color.white);
            _showTokens = Letters(_show.transform, "0", 36f, 86f, -19f, 110f, Color.white);
            _showTokens.alignment = TextAlignmentOptions.Left;
            var badge = Box(_show.transform, "Badge", 60f, 60f, ShowW * 0.5f - 14f, RowH * 0.5f - 8f);
            Art(badge, "Round", K.round, 60f, 60f, 0f, 0f, Bad);
            _badgeWord = Letters(badge, "", 36f, 0f, 1f, 56f, Color.white);
            _badge = badge.gameObject;

            // ---- and the clock, under the line with the round
            _timer = Box(_safe, "Timer", 0f, 0f, 0f, TimerY, Top);
            _timerGroup = _timer.gameObject.AddComponent<CanvasGroup>();
            _timerGroup.blocksRaycasts = false;
            _timerEdge = Art(_timer, "Edge", K.plate, 100f, 70f, 0f, 0f, _m.me.team.color).rectTransform;
            _timerBack = Art(_timer, "Back", K.plate, 90f, 60f, 0f, 0f, Navy).rectTransform;
            _timerHead = Letters(_timer, "", 31f, 0f, 0f, 540f, Soft);
            _timerNumber = Letters(_timer, "", 50f, 118f, 0f, 90f, Color.white);

            // what the hero has so far: a row of small pictures
            _own = Box(_safe, "Own", 1040f, 70f, 0f, DockY + 100f, Low);
            _own.SetSiblingIndex(_dock.GetSiblingIndex());      // (what stands on the edge of the bar for a moment is in front of them)
            _side = Box(_safe, "Side", 0f, 0f, -84f, DockY + 232f, new Vector2(1f, 0f));
            _watch = Key(_side, "Watch", K.skin.blue, 150f, 132f, 0f, 0f, null, 0f, WatchThem);
            Art(_watch.transform, "Eye", K.eye, 76f, 76f, 0f, 20f, Color.white);
            _watchWord = Letters(_watch.transform, "WATCH", 28f, 0f, -34f, 140f, Color.white);

            // a thumb on one of these is no throw
            foreach (var r in new[] { _dock, _ready.rectTransform, _show.rectTransform, _watch.rectTransform }) TwinStickInput.Blockers.Add(r);
            Home(false);
            _tableUp = _hereUp = 0f;
            PlaceTable(0f, false);
        }

        /// <summary>Everybody the player waits for, his partner first. After one of them left once more.</summary>
        void ShowMates()
        {
            if (_ready == null) return;
            foreach (var old in _mates) Destroy(old.box.gameObject);
            _mates.Clear();
            var all = new List<BrawlHero>(_m.friends);
            all.Sort((a, b) => (a.team == _m.me.team ? 0 : 1) - (b.team == _m.me.team ? 0 : 1));
            foreach (var h in all)
            {
                var mate = new Mate { hero = h, box = Box(_ready.transform, "Mate", 92f, 92f, 108f, 58f) };
                var face = Face(mate.box, 88f, 0f, 0f, Soft);
                face.Show(Skins.Dress(h.look));
                mate.ring = face.transform.Find("Ring").GetComponent<Image>();
                var tick = Box(mate.box, "Tick", 44f, 44f, 30f, -30f);
                Art(tick, "Round", K.round, 46f, 46f, 0f, 0f, new Color(0.2f, 0.78f, 0.25f));
                Art(tick, "Check", K.check, 32f, 32f, 0f, 0f, Color.white);
                mate.tick = tick.gameObject;
                _mates.Add(mate);
            }
        }

        // ------------------------------------------------------------------ open and closed

        /// <summary>The cards lie on the table. Without them the player trains at his dummy.</summary>
        public bool CardsOpen => _home && _open && _m.Watching == null;
        /// <summary>The player trains: the sticks are there.</summary>
        public bool Training => _home && !_open && _m.Watching == null;

        /// <summary>Everybody is at the base (or on the way to a fight).</summary>
        public void Home(bool on)
        {
            _home = on;
            _open = false;
            _closeAt = 0f;
            if (on) RefreshOwn();
            RefreshCards();
        }

        /// <summary>A new round: three new cards. They only show up by themselves when there is one the player can have.</summary>
        public void Deal()
        {
            for (int i = 0; i < 3; i++) Fill(_cards[i], _m.me.cards != null ? _m.me.cards[i] : null, false);
            _tableTitle.text = _m.Free ? "PICK ONE. IT'S FREE!" : Perks.Title(Perks.RoundOf(_m.round - 1));
            Home(true);
            _open = _m.CanTake;
            _openFor = 0f;
            if (_m.gotSaved) _savedAt = Time.unscaledTime + 0.35f;
            _m.gotSaved = false;
            RefreshCards();
        }

        void Open(bool on)
        {
            if (!_home || _m.me.cards == null && on) return;
            _open = on;
            _openFor = 0f;
            _closeAt = 0f;
            TwinStickInput.IgnoreNewTouches(0.25f);     // the tap that hides them is no throw
            _m.Trained();
            if (!on) RefreshOwn();
            RefreshCards();
        }

        void WatchThem()
        {
            if (_m.Watching != null) _m.Watch(null);
            else _m.Watch(_m.OtherFight);
            RefreshCards();
        }

        void TakeCard(int i)
        {
            if (!CardsOpen || _closeAt > 0f || _m.me.cards == null || _cards[i].until > 0f) return;
            var c = _cards[i];
            var from = c.icon.rectTransform;
            var sprite = c.icon.sprite;
            bool free = _m.Free;
            if (!_m.Take(i))
            {
                c.kick = -1f;
                Haptics.Play(HapticKind.Fail);
                return;
            }
            Haptics.Play(HapticKind.Success);
            var inside = _m.surprise;
            _m.surprise = null;
            if (inside == null)     // (what is in a mystery card shows up among his cards only after it has turned over)
            {
                StartCoroutine(FlyIcon(sprite, from.position, from.rect.width));
                RefreshOwn();
            }
            if (free) for (int k = 0; k < 3; k++) _cards[k].kick = 0f;
            else if (inside == null) Fill(c, _m.me.cards[i], true);
            if (inside != null)
            {
                c.inside = inside;
                c.turn = 1f;
                c.until = Time.unscaledTime + ShowsInside;
            }
            RefreshCards();
            // nothing left that he could take: back to training, once he has seen what he got
            if (!_m.CanTake) _closeAt = Time.unscaledTime + (inside != null ? ShowsInside + 0.4f : free ? 0.35f : 0.9f);
        }

        /// <summary>A mystery card on its way: it turns over, shows for a moment what was in it, and makes room for a new card.</summary>
        void Uncover(int i, float dt)
        {
            var c = _cards[i];
            if (c.until <= 0f) return;
            float was = c.turn, until = c.until;
            c.turn = Mathf.MoveTowards(was, 0f, dt / 0.4f);
            if (was > 0.5f && c.turn <= 0.5f)
            {
                // the other side
                float turn = c.turn;
                Fill(c, c.inside, false);
                c.turn = turn;
                c.until = until;
                c.token.enabled = false;
                c.moreBox.SetActive(false);
                c.cost.text = "YOURS!";
                c.cost.rectTransform.anchoredPosition = new Vector2(0f, 4f);
                Haptics.Play(c.inside.tier == PerkTier.Prism ? HapticKind.Heavy : HapticKind.Medium);
                RefreshCards();
            }
            if (Time.unscaledTime < until) return;
            StartCoroutine(FlyIcon(c.icon.sprite, c.icon.rectTransform.position, c.icon.rectTransform.rect.width));
            RefreshOwn();
            if (_m.me.cards != null) Fill(c, _m.me.cards[i], true);
            else c.until = 0f;
            RefreshCards();
        }

        void Reroll(int i)
        {
            if (!CardsOpen || _closeAt > 0f || _cards[i].until > 0f || !_m.Reroll(i)) return;
            Fill(_cards[i], _m.me.cards[i], true);
            RefreshCards();
            if (!_m.CanTake) _closeAt = Time.unscaledTime + 1.4f;
        }

        /// <summary>Another card lies in this place, and not because the player wanted it.</summary>
        public void Changed(int i)
        {
            Fill(_cards[i], _m.me.cards[i], true);
            RefreshCards();
        }

        /// <summary>A friend pressed READY, or took it back.</summary>
        public void FriendIsReady(BrawlHero who)
        {
            foreach (var mate in _mates) if (mate.hero == who) mate.kick = 1f;
            if (_m.ReadyFor(who) && _home) Haptics.Play(HapticKind.Light);
            RefreshCards();
        }

        /// <summary>The picture of what was taken flies up to the hero.</summary>
        IEnumerator FlyIcon(Sprite sprite, Vector3 from, float size)
        {
            var im = Art(_root, "Taken", sprite, size, size, 0f, 0f, Color.white);
            im.rectTransform.position = from;
            Vector2 a = im.rectTransform.anchoredPosition, b = a + new Vector2(0f, 420f);
            var cam = Camera.main;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.42f)
            {
                float k = Ease(t);
                // (every frame: the camera begins to move when the cards go away)
                if (cam != null && _m.me.body != null && UiUtil.WorldToOverlay(cam, _root, _m.me.body.transform.position + Vector3.up, out Vector2 at)) b = at;
                im.rectTransform.anchoredPosition = Vector2.Lerp(a, b, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 90f);
                im.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, k);
                yield return null;
            }
            Destroy(im.gameObject);
        }

        /// <summary>Everything he has, the newest on the right.</summary>
        public void RefreshOwn()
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
            // over the bar the friends' faces stand at the right end of this line: it moves away from them, and closer together
            float end = _mates.Count > 0 ? 428f - 76f * (_mates.Count - 1) : 533f;
            float step = n > 1 ? Mathf.Min(74f, (end + 467f) / (n - 1)) : 0f;
            _ownShift = Mathf.Min(0f, end - (n - 1) * step * 0.5f - 33f);
            for (int i = 0; i < n; i++)
            {
                var box = Box(_own, "Has", 66f, 66f, (i - (n - 1) * 0.5f) * step, 0f);
                Art(box, "Edge", K.round, 66f, 66f, 0f, 0f, TierColor(seen[i].tier));
                Art(box, "Inner", K.round, 58f, 58f, 0f, 0f, Navy);
                Art(box, "Icon", K.Icon(seen[i].perk.icon), 46f, 46f, 0f, 0f, Color.white);
                if (many[i] > 1) Letters(box, "x" + many[i], 26f, 18f, -20f, 60f, Gold);
                else if (seen[i].perk.id == "hunter" && _m.me.hunted > 0) Letters(box, "+" + Mathf.RoundToInt(_m.me.Hunt) + "%", 24f, 6f, -22f, 80f, Gold);
                else if (seen[i].perk.id == "money" && _m.me.Money > 0f) Letters(box, "+" + Mathf.RoundToInt(_m.me.Money) + "%", 24f, 6f, -22f, 80f, Gold);
                _ownIcons.Add(box.gameObject);
            }
        }

        void RefreshCards()
        {
            if (_table == null) return;
            var cards = _m.me != null ? _m.me.cards : null;
            int can = 0;
            for (int i = 0; i < 3; i++)
            {
                var c = _cards[i];
                if (c.offer == null) continue;
                bool opens = c.until > 0f;      // (a mystery card that is his already)
                bool pays = _m.Free || opens || _m.me.tokens >= c.offer.Price;
                if (pays && !opens) can++;
                c.price.sprite = pays ? K.skin.green : K.gray;
                c.cost.color = pays ? Color.white : new Color(1f, 0.6f, 0.58f);
                c.swap.gameObject.SetActive(cards != null && !c.offer.swapped && !opens);
            }
            _own.gameObject.SetActive(_home && _m.Watching == null);
            _watch.gameObject.SetActive(_home && (_m.OtherFight != null || _m.Watching != null));
            _watchWord.text = _m.Watching != null ? "BACK" : "WATCH";
            // the way back to the cards: loud when there is something he can pay
            _wantShow = Training && cards != null;
            _show.sprite = can > 0 ? K.skin.yellow : K.gray;
            _badge.SetActive(can > 0);
            _badgeWord.text = can.ToString();
            bool first = _m.Free && cards != null;      // the present comes before anything else
            _hide.gameObject.SetActive(true);
            _ready.sprite = _m.Ready || first ? K.gray : K.skin.green;
            _readyWord.text = first ? "PICK FIRST" : _m.Ready ? "WAITING" : "READY";
            foreach (var mate in _mates)
            {
                bool set = _m.ReadyFor(mate.hero);
                mate.tick.SetActive(set);
                mate.ring.color = set ? new Color(0.35f, 0.9f, 0.32f) : Soft;
            }
        }

        /// <summary>
        /// Where everything stands. The table and the bar on its upper edge slide in from below together. READY leaves the bar when they go
        /// and takes its place over the sticks, next to CARDS, or alone in the middle when there are no cards to come back to.
        /// </summary>
        void PlaceTable(float dt, bool rests)
        {
            float up = Ease(_tableUp), here = Ease(_hereUp);
            Move(_table, 0f, (up - 1f) * Slide);
            Move(_dock, 0f, DockY + (up - 1f) * Slide);
            Show(_table, _tableUp > 0f);
            Show(_dock, _tableUp > 0f);

            float side = (ShowW + RowGap + ReadyW) * 0.5f;
            _readyX = Mathf.Lerp(_readyX, _wantShow ? side - ReadyW * 0.5f : 0f, _tableUp > 0.9f || _hereUp < 0.1f ? 1f : 1f - Mathf.Exp(-16f * dt));
            var size = Vector2.Lerp(new Vector2(ReadyW, RowH), new Vector2(264f, 96f), up);
            var ready = _ready.rectTransform;
            if (ready.sizeDelta != size) ready.sizeDelta = size;
            Move(ready, Mathf.Lerp(_readyX, 386f, up), Mathf.Lerp(-RowH, Mathf.Lerp(RowY, DockY, up), here));
            for (int i = 0; i < _mates.Count; i++)
            {
                // the friends: over the bar they stand on READY's upper edge, while he trains beside it. Its word stays free
                var mate = _mates[i];
                var at = Vector2.Lerp(new Vector2(size.x * 0.5f + 42f + (_mates.Count - 1 - i) * 62f, 0f), new Vector2(size.x * 0.5f - 34f - i * 76f, size.y * 0.5f + 36f), up);
                Move(mate.box, at.x, at.y);
                Size(mate.box, Mathf.Lerp(0.8f, 1f, up) * (mate.kick > 0f ? Mathf.Lerp(0.5f, 1f, Bounce(1f - mate.kick)) : 1f));
            }
            Show(ready, _hereUp > 0f && !rests);

            // CARDS pops up once the table is out of its way
            bool pop = _wantShow && _tableUp < 0.4f;
            _showIn = Mathf.MoveTowards(_showIn, pop ? 1f : 0f, dt / (pop ? 0.3f : 0.12f));
            var show = _show.rectTransform;
            Show(show, _showIn > 0f);
            Move(show, rests ? 0f : ShowW * 0.5f - side, RowY);
            Size(show, pop ? Bounce(_showIn) * (_badge.activeSelf ? 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 5f) : 1f) : Ease(_showIn));

            Move(_own, _ownShift * up, Mathf.Lerp(OwnY, DockY + 100f, up));
            float see = here * (1f - up);
            if (_timerGroup.alpha != see) _timerGroup.alpha = see;
            Show(_timer, see > 0f);
        }

        // (nothing is touched that stays as it is, or the canvas would be built again every frame)
        static void Show(Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
        static void Move(RectTransform r, float x, float y) { var at = new Vector2(x, y); if (r.anchoredPosition != at) r.anchoredPosition = at; }
        static void Size(Transform t, float size) { if (t.localScale.x != size) t.localScale = Vector3.one * size; }

        BrawlFight _otherSeen;
        int _saidTokens = -1, _saidClock = -2, _paidWith = -1;

        /// <summary>The clock, on the bar and while he trains. In the last seconds it is red and beats.</summary>
        void TickClock(bool rests)
        {
            bool still = _m.OtherFight != null;
            bool waits = (still || _m.ComingBack) && (_m.clock <= 5.01f || _m.Ready) || rests;
            int left = Mathf.CeilToInt(_m.clock);
            int say = waits ? still ? -1 : -3 : left;
            if (say != _saidClock)
            {
                _saidClock = say;
                string others = still ? "STILL FIGHTING" : "COMING BACK";
                _clockHead.text = waits ? "THE OTHERS ARE" : "NEXT FIGHT IN";
                _clock.text = waits ? others : left.ToString();
                _timerHead.text = waits ? "THE OTHERS ARE " + others : "NEXT FIGHT IN";
                _timerHead.rectTransform.anchoredPosition = new Vector2(waits ? 0f : -42f, 0f);
                _timerNumber.text = waits ? "" : left.ToString();
                float w = waits ? 590f : 366f;
                _timerEdge.sizeDelta = new Vector2(w, 70f);
                _timerBack.sizeDelta = new Vector2(w - 10f, 60f);
            }
            bool last = !waits && left <= 5;
            _clock.color = _timerNumber.color = last ? Bad : Color.white;
            float beat = last ? Mathf.Repeat(_m.clock, 1f) : 0f;
            Size(_timerNumber.transform, 1f + 0.35f * beat * beat * beat);
        }

        void TickCards(float dt)
        {
            if (_closeAt > 0f && Time.unscaledTime >= _closeAt) Open(false);
            if (_m.OtherFight != _otherSeen) { _otherSeen = _m.OtherFight; RefreshCards(); }
            _tableUp = Mathf.MoveTowards(_tableUp, CardsOpen ? 1f : 0f, dt / 0.26f);
            _hereUp = Mathf.MoveTowards(_hereUp, _home && _m.Watching == null ? 1f : 0f, dt / 0.26f);
            // a round without a fight for him: there is nothing to be ready for
            bool rests = _m.fights.Count > 0 && _m.fights[0].round == _m.round && _m.FightOf(_m.me.team) == null;
            PlaceTable(dt, rests || _m.me.team.Out);
            if (!_home) return;
            if (_paidWith != _m.me.tokens) { _paidWith = _m.me.tokens; RefreshCards(); }
            _shownTokens = Mathf.MoveTowards(_shownTokens, _m.me.tokens, dt * Mathf.Max(200f, Mathf.Abs(_m.me.tokens - _shownTokens) * 5f));
            int have = Mathf.RoundToInt(_shownTokens);
            if (have != _saidTokens) { _saidTokens = have; _tokens.text = _showTokens.text = have.ToString(); }
            TickClock(rests);
            foreach (var mate in _mates) mate.kick = Mathf.MoveTowards(mate.kick, 0f, dt / 0.35f);
            if (_tableUp <= 0f) return;
            _openFor += dt;
            float save = Mathf.MoveTowards(_save.alpha, _m.Saving ? 1f : 0f, dt / 0.2f);
            if (_save.alpha != save) { _save.alpha = save; Size(_save.transform, 0.8f + 0.2f * save); }
            float seen = Time.unscaledTime - _savedAt;
            float shows = seen < 0f || seen > 2.6f ? 0f : Mathf.Min(1f, (2.6f - seen) * 2.5f);
            if (_saved.alpha != shows) _saved.alpha = shows;
            if (shows > 0f) Size(_saved.transform, Bounce(seen / 0.3f));
            for (int i = 0; i < 3; i++)
            {
                var c = _cards[i];
                Uncover(i, dt);
                TintCard(c);
                // they come one after the other
                float t = (_openFor - 0.1f - 0.07f * i) / 0.28f;
                c.group.alpha = _closeAt > 0f && _m.Free ? 1f - Ease(1f - (_closeAt - Time.unscaledTime) / 0.3f) : Mathf.Clamp01(t * 2f);
                c.root.anchoredPosition = new Vector2((i - 1) * CardStep, CardY - (t < 1f ? 170f * (1f - Bounce(t)) : 0f));
                Kick(c, dt);
            }
        }
    }
}
