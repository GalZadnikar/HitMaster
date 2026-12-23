using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Keeps the UI the size it has on a phone when the screen is wide (tablets, the big screen of a folding phone).
    /// Phones scale the canvas by their width. A screen wider than 9:16 would get everything too big that way, and too little
    /// height for it, so there the height decides: it always gets the 1920 units the pages are laid out for.
    /// Looks again when the screen changes, because a folding phone can be opened in the middle of a match.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler)), DefaultExecutionOrder(-1000)]
    public class TabletScale : MonoBehaviour
    {
        [Tooltip("Match (0 = width, 1 = height) on phones, up to 9:16.")]
        [Range(0f, 1f)] public float phoneMatch = 0.1f;
        [Tooltip("The same on tablets and opened folding phones. Lower = bigger UI there.")]
        [Range(0f, 1f)] public float tabletMatch = 1f;

        // width / height: the last phone, and from where on it is a tablet
        const float Phone = 0.5625f, Tablet = 0.65f;

        CanvasScaler _scaler;
        int _width, _height;

        void Awake() => Fit();

        void Update()
        {
            if (Screen.width != _width || Screen.height != _height) Fit();
        }

        void OnValidate()
        {
            if (Application.isPlaying && _scaler != null) Fit();
        }

        void Fit()
        {
            _width = Screen.width;
            _height = Screen.height;
            if (_width <= 0 || _height <= 0) return;
            if (_scaler == null) _scaler = GetComponent<CanvasScaler>();
            _scaler.matchWidthOrHeight = Mathf.Lerp(phoneMatch, tabletMatch, Mathf.InverseLerp(Phone, Tablet, (float)_width / _height));
        }
    }
}
