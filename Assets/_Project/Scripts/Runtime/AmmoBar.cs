using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Ammo segments under a fighter's floating health bar: one segment per ammo, the next one fills up as it
    /// reloads. The segments are created to match the champion's ammo count.
    /// </summary>
    public class AmmoBar : MonoBehaviour
    {
        public Fighter fighter;
        public Color fullColor = new Color(1f, 0.62f, 0.1f);
        public Color reloadingColor = new Color(1f, 0.85f, 0.55f, 0.75f);
        public Color backColor = new Color(0.04f, 0.05f, 0.08f, 0.85f);
        [Tooltip("Gap between segments, in canvas units.")]
        public float gap = 5f;
        public float border = 2.5f;
        [Tooltip("Optional sprite for the segments (rounded bar...).")]
        public Sprite sprite;

        RectTransform[] _fills = new RectTransform[0];
        Image[] _fillImages = new Image[0];
        int _built = -1;
        CanvasGroup _group;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        void LateUpdate()
        {
            if (fighter == null) return;
            if (fighter.maxAmmo != _built) Rebuild(fighter.maxAmmo);
            _group.alpha = fighter.IsAlive ? 1f : 0f;

            for (int i = 0; i < _fills.Length; i++)
            {
                // the first throw from a full hand leaves ice or fire on the ground: its segment has a colour of its own
                bool frost = fighter.Kind == ShotKind.Frost, special = frost || fighter.Kind == ShotKind.Fire;
                int index = special ? _fills.Length - 1 - i : i;
                float f = Mathf.Clamp01(fighter.Ammo - index);
                _fills[i].anchorMax = new Vector2(f, 1f);
                _fillImages[i].color = !special || i > 0 ? (f >= 1f ? fullColor : reloadingColor)
                    : frost ? (fighter.IceReady ? new Color(.08f, .58f, 1f) : new Color(.36f, .72f, 1f, .62f))
                    : fighter.FireReady ? new Color(1f, .16f, .08f) : new Color(1f, .42f, .3f, .62f);
            }
        }

        void Rebuild(int count)
        {
            _built = count;
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            count = Mathf.Clamp(count, 1, 8);
            _fills = new RectTransform[count];
            _fillImages = new Image[count];

            float width = ((RectTransform)transform).rect.width;
            float segment = (width - gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                var back = NewImage("Ammo" + (i + 1), transform, backColor);
                var rt = back.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(i * (segment + gap), 0f);
                rt.sizeDelta = new Vector2(segment, 0f);

                var inner = new GameObject("Inner", typeof(RectTransform)).GetComponent<RectTransform>();
                inner.SetParent(rt, false);
                inner.anchorMin = Vector2.zero;
                inner.anchorMax = Vector2.one;
                inner.offsetMin = new Vector2(border, border);
                inner.offsetMax = new Vector2(-border, -border);

                var fill = NewImage("Fill", inner, fullColor);
                var frt = fill.rectTransform;
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.pivot = new Vector2(0f, 0.5f);
                frt.offsetMin = frt.offsetMax = Vector2.zero;
                _fills[i] = frt;
                _fillImages[i] = fill;
            }
        }

        Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 2;
            }
            img.color = color;
            img.raycastTarget = false;
            return img;
        }
    }
}
