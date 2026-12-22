using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Tumbles a part of a skin's shot (a meteor) while the flames around it keep their direction.</summary>
    public class SkinSpin : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new Vector3(260f, 90f, 40f);

        void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
