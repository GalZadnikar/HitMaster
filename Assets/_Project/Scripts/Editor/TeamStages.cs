using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Sculpt = DawnOfPlay.HitMaster.EditorTools.ForestStage.Sculpt;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// The arenas for 2v2 (crew battles and the Arena mode). They used to be the duel's arenas pulled wider; now each has two wide courts
    /// with a painted floor, a bank all around, and its trees, palms or rocks set out anew in their own size. The palms, ice hills and
    /// basalt come one by one out of the duel's scenery, the forest grows from code. Change something here and run the menu item again.
    /// At runtime TeamCourt.Lay shows the right one. The floors of sand, ice and lava stone: Tools/draw_team_floors.py.
    /// </summary>
    public static class TeamStages
    {
        const string Art = "Assets/_Project/Art/Breakwater/", Sub = "Teams/", Folder = Art + Sub;
        /// <summary>A court: half its size, its corners, and how far its middle is from the middle of the arena.</summary>
        const float HalfW = 7.8f, HalfH = 6f, Corner = 1.55f, Off = 6.9f;
        const float Water = -.12f;

        [MenuItem("HitMaster/Art/Build the 2v2 stages")]
        public static void Build() => Build(true);

        /// <param name="paint">Also the forest's floors (takes some seconds).</param>
        public static void Build(bool paint)
        {
            var scene = EditorSceneManager.GetActiveScene();
            var team = Object.FindFirstObjectByType<TeamCourt>(FindObjectsInactive.Include);
            if (Application.isPlaying || !team) { Debug.LogWarning("Open the Breakwater scene (not in Play mode) first."); return; }
            if (!AssetDatabase.IsValidFolder(Art + "Teams")) AssetDatabase.CreateFolder(Art.TrimEnd('/'), "Teams");
            if (paint || !File.Exists(Folder + "TeamWildBlue.png"))
            {
                ForestStage.Paint(Sub + "TeamWildBlue", false, HalfW * 2, HalfH * 2);
                ForestStage.Paint(Sub + "TeamWildRed", true, HalfW * 2, HalfH * 2);
            }
            var parent = team.extras.transform;
            var painted = AssetDatabase.LoadAssetAtPath<Material>(Art + "Cabana.mat");

            // ---- the two courts
            var floor = ForestStage.Keep(Sub + "Team Floor", Floor());
            for (int side = 0; side < 2; side++)
            {
                var t = team.courts[side].transform;
                t.localPosition = new Vector3(0, 0, side == 0 ? -Off : Off);
                t.localRotation = Quaternion.Euler(0, side == 0 ? 0 : 180, 0);
                t.localScale = Vector3.one;
                t.GetComponent<MeshFilter>().sharedMesh = floor;
                team.courts[side].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // ---- what stands around them, one per stage in the order of the StageSelector
            var stages = team.stages.stages;
            team.wide = new GameObject[stages.Length];
            team.floors = new Texture2D[stages.Length];
            team.redFloors = new Texture2D[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                var m = new Sculpt(40 + i);
                string title = stages[i].title;
                var old = parent.Find("Wide " + title);
                if (old) Object.DestroyImmediate(old.gameObject);
                if (stages[i].eventOnly) continue;
                var duel = team.scenery[i].GetComponent<MeshFilter>().sharedMesh;
                string blue, red = null;
                if (title == "BREAKWATER") { blue = "TeamSand"; Beach(m, new Things(duel, Keys)); }
                else if (title == "FROSTFALL") { blue = "TeamIce"; Hills(m, new Things(duel, Mounds), true); }
                else if (title == "EMBER RIFT") { blue = "TeamForge"; Hills(m, new Things(duel, Mounds), false); }
                else { blue = "TeamWildBlue"; red = "TeamWildRed"; Forest(m); }
                var go = new GameObject("Wide " + title, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false);
                go.GetComponent<MeshFilter>().sharedMesh = ForestStage.Keep(Sub + "Wide " + title, m.Make(Vector3.one));
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = painted;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (red != null) ForestStage.Fireflies(go.transform, true);
                go.SetActive(false);
                team.wide[i] = go;
                team.floors[i] = Picture(blue);
                team.redFloors[i] = red != null ? Picture(red) : team.floors[i];
                Debug.Log("2v2 stage " + title + ": " + go.GetComponent<MeshFilter>().sharedMesh.vertexCount + " vertices.");
            }
            EditorUtility.SetDirty(team);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
        }

        static Texture2D Picture(string name)
        {
            string path = Folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning("Missing " + path + " (Tools/draw_team_floors.py makes it)."); return null; }
            if (importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize != 1024 || !importer.mipmapEnabled || importer.anisoLevel != 4)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;    // it is seen at a slant
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ the courts

        const float Arc = Corner * Mathf.PI * .5f, Long = 2 * (HalfW - Corner), Short = 2 * (HalfH - Corner);
        const float Around = 2 * Long + 2 * Short + 4 * Arc;

        /// <summary>A point on the rim of a court, 't' metres along it (clockwise seen from above, from the far left corner on). 'away' = out of the court.</summary>
        static Vector3 Rim(float t, out Vector3 away)
        {
            const float w = HalfW - Corner, h = HalfH - Corner;
            t = Mathf.Repeat(t, Around);
            for (int side = 0; ; side++)
            {
                float length = side % 2 == 0 ? Long : Short;
                var turn = Quaternion.Euler(0, 90 * side, 0);
                float half = side % 2 == 0 ? w : h, outwards = side % 2 == 0 ? HalfH : HalfW;
                if (t < length) { away = turn * Vector3.forward; return turn * new Vector3(t - half, 0, outwards); }
                t -= length;
                if (t < Arc || side == 3)
                {
                    away = turn * Quaternion.Euler(0, Mathf.Min(1, t / Arc) * 90, 0) * Vector3.forward;
                    return turn * new Vector3(half, 0, outwards - Corner) + away * Corner;
                }
                t -= Arc;
            }
        }

        /// <summary>Metres from the rim of the nearer court to this place. Below 0 it is on a court.</summary>
        static float Shore(float x, float z)
        {
            var q = new Vector2(Mathf.Abs(x) - (HalfW - Corner), Mathf.Abs(Mathf.Abs(z) - Off) - (HalfH - Corner));
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(0, Mathf.Max(q.x, q.y)) - Corner;
        }

        /// <summary>UV = the place in the picture, UV2.y = the number of the piece of rim, counted around (34 logs, or plates).</summary>
        static Mesh Floor()
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var rim = new List<Vector2>();
            var tris = new List<int>();
            void Add(Vector3 p, float along)
            {
                points.Add(p);
                uv.Add(new Vector2(p.x / (HalfW * 2) + .5f, p.z / (HalfH * 2) + .5f));
                rim.Add(new Vector2(0, along));
            }
            // steps along the rim: the straight sides need no more than their ends, the corners are round
            var at = new List<float>();
            float from = 0;
            for (int side = 0; side < 4; side++)
            {
                at.Add(from);
                from += side % 2 == 0 ? Long : Short;
                for (int i = 0; i < 10; i++) at.Add(from + Arc * i / 10f);
                from += Arc;
            }
            at.Add(Around);
            for (int i = 0; i < at.Count; i++)
            {
                var p = Rim(Mathf.Min(at[i], Around - .0001f), out var away);
                Add(p, at[i] / Around * 34);
                Add(p - away * 1.5f, at[i] / Around * 34);
                if (i == 0) continue;
                int b = i * 2, a = b - 2;
                tris.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
            }
            int middle = points.Count;
            Add(Vector3.zero, 0);
            for (int i = 1; i < at.Count; i++) tris.AddRange(new[] { middle, i * 2 - 1, i * 2 + 1 });
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, rim);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>For both courts: a point 'out' metres outside the rim, 't' metres along it.</summary>
        static Vector3 At(int side, float t, float out_, float y)
        {
            var p = Rim(t, out var away) + away * out_;
            if (side == 1) p = new Vector3(-p.x, 0, -p.z);
            return new Vector3(p.x, y, p.z + (side == 0 ? -Off : Off));
        }

        /// <summary>A strip along the whole rim: 'rows' = how far out, how high, and which colour at each of its edges.</summary>
        static void Strip(Sculpt m, int side, float step, System.Func<int, int, (float, float, Color)> rows, int count)
        {
            int n = Mathf.RoundToInt(Around / step);
            for (int i = 0; i < n; i++)
                for (int k = 0; k + 1 < count; k++)
                {
                    float a = i * Around / n, b = (i + 1) * Around / n;
                    var (o0, y0, c0) = rows(i, k);
                    var (o1, y1, c1) = rows((i + 1) % n, k);
                    var (o2, y2, c2) = rows((i + 1) % n, k + 1);
                    var (o3, y3, c3) = rows(i, k + 1);
                    Vector3 p0 = At(side, a, o0, y0), p1 = At(side, b, o1, y1), p2 = At(side, b, o2, y2), p3 = At(side, a, o3, y3);
                    m.Ready(p0, p1, p2, c0, c1, c2);
                    m.Ready(p0, p2, p3, c0, c2, c3);
                }
        }

        static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        // ------------------------------------------------------------------ single things out of a duel's scenery

        /// <summary>Where a thing stands in the duel's arena, and how far it reaches.</summary>
        struct Spot { public float x, z, r; public Spot(float x, float z, float r) { this.x = x; this.z = z; this.r = r; } }

        /// <summary>The little islands of BREAKWATER: six with a palm, three low ones, two tiny ones, and the big one in the back.</summary>
        static readonly Spot[] Keys =
        {
            new Spot(-3.88f, -12.7f, 1.28f), new Spot(4.12f, -12.5f, 1.39f), new Spot(-5.38f, 1.3f, 1.46f), new Spot(5.22f, 1.5f, 1.19f), new Spot(-7.28f, 7f, 1.39f), new Spot(7.53f, 7f, 1.74f),
            new Spot(5.23f, 12.7f, 2.08f), new Spot(-4.87f, 13f, 2.33f), new Spot(.04f, 18f, 2.78f), new Spot(-1.97f, 15f, 1.72f), new Spot(2.53f, 15.7f, 2.01f), new Spot(-3.99f, -.9f, .64f), new Spot(3.71f, -.5f, .63f),
        };
        /// <summary>FROSTFALL and EMBER RIFT are laid out alike: five big ones in the back, then in pairs: side, the group at the gap, front, splinters, floes.</summary>
        static readonly Spot[] Mounds =
        {
            new Spot(-5.9f, 16f, 2f), new Spot(-2.9f, 15.28f, 2f), new Spot(.1f, 14.16f, 2f), new Spot(3.1f, 14.24f, 2f), new Spot(6.1f, 15.41f, 2f),
            new Spot(-7.7f, 8f, 1.2f), new Spot(7.7f, 8f, 1.2f), new Spot(-4.65f, .08f, 1.9f), new Spot(4.65f, .08f, 1.9f), new Spot(-4.1f, -13.1f, 1.4f), new Spot(4.1f, -13.1f, 1.4f),
            new Spot(-4.55f, 11.83f, 1.1f), new Spot(4.55f, 11.83f, 1.1f), new Spot(-5.45f, 10.3f, .5f), new Spot(5.45f, 10.3f, .5f),
        };

        class Things
        {
            readonly Vector3[] _points;
            readonly Color[] _colors;
            readonly int[] _tris;
            readonly Spot[] _spots;
            /// <summary>For every triangle the thing it belongs to.</summary>
            readonly int[] _of;

            public Things(Mesh from, Spot[] spots)
            {
                _points = from.vertices;
                _colors = from.colors;
                _tris = from.triangles;
                _spots = spots;
                // what hangs together stays together: every piece goes to the thing whose middle is nearest, measured in its own size
                var same = new Dictionary<Vector3Int, int>();
                var id = new int[_points.Length];
                for (int i = 0; i < _points.Length; i++)
                {
                    var key = Vector3Int.RoundToInt(_points[i] * 500f);
                    if (!same.TryGetValue(key, out id[i])) same[key] = id[i] = same.Count;
                }
                var up = new int[same.Count];
                for (int i = 0; i < up.Length; i++) up[i] = i;
                int Root(int a) { while (up[a] != a) a = up[a] = up[up[a]]; return a; }
                for (int i = 0; i < _tris.Length; i += 3)
                {
                    int a = Root(id[_tris[i]]);
                    up[Root(id[_tris[i + 1]])] = a;
                    up[Root(id[_tris[i + 2]])] = a;
                }
                var box = new Dictionary<int, Bounds>();
                for (int i = 0; i < _tris.Length; i++)
                {
                    int root = Root(id[_tris[i]]);
                    var p = _points[_tris[i]];
                    if (!box.TryGetValue(root, out var b)) b = new Bounds(p, Vector3.zero);
                    b.Encapsulate(p);
                    box[root] = b;
                }
                _of = new int[_tris.Length / 3];
                for (int i = 0; i < _of.Length; i++)
                {
                    var c = box[Root(id[_tris[i * 3]])].center;
                    float best = 1.35f;
                    _of[i] = -1;
                    for (int k = 0; k < spots.Length; k++)
                    {
                        float d = new Vector2(c.x - spots[k].x, c.z - spots[k].z).magnitude / spots[k].r;
                        if (d < best) { best = d; _of[i] = k; }
                    }
                }
            }

            /// <summary>One of them once more, somewhere else.</summary>
            public void Put(Sculpt to, int thing, float x, float z, float size = 1, float turn = 0, bool mirror = false)
            {
                var s = _spots[thing];
                var q = Quaternion.Euler(0, turn, 0);
                // it is set down on the water, whatever its size
                Vector3 P(int i) { var p = _points[i]; p = new Vector3((p.x - s.x) * (mirror ? -1 : 1), p.y - Water, p.z - s.z); return new Vector3(x, Water, z) + q * p * size; }
                for (int i = 0; i < _of.Length; i++)
                {
                    if (_of[i] != thing) continue;
                    int a = _tris[i * 3], b = _tris[i * 3 + 1], c = _tris[i * 3 + 2];
                    to.Ready(P(a), P(b), P(c), _colors[a], _colors[b], _colors[c]);
                }
            }
        }

        // ------------------------------------------------------------------ BREAKWATER

        static void Beach(Sculpt m, Things keys)
        {
            // ---- the bank: wet sand under the painted rim (the surf around it is in the water's shader)
            for (int side = 0; side < 2; side++)
            {
                Strip(m, side, .6f, (i, k) => k == 0 ? (-.02f, -.004f, Rgb(128, 73, 50)) : k == 1 ? (.05f, -.07f, Rgb(98, 54, 48)) : (.07f, -.2f, Rgb(98, 54, 48)), 3);
            }
            // ---- behind the far court
            keys.Put(m, 8, -1.6f, 18.2f, 1.04f);
            keys.Put(m, 7, -7.3f, 17.0f, 1f);
            keys.Put(m, 6, 4.6f, 16.7f, 1.05f, -14);
            keys.Put(m, 7, 10.6f, 17.4f, .98f, 24, true);
            keys.Put(m, 6, -12.4f, 16.4f, .95f, 10, true);
            keys.Put(m, 9, 1.5f, 15.0f, .74f, 8);
            keys.Put(m, 9, -4.1f, 15.1f, .62f, 150, true);
            keys.Put(m, 9, 7.9f, 15.0f, .66f, -40);
            keys.Put(m, 11, -9.7f, 14.6f, 1.05f, 60);
            keys.Put(m, 12, 12.2f, 14.7f, 1.1f, -30);
            // ---- beside the far court
            keys.Put(m, 4, -10.6f, 11.4f, 1f, 6);
            keys.Put(m, 5, 10.9f, 10.6f, .92f, -10);
            keys.Put(m, 12, -9.0f, 8.4f, .95f, 90);
            keys.Put(m, 11, 9.1f, 6.8f, 1f, 200);
            keys.Put(m, 3, -10.4f, 5.4f, 1.05f, 12, true);
            keys.Put(m, 1, 10.8f, 3.9f, .96f, 8);
            // ---- at the ends of the channel: the two groups everybody sees
            keys.Put(m, 2, -10.0f, .2f, 1.02f);
            keys.Put(m, 11, -8.45f, -.05f, .92f, 30);
            keys.Put(m, 3, 10.1f, -1.1f, 1.08f);
            keys.Put(m, 12, 8.6f, .1f, 1f, -50);
            // ---- beside the near court
            keys.Put(m, 12, -9.0f, -4.6f, .9f, 140);
            keys.Put(m, 4, -10.7f, -7.4f, 1f, -8);
            keys.Put(m, 11, 9.1f, -5.6f, .9f, 10);
            keys.Put(m, 5, 11.2f, -8.6f, .86f, 6);
            // ---- in front, low
            keys.Put(m, 9, -6.2f, -14.9f, .7f, 20);
            keys.Put(m, 12, -2.4f, -14.3f, .9f);
            keys.Put(m, 11, 3.1f, -14.5f, 1f, 70);
            keys.Put(m, 9, 7.2f, -15.0f, .72f, -30, true);
        }

        // ------------------------------------------------------------------ FROSTFALL and EMBER RIFT

        static void Hills(Sculpt m, Things from, bool ice)
        {
            // ---- the bank: a dark wall, and on the water a shelf of thin ice or a glowing seam. It frays out
            Color wall = ice ? Rgb(36, 97, 163) : Rgb(71, 23, 59), near = ice ? Rgb(173, 250, 255) : Rgb(255, 199, 61), far = ice ? Rgb(43, 181, 227) : Rgb(255, 79, 18);
            for (int side = 0; side < 2; side++)
            {
                float seed = side * 31.7f;
                Strip(m, side, .42f, (i, k) =>
                {
                    float fray = .50f + .15f * Mathf.Sin(i * 1.93f + seed) + .09f * Mathf.Sin(i * .71f + seed * 2);
                    return k == 0 ? (-.02f, -.004f, wall) : k == 1 ? (.04f, -.075f, wall) : k == 2 ? (.045f, -.076f, near) : (fray, -.10f, far);
                }, 4);
                // blocks that broke off, or cooled down on the seam
                for (int i = 0; i < 26; i++)
                {
                    float t = (i + m.Range(.1f, .9f)) * Around / 26, size = m.Range(.10f, .24f);
                    var at = At(side, t, m.Range(.22f, .62f), Water);
                    if (Mathf.Abs(at.z) < 1.1f && i % 3 != 0) continue;     // the channel between the courts stays clear
                    if (ice) m.Blob(at, new Vector3(size * 1.35f, size * .62f, size), .24f, Rgb(236, 252, 255), Rgb(96, 180, 226), -.35f);
                    else m.Blob(at, new Vector3(size * 1.3f, size * .7f, size), .30f, Rgb(108, 84, 116), Rgb(214, 74, 34), -.35f);
                }
            }
            // ---- behind the far court
            from.Put(m, 0, -13.0f, 17.3f, 1f, 0);
            from.Put(m, 1, -9.7f, 16.6f, 1.02f, 0);
            from.Put(m, 3, -6.5f, 15.9f, .98f, 0);
            from.Put(m, 4, -3.4f, 17.2f, 1.06f, 0);
            from.Put(m, 2, -.3f, 16.0f, 1.04f, 0);
            from.Put(m, 1, 2.9f, 17.2f, 1f, 0, true);
            from.Put(m, 3, 6.0f, 16.0f, 1f, 0, true);
            from.Put(m, 0, 9.3f, 16.9f, .98f, 0, true);
            from.Put(m, 4, 12.7f, 16.6f, 1f, 0, true);
            from.Put(m, 11, -8.3f, 14.4f, .95f, 0);
            from.Put(m, 12, 7.9f, 14.5f, 1f, 0);
            from.Put(m, 12, -2.0f, 14.3f, .62f, 40);
            from.Put(m, 11, 3.9f, 14.3f, .58f, -30);
            // ---- beside the courts
            from.Put(m, 5, -10.7f, 12.2f, 1.05f);
            from.Put(m, 6, 10.9f, 11.3f, 1f);
            from.Put(m, 11, -9.4f, 8.6f, .85f, 20);
            from.Put(m, 5, -11.0f, 6.0f, 1.12f, 25);
            from.Put(m, 12, 9.5f, 7.4f, .9f, -20);
            from.Put(m, 6, 11.0f, 5.0f, 1.08f, -20);
            from.Put(m, 7, -10.2f, .1f, 1.06f);
            from.Put(m, 8, 10.2f, .1f, 1.06f);
            from.Put(m, 12, -9.2f, -4.3f, .75f, 50);
            from.Put(m, 5, -10.8f, -7.0f, 1f, -15);
            from.Put(m, 11, 9.3f, -4.9f, .8f, -50);
            from.Put(m, 6, 10.9f, -8.0f, 1.04f, 15);
            // ---- floes in the channel and along the sides, low enough to see every shot over them
            float[,] floes = { { -6.6f, .15f, .95f }, { -5.3f, -.25f, .7f }, { -2.7f, .22f, .62f }, { .4f, -.12f, .8f }, { 1.7f, .28f, .5f }, { 4.4f, -.2f, .75f }, { 6.5f, .1f, 1f }, { 7.9f, -.3f, .7f }, { -8.2f, -.3f, .8f },
                               { -8.9f, 3.2f, 1.1f }, { -9.6f, 2.5f, .7f }, { 9.0f, 2.9f, 1.05f }, { 8.8f, 9.9f, .9f }, { -8.8f, 10.9f, .8f }, { -8.9f, -8.9f, 1f }, { 9.0f, -10.3f, 1f }, { -5.8f, 14.0f, .9f }, { .9f, 14.0f, .8f }, { 5.9f, 14.1f, .7f } };
            for (int i = 0; i < floes.GetLength(0); i++) from.Put(m, 13 + i % 2, floes[i, 0], floes[i, 1], floes[i, 2], i * 47);
            // ---- in front, low
            from.Put(m, 11, -5.0f, -14.6f, .7f);
            from.Put(m, 12, 5.4f, -14.7f, .7f);
            from.Put(m, 9, -9.4f, -14.6f, 1f);
            from.Put(m, 10, 9.4f, -14.6f, 1f);
        }

        // ------------------------------------------------------------------ WILDWOOD

        static void Forest(Sculpt m)
        {
            Vector3 Here(float x, float z) => new Vector3(x, Water, z);

            // ---- the bank under the logs, roots that reach into the brook, and moss
            for (int side = 0; side < 2; side++)
            {
                float seed = side * 17.3f;
                Strip(m, side, .5f, (i, k) =>
                {
                    float o = .16f + .10f * Mathf.Sin(i * 1.9f + seed) + .07f * Mathf.Sin(i * .7f + seed);
                    return k == 0 ? (-.02f, -.02f, Rgb(92, 62, 46)) : k == 1 ? (o, -.10f, Rgb(74, 50, 42)) : (o + .06f, -.3f, Rgb(50, 38, 38));
                }, 3);
                for (int i = 0; i < 23; i++)
                {
                    float t = (i + m.Range(-.3f, .3f)) * Around / 23, reach = m.Range(.32f, .60f), bend = m.Range(.36f, .8f) * (i % 2 == 0 ? 1 : -1), fat = m.Range(.17f, .24f);
                    if (Mathf.Abs(At(side, t, 0, 0).z) < 1.2f) reach *= .7f;       // there is less room in the channel
                    m.Tube(new[] { At(side, t, -.04f, -.20f), At(side, t + bend * .15f, .16f, -.17f), At(side, t + bend * .6f, .2f + reach * .55f, -.23f), At(side, t + bend * 1.3f, .2f + reach, -.30f), At(side, t + bend * 1.9f, .2f + reach * 1.05f, -.40f) },
                        new[] { fat, fat * 1.05f, fat * .8f, fat * .5f, fat * .18f }, 7, Rgb(124, 84, 58), Rgb(86, 60, 50));
                }
                for (int i = 0; i < 30; i++) m.Tuft(At(side, m.Range(0, Around), .1f, -.10f), m.Range(.16f, .3f), 5, Rgb(86, 158, 82), Rgb(142, 196, 92));
            }

            // ---- the wall of trees in the back, low things in front of it
            for (int i = 0; i < 10; i++) m.Pine(Here(-13.4f + i * 2.95f + m.Range(-.3f, .3f), 19.4f + (i % 2) * .9f), m.Range(5.6f, 6.6f), i % 3);
            float[,] pines = { { -12.4f, 16.9f, 4.9f }, { -9.6f, 17.3f, 5.3f }, { -5.0f, 17.2f, 5.0f }, { -1.9f, 16.6f, 4.4f }, { 1.4f, 17.4f, 5.2f }, { 6.1f, 17.0f, 4.8f }, { 9.1f, 17.4f, 5.4f }, { 12.6f, 16.8f, 5.0f },
                               { -10.9f, 13.4f, 4.0f }, { 11.0f, 12.9f, 4.1f }, { -11.1f, 9.1f, 3.8f }, { 11.3f, 8.4f, 3.7f }, { -11.4f, 4.9f, 3.6f }, { 11.0f, 4.1f, 3.4f }, { -11.0f, -3.6f, 3.3f }, { 11.5f, -3.9f, 3.5f }, { -11.3f, -8.2f, 3.4f }, { 11.1f, -8.9f, 3.3f } };
            for (int i = 0; i < pines.GetLength(0); i++) m.Pine(Here(pines[i, 0], pines[i, 1]), pines[i, 2], (i + 1) % 3);
            m.Oak(Here(-7.2f, 16.2f), 3.9f, Rgb(92, 172, 76), Rgb(52, 126, 78));
            m.Oak(Here(3.9f, 16.0f), 3.6f, Rgb(232, 158, 62), Rgb(188, 92, 52));
            m.Oak(Here(10.9f, 15.0f), 3.2f, Rgb(98, 178, 78), Rgb(54, 130, 80));
            m.Mushroom(Here(-3.4f, 15.0f), 1.9f, 1.08f, Rgb(226, 62, 58));
            m.Mushroom(Here(-2.2f, 14.6f), 1.0f, .58f, Rgb(232, 84, 66));
            m.Mushroom(Here(7.6f, 14.9f), 1.6f, .92f, Rgb(226, 62, 58));
            m.Mushroom(Here(6.6f, 14.5f), .85f, .5f, Rgb(238, 120, 60));
            m.Mushroom(Here(-9.7f, 14.6f), 1.2f, .7f, Rgb(238, 120, 60));
            foreach (var rock in new[] { new Vector3(.4f, 14.7f, .95f), new Vector3(-5.6f, 14.7f, .8f), new Vector3(4.9f, 14.6f, .7f), new Vector3(9.4f, 14.4f, .85f), new Vector3(-12.2f, 14.6f, .9f) })
                m.Rock(Here(rock.x, rock.y), new Vector3(rock.z, rock.z * .8f, rock.z * .8f));
            foreach (float x in new[] { -11.0f, -8.4f, -6.6f, -4.4f, -1.0f, 1.6f, 3.4f, 5.9f, 8.6f, 10.4f, 12.0f }) m.Fern(Here(x, 14.5f + m.Range(-.2f, .3f)), m.Range(.8f, 1.15f));

            // ---- beside the courts, on the banks of the brook
            foreach (int s in new[] { -1, 1 })
            {
                float wob = s < 0 ? 0 : .8f;
                m.Fern(Here(s * 9.5f, 11.3f - wob), 1.0f);
                m.Rock(Here(s * 9.8f, 10.1f - wob), new Vector3(.62f, .5f, .56f));
                m.Mushroom(Here(s * 9.7f, 7.4f - wob), .9f, .55f, s < 0 ? Rgb(232, 84, 66) : Rgb(226, 62, 58));
                m.Fern(Here(s * 9.6f, 5.9f + wob), .95f);
                m.Fern(Here(s * 9.7f, 3.4f - wob), .85f);
                m.Glow(Here(s * 9.5f, 4.6f), 4);
                m.Fern(Here(s * 9.5f, -2.6f - wob), .9f);
                m.Rock(Here(s * 9.7f, -4.6f + wob), new Vector3(.7f, .56f, .6f));
                m.Mushroom(Here(s * 9.8f, -6.1f - wob), 1.0f, .6f, s < 0 ? Rgb(226, 62, 58) : Rgb(238, 120, 60));
                m.Fern(Here(s * 9.5f, -7.6f), 1.05f);
                m.Glow(Here(s * 9.4f, -5.4f), 3);
                m.Fern(Here(s * 9.6f, -10.6f + wob), 1.1f);
                m.Rock(Here(s * 9.9f, -11.9f), new Vector3(.85f, .7f, .75f));
                // in front, low: they frame the picture without hiding anybody
                m.Fern(Here(s * 7.3f, -14.5f), 1.2f);
                m.Fern(Here(s * 5.0f, -14.8f), 1.05f);
                m.Mushroom(Here(s * 6.2f, -15.0f), 1.0f, .6f, Rgb(226, 62, 58));
                m.Rock(Here(s * 3.4f, -14.9f), new Vector3(.8f, .6f, .7f));
            }

            // ---- where the channel between the courts comes out: the two groups everybody sees
            m.Mushroom(Here(-9.9f, .9f), 2.4f, 1.3f, Rgb(226, 62, 58));
            m.Mushroom(Here(-9.0f, -.35f), 1.15f, .68f, Rgb(232, 84, 66));
            m.Mushroom(Here(-10.6f, -1.2f), 1.0f, .6f, Rgb(238, 120, 60));
            m.Oak(Here(-11.9f, 1.7f), 3.1f, Rgb(98, 178, 78), Rgb(54, 130, 80));
            m.Fern(Here(-9.3f, 1.9f), .85f);
            m.Glow(Here(-9.1f, .45f), 4);
            m.Log(new Vector3(8.7f, Water + .40f, -.5f), new Vector3(12.8f, Water + .5f, .9f), .46f);
            m.Glow(new Vector3(9.9f, Water + .86f, -.1f), 3);
            m.Rock(Here(9.0f, .75f), new Vector3(.6f, .5f, .56f));
            m.Fern(Here(9.9f, 1.4f), .95f);
            m.Fern(Here(9.8f, -1.6f), .85f);
            m.Mushroom(Here(10.9f, 1.9f), 1.3f, .75f, Rgb(238, 120, 60));

            // ---- lily pads and stones in the channel: flat, so every shot is seen over them
            float[,] pads = { { -7.0f, .18f, .42f }, { -6.2f, -.28f, .28f }, { -4.6f, .25f, .33f }, { -3.9f, -.1f, .24f }, { -1.7f, -.22f, .38f }, { -.9f, .24f, .26f }, { 1.9f, .2f, .36f }, { 2.7f, -.26f, .27f }, { 4.4f, -.12f, .40f }, { 5.3f, .28f, .26f }, { 7.1f, -.2f, .36f } };
            for (int i = 0; i < pads.GetLength(0); i++) m.Lily(new Vector3(pads[i, 0], Water + .02f, pads[i, 1]), pads[i, 2], i % 3 == 0);
            foreach (var stone in new[] { new Vector3(.5f, -.1f, .26f), new Vector3(-5.4f, -.05f, .2f), new Vector3(3.5f, .2f, .22f), new Vector3(6.2f, .05f, .24f), new Vector3(-2.8f, .3f, .17f) })
                m.Rock(new Vector3(stone.x, Water - .04f, stone.y), new Vector3(stone.z, stone.z * .5f, stone.z * .8f));

            // ---- grass and flowers on the banks, never in the open water
            for (int i = 0, grown = 0; i < 900 && grown < 120; i++)
            {
                float x = m.Range(-12.4f, 12.4f), z = m.Range(-14.6f, 15.6f), shore = Shore(x, z);
                if (shore < 1.45f || shore > 4.2f) continue;
                grown++;
                if (grown % 3 == 0) m.Flower(Here(x, z), m.Pick(Rgb(255, 128, 172), Rgb(255, 214, 88), Rgb(246, 244, 236)));
                else m.Tuft(Here(x, z), m.Range(.25f, .45f), 6, Rgb(58, 128, 78), Rgb(128, 190, 88));
            }
        }
    }
}
