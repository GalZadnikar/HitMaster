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
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetTexture("_BaseMap", Save(palette, "Palette.asset"));
            mat.SetFloat("_Smoothness", .12f);
            mat.SetFloat("_SpecularHighlights", 0);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            Save(mat, "Matte.mat");
        }
    }
}
