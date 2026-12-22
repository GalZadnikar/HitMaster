using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Small moons that circle a hero. They stay level and follow the hips, so they also dive with him.</summary>
    [DefaultExecutionOrder(60)]
    public class HeroOrbit : MonoBehaviour
    {
        public string follow = "pelvis";
        public float height = 0.32f, degreesPerSecond = 62f, bob = 0.07f;
        [Tooltip("How much the circle leans.")]
        public float lean = 13f;
        Transform _bone;
        Vector3[] _rest;
        float _angle;

        void LateUpdate()
        {
            if (_bone == null)
            {
                foreach (var t in transform.parent.GetComponentsInChildren<Transform>(true)) if (t.name == follow) _bone = t;
                if (_bone == null) { enabled = false; return; }
                _rest = new Vector3[transform.childCount];
                for (int i = 0; i < _rest.Length; i++) _rest[i] = transform.GetChild(i).localPosition;
            }
            _angle += degreesPerSecond * Time.deltaTime;
            transform.position = _bone.position + Vector3.up * height;
            transform.rotation = Quaternion.Euler(lean, 0f, lean * 0.6f) * Quaternion.Euler(0f, _angle, 0f);
            for (int i = 0; i < _rest.Length; i++)
                transform.GetChild(i).localPosition = _rest[i] + Vector3.up * (bob * Mathf.Sin(Time.time * 2.3f + i * 2.1f));
        }
    }
}
