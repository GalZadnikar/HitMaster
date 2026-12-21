using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A band of light that slides over a button once in a while. Put it inside a Mask with the button's own shape.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UiShine : MaskableGraphic
    {
        [Tooltip("Seconds between two shines.")]
        public float every = 4.5f;
        [Tooltip("Seconds one shine takes to cross the button.")]
        public float duration = 0.75f;
        [Tooltip("Width of the band, and how far its top leans to the right, as a part of the button's height.")]
        public float width = 0.6f, lean = 0.45f;

        float _time;
        float _at = -1f;

        protected override void OnEnable()
        {
            base.OnEnable();
            _time = Mathf.Max(0f, every - 1.2f); // the first one soon after the screen opens
            _at = -1f;
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            if (_time >= every + duration) _time = 0f;
            float at = _time >= every ? (_time - every) / duration : -1f;
            if (at == _at) return;
            _at = at;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_at < 0f) return;
            var r = rectTransform.rect;
            float half = width * r.height * 0.5f, slant = lean * r.height;
            float x = Mathf.Lerp(r.xMin - half - slant, r.xMax + half, Mathf.SmoothStep(0f, 1f, _at));
            Color clear = color;
            clear.a = 0f;
            for (int i = 0; i < 4; i++)
            {
                // soft edge, two bright columns, soft edge
                float dx = i == 0 ? -half : i == 1 ? -half * 0.35f : i == 2 ? half * 0.35f : half;
                Color c = i == 0 || i == 3 ? clear : color;
                mesh.AddVert(new Vector3(x + dx, r.yMin), c, Vector2.zero);
                mesh.AddVert(new Vector3(x + dx + slant, r.yMax), c, Vector2.zero);
                if (i == 0) continue;
                int v = i * 2;
                mesh.AddTriangle(v - 2, v - 1, v + 1);
                mesh.AddTriangle(v - 2, v + 1, v);
            }
        }
    }
}
