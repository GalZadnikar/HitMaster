using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The dark shade behind the bars at the top of a match. The bars stay inside the phone's safe area, but the shade goes on
    /// up to the real edge of the screen, behind the camera cutout. Its pivot is its top edge.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UiBleedTop : MonoBehaviour
    {
        [Tooltip("How far the shade reaches down from the top of the safe area.")]
        public float height = 370f;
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
            // from the top of the parent (the safe area) to the top of the whole screen
            ((RectTransform)_canvas.transform).GetWorldCorners(_corners);
            var parent = (RectTransform)transform.parent;
            float above = Mathf.Max(0f, parent.InverseTransformPoint(_corners[1]).y - parent.rect.yMax);
            var r = (RectTransform)transform;
            var size = new Vector2(r.sizeDelta.x, height + above);
            if (Mathf.Abs(size.y - r.sizeDelta.y) < 0.1f && Mathf.Abs(r.anchoredPosition.y - above) < 0.1f) return;
            r.sizeDelta = size;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, above);
        }
    }
}
