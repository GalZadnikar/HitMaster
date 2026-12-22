using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Pieces only one hero wears: a prefab whose children are placed as if the hero stood still at the origin, looking
    /// along +Z. Each child is fixed to the bone it names, so it follows every animation.
    /// </summary>
    public class HeroExtras : MonoBehaviour
    {
        [System.Serializable]
        public struct Piece
        {
            public GameObject part;
            [Tooltip("Bone of the character, e.g. spine_02. Empty = the hero's feet.")]
            public string bone;
        }
        public Piece[] pieces = new Piece[0];

        /// <summary>Takes off what another hero wore.</summary>
        public static void Remove(Transform body)
        {
            foreach (var old in body.GetComponentsInChildren<HeroExtra>(true))
            {
                old.gameObject.SetActive(false);
                old.transform.SetParent(null, false);
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
        }

        /// <summary>Puts copies of the pieces on this character.</summary>
        public void Wear(Transform visual, int layer)
        {
            SkinnedMeshRenderer skin = null;
            foreach (var s in visual.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                if (s.sharedMesh != null && s.transform.parent != null && s.transform.parent.name == "Bodies") skin = s;
            foreach (var piece in pieces)
            {
                if (piece.part == null) continue;
                Transform parent = visual;
                Matrix4x4 toParent = Matrix4x4.identity;
                if (skin != null && !string.IsNullOrEmpty(piece.bone))
                {
                    int bone = System.Array.FindIndex(skin.bones, b => b != null && b.name == piece.bone);
                    if (bone >= 0)
                    {
                        parent = skin.bones[bone];
                        toParent = skin.sharedMesh.bindposes[bone];
                    }
                }
                var copy = Instantiate(piece.part, parent, false);
                copy.name = piece.part.name;
                copy.AddComponent<HeroExtra>();
                var at = toParent * Matrix4x4.TRS(piece.part.transform.localPosition, piece.part.transform.localRotation, piece.part.transform.localScale);
                copy.transform.localPosition = at.GetColumn(3);
                copy.transform.localRotation = at.rotation;
                copy.transform.localScale = at.lossyScale;
                copy.SetActive(true);
                foreach (var t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            }
        }
    }
}
