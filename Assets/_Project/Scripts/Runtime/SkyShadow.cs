using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// A dark spot on the ground where something is about to land (a bonus box, a hero coming back). It grows and gets
    /// darker, and a ring closes in on it, so everyone can read where and when. Removes itself after the landing.
    /// </summary>
    public class SkyShadow : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static Mesh _quad;

        /// <summary>Three soft spots on top of each other: one alone is too pale on the dark arenas.</summary>
        readonly MeshRenderer[] _spots = new MeshRenderer[3];
        MeshRenderer _ring;
        MaterialPropertyBlock _block;
        Color _color;
        float _size, _time, _age;

        /// <summary>'size' = width of the spot in metres, 'seconds' until the landing.</summary>
        public static SkyShadow Show(Vector3 at, float size, Color ring, float seconds)
        {
            var feel = GameFeel.Instance;
            if (feel == null || feel.dropShadow == null) return null;
            var go = new GameObject("Sky shadow");
            go.transform.SetParent(feel.dynamicRoot, false);
            go.transform.position = new Vector3(at.x, 0f, at.z);
            var shadow = go.AddComponent<SkyShadow>();
            shadow._size = size;
            shadow._time = Mathf.Max(0.05f, seconds);
            shadow._color = ring;
            for (int i = 0; i < shadow._spots.Length; i++) shadow._spots[i] = shadow.Part("Spot" + i, feel.dropShadow, 0.045f + i * 0.006f);
            if (feel.dropRing != null) shadow._ring = shadow.Part("Ring", feel.dropRing, 0.07f);
            shadow.Update();
            return shadow;
        }

        /// <summary>A square of one metre lying on the ground.</summary>
        internal static Mesh Quad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = new Mesh { name = "Ground quad", hideFlags = HideFlags.DontSave };
                _quad.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
                _quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
                _quad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                _quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                return _quad;
            }
        }

        MeshRenderer Part(string label, Material material, float height)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * height;
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _time);
            _block ??= new MaterialPropertyBlock();
            for (int i = 0; i < _spots.Length; i++)
            {
                _spots[i].transform.localScale = Vector3.one * (_size * Mathf.Lerp(0.7f, 1.5f, t) * (1f - i * 0.1f));
                Paint(_spots[i], new Color(0.02f, 0.01f, 0.07f, Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(t * 1.6f))));
            }
            if (_ring != null)
            {
                _ring.transform.localScale = Vector3.one * (_size * Mathf.Lerp(2.4f, 1.25f, 1f - (1f - t) * (1f - t)));
                var c = _color;
                c.a = Mathf.Clamp01(t * 4f) * (t > 0.6f && Mathf.Repeat(_age * 9f, 1f) < 0.35f ? 0.45f : 1f);
                Paint(_ring, c);
            }
            if (_age > _time + 0.05f) Destroy(gameObject);
        }

        void Paint(Renderer r, Color color)
        {
            r.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            r.SetPropertyBlock(_block);
        }
    }
}
