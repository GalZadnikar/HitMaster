using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The base of the Arena mode: one round stage, cut into four parts by walls. Every team waits, shops and trains in its own part and
    /// can't leave it; a training dummy stands in each. The player's part is the one next to the camera.
    /// Built by HitMaster > Art > Build the base of the Arena mode.
    /// </summary>
    public class BrawlBase : MonoBehaviour
    {
        /// <summary>Metres: the stage, the dummy's distance from the middle, and how far fighters keep from edge and walls.</summary>
        public const float Radius = 8.9f, DummyAt = 3.1f, Pad = 0.85f;

        public Renderer floor;
        [Tooltip("One per part, the player's first, then right, far and left.")]
        public Fighter[] dummies = new Fighter[0];
        [Tooltip("Flag and lights of each part, in the team's colour.")]
        public Renderer[] flags = new Renderer[0];

        /// <summary>A quarter of the stage: where its team may walk.</summary>
        public class Part : IGround
        {
            public Vector3 centre, away, side;
            const float Wall = (Pad + 0.12f) * 1.4142f;

            public Vector3 At(float out_, float across) => centre + away * out_ + side * across;
            public Vector3 Middle => At(6.3f, 0f);

            public Vector3 Clamp(Vector3 p)
            {
                Vector3 o = p - centre;
                float u = Vector3.Dot(o, away), v = Vector3.Dot(o, side);
                for (int i = 0; i < 2; i++)
                {
                    // the two walls, then the edge
                    float over = Mathf.Abs(v) - (u - Wall);
                    if (over > 0f) { u += over * 0.5f; v -= Mathf.Sign(v) * over * 0.5f; }
                    if (u < Wall) { u = Wall; v = 0f; }
                    float r = Mathf.Sqrt(u * u + v * v), most = Radius - Pad;
                    if (r > most) { u *= most / r; v *= most / r; }
                }
                // around the dummy
                float du = u - DummyAt, d = Mathf.Sqrt(du * du + v * v);
                if (d < 1.15f)
                {
                    if (d < 0.01f) { du = 1f; d = 1f; }
                    u = DummyAt + du / d * 1.15f;
                    v = v / d * 1.15f;
                }
                Vector3 at = At(u, v);
                at.y = 0f;
                return at;
            }

            public Vector3 AnyPoint()
            {
                float u = Random.Range(4.9f, 7.6f);
                return Clamp(At(u, Random.Range(-1f, 1f) * (u - Wall) * 0.8f));
            }
        }

        readonly Part[] _parts = new Part[4];

        public Part Of(int team)
        {
            if (_parts[team] == null)
            {
                var turn = Quaternion.Euler(0f, -90f * team, 0f);   // the player in front, then right, far, left
                _parts[team] = new Part { centre = transform.position, away = turn * Vector3.back, side = turn * Vector3.right };
            }
            return _parts[team];
        }

        MaterialPropertyBlock _paint;
        static readonly int TeamsId = Shader.PropertyToID("_Teams"), TintId = Shader.PropertyToID("_Tint");
        readonly Vector4[] _colors = new Vector4[4];

        /// <summary>The parts in their teams' colours, the front one first. Whoever is out leaves it in the dark (players who stay as ghosts keep a glimmer); the next opponent's part glows.</summary>
        public void Paint(BrawlTeam[] teams, BrawlTeam next)
        {
            if (_paint == null) _paint = new MaterialPropertyBlock();
            for (int i = 0; i < 4; i++)
            {
                var c = teams[i].Out ? Color.Lerp(new Color(0.16f, 0.17f, 0.26f), teams[i].color, teams[i].Human ? 0.3f : 0f) : teams[i].color;
                _colors[i] = new Vector4(c.r, c.g, c.b, teams[i].Out ? 0f : teams[i] == next ? 1.6f : 1f);
                if (i < flags.Length && flags[i] != null)
                {
                    flags[i].GetPropertyBlock(_paint);
                    _paint.SetColor(TintId, c);
                    flags[i].SetPropertyBlock(_paint);
                    _paint.Clear();
                }
                if (i < dummies.Length && dummies[i] != null) dummies[i].gameObject.SetActive(!teams[i].Out || teams[i].Human);
            }
            if (floor == null) return;
            _paint.Clear();
            _paint.SetVectorArray(TeamsId, _colors);
            floor.SetPropertyBlock(_paint);
        }
    }
}
