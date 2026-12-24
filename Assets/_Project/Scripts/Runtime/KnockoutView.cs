using System;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// After a K.O.: a countdown and the heroes in two or three rows. A tap on one brings the player back at once, as that hero.
    /// Up to twelve heroes always fit (the cards get smaller); with more the rows scroll sideways. RespawnPicker shows it and keeps the choice.
    /// </summary>
    public class KnockoutView : UiView
    {
        public MatchManager match;
        const string Cards = "Safe/Page/Sheet/View/Content/";
        /// <summary>The sheet slides in; only then taps count, so a thumb that was still throwing picks nothing.</summary>
        const float SlideIn = 0.24f, TapsFrom = 0.4f;
        float _until, _duration, _since, _pickedAt;
        float _rest = float.NaN;
        int _choice, _left = -1;
        Action<int> _pick;
        bool _built;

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
        }

        public void Show(float seconds, int current, Action<int> pick)
        {
            Build();
            _pick = pick;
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
        }

        void Slide()
        {
            var sheet = R("Safe/Page/Sheet");
            if (!sheet) return;
            if (float.IsNaN(_rest)) _rest = sheet.anchoredPosition.y;
            sheet.anchoredPosition = new Vector2(sheet.anchoredPosition.x, _rest - sheet.sizeDelta.y * (1f - Ease(_since / SlideIn)));
        }

        /// <summary>Two rows, or three from the ninth hero on. All of them must be on the screen: nobody looks for one beside it in five seconds.</summary>
        void Fit(int shown)
        {
            var content = R(Cards.TrimEnd('/'));
            if (!content || !content.TryGetComponent<GridLayoutGroup>(out var grid)) return;
            int rows = shown > 8 ? 3 : 2, columns = Mathf.Clamp((shown + rows - 1) / rows, 3, 4);
            grid.constraintCount = rows;
            var window = ((RectTransform)content.parent).sizeDelta;
            float wide = grid.padding.horizontal + columns * grid.cellSize.x + (columns - 1) * grid.spacing.x;
            float tall = grid.padding.vertical + rows * grid.cellSize.y + (rows - 1) * grid.spacing.y;
            float k = Mathf.Min(1f, Mathf.Min(window.x / wide, window.y / tall));
            content.sizeDelta = new Vector2(content.sizeDelta.x, tall);
            content.localScale = new Vector3(k, k, 1f);
            // when all of them fit nothing scrolls (a ScrollRect would push them to the left edge)
            if (content.parent.TryGetComponent<ScrollRect>(out var scroll)) scroll.enabled = (shown + rows - 1) / rows > columns;
            content.anchoredPosition = new Vector2(Mathf.Max(0f, (window.x - wide * k) * 0.5f), 0f);
        }

        void Choose(int hero)
        {
            if (_since < TapsFrom || _pickedAt > 0f) return;
            _choice = hero;
            _pickedAt = _since;
            _pick?.Invoke(hero);
            Haptics.Play(HapticKind.Medium);
            Paint();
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
            if (_pickedAt > 0f && T(Cards + "Card" + _choice) is Transform chosen)
                chosen.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Mathf.Clamp01((_since - _pickedAt) / 0.18f) * Mathf.PI));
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
