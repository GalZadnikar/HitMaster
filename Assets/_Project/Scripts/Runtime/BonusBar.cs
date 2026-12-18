using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// HUD stack of the bonuses a fighter has right now. One chip per bonus type; a chip shows while the
    /// bonus is active, its bar drains with the time left, and the active chips pack together
    /// (stacked down the side of the screen, under the fighter's name).
    /// </summary>
    public class BonusBar : MonoBehaviour
    {
        public Fighter fighter;
        [Tooltip("One per BonusType, in enum order.")]
        public RectTransform[] chips = new RectTransform[Bonus.Count];
        [Tooltip("Timer bar inside each chip, in enum order.")]
        public RectTransform[] fills = new RectTransform[Bonus.Count];
        [Tooltip("Optional text of each chip, in enum order (the special bonus is named by the champion).")]
        public Text[] labels = new Text[0];
        [Tooltip("Chips sit against the right edge (enemy side).")]
        public bool rightAligned;
        [Tooltip("On = chips stack downwards. Off = they line up sideways.")]
        public bool vertical = true;
        public float spacing = 8f;

        public Image specialIcon;

        readonly bool[] _shown = new bool[Bonus.Count];
        readonly float[] _pop = new float[Bonus.Count];

        readonly int[] _seconds = new int[Bonus.Count];

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, .5f);
            rect.pivot = new Vector2(0f, .5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        void Awake()
        {
            vertical = true;
            spacing = 7f;
            for (int i = 0; i < chips.Length && i < Bonus.Count; i++)
            {
                var chip = chips[i];
                if (!chip) continue;
                chip.sizeDelta = new Vector2(300f, 68f);
                var icon = chip.Find("Power") as RectTransform;
                if (icon) Place(icon, 10, 0, 46, 46);
                float left = icon ? 64 : 12;
                if (i < fills.Length && fills[i])
                    Place((RectTransform)fills[i].parent, left, -21, 286 - left, 9);
                if (i >= labels.Length || !labels[i]) continue;
                var label = labels[i];
                Place(label.rectTransform, left, 6, 286 - left, 39);
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 17;
                label.resizeTextMaxSize = label.fontSize = 28;
            }
        }

        void OnEnable()
        {
            for (int i = 0; i < chips.Length && i < Bonus.Count; i++)
            {
                _shown[i] = false;
                if (chips[i] != null) chips[i].gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (fighter == null) return;
            float x = 0f;
            for (int i = 0; i < Bonus.Count && i < chips.Length; i++)
            {
                var chip = chips[i];
                if (chip == null) continue;
                var type = (BonusType)i;
                bool on = fighter.HasBonus(type);
                if (on != _shown[i])
                {
                    _shown[i] = on;
                    chip.gameObject.SetActive(on);
                    if (on)
                    {
                        _pop[i] = 1f;
                        if (type == BonusType.Special && specialIcon != null && fighter.Champion?.specialIcon != null)
                        {
                            specialIcon.sprite = fighter.Champion.specialIcon;
                            specialIcon.color = fighter.Champion.color;
                        }
                        _seconds[i] = 0;
                    }
                }
                if (!on) continue;

                float fraction = fighter.BonusRemaining01(type);
                int seconds = Mathf.CeilToInt(fighter.BonusSecondsLeft(type));
                if (seconds != _seconds[i])
                {
                    if (seconds > _seconds[i]) _pop[i] = 1f;
                    _seconds[i] = seconds;
                    if (i < labels.Length && labels[i] != null)
                    {
                        string name = Bonus.Announcement(type, fighter.Champion).TrimEnd('!');
                        labels[i].text = $"{name}  {seconds}s";
                        labels[i].color = seconds <= 2 ? new Color(1f, .72f, .28f) : Color.white;
                    }
                }
                if (i < fills.Length && fills[i] != null) fills[i].anchorMax = new Vector2(fraction, 1f);
                chip.anchoredPosition = vertical ? new Vector2(0f, -x) : new Vector2(rightAligned ? -x : x, 0f);
                x += (vertical ? chip.rect.height : chip.rect.width) + spacing;

                _pop[i] = Mathf.MoveTowards(_pop[i], 0f, Time.unscaledDeltaTime * 5f);
                chip.localScale = Vector3.one * (1f + 0.12f * _pop[i] * _pop[i]);
            }
        }
    }
}
