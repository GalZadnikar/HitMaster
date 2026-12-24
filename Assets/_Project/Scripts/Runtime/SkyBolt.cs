using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>One stroke of lightning from high up down to where this stands: it is there at once, jumps twice, and is gone.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class SkyBolt : MonoBehaviour
    {
        public float height = 11f, width = 0.75f, life = 0.3f, bend = 0.7f;
        LineRenderer _line;
        float _age;
        int _drawn = -1;

        void OnEnable()
        {
            _line = GetComponent<LineRenderer>();
            _age = 0f;
            _drawn = -1;
            _line.enabled = true;
            Draw();
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= life) { _line.enabled = false; return; }
            Draw();
        }

        void Draw()
        {
            const int points = 7;
            int jump = Mathf.FloorToInt(_age / life * 3f);
            if (jump != _drawn)
            {
                _drawn = jump;
                _line.positionCount = points;
                Vector3 foot = transform.position;
                for (int i = 0; i < points; i++)
                {
                    float up = i / (points - 1f), off = i == 0 ? 0f : bend * (0.4f + up);
                    _line.SetPosition(i, foot + new Vector3((i % 2 == 0 ? 1f : -1f) * Random.Range(0.3f, 1f) * off, height * up, Random.Range(-0.4f, 0.4f) * off));
                }
            }
            float left = 1f - _age / life;
            _line.widthMultiplier = width * (0.35f + 0.65f * left);
            _line.startColor = _line.endColor = new Color(1f, 1f, 1f, Mathf.Clamp01(left * 1.6f));
        }
    }
}
