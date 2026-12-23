using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Shows what the warp gates of the event arena do, so nobody has to guess where a shot went (the rule itself is in Arena
    /// and Projectile):
    ///   aiming    a ring on the gate behind you and the same ring on the gate behind them, joined by the aim line;
    ///   going in  the gate ripples, and a light in the thrower's colour runs along the rims of both platforms to the other gate;
    ///   coming    a portal opens there and arrows on the ground show the shot's way, for as long as it is gone;
    ///   out       a ripple, and the shot flies on.
    /// Sits on the arena's scenery, so it only exists while that arena is on the screen. Built by HitMaster > Art > Build the
    /// warp arena.
    /// </summary>
    public class WarpCourt : MonoBehaviour
    {
        public static WarpCourt Instance { get; private set; }

        [Tooltip("The curtains of light: first the player's gate (bottom of the screen), then the enemy's.")]
        public Renderer[] gates = new Renderer[2];
        [Tooltip("The floors, in the same order: the light runs along their rims.")]
        public Renderer[] courts = new Renderer[2];
        [Tooltip("Arrows on the ground where a shot is about to come out.")]
        public Material laneMaterial;
        public Mesh laneMesh;
        [Tooltip("Seconds a portal takes to close after the shot came out.")]
        public float closing = 0.3f;

        /// <summary>One shot on its way from gate to gate, or one that ended in a gate.</summary>
        class Trip
        {
            public float age, size, way;
            public int from;
            public float x;
            public Color color;
            public bool swallowed;
            public MeshRenderer lane;
        }

        struct Aiming { public int frame; public float x; public Color color; }

        const int Spots = 8, Pulses = 4;
        static readonly int SpotsId = Shader.PropertyToID("_Spots"), SpotTintsId = Shader.PropertyToID("_SpotTints"),
            PulsesId = Shader.PropertyToID("_Pulses"), PulseTintsId = Shader.PropertyToID("_PulseTints"),
            TintId = Shader.PropertyToID("_Tint"), LaneId = Shader.PropertyToID("_Lane");

        readonly List<Trip> _trips = new List<Trip>();
        readonly Stack<MeshRenderer> _lanes = new Stack<MeshRenderer>();
        readonly Aiming[] _aims = new Aiming[2];
        readonly Vector4[] _spots = new Vector4[Spots], _spotTints = new Vector4[Spots], _pulses = new Vector4[Pulses], _pulseTints = new Vector4[Pulses];
        MaterialPropertyBlock _block;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => Instance = null;

        void OnEnable()
        {
            Instance = this;
            _aims[0].frame = _aims[1].frame = -10;
        }

        void OnDisable()
        {
            Clear();
            if (Instance == this) Instance = null;
        }

        /// <summary>Everything closed and dark (a match begins or ends).</summary>
        public void Clear()
        {
            foreach (var trip in _trips) PutBack(trip);
            _trips.Clear();
        }

        static int GateOf(Team thrower) => thrower == Team.Player ? 0 : 1;
        static Color ColorOf(Team team) => GameFeel.Instance != null ? GameFeel.Instance.ColorOf(team) : Color.white;
        static bool Local(Team team) => team == Team.Player;

        /// <summary>Somebody aims through his gate. Called every frame while it is so.</summary>
        public void Aim(Team thrower, Vector3 at, Color color)
        {
            _aims[GateOf(thrower)] = new Aiming { frame = Time.frameCount, x = at.x, color = color };
        }

        /// <summary>A shot went into the gate behind its thrower. 'way' = how far it will fly on the other side (0 = it is lobbed).</summary>
        public void Pass(Team thrower, Vector3 at, Vector3 exit, Vector3 direction, float way, float size)
        {
            var trip = new Trip { from = GateOf(thrower), x = at.x, size = size, way = way, color = ColorOf(thrower) };
            if (way > 0f && laneMaterial != null && laneMesh != null)
            {
                trip.lane = Lane();
                var t = trip.lane.transform;
                t.SetPositionAndRotation(new Vector3(exit.x, 0.075f, exit.z), Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.z), Vector3.up));
                t.localScale = new Vector3(size * 2f + 0.5f, 1f, way);
            }
            _trips.Add(trip);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayWarp(at, direction, trip.color, Local(thrower));
        }

        /// <summary>It is out again.</summary>
        public void Out(Team thrower, Vector3 at, Vector3 direction)
        {
            var feel = GameFeel.Instance;
            if (feel == null) return;
            feel.PlayWarp(at, direction, ColorOf(thrower), Local(thrower));
            if (feel.cameraShake != null) feel.cameraShake.AddTrauma(0.12f);
        }

        /// <summary>A shot that missed ended in the gate behind its target.</summary>
        public void Swallow(Team thrower, Vector3 at)
        {
            _trips.Add(new Trip { from = 1 - GateOf(thrower), x = at.x, size = 0.3f, color = ColorOf(thrower), swallowed = true });
            if (GameFeel.Instance != null) GameFeel.Instance.PlayWarp(at, Arena.Forward(thrower), ColorOf(thrower), false);
        }

        MeshRenderer Lane()
        {
            while (_lanes.Count > 0)
            {
                var old = _lanes.Pop();
                if (old == null) continue;
                old.gameObject.SetActive(true);
                return old;
            }
            var go = new GameObject("Lane", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = laneMesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = laneMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        void PutBack(Trip trip)
        {
            if (trip.lane == null) return;
            trip.lane.gameObject.SetActive(false);
            _lanes.Push(trip.lane);
            trip.lane = null;
        }

        void LateUpdate()
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            float dt = Time.deltaTime;
            for (int i = _trips.Count - 1; i >= 0; i--)
            {
                var trip = _trips[i];
                trip.age += dt;
                if (trip.lane != null) PaintLane(trip);
                if (trip.age < Arena.WarpTime + 1.1f) continue;
                PutBack(trip);
                _trips.RemoveAt(i);
            }
            for (int side = 0; side < 2; side++)
            {
                PaintGate(side);
                PaintCourt(side);
            }
        }

        /// <summary>The arrows are there at once, and go when the shot has flown over them.</summary>
        void PaintLane(Trip trip)
        {
            float after = trip.age - Arena.WarpTime;
            float on = Mathf.Clamp01(trip.age / 0.1f) * (1f - Mathf.Clamp01((after - 0.05f) / 0.25f));
            if (on <= 0f && after > 0f) { PutBack(trip); return; }
            trip.lane.GetPropertyBlock(_block);
            _block.SetColor(TintId, trip.color);
            // how sure it is (0..1, towards the moment it comes out), how visible, length, width
            _block.SetVector(LaneId, new Vector4(Mathf.Clamp01(trip.age / Arena.WarpTime), on, trip.way, trip.size * 2f + 0.5f));
            trip.lane.SetPropertyBlock(_block);
        }

        void PaintGate(int side)
        {
            var r = gates[side];
            if (r == null) return;
            int n = 0;
            for (int i = 0; i < Spots; i++) _spots[i] = Vector4.zero;
            for (int a = 0; a < 2; a++)
            {
                // the same ring on both gates: here it goes in, there it comes out
                if (Time.frameCount - _aims[a].frame > 1) continue;
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
                _spots[n] = new Vector4(_aims[a].x, 0.62f + 0.06f * beat, 0.7f + 0.3f * beat, 0f);
                _spotTints[n++] = _aims[a].color.linear;
            }
            for (int i = _trips.Count - 1; i >= 0 && n < Spots; i--)
            {
                var trip = _trips[i];
                float full = trip.size + 0.5f, radius, ripple;
                if (trip.from == side)
                {
                    radius = full * (1f - Mathf.Clamp01(trip.age / 0.28f));
                    ripple = trip.age / 0.75f;
                }
                else
                {
                    if (trip.swallowed) continue;
                    float after = trip.age - Arena.WarpTime, k = 1f - Mathf.Clamp01(trip.age / (Arena.WarpTime * 0.8f));
                    radius = full * (1f - k * k * k) * (1f - Mathf.Clamp01((after - 0.06f) / closing));
                    ripple = after / 0.75f;
                }
                if (ripple >= 1f || ripple < 0f) ripple = 0f;
                if (radius <= 0f && ripple <= 0f) continue;
                _spots[n] = new Vector4(trip.x, radius, 1f, ripple);
                _spotTints[n++] = trip.color.linear; // arrays go to the shader as they are
            }
            r.GetPropertyBlock(_block);
            _block.SetVectorArray(SpotsId, _spots);
            _block.SetVectorArray(SpotTintsId, _spotTints);
            r.SetPropertyBlock(_block);
        }

        /// <summary>Along the rim 0 is at the gate and 1 at the shore; the light runs down one platform and up the other.</summary>
        void PaintCourt(int side)
        {
            var r = courts[side];
            if (r == null) return;
            int n = 0;
            for (int i = 0; i < Pulses; i++) _pulses[i] = Vector4.zero;
            for (int i = _trips.Count - 1; i >= 0 && n < Pulses; i--)
            {
                var trip = _trips[i];
                if (trip.swallowed) continue;
                float way = trip.age / Arena.WarpTime * 2f; // 0..1 on the thrower's platform, 1..2 on the other
                float at = trip.from == side ? way : 2f - way;
                float left = trip.from == side ? Mathf.Clamp01(1.5f - way) * 2f : way < 1f ? 0f : 1f - Mathf.Clamp01((way - 2f) / 0.5f);
                if (left <= 0f) continue;
                _pulses[n] = new Vector4(at, Mathf.Clamp01(left), trip.from == side ? 1f : -1f, 0f);
                _pulseTints[n++] = trip.color.linear;
            }
            r.GetPropertyBlock(_block);
            _block.SetVectorArray(PulsesId, _pulses);
            _block.SetVectorArray(PulseTintsId, _pulseTints);
            r.SetPropertyBlock(_block);
        }
    }
}
