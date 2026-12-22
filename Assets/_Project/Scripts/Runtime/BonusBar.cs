using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The bonuses a fighter has right now, at the side of the screen: a round badge with the picture, a ring around it that runs
    /// out and the seconds that are left. No words: what a boost does is told in the menu (BOXES on the hero page).
    /// The badges stack downwards under the fighter's name and are made here, one per bonus type.
    /// </summary>
    public class BonusBar : MonoBehaviour
    {
        public Fighter fighter;
        [Tooltip("Badges sit against the right edge (enemy side).")]
        public bool rightAligned;
        [Tooltip("A white disc and a white ring of the same size (HitMaster > Build Power-Ups sets them).")]
        public Sprite disc, ring;
        public float size = 110f, spacing = 14f;

        // the old chips with words, still in the scene: they stay off
        [HideInInspector] public RectTransform[] chips = new RectTransform[0];
        [HideInInspector] public RectTransform[] fills = new RectTransform[0];
        [HideInInspector] public Text[] labels = new Text[0];
        [HideInInspector] public bool vertical = true;
        [HideInInspector] public Image specialIcon;

        class Badge
        {
            public RectTransform root;
            public Image ring, icon;
            public Text time;
            public int seconds;
            public float pop;
            public bool on;
        }

        readonly Badge[] _badges = new Badge[Bonus.Count];
        static readonly Color Hurry = new Color(1f, 0.72f, 0.28f);

        void OnEnable()
        {
            foreach (var chip in chips) if (chip != null) chip.gameObject.SetActive(false);
            foreach (var badge in _badges)
            {
                if (badge == null) continue;
                badge.on = false;
                badge.root.gameObject.SetActive(false);
            }
        }

        static RectTransform Node(string name, Transform parent, float size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(size, size);
            return r;
        }

        static Image Picture(string name, Transform parent, Sprite sprite, float size, Color color)
        {
            var image = Node(name, parent, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        Badge Make(BonusType type)
        {
            var badge = new Badge { root = Node("Bonus " + type, transform, size) };
            badge.root.anchorMin = badge.root.anchorMax = badge.root.pivot = new Vector2(rightAligned ? 1f : 0f, 1f);
            Picture("Edge", badge.root, disc, size, new Color(0.02f, 0.03f, 0.09f, 0.95f));
            Picture("Back", badge.root, disc, size - 10f, new Color(0.09f, 0.14f, 0.36f, 0.96f));
            badge.ring = Picture("Ring", badge.root, ring, size - 6f, Color.white);
            badge.ring.type = Image.Type.Filled;
            badge.ring.fillMethod = Image.FillMethod.Radial360;
            badge.ring.fillOrigin = (int)Image.Origin360.Top;
            badge.ring.fillClockwise = false;
            badge.icon = Picture("Icon", badge.root, null, size * 0.56f, Color.white);
            badge.icon.preserveAspect = true;
            badge.icon.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            badge.time = Node("Time", badge.root, 60f).gameObject.AddComponent<Text>();
            badge.time.rectTransform.anchoredPosition = new Vector2(0f, size * -0.4f);
            badge.time.font = labels.Length > 0 && labels[0] != null ? labels[0].font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            badge.time.fontSize = 38;
            badge.time.alignment = TextAnchor.MiddleCenter;
            badge.time.horizontalOverflow = HorizontalWrapMode.Overflow;
            badge.time.raycastTarget = false;
            var line = badge.time.gameObject.AddComponent<Outline>();
            line.effectColor = new Color(0.02f, 0.03f, 0.09f, 1f);
            line.effectDistance = new Vector2(3f, -3f);
            return badge;
        }

        void Update()
        {
            if (fighter == null) return;
            float y = 0f;
            for (int i = 0; i < _badges.Length; i++)
            {
                var type = (BonusType)i;
                bool on = fighter.HasBonus(type);
                if (!on && (_badges[i] == null || !_badges[i].on)) continue;
                var badge = _badges[i] ??= Make(type);
                if (on != badge.on)
                {
                    badge.on = on;
                    badge.root.gameObject.SetActive(on);
                    badge.seconds = 0;
                    badge.pop = 1f;
                    if (on) Dress(badge, type);
                }
                if (!on) continue;

                float left = fighter.BonusSecondsLeft(type);
                int seconds = Mathf.CeilToInt(left);
                if (seconds != badge.seconds)
                {
                    if (seconds > badge.seconds) badge.pop = 1f;   // the same one again: it starts over
                    badge.seconds = seconds;
                    badge.time.text = seconds.ToString();
                    badge.time.color = seconds <= 2 ? Hurry : Color.white;
                }
                badge.ring.fillAmount = fighter.BonusRemaining01(type);
                badge.root.anchoredPosition = new Vector2(0f, -y);
                y += size + spacing;
                badge.pop = Mathf.MoveTowards(badge.pop, 0f, Time.unscaledDeltaTime * 4f);
                float beat = left < 2f ? 0.05f * Mathf.Abs(Mathf.Sin(left * Mathf.PI * 2f)) : 0f;
                badge.root.localScale = Vector3.one * (1f + 0.28f * badge.pop * badge.pop + beat);
            }
        }

        void Dress(Badge badge, BonusType type)
        {
            var def = fighter.Champion;
            bool own = type == BonusType.Special && def != null && def.specialIcon != null;
            var pictures = GameFeel.Instance != null && GameFeel.Instance.itemTagPrefab != null ? GameFeel.Instance.itemTagPrefab.bonusIcons : null;
            badge.icon.sprite = own ? def.specialIcon : pictures != null && (int)type < pictures.Length ? pictures[(int)type] : null;
            badge.icon.color = badge.ring.color = own ? def.color : Bonus.Color(type);
        }
    }
}
