using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The block of ice that holds a frozen hero by the legs (Frost's ulti, see Fighter.Freeze): it shoots up around him, trembles before
    /// it melts and bursts when he is hit. Only up to his hips, so everybody still sees who is frozen (the user's wish, 25 Dec).
    /// The prefab is made by HitMaster > Heroes > Build the ice block only (HitMasterBuilder.IceAndBoom.cs, IceOverHead = the first version).
    /// </summary>
    public class IceBlock : MonoBehaviour
    {
        const string PrefabPath = "HeroDesign/IceBlock";
        [Tooltip("All the crystals. They are scaled from the ground up.")]
        public Transform crystals;
        [Tooltip("A hit broke it / it melted.")]
        public GameObject breakVfx, meltVfx;

        static IceBlock _prefab;
        public static IceBlock Prefab => _prefab != null ? _prefab : _prefab = Resources.Load<IceBlock>(PrefabPath);

        Fighter _inside;
        float _age, _for;
        bool _gone;

        /// <summary>Closes around this fighter for so many seconds.</summary>
        public static IceBlock Around(Fighter fighter, float seconds)
        {
            if (Prefab == null || fighter == null) return null;
            var ice = Instantiate(Prefab, fighter.transform.position, Quaternion.Euler(0f, Random.Range(-14f, 14f), 0f),
                GameFeel.Instance != null ? GameFeel.Instance.dynamicRoot : null);
            ice._inside = fighter;
            ice._for = seconds;
            ice.LateUpdate();
            return ice;
        }

        void LateUpdate()
        {
            if (_gone) return;
            if (_inside == null || !_inside.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
            _age += Time.deltaTime;
            float left = _for - _age;
            // he can still be pushed and pulled in there
            var at = _inside.transform.position;
            float shiver = left < 0.55f ? Mathf.Sin(_age * 74f) * 0.035f * (1f - Mathf.Clamp01(left / 0.55f)) : 0f;
            transform.position = new Vector3(at.x + shiver, 0f, at.z);
            if (crystals == null) return;
            // up out of the ground with a jolt, then it sits
            float t = Mathf.Clamp01(_age / 0.26f);
            float up = 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);
            float size = Mathf.Max(0.7f, _inside.hitRadius / 0.6f);
            crystals.localScale = new Vector3(size * Mathf.Lerp(0.55f, 1f, up), size * Mathf.Max(0.02f, up), size * Mathf.Lerp(0.55f, 1f, up));
        }

        /// <summary>Broken by a hit, or melted.</summary>
        public void Go(bool broken)
        {
            if (_gone) return;
            _gone = true;
            if (GameFeel.Instance != null) GameFeel.Instance.PlayIceGone(transform.position, broken ? breakVfx : meltVfx, broken);
            Destroy(gameObject);
        }
    }
}
