using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    public enum CourtShape { Circle, Hexagon, Octagon, Rectangle }
    public enum Team { Player, Enemy }

    /// <summary>
    /// The duel arena: two islands with water between them, laid out for a portrait phone screen.
    /// The player's island is on -Z (bottom of the screen), the enemy's on +Z (top).
    /// Raise waterLevel at runtime (event, timer...) and both islands shrink, leaving less room to dodge.
    /// </summary>
    [ExecuteAlways]
    public class Arena : MonoBehaviour
    {
        /// <summary>The arena of every normal match.</summary>
        public static Arena Instance { get; private set; }

        // ---- the Arena mode (Brawl) fights two battles at the same time, a long way apart, and has a base with no arena at all

        static readonly System.Collections.Generic.List<Arena> All = new System.Collections.Generic.List<Arena>();
        /// <summary>Further from the middle than this nothing belongs to an arena.</summary>
        const float Reach = 30f;
        bool _second;

        /// <summary>The arena around this place, null where there is none.</summary>
        public static Arena At(Vector3 p)
        {
            if (All.Count < 2) return Instance;
            for (int i = 0; i < All.Count; i++) if (All[i].Has(p)) return All[i];
            return null;
        }

        public bool Has(Vector3 p)
        {
            Vector3 o = p - transform.position;
            return o.x * o.x + o.z * o.z < Reach * Reach;
        }

        /// <summary>A second arena with the same measures somewhere else. Only the rules: whoever wants it brings the ground to look at.</summary>
        public Arena Twin(Vector3 at)
        {
            var go = new GameObject("Second arena");
            go.SetActive(false);
            go.transform.position = at;
            var twin = go.AddComponent<Arena>();
            twin._second = true;
            twin.islandRadius = islandRadius;
            twin.waterGap = waterGap;
            twin.backLimit = backLimit;
            twin.fighterPadding = fighterPadding;
            twin.floodedRadius = floodedRadius;
            twin.islandHeight = islandHeight;
            twin.waterSurfaceY = waterSurfaceY;
            twin.gridCellSize = gridCellSize;
            twin.Shape = Shape;
            go.SetActive(true);
            return twin;
        }

        public CourtShape Shape { get; set; }

        [Header("Islands (metres)")]
        public float islandRadius = 6f;
        [Tooltip("Water between the two islands when they are at full size.")]
        public float waterGap = 1.8f;
        [Tooltip("How far behind the island centre a fighter may walk. Keeps the player above the thumbs on a phone.")]
        public float backLimit = 1.5f;
        [Tooltip("How far fighters stay from the shoreline.")]
        public float fighterPadding = 0.7f;

        [Header("Water level - raise at runtime to shrink the islands")]
        [Range(0f, 1f)] public float waterLevel;
        [Tooltip("Island radius when the water level is at 1.")]
        public float floodedRadius = 2.8f;

        [Header("Visuals (resized to match the numbers above)")]
        public Transform playerIsland;
        public Transform enemyIsland;
        public float islandHeight = 1f;
        public float waterSurfaceY = -0.12f;
        public float gridCellSize = 2f;

        // ---- warp gates (the event arena, see WarpCourt): the arena is a loop. A shot that flies into the gate behind its
        // thrower comes out of the gate behind the opponent and flies on in the same direction, like in a snake game.

        /// <summary>Distance of the two gates from the middle. 0 = this arena has none. Set by the StageSelector.</summary>
        public float Gate { get; set; }
        /// <summary>Half the width of a gate.</summary>
        public float GateHalf { get; set; }
        public bool Warps => Gate > 0f;
        /// <summary>Seconds between going in and coming out: just enough to see it coming. (0.5 until 26 Dec 2026, which felt a bit long to the user.)</summary>
        public const float WarpTime = 0.3f;
        /// <summary>A shot that came out of a gate flies this far past the middle, so it ends over the gap.</summary>
        const float PastMiddle = 0.6f;

        float Along(Team team, Vector3 p) => Vector3.Dot(p - transform.position, Forward(team));

        /// <summary>From the gate behind this team to the same spot on the other gate.</summary>
        public Vector3 Skip(Team thrower) => Forward(thrower) * (2f * Gate);

        /// <summary>Where a place on the other side seems to be for a thrower who looks backwards, through his own gate.</summary>
        public Vector3 Image(Team thrower, Vector3 p) => p - Skip(thrower);

        /// <summary>The straight way from one point to the other leads into the thrower's own gate. 'at' = where.</summary>
        public bool IntoOwnGate(Team thrower, Vector3 from, Vector3 to, out Vector3 at)
        {
            at = from;
            if (!Warps) return false;
            float a = Along(thrower, from) + Gate, b = Along(thrower, to) + Gate;
            if (a < 0f || b >= 0f) return false;
            at = Vector3.Lerp(from, to, a / (a - b));
            return Mathf.Abs(at.x - transform.position.x) <= GateHalf;
        }

        /// <summary>Behind the opponent's gate: it only lets shots out, so whatever missed ends there.</summary>
        public bool PastFarGate(Team thrower, Vector3 p) => Warps && Along(thrower, p) > Gate;

        /// <summary>How far it is in this direction to the gate behind the opponent.</summary>
        public float ToFarGate(Team thrower, Vector3 from, Vector3 direction)
        {
            float speed = Vector3.Dot(direction, Forward(thrower));
            return speed < 0.01f ? float.MaxValue : Mathf.Max(0f, (Gate - Along(thrower, from)) / speed);
        }

        /// <summary>How far a shot flies on once it is out of the gate.</summary>
        public float WayAfterGate(Vector3 direction) => (Gate + PastMiddle) / Mathf.Max(0.3f, Mathf.Abs(direction.normalized.z));

        /// <summary>
        /// Where a lobbed shot comes down. Aimed further back than the own gate it goes through and lands on the other side.
        /// 'through' = it does.
        /// </summary>
        public Vector3 LobLanding(Team thrower, Vector3 from, Vector3 target, out bool through)
        {
            through = false;
            if (!Warps) return target;
            float a = Along(thrower, from) + Gate, b = Along(thrower, target) + Gate;
            if (b >= 0f)
            {
                float over = Along(thrower, target) - (Gate - 0.6f);
                return over > 0f ? target - Forward(thrower) * over : target;
            }
            through = true;
            // the gate is not as wide as the arena: bend the way into it
            float share = Mathf.Max(0.05f, a / (a - b)), middle = transform.position.x;
            float x = Mathf.Clamp(Mathf.Lerp(from.x, target.x, share), middle - GateHalf + 0.3f, middle + GateHalf - 0.3f);
            target.x = from.x + (x - from.x) / share;
            target += Skip(thrower);
            // never further than the shore over there
            float shore = Along(thrower, target) - waterGap * 0.5f - 0.4f;
            return shore < 0f ? target - Forward(thrower) * shore : target;
        }

        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        MaterialPropertyBlock _mpb;
        Vector4 _applied = new Vector4(float.NaN, 0f, 0f, 0f);

        /// <summary>Island radius right now, after the water level is applied.</summary>
        public float CurrentRadius => Mathf.Lerp(islandRadius, Mathf.Min(floodedRadius, islandRadius), waterLevel);
        /// <summary>Radius of the circle a fighter can actually walk in.</summary>
        public float HalfWidth => Shape == CourtShape.Rectangle ? CurrentRadius * 1.3f : CurrentRadius;
        public float WalkRadius => Mathf.Max(0.1f, CurrentRadius - fighterPadding);

        /// <summary>Direction a team faces: towards the other island.</summary>
        public static Vector3 Forward(Team team) => team == Team.Player ? Vector3.forward : Vector3.back;

        public Vector3 IslandCenter(Team team)
        {
            Vector3 c = transform.position - Forward(team) * (waterGap * 0.5f + islandRadius);
            c.y = 0f;
            return c;
        }

        void OnEnable()
        {
            if (!_second) Instance = this;
            if (!All.Contains(this)) All.Add(this);
            Refresh();
        }

        void OnDisable()
        {
            All.Remove(this);
            if (Instance == this) Instance = null;
        }

        void OnValidate() => _applied.x = float.NaN;

        void LateUpdate() => Apply();

        /// <summary>Re-applies the numbers to the visuals right now (the builder calls this after wiring them).</summary>
        public void Refresh()
        {
            _applied.x = float.NaN;
            Apply();
        }

        // Reflect into the first quadrant. The polygon meshes use these same edge planes.
        // Padding is measured perpendicular to each edge, including the diagonals.
        Vector3 ConstrainOffset(Vector3 offset, float padding)
        {
            float radius = Mathf.Max(.1f, CurrentRadius - padding);
            if (Shape == CourtShape.Rectangle)
            {
                float w = HalfWidth - padding;
                return new Vector3(Mathf.Clamp(offset.x,-w,w),0,Mathf.Clamp(offset.z,-radius,radius));
            }
            if (Shape == CourtShape.Circle) return Vector3.ClampMagnitude(offset, radius);

            bool hex = Shape == CourtShape.Hexagon;
            float nx = hex ? .8660254f : .70710678f;
            float nz = hex ? .5f : .70710678f;
            float diagonal = Mathf.Max(.1f, (hex ? nx : 1f) * CurrentRadius - padding);
            float x = Mathf.Min(Mathf.Abs(offset.x), hex ? diagonal / nx : radius);
            float z = Mathf.Min(Mathf.Abs(offset.z), hex ? diagonal : radius);
            float excess = Mathf.Max(0, nx * x + nz * z - diagonal);
            return new Vector3(Mathf.Sign(offset.x) * (x - nx * excess), 0,
                               Mathf.Sign(offset.z) * (z - nz * excess));
        }

        /// <summary>Keeps a position inside the walkable part of a team's island.</summary>
        public Vector3 Clamp(Team team, Vector3 p)
        {
            Vector3 c = IslandCenter(team);
            Vector3 f = Forward(team);
            Vector3 o = p - c;
            o.y = 0f;

            o = ConstrainOffset(o, fighterPadding);
            float along = Vector3.Dot(o, f);
            if (along < -backLimit) o += f * (-backLimit - along);
            return c + o;
        }

        /// <summary>Where a fighter starts a round.</summary>
        public Vector3 ZoneCenter(Team team)
        {
            return IslandCenter(team) + Forward(team) * Mathf.Min(1f, WalkRadius * 0.3f);
        }

        public Vector3 RandomPointInZone(Team team)
        {
            Vector3 c = IslandCenter(team);
            Vector3 f = Forward(team);
            float r = WalkRadius;
            if (Shape == CourtShape.Rectangle)
            {
                float w = HalfWidth - fighterPadding;
                return c + Vector3.right * Random.Range(-w,w) + f * Random.Range(-backLimit,r);
            }
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = Shape == CourtShape.Octagon
                    ? new Vector2(Random.Range(-r, r), Random.Range(-r, r))
                    : Random.insideUnitCircle * r;
                var o = new Vector3(d.x, 0f, d.y);
                if (Vector3.Dot(o, f) >= -backLimit && ConstrainOffset(o, fighterPadding) == o) return c + o;
            }
            return c;
        }

        public bool IsOverWater(Vector3 p)
        {
            return !OnIsland(Team.Player, p) && !OnIsland(Team.Enemy, p);
        }

        /// <summary>True when the point is on that team's island (not over water).</summary>
        public bool IsOnIsland(Team team, Vector3 p) => OnIsland(team, p);

        bool OnIsland(Team team, Vector3 p)
        {
            Vector3 o = p - IslandCenter(team);
            o.y = 0f;
            return ConstrainOffset(o, 0) == o;
        }

        /// <summary>Loose bounds used to retire projectiles that fly off the map.</summary>
        public bool Contains(Vector3 p, float margin)
        {
            Vector3 o = p - transform.position;
            return Mathf.Abs(o.x) <= Mathf.Max(HalfWidth, islandRadius) + 2f + margin
                && Mathf.Abs(o.z) <= waterGap * 0.5f + islandRadius * 2f + margin;
        }

        void Apply()
        {
            var state = new Vector4(CurrentRadius, waterGap, islandRadius, islandHeight);
            if (state == _applied) return;
            _applied = state;
            SetIsland(playerIsland, Team.Player);
            SetIsland(enemyIsland, Team.Enemy);
        }

        void SetIsland(Transform t, Team team)
        {
            if (t == null) return;
            // Unity's cylinder is 1 wide and 2 tall at scale 1
            float diameter = CurrentRadius * 2f;
            t.position = IslandCenter(team) + Vector3.down * (islandHeight * 0.5f);
            t.localScale = new Vector3(diameter, islandHeight * 0.5f, diameter);

            var r = t.GetComponent<Renderer>();
            if (r == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetVector(BaseMapSt, new Vector4(diameter / gridCellSize, diameter / gridCellSize, 0f, 0f));
            r.SetPropertyBlock(_mpb);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            for (int i = 0; i < 2; i++)
            {
                var team = (Team)i;
                UnityEditor.Handles.color = team == Team.Player ? new Color(0.3f, 0.7f, 1f) : new Color(1f, 0.35f, 0.3f);
                Vector3 c = IslandCenter(team) + Vector3.up * 0.05f;
                Vector3 last = Vector3.zero;
                for (int j = 0; j <= 96; j++)
                {
                    float angle = j * Mathf.PI / 48;
                    var pt = Clamp(team, c + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (2 * WalkRadius));
                    if (j > 0) UnityEditor.Handles.DrawLine(last, pt);
                    last = pt;
                }
            }
        }
#endif
    }
}
