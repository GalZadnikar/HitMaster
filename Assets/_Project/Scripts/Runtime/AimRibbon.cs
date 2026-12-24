using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// An aim line that isn't straight, or not equally wide everywhere: a flat ribbon on the ground, with the same material and
    /// pattern as the straight one.
    /// </summary>
    public class AimRibbon
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        readonly GameObject _go;
        readonly MeshRenderer _renderer;
        readonly Mesh _mesh;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<Vector3> _up = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<int> _tris = new List<int>();

        public AimRibbon(MeshRenderer like, string name)
        {
            _go = new GameObject(name) { layer = like.gameObject.layer };
            _go.transform.SetParent(like.transform.parent, false);
            _go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterials = like.sharedMaterials;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sortingOrder = like.sortingOrder;
        }

        public void Show(List<Vector3> way, float width, Color color, float scroll) => Show(way, null, width, color, scroll);

        /// <param name="widths">How wide it is at every point (null = 'width' everywhere). The pattern gets bigger with it.</param>
        public void Show(List<Vector3> way, List<float> widths, float width, Color color, float scroll)
        {
            if (_go == null || way.Count < 2) return;
            _points.Clear();
            _up.Clear();
            _uv.Clear();
            _tris.Clear();
            var t = _go.transform;
            float v = 0f;
            for (int i = 0; i < way.Count; i++)
            {
                if (widths != null) width = widths[i];
                Vector3 along = way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)];
                Vector3 side = new Vector3(along.z, 0f, -along.x).normalized * (width * 0.5f);
                if (i > 0) v += Vector3.Distance(way[i], way[i - 1]) / ((widths != null ? (width + widths[i - 1]) * 0.5f : width) * 2f);
                _points.Add(t.InverseTransformPoint(way[i] - side));
                _points.Add(t.InverseTransformPoint(way[i] + side));
                _up.Add(Vector3.up);
                _up.Add(Vector3.up);
                _uv.Add(new Vector2(0f, v));
                _uv.Add(new Vector2(1f, v));
                if (i == 0) continue;
                int k = i * 2;
                _tris.Add(k - 2); _tris.Add(k); _tris.Add(k - 1);
                _tris.Add(k - 1); _tris.Add(k); _tris.Add(k + 1);
            }
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetNormals(_up);
            _mesh.SetUVs(0, _uv);
            _mesh.SetTriangles(_tris, 0);
            _mesh.RecalculateBounds();
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetVector(BaseMapStId, new Vector4(1f, 1f, 0f, -scroll));
            _renderer.SetPropertyBlock(_block);
            _renderer.enabled = true;
        }

        public void Hide()
        {
            if (_renderer != null) _renderer.enabled = false;
        }

        public void Destroy()
        {
            if (_go != null) Object.Destroy(_go);
            if (_mesh != null) Object.Destroy(_mesh);
        }
    }
}
