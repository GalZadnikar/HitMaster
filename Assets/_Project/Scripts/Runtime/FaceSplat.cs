using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Something that sticks to the face of whoever was hit (a pie), slides down and falls off. Only for the looks.
    /// The prefab is modelled as if the hero stood at the origin looking along +Z, like the pieces of HeroExtras.
    /// </summary>
    public class FaceSplat : MonoBehaviour
    {
        public float stay = 0.75f, slide = 0.45f, distance = 0.2f;

        Vector3 _rest, _scale, _down;
        float _age;

        public static void Put(FaceSplat prefab, Fighter victim)
        {
            if (prefab == null || victim == null || victim.visual == null) return;
            foreach (var old in victim.visual.GetComponentsInChildren<FaceSplat>()) Destroy(old.gameObject);
            var copy = Instantiate(prefab);
            HeroExtras.Pin(copy.transform, prefab.transform, victim.visual, "head", victim.gameObject.layer);
        }

        void Start()
        {
            _rest = transform.localPosition;
            _scale = transform.localScale;
            _down = transform.parent != null ? transform.parent.InverseTransformVector(Vector3.down * distance) : Vector3.zero;
            LateUpdate();
        }

        void LateUpdate()
        {
            _age += Time.deltaTime;
            float pop = Mathf.Clamp01(_age / 0.14f), drop = Mathf.Clamp01((_age - stay) / slide);
            float size = pop < 1f ? Mathf.Sin(pop * Mathf.PI * 0.62f) * 1.08f : 1f;
            transform.localPosition = _rest + _down * (0.18f * Mathf.Clamp01(_age / stay) + drop * drop);
            transform.localScale = _scale * (size * (1f - drop * drop));
            if (drop >= 1f) Destroy(gameObject);
        }
    }
}
