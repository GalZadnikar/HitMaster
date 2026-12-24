using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    public static class HeroDesign
    {
        const string Root = "Assets/_Project/Art/Resources/HeroDesign/";
        static readonly string[] Parts = { "MainBody01", "MainBody02", "MainBody03", "MainBody04", "MainBody05", "MainBody06",
            "Bodypart02", "Bodypart03", "Bodypart04", "Bodypart05", "Bodypart08", "Bodypart09" };
        static readonly string[] Props = { "Chopper", "Blaze", "Boomer", "Prism", "Bombo", "Frost", "Ember", "Facet", "Flake" };

        static SkinnedMeshRenderer[] Originals() => AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Prefabs/Fighter_Player.prefab").GetComponentsInChildren<SkinnedMeshRenderer>(true);

        [MenuItem("HitMaster/Art/Export rest meshes for Blender")]
        public static void Export()
        {
            foreach (var r in Originals().Where(x => Parts.Contains(x.name)))
            {
                var mesh = r.sharedMesh;
                File.WriteAllLines($"Temp/{r.name}.xyz", mesh.vertices.Select(v =>
                    FormattableString.Invariant($"{v.x:R} {v.y:R} {v.z:R}")));
                File.WriteAllText($"Temp/{r.name}.tri", string.Join(" ", mesh.triangles));
            }
        }

        static T Save<T>(T item, string path) where T : Object
        {
            item.name = Path.GetFileNameWithoutExtension(path);
            var old = AssetDatabase.LoadAssetAtPath<T>(Root + path);
            if (!old)
            {
                AssetDatabase.CreateAsset(item, Root + path);
                return item;
            }
            EditorUtility.CopySerialized(item, old);
            Object.DestroyImmediate(item);
            EditorUtility.SetDirty(old);
            AssetDatabase.SaveAssetIfDirty(old);
            return old;
        }

        static Vector3 Point(string[] v) => new Vector3(float.Parse(v[0], CultureInfo.InvariantCulture),
            float.Parse(v[1], CultureInfo.InvariantCulture), float.Parse(v[2], CultureInfo.InvariantCulture));

        [MenuItem("HitMaster/Art/Import Blender hero designs")]
        public static void Import()
        {
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();
            foreach (var r in Originals().Where(x => Parts.Contains(x.name)))
            {
                var mesh = Object.Instantiate(r.sharedMesh);
                var points = File.ReadAllLines($"Temp/{r.name}.shape").Select(line => Point(line.Split(' '))).ToArray();
                if (points.Length != mesh.vertexCount) throw new InvalidDataException(r.name);
                mesh.vertices = points;
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                Save(mesh, r.name + ".asset");
            }
            var palette = new Texture2D(16, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var colors = new System.Collections.Generic.List<string>();
            foreach (var name in Props)
            {
                var data = File.ReadAllLines($"Temp/{name}.prop").Select(line => line.Split(' ')).ToArray();
                var mesh = new Mesh { vertices = data.Select(Point).ToArray() };
                mesh.uv = data.Select(v => {
                    if (!colors.Contains(v[3]))
                    {
                        if (colors.Count >= palette.width || !ColorUtility.TryParseHtmlString("#" + v[3], out Color color))
                            throw new InvalidDataException(v[3]);
                        palette.SetPixel(colors.Count, 0, color);
                        colors.Add(v[3]);
                    }
                    return new Vector2((colors.IndexOf(v[3]) + .5f) / palette.width, .5f);
                }).ToArray();
                mesh.triangles = Enumerable.Range(0, data.Length).Reverse().ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Save(mesh, name + ".asset");
            }
            palette.Apply();
            var mat = new Material(Shader.Find("HitMaster/League"));
            mat.SetTexture("_BaseMap", Save(palette, "Palette.asset"));
            Save(mat, "Matte.mat");
            GripAndInk();
        }

        // ---------------------------------------------------------------- hands that hold things

        /// <summary>Blend shapes on every hero body: the claws close around a handle, cup a ball, or hold a box that stands on the palm.</summary>
        public const string HandleShape = "GripHandle", CupShape = "GripCup", CrateShape = "GripCrate";

        /// <summary>
        /// Adds the two grip shapes to the hero bodies and gives the matte props (bomb, boomerang) the same cel
        /// shading and ink outline as the characters. Runs at the end of the Blender import; safe to run again.
        /// </summary>
        [MenuItem("HitMaster/Art/Add hand grips and prop outlines")]
        public static void GripAndInk()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "Matte.mat");
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Palette.asset");
            mat.shader = Shader.Find("HitMaster/League");
            mat.shaderKeywords = new string[0];
            mat.SetTexture("_BaseMap", palette);
            mat.SetFloat("_SmoothHull", 1);
            mat.SetFloat("_Width", .024f);
            mat.SetFloat("_Accent", 0);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            foreach (string prop in new[] { "Boomer", "Bombo" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + prop + ".asset");
                WeldNormals(mesh);
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            InkEveryPart();
            foreach (var r in Originals().Where(x => x.name.StartsWith("MainBody")))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + r.name + ".asset");
                if (!mesh) continue;
                mesh.ClearBlendShapes();
                AddGrip(mesh, r.bones, HandleShape);
                AddGrip(mesh, r.bones, CupShape);
                AddGrip(mesh, r.bones, CrateShape);
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
        }

        /// <summary>
        /// Smooth outline directions for every part of the roster (hats, eyes, tails...), kept in our own copies of the
        /// meshes, and the outline switched to them on the character materials.
        /// </summary>
        static void InkEveryPart()
        {
            var roster = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include);
            if (!roster) return;
            var worn = new System.Collections.Generic.HashSet<string>(roster.list.SelectMany(d => d.lookParts));
            foreach (var r in Originals().Where(x => worn.Contains(x.name)))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + r.name + ".asset");
                if (!mesh)
                {
                    mesh = Object.Instantiate(r.sharedMesh);
                    mesh.name = r.name;
                    AssetDatabase.CreateAsset(mesh, Root + r.name + ".asset");
                }
                WeldNormals(mesh);
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            const string art = "Assets/_Project/Art/Breakwater/";
            foreach (string name in new[] { "Azure Body", "Azure Details", "Flare Body", "Flare Details", "LeagueUI/Headgear" })
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(art + name + ".mat");
                if (!mat) continue;
                mat.SetFloat("_SmoothHull", 1);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
        }

        /// <summary>The same for single parts of a new hero, taken from the fighter in the open scene.</summary>
        internal static void InkParts(params string[] names)
        {
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            if (!match || !match.player || !match.player.visual) return;
            foreach (var r in match.player.visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x => names.Contains(x.name)))
            {
                if (!r.sharedMesh || AssetDatabase.LoadAssetAtPath<Mesh>(Root + r.name + ".asset")) continue;
                var mesh = Object.Instantiate(r.sharedMesh);
                WeldNormals(mesh);
                Save(mesh, r.name + ".asset");
            }
        }

        /// <summary>Smooth outline directions in the tangents, so the ink hull has no gaps at hard edges.</summary>
        internal static void WeldNormals(Mesh mesh)
        {
            var points = mesh.vertices;
            var normals = mesh.normals;
            var sums = new System.Collections.Generic.Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 5000);
            for (int i = 0; i < points.Length; i++)
            {
                var key = Key(points[i]);
                sums.TryGetValue(key, out var sum);
                sums[key] = sum + normals[i];
            }
            mesh.tangents = points.Select((p, i) => {
                var n = sums[Key(p)];
                n = n.sqrMagnitude > .0001f ? n.normalized : normals[i];
                return new Vector4(n.x, n.y, n.z, 1);
            }).ToArray();
        }

        /// <summary>
        /// The claws are four loose pieces on each hand. In the hand's own space (front = out of the palm,
        /// outward = away from the body, up) three of them are fingers and the innermost one is the thumb.
        /// </summary>
        static void AddGrip(Mesh mesh, Transform[] bones, string shape)
        {
            var points = mesh.vertices;
            var weights = mesh.boneWeights;
            var binds = mesh.bindposes;
            var group = Pieces(points, mesh.triangles);
            var delta = new Vector3[points.Length];
            foreach (string hand in new[] { "hand_r" })    // props are held in the right hand; the free one stays open
            {
                int bone = Array.FindIndex(bones, b => b && b.name == hand);
                float side = hand == "hand_r" ? 1 : -1;     // the left hand's axes all point the other way
                var toHand = binds[bone];
                var fromHand = toHand.inverse;
                var pieces = Enumerable.Range(0, points.Length).Where(i => weights[i].boneIndex0 == bone).GroupBy(i => group[i])
                    .Select(g => {
                        var local = g.Select(i => toHand.MultiplyPoint3x4(points[i]) * side).ToArray();
                        var box = new Bounds(local[0], Vector3.zero);
                        foreach (var p in local) box.Encapsulate(p);
                        return new { index = g.ToArray(), local, box };
                    }).OrderBy(g => g.box.size.sqrMagnitude).ToArray();
                float palm = pieces.Last().box.extents.y;   // hero hands differ in size
                var claws = pieces.Take(4).OrderBy(g => g.box.center.y).ToArray();
                var fingers = claws.Skip(1).OrderByDescending(g => g.box.center.z).ToArray();
                for (int k = 0; k < 4; k++)
                {
                    bool thumb = k == 3;
                    var claw = thumb ? claws[0] : fingers[k];
                    HeldWeapon.Claw(shape == CupShape ? HoldStyle.Cup : shape == CrateShape ? HoldStyle.Crate : HoldStyle.Handle, thumb ? -1 : k, palm, out var center, out var stretch, out var turn);
                    for (int i = 0; i < claw.index.Length; i++)
                    {
                        var p = center + turn * Vector3.Scale(claw.local[i] - claw.box.center, stretch);
                        delta[claw.index[i]] = fromHand.MultiplyPoint3x4(p * side) - points[claw.index[i]];
                    }
                }
            }
            mesh.AddBlendShapeFrame(shape, 100, delta, null, null);
        }

        /// <summary>Which connected piece each vertex belongs to.</summary>
        static int[] Pieces(Vector3[] points, int[] triangles)
        {
            var parent = Enumerable.Range(0, points.Length).ToArray();
            int Find(int i)
            {
                while (parent[i] != i) i = parent[i] = parent[parent[i]];
                return i;
            }
            var seen = new System.Collections.Generic.Dictionary<Vector3, int>();
            for (int i = 0; i < points.Length; i++)
                if (seen.TryGetValue(points[i], out int twin)) parent[Find(i)] = Find(twin);
                else seen[points[i]] = i;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                parent[Find(triangles[t])] = Find(triangles[t + 1]);
                parent[Find(triangles[t + 1])] = Find(triangles[t + 2]);
            }
            return parent.Select((_, i) => Find(i)).ToArray();
        }
    }
}
