using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Builds the forest arena (WILDWOOD) from code: two glades ringed with logs in a brook, and a grove of low-poly trees,
    /// mushrooms, ferns and stones around them, all in one mesh with painted-in light. It becomes the fourth stage of the
    /// StageSelector, next to Breakwater, Frostfall and Ember Rift. Change something here and run the menu item again.
    /// </summary>
    public static class ForestStage
    {
        const string Folder = "Assets/_Project/Art/Breakwater/", Title = "WILDWOOD";
        const float Ground = -.12f, Radius = 6f, Spawn = 6.9f;

        [MenuItem("HitMaster/Art/Build the forest arena")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var selector = Object.FindFirstObjectByType<StageSelector>(FindObjectsInactive.Include);
            if (Application.isPlaying || !selector) { Debug.LogWarning("Open the Breakwater scene (not in Play mode) first."); return; }
            var arena = selector.GetComponent<Arena>();

            Paint("WildBlue", false);
            Paint("WildRed", true);
            var blue = Material("WildBlue", "HitMaster/Wild Court");
            var red = Material("WildRed", "HitMaster/Wild Court");
            blue.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "WildBlue.png"));
            red.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "WildRed.png"));
            blue.SetColor("_Rail", new Color(.10f, .56f, 1f));
            red.SetColor("_Rail", new Color(1f, .27f, .22f));
            var surface = Material("Glade Flow", "HitMaster/Glade");
            surface.SetTexture("_Tide", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Tide.png"));
            var painted = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Cabana.mat");

            var court = Keep("Wild Court", CourtMesh());
            var edge = Keep("Wild Edge", EdgeMesh());
            var grove = Keep("Wild Grove", GroveMesh());
            var parts = new List<GameObject>();
            foreach (var island in new[] { arena.playerIsland, arena.enemyIsland })
            {
                parts.Add(Part(island, "Wild Court", court, island == arena.playerIsland ? blue : red));
                parts.Add(Part(island, "Wild Edge", edge, painted));
            }
            var trees = Part(arena.transform, "Wild Grove", grove, painted);
            parts.Add(trees);
            Fireflies(trees.transform);

            var list = new List<StageSelector.Stage>(selector.stages);
            var stage = list.Find(s => s.title == Title);
            if (stage == null) list.Add(stage = new StageSelector.Stage { title = Title });
            stage.shape = CourtShape.Circle;
            stage.surface = surface;
            stage.scenery = parts.ToArray();
            stage.preview = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "StageCards/" + Title + ".png");
            selector.stages = list.ToArray();
            foreach (var part in parts) part.SetActive(false);

            var team = Object.FindFirstObjectByType<TeamCourt>(FindObjectsInactive.Include);
            if (team)
            {
                // one entry per stage, in the same order
                var scenery = new List<Transform>(team.scenery);
                while (scenery.Count < selector.stages.Length) scenery.Add(null);
                scenery[list.IndexOf(stage)] = trees.transform;
                team.scenery = scenery.ToArray();
                EditorUtility.SetDirty(team);
            }
            EditorUtility.SetDirty(selector);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Forest arena built: " + grove.vertexCount + " vertices in the grove.");
        }

        static Material Material(string name, string shader)
        {
            string path = Folder + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(Shader.Find(shader)), path);
            mat.shader = Shader.Find(shader);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Saves the mesh under its name (with a folder in front of it, if it has one); an existing one is overwritten so references stay.</summary>
        internal static Mesh Keep(string name, Mesh made)
        {
            string path = Folder + name + ".asset";
            made.name = Path.GetFileName(name);
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old) { AssetDatabase.CreateAsset(made, path); return made; }
            old.Clear();
            old.indexFormat = made.indexFormat;
            old.vertices = made.vertices;
            old.colors = made.colors;
            old.uv = made.uv;
            old.uv2 = made.uv2;
            old.normals = made.normals;
            old.triangles = made.triangles;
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
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A few glowing dots between the trees, away from where the shots fly. 'wide' = around the courts of a 2v2.</summary>
        internal static void Fireflies(Transform grove, bool wide = false)
        {
            var old = grove.Find("Fireflies");
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Fireflies").transform;
            root.SetParent(grove, false);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(Folder + "LeagueUI/Shot_Glow.mat");
            float side = wide ? 10.2f : 6.8f;
            var places = new[] { new Vector3(0, 2.2f, wide ? 15.8f : 14.6f), new Vector3(-side, 1.3f, .4f), new Vector3(side, 1.3f, .2f) };
            var sizes = new[] { new Vector3(wide ? 23 : 15, 3, 3), new Vector3(3.2f, 1.8f, wide ? 14 : 3), new Vector3(3.2f, 1.8f, wide ? 14 : 3) };
            for (int i = 0; i < places.Length; i++)
            {
                var ps = new GameObject("Swarm" + i).AddComponent<ParticleSystem>();
                ps.transform.SetParent(root, false);
                ps.transform.localPosition = places[i];
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5.5f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(.14f, .3f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .93f, .42f), new Color(.62f, 1f, .52f));
                main.maxParticles = i == 0 ? 16 : 6;
                main.prewarm = true;
                var emission = ps.emission;
                emission.rateOverTime = i == 0 ? 3.4f : 1.2f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = sizes[i];
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = .45f;
                noise.frequency = .35f;
                noise.scrollSpeed = .2f;
                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                          new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(.35f, .5f), new GradientAlphaKey(1, .75f), new GradientAlphaKey(0, 1) });
                fade.color = g;
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = glow;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------------ the painted glade

        /// <summary>The size of what is being painted, in metres.</summary>
        static float _across = 12, _along = 12;

        static float Noise(float x, float y, float scale, float seed) => Mathf.PerlinNoise(x * scale + seed, y * scale + seed * 1.7f);

        /// <summary>Summer on the player's side, autumn on the enemy's. A duel's round glade, or with other measures a court for 2v2.</summary>
        internal static void Paint(string name, bool autumn, float across = 12, float along = 12)
        {
            const int size = 1024;
            _across = across;
            _along = along;
            bool round = across == along;
            float more = round ? 1 : across * along / 113f;
            var low = autumn ? Rgb(112, 92, 56) : Rgb(58, 104, 74);
            var high = autumn ? Rgb(150, 122, 64) : Rgb(88, 138, 80);
            var tuft = autumn ? Rgb(178, 146, 74) : Rgb(116, 164, 88);
            // bare earth where everybody runs, with dry grass around it
            var dry = autumn ? Rgb(170, 134, 70) : Rgb(128, 146, 78);
            var earth = autumn ? Rgb(170, 122, 78) : Rgb(174, 144, 98);  // light: the roots that grab (Trap) are dark
            var trodden = autumn ? Rgb(154, 107, 69) : Rgb(159, 129, 86);
            float seed = autumn ? 23.7f : 8.4f;
            float Worn(float x, float y) => Noise(x, y, .36f, seed) * .60f + Noise(x, y, .95f, seed + 5) * .29f + Noise(x, y, 2.7f, seed + 9) * .11f;
            // a bit more than a fifth of the clearing, wherever the noise happens to be high
            var samples = new List<float>();
            float endX = across * .5f - .6f, endY = along * .5f - .6f;
            for (float sy = -endY; sy < endY; sy += .15f) for (float sx = -endX; sx < endX; sx += .15f) if (!round || sx * sx + sy * sy < 29) samples.Add(Worn(sx, sy));
            samples.Sort();
            float bare = samples[(int)(samples.Count * .77f)], deep = samples[(int)(samples.Count * .90f)];
            var pixels = new Color[size * size];
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    float x = ((px + .5f) / size - .5f) * across, y = ((py + .5f) / size - .5f) * along;
                    // grass: broad patches with clean edges, like the other arenas
                    float broad = Noise(x, y, .42f, 11.3f) * .65f + Noise(x, y, 1.1f, 4.1f) * .35f;
                    var c = Color.Lerp(low, high, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.40f, .52f, broad)));
                    c *= .96f + .08f * Noise(x, y, 6f, 31f);
                    // short strokes of lighter grass
                    float gy = y * 1.25f + 40;
                    int cy = Mathf.FloorToInt(gy);
                    float gx = x * 1.5f + 40 + Hash(cy, 3);              // every row is shifted
                    int cx = Mathf.FloorToInt(gx);
                    float h = Hash(cx, cy);
                    float bx = (gx - cx - .5f - (Hash(cx + 9, cy) - .5f) * .55f) / 1.5f, by = (gy - cy - .5f - (Hash(cx, cy + 5) - .5f) * .55f) / 1.25f;
                    float up = by / (.13f + .06f * h) * .5f + .5f;      // 0 at the root, 1 at the tip
                    float blade = Mathf.Min(Mathf.Abs(bx - .03f - up * .055f), Mathf.Min(Mathf.Abs(bx - up * .01f), Mathf.Abs(bx + .03f + up * .05f)) );
                    if (h > .52f && up > 0 && up < 1 && blade < .018f * (1.1f - up)) c = Color.Lerp(c, tuft, .75f);
                    float worn = Worn(x, y), soft = .0035f;
                    c = Color.Lerp(c, Color.Lerp(c, dry, .62f), Mathf.InverseLerp(bare - .026f - soft, bare - .026f + soft, worn));
                    if (worn > bare - soft)
                    {
                        var ground = Color.Lerp(earth, trodden, Mathf.InverseLerp(deep - soft, deep + soft, worn));
                        ground *= .95f + .10f * Noise(x, y, 5.2f, 13f);
                        // the grass stands a little higher and throws a thin shade on its edge
                        ground = Color.Lerp(ground * .84f, ground, Mathf.InverseLerp(bare + .004f, bare + .013f, worn));
                        c = Color.Lerp(c, ground, Mathf.InverseLerp(bare - soft, bare + soft, worn));
                    }
                    pixels[py * size + px] = c;
                }

            // ---- scattered by hand: leaves, daisies and clover, thicker towards the rim
            var random = new System.Random(autumn ? 77 : 41);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var leaves = autumn ? new[] { Rgb(214, 110, 48), Rgb(196, 72, 44), Rgb(232, 164, 62) } : new[] { Rgb(132, 176, 78), Rgb(76, 130, 66), Rgb(170, 190, 92) };
            // a place on the ground; on the round glade 'inner' and 'outer' are how far from its middle
            Vector2 Spot(float inner, float outer, bool even)
            {
                if (!round) return new Vector2(Next(-endX, endX), Next(-endY, endY));
                float a = Next(0, 6.283f), r = even ? outer * Mathf.Sqrt(Next(inner, 1)) : Mathf.Lerp(inner, outer, Mathf.Sqrt(Next(0, 1)));
                return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            for (int i = 0; i < 74 * more; i++)
            {
                var at = Spot(.5f, 5.3f, false);
                Leaf(pixels, size, at.x, at.y, Next(.10f, .18f), Next(0, 6.283f), leaves[random.Next(leaves.Length)]);
            }
            // stones in the earth, flowers only where there is grass
            for (int i = 0, laid = 0; i < 600 * more && laid < 34 * more; i++)
            {
                var at = Spot(0, 5.2f, true);
                float stone = Next(.05f, .11f);
                if (Worn(at.x, at.y) < bare + .02f) continue;
                laid++;
                Pebble(pixels, size, at.x, at.y, stone, Next(0, 3.14f), autumn ? Rgb(196, 156, 116) : Rgb(204, 182, 146));
            }
            for (int i = 0, grown = 0; i < 200 * more && grown < 34 * more; i++)
            {
                var at = Spot(.06f, 5.25f, true);
                if (Worn(at.x, at.y) > bare - .03f) continue;
                grown++;
                Daisy(pixels, size, at.x, at.y, Next(.07f, .105f), autumn ? Rgb(250, 214, 120) : Rgb(244, 244, 236), autumn ? Rgb(170, 84, 40) : Rgb(250, 202, 70));
            }

            var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
            texture.SetPixels(pixels);
            File.WriteAllBytes(Folder + name + ".png", texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(Folder + name + ".png");
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + name + ".png");
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
        }

        static float Hash(int x, int y) => Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.55f, 1);

        static void Stamp(Color[] pixels, int size, float x, float y, float reach, System.Func<float, float, Color?> shape)
        {
            float k = size / _across, l = size / _along;
            int cx = Mathf.RoundToInt((x + _across * .5f) * k), cy = Mathf.RoundToInt((y + _along * .5f) * l), n = Mathf.CeilToInt(reach * k), o = Mathf.CeilToInt(reach * l);
            for (int py = Mathf.Max(0, cy - o); py < Mathf.Min(size, cy + o); py++)
                for (int px = Mathf.Max(0, cx - n); px < Mathf.Min(size, cx + n); px++)
                {
                    var c = shape((px - cx) / k, (py - cy) / l);
                    if (c.HasValue) pixels[py * size + px] = Color.Lerp(pixels[py * size + px], c.Value, c.Value.a);
                }
        }

        static void Leaf(Color[] pixels, int size, float x, float y, float length, float turn, Color color)
        {
            float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            for (int shadow = 1; shadow >= 0; shadow--)
            {
                bool shade = shadow == 1;
                Stamp(pixels, size, x + (shade ? .03f : 0), y - (shade ? .04f : 0), length * 1.2f, (dx, dy) =>
                {
                    float u = (dx * cos + dy * sin) / length, v = (-dx * sin + dy * cos) / length;
                    float wide = .42f * (1 - u * u);
                    if (Mathf.Abs(u) > 1 || Mathf.Abs(v) > wide) return null;
                    if (shade) return new Color(.05f, .09f, .06f, .35f);
                    return Mathf.Abs(v) < .06f ? color * .72f + new Color(0, 0, 0, 1) : v > 0 ? color * 1.1f : color;
                });
            }
        }

        /// <summary>A flat stone, lit from the top left, with its shade beside it.</summary>
        static void Pebble(Color[] pixels, int size, float x, float y, float r, float turn, Color color)
        {
            float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            float Out(float dx, float dy) => Mathf.Sqrt(Mathf.Pow((dx * cos + dy * sin) / r, 2) + Mathf.Pow((dy * cos - dx * sin) / (r * .68f), 2));
            Stamp(pixels, size, x + r * .22f, y - r * .30f, r * 1.3f, (dx, dy) => Out(dx, dy) < 1 ? new Color(.16f, .09f, .07f, .38f) : (Color?)null);
            Stamp(pixels, size, x, y, r * 1.3f, (dx, dy) =>
            {
                float o = Out(dx, dy);
                if (o > 1) return null;
                var c = Color.Lerp(color * .82f, color * 1.1f, Mathf.InverseLerp(-.5f, .5f, (dy - dx) / r));
                c.a = Mathf.InverseLerp(1, .86f, o);
                return c;
            });
        }

        static void Daisy(Color[] pixels, int size, float x, float y, float r, Color petal, Color heart) =>
            Stamp(pixels, size, x, y, r * 1.2f, (dx, dy) =>
            {
                float d = Mathf.Sqrt(dx * dx + dy * dy) / r, a = Mathf.Atan2(dy, dx);
                if (d < .34f) return heart;
                return d < .62f + .38f * Mathf.Abs(Mathf.Cos(a * 2.5f)) ? petal : (Color?)null;
            });

        // ------------------------------------------------------------------ meshes: the islands (in the island's own units)

        static Mesh CourtMesh()
        {
            const int around = 96, logs = 24;
            var points = new List<Vector3> { new Vector3(0, 1, 0) };
            var uv = new List<Vector2> { Vector2.one * .5f };
            var rim = new List<Vector2> { new Vector2(Radius, 0) };
            var tris = new List<int>();
            float[] rings = { 3f, 5.2f, 6f };
            // the seam is doubled, so the log numbers run on to the end
            for (int k = 0; k < rings.Length; k++)
                for (int i = 0; i <= around; i++)
                {
                    float a = i * Mathf.PI * 2 / around;
                    var p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (rings[k] / 12f);
                    points.Add(new Vector3(p.x, 1, p.y));
                    uv.Add(p + Vector2.one * .5f);
                    rim.Add(new Vector2(Radius - rings[k], i * logs / (float)around));
                }
            int Id(int k, int i) => 1 + k * (around + 1) + i;
            for (int i = 0; i < around; i++)
            {
                tris.AddRange(new[] { 0, Id(0, i), Id(0, i + 1) });
                for (int k = 0; k + 1 < rings.Length; k++)
                    tris.AddRange(new[] { Id(k, i), Id(k + 1, i), Id(k + 1, i + 1), Id(k, i), Id(k + 1, i + 1), Id(k, i + 1) });
            }
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, rim);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Earth under the logs, roots that reach into the water, and tufts of moss.</summary>
        static Mesh EdgeMesh()
        {
            var m = new Sculpt(5);
            const int around = 72;
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2 / around, b = (i + 1) * Mathf.PI * 2 / around;
                float Out(int k) => 6.16f + .10f * Mathf.Sin(k * 1.9f) + .07f * Mathf.Sin(k * .7f);
                Vector3 P(float at, float r, float y) => new Vector3(Mathf.Sin(at) * r, y, Mathf.Cos(at) * r);
                m.Quad(P(a, 5.98f, .47f), P(b, 5.98f, .47f), P(b, Out((i + 1) % around), .2f), P(a, Out(i), .2f), Rgb(92, 62, 46), Vector3.zero);
                m.Quad(P(a, Out(i), .2f), P(b, Out((i + 1) % around), .2f), P(b, Out((i + 1) % around) + .1f, 0), P(a, Out(i) + .1f, 0), Rgb(58, 42, 40), Vector3.zero);
            }
            for (int i = 0; i < 17; i++)
            {
                // thick, knobbly roots that hug the bank
                float a = i * .3696f + m.Range(-.12f, .12f), reach = m.Range(.34f, .62f), bend = m.Range(.06f, .13f) * (i % 2 == 0 ? 1 : -1), fat = m.Range(.17f, .24f);
                Vector3 P(float r, float y, float turn) => new Vector3(Mathf.Sin(a + turn) * r, y, Mathf.Cos(a + turn) * r);
                m.Tube(new[] { P(5.96f, .30f, 0), P(6.16f, .33f, bend * .15f), P(6.2f + reach * .55f, .27f, bend * .6f), P(6.2f + reach, .20f, bend * 1.3f), P(6.2f + reach * 1.05f, .10f, bend * 1.9f) },
                       new[] { fat, fat * 1.05f, fat * .8f, fat * .5f, fat * .18f }, 7, Rgb(124, 84, 58), Rgb(86, 60, 50));
            }
            for (int i = 0; i < 20; i++)
            {
                float a = m.Range(0, 6.283f);
                var at = new Vector3(Mathf.Sin(a) * 6.1f, .40f, Mathf.Cos(a) * 6.1f);
                m.Tuft(at, m.Range(.16f, .3f), 5, Rgb(86, 158, 82), Rgb(142, 196, 92));
            }
            // from metres to the island's own scale (12 x .5 x 12)
            return m.Make(new Vector3(1 / 12f, 2f, 1 / 12f));
        }

        // ------------------------------------------------------------------ meshes: the grove (metres)

        static Mesh GroveMesh()
        {
            var m = new Sculpt(12);
            Vector3 At(float x, float z) => new Vector3(x, Ground, z);

            // ---- the back: a wall of trees, the low things in front of it
            float[,] pines = { { -8.4f, 16.6f, 5.4f }, { -6.0f, 17.2f, 6.0f }, { -3.6f, 16.4f, 5.2f }, { -1.3f, 17.3f, 6.1f }, { 1.2f, 16.5f, 5.4f }, { 3.7f, 17.2f, 6.0f }, { 6.2f, 16.5f, 5.3f }, { 8.5f, 17.0f, 5.7f },
                               { -7.6f, 13.6f, 3.7f }, { 7.9f, 13.4f, 3.9f }, { 2.5f, 14.9f, 3.6f },
                               // only wide screens, the 2v2 view and the loading picture see these
                               { -10.6f, 14.6f, 4.7f }, { -10.4f, 10.9f, 4.2f }, { -11.3f, 6.6f, 4.0f }, { -10.7f, 2.4f, 3.6f }, { 10.7f, 13.0f, 4.5f }, { 11.0f, 7.0f, 3.9f } };
            for (int i = 0; i < pines.GetLength(0); i++) m.Pine(At(pines[i, 0], pines[i, 1]), pines[i, 2], i % 3);
            m.Oak(At(-4.9f, 14.7f), 3.6f, Rgb(92, 172, 76), Rgb(52, 126, 78));
            m.Oak(At(5.4f, 14.6f), 3.3f, Rgb(232, 158, 62), Rgb(188, 92, 52));
            m.Mushroom(At(-2.3f, 13.7f), 1.75f, 1.0f, Rgb(226, 62, 58));
            m.Mushroom(At(-1.2f, 13.35f), .95f, .55f, Rgb(232, 84, 66));
            m.Mushroom(At(6.5f, 12.6f), 1.2f, .7f, Rgb(226, 62, 58));
            m.Rock(At(.4f, 13.9f), new Vector3(.9f, .7f, .7f));
            m.Rock(At(3.7f, 13.2f), new Vector3(.7f, .5f, .6f));
            m.Rock(At(-6.2f, 12.6f), new Vector3(.8f, .7f, .7f));
            foreach (float x in new[] { -3.6f, 1.5f, 4.6f, -5.4f, 7.3f }) m.Fern(At(x, 13.2f + m.Range(-.3f, .3f) - Mathf.Max(0, Mathf.Abs(x) - 3) * .25f), m.Range(.8f, 1.15f));

            // ---- beside the far island
            m.Pine(At(-7.9f, 9.2f), 3.2f, 1);
            m.Pine(At(8.0f, 9.0f), 3.3f, 2);
            m.Fern(At(-7.0f, 7.4f), .9f);
            m.Fern(At(7.1f, 7.6f), .85f);
            m.Rock(At(7.4f, 6.2f), new Vector3(.6f, .5f, .6f));
            m.Mushroom(At(-7.3f, 6.1f), .8f, .5f, Rgb(232, 84, 66));

            // ---- where the brook runs between the islands: the two groups everyone sees
            m.Mushroom(At(-5.5f, .55f), 2.4f, 1.3f, Rgb(226, 62, 58));
            m.Mushroom(At(-4.3f, -.25f), 1.2f, .7f, Rgb(232, 84, 66));
            m.Mushroom(At(-6.7f, -1.0f), 1.0f, .6f, Rgb(238, 120, 60));
            m.Oak(At(-8.0f, 1.8f), 3.0f, Rgb(98, 178, 78), Rgb(54, 130, 80));
            m.Rock(At(-3.7f, .6f), new Vector3(.5f, .4f, .46f));
            m.Fern(At(-5.0f, 1.6f), .85f);
            m.Fern(At(-5.6f, -1.3f), .9f);
            m.Glow(At(-4.1f, -.85f), 4);

            m.Log(new Vector3(4.1f, Ground + .38f, -.3f), new Vector3(8.0f, Ground + .5f, .95f), .46f);
            m.Glow(new Vector3(5.2f, Ground + .84f, .05f), 3);
            m.Pine(At(7.9f, 2.6f), 3.3f, 0);
            m.Rock(At(3.8f, .6f), new Vector3(.52f, .44f, .5f));
            m.Rock(At(6.6f, -1.0f), new Vector3(.8f, .7f, .7f));
            m.Fern(At(5.3f, 1.5f), .95f);
            m.Fern(At(5.3f, -1.3f), .85f);
            m.Mushroom(At(6.3f, 1.8f), 1.3f, .75f, Rgb(238, 120, 60));

            // ---- lily pads on the brook
            m.Lily(new Vector3(-2.9f, Ground + .02f, .15f), .42f, true);
            m.Lily(new Vector3(-2.1f, Ground + .02f, -.35f), .30f, false);
            m.Lily(new Vector3(2.5f, Ground + .02f, -.15f), .40f, false);
            m.Lily(new Vector3(3.2f, Ground + .02f, .4f), .30f, true);
            m.Lily(new Vector3(.6f, Ground + .02f, .1f), .26f, false);

            // ---- in front, low: they frame the picture without hiding anyone
            foreach (int side in new[] { -1, 1 })
            {
                m.Fern(At(side * 4.5f, -12.4f), 1.1f);
                m.Fern(At(side * 5.7f, -11.5f), 1.2f);
                m.Fern(At(side * 6.9f, -12.9f), 1.35f);
                m.Fern(At(side * 3.4f, -13.6f), 1.05f);
                m.Rock(At(side * 5.7f, -13.2f), new Vector3(.9f, .8f, .8f));
                m.Mushroom(At(side * 4.6f, -13.5f), side < 0 ? 1.2f : .9f, side < 0 ? .7f : .55f, Rgb(226, 62, 58));
                m.Glow(At(side * 3.7f, -12.75f), 3);
            }
            for (int i = 0; i < 60; i++)
            {
                // grass and flowers on the banks, never on a court or in the open water
                float x = m.Range(-8.6f, 8.6f), z = m.Range(-14f, 14.5f);
                float shore = new Vector2(x * .93f, Mathf.Abs(z) - Spawn).magnitude - Radius;
                if (shore < 2.3f) continue;
                if (i % 3 == 0) m.Flower(At(x, z), m.Pick(Rgb(255, 128, 172), Rgb(255, 214, 88), Rgb(246, 244, 236)));
                else m.Tuft(At(x, z), m.Range(.25f, .45f), 6, Rgb(58, 128, 78), Rgb(128, 190, 88));
            }
            return m.Make(Vector3.one);
        }

        static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        /// <summary>Collects flat-shaded triangles with the light painted into their colours.</summary>
        internal class Sculpt
        {
            readonly List<Vector3> _points = new List<Vector3>();
            readonly List<Color> _colors = new List<Color>();
            readonly List<Vector2> _pieces = new List<Vector2>(), _feet = new List<Vector2>();
            Vector3 _foot;
            float _order, _tall;
            /// <summary>Written into the colours' alpha: below 1 a part glows in the Hazard Prop shader.</summary>
            public float Alpha = 1f;
            /// <summary>What follows shines by itself: no light and shade painted on.</summary>
            public bool Bright;

            /// <summary>What follows is one piece of a hazard: 'order' 0..1 = when it comes out of the ground, 'foot' = where it stands.</summary>
            public void Piece(float order, Vector3 foot, float tall) { _order = order; _foot = foot; _tall = tall; }

            /// <summary>For the Hazard Prop shader: with the data of the pieces and with smooth normals for the ink line.</summary>
            public Mesh MakeProp()
            {
                var mesh = Make(Vector3.one);
                var sums = new Dictionary<Vector3Int, Vector3>();
                Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 500f);
                for (int i = 0; i < _points.Count; i += 3)
                {
                    var n = Vector3.Cross(_points[i + 1] - _points[i], _points[i + 2] - _points[i]);
                    for (int k = 0; k < 3; k++) { sums.TryGetValue(Key(_points[i + k]), out var sum); sums[Key(_points[i + k])] = sum + n; }
                }
                var normals = new List<Vector3>();
                foreach (var p in _points) normals.Add(sums[Key(p)].sqrMagnitude > 1e-12f ? sums[Key(p)].normalized : Vector3.up);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, _pieces);
                mesh.SetUVs(1, _feet);
                return mesh;
            }

            readonly System.Random _random;
            static readonly Vector3 Sun = new Vector3(-.42f, .80f, -.43f).normalized;

            public Sculpt(int seed) => _random = new System.Random(seed);
            public float Range(float a, float b) => a + (float)_random.NextDouble() * (b - a);
            public Color Pick(params Color[] from) => from[_random.Next(from.Length)];

            public Mesh Make(Vector3 scale)
            {
                var mesh = new Mesh();
                if (_points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                var tris = new int[_points.Count];
                for (int i = 0; i < tris.Length; i++) { tris[i] = i; _points[i] = Vector3.Scale(_points[i], scale); }
                mesh.SetVertices(_points);
                mesh.SetColors(_colors);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }

            /// <summary>'inside' = a point on the dark side of the face; zero = the face looks up.</summary>
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, Vector3 inside)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                if (inside == Vector3.zero ? n.y < 0 : Vector3.Dot(n, (a + b + c) / 3 - inside) < 0) n = -n;
                float lit = Mathf.Clamp01(.42f + .66f * Vector3.Dot(n, Sun));
                // shade goes blue-green instead of grey
                var light = Bright ? Color.white : Color.Lerp(new Color(.46f, .56f, .74f), new Color(1.10f, 1.07f, .98f), lit);
                // wound so that the face looks out: the ink line only draws what looks away
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) { (b, c) = (c, b); (cb, cc) = (cc, cb); }
                _points.Add(a); _points.Add(b); _points.Add(c);
                foreach (var p in new[] { a, b, c })
                {
                    _pieces.Add(new Vector2(_order, _tall > 0 ? Mathf.Clamp01((p.y - _foot.y) / _tall) : 0));
                    _feet.Add(new Vector2(_foot.x, _foot.z));
                }
                foreach (var tint in new[] { ca, cb, cc }) _colors.Add(new Color(Mathf.Clamp01(tint.r * light.r), Mathf.Clamp01(tint.g * light.g), Mathf.Clamp01(tint.b * light.b), Alpha));
            }

            /// <summary>A triangle from somewhere else that has its light already.</summary>
            public void Ready(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
            {
                _points.Add(a); _points.Add(b); _points.Add(c);
                _colors.Add(ca); _colors.Add(cb); _colors.Add(cc);
                for (int i = 0; i < 3; i++) { _pieces.Add(Vector2.zero); _feet.Add(Vector2.zero); }
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 inside) => Tri(a, b, c, color, color, color, inside);

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 inside)
            {
                Tri(a, b, c, color, inside);
                Tri(a, c, d, color, inside);
            }

            /// <summary>A tube along points, with its colour running from the first to the last.</summary>
            public void Tube(Vector3[] path, float[] radius, int sides, Color from, Color to)
            {
                Vector3 Ring(int k, int i)
                {
                    var along = (path[Mathf.Min(k + 1, path.Length - 1)] - path[Mathf.Max(k - 1, 0)]).normalized;
                    var u = Vector3.Cross(along, Mathf.Abs(along.y) > .9f ? Vector3.forward : Vector3.up).normalized;
                    var v = Vector3.Cross(along, u);
                    float a = i * Mathf.PI * 2 / sides;
                    return path[k] + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius[k];
                }
                for (int k = 0; k + 1 < path.Length; k++)
                    for (int i = 0; i < sides; i++)
                    {
                        Color ca = Color.Lerp(from, to, k / (path.Length - 1f)), cb = Color.Lerp(from, to, (k + 1) / (path.Length - 1f));
                        Vector3 a = Ring(k, i), b = Ring(k, i + 1), c = Ring(k + 1, i + 1), d = Ring(k + 1, i), inside = (path[k] + path[k + 1]) * .5f;
                        Tri(a, b, c, ca, ca, cb, inside);
                        Tri(a, c, d, ca, cb, cb, inside);
                    }
            }

            static List<Vector3[]> _ball;
            /// <summary>Faces of a ball with 80 sides.</summary>
            static List<Vector3[]> Ball()
            {
                if (_ball != null) return _ball;
                float g = (1 + Mathf.Sqrt(5)) / 2;
                var p = new[] { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
                int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
                _ball = new List<Vector3[]>();
                for (int i = 0; i < f.Length; i += 3)
                {
                    Vector3 a = p[f[i]].normalized, b = p[f[i + 1]].normalized, c = p[f[i + 2]].normalized;
                    Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                    _ball.Add(new[] { a, ab, ca });
                    _ball.Add(new[] { ab, b, bc });
                    _ball.Add(new[] { ca, bc, c });
                    _ball.Add(new[] { ab, bc, ca });
                }
                return _ball;
            }

            /// <summary>A lumpy ball. The colour runs from 'low' at the bottom to 'high' at the top.</summary>
            public void Blob(Vector3 at, Vector3 size, float lumps, Color high, Color low, float cutBelow = -2)
            {
                float seed = Range(0, 50);
                Vector3 P(Vector3 d) => at + Vector3.Scale(d * (1 + lumps * (Mathf.PerlinNoise(d.x * 1.7f + seed, d.y * 1.7f + d.z * 1.3f + seed) - .5f) * 2), size);
                foreach (var face in Ball())
                {
                    if ((face[0].y + face[1].y + face[2].y) / 3 < cutBelow) continue;
                    Color C(Vector3 d) => Color.Lerp(low, high, Mathf.Clamp01(d.y * .55f + .5f));
                    Tri(P(face[0]), P(face[1]), P(face[2]), C(face[0]), C(face[1]), C(face[2]), at);
                }
            }

            /// <summary>Three or four jagged skirts on a trunk.</summary>
            public void Pine(Vector3 at, float height, int kind)
            {
                Color[] low = { Rgb(24, 84, 82), Rgb(30, 98, 78), Rgb(26, 78, 92) }, high = { Rgb(62, 146, 104), Rgb(94, 168, 92), Rgb(56, 142, 128) };
                Tube(new[] { at, at + Vector3.up * height * .3f }, new[] { height * .055f, height * .045f }, 6, Rgb(74, 50, 44), Rgb(112, 76, 54));
                int tiers = height > 4.5f ? 4 : 3;
                const int sides = 14;
                float turn = Range(0, 6), lean = Range(-.05f, .05f);
                for (int k = 0; k < tiers; k++)
                {
                    float n = k / (float)tiers, y0 = height * (.17f + n * .70f), y1 = height * Mathf.Min(1, .17f + n * .70f + .52f * (1 - n * .42f)), wide = height * .27f * (1 - n * .78f);
                    if (k == tiers - 1) y1 = height;
                    var top = at + new Vector3(lean * y1, y1, 0);
                    var heart = at + new Vector3(lean * y0, y0 + (y1 - y0) * .3f, 0);
                    Color dark = Color.Lerp(low[kind], high[kind], n * .55f), light = Color.Lerp(low[kind], high[kind], .55f + n * .45f);
                    Vector3 Skirt(int i)
                    {
                        float a = turn + k * .5f + i * Mathf.PI * 2 / sides, r = wide * (i % 2 == 0 ? 1.08f : .76f);
                        return at + new Vector3(lean * y0 + Mathf.Sin(a) * r, y0 + (i % 2 == 0 ? -.05f : .05f) * height * .5f, Mathf.Cos(a) * r);
                    }
                    for (int i = 0; i < sides; i++)
                    {
                        Vector3 a = Skirt(i), b = Skirt((i + 1) % sides);
                        Tri(a, b, top, Color.Lerp(dark, light, .55f), Color.Lerp(dark, light, .55f), light, at + new Vector3(lean * y0, y0, 0));
                        Tri(a, b, heart, dark * .55f, heart + Vector3.up * 5);
                    }
                }
            }

            public void Oak(Vector3 at, float height, Color high, Color low)
            {
                var fork = at + new Vector3(Range(-.12f, .12f), height * .48f, Range(-.1f, .1f));
                Tube(new[] { at, at + (fork - at) * .3f, fork }, new[] { height * .13f, height * .075f, height * .06f }, 7, Rgb(78, 52, 46), Rgb(124, 84, 58));
                Blob(fork + Vector3.up * height * .22f, new Vector3(.34f, .28f, .32f) * height, .22f, high, low);
                Blob(fork + new Vector3(-.24f, .08f, -.04f) * height, new Vector3(.21f, .17f, .20f) * height, .22f, high, low);
                Blob(fork + new Vector3(.25f, .11f, .02f) * height, new Vector3(.20f, .17f, .19f) * height, .22f, high, low);
                Blob(fork + new Vector3(.02f, .05f, -.22f) * height, new Vector3(.18f, .14f, .16f) * height, .22f, high, low);
            }

            public void Mushroom(Vector3 at, float height, float cap, Color color)
            {
                var lean = new Vector3(Range(-.12f, .12f), 0, Range(-.06f, .06f)) * height;
                var under = at + lean + Vector3.up * height * .66f;
                Tube(new[] { at, at + lean * .4f + Vector3.up * height * .3f, under }, new[] { cap * .34f, cap * .22f, cap * .26f }, 8, Rgb(206, 178, 150), Rgb(250, 234, 206));
                const int sides = 14;
                float[] rings = { 1f, .97f, .74f, .40f }, rise = { 0f, .20f, .58f, .82f };
                float tall = height * .36f;
                Vector3 P(int k, int i) { float a = i * Mathf.PI * 2 / sides; return under + new Vector3(Mathf.Sin(a) * rings[k] * cap, rise[k] * tall, Mathf.Cos(a) * rings[k] * cap); }
                var middle = under + Vector3.up * tall * .3f;
                for (int i = 0; i < sides; i++)
                {
                    for (int k = 0; k + 1 < rings.Length; k++)
                    {
                        Color a = Color.Lerp(color * .80f, color, k / 2f), b = Color.Lerp(color * .80f, Color.Lerp(color, Color.white, .12f), (k + 1) / 2f);
                        Tri(P(k, i), P(k, i + 1), P(k + 1, i + 1), a, a, b, middle);
                        Tri(P(k, i), P(k + 1, i + 1), P(k + 1, i), a, b, b, middle);
                    }
                    Tri(P(3, i), P(3, i + 1), under + Vector3.up * tall * .9f, Color.Lerp(color, Color.white, .14f), middle);
                    Tri(P(0, i), P(0, i + 1), under + Vector3.up * tall * .12f, i % 2 == 0 ? Rgb(222, 184, 156) : Rgb(188, 146, 128), middle + Vector3.up * 5);
                }
                // white spots, flat on the cap
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4f + Range(-.2f, .2f), r = i == 0 ? .05f : Mathf.Lerp(.36f, .84f, (i - 1) / 7f);
                    float y = r < .40f ? Mathf.Lerp(.9f, .82f, r / .4f) : r < .74f ? Mathf.Lerp(.82f, .58f, (r - .4f) / .34f) : Mathf.Lerp(.58f, .20f, (r - .74f) / .23f);
                    var spot = under + new Vector3(Mathf.Sin(a) * r * cap, y * tall, Mathf.Cos(a) * r * cap);
                    var n = (spot - (under - Vector3.up * tall * .25f)).normalized;
                    var u = Vector3.Cross(n, Vector3.right).normalized;
                    var v = Vector3.Cross(n, u);
                    float s = cap * Range(.10f, .17f);
                    for (int k = 0; k < 7; k++)
                    {
                        float p = k * .8976f, q = (k + 1) * .8976f;
                        Tri(spot + n * .035f, spot + n * .012f + (u * Mathf.Cos(p) + v * Mathf.Sin(p)) * s, spot + n * .012f + (u * Mathf.Cos(q) + v * Mathf.Sin(q)) * s, Rgb(255, 242, 224), middle);
                    }
                }
            }

            /// <summary>Tiny mushrooms that shine: full colour, no shade.</summary>
            public void Glow(Vector3 at, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    var p = at + new Vector3(Range(-.4f, .4f), 0, Range(-.3f, .3f));
                    float h = Range(.22f, .42f), r = h * .55f;
                    Tube(new[] { p, p + Vector3.up * h }, new[] { r * .28f, r * .2f }, 5, Rgb(120, 200, 200), Rgb(190, 250, 240));
                    int first = _colors.Count;
                    Blob(p + Vector3.up * h, new Vector3(r, r * .8f, r), 0, Rgb(150, 255, 236), Rgb(64, 214, 208), -.12f);
                    for (int k = first; k < _colors.Count; k++) _colors[k] = Color.Lerp(_colors[k], Rgb(140, 255, 232), .6f);
                }
            }

            /// <summary>A grey stone with moss on top.</summary>
            public void Rock(Vector3 at, Vector3 size)
            {
                int first = _points.Count;
                Blob(at + Vector3.up * size.y * .35f, size, .34f, Rgb(124, 138, 152), Rgb(74, 86, 108), -.6f);
                for (int i = first; i < _points.Count; i += 3)
                {
                    var n = Vector3.Cross(_points[i + 1] - _points[i], _points[i + 2] - _points[i]).normalized;
                    if (Mathf.Abs(n.y) < .72f || (_points[i].y + _points[i + 1].y + _points[i + 2].y) / 3 < at.y + size.y * .5f) continue;
                    for (int k = 0; k < 3; k++) _colors[i + k] = Rgb(118, 178, 82);
                }
            }

            public void Fern(Vector3 at, float size)
            {
                int fronds = 9;
                float turn = Range(0, 6);
                for (int i = 0; i < fronds; i++)
                {
                    float a = turn + i * 6.283f / fronds + Range(-.2f, .2f), length = size * Range(.85f, 1.1f);
                    var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var side = new Vector3(way.z, 0, -way.x);
                    const int parts = 5;
                    Vector3 Rib(float t) => at + way * (length * (t * .95f)) + Vector3.up * (length * (.95f * t - .78f * t * t) + .03f);
                    Color low = Rgb(30, 104, 74), high = Rgb(128, 198, 88);
                    for (int k = 0; k < parts; k++)
                    {
                        // each pair of leaflets is a triangle that points outwards
                        float t0 = k / (float)parts, t1 = (k + 1.25f) / parts, wide = length * .30f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(.22f + t0 * .72f));
                        Color ca = Color.Lerp(low, high, t0), cb = Color.Lerp(low, high, Mathf.Min(1, t1));
                        var tip = Rib(Mathf.Min(1, t1)) - Vector3.up * wide * .22f;
                        Tri(Rib(t0), Rib(Mathf.Min(1, t0 + .24f)), tip + side * wide, ca, ca, cb, Vector3.zero);
                        Tri(Rib(t0), Rib(Mathf.Min(1, t0 + .24f)), tip - side * wide, ca * .86f, ca * .86f, cb * .86f, Vector3.zero);
                    }
                }
            }

            public void Tuft(Vector3 at, float size, int blades, Color low, Color high)
            {
                for (int i = 0; i < blades; i++)
                {
                    float a = i * 6.283f / blades + Range(-.4f, .4f);
                    var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var side = new Vector3(way.z, 0, -way.x) * size * .16f;
                    var root = at + way * size * .12f;
                    Tri(root - side, root + side, root + way * size * Range(.25f, .55f) + Vector3.up * size * Range(.8f, 1.15f), low, low, high, Vector3.zero);
                }
            }

            public void Flower(Vector3 at, Color color)
            {
                float h = Range(.22f, .38f), r = Range(.10f, .15f);
                Tuft(at, h * .8f, 4, Rgb(48, 118, 72), Rgb(108, 176, 84));
                var top = at + Vector3.up * h;
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.2566f;
                    Vector3 Dir(float t) => new Vector3(Mathf.Sin(t), .25f, Mathf.Cos(t));
                    Tri(top, top + Dir(a - .5f) * r, top + Dir(a + .5f) * r, color, Vector3.zero);
                }
                Blob(top + Vector3.up * .02f, Vector3.one * r * .36f, 0, Rgb(255, 206, 74), Rgb(240, 150, 50));
            }

            /// <summary>A fallen trunk with rings on its cut end and moss on its back.</summary>
            public void Log(Vector3 from, Vector3 to, float radius)
            {
                var path = new[] { from, Vector3.Lerp(from, to, .33f) + Vector3.up * .03f, Vector3.Lerp(from, to, .66f), to };
                int first = _points.Count;
                Tube(path, new[] { radius, radius * .94f, radius * .97f, radius * .9f }, 11, Rgb(124, 84, 60), Rgb(104, 70, 54));
                for (int i = first; i < _points.Count; i += 3)
                {
                    var c = (_points[i] + _points[i + 1] + _points[i + 2]) / 3;
                    float along = Vector3.Dot(c - from, (to - from).normalized) / (to - from).magnitude;
                    var axis = Vector3.Lerp(from, to, along);
                    if (c.y - axis.y > radius * .62f && along > .3f) for (int k = 0; k < 3; k++) _colors[i + k] = Rgb(112, 174, 80) * (i % 2 == 0 ? 1f : .93f) + new Color(0, 0, 0, 1);
                }
                var way = (from - to).normalized;
                var u = Vector3.Cross(way, Vector3.up).normalized;
                var v = Vector3.Cross(way, u);
                float[] rings = { 1f, .82f, .56f, .3f, 0f };
                Color[] tone = { Rgb(122, 80, 56), Rgb(226, 182, 126), Rgb(196, 146, 96), Rgb(232, 190, 134) };
                for (int k = 0; k + 1 < rings.Length; k++)
                    for (int i = 0; i < 11; i++)
                    {
                        Vector3 P(float r, int n) { float a = n * Mathf.PI * 2 / 11; return from + way * (.02f + .02f * k) + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius * r; }
                        Tri(P(rings[k], i), P(rings[k], i + 1), P(rings[k + 1], i + 1), tone[k], to);
                        if (rings[k + 1] > 0) Tri(P(rings[k], i), P(rings[k + 1], i + 1), P(rings[k + 1], i), tone[k], to);
                    }
                // a stub of a branch
                var knot = Vector3.Lerp(from, to, .55f);
                Tube(new[] { knot, knot + new Vector3(-.1f, radius * 1.5f, -.3f) }, new[] { radius * .26f, radius * .17f }, 6, Rgb(110, 74, 54), Rgb(140, 98, 68));
            }

            public void Lily(Vector3 at, float r, bool bloom)
            {
                float turn = Range(0, 6);
                for (int i = 0; i < 11; i++)
                {
                    // a slice is missing
                    float a = turn + i * .52f, b = turn + (i + 1) * .52f;
                    Tri(at, at + new Vector3(Mathf.Sin(a) * r, .015f, Mathf.Cos(a) * r), at + new Vector3(Mathf.Sin(b) * r, .015f, Mathf.Cos(b) * r), i % 2 == 0 ? Rgb(82, 168, 92) : Rgb(98, 184, 98), Vector3.zero);
                }
                if (!bloom) return;
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * .8976f + ring * .45f, s = r * (ring == 0 ? .52f : .34f), up = ring == 0 ? .10f : .2f;
                        Vector3 way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), side = new Vector3(way.z, 0, -way.x) * s * .32f, foot = at + Vector3.up * .03f;
                        Tri(foot, foot + way * s * .55f - side + Vector3.up * up * .7f, foot + way * s + Vector3.up * up, Rgb(255, 154, 190), Vector3.zero);
                        Tri(foot, foot + way * s * .55f + side + Vector3.up * up * .7f, foot + way * s + Vector3.up * up, Rgb(255, 184, 208), Vector3.zero);
                    }
                Blob(at + Vector3.up * .09f, Vector3.one * r * .12f, 0, Rgb(255, 224, 110), Rgb(246, 172, 66));
            }
        }
    }
}
