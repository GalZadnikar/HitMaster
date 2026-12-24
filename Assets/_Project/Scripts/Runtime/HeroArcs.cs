using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Little lightning: each of its lines jumps between two places of its own space and takes another way many times a second. Used
    /// between Volt's coils and on what he holds. The lines are its children (made by HitMasterBuilder.Arcs).
    /// </summary>
    public class HeroArcs : MonoBehaviour
    {
        public LineRenderer[] lines = new LineRenderer[0];
        [Tooltip("Two points for every line: where it starts and where it ends.")]
        public Vector3[] ends = new Vector3[0];
        public float width = 0.09f, wild = 0.1f;
        [Tooltip("Seconds between two jumps.")]
        public float every = 0.055f;
        [Range(0f, 1f), Tooltip("How much of the time each line is there.")]
        public float often = 0.75f;
        /// <summary>1 = as it is set up. A charge makes it stronger.</summary>
        [System.NonSerialized] public float power = 1f;

        const int Points = 6;
        float _next;

        void OnEnable() => _next = 0f;

        void LateUpdate()
        {
            if (Time.time < _next) return;
            _next = Time.time + every;
            Jump();
        }

        void Jump()
        {
            float size = Mathf.Abs(transform.lossyScale.x);
            for (int i = 0; i < lines.Length && i * 2 + 1 < ends.Length; i++)
            {
                var line = lines[i];
                if (line == null) continue;
                // no width instead of switched off: the hero switches his renderers himself (blinking after a K.O.)
                bool on = Random.value < often + (power - 1f) * 0.3f;
                line.widthMultiplier = on ? width * size * power * Random.Range(0.75f, 1.2f) : 0f;
                if (!on) continue;
                Vector3 a = ends[i * 2], b = ends[i * 2 + 1];
                if (line.positionCount != Points) line.positionCount = Points;
                for (int k = 0; k < Points; k++)
                {
                    float t = k / (Points - 1f);
                    line.SetPosition(k, Vector3.Lerp(a, b, t) + Random.insideUnitSphere * (wild * power * Mathf.Sin(t * Mathf.PI)));
                }
            }
        }
    }
}
