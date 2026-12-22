using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Small UI label + bar that follows something in the world (used over bonus boxes).</summary>
    public class WorldTag : MonoBehaviour
    {
        public Text label;
        public Image icon;
        public Sprite[] bonusIcons;

        public void ShowBonus(BonusType type, ChampionDef champion)
        {
            if (icon == null || bonusIcons == null || (int)type >= bonusIcons.Length) return;
            bool special = type == BonusType.Special && champion?.specialIcon != null;
            icon.sprite = special ? champion.specialIcon : bonusIcons[(int)type];
            icon.color = special ? champion.color : Bonus.Color(type);
            if (label != null)
            {
                label.text = Bonus.Label(type, champion);
                label.color = icon.color;
            }
            if (fillImage != null) fillImage.color = icon.color;
        }

        public RectTransform fill;
        public Image fillImage;

        Transform _target;
        Vector3 _offset;
        Camera _cam;
        RectTransform _rect, _layer;

        public void Follow(Transform target, Vector3 offset, string text, Color color, Camera cam)
        {
            _rect = (RectTransform)transform;
            _layer = (RectTransform)transform.parent;
            _target = target;
            _offset = offset;
            _cam = cam;
            if (label != null) { label.text = text; label.color = color; }
            if (fillImage != null) fillImage.color = color;
            SetFill(1f);
            LateUpdate();
        }

        /// <summary>Nothing but the bar: for things without a name.</summary>
        public void OnlyBar()
        {
            foreach (string part in new[] { "Badge", "Label", "Power" })
            {
                var t = transform.Find(part);
                if (t != null) t.gameObject.SetActive(false);
            }
        }

        public void SetFill(float value01)
        {
            if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(value01), 1f);
        }

        void LateUpdate()
        {
            if (_target == null) { Destroy(gameObject); return; }
            if (UiUtil.WorldToOverlay(_cam, _layer, _target.position + _offset, out Vector2 pos))
                _rect.anchoredPosition = pos;
        }
    }
}
