using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Plays an animated emote on a RawImage by stepping through the cells of its sprite sheet
    /// (frames run left to right, top to bottom). Loops, and keeps running while the game is slowed or frozen.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class EmoteSheetPlayer : MonoBehaviour
    {
        public RawImage image;

        int _frames, _columns, _rows, _shown = -1;
        float _fps, _startedAt;

        public void Play(EmoteDef emote)
        {
            if (image == null) image = GetComponent<RawImage>();
            if (emote == null || !emote.Animated)
            {
                Stop();
                return;
            }
            _frames = emote.frames;
            _columns = Mathf.Max(1, emote.columns);
            _rows = (_frames + _columns - 1) / _columns;
            _fps = Mathf.Max(1f, emote.fps);
            _startedAt = Time.unscaledTime;
            _shown = -1;
            image.texture = emote.sheet;
            image.enabled = true;
            enabled = true;
            Update();
        }

        public void Stop()
        {
            if (image == null) image = GetComponent<RawImage>();
            image.enabled = false;
            enabled = false;
        }

        void Update()
        {
            if (_frames <= 0) return;
            int frame = Mathf.FloorToInt((Time.unscaledTime - _startedAt) * _fps) % _frames;
            if (frame == _shown) return;
            _shown = frame;
            int column = frame % _columns, row = frame / _columns;
            image.uvRect = new Rect(column / (float)_columns, 1f - (row + 1) / (float)_rows, 1f / _columns, 1f / _rows);
        }
    }
}
