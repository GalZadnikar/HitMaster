using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Wings that beat: every child is one wing, hinged where it is. Odd ones beat the other way round.</summary>
    public class HeroWings : MonoBehaviour
    {
        public float beatsPerSecond = 11f, open = 16f, sweep = 34f;
        [Tooltip("The axis of the wing's own space it turns around.")]
        public Vector3 hinge = Vector3.forward;
        Quaternion[] _rest;

        void LateUpdate()
        {
            if (_rest == null || _rest.Length != transform.childCount)
            {
                _rest = new Quaternion[transform.childCount];
                for (int i = 0; i < _rest.Length; i++) _rest[i] = transform.GetChild(i).localRotation;
            }
            for (int i = 0; i < _rest.Length; i++)
            {
                // the small wings follow the big ones a moment later
                float a = open + sweep * Mathf.Sin((Time.time * beatsPerSecond - (i / 2) * 0.12f) * Mathf.PI * 2f);
                transform.GetChild(i).localRotation = _rest[i] * Quaternion.AngleAxis(i % 2 == 0 ? a : -a, hinge);
            }
        }
    }
}
