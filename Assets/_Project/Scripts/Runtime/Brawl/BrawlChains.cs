using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Four chains from the ground to a hero (Arena mode, CHAINED BEAST) and a ring around him that fills while he grows.
    /// They go red the more he is hit, and fly apart when he comes free.
    /// </summary>
    public class BrawlChains : MonoBehaviour
    {
        const int Chains = 4, Links = 9;
        Fighter _of;
        Transform _ring;
        Renderer _ringLook;
        readonly Transform[] _links = new Transform[Chains * Links];
        readonly Vector3[] _fly = new Vector3[Chains * Links];
        readonly List<Renderer> _looks = new List<Renderer>();
        MaterialPropertyBlock _paint;
        float _broken = -1f, _charge, _worn;
        static readonly int TintId = Shader.PropertyToID("_Tint"), FillId = Shader.PropertyToID("_Fill");

        public static BrawlChains Put(Fighter f, BrawlKit kit)
        {
            var c = new GameObject("Chains").AddComponent<BrawlChains>();
            c._of = f;
            c._paint = new MaterialPropertyBlock();
            c.transform.position = f.transform.position;
            for (int i = 0; i < c._links.Length; i++)
            {
                var go = new GameObject("Link", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(c.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = i % Links == 0 ? kit.chainPeg : kit.chainLink;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = kit.chainMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                c._looks.Add(r);
                c._links[i] = go.transform;
            }
            if (kit.ringMesh != null && kit.ringMaterial != null)
            {
                var ring = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer));
                ring.transform.SetParent(c.transform, false);
                ring.transform.localPosition = Vector3.up * 0.035f;
                ring.GetComponent<MeshFilter>().sharedMesh = kit.ringMesh;
                c._ringLook = ring.GetComponent<MeshRenderer>();
                c._ringLook.sharedMaterial = kit.ringMaterial;
                c._ring = ring.transform;
            }
            c.Lay();
            return c;
        }

        public void Show(float charge, float worn)
        {
            _charge = charge;
            _worn = Mathf.Clamp01(worn);
        }

        public void Break()
        {
            if (_broken >= 0f) return;
            _broken = 0f;
            if (_ring != null) _ring.gameObject.SetActive(false);
            for (int i = 0; i < _links.Length; i++)
            {
                Vector3 out_ = _links[i].position - transform.position;
                out_.y = 0f;
                _fly[i] = out_.normalized * Random.Range(2.5f, 6f) + Vector3.up * Random.Range(3f, 7f) + Random.insideUnitSphere;
            }
        }

        public void Gone() { if (this != null) Destroy(gameObject); }

        void LateUpdate()
        {
            if (_broken >= 0f)
            {
                float dt = Time.deltaTime;
                _broken += dt;
                for (int i = 0; i < _links.Length; i++)
                {
                    _fly[i] += Vector3.down * 18f * dt;
                    var p = _links[i].position + _fly[i] * dt;
                    if (p.y < 0.06f) { p.y = 0.06f; _fly[i] *= 0.2f; }
                    _links[i].position = p;
                    _links[i].Rotate(700f * dt, 300f * dt, 0f, Space.World);
                    _links[i].localScale = Vector3.one * Mathf.Clamp01(1.6f - _broken * 1.4f);
                }
                if (_broken > 1.2f) Destroy(gameObject);
                return;
            }
            if (_of == null) { Destroy(gameObject); return; }
            Lay();
        }

        /// <summary>From four pegs in the ground up to his waist, hanging through a little and shaking as he pulls.</summary>
        void Lay()
        {
            float size = _of != null ? _of.BodySize : 1f, shake = 0.02f + 0.05f * _charge;
            Vector3 waist = transform.position + Vector3.up * (0.62f * size);
            for (int c = 0; c < Chains; c++)
            {
                float a = (45f + 90f * c) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vector3 peg = transform.position + way * 2.35f, end = waist + way * (0.42f * size);
                Vector3 last = peg;
                for (int k = 0; k < Links; k++)
                {
                    float t = k / (float)(Links - 1);
                    Vector3 p = Vector3.Lerp(peg, end, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.16f * (1f - _charge));
                    if (k > 0) p += Vector3.up * (Mathf.Sin(Time.time * 31f + k * 1.7f + c) * shake * Mathf.Sin(t * Mathf.PI));
                    p.y = Mathf.Max(p.y, 0.05f);
                    var link = _links[c * Links + k];
                    link.position = p;
                    Vector3 along = k == 0 ? Vector3.up : p - last;
                    if (along.sqrMagnitude > 0.0001f) link.rotation = Quaternion.LookRotation(along, k == 0 ? way : Vector3.up) * Quaternion.Euler(0f, 0f, k % 2 == 0 ? 0f : 90f);
                    last = p;
                }
            }
            var tint = Color.Lerp(Color.white, new Color(1f, 0.28f, 0.2f), _worn);
            _paint.Clear();
            _paint.SetColor(TintId, tint);
            foreach (var r in _looks) r.SetPropertyBlock(_paint);
            if (_ringLook == null) return;
            _paint.Clear();
            _paint.SetFloat(FillId, _charge);
            _paint.SetColor(TintId, Color.Lerp(new Color(1f, 0.72f, 0.18f), new Color(1f, 0.3f, 0.2f), _worn));
            _ringLook.SetPropertyBlock(_paint);
        }
    }
}
