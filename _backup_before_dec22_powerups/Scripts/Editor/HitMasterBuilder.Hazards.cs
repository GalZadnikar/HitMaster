using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // What every arena does to the players (HazardKind): roots in the forest, ice in the snow, lava at the volcano, stones and
    // pineapples on the beach. Meshes in the painted low-poly style of the arenas, prefabs, effects, and the list on the
    // ArenaDirector. Safe to run again: numbers changed in the Inspector stay (radius, damage, times, health, wave sizes).
    public static partial class HitMasterBuilder
    {
        const string HazardArt = "Assets/_Project/Art/Breakwater/Hazards/", HazardPrefabs = "Assets/_Project/Prefabs/Hazards/";

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        [MenuItem("HitMaster/Build Map Hazards")]
        public static void BuildHazards()
        {
            var director = Object.FindFirstObjectByType<ArenaDirector>(FindObjectsInactive.Include);
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (Application.isPlaying || !director || !feel) { Debug.LogWarning("Open the Breakwater scene (not in Play mode) first."); return; }
            System.IO.Directory.CreateDirectory(HazardArt);
            System.IO.Directory.CreateDirectory(HazardPrefabs);
            AssetDatabase.Refresh();

            var roots = HazardPrefab(HazardKind.Roots, .95f, 2f, new Color(.8f, .4f, 1f), RootRing(), RootCage(), RootsAir);
            var ice = HazardPrefab(HazardKind.Ice, 1.45f, 1.85f, new Color(.5f, .92f, 1f), IceRim(1.45f), null, IceAir);
            var lava = HazardPrefab(HazardKind.Lava, 1.3f, 1.9f, new Color(1f, .62f, .12f), LavaRim(1.3f), null, LavaAir);
            director.blockerPrefab = BlockerPrefab();
            var before = director.hazards;
            ArenaDirector.StageHazard Entry(string stage, HazardKind kind, Trap prefab, int max, float share)
            {
                var kept = System.Array.Find(before, h => h.stage == stage && h.kind == kind);
                return new ArenaDirector.StageHazard { stage = stage, kind = kind, prefab = prefab, max = kept != null ? kept.max : max, share = kept != null ? kept.share : share };
            }
            director.hazards = new[]
            {
                Entry("BREAKWATER", HazardKind.Blockers, null, 3, .67f),
                Entry("FROSTFALL", HazardKind.Ice, ice, 3, .67f),
                Entry("EMBER RIFT", HazardKind.Lava, lava, 3, .67f),
                Entry("WILDWOOD", HazardKind.Roots, roots, 4, 1f),
            };

            feel.blockerLandVfx = LandVfx();
            feel.blockerBreakVfx = ShatterVfx("VFX_Blocker_Break", 16, 1.1f);
            feel.hazardVfx = new[] { null, LiveVfx("VFX_Roots_Live", C(92, 58, 48), C(214, 130, 255)), LiveVfx("VFX_Ice_Live", C(214, 242, 255), C(150, 236, 255)), LiveVfx("VFX_Lava_Live", C(82, 50, 84), C(255, 160, 40)), null };
            feel.healVfx = HealVfx();
            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(feel);
            EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Map hazards built.");
        }

        // ------------------------------------------------------------------ prefabs

        static Material HazardMaterial(string name, string shader)
        {
            string path = HazardArt + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(Shader.Find(shader)), path);
            mat.shader = Shader.Find(shader);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Mesh HazardMesh(string name, Mesh made)
        {
            string path = HazardArt + name + ".asset";
            made.name = name;
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old) { AssetDatabase.CreateAsset(made, path); return made; }
            EditorUtility.CopySerialized(made, old);
            old.name = name;
            Object.DestroyImmediate(made);
            EditorUtility.SetDirty(old);
            return old;
        }

        static MeshRenderer HazardPart(Transform parent, string name, Mesh mesh, Material mat, bool shadow)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        static Trap HazardPrefab(HazardKind kind, float radius, float reach, Color ring, Mesh rim, Mesh cage, System.Func<Transform, float, ParticleSystem> air)
        {
            string path = HazardPrefabs + "Hazard_" + kind + ".prefab";
            var root = new GameObject("Hazard_" + kind);
            var trap = root.AddComponent<Trap>();
            trap.radius = radius;
            trap.armDelay = 1.1f;
            trap.lifetime = kind == HazardKind.Roots ? 11f : 9.5f;
            var kept = AssetDatabase.LoadAssetAtPath<Trap>(path);
            if (kept) EditorUtility.CopySerialized(kept, trap);
            trap.kind = kind;
            trap.visual = trap.spikes = null;

            var paint = HazardMaterial("Ground " + kind, "HitMaster/Hazard Ground");
            paint.SetFloat("_Kind", (float)kind);
            paint.SetFloat("_Reach", reach);
            paint.SetColor("_WarnColor", ring);
            var quad = HazardPart(root.transform, "Ground", HazardMesh("Quad", FlatQuad()), paint, false);
            quad.transform.localPosition = Vector3.up * .035f;
            quad.transform.localScale = new Vector3(trap.radius * reach * 2, 1, trap.radius * reach * 2);
            trap.ground = quad;

            var prop = HazardMaterial("Prop " + kind, "HitMaster/Hazard Prop");
            prop.SetFloat("_Sway", kind == HazardKind.Roots ? .05f : 0);
            if (kind == HazardKind.Ice) prop.SetColor("_Ink", C(38, 92, 158));   // black lines are too hard in the snow
            trap.props = HazardPart(root.transform, "Rim", HazardMesh(kind + " Rim", rim), prop, false);
            trap.cage = cage ? HazardPart(root.transform, "Cage", HazardMesh(kind + " Cage", cage), prop, false) : null;
            if (trap.cage) trap.cage.enabled = false;
            trap.ambient = air(root.transform, trap.radius);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Trap>();
        }

        static Mesh FlatQuad()
        {
            var m = new Mesh();
            m.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
            m.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return m;
        }

        static BonusBox BlockerPrefab()
        {
            const string path = HazardPrefabs + "Beach_Blocker.prefab";
            var root = new GameObject("Beach_Blocker");
            var box = root.AddComponent<BonusBox>();
            box.maxHealth = 40f;        // two cleavers
            box.radius = .72f;
            box.crushRadius = 1.05f;
            box.crushStun = .8f;
            box.dropHeight = 16f;
            var kept = AssetDatabase.LoadAssetAtPath<BonusBox>(path);
            if (kept) EditorUtility.CopySerialized(kept, box);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            box.visual = visual;
            var mat = HazardMaterial("Prop Blockers", "HitMaster/Hazard Prop");
            var boulder = HazardPart(visual, "Boulder", HazardMesh("Boulder", Boulder()), mat, true).gameObject;
            var pine = HazardPart(visual, "Pineapple", HazardMesh("Pineapple", Pineapple()), mat, true).gameObject;
            pine.transform.localRotation = Quaternion.Euler(5, 0, -9);
            box.looks = new[] { boulder, pine };
            box.lookColors = new[] { C(120, 136, 176), C(255, 186, 56) };
            box.body = boulder.GetComponent<Renderer>();
            pine.SetActive(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<BonusBox>();
        }

        // ------------------------------------------------------------------ meshes

        static Vector3 Around(float angle, float r = 1, float y = 0) => new Vector3(Mathf.Sin(angle) * r, y, Mathf.Cos(angle) * r);

        /// <summary>A thorn: three sides and a point.</summary>
        static void Thorn(ForestStage.Sculpt m, Vector3 at, Vector3 way, float length, float wide, Color low, Color high)
        {
            var u = Vector3.Cross(way, Mathf.Abs(way.y) > .8f ? Vector3.right : Vector3.up).normalized * wide;
            var v = Vector3.Cross(way, u).normalized * wide;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2, b = a + Mathf.PI / 2;
                m.Tri(at + u * Mathf.Cos(a) + v * Mathf.Sin(a), at + u * Mathf.Cos(b) + v * Mathf.Sin(b), at + way * length, low, low, high, at);
            }
        }

        static void LeafPair(ForestStage.Sculpt m, Vector3 at, Vector3 way, float size)
        {
            var side = Vector3.Cross(way, Vector3.up).normalized * size * .34f;
            var middle = at + way * size * .5f + Vector3.up * size * .22f;
            var tip = at + way * size + Vector3.up * size * .05f;
            m.Tri(at, middle, middle + side - Vector3.up * size * .06f, C(70, 150, 66), C(150, 214, 84), C(110, 188, 74), Vector3.zero);
            m.Tri(tip, middle, middle + side - Vector3.up * size * .06f, C(120, 196, 78), C(150, 214, 84), C(110, 188, 74), Vector3.zero);
            m.Tri(at, middle, middle - side - Vector3.up * size * .06f, C(58, 132, 62), C(136, 202, 80), C(92, 170, 70), Vector3.zero);
            m.Tri(tip, middle, middle - side - Vector3.up * size * .06f, C(104, 182, 74), C(136, 202, 80), C(92, 170, 70), Vector3.zero);
        }

        static readonly Color BarkLow = C(98, 64, 60), BarkHigh = C(176, 122, 92), Violet = C(214, 120, 255), VioletLow = C(150, 62, 224);

        /// <summary>Roots that reach out of the torn ground: some arch over it, some feel around with a glowing tip.</summary>
        static Mesh RootRing()
        {
            var m = new ForestStage.Sculpt(23);
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count + m.Range(-.12f, .12f), r = m.Range(.74f, .92f);
                var foot = Around(a, r);
                var inward = -Around(a);
                var side = new Vector3(inward.z, 0, -inward.x) * (i % 2 == 0 ? 1 : -1);
                m.Piece((i * 4 % count) / (float)count, foot, .62f);
                if (i % 3 == 2)
                {
                    // an arch along the rim, both ends in the ground
                    float fat = m.Range(.085f, .11f);
                    m.Tube(new[] { foot - side * .26f - Vector3.up * .1f, foot - side * .2f + Vector3.up * .12f, foot + Vector3.up * .27f, foot + side * .24f + Vector3.up * .15f, foot + side * .34f - Vector3.up * .1f },
                           new[] { fat, fat, fat * .92f, fat * .8f, fat * .7f }, 6, BarkLow, BarkHigh);
                    LeafPair(m, foot + Vector3.up * .33f, (inward + side * .6f).normalized, .26f);
                    continue;
                }
                float tall = m.Range(.44f, .62f), thick = m.Range(.08f, .105f);
                var path = new[] { foot - Vector3.up * .1f, foot + inward * .03f + Vector3.up * tall * .42f, foot + inward * .12f + side * .05f + Vector3.up * tall * .8f, foot + inward * .27f + side * .12f + Vector3.up * tall, foot + inward * .40f + side * .22f + Vector3.up * tall * .86f };
                m.Tube(path, new[] { thick * 1.15f, thick, thick * .8f, thick * .55f, thick * .2f }, 6, BarkLow, BarkHigh);
                Thorn(m, path[1] - inward * thick * .5f, (-inward + Vector3.up * .5f).normalized, .15f, .035f, BarkHigh, C(255, 232, 214));
                Thorn(m, path[2] + side * thick * .4f, (side + Vector3.up * .3f).normalized, .13f, .03f, BarkHigh, C(255, 232, 214));
                m.Alpha = .15f;
                m.Blob(path[4], Vector3.one * .068f, 0, Violet, VioletLow);
                m.Alpha = 1;
            }
            return m.MakeProp();
        }

        /// <summary>The same roots, much bigger, winding up around a hero. The head stays free.</summary>
        static Mesh RootCage()
        {
            var m = new ForestStage.Sculpt(8);
            const int count = 7;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count + m.Range(-.1f, .1f), tall = i % 2 == 0 ? m.Range(1.3f, 1.5f) : m.Range(.9f, 1.1f), thick = m.Range(.115f, .14f), twist = .85f;
                var foot = Around(a, .8f);
                m.Piece(i / (float)count * .7f, foot, tall);
                Vector3 P(float t, float r) => Around(a + twist * t, r, tall * t);
                var path = new[] { foot - Vector3.up * .12f, P(.22f, .86f), P(.48f, .82f), P(.74f, .72f), P(.94f, .52f), P(1f, .32f) };
                m.Tube(path, new[] { thick * 1.2f, thick * 1.05f, thick * .9f, thick * .68f, thick * .42f, thick * .12f }, 7, BarkLow, BarkHigh);
                for (int k = 1; k < 4; k++)
                {
                    var o = new Vector3(path[k].x, 0, path[k].z).normalized;
                    Thorn(m, path[k] + o * thick * .5f, (o + Vector3.up * .55f).normalized, .19f, .045f, BarkHigh, C(255, 232, 214));
                }
                if (i % 2 == 1) LeafPair(m, path[3] + Vector3.up * .06f, new Vector3(path[3].x, 0, path[3].z).normalized, .34f);
                m.Alpha = .15f;
                m.Blob(path[5], Vector3.one * .085f, 0, Violet, VioletLow);
                m.Alpha = 1;
            }
            // a wreath of thinner ones where they come out
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f + .4f;
                var foot = Around(a, .95f);
                m.Piece(.1f + i * .06f, foot, .4f);
                m.Tube(new[] { foot - Vector3.up * .08f, Around(a + .16f, .92f, .17f), Around(a + .42f, .86f, .2f), Around(a + .66f, .84f, -.06f) }, new[] { .07f, .07f, .055f, .04f }, 6, BarkLow, BarkHigh);
            }
            return m.MakeProp();
        }

        static void Crystal(ForestStage.Sculpt m, Vector3 at, Vector3 way, float height, float wide)
        {
            var u = Vector3.Cross(way, Vector3.forward).normalized;
            var v = Vector3.Cross(way, u);
            float turn = m.Range(0, 6);
            Color low = C(120, 206, 250), middle = C(196, 242, 255), top = C(255, 255, 255);
            height *= 1.25f;
            wide *= 1.3f;
            const int sides = 5;
            for (int i = 0; i < sides; i++)
            {
                Vector3 Ring(int k, float r) { float a = turn + k * Mathf.PI * 2 / sides; return (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r; }
                Vector3 a0 = at + Ring(i, wide * .8f) - way * .06f, b0 = at + Ring(i + 1, wide * .8f) - way * .06f, a1 = at + way * height * .6f + Ring(i, wide), b1 = at + way * height * .6f + Ring(i + 1, wide), tip = at + way * height;
                var inside = at + way * height * .4f;
                m.Tri(a0, b0, b1, low, low, middle, inside);
                m.Tri(a0, b1, a1, low, middle, middle, inside);
                m.Tri(a1, b1, tip, middle, middle, top, inside);
            }
        }

        static Mesh IceRim(float radius)
        {
            var m = new ForestStage.Sculpt(5);
            const int count = 11;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count + m.Range(-.14f, .14f), low = Mathf.Lerp(.62f, 1f, Mathf.InverseLerp(-1, .6f, Mathf.Cos(a)));
                var foot = Around(a, radius * m.Range(.98f, 1.06f));
                var side = new Vector3(foot.z, 0, -foot.x).normalized;
                m.Piece((i * 5 % count) / (float)count, foot, .6f);
                if (i % 3 != 1)
                {
                    Crystal(m, foot, (Vector3.up + foot.normalized * m.Range(.15f, .45f)).normalized, m.Range(.42f, .62f) * low, m.Range(.085f, .12f));
                    Crystal(m, foot + side * .15f, (Vector3.up * .9f + side * .6f + foot.normalized * .2f).normalized, m.Range(.24f, .34f) * low, .07f);
                    Crystal(m, foot - side * .14f, (Vector3.up * .8f - side * .7f + foot.normalized * .3f).normalized, m.Range(.18f, .28f) * low, .06f);
                }
                m.Blob(foot + foot.normalized * .06f - side * (i % 3 == 1 ? 0 : .2f), new Vector3(.24f, .10f, .20f), .2f, C(255, 255, 255), C(188, 222, 250), -.2f);
            }
            return m.MakeProp();
        }

        static Mesh LavaRim(float radius)
        {
            var m = new ForestStage.Sculpt(14);
            const int count = 14;
            Color dark = C(56, 40, 76), light = C(108, 88, 140);
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count + m.Range(-.1f, .1f), low = Mathf.Lerp(.6f, 1f, Mathf.InverseLerp(-1, .6f, Mathf.Cos(a)));
                var foot = Around(a, radius * m.Range(.98f, 1.08f));
                m.Piece((i * 5 % count) / (float)count, foot, .5f);
                if (i % 2 == 0)
                {
                    // a short basalt column like the big ones around the arena, its top still glows
                    float h = m.Range(.22f, .44f) * low, r = m.Range(.12f, .17f), turn = m.Range(0, 3);
                    var lean = foot.normalized * m.Range(.02f, .1f);
                    Vector3 P(int k, float y, float s) => foot + lean * (y / h) + Around(turn + k * 1.0472f, r * s, y);
                    for (int k = 0; k < 6; k++)
                    {
                        var inside = foot + Vector3.up * h * .5f;
                        m.Quad(P(k, -.06f, 1.12f), P(k + 1, -.06f, 1.12f), P(k + 1, h * .82f, 1), P(k, h * .82f, 1), Color.Lerp(dark, light, .3f + .5f * (k % 2)), inside);
                        m.Alpha = .4f;
                        m.Quad(P(k, h * .82f, 1.03f), P(k + 1, h * .82f, 1.03f), P(k + 1, h, .96f), P(k, h, .96f), C(255, 132, 34), inside);
                        m.Tri(P(k, h, .96f), P(k + 1, h, .96f), foot + lean + Vector3.up * h, C(255, 206, 74), inside);
                        m.Alpha = 1;
                    }
                }
                else m.Blob(foot + Vector3.up * .04f, new Vector3(m.Range(.16f, .24f), m.Range(.11f, .17f) * low, m.Range(.14f, .2f)), .3f, light, dark, -.5f);
            }
            return m.MakeProp();
        }

        static void Starfish(ForestStage.Sculpt m, Vector3 at, Vector3 n, float size, float turn)
        {
            var u = Vector3.Cross(n, Vector3.up).normalized;
            var v = Vector3.Cross(u, n);
            Vector3 P(float a, float r, float up) => at + (u * Mathf.Sin(a) + v * Mathf.Cos(a)) * r * size + n * up * size;
            for (int i = 0; i < 5; i++)
            {
                float a = turn + i * 1.2566f;
                Vector3 left = P(a - .628f, .40f, .10f), right = P(a + .628f, .40f, .10f), tip = P(a, 1f, .06f), top = P(a, .2f, .34f), heart = at - n;
                m.Tri(top, left, tip, C(255, 156, 92), C(240, 96, 62), C(255, 128, 74), heart);
                m.Tri(top, right, tip, C(255, 156, 92), C(222, 78, 56), C(246, 104, 64), heart);
                m.Tri(top, left, P(0, 0, .36f), C(255, 156, 92), C(240, 96, 62), C(255, 178, 110), heart);
                m.Tri(top, right, P(0, 0, .36f), C(255, 156, 92), C(222, 78, 56), C(255, 178, 110), heart);
            }
        }

        static Mesh Boulder()
        {
            var m = new ForestStage.Sculpt(31);
            m.Piece(0, Vector3.zero, 1.4f);
            var at = new Vector3(0, .52f, 0);
            var size = new Vector3(.82f, .68f, .76f);
            m.Blob(at, size, .13f, C(134, 150, 188), C(58, 66, 106), -.8f);
            m.Blob(new Vector3(.52f, .26f, -.32f), new Vector3(.38f, .32f, .34f), .16f, C(116, 132, 172), C(54, 62, 100), -.8f);
            m.Blob(new Vector3(-.55f, .2f, .3f), new Vector3(.34f, .26f, .32f), .16f, C(122, 138, 176), C(54, 62, 100), -.8f);
            // the sand it ploughed up
            m.Blob(new Vector3(0, -.02f, 0), new Vector3(1.12f, .13f, 1.02f), .14f, C(255, 226, 162), C(222, 176, 108), -.05f);
            foreach (int back in new[] { 1, -1 })   // both sides: the other team sees it from behind
            {
                var n = new Vector3(-.36f * back, .52f, -.78f * back).normalized;
                Starfish(m, at + Vector3.Scale(n, size) * 1.0f, n, .30f, .3f);
            }
            m.Tuft(new Vector3(.62f, .05f, .42f), .42f, 7, C(40, 140, 96), C(120, 214, 110));
            m.Tuft(new Vector3(-.72f, .05f, -.36f), .36f, 6, C(40, 140, 96), C(120, 214, 110));
            return m.MakeProp();
        }

        static Mesh Pineapple()
        {
            var m = new ForestStage.Sculpt(3);
            m.Piece(0, Vector3.zero, 1.9f);
            var heart = new Vector3(0, .68f, 0);
            const int around = 11, rows = 8;
            Vector3 P(float row, float x, float puff = 0)
            {
                float up = Mathf.Lerp(-1.32f, 1.30f, row / rows), a = x * Mathf.PI * 2 / around;
                var way = new Vector3(Mathf.Sin(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(a) * Mathf.Cos(up));
                return heart + Vector3.Scale(way, new Vector3(.60f, .74f, .60f)) + way * puff;
            }
            for (int row = 1; row < rows; row++)
                for (int i = 0; i < around; i++)
                {
                    float x = i + (row % 2) * .5f, k = row / (float)rows;
                    Vector3 left = P(row, x), right = P(row, x + 1), top = P(row + 1, x + .5f), bottom = P(row - 1, x + .5f), eye = P(row, x + .5f, .075f);
                    Color rim = Color.Lerp(C(196, 98, 34), C(222, 142, 42), k), bright = Color.Lerp(C(255, 176, 50), C(255, 214, 84), k);
                    m.Tri(left, top, eye, rim, rim, bright, heart);
                    m.Tri(top, right, eye, rim, rim, bright, heart);
                    m.Tri(right, bottom, eye, rim * .92f, rim * .92f, bright, heart);
                    m.Tri(bottom, left, eye, rim * .92f, rim * .92f, bright, heart);
                }
            // the crown: three rings of stiff leaves
            var crown = heart + Vector3.up * .68f;
            float[] tall = { .50f, .62f, .66f }, lean = { 1.05f, .62f, .22f };
            int[] many = { 8, 7, 4 };
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < many[ring]; i++)
                {
                    float a = i * Mathf.PI * 2 / many[ring] + ring * .5f, l = tall[ring] * m.Range(.9f, 1.1f);
                    var o = Around(a);
                    var side = new Vector3(o.z, 0, -o.x) * .105f;
                    var foot = crown + o * (.16f - ring * .05f);
                    var half = foot + (Vector3.up * Mathf.Cos(lean[ring] * .55f) + o * Mathf.Sin(lean[ring] * .55f)) * l * .52f;
                    var tip = half + (Vector3.up * Mathf.Cos(lean[ring] * 1.25f) + o * Mathf.Sin(lean[ring] * 1.25f)) * l * .55f;
                    var rib = o * -.035f + Vector3.up * .02f;
                    Color low = C(30, 116, 70), high = Color.Lerp(C(112, 196, 82), C(176, 228, 100), ring * .5f);
                    var below = foot + o * .4f - Vector3.up * .6f;
                    m.Tri(foot - side, foot + rib, half + rib, low, low, high, below); m.Tri(foot - side, half + rib, half - side * 1.15f, low, high, high * .86f, below);
                    m.Tri(foot + side, foot + rib, half + rib, low, low, high, below); m.Tri(foot + side, half + rib, half + side * 1.15f, low, high, high * .8f, below);
                    m.Tri(half - side * 1.15f, half + rib, tip, high * .86f, high, high, below);
                    m.Tri(half + side * 1.15f, half + rib, tip, high * .8f, high, high, below);
                }
            m.Blob(new Vector3(0, -.02f, 0), new Vector3(.86f, .13f, .80f), .14f, C(255, 226, 162), C(222, 176, 108), -.05f);
            return m.MakeProp();
        }

        static Mesh Chunk()
        {
            var m = new ForestStage.Sculpt(17);
            m.Blob(Vector3.zero, new Vector3(.5f, .4f, .44f), .3f, Color.white, C(188, 188, 200));
            var mesh = m.Make(Vector3.one);
            // they tumble, so the painted light is only a hint: full shade would look black half of the time
            mesh.colors = System.Array.ConvertAll(mesh.colors, c => Color.Lerp(c, Color.white, .55f));
            return mesh;
        }

        // ------------------------------------------------------------------ effects

        static ParticleSystem Flying(string name, Transform parent, int count, float scale)
        {
            var ps = NewSystem(name, parent, AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Breakwater/Cabana.mat"), false);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f * scale, 6.2f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(.14f * scale, .42f * scale);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.gravityModifier = 1.7f;
            Burst(ps, count);
            Cone(ps, 52, .35f * scale, new Vector3(-90, 0, 0));
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-7, 7);
            SizeOverLife(ps, new Keyframe(0, 1), new Keyframe(.7f, 1), new Keyframe(1, 0));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = HazardMesh("Chunk", Chunk());
            r.alignment = ParticleSystemRenderSpace.World;
            return ps;
        }

        static ParticleSystem Puffs(string name, Transform parent, int count, float speed, float size, Color tint)
        {
            var ps = NewSystem(name, parent, ToonSprite("cloud_2x2_outlined"), false);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.4f, .7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .6f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .65f, size);
            main.startRotation = new ParticleSystem.MinMaxCurve(-.5f, .5f);
            main.startColor = tint;
            Burst(ps, count);
            Cone(ps, 84, .5f, new Vector3(-90, 0, 0));
            Drag(ps, .8f, .12f);
            Sheet(ps, 2);
            ColorOverLife(ps, Color.white, Color.white, .5f);
            SizeOverLife(ps, new Keyframe(0, .35f), new Keyframe(.3f, 1), new Keyframe(1, .3f));
            return ps;
        }

        static GameObject LandVfx()
        {
            var root = Puffs("VFX_Blocker_Land", null, 13, 5.2f, 1.25f, C(255, 228, 176));
            var sand = Flying("Sand", root.transform, 12, .72f);
            var main = sand.main;
            main.startColor = C(248, 208, 140);
            main.stopAction = ParticleSystemStopAction.None;
            StopWhenDone(root);
            return SaveVfx(root.gameObject, "VFX_Blocker_Land");
        }

        static GameObject ShatterVfx(string name, int count, float scale)
        {
            var root = Puffs(name, null, 7, 3.2f, 1.1f, C(255, 236, 204));
            Flying("Tint pieces", root.transform, count, scale);
            StopWhenDone(root);
            return SaveVfx(root.gameObject, name);
        }

        /// <summary>The ground breaks: a few chunks and a flash in the hazard's colour.</summary>
        static GameObject LiveVfx(string name, Color chunks, Color light)
        {
            var root = Flying(name, null, 9, .62f);
            var main = root.main;
            main.startColor = chunks;
            var sparks = NewSystem("Sparks", root.transform, ToonSprite("sparkle2"), false);
            var m = sparks.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 4f);
            m.startSize = new ParticleSystem.MinMaxCurve(.2f, .5f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            m.startColor = light;
            Burst(sparks, 12);
            Cone(sparks, 62, .7f, new Vector3(-90, 0, 0));
            Drag(sparks, .6f, .08f);
            SizeOverLife(sparks, new Keyframe(0, .3f), new Keyframe(.2f, 1), new Keyframe(1, 0));
            StopWhenDone(root);
            return SaveVfx(root.gameObject, name);
        }

        static GameObject HealVfx()
        {
            var cross = HazardMaterial("Heal Cross", "Universal Render Pipeline/Particles/Unlit");
            cross.CopyPropertiesFromMaterial(ToonSprite("sparkle2"));
            cross.shader = ToonSprite("sparkle2").shader;
            cross.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Breakwater/Heal.png"));
            EditorUtility.SetDirty(cross);
            var root = NewSystem("VFX_Heal", null, cross, false);
            var main = root.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.55f, .95f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.26f, .56f);
            main.startColor = C(108, 255, 116);
            var emission = root.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)5), new ParticleSystem.Burst(.1f, (short)4), new ParticleSystem.Burst(.2f, (short)3) });
            var shape = root.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .85f;
            shape.radiusThickness = .35f;
            shape.rotation = new Vector3(90, 0, 0);
            var velocity = root.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.y = new ParticleSystem.MinMaxCurve(1.7f, 2.9f);
            velocity.x = velocity.z = new ParticleSystem.MinMaxCurve(0, 0);
            ColorOverLife(root, Color.white, Color.white, .6f);
            SizeOverLife(root, new Keyframe(0, .2f), new Keyframe(.18f, 1.15f), new Keyframe(.3f, 1), new Keyframe(1, .5f));
            root.GetComponent<ParticleSystemRenderer>().sortingOrder = 3;
            StopWhenDone(root);
            return SaveVfx(root.gameObject, "VFX_Heal");
        }

        static void StopWhenDone(ParticleSystem root)
        {
            var main = root.main;
            main.stopAction = ParticleSystemStopAction.Destroy;
        }

        // ---- what hangs in the air over a live one

        static ParticleSystem Air(Transform parent, Material mat, float radius, float rate, float life, float size, float rise, Color a, Color b)
        {
            var ps = NewSystem("Air", parent, mat, false);
            ps.transform.localPosition = Vector3.up * .1f;
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .7f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.maxParticles = 24;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius * .85f;
            shape.rotation = new Vector3(90, 0, 0);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(rise * .6f, rise);
            velocity.x = velocity.z = new ParticleSystem.MinMaxCurve(-.15f, .15f);
            SizeOverLife(ps, new Keyframe(0, .2f), new Keyframe(.25f, 1), new Keyframe(1, 0));
            return ps;
        }

        static ParticleSystem RootsAir(Transform parent, float radius) => Air(parent, ToonSprite("sparkle2"), radius, 5, 1.3f, .3f, .9f, C(224, 150, 255), C(170, 90, 240));
        static ParticleSystem IceAir(Transform parent, float radius) => Air(parent, ToonSprite("snowflake"), radius, 5, 1.6f, .32f, .5f, Color.white, C(180, 240, 255));
        static ParticleSystem LavaAir(Transform parent, float radius) => Air(parent, AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Breakwater/LeagueUI/Shot_Glow.mat"), radius, 11, 1.2f, .26f, 2.1f, C(255, 214, 90), C(255, 110, 30));
    }
}
