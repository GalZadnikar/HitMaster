using System;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// After a K.O.: a countdown and the heroes in two rows, so the player can come back as another one.
    /// Up to eight heroes always fit (the cards get smaller); with more the rows scroll sideways. RespawnPicker shows it and keeps the choice.
    /// </summary>
    public class KnockoutView : UiView
    {
        public MatchManager match;
        const string Cards = "Safe/Page/Sheet/View/Content/";
        float _until, _duration;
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
            Fit(shown);
            Paint();
        }

        /// <summary>A fourth column would be off the screen, and nobody looks for it in five seconds.</summary>
        void Fit(int shown)
        {
            var content = R(Cards.TrimEnd('/'));
            if (!content || !content.TryGetComponent<GridLayoutGroup>(out var grid)) return;
            int columns = Mathf.Clamp((shown + 1) / 2, 3, 4);
            float needed = grid.padding.horizontal + columns * grid.cellSize.x + (columns - 1) * grid.spacing.x;
            float k = Mathf.Min(1f, ((RectTransform)content.parent).sizeDelta.x / needed);
            content.localScale = new Vector3(k, k, 1f);
            content.anchoredPosition = Vector2.zero;
        }

        void Choose(int hero)
        {
            _choice = hero;
            _pick?.Invoke(hero);
            Haptics.Play(HapticKind.Light);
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
