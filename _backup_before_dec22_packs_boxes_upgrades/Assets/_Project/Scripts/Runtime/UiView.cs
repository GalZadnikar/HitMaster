using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A screen built by the editor whose parts are found by name.</summary>
    public abstract class UiView : MonoBehaviour
    {
        protected Transform T(string path) => transform.Find(path);
        protected RectTransform R(string path) => transform.Find(path) as RectTransform;
        protected void Txt(string path, string value) { var t = T(path); if (t && t.TryGetComponent<TMP_Text>(out var text)) text.text = value; }
        protected void Show(string path, bool on) { var t = T(path); if (t && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
        protected void Pic(string path, Sprite sprite) { var t = T(path); if (t && t.TryGetComponent<Image>(out var i)) { i.sprite = sprite; i.enabled = sprite != null; } }
        protected void Tint(string path, Color color)
        {
            var t = T(path);
            if (!t || !t.TryGetComponent<Graphic>(out var g)) return;
            if (g is UiShape shape) shape.bottom = color;
            g.color = color;
        }
        protected void Bar(string path, float amount)
        {
            var t = R(path);
            if (!t) return;
            if (t.gameObject.activeSelf != amount > 0f) t.gameObject.SetActive(amount > 0f);
            t.anchorMax = new Vector2(Mathf.Clamp(amount, 0.08f, 1f), t.anchorMax.y);
        }

        protected static Sprite Art(ChampionDef def) => def == null ? null : def.cardArt != null ? def.cardArt : def.portrait;

        /// <summary>Starts at 0, passes 1 a little and settles there.</summary>
        protected static float Pop(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f + 2.4f * Mathf.Pow(t - 1f, 3f) + 1.4f * Mathf.Pow(t - 1f, 2f);
        }

        protected static float Ease(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }
    }
}
