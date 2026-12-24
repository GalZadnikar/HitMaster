using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Builds the event arena (STARLOOP) from code: two platforms that float in space, a warp gate behind each of them, and
    /// asteroids, a satellite and a little rocket around them. What the gates do is in Arena, Projectile and WarpCourt.
    /// It is the last stage of the StageSelector and marked as an event, so RANDOM and the arrows never pick it.
    /// Change something here and run the menu item again.
    /// </summary>
    public static class WarpStage
    {
        const string Folder = "Assets/_Project/Art/Breakwater/", Title = "STARLOOP";
        /// <summary>Middle of a platform, the cut at its back and the gate, measured from that middle.</summary>
        const float Spawn = 6.9f, Cut = 3.75f, GateBack = 3.3f, GateHalf = 5.1f, GateHeight = 2.5f;
        const float Drop = 6f;

        [MenuItem("HitMaster/Art/Build the warp arena (event)")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var selector = Object.FindFirstObjectByType<StageSelector>(FindObjectsInactive.Include);
            if (Application.isPlaying || !selector) { Debug.LogWarning("Open the Breakwater scene (not in Play mode) first."); return; }
            var arena = selector.GetComponent<Arena>();

            var blue = Material("WarpBlue", "HitMaster/Warp Court");
            var red = Material("WarpRed", "HitMaster/Warp Court");
            blue.SetColor("_Rail", new Color(.10f, .60f, 1f));
            red.SetColor("_Rail", new Color(1f, .27f, .24f));
            blue.SetColor("_Floor", Rgb(72, 88, 142));
            blue.SetColor("_Plate", Rgb(88, 106, 164));
            red.SetColor("_Floor", Rgb(92, 78, 136));
            red.SetColor("_Plate", Rgb(112, 94, 158));
            foreach (var floor in new[] { blue, red })
            {
                floor.SetColor("_Gate", new Color(.80f, .40f, 1f));
                floor.SetFloat("_Back", Cut);
            }
            var space = Material("Warp Space", "HitMaster/Warp Space");
            space.SetTexture("_Noise", Noise());
            var curtain = Material("Warp Gate", "HitMaster/Warp Gate");
            curtain.SetFloat("_Half", GateHalf);
            curtain.SetFloat("_Height", GateHeight);
            var lane = Material("Warp Lane", "HitMaster/Warp Lane");
            var painted = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Cabana.mat");

            var court = Keep("Warp Court", CourtMesh());
            var gate = Keep("Warp Gate", GateMesh());
            var strip = Keep("Warp Strip", StripMesh());
            var parts = new List<GameObject>();
            var courts = new Renderer[2];
            var root = Part(arena.transform, "Warp Station", Keep("Warp Station", StationMesh()), painted);
            foreach (bool mine in new[] { true, false })
            {
                var island = mine ? arena.playerIsland : arena.enemyIsland;
                var turn = Quaternion.Euler(0, mine ? 0 : 180, 0);    // the back of each platform is away from the middle
                var floor = Part(island, "Warp Court", court, mine ? blue : red);
                var hull = Part(island, "Warp Hull", Keep(mine ? "Warp Hull Blue" : "Warp Hull Red", HullMesh(mine)), painted);
                floor.transform.localRotation = hull.transform.localRotation = turn;
                courts[mine ? 0 : 1] = floor.GetComponent<Renderer>();
                parts.Add(floor);
                parts.Add(hull);
            }
            parts.Add(root);

            var show = root.GetComponent<WarpCourt>();
            if (!show) show = root.AddComponent<WarpCourt>();
            show.courts = courts;
            show.laneMaterial = lane;
            show.laneMesh = strip;
            for (int side = 0; side < 2; side++)
            {
                var go = Part(root.transform, side == 0 ? "Gate Blue" : "Gate Red", gate, curtain);
                go.transform.localPosition = new Vector3(0, 0, (side == 0 ? -1 : 1) * (Spawn + GateBack));
                go.GetComponent<Renderer>().receiveShadows = false;
                show.gates[side] = go.GetComponent<Renderer>();
            }
            Floaters(root.transform, painted);
            Dust(root.transform);

            var list = new List<StageSelector.Stage>(selector.stages);
            var stage = list.Find(s => s.title == Title);
            if (stage == null) list.Add(stage = new StageSelector.Stage { title = Title });
            stage.shape = CourtShape.Octagon;
            stage.surface = space;
            stage.scenery = parts.ToArray();
            stage.preview = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "StageCards/" + Title + ".png");
            stage.eventOnly = true;
            stage.gate = Spawn + GateBack;
            stage.gateHalf = GateHalf;
            stage.drop = Drop;
            selector.stages = list.ToArray();
            var bed = arena.transform.Find("Seabed");
            selector.seabed = bed ? bed.gameObject : null;
            if (bed) bed.GetComponent<Renderer>().enabled = false; // the water hides all of it: nothing to draw
            foreach (var part in parts) part.SetActive(false);

            var team = Object.FindFirstObjectByType<TeamCourt>(FindObjectsInactive.Include);
            if (team)
            {
                // one entry per stage in the same order; a 2v2 never comes here
                var scenery = new List<Transform>(team.scenery);
                while (scenery.Count < selector.stages.Length) scenery.Add(null);
                scenery[list.IndexOf(stage)] = root.transform;
                team.scenery = scenery.ToArray();
                EditorUtility.SetDirty(team);
            }
            EditorUtility.SetDirty(show);
            EditorUtility.SetDirty(selector);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Warp arena built.");
        }

        // ------------------------------------------------------------------ helpers

        static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        internal static Material Material(string name, string shader)
        {
            string path = Folder + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(Shader.Find(shader)), path);
            mat.shader = Shader.Find(shader);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// The nebula's random greys. The shader used to work out four of them for every pixel and layer; now it looks them up, which a
        /// phone does many times faster. They are the same numbers (cell -48 to 79), so the nebula looks as before.
        /// </summary>
        static Texture2D Noise()
        {
            const string path = Folder + "WarpNoise.png";
            if (!System.IO.File.Exists(path))
            {
                var paint = new Material(ShaderUtil.CreateShaderAsset(@"Shader ""Hidden/Warp Noise"" { SubShader { Pass { ZTest Always ZWrite Off Cull Off HLSLPROGRAM
#pragma vertex vert_img
#pragma fragment frag
#include ""UnityCG.cginc""
float Hash(float2 p) { p = frac(p*float2(123.34,456.21)); p += dot(p,p+45.32); return frac(p.x*p.y); }
float4 frag(v2f_img i) : SV_Target { float2 cell = floor(i.uv*128); cell -= 128*step(80,cell); return float4(Hash(cell).xxx,1); }
ENDHLSL } } }", true));
                var target = RenderTexture.GetTemporary(128, 128, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(Texture2D.whiteTexture, target, paint);
                RenderTexture.active = target;
                var made = new Texture2D(128, 128, TextureFormat.RGB24, false, true);
                made.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(target);
                System.IO.File.WriteAllBytes(path, made.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            var import = (TextureImporter)AssetImporter.GetAtPath(path);
            if (import.sRGBTexture || import.mipmapEnabled || import.wrapMode != TextureWrapMode.Repeat)
            {
                import.sRGBTexture = false;
                import.mipmapEnabled = false;
                import.wrapMode = TextureWrapMode.Repeat;
                import.filterMode = FilterMode.Bilinear;
                var set = import.GetDefaultPlatformTextureSettings();
                set.format = TextureImporterFormat.R8;
                import.SetPlatformTextureSettings(set);
                import.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Saves the mesh under its name; an existing one is overwritten so references stay.</summary>
        internal static Mesh Keep(string name, Mesh made)
        {
            string path = Folder + name + ".asset";
            made.name = name;
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old) { AssetDatabase.CreateAsset(made, path); return made; }
            old.Clear();
            old.indexFormat = made.indexFormat;
            old.vertices = made.vertices;
            if (made.colors.Length > 0) old.colors = made.colors;
            if (made.uv.Length > 0) old.uv = made.uv;
            old.triangles = made.triangles;
            old.RecalculateNormals();
            old.RecalculateBounds();
            Object.DestroyImmediate(made);
            EditorUtility.SetDirty(old);
            return old;
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var old = parent.Find(name);
            var go = old ? old.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.SetActive(true);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------------ platforms (front = +z, gate = -z)

        /// <summary>The octagon of Arena with its back cut off, clockwise from the front.</summary>
        static Vector2[] Outline()
        {
            const float h = 2.4853f;            // half an edge of an octagon that is 12 across
            float c = 6f + h - Cut;             // where the cut meets the slanted edges
            return new[] { new Vector2(-h, 6), new Vector2(h, 6), new Vector2(6, h), new Vector2(6, -h), new Vector2(c, -Cut), new Vector2(-c, -Cut), new Vector2(-6, -h), new Vector2(-6, h) };
        }

        static Mesh CourtMesh()
        {
            var points = new List<Vector3> { new Vector3(0, 1, 0) };
            foreach (var p in Outline()) points.Add(new Vector3(p.x / 12f, 1, p.y / 12f));
            var tris = new List<int>();
            for (int i = 0; i < 8; i++) tris.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % 8 });
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>What holds a platform up: a bevelled rim, a band of lights, and a hull that gets narrower below.</summary>
        static Mesh HullMesh(bool blue)
        {
            var m = new ForestStage.Sculpt(3);
            var rim = Outline();
            var middle = new Vector2(0, .7f);
            // outwards from the rim in metres (negative = a share of the way to the middle), and height under the floor
            Vector3 P(int i, float grow, float shrink, float y)
            {
                var p = rim[i % 8];
                var away = (p - middle).normalized;
                p = Vector2.Lerp(p + away * grow, middle, shrink);
                return new Vector3(p.x, y + .5f, p.y);
            }
            Color dark = Rgb(40, 40, 78), steel = Rgb(76, 80, 130), light = Rgb(112, 118, 176), deep = Rgb(24, 20, 54);
            Color lamp = blue ? Rgb(110, 214, 255) : Rgb(255, 138, 120), violet = Rgb(226, 130, 255);
            for (int i = 0; i < 8; i++)
            {
                bool back = i == 4;
                var inside = new Vector3(0, -1, 0);
                m.Quad(P(i, 0, 0, -.005f), P(i + 1, 0, 0, -.005f), P(i + 1, .16f, 0, -.12f), P(i, .16f, 0, -.12f), light, inside);
                m.Quad(P(i, .16f, 0, -.12f), P(i + 1, .16f, 0, -.12f), P(i + 1, .16f, 0, -.42f), P(i, .16f, 0, -.42f), steel, inside);
                m.Quad(P(i, .16f, 0, -.42f), P(i + 1, .16f, 0, -.42f), P(i + 1, 0, .05f, -.60f), P(i, 0, .05f, -.60f), dark, inside);
                // the hull: panels in two tones
                const int panels = 5;
                for (int k = 0; k < panels; k++)
                {
                    float a = k / (float)panels, b = (k + 1) / (float)panels;
                    Vector3 L(float t, float s, float y) => Vector3.Lerp(P(i, 0, s, y), P(i + 1, 0, s, y), t);
                    m.Quad(L(a, .05f, -.60f), L(b, .05f, -.60f), L(b, .20f, -1.35f), L(a, .20f, -1.35f), (k + i) % 2 == 0 ? Rgb(58, 58, 106) : Rgb(48, 47, 92), inside);
                    m.Quad(L(a, .20f, -1.35f), L(b, .20f, -1.35f), L(b, .52f, -2.1f), L(a, .52f, -2.1f), (k + i) % 2 == 0 ? Rgb(34, 31, 70) : deep, inside);
                }
                // a row of lamps in the band
                float length = (rim[i] - rim[(i + 1) % 8]).magnitude;
                int lamps = Mathf.Max(2, Mathf.RoundToInt(length / 1.05f));
                for (int k = 0; k < lamps; k++)
                {
                    float at = (k + .5f) / lamps, half = .24f / length;
                    Vector3 L(float t, float y) => Vector3.Lerp(P(i, .175f, 0, y), P(i + 1, .175f, 0, y), t);
                    Glow(m, L(at - half, -.21f), L(at + half, -.21f), L(at + half, -.33f), L(at - half, -.33f), back ? violet : lamp);
                }
            }
            return m.Make(new Vector3(1 / 12f, 2f, 1 / 12f));   // from metres to the island's own scale (12 x .5 x 12)
        }

        /// <summary>A face that shines: full colour whatever its direction (the Sculpt paints light on everything).</summary>
        static void Glow(ForestStage.Sculpt m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            m.Bright = true;
            m.Quad(a, b, c, d, color, new Vector3(0, -1, 0));
            m.Bright = false;
        }

        static Mesh GateMesh()
        {
            var mesh = new Mesh();
            mesh.SetVertices(new[] { new Vector3(-GateHalf, 0, 0), new Vector3(-GateHalf, GateHeight, 0), new Vector3(GateHalf, GateHeight, 0), new Vector3(GateHalf, 0, 0) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh StripMesh()
        {
            var mesh = new Mesh();
            mesh.SetVertices(new[] { new Vector3(-.5f, 0, 0), new Vector3(-.5f, 0, 1), new Vector3(.5f, 0, 1), new Vector3(.5f, 0, 0) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ what stands and floats around them (metres)

        internal static void Prism(ForestStage.Sculpt m, Vector3 foot, Vector3 top, float r0, float r1, int sides, Color low, Color high, bool lid = true, float turn = .3927f)
        {
            Vector3 Ring(Vector3 c, float r, int i) { float a = turn + i * Mathf.PI * 2 / sides; return c + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(foot, r0, i), b = Ring(foot, r0, i + 1), c = Ring(top, r1, i + 1), d = Ring(top, r1, i), inside = (foot + top) * .5f;
                m.Tri(a, b, c, low, low, high, inside);
                m.Tri(a, c, d, low, high, high, inside);
                if (lid) m.Tri(Ring(top, r1, i), Ring(top, r1, i + 1), top, high, inside);
            }
        }

        static void Crystal(ForestStage.Sculpt m, Vector3 foot, Vector3 way, float height, float r, Color low, Color high)
        {
            var shoulder = foot + way * height * .68f;
            Prism(m, foot, shoulder, r * .8f, r, 5, low, Color.Lerp(low, high, .7f), false);
            var tip = foot + way * height;
            for (int i = 0; i < 5; i++)
            {
                Vector3 Ring(int k) { float a = .3927f + k * Mathf.PI * 2 / 5; return shoulder + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); }
                m.Tri(Ring(i), Ring(i + 1), tip, Color.Lerp(low, high, .7f), Color.Lerp(low, high, .7f), Color.Lerp(high, Color.white, .45f), shoulder);
            }
        }

        static readonly Color RockHigh = Rgb(132, 108, 176), RockLow = Rgb(56, 42, 104);

        static void Asteroid(ForestStage.Sculpt m, Vector3 at, Vector3 size, bool crystals)
        {
            m.Blob(at, size, .30f, RockHigh, RockLow);
            if (!crystals) return;
            for (int i = 0; i < 3; i++)
            {
                var way = new Vector3((i - 1) * .42f + m.Range(-.1f, .1f), 1, m.Range(-.32f, .1f)).normalized;
                bool pink = i == 1;
                Crystal(m, at + Vector3.Scale(way, size) * .72f, way, size.y * m.Range(1.05f, 1.45f) * (i == 1 ? 1.25f : .9f), size.x * .19f,
                        pink ? Rgb(176, 52, 214) : Rgb(28, 128, 206), pink ? Rgb(255, 128, 240) : Rgb(120, 240, 255));
            }
        }

        static Mesh StationMesh()
        {
            var m = new ForestStage.Sculpt(21);
            Color steel = Rgb(96, 102, 158), light = Rgb(150, 158, 214), dark = Rgb(46, 44, 90), violet = Rgb(240, 150, 255), hot = Rgb(255, 196, 252);
            foreach (int end in new[] { -1, 1 })
            {
                float z = end * (Spawn + GateBack);
                // ---- the threshold the curtain rises from
                for (int k = -6; k < 6; k++)
                {
                    float x0 = k * .87f + .02f, x1 = (k + 1) * .87f - .02f;
                    Vector3 At(float x, float y, float dz) => new Vector3(x, y, z + end * dz);
                    m.Quad(At(x0, .10f, .02f), At(x1, .10f, .02f), At(x1, .10f, .32f), At(x0, .10f, .32f), k % 2 == 0 ? steel : light, new Vector3(0, -9, z));
                    m.Quad(At(x0, .10f, .02f), At(x1, .10f, .02f), At(x1, 0, -.05f), At(x0, 0, -.05f), dark, new Vector3(0, .05f, z + end * .2f));
                    m.Quad(At(x0, .10f, .32f), At(x1, .10f, .32f), At(x1, -.5f, .42f), At(x0, -.5f, .42f), dark, new Vector3(0, .05f, z));
                    Glow(m, At(x0 + .12f, .108f, .10f), At(x1 - .12f, .108f, .10f), At(x1 - .12f, .108f, .19f), At(x0 + .12f, .108f, .19f), violet);
                }
                // ---- a pillar at each side, leaning over the gate, with a lamp on top
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (GateHalf + .36f);
                    var foot = new Vector3(x, -.7f, z + end * .12f);
                    Prism(m, foot, new Vector3(x, .34f, z + end * .12f), .62f, .58f, 8, dark, steel);
                    Prism(m, new Vector3(x, .34f, z + end * .12f), new Vector3(x - side * .10f, 2.2f, z + end * .12f), .36f, .28f, 6, steel, light);
                    for (int k = 0; k < 3; k++)
                        Prism(m, new Vector3(x - side * (.02f + k * .03f), .75f + k * .5f, z + end * .12f), new Vector3(x - side * (.03f + k * .03f), .87f + k * .5f, z + end * .12f), .42f - k * .03f, .42f - k * .03f, 6, violet, hot);
                    Prism(m, new Vector3(x - side * .10f, 2.2f, z + end * .12f), new Vector3(x - side * .20f, 2.5f, z + end * .12f), .46f, .34f, 6, dark, steel);
                    Crystal(m, new Vector3(x - side * .2f, 2.45f, z + end * .12f), new Vector3(-side * .18f, 1, 0).normalized, .85f, .24f, Rgb(196, 70, 236), hot);
                }
            }

            // ---- two struts join the platforms over the gap: they belong together
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 1.55f;
                m.Tube(new[] { new Vector3(x, -.34f, -1.1f), new Vector3(x, -.42f, 0), new Vector3(x, -.34f, 1.1f) }, new[] { .16f, .13f, .16f }, 6, steel, steel);
                Prism(m, new Vector3(x, -.62f, 0), new Vector3(x, -.20f, 0), .30f, .30f, 8, dark, light);
            }

            // ---- rocks behind the far gate, small and low: the health bars are above them
            Asteroid(m, new Vector3(-3.6f, -1.9f, 15.2f), new Vector3(1.5f, 1.1f, 1.2f), true);
            Asteroid(m, new Vector3(-1.2f, -2.6f, 17.4f), new Vector3(1.0f, .8f, .9f), false);
            Asteroid(m, new Vector3(2.3f, -2.4f, 16.2f), new Vector3(1.2f, .9f, 1.0f), false);
            Asteroid(m, new Vector3(9.6f, -2.2f, 11.2f), new Vector3(1.3f, 1.1f, 1.1f), true);
            Asteroid(m, new Vector3(-10.4f, -2.6f, 8.6f), new Vector3(1.5f, 1.2f, 1.2f), false);
            Asteroid(m, new Vector3(10.6f, -3.0f, 3.4f), new Vector3(1.7f, 1.3f, 1.4f), false);
            // ---- in front, at the lower corners
            Asteroid(m, new Vector3(-6.2f, -2.4f, -12.4f), new Vector3(1.2f, .9f, 1.0f), true);
            Asteroid(m, new Vector3(6.6f, -2.8f, -12.9f), new Vector3(1.4f, 1.0f, 1.1f), false);
            Asteroid(m, new Vector3(3.2f, -3.6f, -13.6f), new Vector3(.8f, .6f, .7f), false);
            return m.Make(Vector3.one);
        }

        /// <summary>The things that move a little, each an object of its own.</summary>
        static void Floaters(Transform root, Material painted)
        {
            var old = root.Find("Floaters");
            if (old) Object.DestroyImmediate(old.gameObject);
            var home = new GameObject("Floaters").transform;
            home.SetParent(root, false);
            void Float(string name, Mesh mesh, Vector3 at, float scale, float seconds, float phase)
            {
                var go = Part(home, name, Keep("Warp " + name, mesh), painted);
                go.transform.localPosition = at;
                go.transform.localScale = Vector3.one * scale;
                var drift = go.AddComponent<SlowDrift>();
                drift.seconds = seconds;
                drift.phase = phase;
            }

            var left = new ForestStage.Sculpt(8);
            Asteroid(left, Vector3.zero, new Vector3(1.05f, .8f, .85f), true);
            Asteroid(left, new Vector3(1.35f, -.45f, -.5f), new Vector3(.42f, .34f, .36f), false);
            Asteroid(left, new Vector3(-1.1f, -.7f, .7f), new Vector3(.5f, .4f, .45f), false);
            Float("Rocks", left.Make(Vector3.one), new Vector3(-5.6f, -.75f, .15f), 1f, 7f, 0);

            var right = new ForestStage.Sculpt(15);
            Asteroid(right, Vector3.zero, new Vector3(.95f, .75f, .8f), true);
            Asteroid(right, new Vector3(-1.2f, -.5f, .45f), new Vector3(.36f, .3f, .32f), false);
            Asteroid(right, new Vector3(1.0f, -.8f, -.7f), new Vector3(.55f, .42f, .5f), false);
            Float("Crystals", right.Make(Vector3.one), new Vector3(5.7f, -.8f, -.1f), 1f, 6f, .4f);

            Float("Satellite", SatelliteMesh(), new Vector3(-7.1f, .3f, 13.4f), 1f, 9f, .2f);
            Float("Rocket", RocketMesh(), new Vector3(6.6f, .2f, 14.0f), 1f, 8f, .7f);
        }

        static Mesh SatelliteMesh()
        {
            var m = new ForestStage.Sculpt(4);
            Color white = Rgb(214, 220, 246), grey = Rgb(126, 132, 186), gold = Rgb(255, 204, 92), cell = Rgb(44, 96, 214), shine = Rgb(96, 172, 255);
            Prism(m, new Vector3(0, -.55f, 0), new Vector3(0, .35f, 0), .5f, .5f, 8, grey, white);
            Prism(m, new Vector3(0, -.12f, 0), new Vector3(0, .06f, 0), .53f, .53f, 8, gold, gold);
            // a dish that listens to the players
            Prism(m, new Vector3(0, .35f, 0), new Vector3(0, .62f, -.06f), .1f, .08f, 6, grey, grey);
            for (int i = 0; i < 10; i++)
            {
                var c = new Vector3(0, .66f, -.1f);
                Vector3 D(int k, float r, float h) { float a = k * Mathf.PI / 5; return c + new Vector3(Mathf.Sin(a) * r, h + Mathf.Cos(a) * r * .35f, Mathf.Cos(a) * r * .8f); }
                m.Tri(c, D(i, .55f, .22f), D(i + 1, .55f, .22f), i % 2 == 0 ? white : Rgb(190, 198, 236), Vector3.zero + Vector3.down * 9);
            }
            foreach (int side in new[] { -1, 1 })
            {
                m.Tube(new[] { new Vector3(side * .4f, 0, 0), new Vector3(side * .95f, .02f, 0) }, new[] { .07f, .07f }, 5, grey, grey);
                for (int k = 0; k < 3; k++)
                    for (int row = 0; row < 2; row++)
                    {
                        float x0 = side * (.95f + k * .62f), x1 = side * (.95f + k * .62f + .56f), z0 = -.52f + row * .54f, z1 = z0 + .48f;
                        Vector3 At(float x, float z) => new Vector3(x, .04f + z * .28f, z);
                        m.Quad(At(x0, z0), At(x1, z0), At(x1, z1), At(x0, z1), (k + row) % 2 == 0 ? cell : shine, Vector3.down * 9);
                    }
            }
            return m.Make(Vector3.one);
        }

        static Mesh RocketMesh()
        {
            var m = new ForestStage.Sculpt(6);
            Color white = Rgb(236, 238, 252), shade = Rgb(168, 172, 220), red = Rgb(255, 92, 96), glass = Rgb(110, 224, 255);
            // it stands slanted, as if it had just come in
            var up = new Vector3(-.42f, .86f, -.30f).normalized;
            var path = new[] { -up * .9f, -up * .55f, up * .1f, up * .75f, up * 1.15f };
            m.Tube(path, new[] { .30f, .46f, .56f, .42f, .20f }, 10, shade, white);
            m.Tube(new[] { up * 1.10f, up * 1.34f, up * 1.62f }, new[] { .23f, .15f, .01f }, 10, red, red);
            m.Tube(new[] { -up * 1.12f, -up * .86f }, new[] { .34f, .26f }, 10, Rgb(96, 98, 150), Rgb(70, 70, 120));
            var side = Vector3.Cross(up, Vector3.back).normalized;
            var front = Vector3.Cross(side, up).normalized;
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.094f + .5f;
                var way = side * Mathf.Cos(a) + front * Mathf.Sin(a);
                Vector3 root0 = -up * .2f + way * .5f, root1 = -up * .85f + way * .32f, tip0 = -up * .95f + way * 1.0f, tip1 = -up * 1.3f + way * .95f;
                m.Quad(root0, tip0, tip1, root1, red, Vector3.zero - way * 5 + up);
            }
            // the window looks at the camera
            var eye = (new Vector3(0, .62f, -.78f) - up * Vector3.Dot(new Vector3(0, .62f, -.78f), up)).normalized;
            var u = Vector3.Cross(up, eye).normalized;
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < 10; k++)
                {
                    float r = ring == 0 ? .28f : .19f, a = k * .6283f, b = (k + 1) * .6283f;
                    var c = up * .35f + eye * (.55f + ring * .02f);
                    m.Tri(c, c + (u * Mathf.Cos(a) + up * Mathf.Sin(a)) * r, c + (u * Mathf.Cos(b) + up * Mathf.Sin(b)) * r, ring == 0 ? shade : glass, Vector3.zero);
                }
            return m.Make(Vector3.one);
        }

        /// <summary>Sparks that drift by, away from where the shots fly.</summary>
        static void Dust(Transform root)
        {
            var old = root.Find("Star dust");
            if (old) Object.DestroyImmediate(old.gameObject);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(Folder + "LeagueUI/Shot_Glow.mat");
            var ps = new GameObject("Star dust").AddComponent<ParticleSystem>();
            ps.transform.SetParent(root, false);
            ps.transform.localPosition = new Vector3(0, -2.6f, 2f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.10f, .26f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.55f, .92f, 1f), new Color(1f, .62f, .98f));
            main.maxParticles = 34;
            main.prewarm = true;
            var emission = ps.emission;
            emission.rateOverTime = 4.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(20, 2.4f, 30);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = .3f;
            noise.frequency = .25f;
            noise.scrollSpeed = .15f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.9f, .3f), new GradientAlphaKey(.5f, .6f), new GradientAlphaKey(0, 1) });
            fade.color = g;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = glow;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
