using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Draws its content smaller on screens too short for it (tablets), so nothing overlaps.</summary>
    public class UiFit : MonoBehaviour
    {
        [Tooltip("Height the content was laid out for.")]
        public float needed = 1850f;

        void OnEnable() => Fit();
        void Update() => Fit();

        void Fit()
        {
            var page = (RectTransform)transform;
            var screen = ((RectTransform)page.parent).rect;
            if (screen.height < 1f) return;
            float k = Mathf.Min(1f, screen.height / needed);
            page.localScale = new Vector3(k, k, 1f);
            page.sizeDelta = new Vector2(screen.width / k - screen.width, screen.height / k - screen.height);
        }
    }
}
