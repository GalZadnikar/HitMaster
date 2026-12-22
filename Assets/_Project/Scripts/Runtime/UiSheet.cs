using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Plays the cells of a picture sheet on a RawImage (left to right, top to bottom), with an optional squash and stretch:
    /// the win streak flame, the runners on the opening screen.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class UiSheet : MonoBehaviour
    {
        public int columns = 5, rows = 4;
        public float framesPerSecond = 30f;
        [Tooltip("How much it stretches and squashes, and how long one breath takes.")]
        public float stretch, breath = 0.7f;
        RawImage _image;

        void OnEnable()
        {
            _image = GetComponent<RawImage>();
            Update();
        }

        void Update()
        {
            float t = Time.unscaledTime;
            int frame = (int)(t * framesPerSecond % (columns * rows));
            _image.uvRect = new Rect(frame % columns / (float)columns, 1f - (frame / columns + 1f) / rows, 1f / columns, 1f / rows);
            if (stretch <= 0f) return;
            float phase = Mathf.Cos(t / breath * Mathf.PI * 2f) * stretch;
            transform.localScale = new Vector3(1f - phase, 1f + phase, 1f);
        }
    }
}
