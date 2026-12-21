using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Fits this RectTransform to the phone's safe area (notch, rounded corners, home bar).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect _applied;

        void OnEnable() => Apply();

        void Update()
        {
            if (Screen.safeArea != _applied) Apply();
        }

        void Apply()
        {
            Rect area = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            _applied = area;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            rt.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
