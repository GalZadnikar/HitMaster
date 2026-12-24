using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The dark shade behind the bars at the top of a match, and the one behind the sticks at the bottom. What is on them stays
    /// inside the phone's safe area, but the shade goes on to the real edge of the screen: up behind the camera cutout, and down
    /// behind the iPhone's home bar. Its pivot is the edge it runs over.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UiBleedTop : MonoBehaviour
    {
        [Tooltip("How far the shade reaches into the safe area.")]
        public float height = 370f;
        [Tooltip("It belongs to the bottom edge of the screen instead of the top.")]
        public bool bottom;
        Canvas _canvas;
        readonly Vector3[] _corners = new Vector3[4];

        void OnEnable() => Fit();
        void LateUpdate() => Fit();

        void Fit()
        {
            if (_canvas == null)
            {
                var near = GetComponentInParent<Canvas>(true);
                if (near == null) return;
                _canvas = near.rootCanvas;
            }
            // from the edge of the parent (the safe area) to the edge of the whole screen
            ((RectTransform)_canvas.transform).GetWorldCorners(_corners);
            var parent = (RectTransform)transform.parent;
            float over = Mathf.Max(0f, bottom ? parent.rect.yMin - parent.InverseTransformPoint(_corners[0]).y : parent.InverseTransformPoint(_corners[1]).y - parent.rect.yMax);
            var r = (RectTransform)transform;
            var size = new Vector2(r.sizeDelta.x, height + over);
            float at = bottom ? -over : over;
            if (Mathf.Abs(size.y - r.sizeDelta.y) < 0.1f && Mathf.Abs(r.anchoredPosition.y - at) < 0.1f) return;
            r.sizeDelta = size;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, at);
        }
    }
}
