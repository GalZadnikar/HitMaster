using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Something in the hand that throws but isn't thrown itself, like Volt's coil: it stays there all the time. While it is loaded it
    /// sparks, without a charge it is dark, and the sparks grow while it charges. (HeldWeapon looks for it on the prop.)
    /// </summary>
    public class HeldTool : MonoBehaviour
    {
        [Tooltip("Only there while it is loaded.")]
        public GameObject[] live = new GameObject[0];
        public HeroArcs[] arcs = new HeroArcs[0];
        [Tooltip("How much stronger the sparks are at a full charge.")]
        public float grows = 1.9f;
        [Tooltip("Where the shot comes out.")]
        public Vector3 muzzle = new Vector3(0f, 0.6f, 0f);
        int _was = -1;

        public void Set(bool loaded, float charge)
        {
            int now = loaded ? 1 : 0;
            if (now != _was)
            {
                _was = now;
                foreach (var part in live) if (part != null) part.SetActive(loaded);
            }
            foreach (var arc in arcs) if (arc != null) arc.power = Mathf.Lerp(1f, grows, charge);
        }
    }
}
