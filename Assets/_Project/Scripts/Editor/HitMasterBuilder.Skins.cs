using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Everything the hero skins are made of, and the list of them (Resources/Skins/SkinBook). Safe to run again: it writes the same
    // assets anew. Pictures and prices changed in the list are kept. The pieces themselves are modelled in HitMasterBuilder.SkinParts.cs.
    //
    // A new skin: one more entry at the end of SkinList2 (HitMasterBuilderSkinPack4.cs), because the order inside a hero is what
    // travels between phones, and the palette of SkinList is full. Then
    // HitMaster > Skins > Build hero skins, and in Play mode HitMaster > Skins > Photograph skins.
    public static partial class HitMasterBuilder
    {
        const string SkinDir = "Assets/_Project/Art/Skins/";
        internal const string SkinCardDir = SkinDir + "Cards/";
        internal const string BookPath = "Assets/_Project/Art/Resources/Skins/SkinBook.asset";
        const string ArtDir = "Assets/_Project/Art/Breakwater/";

        [MenuItem("HitMaster/Skins/Build hero skins")]
        public static void BuildSkins()
        {
            if (Application.isPlaying) { Debug.LogWarning("Leave Play mode to build the skins."); return; }
            foreach (string dir in new[] { SkinDir, SkinCardDir, "Assets/_Project/Art/Resources/Skins/" }) System.IO.Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
            UseClay("Skin");
            HeroDesign.InkParts("Bodypart07", "Mouth01");

            var book = AssetDatabase.LoadAssetAtPath<SkinBook>(BookPath);
            if (!book)
            {
                book = ScriptableObject.CreateInstance<SkinBook>();
                AssetDatabase.CreateAsset(book, BookPath);
            }
            var before = book.list.ToDictionary(s => s.id);
            var list = SkinList();
            SkinClay.SavePalette(SkinDir + "SkinPalette.asset");
            UseClay("Skin2");
            list = list.Concat(SkinList2()).ToArray();
            SkinClay.SavePalette(SkinDir + "Skin2Palette.asset");
            UseClay("Skin");
            foreach (var skin in list)
                if (before.TryGetValue(skin.id, out var old))
                {
                    skin.gems = old.gems;
                    skin.portrait = old.portrait;
                    skin.cardArt = old.cardArt;
                    skin.cardHead = old.cardHead;
                    skin.faceHead = old.faceHead;
                    skin.cardSides = old.cardSides;
                }
            book.list = list;
            EditorUtility.SetDirty(book);
            AssetDatabase.SaveAssets();
            Debug.Log("[HitMaster] " + list.Length + " skins built.");
        }

        static HeroSkin[] SkinList() => new[]
        {
            // ---- Chopper: one of each kind
            CoolChopper(), GrannyChopper(), InkChopper(), BossChopper(),
            // ---- Boomer
            PunkBoomer(), BananaBoomer(), AstroBoomer(),
            // ---- Bombo, Frost
            SantaBombo(), SnowmanFrost(),
            // ---- Blaze, Prism
            MagmaBlaze(), GlitchPrism(),
            // ---- the second pack: two of them only come with the first season pass (see Season.cs)
            ZeusVolt(), DiscoPrism(), PirateBombo(), PenguinFrost(), AbyssGulp(),
            // ---- with the second pack of heroes
            NikolaVolt(), UrchinQuill(),
        };

        // ---------------------------------------------------------------- materials

        static Material _props;
        static string _clay = "Skin";

        /// <summary>
        /// Everything modelled from now on takes its colours from this palette: "Skin" for the skins, "Hero" for heroes that are made of
        /// clay. Each is written anew as a whole, so they must not share one.
        /// </summary>
        static void UseClay(string palette)
        {
            _clay = palette;
            _things = null;     // their colours belong to the palette
            SkinClay.NewPalette();
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>(SkinDir + palette + "Palette.asset")) SkinClay.SavePalette(SkinDir + palette + "Palette.asset");   // the materials need it before it has its colours
            _props = null;
        }

        /// <summary>The material of every modelled piece: the heroes' own cel shading, with the skins' palette.</summary>
        static Material Props()
        {
            if (_props) return _props;
            _props = Asset(SkinDir + _clay + "Props.mat", "HitMaster/League");
            _props.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SkinDir + _clay + "Palette.asset"));
            _props.SetFloat("_SmoothHull", 1);
            _props.SetFloat("_Width", .022f);
            _props.SetFloat("_Accent", 0);
            return Keep(_props);
        }

        /// <summary>The same for pieces that fly around as particles (they have no outline directions).</summary>
        static Material PropBits()
        {
            var mat = Asset(SkinDir + _clay + "Bits.mat", "HitMaster/League");
            mat.CopyPropertiesFromMaterial(Props());
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SkinDir + _clay + "Palette.asset"));
            mat.SetFloat("_SmoothHull", 0);
            mat.SetFloat("_Width", .012f);
            return Keep(mat);
        }

        /// <summary>One of the heroes' materials in another colour. Light and dark parts of the monster stay lighter and darker.</summary>
        static Material Tinted(string name, string source, string hex, float amount, string rim = null)
        {
            var mat = Asset(SkinDir + name + ".mat", "HitMaster/League");
            mat.CopyPropertiesFromMaterial(Load<Material>(ArtDir + source + ".mat"));
            // the shader makes the tint about half brighter for the bright parts, which most of a body is
            mat.SetColor("_Team", (Rgb(hex).linear * (1 / 1.5f)).gamma);
            mat.SetFloat("_Accent", amount);
            if (rim != null) mat.SetColor("_Rim", Rgb(rim));
            return Keep(mat);
        }

        /// <summary>A trail in five colours: ink, outer, main, bright, core.</summary>
        static Material SkinTrail(string name, float rough, float scroll, float lines, params string[] hex)
        {
            var mat = Asset(SkinDir + "Trail_" + name + ".mat", "HitMaster/Toon Trail");
            string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" };
            for (int i = 0; i < names.Length; i++) mat.SetColor(names[i], Rgb(hex[i]));
            mat.SetFloat("_Rough", rough);
            mat.SetFloat("_Scroll", scroll);
            mat.SetFloat("_Lines", lines);
            return Keep(mat);
        }

        // ---------------------------------------------------------------- pieces, props and shots

        static GameObject Solid(Transform parent, string name, Mesh mesh, Material mat, Vector3 at = default, Vector3 turn = default, float scale = 1)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(turn);
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// Something bent like a bow (a banana, a crescent moon) in a fist. Its middle line is an arc of this radius from -half to +half
        /// degrees around 0.4 m, bulging to the right. The point at 'grip' degrees lies in the middle of the fingers, so they close around
        /// it and its lower end looks out below them; 'turn' leans the whole of it. 'flat' = how thick it is towards the fingers.
        /// </summary>
        static GameObject InFist(Transform root, string name, Mesh mesh, float radius, float half, float grip, float turn, float size, float flat)
        {
            var point = V(radius * (Mathf.Cos(grip * Mathf.Deg2Rad) - Mathf.Cos(half * Mathf.Deg2Rad)), .4f + radius * Mathf.Sin(grip * Mathf.Deg2Rad), 0) * size;
            var go = Solid(root, name, mesh, Props(), Quaternion.Euler(0, 0, turn) * -point, V(0, 0, turn));
            go.transform.localScale = V(size, size, size * flat);
            return go;
        }

        static string MeshPath(string name) => SkinDir + name + ".asset";

        /// <summary>What a skin wears. Pieces are added with a bone (stiff) or as cloth.</summary>
        class Outfit
        {
            readonly GameObject _root;
            readonly List<HeroExtras.Piece> _pieces = new List<HeroExtras.Piece>();
            readonly string _name;

            public Outfit(string name)
            {
                _name = name;
                _root = new GameObject(name + "Extras");
            }

            public Outfit On(string bone, string piece, SkinClay clay, Material mat = null, bool place = false)
            {
                var go = Solid(_root.transform, piece, clay.Save(MeshPath(_name + "_" + piece), place), mat ? mat : Props());
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                _pieces.Add(new HeroExtras.Piece { part = go, bone = bone });
                return this;
            }

            public Outfit Cloth(string piece, SkinClay clay, Material mat = null)
            {
                var go = new GameObject(piece);
                go.transform.SetParent(_root.transform, false);
                var r = go.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = clay.Save(MeshPath(_name + "_" + piece));
                r.sharedMaterial = mat ? mat : Props();
                _pieces.Add(new HeroExtras.Piece { part = go });
                return this;
            }

            /// <summary>Everything that was sculpted for him, each piece in its place. Those named in 'apart' are left to the caller.</summary>
            public Outfit Wear(HeroSculpt sculpt, params string[] apart)
            {
                foreach (var piece in sculpt.pieces)
                {
                    if (apart.Contains(piece.name)) continue;
                    var mesh = piece.Save(MeshPath(_name + "_" + piece.name), sculpt.Bindposes);
                    if (piece.Cloth)
                    {
                        var go = new GameObject(piece.name);
                        go.transform.SetParent(_root.transform, false);
                        var r = go.AddComponent<SkinnedMeshRenderer>();
                        r.sharedMesh = mesh;
                        r.sharedMaterial = Props();
                        _pieces.Add(new HeroExtras.Piece { part = go });
                        continue;
                    }
                    var solid = Solid(_root.transform, piece.name, mesh, Props(), piece.hinge);
                    solid.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                    _pieces.Add(new HeroExtras.Piece { part = solid, bone = piece.bone });
                }
                return this;
            }

            public Outfit Add(GameObject part, string bone = "")
            {
                part.transform.SetParent(_root.transform, false);
                _pieces.Add(new HeroExtras.Piece { part = part, bone = bone });
                return this;
            }

            public HeroExtras Done()
            {
                var extras = _root.AddComponent<HeroExtras>();
                extras.pieces = _pieces.ToArray();
                extras.flashes = true;
                var prefab = PrefabUtility.SaveAsPrefabAsset(_root, SkinDir + _name + "Extras.prefab");
                Object.DestroyImmediate(_root);
                return prefab.GetComponent<HeroExtras>();
            }
        }

        /// <summary>One of the things that were sculpted for a hand or to be thrown.</summary>
        static Mesh Prop(string name) => (_things ?? (_things = new HeroSculpt("Props")))[name].Save(MeshPath(name));
        static HeroSculpt _things;

        /// <summary>Little lightning between pairs of points (see HeroArcs).</summary>
        static HeroArcs Arcs(Transform parent, string name, Material mat, float width, float wild, float often, params Vector3[] ends)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var arcs = go.AddComponent<HeroArcs>();
            arcs.ends = ends;
            arcs.width = width;
            arcs.wild = wild;
            arcs.often = often;
            arcs.lines = new LineRenderer[ends.Length / 2];
            for (int i = 0; i < arcs.lines.Length; i++)
            {
                var line = new GameObject("Arc" + i).AddComponent<LineRenderer>();
                line.transform.SetParent(go.transform, false);
                line.useWorldSpace = false;
                line.sharedMaterial = mat;
                line.positionCount = 2;
                line.SetPosition(0, ends[i * 2]);
                line.SetPosition(1, ends[i * 2 + 1]);
                line.widthMultiplier = width;
                line.numCornerVertices = 1;
                line.numCapVertices = 2;
                line.textureMode = LineTextureMode.Stretch;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                arcs.lines[i] = line;
            }
            return arcs;
        }

        static GameObject SkinPrefab(string name, Action<Transform> fill)
        {
            var root = new GameObject(name);
            try
            {
                fill(root.transform);
                return PrefabUtility.SaveAsPrefabAsset(root, SkinDir + name + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>
        /// A variant of a hero's projectile that only looks different: speed, size and damage stay linked to the original.
        /// 'dress' gets the projectile and the empty spinning part.
        /// </summary>
        static Projectile SkinShot(string of, string name, Action<Projectile, Transform> dress)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(of));
            try
            {
                go.name = name;
                var p = go.GetComponent<Projectile>();
                for (int i = p.spinVisual.childCount - 1; i >= 0; i--)
                {
                    var child = p.spinVisual.GetChild(i);
                    if (!child.GetComponent<TrailRenderer>()) Object.DestroyImmediate(child.gameObject);
                }
                dress(p, p.spinVisual);
                return PrefabUtility.SaveAsPrefabAsset(go, SkinDir + name + ".prefab").GetComponent<Projectile>();
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void Trails(Projectile p, Material mat, float width = 1)
        {
            foreach (var trail in p.GetComponentsInChildren<TrailRenderer>(true))
            {
                trail.sharedMaterial = mat;
                trail.widthMultiplier *= width;
            }
        }

        static void Sparks(Projectile p, string texture, string a, string b, float size = 1)
        {
            if (!p.sparkles) return;
            var main = p.sparkles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Rgb(a), Rgb(b));
            main.startSize = new ParticleSystem.MinMaxCurve(main.startSize.constantMin * size, main.startSize.constantMax * size);
            if (texture != null) p.sparkles.GetComponent<ParticleSystemRenderer>().sharedMaterial = ToonSprite(texture);
        }

        /// <summary>An impact whose flying bits are small models (apple slices, wrapping paper).</summary>
        static GameObject MeshImpact(string key, string light, string main, string puff, float scale, Mesh[] bits, float size)
        {
            var prefab = BuildImpact(key, "sparkle2", 1, light, main, puff, scale);
            string path = AssetDatabase.GetAssetPath(prefab);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                var ps = scope.prefabContentsRoot.transform.Find("Bits").GetComponent<ParticleSystem>();
                var m = ps.main;
                m.startSize = new ParticleSystem.MinMaxCurve(size * .7f, size * 1.25f);
                m.startSize3D = false;
                m.startRotation3D = true;
                m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
                m.startColor = Color.white;
                m.gravityModifier = 1.6f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(.45f, .85f);
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-7, 7);
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.SetMeshes(bits);
                r.enableGPUInstancing = false;
                r.sharedMaterial = PropBits();
                r.alignment = ParticleSystemRenderSpace.World;
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static FaceSplat Splat(string name, SkinClay clay)
        {
            return SkinPrefab(name, root =>
            {
                root.gameObject.AddComponent<FaceSplat>();
                Solid(root, "Mess", clay.Save(MeshPath(name)), Props());
            }).GetComponent<FaceSplat>();
        }

        /// <summary>Little things that rise around the hero.</summary>
        static GameObject Rising(string name, Material mat, string a, string b, float size, float rate, float speed, float radius = .62f, float spin = 0)
        {
            var ps = NewSystem(name, null, mat, false);
            ps.transform.localPosition = Vector3.up * .15f;
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 2;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.9f, 1.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .45f, size);
            main.startRotation = spin > 0 ? new ParticleSystem.MinMaxCurve(0, 6.28f) : new ParticleSystem.MinMaxCurve(0);
            main.startColor = new ParticleSystem.MinMaxGradient(Rgb(a), Rgb(b));
            main.maxParticles = 20;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = .4f;
            shape.rotation = new Vector3(90, 0, 0);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = velocity.z = new ParticleSystem.MinMaxCurve(-.12f, .12f);
            velocity.y = new ParticleSystem.MinMaxCurve(speed * .5f, speed);
            SizeOverLife(ps, new Keyframe(0, 0), new Keyframe(.25f, 1), new Keyframe(1, 0));
            return ps.gameObject;
        }

        // ---------------------------------------------------------------- meshes for the shaders that need more than a shape

        /// <summary>A part of the monster that also knows where each point was when it was modelled (TEXCOORD2).</summary>
        static Mesh Placed(string part, string folder)
        {
            var source = Load<Mesh>(DesignPath + part + ".asset");
            var copy = Object.Instantiate(source);
            copy.SetUVs(2, source.vertices.ToList());
            System.IO.Directory.CreateDirectory(SkinDir + folder);
            return SkinClay.Keep(Named(copy, part), SkinDir + folder + "/" + part + ".asset");
        }

        static Mesh Named(Mesh mesh, string name) { mesh.name = name; return mesh; }

        /// <summary>
        /// A copy in which every triangle stands alone and its corners are numbered (TEXCOORD3), so a shader can draw the edges of
        /// the model. Edges inside a flat face are left out.
        /// </summary>
        static Mesh Wired(Mesh source, string name, string folder)
        {
            var tris = source.triangles;
            var points = source.vertices;
            var normals = source.normals;
            var hull = source.tangents;
            var uv = source.uv;
            var weights = source.boneWeights;
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 4000);
            var faces = new Vector3[tris.Length / 3];
            var beside = new Dictionary<(Vector3Int, Vector3Int), List<int>>();
            for (int f = 0; f < faces.Length; f++)
            {
                Vector3 a = points[tris[f * 3]], b = points[tris[f * 3 + 1]], c = points[tris[f * 3 + 2]];
                faces[f] = Vector3.Cross(b - a, c - a).normalized;
                for (int e = 0; e < 3; e++)
                    foreach (bool turned in new[] { false, true })
                    {
                        var p = Key(points[tris[f * 3 + (e + 1) % 3]]);
                        var q = Key(points[tris[f * 3 + (e + 2) % 3]]);
                        var edge = turned ? (q, p) : (p, q);
                        if (!beside.TryGetValue(edge, out var l)) beside[edge] = l = new List<int>();
                        l.Add(f);
                    }
            }
            var corner = new List<Vector3>();
            for (int f = 0; f < faces.Length; f++)
            {
                var hidden = new bool[3];
                for (int e = 0; e < 3; e++)
                {
                    var edge = (Key(points[tris[f * 3 + (e + 1) % 3]]), Key(points[tris[f * 3 + (e + 2) % 3]]));
                    hidden[e] = beside[edge].Any(o => o != f && Vector3.Dot(faces[o], faces[f]) > .985f);
                }
                for (int v = 0; v < 3; v++)
                    corner.Add(new Vector3(v == 0 || hidden[0] ? 1 : 0, v == 1 || hidden[1] ? 1 : 0, v == 2 || hidden[2] ? 1 : 0));
            }
            var copy = new Mesh { name = name, indexFormat = tris.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            copy.vertices = tris.Select(i => points[i]).ToArray();
            copy.normals = tris.Select(i => normals[i]).ToArray();
            copy.tangents = tris.Select(i => hull.Length > 0 ? hull[i] : new Vector4(normals[i].x, normals[i].y, normals[i].z, 1)).ToArray();
            copy.uv = tris.Select(i => uv[i]).ToArray();
            if (weights.Length > 0)
            {
                copy.boneWeights = tris.Select(i => weights[i]).ToArray();
                copy.bindposes = source.bindposes;
            }
            copy.triangles = Enumerable.Range(0, tris.Length).ToArray();
            copy.SetUVs(3, corner);
            copy.RecalculateBounds();
            System.IO.Directory.CreateDirectory(SkinDir + folder);
            return SkinClay.Keep(copy, SkinDir + folder + "/" + name + ".asset");
        }
    }
}
