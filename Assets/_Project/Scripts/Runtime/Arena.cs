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
        public static Arena Instance { get; private set; }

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
            Instance = this;
            Refresh();
        }

        void OnDisable()
        {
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
