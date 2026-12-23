using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Turns a picture slowly for as long as it is on the screen (rays of light behind something special).</summary>
    public class UiSpin : MonoBehaviour
    {
        [Tooltip("Degrees per second.")]
        public float speed = -14f;

        void Update() => transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Repeat(Time.unscaledTime * speed, 360f));
    }
}
