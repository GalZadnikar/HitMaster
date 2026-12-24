using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// A small kit that makes the pieces of hero skins from code: hats, glasses, pies, and cloth that is sewn onto a body.
    /// Everything is made in the space of a hero that stands at the origin: X = his right, Y = up, Z = the way he looks.
    /// Colours are hex values; they end up as one point each in a palette that all pieces share.
    /// </summary>
    internal class SkinClay
    {
        // ---------------------------------------------------------------- the palette

        const int Side = 16;
        static readonly List<string> Colors = new List<string>();

        public static void NewPalette() => Colors.Clear();

        /// <summary>The place of a colour in the palette that is in use.</summary>
        internal static Vector2 Uv(string hex)
        {
            hex = hex.ToLowerInvariant();
            int i = Colors.IndexOf(hex);
            if (i < 0)
            {
                if (Colors.Count >= Side * Side) throw new InvalidDataException("The skin palette is full");
                i = Colors.Count;
                Colors.Add(hex);
            }
            return new Vector2((i % Side + .5f) / Side, (i / Side + .5f) / Side);
        }

        /// <summary>Writes the colours used since NewPalette.</summary>
        public static Texture2D SavePalette(string path)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!tex)
            {
                tex = new Texture2D(Side, Side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                AssetDatabase.CreateAsset(tex, path);
            }
            for (int i = 0; i < Side * Side; i++)
            {
                Color c = Color.magenta;
                if (i < Colors.Count) ColorUtility.TryParseHtmlString("#" + Colors[i], out c);
                tex.SetPixel(i % Side, i / Side, c);
            }
            tex.Apply();
            EditorUtility.SetDirty(tex);
            AssetDatabase.SaveAssetIfDirty(tex);
            return tex;
        }

        // ---------------------------------------------------------------- the lump

        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<int> _tris = new List<int>();
        readonly List<BoneWeight> _weights = new List<BoneWeight>();
        /// <summary>Set when this is cloth: what it is sewn onto.</summary>
        Body _body;

        int Add(Vector3 p, string hex)
        {
            _points.Add(p);
            _uv.Add(Uv(hex));
            return _points.Count - 1;
        }

        void Quad(int a, int b, int c, int d) => _tris.AddRange(new[] { a, b, c, a, c, d });

        /// <summary>A closed part must show its outside: turns its triangles over if they look inwards.</summary>
        void Close(int from)
        {
            float volume = 0;
            Vector3 o = _points[_tris[from]];
            for (int i = from; i < _tris.Count; i += 3)
                volume += Vector3.Dot(_points[_tris[i]] - o, Vector3.Cross(_points[_tris[i + 1]] - o, _points[_tris[i + 2]] - o));
            if (volume >= 0) return;
            for (int i = from; i < _tris.Count; i += 3) (_tris[i + 1], _tris[i + 2]) = (_tris[i + 2], _tris[i + 1]);
        }

        public static Matrix4x4 At(float x, float y, float z, float pitch = 0, float yaw = 0, float roll = 0, float scale = 1) =>
            Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, roll), Vector3.one * scale);

        /// <summary>
        /// Turned on a wheel: a profile of (radius, height) pairs from the bottom to the top, in bands of one colour each. Bands
        /// meet in a sharp edge. 'ripple' moves the radius in and out around the rim (a pie crust, a chef's hat).
        /// </summary>
        public SkinClay Turn(Matrix4x4 at, int sides, string[] bands, float[] profile, Func<int, float, float> ripple = null, float flat = 1)
        {
            int from = _tris.Count, rows = profile.Length / 2;
            for (int band = 0; band + 1 < rows; band++)
            {
                string hex = bands[Mathf.Min(band, bands.Length - 1)];
                var ring = new int[2, sides];
                for (int end = 0; end < 2; end++)
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s * Mathf.PI * 2 / sides, r = profile[(band + end) * 2], y = profile[(band + end) * 2 + 1];
                        if (ripple != null) r *= ripple(band + end, a);
                        ring[end, s] = Add(at.MultiplyPoint3x4(new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r * flat)), hex);
                    }
                for (int s = 0; s < sides; s++) Quad(ring[0, s], ring[0, (s + 1) % sides], ring[1, (s + 1) % sides], ring[1, s]);
            }
            Close(from);
            return this;
        }

        /// <summary>The same, but round: no edges between the rows. One colour.</summary>
        public SkinClay Pot(Matrix4x4 at, int sides, string hex, params float[] profile)
        {
            int from = _tris.Count, rows = profile.Length / 2, first = _points.Count;
            for (int row = 0; row < rows; row++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides, r = profile[row * 2];
                    Add(at.MultiplyPoint3x4(new Vector3(Mathf.Sin(a) * r, profile[row * 2 + 1], Mathf.Cos(a) * r)), hex);
                }
            for (int row = 0; row + 1 < rows; row++)
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Quad(first + row * sides + s, first + row * sides + n, first + (row + 1) * sides + n, first + (row + 1) * sides + s);
                }
            Close(from);
            return this;
        }

        /// <summary>
        /// A ball with holes: only where 'there' says so (the direction in degrees: 0 = front, 90 = his right; up = 90). It has an
        /// inside in a second colour, so one can look into it.
        /// </summary>
        public SkinClay Shell(Vector3 centre, float r, string hex, string inside, Func<float, float, bool> there, int sides = 28, int rows = 16, float thick = .03f)
        {
            foreach (bool outer in new[] { true, false })
            {
                var ids = new Dictionary<int, int>();
                int Corner(int s, int k)
                {
                    s %= sides;
                    if (ids.TryGetValue(k * sides + s, out int id)) return id;
                    float a = s * Mathf.PI * 2 / sides, up = Mathf.PI * (k / (float)rows - .5f), far = outer ? r : r - thick;
                    return ids[k * sides + s] = Add(centre + new Vector3(Mathf.Sin(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(a) * Mathf.Cos(up)) * far, outer ? hex : inside);
                }
                for (int s = 0; s < sides; s++)
                    for (int k = 0; k < rows; k++)
                    {
                        if (!there((s + .5f) * 360 / sides, 180 * ((k + .5f) / rows - .5f))) continue;
                        if (outer) Quad(Corner(s, k), Corner(s + 1, k), Corner(s + 1, k + 1), Corner(s, k + 1));
                        else Quad(Corner(s, k), Corner(s, k + 1), Corner(s + 1, k + 1), Corner(s + 1, k));
                    }
            }
            return this;
        }

        public SkinClay Ball(Matrix4x4 at, Vector3 radius, string hex, int sides = 10, int rows = 6)
        {
            var profile = new float[(rows + 1) * 2];
            for (int i = 0; i <= rows; i++)
            {
                float a = Mathf.PI * i / rows;
                profile[i * 2] = Mathf.Sin(a);
                profile[i * 2 + 1] = -Mathf.Cos(a);
            }
            return Pot(at * Matrix4x4.Scale(radius), sides, hex, profile);
        }

        public SkinClay Ball(float x, float y, float z, float r, string hex, int sides = 10, int rows = 6) => Ball(At(x, y, z), Vector3.one * r, hex, sides, rows);

        /// <summary>A rope along a path; the radius goes from point to point. With several colours they take turns, 'every' steps each.</summary>
        public SkinClay Rope(Matrix4x4 at, Vector3[] path, float[] radius, int sides, string[] hex, int every = 1, bool loop = false, float flat = 1)
        {
            int from = _tris.Count, n = path.Length;
            var up = Vector3.up;
            var rings = new Vector3[n][];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = loop ? path[(i + n - 1) % n] : path[Mathf.Max(0, i - 1)], b = loop ? path[(i + 1) % n] : path[Mathf.Min(n - 1, i + 1)];
                var dir = (b - a).normalized;
                if (i == 0 && Mathf.Abs(Vector3.Dot(dir, up)) > .9f) up = Vector3.forward;
                var side = Vector3.Cross(up, dir).normalized;
                up = Vector3.Cross(dir, side).normalized;
                float r = radius[Mathf.Min(i, radius.Length - 1)];
                rings[i] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float t = s * Mathf.PI * 2 / sides;
                    rings[i][s] = path[i] + side * (Mathf.Cos(t) * r) + up * (Mathf.Sin(t) * r * flat);
                }
            }
            int steps = loop ? n : n - 1;
            bool one = hex.Length == 1;
            var shared = new int[n][];
            if (one) for (int i = 0; i < n; i++) shared[i] = rings[i].Select(p => Add(at.MultiplyPoint3x4(p), hex[0])).ToArray();
            for (int i = 0; i < steps; i++)
            {
                int next = (i + 1) % n;
                string c = hex[i / every % hex.Length];
                var low = one ? shared[i] : rings[i].Select(p => Add(at.MultiplyPoint3x4(p), c)).ToArray();
                var high = one ? shared[next] : rings[next].Select(p => Add(at.MultiplyPoint3x4(p), c)).ToArray();
                for (int s = 0; s < sides; s++) Quad(low[s], low[(s + 1) % sides], high[(s + 1) % sides], high[s]);
            }
            if (!loop)
                foreach (int end in new[] { 0, n - 1 })
                {
                    string c = end == 0 ? hex[0] : hex[(n - 2) / every % hex.Length];
                    int mid = Add(at.MultiplyPoint3x4(path[end]), c);
                    var rim = rings[end].Select(p => Add(at.MultiplyPoint3x4(p), c)).ToArray();
                    for (int s = 0; s < sides; s++)
                    {
                        int u = rim[s], v = rim[(s + 1) % sides];
                        _tris.AddRange(end == 0 ? new[] { mid, v, u } : new[] { mid, u, v });
                    }
                }
            Close(from);
            return this;
        }

        /// <summary>A flat shape (x, y pairs around its middle) with some thickness along Z and a slanted edge.</summary>
        public SkinClay Plate(Matrix4x4 at, float[] outline, float thick, float bevel, string front, string side = null)
        {
            int from = _tris.Count, n = outline.Length / 2;
            side = side ?? front;
            var mid = Vector2.zero;
            for (int i = 0; i < n; i++) mid += new Vector2(outline[i * 2], outline[i * 2 + 1]) / n;
            Vector3 P(int i, float z, float inset)
            {
                var p = new Vector2(outline[i % n * 2], outline[i % n * 2 + 1]);
                p = Vector2.MoveTowards(p, mid, inset);
                return at.MultiplyPoint3x4(new Vector3(p.x, p.y, z));
            }
            float h = thick * .5f;
            foreach (int face in new[] { 1, -1 })
            {
                int c = Add(at.MultiplyPoint3x4(new Vector3(mid.x, mid.y, h * face)), front);
                var rim = Enumerable.Range(0, n).Select(i => Add(P(i, h * face, bevel), front)).ToArray();
                for (int i = 0; i < n; i++) _tris.AddRange(face > 0 ? new[] { c, rim[(i + 1) % n], rim[i] } : new[] { c, rim[i], rim[(i + 1) % n] });
            }
            float[] zs = { -h, -h + bevel * .8f, h - bevel * .8f, h };
            float[] ins = { bevel, 0, 0, bevel };
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < n; i++)
                    Quad(Add(P(i, zs[k], ins[k]), side), Add(P(i, zs[k + 1], ins[k + 1]), side), Add(P(i + 1, zs[k + 1], ins[k + 1]), side), Add(P(i + 1, zs[k], ins[k]), side));
            // both faces and the rim are wound the same way, so one look at the volume settles all of them
            Close(from);
            return this;
        }

        public SkinClay Block(Matrix4x4 at, Vector3 size, float bevel, string hex, string side = null)
        {
            float x = size.x * .5f, y = size.y * .5f;
            return Plate(at, new[] { -x, -y, x, -y, x, y, -x, y }, size.z, bevel, hex, side);
        }

        public static float[] Circle(int n, float rx, float ry, float turn = 0)
        {
            var o = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n + turn;
                o[i * 2] = Mathf.Cos(a) * rx;
                o[i * 2 + 1] = Mathf.Sin(a) * ry;
            }
            return o;
        }

        public static float[] Heart(float s)
        {
            var o = new List<float>();
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2 / 18;
                float x = 16 * Mathf.Pow(Mathf.Sin(a), 3), y = 13 * Mathf.Cos(a) - 5 * Mathf.Cos(2 * a) - 2 * Mathf.Cos(3 * a) - Mathf.Cos(4 * a);
                o.Add(x / 17f * s);
                o.Add((y + 2.5f) / 17f * s);
            }
            return o.ToArray();
        }

        public static Vector3[] Arc(Vector3 center, float rx, float ry, float rz, float from, float to, int n)
        {
            // around the Y axis, 0 = front, 90 = his right; ry lifts the ends
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), a = Mathf.Lerp(from, to, t) * Mathf.Deg2Rad;
                p[i] = center + new Vector3(Mathf.Sin(a) * rx, ry * Mathf.Abs(t * 2 - 1), Mathf.Cos(a) * rz);
            }
            return p;
        }

        // ---------------------------------------------------------------- cloth

        /// <summary>The body of a hero as something that can be touched from outside: where its skin is, and which bones move it there.</summary>
        internal class Body
        {
            public readonly Mesh mesh;
            readonly Vector3[] _p;
            readonly BoneWeight[] _w;
            readonly List<int> _t = new List<int>();

            public Body(string part)
            {
                var original = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Fighter_Player.prefab")
                    .GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == part);
                mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Resources/HeroDesign/" + part + ".asset");
                _p = mesh.vertices.Select(v => new Vector3(v.x, v.z, -v.y)).ToArray();
                _w = mesh.boneWeights;
                // torso and head only: no arms, no legs
                var limbs = new HashSet<int>();
                for (int i = 0; i < original.bones.Length; i++)
                {
                    string b = original.bones[i] ? original.bones[i].name : "";
                    if (new[] { "arm", "hand", "thigh", "calf", "foot", "ball", "tail", "drill", "saw", "Jaw_" }.Any(b.Contains)) limbs.Add(i);
                }
                var t = mesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                    if (!(limbs.Contains(_w[t[i]].boneIndex0) && limbs.Contains(_w[t[i + 1]].boneIndex0) && limbs.Contains(_w[t[i + 2]].boneIndex0)))
                        _t.AddRange(new[] { t[i], t[i + 1], t[i + 2] });
            }

            /// <summary>The skin at an angle around the body (0 = front, 90 = his right) and a height. False where there is none.</summary>
            public bool Touch(float angle, float height, out Vector3 point, out Vector3 normal, out BoneWeight weight)
            {
                float a = angle * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                return Ray(dir * 4 + Vector3.up * height, -dir, out point, out normal, out weight);
            }

            /// <summary>The skin straight behind a point in front of him.</summary>
            public bool TouchFront(float x, float height, out Vector3 point, out Vector3 normal, out BoneWeight weight) =>
                Ray(new Vector3(x, height, 4), Vector3.back, out point, out normal, out weight);

            bool Ray(Vector3 o, Vector3 d, out Vector3 point, out Vector3 normal, out BoneWeight weight)
            {
                float best = 4f;    // not through to the other side
                point = normal = default;
                weight = default;
                bool hit = false;
                for (int i = 0; i < _t.Count; i += 3)
                {
                    Vector3 a = _p[_t[i]], e1 = _p[_t[i + 1]] - a, e2 = _p[_t[i + 2]] - a, h = Vector3.Cross(d, e2);
                    float det = Vector3.Dot(e1, h);
                    if (Mathf.Abs(det) < 1e-9f) continue;
                    var s = o - a;
                    float u = Vector3.Dot(s, h) / det;
                    if (u < -1e-4f || u > 1.0001f) continue;
                    var q = Vector3.Cross(s, e1);
                    float v = Vector3.Dot(d, q) / det;
                    if (v < -1e-4f || u + v > 1.0001f) continue;
                    float t = Vector3.Dot(e2, q) / det;
                    if (t <= 0 || t >= best) continue;
                    best = t;
                    hit = true;
                    point = o + d * t;
                    normal = Vector3.Cross(e1, e2).normalized;
                    if (Vector3.Dot(normal, d) > 0) normal = -normal;
                    weight = Mix(_w[_t[i]], 1 - u - v, _w[_t[i + 1]], u, _w[_t[i + 2]], v);
                }
                return hit;
            }

            static BoneWeight Mix(BoneWeight a, float wa, BoneWeight b, float wb, BoneWeight c, float wc)
            {
                var sum = new Dictionary<int, float>();
                void Put(int bone, float w) { sum.TryGetValue(bone, out float old); sum[bone] = old + w; }
                foreach (var (w, k) in new[] { (a, wa), (b, wb), (c, wc) })
                {
                    Put(w.boneIndex0, w.weight0 * k);
                    Put(w.boneIndex1, w.weight1 * k);
                    Put(w.boneIndex2, w.weight2 * k);
                    Put(w.boneIndex3, w.weight3 * k);
                }
                var top = sum.OrderByDescending(x => x.Value).Take(4).ToList();
                while (top.Count < 4) top.Add(new KeyValuePair<int, float>(0, 0));
                float all = Mathf.Max(1e-5f, top.Sum(x => x.Value));
                return new BoneWeight
                {
                    boneIndex0 = top[0].Key, weight0 = top[0].Value / all, boneIndex1 = top[1].Key, weight1 = top[1].Value / all,
                    boneIndex2 = top[2].Key, weight2 = top[2].Value / all, boneIndex3 = top[3].Key, weight3 = top[3].Value / all,
                };
            }

            /// <summary>Depth of the skin in front, at his right and behind, by height. For looking things up.</summary>
            public string Measure()
            {
                var text = new System.Text.StringBuilder();
                for (float h = .2f; h < 1.95f; h += .1f)
                {
                    text.Append(h.ToString("0.0"));
                    foreach (float a in new[] { 0f, 30f, 60f, 90f, 135f, 180f })
                        text.Append(Touch(a, h, out var p, out _, out _) ? "  " + a + ":" + new Vector2(p.x, p.z).magnitude.ToString("0.00") : "  " + a + ":-");
                    text.AppendLine();
                }
                return text.ToString();
            }
        }

        public static SkinClay Cloth(Body body) => new SkinClay { _body = body };

        /// <summary>
        /// A piece of cloth on the skin. 'where' gives an (angle, height) for u, v in 0..1; with 'front' it is an (x, height) seen
        /// from the front. It stands 'off' the skin and its edges go back into it. 'color' gets the square's column and row.
        /// </summary>
        public SkinClay Patch(int columns, int rows, float off, Func<float, float, Vector2> where, Func<int, int, string> color, bool front = false, Func<float, float, float> puff = null, bool around = false)
        {
            var at = new Vector3[columns + 1, rows + 1];
            var out_ = new Vector3[columns + 1, rows + 1];
            var weight = new BoneWeight[columns + 1, rows + 1];
            var there = new bool[columns + 1, rows + 1];
            for (int i = 0; i <= columns; i++)
                for (int k = 0; k <= rows; k++)
                {
                    float u = i / (float)columns, v = k / (float)rows;
                    var w = where(u, v);
                    there[i, k] = front ? _body.TouchFront(w.x, w.y, out at[i, k], out out_[i, k], out weight[i, k]) : _body.Touch(w.x, w.y, out at[i, k], out out_[i, k], out weight[i, k]);
                }
            // the skin's own facets are too rough for cloth: straight away from the body's axis, softened by the skin
            for (int i = 0; i <= columns; i++)
                for (int k = 0; k <= rows; k++)
                {
                    var p = at[i, k];
                    out_[i, k] = (out_[i, k] + 1.4f * new Vector3(p.x, 0, p.z).normalized).normalized;
                }
            Vector3 Outer(int i, int k) => at[i, k] + out_[i, k] * (off * (puff != null ? puff(i / (float)columns, k / (float)rows) : 1));
            Vector3 Inner(int i, int k) => at[i, k] - out_[i, k] * .03f;
            int Put(Vector3 p, int i, int k, string hex) { _weights.Add(weight[i, k]); return Add(p, hex); }
            void Face(Vector3 look, int a, int b, int c, int d)
            {
                var n = Vector3.Cross(_points[b] - _points[a], _points[c] - _points[a]) + Vector3.Cross(_points[c] - _points[a], _points[d] - _points[a]);
                if (Vector3.Dot(n, look) >= 0) Quad(a, b, c, d); else Quad(a, d, c, b);
            }
            bool Ok(int i, int k) => i >= 0 && k >= 0 && i < columns && k < rows && there[i, k] && there[i + 1, k] && there[i, k + 1] && there[i + 1, k + 1] && color(i, k) != null;

            // soft inside one colour, a sharp edge where the colour changes
            var shared = new Dictionary<(string, int, int), int>();
            int Corner(int i, int k, string hex)
            {
                if (around) i %= columns;
                if (!shared.TryGetValue((hex, i, k), out int id)) shared[(hex, i, k)] = id = Put(Outer(i, k), i, k, hex);
                return id;
            }
            for (int i = 0; i < columns; i++)
                for (int k = 0; k < rows; k++)
                {
                    if (!Ok(i, k)) continue;
                    string hex = color(i, k);
                    var look = out_[i, k] + out_[i + 1, k + 1];
                    Face(look, Corner(i, k, hex), Corner(i + 1, k, hex), Corner(i + 1, k + 1, hex), Corner(i, k + 1, hex));
                    // walls down to the skin where the cloth ends
                    void Wall(int i0, int k0, int i1, int k1, Vector3 side)
                    {
                        Face(side, Put(Outer(i0, k0), i0, k0, hex), Put(Outer(i1, k1), i1, k1, hex), Put(Inner(i1, k1), i1, k1, hex), Put(Inner(i0, k0), i0, k0, hex));
                    }
                    var middle = (at[i, k] + at[i + 1, k + 1]) * .5f;
                    if (!Ok(around ? (i + columns - 1) % columns : i - 1, k)) Wall(i, k, i, k + 1, (at[i, k] + at[i, k + 1]) * .5f - middle);
                    if (!Ok(around ? (i + 1) % columns : i + 1, k)) Wall(i + 1, k, i + 1, k + 1, (at[i + 1, k] + at[i + 1, k + 1]) * .5f - middle);
                    if (!Ok(i, k - 1)) Wall(i, k, i + 1, k, (at[i, k] + at[i + 1, k]) * .5f - middle);
                    if (!Ok(i, k + 1)) Wall(i, k + 1, i + 1, k + 1, (at[i, k + 1] + at[i + 1, k + 1]) * .5f - middle);
                }
            return this;
        }

        /// <summary>A stiff part on the skin or the cloth (a button): it moves with the skin at that place. Seen from the front.</summary>
        public SkinClay Sew(float x, float height, float off, Action<SkinClay, Matrix4x4> part) =>
            _body.TouchFront(x, height, out var p, out var n, out var w) ? Sew(p, n, w, off, part) : this;

        /// <summary>The same at an angle around the body (0 = front, 90 = his right, 180 = behind).</summary>
        public SkinClay SewRound(float angle, float height, float off, Action<SkinClay, Matrix4x4> part) =>
            _body.Touch(angle, height, out var p, out var n, out var w) ? Sew(p, n, w, off, part) : this;

        SkinClay Sew(Vector3 p, Vector3 n, BoneWeight w, float off, Action<SkinClay, Matrix4x4> part)
        {
            part(this, Matrix4x4.TRS(p + n * off, Quaternion.LookRotation(n), Vector3.one));
            while (_weights.Count < _points.Count) _weights.Add(w);
            return this;
        }

        // ---------------------------------------------------------------- done

        public int Count => _tris.Count / 3;

        /// <summary>
        /// Saves it as a mesh asset, with outline directions that have no gaps at sharp edges. Cloth is saved in the monsters' own
        /// space with their bones. 'place' also keeps every point's place in TEXCOORD2 (HitMaster/Magma).
        /// </summary>
        public Mesh Save(string path, bool place = false)
        {
            var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
            bool cloth = _body != null;
            mesh.vertices = cloth ? _points.Select(p => new Vector3(p.x, -p.z, p.y)).ToArray() : _points.ToArray();
            mesh.uv = _uv.ToArray();
            mesh.triangles = _tris.ToArray();
            if (cloth)
            {
                mesh.boneWeights = _weights.ToArray();
                mesh.bindposes = _body.mesh.bindposes;
            }
            mesh.RecalculateNormals();
            HeroDesign.WeldNormals(mesh);
            if (place) mesh.SetUVs(2, mesh.vertices.ToList());
            mesh.RecalculateBounds();
            return Keep(mesh, path);
        }

        public static Mesh Keep(Mesh mesh, string path)
        {
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            // channel by channel: with EditorUtility.CopySerialized the graphics card keeps drawing the mesh from before
            old.Clear();
            old.ClearBlendShapes();
            old.indexFormat = mesh.indexFormat;
            old.vertices = mesh.vertices;
            old.normals = mesh.normals;
            old.tangents = mesh.tangents;
            var uv = new List<Vector4>();
            for (int channel = 0; channel < 4; channel++)
            {
                mesh.GetUVs(channel, uv);
                if (uv.Count > 0) old.SetUVs(channel, uv);
            }
            old.boneWeights = mesh.boneWeights;
            old.bindposes = mesh.bindposes;
            old.triangles = mesh.triangles;
            Vector3[] a = new Vector3[mesh.vertexCount], b = new Vector3[mesh.vertexCount], c = new Vector3[mesh.vertexCount];
            for (int shape = 0; shape < mesh.blendShapeCount; shape++)
            {
                mesh.GetBlendShapeFrameVertices(shape, 0, a, b, c);
                old.AddBlendShapeFrame(mesh.GetBlendShapeName(shape), mesh.GetBlendShapeFrameWeight(shape, 0), a, b, c);
            }
            old.RecalculateBounds();
            old.name = Path.GetFileNameWithoutExtension(path);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(old);
            AssetDatabase.SaveAssetIfDirty(old);
            return old;
        }
    }
}
