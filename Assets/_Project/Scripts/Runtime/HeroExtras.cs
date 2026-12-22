using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Pieces only one hero wears: a prefab whose children are placed as if the hero stood still at the origin, looking
    /// along +Z. Each child is fixed to the bone it names, so it follows every animation. Cloth is a skinned mesh with the
    /// same bones as the body, so it bends with it.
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
        [Tooltip("Clothing: it flashes white with the hero when he is hit.")]
        public bool flashes;

        /// <summary>The monsters are modelled lying down: height is their Z and they look along -Y.</summary>
        static readonly Matrix4x4 HeroToMesh = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));

        static SkinnedMeshRenderer BodyOf(Transform visual)
        {
            SkinnedMeshRenderer skin = null;
            foreach (var s in visual.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                if (s.sharedMesh != null && s.transform.parent != null && s.transform.parent.name == "Bodies") skin = s;
            return skin;
        }

        /// <summary>Fixes 'piece' to a bone, at the place 'as' has around a hero that stands still at the origin.</summary>
        public static void Pin(Transform piece, Transform as_, Transform visual, string bone, int layer) => Pin(piece, as_, visual, BodyOf(visual), bone, layer);

        static void Pin(Transform piece, Transform as_, Transform visual, SkinnedMeshRenderer skin, string bone, int layer)
        {
            Transform parent = visual;
            Matrix4x4 toParent = Matrix4x4.identity;
            if (skin != null && !string.IsNullOrEmpty(bone))
            {
                int k = System.Array.FindIndex(skin.bones, b => b != null && b.name == bone);
                if (k >= 0)
                {
                    parent = skin.bones[k];
                    toParent = skin.sharedMesh.bindposes[k] * HeroToMesh;
                }
            }
            piece.SetParent(parent, false);
            var at = toParent * Matrix4x4.TRS(as_.localPosition, as_.localRotation, as_.localScale);
            piece.localPosition = at.GetColumn(3);
            piece.localRotation = at.rotation;
            piece.localScale = at.lossyScale;
            foreach (var t in piece.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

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
            var skin = BodyOf(visual);
            foreach (var piece in pieces)
            {
                if (piece.part == null) continue;
                var copy = Instantiate(piece.part, visual, false);
                copy.name = piece.part.name;
                copy.AddComponent<HeroExtra>().flashes = flashes && copy.GetComponentInChildren<ParticleSystem>(true) == null;
                if (skin != null && copy.TryGetComponent<SkinnedMeshRenderer>(out var cloth))
                {
                    // sewn for this body: same bones, same places
                    copy.transform.SetParent(skin.transform.parent, false);
                    copy.transform.localPosition = skin.transform.localPosition;
                    copy.transform.localRotation = skin.transform.localRotation;
                    copy.transform.localScale = skin.transform.localScale;
                    cloth.bones = skin.bones;
                    cloth.rootBone = skin.rootBone;
                    cloth.localBounds = skin.localBounds;
                    copy.layer = layer;
                }
                else Pin(copy.transform, piece.part.transform, visual, skin, piece.bone, layer);
                copy.SetActive(true);
            }
        }
    }
}
