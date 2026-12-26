using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Builds the base of the Arena mode from code: the round stage in four parts with walls, flags and a training dummy each, the hall
    /// around it, and the chain of the CHAINED BEAST. Then it hands everything the mode needs to one file in Resources (BrawlKit), which
    /// is only loaded when somebody plays the mode. Change something here and run the menu item again. The rules are in BrawlMatch.
    /// </summary>
    public static class ArenaStage
    {
        const string Prefab = "Assets/_Project/Prefabs/ArenaBase.prefab", KitFolder = "Assets/_Project/Art/Resources/Brawl";
        public const string KitFile = KitFolder + "/BrawlKit.asset";
        const float R = BrawlBase.Radius;

        [MenuItem("HitMaster/Art/Build the base of the Arena mode")]
        public static void Build()
        {
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            if (Application.isPlaying || !match) { Debug.LogWarning("Open the Breakwater scene (not in Play mode) first."); return; }

            var painted = WarpStage.Material("ArenaProp", "HitMaster/Arena Prop");
            var floor = WarpStage.Material("ArenaBase", "HitMaster/Arena Base");
            var hall = WarpStage.Material("ArenaGround", "HitMaster/Arena Ground");
            var ring = WarpStage.Material("ArenaCharge", "HitMaster/Arena Charge");
            floor.SetFloat("_Radius", R);

            var root = new GameObject("ArenaBase");
            var stage = root.AddComponent<BrawlBase>();
            Part(root.transform, "Hall", WarpStage.Keep("Arena Hall", Disc(46, 64)), hall, new Vector3(0, -1.25f, 0));
            stage.floor = Part(root.transform, "Floor", WarpStage.Keep("Arena Floor", Disc(R, 96)), floor, Vector3.zero);
            Part(root.transform, "Body", WarpStage.Keep("Arena Body", Body()), painted, Vector3.zero, true);
            var flag = WarpStage.Keep("Arena Flag", Flag());
            var dummy = WarpStage.Keep("Arena Dummy", Dummy());
            stage.flags = new Renderer[4];
            stage.dummies = new Fighter[4];
            for (int i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0, -90 * i, 0);
                var f = Part(root.transform, "Flags " + i, flag, painted, Vector3.zero, true);
                f.transform.localRotation = turn;
                stage.flags[i] = f;
                stage.dummies[i] = MakeDummy(root.transform, i, turn * Vector3.back * BrawlBase.DummyAt, turn * Quaternion.Euler(0, 180, 0), dummy, painted, match.enemy);
            }
            var saved = PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            Object.DestroyImmediate(root);

            if (!AssetDatabase.IsValidFolder(KitFolder)) AssetDatabase.CreateFolder("Assets/_Project/Art/Resources", "Brawl");
            var kit = AssetDatabase.LoadAssetAtPath<BrawlKit>(KitFile);
            if (!kit) AssetDatabase.CreateAsset(kit = ScriptableObject.CreateInstance<BrawlKit>(), KitFile);
            kit.stage = saved.GetComponent<BrawlBase>();
            kit.chainLink = WarpStage.Keep("Arena Chain Link", Link());
            kit.chainPeg = WarpStage.Keep("Arena Chain Peg", Peg());
            kit.ringMesh = WarpStage.Keep("Arena Charge Ring", Disc(2.5f, 48));
            var iron = WarpStage.Material("ArenaIron", "HitMaster/Arena Prop");
            iron.SetFloat("_Dye", 0);
            kit.chainMaterial = iron;
            kit.ringMaterial = ring;
            kit.ghostMaterial = WarpStage.Material("ArenaGhost", "HitMaster/Ghost Hero");
            ProLobby.DressArena(kit);
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            Debug.Log("Base of the Arena mode built.");
        }

        /// <summary>Only the letters and pictures of the mode's screens (and the look of the ghosts), without building the base again: after a new card, or a new picture.</summary>
        [MenuItem("HitMaster/Art/Refresh the pictures of the Arena mode")]
        public static void Pictures()
        {
            var kit = AssetDatabase.LoadAssetAtPath<BrawlKit>(KitFile);
            if (Application.isPlaying || !kit) { Debug.LogWarning("Build the base of the Arena mode first (not in Play mode)."); return; }
            kit.ghostMaterial = WarpStage.Material("ArenaGhost", "HitMaster/Ghost Hero");
            ProLobby.DressArena(kit);
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            Debug.Log("Pictures of the Arena mode refreshed: " + kit.icons.Length + " card pictures.");
        }

        /// <summary>
        /// The picture on the mode's card: the base with all eight heroes in their parts, looking at the camera. Play the mode, and run it
        /// while everybody is at the base. Then HitMaster > Refresh Mode Window (not in Play mode).
        /// </summary>
        [MenuItem("HitMaster/Art/Photograph the base (Play mode, at the base of an Arena match)")]
        public static void Photograph()
        {
            var game = BrawlMatch.Now;
            var stage = Object.FindFirstObjectByType<BrawlBase>();
            if (!Application.isPlaying || game == null || stage == null || !game.AtBase) { Debug.LogWarning("Play the Arena mode first, and run this while everybody is at the base."); return; }
            const int w = 1136, h = 448;        // twice the size on the card
            foreach (var p in new List<Projectile>(Projectile.Active)) p.Despawn();
            foreach (var t in game.teams)
                foreach (var hero in t.heroes)
                {
                    if (hero.brain != null && hero.brain.enabled)
                    {
                        // they put their weapons down first; a moment later nobody flashes any more
                        foreach (var x in game.teams) foreach (var y in x.heroes) if (y.brain != null) y.brain.enabled = false;
                        game.clock = 60;
                        double at = EditorApplication.timeSinceStartup + 1.2;
                        EditorApplication.CallbackFunction later = null;
                        later = () => { if (EditorApplication.timeSinceStartup < at) return; EditorApplication.update -= later; Photograph(); };
                        EditorApplication.update += later;
                        return;
                    }
                    var part = stage.Of(t.index);
                    float side = hero.seat == 0 ? -1 : 1, across = t.index == 0 ? 2.5f : t.index == 2 ? 2.4f : 1.9f;
                    hero.body.transform.position = part.At(t.index == 2 ? 6.4f : 6.1f, side * across);
                    hero.body.transform.rotation = Quaternion.Euler(0, 180 + (t.index == 1 ? 24 : t.index == 3 ? -24 : side * (t.index == 0 ? 14 : -12)), 0);
                    if (hero.body.animator != null) hero.body.animator.Update(0);
                }
            var go = new GameObject("photo");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            cam.fieldOfView = 27;
            var turn = Quaternion.Euler(35, 0, 0);
            cam.transform.rotation = turn;
            cam.transform.position = stage.transform.position + new Vector3(0, .9f, -.2f) + turn * new Vector3(0, 0, -21.5f);
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            cam.Render();
            RenderTexture.active = rt;
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            // it fades out to the left, where the words are
            var pixels = picture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                float k = Mathf.Clamp01((i % w) / (w * .34f));
                pixels[i].a = (byte)Mathf.RoundToInt(255 * k * k * (3 - 2 * k));
            }
            picture.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(ProLobby.ArenaPhoto, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(go);
            Debug.Log("Picture of the base: " + ProLobby.ArenaPhoto);
        }

        static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
        static Color Cloth(float light) => new Color(light, light, light);

        static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material material, Vector3 at, bool shadow = false)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }

        /// <summary>A Fighter that only stands there and takes it: every shot, aim and number works on it like on a hero.</summary>
        static Fighter MakeDummy(Transform parent, int i, Vector3 at, Quaternion facing, Mesh mesh, Material material, Fighter like)
        {
            var go = new GameObject("Dummy " + i);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = facing;
            var look = Part(go.transform, "Visual", mesh, material, Vector3.zero, true);
            var f = go.AddComponent<Fighter>();
            f.team = Team.Enemy;
            f.visual = look.transform;
            f.flashMaterial = like.flashMaterial;
            f.projectilePrefab = like.projectilePrefab;
            f.moveSpeed = 0;
            f.knockback = 0;
            f.turnSpeed = 220;
            f.hitRadius = 0.62f;
            f.bodyRadius = 0.5f;
            f.maxHealth = 150;
            f.squashAmount = 0.2f;
            return f;
        }

        // ------------------------------------------------------------------ meshes (metres)

        static Mesh Disc(float r, int pieces)
        {
            var v = new List<Vector3> { Vector3.zero };
            var t = new List<int>();
            for (int i = 0; i <= pieces; i++) { float a = i * Mathf.PI * 2 / pieces; v.Add(new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r)); }
            for (int i = 1; i <= pieces; i++) t.AddRange(new[] { 0, i, i + 1 });
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A block: its middle, half its size along three directions.</summary>
        static void Block(ForestStage.Sculpt m, Vector3 c, Vector3 x, Vector3 y, Vector3 z, Color top, Color side)
        {
            foreach (int s in new[] { -1, 1 })
            {
                m.Quad(c + s * x - y - z, c + s * x + y - z, c + s * x + y + z, c + s * x - y + z, side, c);
                m.Quad(c + s * y - x - z, c + s * y + x - z, c + s * y + x + z, c + s * y - x + z, s > 0 ? top : side, c);
                m.Quad(c + s * z - x - y, c + s * z + x - y, c + s * z + x + y, c + s * z - x + y, side, c);
            }
        }

        static readonly Color Steel = Rgb(116, 128, 192), Light = Rgb(182, 196, 240), Dark = Rgb(54, 56, 110), Ink = Rgb(30, 30, 66), Golden = Rgb(255, 196, 64), Shine = Rgb(255, 236, 150), Neon = Rgb(150, 226, 255);

        /// <summary>The side of the stage, the four walls with their posts, and the cup in the middle everybody fights for.</summary>
        static Mesh Body()
        {
            var m = new ForestStage.Sculpt(5);
            // ---- the edge: a step down, then the wall of the stage
            const int n = 64;
            Vector3 Ring(float r, float y, int i) { float a = i * Mathf.PI * 2 / n; return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }
            for (int i = 0; i < n; i++)
            {
                bool lit = i % 4 == 0;
                m.Quad(Ring(R, 0, i), Ring(R, 0, i + 1), Ring(R + .22f, -.12f, i + 1), Ring(R + .22f, -.12f, i), Light, Vector3.down * 9);
                m.Quad(Ring(R + .22f, -.12f, i), Ring(R + .22f, -.12f, i + 1), Ring(R + .3f, -.62f, i + 1), Ring(R + .3f, -.62f, i), lit ? Neon : Steel, Vector3.zero);
                m.Quad(Ring(R + .3f, -.62f, i), Ring(R + .3f, -.62f, i + 1), Ring(R + .85f, -.7f, i + 1), Ring(R + .85f, -.7f, i), Steel, Vector3.down * 9);
                m.Quad(Ring(R + .85f, -.7f, i), Ring(R + .85f, -.7f, i + 1), Ring(R + .95f, -1.25f, i + 1), Ring(R + .95f, -1.25f, i), Dark, Vector3.zero);
            }
            // ---- walls along the diagonals: low enough to look over, with a lit rail
            for (int k = 0; k < 4; k++)
            {
                float a = (45 + 90 * k) * Mathf.Deg2Rad;
                Vector3 way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), side = new Vector3(way.z, 0, -way.x);
                float from = 1.95f, to = R - .1f;
                Vector3 mid = way * ((from + to) * .5f);
                float half = (to - from) * .5f;
                Block(m, mid + Vector3.up * .16f, way * half, Vector3.up * .16f, side * .15f, Steel, Dark);
                Block(m, mid + Vector3.up * .66f, way * half, Vector3.up * .055f, side * .09f, Neon, Rgb(84, 160, 236));
                for (int i = 0; i < 5; i++)
                {
                    var at = way * Mathf.Lerp(from + .1f, to - .1f, i / 4f);
                    bool end = i == 0 || i == 4;
                    WarpStage.Prism(m, at, at + Vector3.up * (end ? 1.05f : .8f), end ? .25f : .17f, end ? .2f : .13f, 6, Dark, Light);
                    if (end) WarpStage.Prism(m, at + Vector3.up * 1.05f, at + Vector3.up * 1.3f, .23f, .07f, 6, Golden, Shine);
                }
            }
            // ---- the middle: three steps and the cup
            WarpStage.Prism(m, Vector3.zero, Vector3.up * .2f, 1.28f, 1.2f, 12, Dark, Steel);
            WarpStage.Prism(m, Vector3.up * .2f, Vector3.up * .38f, .92f, .86f, 12, Steel, Light);
            WarpStage.Prism(m, Vector3.up * .38f, Vector3.up * .5f, .44f, .36f, 10, Rgb(214, 140, 36), Golden);
            WarpStage.Prism(m, Vector3.up * .5f, Vector3.up * .74f, .13f, .13f, 8, Rgb(214, 140, 36), Golden);
            WarpStage.Prism(m, Vector3.up * .74f, Vector3.up * .95f, .16f, .42f, 10, Rgb(226, 150, 40), Golden, false);
            WarpStage.Prism(m, Vector3.up * .95f, Vector3.up * 1.42f, .42f, .5f, 10, Golden, Shine, false);
            WarpStage.Prism(m, Vector3.up * 1.38f, Vector3.up * 1.40f, .46f, .46f, 10, Rgb(170, 96, 24), Rgb(196, 118, 30));
            foreach (int s in new[] { -1, 1 })
            {
                var arc = new Vector3[6];
                var fat = new float[6];
                for (int i = 0; i < 6; i++) { float q = Mathf.Lerp(-80, 80, i / 5f) * Mathf.Deg2Rad; arc[i] = new Vector3(s * (.44f + Mathf.Cos(q) * .24f), 1.12f + Mathf.Sin(q) * .2f, 0); fat[i] = .055f; }
                m.Tube(arc, fat, 6, Golden, Golden);
            }
            return m.Make(Vector3.one);
        }

        /// <summary>Two flags at the edge of a part. The cloth has no colour of its own (alpha 0): it takes the team's.</summary>
        static Mesh Flag()
        {
            var m = new ForestStage.Sculpt(3);
            foreach (int s in new[] { -1, 1 })
            {
                float a = s * 33 * Mathf.Deg2Rad;
                Vector3 way = new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a)), foot = way * (R + .55f) + Vector3.down * .7f, top = foot + Vector3.up * 3.1f;
                WarpStage.Prism(m, foot, foot + Vector3.up * .3f, .3f, .24f, 6, Dark, Steel);
                WarpStage.Prism(m, foot, top, .06f, .05f, 6, Steel, Light);
                WarpStage.Prism(m, top, top + Vector3.up * .22f, .12f, .02f, 6, Golden, Shine);
                // the cloth hangs in waves
                var out_ = new Vector3(s, 0, 0);
                const int w = 5, h = 4;
                m.Alpha = 0;
                m.Bright = true;
                Vector3 P(int i, int j) => top + Vector3.down * (.12f + j * .3f) + out_ * (.05f + i * .22f) + Vector3.forward * (Mathf.Sin(i * 1.5f + j * .6f) * .07f) + Vector3.down * (i * i * .012f);
                for (int i = 0; i < w; i++)
                    for (int j = 0; j < h; j++)
                    {
                        if (j == h - 1 && i % 2 == 1) continue;     // notches at the foot
                        float light = .72f + .28f * Mathf.Cos(i * 1.5f + j * .6f);
                        var c = Cloth(light);
                        m.Tri(P(i, j), P(i + 1, j), P(i + 1, j + 1), c, c, c, P(i, j) + Vector3.forward);
                        m.Tri(P(i, j), P(i + 1, j + 1), P(i, j + 1), c, c, c, P(i, j) + Vector3.forward);
                    }
                m.Alpha = 1;
                m.Bright = false;
            }
            return m.Make(Vector3.one);
        }

        /// <summary>A sack of straw on a post, with a target on the belly and a face sewn on. Looks to +z.</summary>
        static Mesh Dummy()
        {
            var m = new ForestStage.Sculpt(11);
            Color wood = Rgb(150, 98, 58), bark = Rgb(106, 66, 44), straw = Rgb(244, 206, 116), low = Rgb(206, 150, 74), rope = Rgb(170, 104, 58), red = Rgb(232, 58, 58), white = Rgb(255, 250, 236);
            Block(m, new Vector3(0, .07f, 0), Vector3.right * .55f, Vector3.up * .07f, Vector3.forward * .11f, wood, bark);
            Block(m, new Vector3(0, .07f, 0), Vector3.right * .11f, Vector3.up * .072f, Vector3.forward * .55f, wood, bark);
            WarpStage.Prism(m, Vector3.zero, Vector3.up * 1.2f, .1f, .09f, 6, bark, wood);
            m.Blob(new Vector3(0, .92f, 0), new Vector3(.46f, .50f, .40f), .05f, straw, low);
            m.Blob(new Vector3(0, 1.60f, 0), new Vector3(.32f, .31f, .30f), .04f, straw, low);
            // arms: a pole through the shoulders with a bundle at each end
            m.Tube(new[] { new Vector3(-.82f, 1.2f, 0), new Vector3(.82f, 1.2f, 0) }, new[] { .07f, .07f }, 6, wood, wood);
            foreach (int s in new[] { -1, 1 })
            {
                m.Blob(new Vector3(s * .84f, 1.2f, 0), new Vector3(.17f, .16f, .16f), .08f, straw, low);
                m.Tube(new[] { new Vector3(s * .66f, 1.2f, 0), new Vector3(s * .72f, 1.2f, 0) }, new[] { .11f, .11f }, 7, rope, rope);
            }
            m.Tube(new[] { new Vector3(0, 1.31f, 0), new Vector3(0, 1.38f, 0) }, new[] { .24f, .24f }, 10, rope, rope);
            // the target
            void Round(float r, float z, Color c)
            {
                const int k = 18;
                for (int i = 0; i < k; i++)
                {
                    float a = i * Mathf.PI * 2 / k, b = (i + 1) * Mathf.PI * 2 / k;
                    m.Tri(new Vector3(0, .93f, z), new Vector3(Mathf.Sin(a) * r, .93f + Mathf.Cos(a) * r, z - r * r * .28f), new Vector3(Mathf.Sin(b) * r, .93f + Mathf.Cos(b) * r, z - r * r * .28f), c, new Vector3(0, .93f, -1));
                }
            }
            Round(.35f, .425f, red);
            Round(.25f, .435f, white);
            Round(.15f, .445f, red);
            Round(.06f, .455f, white);
            // a cross for each eye and a sewn mouth
            void Stitch(Vector3 at, float turn, float len)
            {
                var q = Quaternion.Euler(0, 0, turn);
                Block(m, at, q * Vector3.right * len, q * Vector3.up * .022f, Vector3.forward * .02f, Ink, Ink);
            }
            foreach (int s in new[] { -1, 1 }) { Stitch(new Vector3(s * .12f, 1.66f, .285f), 45, .06f); Stitch(new Vector3(s * .12f, 1.66f, .285f), -45, .06f); }
            Stitch(new Vector3(0, 1.49f, .285f), 0, .13f);
            for (int i = -1; i <= 1; i++) Stitch(new Vector3(i * .075f, 1.49f, .29f), 90, .035f);
            // a tuft on the head
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 24 * Mathf.Deg2Rad;
                var tip = new Vector3(Mathf.Sin(a) * .2f, 1.88f + Mathf.Cos(a) * .2f, 0);
                WarpStage.Prism(m, new Vector3(Mathf.Sin(a) * .06f, 1.86f, 0), tip, .05f, .015f, 5, low, straw);
            }
            return m.Make(Vector3.one);
        }

        /// <summary>One link of the chain, 0.34 m long along z.</summary>
        static Mesh Link()
        {
            var m = new ForestStage.Sculpt(2);
            Color iron = Rgb(150, 160, 190), dark = Rgb(92, 98, 128);
            const int n = 10;
            var path = new Vector3[n + 1];
            var fat = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                path[i] = new Vector3(Mathf.Sin(a) * .1f, 0, Mathf.Cos(a) * .1f + Mathf.Sign(Mathf.Cos(a)) * .08f);
                fat[i] = .042f;
            }
            m.Tube(path, fat, 5, iron, dark);
            return m.Make(Vector3.one);
        }

        /// <summary>The peg a chain hangs on. Stands along z, because the links look that way too.</summary>
        static Mesh Peg()
        {
            var m = new ForestStage.Sculpt(2);
            Color iron = Rgb(140, 150, 184), dark = Rgb(80, 86, 118);
            WarpStage.Prism(m, new Vector3(0, -.05f, 0), new Vector3(0, .14f, 0), .24f, .2f, 8, dark, iron);
            WarpStage.Prism(m, new Vector3(0, .14f, 0), new Vector3(0, .32f, 0), .1f, .13f, 8, dark, iron);
            var mesh = m.Make(Vector3.one);
            var v = mesh.vertices;
            var turn = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < v.Length; i++) v[i] = turn * v[i];
            mesh.vertices = v;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
