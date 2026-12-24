using TMPro;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Lets a text lean forward like the logo, whatever is written into it later.</summary>
    [ExecuteAlways, RequireComponent(typeof(TMP_Text))]
    public sealed class TextLean : MonoBehaviour
    {
        [Tooltip("How far the top moves to the right, as a part of the height.")]
        public float lean = 0.16f;
        TMP_Text _text;

        void OnEnable()
        {
            _text = GetComponent<TMP_Text>();
            _text.OnPreRenderText += Lean;
            _text.SetVerticesDirty();
        }

        void OnDisable()
        {
            if (_text != null) _text.OnPreRenderText -= Lean;
        }

        void Lean(TMP_TextInfo info)
        {
            float middle = _text.rectTransform.rect.center.y;
            for (int m = 0; m < info.meshInfo.Length; m++)
            {
                var points = info.meshInfo[m].vertices;
                int n = Mathf.Min(info.meshInfo[m].vertexCount, points != null ? points.Length : 0);
                for (int i = 0; i < n; i++) points[i].x += (points[i].y - middle) * lean;
            }
        }
    }
}
