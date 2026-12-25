using System;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// After a K.O.: a countdown and the heroes in up to three rows. A tap on one only picks him, so there is time to look at another one and
    /// to change one's mind (the user's wish, 25 Dec). READY brings the player back as the one that is picked, and so does the clock at 0.
    /// Up to twelve heroes always fit (the cards get smaller); with more the rows scroll sideways. RespawnPicker shows it and keeps the choice.
    /// </summary>
    public class KnockoutView : UiView
    {
        public MatchManager match;
        const string Cards = "Safe/Page/Sheet/View/Content/", Key = "Safe/Page/Sheet/Ready";
        /// <summary>The sheet slides in; only then taps count, so a thumb that was still throwing picks nothing. READY lies where the ulti button and the
        /// edge of the throwing stick were, so it comes up later than the heroes and can't be pressed by mistake.</summary>
        const float SlideIn = 0.24f, TapsFrom = 0.4f, ReadyFrom = 0.6f, ReadyIn = 0.25f, Jump = 0.24f;
        float _until, _duration, _since, _pickedAt;
        float _rest = float.NaN;
        int _choice, _left = -1;
        Action<int> _pick;
        Action _ready;
        bool _built, _done;

        void Build()
        {
            if (_built) return;
            _built = true;
            var template = T(Cards + "Card");
            for (int i = 0; i < Champions.Count; i++)
            {
                int hero = i;
                var def = Champions.Get(i);
                var card = Instantiate(template, template.parent);
                card.name = "Card" + i;
                card.gameObject.SetActive(true);
                HeroBackdrop.On(card.Find("Art/Rays"), i);
                RarityFrame.On(card, i);
                HeroPop.On(card, def);
                card.GetComponent<Button>().onClick.AddListener(() => Choose(hero));
                Txt(Cards + "Card" + i + "/Name", def.displayName.ToUpperInvariant());
            }
            if (T(Key + "/Key") is Transform key) key.GetComponent<Button>().onClick.AddListener(Ready);
        }

        public void Show(float seconds, int current, Action<int> pick, Action ready)
        {
            Build();
            _pick = pick;
            _ready = ready;
            _done = false;
            _duration = Mathf.Max(0.01f, seconds);
            _until = Time.unscaledTime + seconds;
            _left = -1;
            _since = 0f;
            _pickedAt = 0f;
            _choice = current;
            bool ranked = match != null && match.Ranked;
            int shown = 0;
            for (int i = 0; i < Champions.Count; i++)
            {
                bool mine = PlayerProfile.Owned(i) || i == current;
                if (mine) shown++;
                Show(Cards + "Card" + i, mine);
                Show(Cards + "Card" + i + "/Power", ranked); // matches with friends are even, so it says nothing there
                Txt(Cards + "Card" + i + "/Power/Number", PlayerProfile.Power(i).ToString());
            }
            for (int i = 0; i < Champions.Count; i++) if (T(Cards + "Card" + i) is Transform card) card.localScale = Vector3.one;
            Fit(shown);
            Paint();
            Slide();
            Move();
        }

        void Slide()
        {
            var sheet = R("Safe/Page/Sheet");
            if (!sheet) return;
            if (float.IsNaN(_rest)) _rest = sheet.anchoredPosition.y;
            sheet.anchoredPosition = new Vector2(sheet.anchoredPosition.x, _rest - sheet.sizeDelta.y * (1f - Ease(_since / SlideIn)));
        }

        /// <summary>One row up to three heroes, two up to eight, then three, always in the middle. All of them must be on the screen: nobody looks for one beside it in five seconds.</summary>
        void Fit(int shown)
        {
            var content = R(Cards.TrimEnd('/'));
            if (!content || !content.TryGetComponent<GridLayoutGroup>(out var grid)) return;
            int rows = shown > 8 ? 3 : shown > 3 ? 2 : 1, needed = Mathf.Max(1, (shown + rows - 1) / rows), columns = Mathf.Min(needed, 4);
            grid.constraintCount = rows;
            var window = ((RectTransform)content.parent).sizeDelta;
            float wide = grid.padding.horizontal + columns * grid.cellSize.x + (columns - 1) * grid.spacing.x;
            float tall = grid.padding.vertical + rows * grid.cellSize.y + (rows - 1) * grid.spacing.y;
            float k = Mathf.Min(1f, Mathf.Min(window.x / wide, window.y / tall));
            content.sizeDelta = new Vector2(content.sizeDelta.x, tall);
            content.localScale = new Vector3(k, k, 1f);
            // when all of them fit nothing scrolls (a ScrollRect would push them to the left edge)
            if (content.parent.TryGetComponent<ScrollRect>(out var scroll))
            {
                scroll.StopMovement();
                scroll.enabled = needed > columns;
            }
            // Switching the ScrollRect off makes Unity skip the layout of everything below it that was asked for in this frame. On the first K.O.
            // of a session the row then kept a width of 0 and the cards hung over the left edge, half of one to be seen. So it is laid out here.
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            _place = new Vector2(Mathf.Max(0f, (window.x - wide * k) * 0.5f), 0f);
            content.anchoredPosition = _place;
            _held = needed <= columns ? content : null;
        }

        /// <summary>Where the row of cards belongs. While all of them fit it stays there, whatever a thumb does to it.</summary>
        Vector2 _place;
        RectTransform _held;

        void LateUpdate()
        {
            if (_held && _held.anchoredPosition != _place) _held.anchoredPosition = _place;
        }

        void Choose(int hero)
        {
            if (_since < TapsFrom || _done) return;
            if (T(Cards + "Card" + _choice) is Transform old) old.localScale = Vector3.one;
            _choice = hero;
            _pickedAt = _since;
            _pick?.Invoke(hero);
            Haptics.Play(HapticKind.Light);
            Paint();
        }

        void Ready()
        {
            if (_since < ReadyFrom + ReadyIn || _done) return;
            _done = true;
            Haptics.Play(HapticKind.Medium);
            _ready?.Invoke();
        }

        /// <summary>The hero that was tapped jumps a little, and READY with him: that is what to press next.</summary>
        void Move()
        {
            float t = Mathf.Clamp01((_since - _pickedAt) / Jump), jump = _pickedAt > 0f ? Mathf.Sin(t * Mathf.PI) : 0f;
            if (_pickedAt > 0f && T(Cards + "Card" + _choice) is Transform chosen) chosen.localScale = Vector3.one * (1f + 0.1f * jump);
            if (T(Key) is Transform key) key.localScale = Vector3.one * (Pop((_since - ReadyFrom) / ReadyIn) * (1f + 0.07f * jump));
            if (t >= 1f) _pickedAt = 0f;
        }

        void Paint()
        {
            for (int i = 0; i < Champions.Count; i++)
            {
                Show(Cards + "Card" + i + "/Selected", i == _choice);
                Show(Cards + "Card" + i + "/Check", i == _choice);
            }
            var def = Champions.Get(_choice);
            if (def != null) Txt("Safe/Page/Sheet/Text", "<color=#FFD63A>" + def.displayName.ToUpperInvariant() + "</color>   " + def.tagline);
        }

        void Update()
        {
            _since += Time.unscaledDeltaTime;
            Slide();
            Move();
            float left = Mathf.Max(0f, _until - Time.unscaledTime);
            var ring = T("Safe/Page/Sheet/Clock/Ring");
            if (ring) ring.GetComponent<Image>().fillAmount = left / _duration;
            int whole = Mathf.CeilToInt(left);
            var number = R("Safe/Page/Sheet/Clock/Number");
            if (whole != _left)
            {
                _left = whole;
                Txt("Safe/Page/Sheet/Clock/Number", whole.ToString());
            }
            // each second lands with a small bump
            if (number) number.localScale = Vector3.one * (1f + 0.35f * Mathf.Pow(Mathf.Clamp01(1f - (whole - left) / 0.35f), 2f));
        }
    }
}
