using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The bonus box as a power cube (24 Dec 2026, the user's pick): coloured glass with the bonus's sign floating in it.
    // Numbers changed in the Inspector of the prefab are kept. Run it again when a bonus or a hero gets a new icon.
    public static partial class HitMasterBuilder
    {
        internal const string CubePrefab = "Assets/_Project/Art/Breakwater/Power Cube.prefab";
        const string CubeArt = "Assets/_Project/Art/Breakwater/";
        const float CubeSide = 1.12f, CubeRound = .21f, SignSide = .73f;    // metres

        [MenuItem("HitMaster/Build Bonus Box (power cube)")]
        public static void BuildPowerCube()
        {
            var director = Object.FindFirstObjectByType<ArenaDirector>(FindObjectsInactive.Include);
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (Application.isPlaying || !director || !feel) { Debug.LogWarning("Open the Breakwater scene (not in Play mode) first."); return; }
            var old = AssetDatabase.LoadAssetAtPath<BonusBox>(CubePrefab);
            var kept = old ? old : director.boxPrefab;      // health, lifetime and so on, the first time those of the chest

            var root = new GameObject("Power Cube");
            var box = root.AddComponent<BonusBox>();
            if (kept) EditorUtility.CopySerialized(kept, box);
            if (!old) { box.spinSpeed = 16f; box.bob = .045f; }
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var glass = HazardPart(visual, "Glass", CubeMesh(), CubeMaterial(CubeSigns(feel)), true);
            glass.transform.localPosition = Vector3.up * PowerCube.Middle;
            box.visual = visual;
            box.body = glass;
            box.looks = new GameObject[0];
            box.lookColors = new Color[0];
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, CubePrefab);
            Object.DestroyImmediate(root);

            director.boxPrefab = prefab.GetComponent<BonusBox>();
            feel.boxBreakVfx = CubeVfx();
            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(feel);
            EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Power cube built.");
        }

        static Material CubeMaterial(Texture2D signs)
        {
            const string path = CubeArt + "Power Cube.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(Shader.Find("HitMaster/Power Cube")), path);
            mat.shader = Shader.Find("HitMaster/Power Cube");
            mat.SetFloat("_Half", CubeSide / 2);
            mat.SetTexture("_Sign", signs);
            mat.SetTexture("_Cracks", AsDistances(CubeArt + "CubeCracks.png"));
            mat.SetFloat("_SignSize", SignSide * SignCell / (SignCell - 2f * SignRoom));
            mat.SetFloat("_Spread", 2f * SignReach / SignCell);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        const int SignCell = 96, SignRoom = 14;     // pixels of one sign in the texture, and how many of them stay empty at each side
        const float SignReach = 12f;                // so many pixels from the edge of a sign the distances go on

        /// <summary>
        /// All signs side by side, not as pictures but as distances to their edge: so they are smooth at every size, and one look
        /// into the texture gives the sign and the ink around it. Places nobody uses show the star of a special bonus.
        /// </summary>
        static Texture2D CubeSigns(GameFeel feel)
        {
            const string path = CubeArt + "CubeSigns.png";
            const int wide = PowerCube.Across * SignCell, high = PowerCube.Down * SignCell;
            var bonus = feel.itemTagPrefab.bonusIcons;
            var heroes = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include).list;
            var made = new System.Collections.Generic.Dictionary<Sprite, float[]>();
            var pixels = new Color32[wide * high];
            for (int k = 0; k < PowerCube.Across * PowerCube.Down; k++)
            {
                int hero = k - PowerCube.FirstHero;
                var icon = k < bonus.Length ? bonus[k] : hero >= 0 && hero < heroes.Length && heroes[hero].specialIcon ? heroes[hero].specialIcon : bonus[(int)BonusType.Special];
                if (!made.TryGetValue(icon, out var far)) made[icon] = far = SignField(icon);
                int x0 = k % PowerCube.Across * SignCell, y0 = k / PowerCube.Across * SignCell;
                for (int i = 0; i < far.Length; i++)
                {
                    byte v = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(.5f + far[i] / (2 * SignReach)));
                    pixels[(y0 + i / SignCell) * wide + x0 + i % SignCell] = new Color32(v, v, v, 255);
                }
            }
            var picture = new Texture2D(wide, high, TextureFormat.RGBA32, false, true);
            picture.SetPixels32(pixels);
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            return AsDistances(path);
        }

        /// <summary>A grey picture that holds distances: one channel, just the numbers in it.</summary>
        static Texture2D AsDistances(string path)
        {
            AssetDatabase.ImportAsset(path);
            var import = (TextureImporter)AssetImporter.GetAtPath(path);
            import.textureType = TextureImporterType.SingleChannel;
            var set = new TextureImporterSettings();
            import.ReadTextureSettings(set);
            set.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            import.SetTextureSettings(set);
            import.sRGBTexture = false;
            import.mipmapEnabled = true;
            import.npotScale = TextureImporterNPOTScale.None;
            import.wrapMode = TextureWrapMode.Clamp;
            import.textureCompression = TextureImporterCompression.Uncompressed;
            import.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>For every pixel of a sign's place: how far it lies inside the sign (negative: outside), in pixels.</summary>
        static float[] SignField(Sprite icon)
        {
            // the icon four times as sharp as needed, with the empty room around it; on the graphics card, so it need not be readable
            const int fine = 4, n = SignCell * fine;
            var small = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var before = RenderTexture.active;
            var r = icon.textureRect;
            float w = icon.texture.width, h = icon.texture.height, room = SignRoom / (float)(SignCell - 2 * SignRoom);
            var scale = new Vector2(r.width / w * (1 + 2 * room), r.height / h * (1 + 2 * room));
            var wrap = icon.texture.wrapMode;
            icon.texture.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(icon.texture, small, scale, new Vector2(r.x / w - r.width / w * room, r.y / h - r.height / h * room));
            icon.texture.wrapMode = wrap;
            RenderTexture.active = small;
            var read = new Texture2D(n, n, TextureFormat.RGBA32, false, true);
            read.ReadPixels(new Rect(0, 0, n, n), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(small);
            var seen = read.GetPixels32();
            Object.DestroyImmediate(read);

            // smooth away the steps of the picture's own pixels, then in or out
            int edge = SignRoom * fine;
            var soft = new float[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    soft[y * n + x] = x < edge || y < edge || x >= n - edge || y >= n - edge ? 0 : seen[y * n + x].a / 255f;
            for (int turn = 0; turn < 2; turn++) { soft = Smeared(soft, n, 1, 5); soft = Smeared(soft, n, n, 5); }
            var inside = new bool[n * n];
            for (int i = 0; i < inside.Length; i++) inside[i] = soft[i] > .5f;

            // in every row: how far to the next pixel that is different; then the shortest way over the rows around
            int most = Mathf.CeilToInt(SignReach * fine) + 2;
            var side = new int[n * n];
            for (int y = 0; y < n; y++)
            {
                int far = most;
                for (int x = 0; x < n; x++) side[y * n + x] = far = x > 0 && inside[y * n + x] != inside[y * n + x - 1] ? 1 : Mathf.Min(most, far + 1);
                far = most;
                for (int x = n - 1; x >= 0; x--)
                {
                    far = x < n - 1 && inside[y * n + x] != inside[y * n + x + 1] ? 1 : Mathf.Min(most, far + 1);
                    side[y * n + x] = Mathf.Min(side[y * n + x], far);
                }
            }
            var field = new float[SignCell * SignCell];
            for (int cy = 0; cy < SignCell; cy++)
                for (int cx = 0; cx < SignCell; cx++)
                {
                    float sum = 0;
                    for (int k = 0; k < 4; k++)     // the four pixels in the middle
                    {
                        int x = cx * fine + 1 + k % 2, y = cy * fine + 1 + k / 2;
                        bool here = inside[y * n + x];
                        float best = most * most;
                        for (int d = -most; d <= most; d++)
                        {
                            int row = y + d;
                            if (row < 0 || row >= n) continue;
                            int across = inside[row * n + x] != here ? 0 : side[row * n + x];
                            best = Mathf.Min(best, d * d + across * across);
                        }
                        sum += (Mathf.Sqrt(best) - .5f) * (here ? 1 : -1);
                    }
                    field[cy * SignCell + cx] = sum / 4 / fine;
                }
            return field;
        }

        static float[] Smeared(float[] from, int n, int step, int radius)
        {
            var to = new float[from.Length];
            for (int i = 0; i < from.Length; i++)
            {
                int at = step == 1 ? i % n : i / n;
                float sum = 0;
                for (int d = -radius; d <= radius; d++) sum += at + d < 0 || at + d >= n ? 0 : from[i + d * step];
                to[i] = sum / (2 * radius + 1);
            }
            return to;
        }

        /// <summary>A cube with round edges around the origin, normals smooth over the edges and straight on the sides.</summary>
        static Mesh CubeMesh()
        {
            const int seg = 3, n = seg * 2 + 2;
            const float h = CubeSide / 2, r = CubeRound;
            var line = new float[n];
            for (int i = 0; i <= seg; i++)
            {
                float v = h - r + r * Mathf.Tan(Mathf.PI / 4 * i / seg);
                line[seg + 1 + i] = v;
                line[seg - i] = -v;
            }
            var points = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            var core = Vector3.one * (h - r);
            for (int axis = 0; axis < 3; axis++)
                foreach (int side in new[] { 1, -1 })
                {
                    int first = points.Count;
                    for (int i = 0; i < n; i++)
                        for (int j = 0; j < n; j++)
                        {
                            var p = Vector3.zero;
                            p[axis] = h * side;
                            p[(axis + 1) % 3] = line[i];
                            p[(axis + 2) % 3] = line[j];
                            var inner = Vector3.Max(-core, Vector3.Min(core, p));
                            var outward = (p - inner).normalized;
                            points.Add(inner + outward * r);
                            normals.Add(outward);
                        }
                    for (int i = 0; i < n - 1; i++)
                        for (int j = 0; j < n - 1; j++)
                        {
                            int a = first + i * n + j, b = a + n;
                            // Unity's front is clockwise
                            tris.AddRange(side > 0 ? new[] { a, b, b + 1, a, b + 1, a + 1 } : new[] { a, b + 1, b, a, a + 1, b + 1 });
                        }
                }
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            // front faces must look outwards, whichever way the axes turn
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = points[t[i]], b = points[t[i + 1]], c = points[t[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            mesh.triangles = t;
            mesh.RecalculateBounds();
            return Saved(mesh, "Power Cube");
        }

        /// <summary>It breaks: splinters in its colour and a few white ones fly off, stars light up.</summary>
        static GameObject CubeVfx()
        {
            const string name = "VFX_Cube_Break";
            var root = NewSystem(name, null, ToonSprite("sparkle2"), false);
            var m = root.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.3f, .55f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 4.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(.35f, .85f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            m.startColor = Color.white;
            Burst(root, 9);
            Cone(root, 70, .3f, new Vector3(-90, 0, 0));
            Drag(root, .6f, .1f);
            SizeOverLife(root, new Keyframe(0, .4f), new Keyframe(.2f, 1), new Keyframe(1, 0));
            Splinters("Tint splinters", root.transform, 16, .26f, .58f, 6.4f);
            Splinters("White splinters", root.transform, 6, .16f, .30f, 7.4f);
            StopWhenDone(root);
            return SaveVfx(root.gameObject, name);
        }

        static void Splinters(string name, Transform parent, int count, float small, float large, float speed)
        {
            const string path = CubeArt + "Cube Shard.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(Shader.Find("HitMaster/Cube Shard")), path);
            var ps = NewSystem(name, parent, mat, false);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(small, large);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.startColor = Color.white;
            main.gravityModifier = 1.8f;
            Burst(ps, count);
            var from = ps.shape;
            from.enabled = true;
            from.shapeType = ParticleSystemShapeType.Sphere;    // out of the whole cube, a little more upwards
            from.radius = .42f;
            var up = ps.velocityOverLifetime;
            up.enabled = true;
            up.space = ParticleSystemSimulationSpace.World;
            up.y = new ParticleSystem.MinMaxCurve(1.8f);
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-9, 9);
            SizeOverLife(ps, new Keyframe(0, 1), new Keyframe(.65f, 1), new Keyframe(1, 0));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.SetMeshes(new[] { Shard(0), Shard(1), Shard(2) });
            r.alignment = ParticleSystemRenderSpace.World;
            r.enableGPUInstancing = false;      // the shader reads the colour of a particle from its corners
        }

        /// <summary>A splinter: a ring of corners, and the same ring smaller in front and behind. About one metre wide.</summary>
        static Mesh Shard(int kind)
        {
            float[] far = kind == 0 ? new[] { .62f, .40f, .55f } : kind == 1 ? new[] { .58f, .36f, .60f, .38f } : new[] { .46f, .60f, .38f, .52f, .42f };
            int n = far.Length;
            var points = new Vector3[n * 3];
            var normals = new Vector3[n * 3];
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i < n; i++)
            {
                float a = (i + .22f * Mathf.Sin(i * 2.7f + kind)) / n * Mathf.PI * 2;
                var p = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * far[i];
                points[i] = p;
                points[n + i] = p * .62f + Vector3.forward * .13f;
                points[2 * n + i] = p * .62f + Vector3.back * .13f;
                normals[i] = p.normalized;
                normals[n + i] = (p.normalized + Vector3.forward).normalized;
                normals[2 * n + i] = (p.normalized + Vector3.back).normalized;
            }
            void Side(int a, int b, int c)      // looks away from the middle, whichever way round it is given
            {
                bool right = Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), points[a] + points[b] + points[c]) > 0;
                tris.AddRange(right ? new[] { a, b, c } : new[] { a, c, b });
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Side(i, j, n + i); Side(j, n + j, n + i);
                Side(i, j, 2 * n + i); Side(j, 2 * n + j, 2 * n + i);
                if (i > 1) { Side(n, n + i - 1, n + i); Side(2 * n, 2 * n + i - 1, 2 * n + i); }
            }
            var mesh = new Mesh { vertices = points, normals = normals };
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            return Saved(mesh, "Cube Shard " + (kind + 1));
        }

        static Mesh Saved(Mesh mesh, string name)
        {
            string path = CubeArt + name + ".asset";
            mesh.name = name;
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, old);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(old);
            return old;
        }
    }
}
