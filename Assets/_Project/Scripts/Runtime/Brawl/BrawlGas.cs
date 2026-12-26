using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Poison gas. When a fight takes long, it closes in from all sides to the middle of the arena and pushes both teams
    /// together. Whoever stands in it loses health, more the longer the fight lasts, and in the end nothing is free any more. So no fight
    /// goes on for ever. It depends on nothing but the time of the fight, so everybody sees the same.
    /// The numbers here are those of the Arena mode (BrawlFight lets it come); every other match has it later and slower (MatchGas).
    /// What it looks like comes from outside: green clouds with skulls, or the storm of light of the event arena.
    /// </summary>
    public class BrawlGas : MonoBehaviour
    {
        /// <summary>Seconds of a fight until it comes, and from then on until only a small place at the shore is free.</summary>
        public const float After = 18f, Closing = 10f;
        /// <summary>How much of his health a hero in it loses every second, in percent: at first, and how much more with every second that goes by.</summary>
        public const float Hurts = 8f, HurtsMore = 1.7f;
        /// <summary>Half of that small place, across and along the arena.</summary>
        const float SmallX = 2.4f, SmallZ = 3f;
        /// <summary>Round corners, as in the shader. And the first step into it costs nothing: its edge is not a line.</summary>
        const float Corner = 2.2f, Mercy = 0.35f;
        /// <summary>Half of the clouds: further than the camera sees, but not as far as the other fight.</summary>
        const float Reach = 28f;

        static readonly List<BrawlGas> All = new List<BrawlGas>();
        static readonly int Zone = Shader.PropertyToID("_Zone"), ShowId = Shader.PropertyToID("_Show");

        Arena _arena;
        Vector2 _wide, _half;
        float _after = After, _closing = Closing;
        readonly Renderer[] _layers = new Renderer[2];
        MaterialPropertyBlock _block;
        ParticleSystem _clouds, _skulls, _bolts;
        float _show, _next, _skullAt, _boltAt;
        bool _going;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => All.Clear();

        /// <summary>Lets it come over this arena, with the times of the Arena mode.</summary>
        public static BrawlGas Over(Arena arena, BrawlKit kit) =>
            Over(arena, kit != null ? kit.gasGround : null, kit != null ? kit.gasAbove : null, kit != null ? kit.gasClouds : null, After, Closing);

        /// <summary>'after' = the second of the fight it comes in, 'closing' = seconds from then until only the small place is left.</summary>
        public static BrawlGas Over(Arena arena, Material ground, Material above, ParticleSystem clouds, float after, float closing)
        {
            var gas = new GameObject("Poison gas").AddComponent<BrawlGas>();
            gas.transform.SetParent(arena.transform, false);
            gas._arena = arena;
            gas._after = after;
            gas._closing = Mathf.Max(1f, closing);
            gas._wide = gas._half = new Vector2(arena.HalfWidth + 0.9f, arena.waterGap * 0.5f + arena.islandRadius + arena.backLimit + 0.9f);
            gas._block = new MaterialPropertyBlock();
            if (ground != null)
            {
                gas._layers[0] = gas.Layer("Ground", ground, 0.08f);
                gas._layers[1] = gas.Layer("Above", above, 1.2f);
                if (clouds != null)
                {
                    gas._clouds = Instantiate(clouds, gas.transform);
                    var skulls = gas._clouds.transform.Find("Skulls");
                    if (skulls != null) gas._skulls = skulls.GetComponent<ParticleSystem>();
                    var bolts = gas._clouds.transform.Find("Bolts");    // (the storm of the event arena)
                    if (bolts != null) gas._bolts = bolts.GetComponent<ParticleSystem>();
                }
            }
            gas.Paint();
            return gas;
        }

        static Mesh _sheet;
        Renderer Layer(string name, Material material, float height)
        {
            if (material == null) return null;
            if (_sheet == null)
            {
                _sheet = new Mesh { name = "Gas", hideFlags = HideFlags.HideAndDontSave };
                _sheet.vertices = new[] { new Vector3(-Reach, 0f, -Reach), new Vector3(-Reach, 0f, Reach), new Vector3(Reach, 0f, Reach), new Vector3(Reach, 0f, -Reach) };
                _sheet.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                _sheet.RecalculateBounds();
            }
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * height;
            go.GetComponent<MeshFilter>().sharedMesh = _sheet;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Where it is after this many seconds of the fight.</summary>
        public void Close(float time)
        {
            float gone = (time - _after) / _closing;
            _half = new Vector2(Mathf.Max(0f, Mathf.LerpUnclamped(_wide.x, SmallX, gone)), Mathf.Max(0f, Mathf.LerpUnclamped(_wide.y, SmallZ, gone)));
        }

        /// <summary>The fight is over: it blows away.</summary>
        public void Leave() => _going = true;

        void Update()
        {
            float dt = Time.deltaTime;
            _show = Mathf.MoveTowards(_show, _going ? 0f : 1f, dt / (_going ? 0.7f : 1.2f));
            if (_going && _show <= 0f) { Destroy(gameObject); return; }
            Paint();
            Puff(dt);
        }

        void Paint()
        {
            Vector3 mid = _arena.transform.position;
            _block.SetVector(Zone, new Vector4(mid.x, mid.z, _half.x, _half.y));
            _block.SetFloat(ShowId, _show);
            foreach (var layer in _layers) if (layer != null) layer.SetPropertyBlock(_block);
        }

        /// <summary>Clouds roll along its edge, and now and then a skull rises out of it.</summary>
        void Puff(float dt)
        {
            if (_clouds == null || _going) return;
            _next += dt * 4f * (_half.x + _half.y) * 0.62f;
            for (int i = 0; _next >= 1f && i < 6; i++)
            {
                _next -= 1f;
                Vector3 at = Along(Random.Range(0.5f, 1.7f), out var inward);
                _clouds.Emit(new ParticleSystem.EmitParams { position = at + Vector3.up * Random.Range(0.1f, 0.5f), velocity = inward * 0.5f + Vector3.up * Random.Range(0.25f, 0.7f) }, 1);
            }
            if (_bolts != null && (_boltAt -= dt) <= 0f)
            {
                _boltAt = Random.Range(0.06f, 0.26f);
                _bolts.Emit(new ParticleSystem.EmitParams { position = Along(Random.Range(0.9f, 5f), out _) + Vector3.up * 0.6f, rotation = Random.Range(0f, 360f) }, 1);
            }
            if (_skulls == null || (_skullAt -= dt) > 0f) return;
            _skullAt = Random.Range(0.35f, 0.8f);
            _skulls.Emit(new ParticleSystem.EmitParams { position = Along(Random.Range(1.6f, 4f), out _) + Vector3.up * 0.7f, velocity = Vector3.up * 0.8f }, 1);
        }

        /// <summary>Somewhere along the edge, so many metres outside of it.</summary>
        Vector3 Along(float outside, out Vector3 inward)
        {
            float a = Random.value * 4f * (_half.x + _half.y);
            Vector3 p;
            if (a < 4f * _half.x)
            {
                float side = a < 2f * _half.x ? 1f : -1f;
                p = new Vector3(Random.Range(-_half.x, _half.x), 0f, side * _half.y);
                inward = Vector3.back * side;
            }
            else
            {
                float side = a < 4f * _half.x + 2f * _half.y ? 1f : -1f;
                p = new Vector3(side * _half.x, 0f, Random.Range(-_half.y, _half.y));
                inward = Vector3.left * side;
            }
            return _arena.transform.position + p - inward * outside;
        }

        // ------------------------------------------------------------------ who is in it

        /// <summary>Metres from the edge of the free place, positive in the gas.</summary>
        float Depth(Vector3 p)
        {
            Vector3 o = p - _arena.transform.position;
            float c = Mathf.Min(Corner, Mathf.Min(_half.x, _half.y));
            float x = Mathf.Abs(o.x) - (_half.x - c), z = Mathf.Abs(o.z) - (_half.y - c);
            float ax = Mathf.Max(x, 0f), az = Mathf.Max(z, 0f);
            return Mathf.Sqrt(ax * ax + az * az) + Mathf.Min(Mathf.Max(x, z), 0f) - c;
        }

        public bool Hits(Vector3 p) => !_going && Depth(p) > Mercy;

        /// <summary>This place lies in gas, whichever arena it belongs to.</summary>
        public static bool At(Vector3 p)
        {
            foreach (var gas in All) if (gas._arena.Has(p)) return gas.Hits(p);
            return false;
        }

        /// <summary>The place nearest to p that is free, and stays so for a moment. Without gas p itself.</summary>
        public static Vector3 Free(Vector3 p, float margin)
        {
            foreach (var gas in All)
            {
                if (gas._going || !gas._arena.Has(p)) continue;
                Vector3 mid = gas._arena.transform.position, o = p - mid;
                // both teams have to stay on their side: along the arena there is always the shore
                float shore = gas._arena.waterGap * 0.5f + gas._arena.fighterPadding + 0.15f;
                float x = Mathf.Max(0.3f, gas._half.x - margin), z = Mathf.Max(shore, gas._half.y - margin);
                return new Vector3(mid.x + Mathf.Clamp(o.x, -x, x), p.y, mid.z + Mathf.Clamp(o.z, -z, z));
            }
            return p;
        }
    }
}
