using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// What was sculpted for a hero outside of Unity (Tools/HeroSculpt, see the README there): the pieces he wears, the shape of his
    /// body, and things for the hand. This reads the text files and makes meshes of them. Their colours go into the palette that is in
    /// use (SkinClay), so sculpted and clay pieces share one material.
    /// </summary>
    internal class HeroSculpt
    {
        const string Dir = "Tools/HeroSculpt/models/";

        internal class Piece
        {
            /// <summary>'bone' is the bone it is fixed to, "cloth" when it bends with the body, or "prop" when it isn't worn at all.</summary>
            public string name, bone;
            /// <summary>Where its own middle is on the hero (wings turn around it).</summary>
            public Vector3 hinge;
            public Vector3[] points, normals;
            public Vector2[] uv;
            public BoneWeight[] weights;
            public int[] tris;
            /// <summary>
            /// The black line at every point. '-' behind the colour = none: what lies on a face (an eye, a mouth), its line would float
            /// next to it. '~' = only where it is the edge of the whole body: stripes and collars.
            /// </summary>
            public char[] ink;
            public bool Cloth => bone == "cloth";

            public Mesh Save(string path, Matrix4x4[] bindposes = null)
            {
                var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
                // the monsters are modelled lying down, and cloth lives in their space
                Vector3 Lie(Vector3 p) => Cloth ? new Vector3(p.x, -p.z, p.y) : p;
                mesh.vertices = points.Select(Lie).ToArray();
                mesh.normals = normals.Select(Lie).ToArray();
                mesh.uv = uv;
                mesh.triangles = tris;
                if (Cloth)
                {
                    mesh.boneWeights = weights;
                    mesh.bindposes = bindposes;
                }
                HeroDesign.WeldNormals(mesh);
                var line = mesh.tangents;
                for (int i = 0; i < line.Length; i++)
                {
                    if (ink[i] == '-') line[i] = new Vector4(0, 0, 0, 1);
                    else if (ink[i] == '~')
                    {
                        var side = Lie(new Vector3(points[i].x, 0, points[i].z).normalized);
                        line[i] = new Vector4(side.x, side.y, side.z, 1);
                    }
                }
                mesh.tangents = line;
                mesh.RecalculateBounds();
                return SkinClay.Keep(mesh, path);
            }
        }

        /// <summary>The Party Monster body it was made for, e.g. MainBody05.</summary>
        public readonly string part;
        public readonly List<Piece> pieces = new List<Piece>();
        readonly Dictionary<int, Vector3> _moved = new Dictionary<int, Vector3>();
        readonly string _kept;

        public Piece this[string name] => pieces.First(p => p.name == name);

        public HeroSculpt(string name)
        {
            var lines = File.ReadAllLines(Dir + name + ".txt");
            int at = 0;
            string[] Next() => lines[at++].Split(' ');
            float F(string s, float unit) => int.Parse(s, CultureInfo.InvariantCulture) / unit;
            Vector3 V(string[] a, int from, float unit) => new Vector3(F(a[from], unit), F(a[from + 1], unit), F(a[from + 2], unit));

            var head = Next();
            part = head[1];
            if (head[2] == "1")
                for (int n = int.Parse(lines[at++]); n > 0; n--)
                {
                    var a = Next();
                    _moved[int.Parse(a[0])] = V(a, 1, 10000);
                }
            if (head[3] == "1") _kept = lines[at++];
            for (int n = int.Parse(lines[at++]); n > 0; n--)
            {
                var a = Next();
                int points = int.Parse(a[3]), tris = int.Parse(a[4]);
                var p = new Piece
                {
                    name = a[1], bone = a[2], hinge = V(a, 5, 10000), points = new Vector3[points], normals = new Vector3[points], uv = new Vector2[points], ink = new char[points],
                    weights = new BoneWeight[a[2] == "cloth" ? points : 0], tris = new int[tris * 3],
                };
                for (int i = 0; i < points; i++)
                {
                    var v = Next();
                    p.points[i] = V(v, 0, 10000);
                    p.normals[i] = V(v, 3, 1000).normalized;
                    p.uv[i] = SkinClay.Uv(v[6].TrimEnd('-', '~'));
                    p.ink[i] = v[6][v[6].Length - 1];
                    if (p.Cloth)
                        p.weights[i] = new BoneWeight
                        {
                            boneIndex0 = int.Parse(v[7]), weight0 = F(v[8], 10000), boneIndex1 = int.Parse(v[9]), weight1 = F(v[10], 10000),
                            boneIndex2 = int.Parse(v[11]), weight2 = F(v[12], 10000), boneIndex3 = int.Parse(v[13]), weight3 = F(v[14], 10000),
                        };
                }
                for (int i = 0; i < tris; i++)
                {
                    var t = Next();
                    for (int k = 0; k < 3; k++) p.tris[i * 3 + k] = int.Parse(t[k]);
                }
                pieces.Add(p);
            }
        }

        Mesh Original => AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Resources/HeroDesign/" + part + ".asset");
        public Matrix4x4[] Bindposes => Original.bindposes;

        /// <summary>
        /// His own body, in a folder of its own because the mesh has to be called like the part it replaces: rounder where it was
        /// moved, and without what lies under his clothes. Null when he has the plain one. The grips of the hands stay in it.
        /// </summary>
        public Mesh Body(string folder)
        {
            if (_moved.Count == 0 && _kept == null) return null;
            var mesh = Object.Instantiate(Original);
            mesh.name = part;
            if (_moved.Count > 0)
            {
                var points = mesh.vertices;
                foreach (var m in _moved) points[m.Key] = new Vector3(m.Value.x, -m.Value.z, m.Value.y);
                mesh.vertices = points;
                mesh.RecalculateNormals();
            }
            HeroDesign.WeldNormals(mesh);
            if (_kept != null)
            {
                var tris = mesh.triangles;
                mesh.triangles = Enumerable.Range(0, tris.Length).Where(i => _kept[i / 3] == '1').Select(i => tris[i]).ToArray();
            }
            mesh.RecalculateBounds();
            Directory.CreateDirectory(folder);
            return SkinClay.Keep(mesh, folder + "/" + part + ".asset");
        }
    }
}
