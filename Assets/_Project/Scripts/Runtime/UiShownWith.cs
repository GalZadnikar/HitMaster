using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A picture that is only drawn while another object is on (the dark setting behind a score lamp).</summary>
    public class UiShownWith : MonoBehaviour
    {
        public GameObject other;
        Graphic _graphic;

        void OnEnable() => LateUpdate();

        void LateUpdate()
        {
            if (_graphic == null && !TryGetComponent(out _graphic)) return;
            bool on = other != null && other.activeSelf;
            if (_graphic.enabled != on) _graphic.enabled = on;
        }
    }
}
