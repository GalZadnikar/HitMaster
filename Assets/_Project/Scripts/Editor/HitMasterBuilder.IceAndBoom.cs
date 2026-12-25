using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Frost's ulti (an ice comet that freezes whoever it hits into a block of ice), Bombo's explosions, and the numbers that belong to them.
    // Safe to run again.
    public static partial class HitMasterBuilder
    {
        const string DesignDir = "Assets/_Project/Art/Resources/HeroDesign/", IceArt = "Assets/_Project/Art/Breakwater/Ice/";
        /// <summary>The blast radius the normal explosion is drawn for, and the one of the mega bomb.</summary>
        const float BlastLook = 1.6f, MegaBlast = 3f;
        /// <summary>Unity draws a particle that lies flat on the ground (HorizontalBillboard) with sides of only 0.707 of its size.</summary>
        const float Lying = 1.4142f;

        /// <summary>
        /// False = the ice holds only the legs, so everybody still sees who is frozen (the user's wish, 25 Dec).
        /// True = the first version: a clear block over the whole hero. After a change: HitMaster > Heroes > Build the ice block only.
        /// </summary>
        static readonly bool IceOverHead = false;
        /// <summary>How high above the ground the ice bursts, compared to the block over the whole hero.</summary>
        static float IceHigh => IceOverHead ? 1f : .55f;

        [MenuItem("HitMaster/Heroes/Build the ice block only")]
        public static void BuildIceOnly()
        {
            if (Application.isPlaying) { Debug.LogWarning("[HitMaster] Not in Play mode."); return; }
            System.IO.Directory.CreateDirectory(IceArt);
            AssetDatabase.Refresh();
            BuildIceBlock();
            AssetDatabase.SaveAssets();
            Debug.Log("[HitMaster] Ice block built.");
        }

        [MenuItem("HitMaster/Heroes/Build Frost's ice and Bombo's explosions")]
        public static void BuildIceAndBoom()
        {
            var roster = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include);
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (Application.isPlaying || !roster || !feel) { Debug.LogWarning("[HitMaster] Open the Breakwater scene (not in Play mode) first."); return; }
            System.IO.Directory.CreateDirectory(IceArt);
            AssetDatabase.Refresh();

            var comet = IceComet();
            BuildIceBlock();
            feel.explosionVfx = Explosion();
            feel.hopVfx = HopExplosion();
            feel.explosionRadius = BlastLook;
            var mega = MegaExplosion();

            // Bombo's blasts, a little smaller than they were (his skins throw the same bomb)
            foreach (string path in new[] { ChampionDir + "Projectile_Bomb.prefab", "Assets/_Project/Art/Skins/Pirate_Shot.prefab", "Assets/_Project/Art/Skins/Santa_Shot.prefab" })
                EditShot(path, p => p.blastRadius = BlastLook);
            EditShot(PowerDir + "Projectile_MegaBomb.prefab", p => { p.blastRadius = MegaBlast; p.blastVfx = mega; p.blastVfxRadius = MegaBlast; });
            // Blaze: one good fire at a time
            foreach (string path in new[] { ChampionDir + "Projectile_Fireball.prefab", "Assets/_Project/Art/Skins/Magma_Shot.prefab" })
                EditShot(path, p => p.impactPatchScale = 1.84f);
            using (var edit = new PrefabUtility.EditPrefabContentsScope(ChampionDir + "FirePatch.prefab"))
                edit.prefabContentsRoot.GetComponent<FirePatch>().duration = 4f;

            HeroNumbers(roster, comet);
            BotNumbers();
            EditorUtility.SetDirty(roster);
            EditorUtility.SetDirty(feel);
            EditorSceneManager.MarkSceneDirty(roster.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[HitMaster] Ice and explosions built.");
        }

        static void EditShot(string path, System.Action<Projectile> change)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            using (var edit = new PrefabUtility.EditPrefabContentsScope(path)) change(edit.prefabContentsRoot.GetComponent<Projectile>());
        }

        /// <summary>Numbers found with Tools/DuelSim (see claude/balance-boosts-and-bots.md in the project).</summary>
        static void HeroNumbers(Champions roster, Projectile comet)
        {
            ChampionDef Hero(string name) => roster.list.First(d => d.displayName == name);
            var blaze = Hero("Blaze");
            blaze.damage = 28f;
            blaze.projectileSpeed = 14.5f;
            blaze.reloadTime = 1.8f;
            blaze.tagline = "The first fireball sets the ground on fire";
            blaze.description = "Two fireballs in hand. The first one from a full hand leaves a pool of fire where it lands. Throw the second one if you have to, or wait until the red ammo is back.";
            Hero("Boomer").damage = 20f;
            Hero("Bombo").projectileSpeed = 16f;
            Hero("Gulp").reloadTime = 2.3f;
            var frost = Hero("Frost");
            frost.reloadTime = 1.3f;
            frost.ultiProjectile = comet;
            frost.ultiDamage = 1.5f;
        }

        /// <summary>From a beginner (X) to a master (Y): a Diamond bot beats a Bronze one nearly always, also with the same hero at the same level.</summary>
        static void BotNumbers()
        {
            void Set(EnemyAI bot)
            {
                if (!bot) return;
                bot.dodge = new Vector2(.26f, .78f);
                bot.reaction = new Vector2(.34f, .14f);
                bot.aimError = new Vector2(9.5f, 1.5f);
                bot.mood = .07f;
                EditorUtility.SetDirty(bot);
            }
            foreach (var bot in Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Set(bot);
            using (var edit = new PrefabUtility.EditPrefabContentsScope(PrefabDir + "/Fighter_Enemy.prefab")) Set(edit.prefabContentsRoot.GetComponentInChildren<EnemyAI>(true));
        }

        // ------------------------------------------------------------------ ice

        /// <summary>One crystal: six sides, a little wider at the shoulder, and a slanted tip.</summary>
        static void Crystal(ForestStage.Sculpt m, Vector3 foot, Vector3 along, float length, float wide, float turn, Color low, Color high, int sides = 6)
        {
            along.Normalize();
            var u = Vector3.Cross(along, Mathf.Abs(along.y) > .95f ? Vector3.forward : Vector3.up).normalized;
            var v = Vector3.Cross(along, u);
            Vector3 Ring(float up, float r, int i)
            {
                float a = turn + i * Mathf.PI * 2f / sides;
                return foot + along * (length * up) + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * (wide * r);
            }
            var tip = foot + along * length + u * wide * .22f;
            var middle = Color.Lerp(low, high, .6f);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(0f, .72f, i), b = Ring(0f, .72f, i + 1), c = Ring(.66f, 1f, i + 1), d = Ring(.66f, 1f, i), heart = foot + along * length * .4f;
                m.Tri(a, b, c, low, low, middle, heart);
                m.Tri(a, c, d, low, middle, middle, heart);
                m.Tri(d, c, tip, middle, middle, high, heart);
                m.Tri(a, b, foot, low, low, low, heart);
            }
        }

        static Color Light(string hex, float alpha = 1f) { var c = Rgb(hex).linear; c.a = alpha; return c; }

        static Mesh IceMesh(string name, Mesh made)
        {
            string path = IceArt + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { AssetDatabase.CreateAsset(made, path); return made; }
            // (not CopySerialized: what is drawn would stay the old mesh until Unity is started again)
            var uv = new System.Collections.Generic.List<Vector2>();
            mesh.Clear();
            mesh.indexFormat = made.indexFormat;
            mesh.SetVertices(made.vertices);
            if (made.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) mesh.SetNormals(made.normals);
            if (made.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
            {
                if (made.GetVertexAttributeFormat(UnityEngine.Rendering.VertexAttribute.Color) == UnityEngine.Rendering.VertexAttributeFormat.UNorm8) mesh.colors32 = made.colors32;
                else mesh.colors = made.colors;
            }
            for (int channel = 0; channel < 2; channel++)
            {
                made.GetUVs(channel, uv);
                if (uv.Count > 0) mesh.SetUVs(channel, uv);
            }
            mesh.SetTriangles(made.triangles, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static Material IceMaterial(string name, string shader, System.Action<Material> set)
        {
            string path = IceArt + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = Shader.Find(shader);
            set(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material ShardMaterial() => IceMaterial("IceShard", "HitMaster/Cube Shard", m => { m.SetColor("_Ink", Rgb("12336e")); m.SetFloat("_Width", .028f); });

        static Mesh SplinterMesh()
        {
            var m = new ForestStage.Sculpt(5) { Bright = true };
            Crystal(m, Vector3.down * .5f, Vector3.up, 1f, .3f, .4f, Color.white, Color.white, 5);
            var mesh = m.MakeProp();
            mesh.colors32 = System.Array.ConvertAll(mesh.colors, c => (Color32)Color.white);   // a particle system wants bytes
            return IceMesh("Splinter", mesh);
        }

        /// <summary>A block hacked out of ice, cut like a gem: a wall, a slanted shoulder and a top with a low ridge. What the legs are stuck in.</summary>
        static void Chunk(ForestStage.Sculpt m, System.Func<float, float, float> R, float radius, float height, int sides, Color low, Color high, Color top, Color crest)
        {
            Vector3[] foot = new Vector3[sides], shoulder = new Vector3[sides], edge = new Vector3[sides];
            float turn = R(0f, 6.28f);
            for (int i = 0; i < sides; i++)
            {
                float a = turn + (i + R(-.14f, .14f)) / sides * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                float tall = height * R(.88f, 1.06f);
                foot[i] = way * radius * R(.96f, 1.06f) + Vector3.down * .06f;
                shoulder[i] = way * radius * R(.9f, .97f) + Vector3.up * tall * .7f;
                edge[i] = way * radius * R(.66f, .74f) + Vector3.up * tall;
            }
            Vector3 ground = Vector3.down * .06f, heart = Vector3.up * height * .4f;
            var crown = new Vector3(R(-.16f, .16f) * radius, height * 1.2f, R(-.16f, .16f) * radius);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                m.Tri(foot[i], foot[j], shoulder[j], low, low, high, heart);
                m.Tri(foot[i], shoulder[j], shoulder[i], low, high, high, heart);
                m.Tri(shoulder[i], shoulder[j], edge[j], high, high, top, heart);
                m.Tri(shoulder[i], edge[j], edge[i], high, top, top, heart);
                m.Tri(edge[i], edge[j], crown, top, top, crest, heart);
                m.Tri(foot[i], foot[j], ground, low, low, low, heart);
            }
        }

        static void BuildIceBlock()
        {
            var random = new System.Random(4);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var m = new ForestStage.Sculpt(9) { Bright = true };
            ForestStage.Sculpt clear = null;
            if (IceOverHead)
            {
                // the clear block he stands in ...
                clear = new ForestStage.Sculpt(3) { Bright = true };
                Crystal(clear, new Vector3(0, -.05f, 0), new Vector3(.05f, 1, .02f), 2.75f, .98f, .3f, Light("0f62d8"), Light("4fc0ff"), 7);
                // ... and the crystals that shot up around it: low in front, so that his face stays in sight from both sides
                const int around = 9;
                for (int i = 0; i < around; i++)
                {
                    float a = (i + R(-.22f, .22f)) / around * Mathf.PI * 2f;
                    var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    float side = Mathf.Abs(way.x), length = Mathf.Lerp(.75f, 1.75f, side) * R(.86f, 1.14f);
                    Crystal(m, way * R(.62f, .78f) + Vector3.down * .08f, Vector3.up + way * R(.34f, .62f), length, R(.2f, .31f), R(0, 6), Light("2478dc"), Light(i % 3 == 0 ? "ffffff" : "a8ecff"));
                }
            }
            else
            {
                // a solid block up to his hips and wider than he is, so that it is seen from above ...
                Chunk(m, R, .92f, .62f, 6, Light("1f6fd6"), Light("5cbcff"), Light("a4e6ff"), Light("eefbff"));
                // ... and crystals that shot out of its sides. None in front and behind: all of him stays in sight
                const int around = 10;
                for (int i = 0; i < around; i++)
                {
                    float a = (i + .5f + R(-.2f, .2f)) / around * Mathf.PI * 2f;
                    var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    float side = Mathf.Abs(way.x);
                    if (side < .45f) continue;
                    float length = Mathf.Lerp(.75f, 1.2f, side) * R(.88f, 1.12f);
                    Crystal(m, way * R(.7f, .8f) + Vector3.up * .1f, Vector3.up + way * R(.55f, .85f), length, R(.22f, .3f), R(0, 6), Light("2478dc"), Light(i % 3 == 0 ? "ffffff" : "a8ecff"));
                }
            }
            // splinters on the ground around it
            float rim = IceOverHead ? .94f : 1.12f;
            for (int i = 0; i < 8; i++)
            {
                float a = (i + .5f + R(-.3f, .3f)) / 8f * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                Crystal(m, way * rim * R(.92f, 1.08f) + Vector3.down * .06f, Vector3.up + way * R(.7f, 1.2f), R(.34f, .62f), R(.12f, .18f), R(0, 6), Light("3a93ec"), Light("d9f7ff"), 5);
            }

            var root = new GameObject("IceBlock");
            try
            {
                var ice = root.AddComponent<IceBlock>();
                var crystals = new GameObject("Crystals").transform;
                crystals.SetParent(root.transform, false);
                ice.crystals = crystals;
                Renderer Part(string name, Mesh mesh, Material mat)
                {
                    var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(crystals, false);
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.GetComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    return r;
                }
                Part("Shards", IceMesh("IceShards", m.MakeProp()), ShardMaterial());
                if (clear != null) Part("Shell", IceMesh("IceShell", clear.Make(Vector3.one)), IceMaterial("IceShell", "HitMaster/Ice Shell", m2 => { m2.SetFloat("_Clear", .46f); m2.SetColor("_Rim", Rgb("d8f6ff")); }));
                var air = Air(root.transform, ToonSprite("snowflake"), 1f, 9, 1.1f, .3f, .7f, Color.white, C(170, 236, 255));
                var main = air.main;
                main.playOnAwake = true;
                ice.breakVfx = IceBreak("VFX_Ice_Break", 22, 1f, true);
                ice.meltVfx = IceBreak("VFX_Ice_Melt", 9, .7f, false);
                PrefabUtility.SaveAsPrefabAsset(root, DesignDir + "IceBlock.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>The block bursts: a star of light, splinters of ice in all directions, and cold air.</summary>
        static GameObject IceBreak(string name, int pieces, float power, bool flash)
        {
            var root = NewSystem(name, null, ToonSprite("cloud_2x2_outlined"), false);
            var m = root.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.4f, .75f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.6f * power, 3.8f * power);
            m.startSize = new ParticleSystem.MinMaxCurve(.7f, 1.25f);
            m.startRotation = new ParticleSystem.MinMaxCurve(-.5f, .5f);
            m.startColor = new ParticleSystem.MinMaxGradient(Rgb("ffffff"), Rgb("bfeeff"));
            m.stopAction = ParticleSystemStopAction.Destroy;
            Burst(root, flash ? 9 : 6);
            Cone(root, 82, .5f, new Vector3(-90, 0, 0));
            Drag(root, .7f, .12f);
            Sheet(root, 2);
            ColorOverLife(root, Color.white, Color.white, .5f);
            SizeOverLife(root, new Keyframe(0, .35f), new Keyframe(.3f, 1), new Keyframe(1, .3f));
            root.GetComponent<ParticleSystemRenderer>().sortingOrder = -1;

            var shards = NewSystem("Splinters", root.transform, ShardMaterial(), false);
            shards.transform.localPosition = Vector3.up * (.8f * IceHigh);
            m = shards.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .95f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3.4f * power, 8.6f * power);
            m.startSize = new ParticleSystem.MinMaxCurve(.24f, .72f);
            m.startRotation3D = true;
            m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
            m.startColor = new ParticleSystem.MinMaxGradient(Rgb("e8fbff"), Rgb("5cc4ff"));
            m.gravityModifier = 1.9f;
            Burst(shards, pieces);
            var shape = shards.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = .55f;
            shape.rotation = new Vector3(-90, 0, 0);
            var spin = shards.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-9, 9);
            SizeOverLife(shards, new Keyframe(0, 1), new Keyframe(.65f, 1), new Keyframe(1, 0));
            var r = shards.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = SplinterMesh();
            r.alignment = ParticleSystemRenderSpace.World;
            r.enableGPUInstancing = false;      // the shader reads the colour of a particle from its corners

            var stars = NewSystem("Stars", root.transform, ToonSprite("sparkle2"), false);
            stars.transform.localPosition = Vector3.up * (.9f * IceHigh);
            m = stars.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f * power, 5.5f * power);
            m.startSize = new ParticleSystem.MinMaxCurve(.25f, .7f);
            m.startColor = new ParticleSystem.MinMaxGradient(Color.white, Rgb("9fe9ff"));
            Burst(stars, flash ? 14 : 7);
            shape = stars.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .5f;
            Drag(stars, .5f, .1f);
            SizeOverLife(stars, new Keyframe(0, .3f), new Keyframe(.2f, 1), new Keyframe(1, 0));
            stars.GetComponent<ParticleSystemRenderer>().sortingOrder = 3;

            Lifted(root);
            if (!flash) return SaveVfx(root.gameObject, name);
            var star = NewSystem("Flash", root.transform, ToonSprite("explosion_spike02"), false);
            star.transform.localPosition = Vector3.up * (.9f * IceHigh);
            m = star.main;
            m.startLifetime = .16f;
            m.startSize = 4.4f;
            m.startColor = Rgb("e9fbff");
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            Burst(star, 1);
            SizeOverLife(star, new Keyframe(0, .45f), new Keyframe(.4f, 1), new Keyframe(1, .1f));
            star.GetComponent<ParticleSystemRenderer>().sortingOrder = 2;
            Wave("Ring", root.transform, "slash_circle01", 3.3f, .34f, Rgb("8fe0ff"));
            return SaveVfx(root.gameObject, name);
        }

        /// <summary>A ring that runs outwards flat on the ground, up to 'wide' metres across.</summary>
        static ParticleSystem Wave(string name, Transform parent, string texture, float wide, float life, Color color, float delay = 0f) =>
            Wave(name, parent, ToonSprite(texture), wide, life, color, delay);

        static ParticleSystem Wave(string name, Transform parent, Material picture, float wide, float life, Color color, float delay)
        {
            var ps = NewSystem(name, parent, picture, false);
            ps.transform.localPosition = Vector3.up * .06f;
            var m = ps.main;
            m.startLifetime = life;
            m.startSize = wide * Lying;
            m.startColor = color;
            m.startDelay = delay;
            Burst(ps, 1);
            ColorOverLife(ps, Color.white, Color.white, .4f);
            SizeOverLife(ps, new Keyframe(0, .12f, 0, 4.2f), new Keyframe(.45f, .86f), new Keyframe(1, 1));
            ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            return ps;
        }

        /// <summary>Frost's ulti: a ball of ice with a tail of cold flames and stars left hanging in the air behind it.</summary>
        static Projectile IceComet()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(ChampionDir + "Projectile_Frostball.prefab"));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            try
            {
                go.name = "Projectile_IceComet";
                var p = go.GetComponent<Projectile>();
                var spin = p.spinVisual;
                foreach (var old in new[] { p.trail ? p.trail.gameObject : null, p.sparkles ? p.sparkles.gameObject : null }) if (old) Object.DestroyImmediate(old);
                for (int i = spin.childCount - 1; i >= 0; i--) Object.DestroyImmediate(spin.GetChild(i).gameObject);

                Orb(spin, "Comet", 0, null, 2.05f, 1.9f);
                var mat = spin.Find("Orb").GetComponent<MeshRenderer>().sharedMaterial;
                string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" }, colors = { "123a86", "2f9bff", "7fdcff", "d6f8ff", "ffffff" };
                for (int i = 0; i < names.Length; i++) mat.SetColor(names[i], Rgb(colors[i]));
                mat.SetFloat("_Glow", .85f);
                EditorUtility.SetDirty(mat);

                p.trail = Ribbon(go.transform, "Trail", TrailMaterial("Frost", .75f, 2.4f, .7f), .34f, .95f, Vector3.zero);
                p.sparkles = Wake(go.transform, "Sparkles", "sparkle2", Color.white, Rgb("8fe8ff"), .85f, .95f, 2.6f, .5f, .04f, 1.2f);
                Wake(go.transform, "Flakes", "snowflake", Color.white, Rgb("a8ecff"), .42f, .8f, 2.2f, .55f, .15f);
                p.kind = ShotKind.Frost;
                p.radius = .46f;
                p.freezeTime = 2f;
                p.impactVfx = BuildImpact("Ice", "sparkle2", 1, "ffffff", "8fe0ff", "d9f7ff", 1.35f);
                return PrefabUtility.SaveAsPrefabAsset(go, PowerDir + "Projectile_IceComet.prefab").GetComponent<Projectile>();
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ------------------------------------------------------------------ explosions

        /// <summary>Balls of fire that open like in a cartoon: a full ball, then a crescent, then nothing. They cool down on the way.</summary>
        static ParticleSystem Balls(string name, Transform parent, int count, Vector2 size, Vector2 life, Vector2 speed, float angle, float radius, int order, float delay = 0f)
        {
            var ps = NewSystem(name, parent, ToonSprite("explosion_round_outlined_3x3"), false);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            m.startDelay = delay;
            Burst(ps, count);
            Cone(ps, angle, radius, new Vector3(-90, 0, 0));
            Drag(ps, .5f, .16f);
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 3;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0, 0, 0), new Keyframe(.42f, 0, 0, 0), new Keyframe(1, .999f, 2.4f, 0)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Rgb("fffbd8"), 0), new GradientColorKey(Rgb("ffd23a"), .16f), new GradientColorKey(Rgb("ff8a14"), .38f), new GradientColorKey(Rgb("f0430c"), .62f), new GradientColorKey(Rgb("8a1f1c"), 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            col.color = g;
            SizeOverLife(ps, new Keyframe(0, .3f, 0, 7f), new Keyframe(.22f, 1.06f), new Keyframe(.4f, 1), new Keyframe(1, .92f));
            ps.GetComponent<ParticleSystemRenderer>().sortingOrder = order;
            return ps;
        }

        static ParticleSystem Smoke(string name, Transform parent, int count, Vector2 size, Vector2 life, Vector2 rise, float radius, float delay, Color from, Color to)
        {
            var ps = NewSystem(name, parent, ToonSprite("cloud_2x2_outlined"), false);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            m.startSpeed = new ParticleSystem.MinMaxCurve(rise.x, rise.y);
            m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            m.startRotation = new ParticleSystem.MinMaxCurve(-.7f, .7f);
            m.startColor = new ParticleSystem.MinMaxGradient(from, to);
            m.startDelay = delay;
            Burst(ps, count);
            Cone(ps, 34, radius, new Vector3(-90, 0, 0));
            Drag(ps, .55f, .07f);
            Sheet(ps, 2);
            ColorOverLife(ps, Color.white, Color.white, .45f);
            SizeOverLife(ps, new Keyframe(0, .3f), new Keyframe(.3f, 1), new Keyframe(1, .55f));
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-.7f, .7f);
            ps.GetComponent<ParticleSystemRenderer>().sortingOrder = -2;
            return ps;
        }

        /// <summary>Glowing streaks.</summary>
        static ParticleSystem Streaks(Transform parent, int count, float speed, float size)
        {
            var ps = NewSystem("Sparks", parent, AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_FX_SoftAdd.mat"), false);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.28f, .6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .5f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size);
            m.startColor = new ParticleSystem.MinMaxGradient(Rgb("fff0a0"), Rgb("ff8a1f"));
            m.gravityModifier = 1.5f;
            Burst(ps, count);
            Cone(ps, 66, .3f, new Vector3(-90, 0, 0));
            Drag(ps, 2f, .05f);
            SizeOverLife(ps, new Keyframe(0, 1), new Keyframe(.6f, .8f), new Keyframe(1, 0));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = .055f;
            r.lengthScale = 1.6f;
            r.sortingOrder = 4;
            return ps;
        }

        static ParticleSystem Star(string name, Transform parent, float size, float life, Color color, int order)
        {
            var ps = NewSystem(name, parent, ToonSprite("explosion_spike02"), false);
            var m = ps.main;
            m.startLifetime = life;
            m.startSize = size;
            m.startColor = color;
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            Burst(ps, 1);
            SizeOverLife(ps, new Keyframe(0, .4f), new Keyframe(.35f, 1), new Keyframe(1, .1f));
            ps.GetComponent<ParticleSystemRenderer>().sortingOrder = order;
            return ps;
        }

        /// <summary>The picture of a shock wave: a hard edge outside that gets softer inwards. Its edge is at 97 % of the picture.</summary>
        static Material BlastWave()
        {
            const string path = "Assets/_Project/Art/Breakwater/BlastWave.png";
            const int size = 512;
            if (!System.IO.File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float r = new Vector2(x + .5f - size * .5f, y + .5f - size * .5f).magnitude / (size * .5f);
                        float a = Mathf.Pow(Mathf.InverseLerp(.52f, .88f, r), 2.4f) * Mathf.InverseLerp(.97f, .962f, r);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                    }
                tex.SetPixels32(px);
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var import = (TextureImporter)AssetImporter.GetAtPath(path);
                import.alphaIsTransparency = true;
                import.wrapMode = TextureWrapMode.Clamp;
                import.maxTextureSize = 256;
                import.SaveAndReimport();
            }
            var mat = LeagueMaterial("BlastWave", null);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        /// <summary>The light of the fire on the ground around it.</summary>
        static void Glow(Transform parent, float wide, float life)
        {
            var ps = NewSystem("Glow", parent, AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_FX_SoftAdd.mat"), false);
            ps.transform.localPosition = Vector3.up * .045f;
            var m = ps.main;
            m.startLifetime = life;
            m.startSize = wide * Lying;
            m.startColor = new Color(1f, .50f, .13f, .85f);
            Burst(ps, 1);
            ColorOverLife(ps, Color.white, Color.white, .3f);
            SizeOverLife(ps, new Keyframe(0, .55f), new Keyframe(.12f, 1), new Keyframe(1, .85f));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sortingOrder = -4;
        }

        /// <summary>The edge of what is hit, in the thrower's team colour.</summary>
        static void TeamRing(Transform parent, float radius, float life)
        {
            var ring = NewSystem("Tint_Ring", parent, AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_FX_RingAdd.mat"), false);
            ring.transform.localPosition = Vector3.up * .05f;
            var m = ring.main;
            m.startLifetime = life;
            m.startSize = radius * 2.35f * Lying;        // the line ends at 85 % of its picture
            Burst(ring, 1);
            ColorOverLife(ring, Color.white, Color.white, .5f);
            SizeOverLife(ring, new Keyframe(0, .2f, 0, 6), new Keyframe(.25f, .95f), new Keyframe(1, 1));
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        }

        static void Scorch(Transform parent, float wide, float life)
        {
            var ps = NewSystem("Scorch", parent, ToonSprite("decal_scorch"), false);
            ps.transform.localPosition = Vector3.up * .035f;
            var m = ps.main;
            m.startLifetime = life;
            m.startSize = wide * Lying;
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            m.startColor = new Color(.10f, .05f, .09f, .72f);
            Burst(ps, 1);
            ColorOverLife(ps, Color.white, Color.white, .55f);
            SizeOverLife(ps, new Keyframe(0, .5f), new Keyframe(.06f, 1), new Keyframe(1, 1));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sortingOrder = -5;
        }

        /// <summary>A normal bomb: flash, balls of fire, dark smoke, pieces of the ground, streaks, a wave of dust and a burnt spot.</summary>
        static GameObject Explosion()
        {
            const string name = "VFX_Explosion";
            var root = Star(name, null, 5.6f, .15f, Rgb("fffbe0"), 6);
            var main = root.main;
            main.duration = 1.8f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var t = root.transform;
            Star("Star", t, 3.9f, .2f, Rgb("ffc42a"), 5);
            var heart = Balls("Fire heart", t, 1, new Vector2(3.1f, 3.1f), new Vector2(.42f, .42f), Vector2.zero, 0, .01f, 2);
            heart.transform.localPosition = Vector3.up * .55f;
            Balls("Fire", t, 9, new Vector2(1.05f, 1.85f), new Vector2(.42f, .7f), new Vector2(3.4f, 7.2f), 74, .35f, 3, .02f);
            Balls("Fire tips", t, 7, new Vector2(.45f, .85f), new Vector2(.36f, .62f), new Vector2(6f, 11f), 66, .3f, 1, .03f);
            Smoke("Smoke", t, 7, new Vector2(1.3f, 2.1f), new Vector2(.85f, 1.3f), new Vector2(1.8f, 4.2f), .6f, .1f, Rgb("4a3d57"), Rgb("6e5f78"));
            Ground(t, 11, 6.4f, 1.15f, Rgb("ffe9c4"));
            Streaks(t, 22, 17f, .3f);
            Pieces(t, 9, 1.05f);
            Embers(t, 9, .8f);
            TeamRing(t, BlastLook, .5f);
            Wave("Wave", t, BlastWave(), BlastLook * 3f, .32f, Rgb("fffaf0"), 0f);
            Glow(t, BlastLook * 3.4f, .55f);
            Scorch(t, BlastLook * 1.8f, 1.7f);
            StopWhenDone(root);
            Scaled(root);
            return SaveVfx(root.gameObject, name);
        }

        /// <summary>One that hit nothing and hops on: small enough to see the bomb fly out of it.</summary>
        static GameObject HopExplosion()
        {
            const string name = "VFX_Explosion_Hop";
            var root = Star(name, null, 3.4f, .13f, Rgb("fff3c0"), 4);
            var main = root.main;
            main.duration = 1.2f;
            var t = root.transform;
            Balls("Fire", t, 6, new Vector2(.55f, 1f), new Vector2(.3f, .48f), new Vector2(3.4f, 6.6f), 84, .5f, 2);
            Ground(t, 8, 5.4f, .85f, Rgb("ffe9c4"));
            Streaks(t, 10, 12f, .22f);
            TeamRing(t, BlastLook, .42f);
            Scorch(t, BlastLook * 1.1f, 1.1f);
            StopWhenDone(root);
            Scaled(root);
            return SaveVfx(root.gameObject, name);
        }

        /// <summary>The ulti: a mushroom of fire and smoke, twice the wave, and a word for it.</summary>
        static GameObject MegaExplosion()
        {
            const string name = "VFX_Explosion_Mega";
            var root = Star(name, null, 12f, .2f, Rgb("fffbe0"), 8);
            var main = root.main;
            main.duration = 2.6f;
            var t = root.transform;
            Star("Star", t, 8.4f, .28f, Rgb("ffc42a"), 7);
            var heart = Balls("Fire heart", t, 1, new Vector2(6.4f, 6.4f), new Vector2(.6f, .6f), Vector2.zero, 0, .01f, 2);
            heart.transform.localPosition = Vector3.up * 1f;
            Balls("Fire", t, 16, new Vector2(1.7f, 3.1f), new Vector2(.6f, 1f), new Vector2(6.5f, 15f), 80, .9f, 3, .02f);
            Balls("Fire tips", t, 12, new Vector2(.7f, 1.4f), new Vector2(.5f, .85f), new Vector2(9f, 17f), 68, .6f, 1, .03f);
            // the stem and the cap of the mushroom
            var stem = Balls("Stem", t, 8, new Vector2(1.5f, 2.3f), new Vector2(.7f, 1.05f), new Vector2(4f, 13f), 7, .35f, 4, .08f);
            stem.transform.localPosition = Vector3.up * .5f;
            var cap = Smoke("Smoke cap", t, 9, new Vector2(2.2f, 3.3f), new Vector2(1.3f, 1.9f), new Vector2(.5f, 2.2f), 1.5f, .16f, Rgb("4a3d57"), Rgb("786884"));
            cap.transform.localPosition = Vector3.up * 3f;
            Smoke("Smoke", t, 10, new Vector2(1.8f, 2.9f), new Vector2(1.1f, 1.7f), new Vector2(2.4f, 6f), 1.3f, .1f, Rgb("4a3d57"), Rgb("6e5f78"));
            Ground(t, 20, 12f, 1.9f, Rgb("ffe9c4"));
            Streaks(t, 36, 27f, .46f);
            Pieces(t, 18, 1.75f);
            Embers(t, 16, 1.7f);
            TeamRing(t, MegaBlast, .7f);
            Wave("Wave", t, BlastWave(), MegaBlast * 3f, .38f, Rgb("fffaf0"), 0f);
            Wave("Wave 2", t, BlastWave(), MegaBlast * 3f, .5f, Rgb("ffc873"), .14f);
            Glow(t, MegaBlast * 3.2f, .9f);
            Scorch(t, MegaBlast * 1.7f, 2.4f);
            var word = NewSystem("Word", t, LeagueMaterial("Cast_txt_boom", "Text/txt_boom"), false);
            word.transform.localPosition = new Vector3(0, 3.6f, 0);
            var m = word.main;
            m.startLifetime = .95f;
            m.startSize = 5.2f;
            m.startRotation = -.12f;
            m.startColor = Rgb("ffe23a");
            m.startDelay = .05f;
            Burst(word, 1);
            ColorOverLife(word, Color.white, Color.white, .75f);
            SizeOverLife(word, new Keyframe(0, .2f, 0, 9), new Keyframe(.14f, 1.16f), new Keyframe(.24f, 1), new Keyframe(.8f, 1.05f), new Keyframe(1, .6f));
            word.GetComponent<ParticleSystemRenderer>().sortingOrder = 9;
            StopWhenDone(root);
            Scaled(root);
            return SaveVfx(root.gameObject, name);
        }

        /// <summary>Dust that runs over the ground.</summary>
        static void Ground(Transform parent, int count, float speed, float size, Color tint)
        {
            var dust = Puffs("Dust", parent, count, speed, size, tint);
            Cone(dust, 89, .7f, new Vector3(-90, 0, 0));
            dust.GetComponent<ParticleSystemRenderer>().sortingOrder = -3;
        }

        static void Pieces(Transform parent, int count, float scale)
        {
            var ps = Flying("Pieces", parent, count, scale);
            var m = ps.main;
            m.startColor = new ParticleSystem.MinMaxGradient(Rgb("5a4a66"), Rgb("a8865f"));
            m.startSpeed = new ParticleSystem.MinMaxCurve(4.6f * scale, 10f * scale);
        }

        static void Embers(Transform parent, int count, float radius)
        {
            var ps = NewSystem("Embers", parent, ToonSprite("sparkle2"), false);
            ps.transform.localPosition = Vector3.up * .5f;
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.7f, 1.3f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 2.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(.16f, .36f);
            m.startColor = new ParticleSystem.MinMaxGradient(Rgb("ffe07a"), Rgb("ff7a1f"));
            m.gravityModifier = -.22f;
            Burst(ps, count);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            SizeOverLife(ps, new Keyframe(0, .3f), new Keyframe(.2f, 1), new Keyframe(1, 0));
            ps.GetComponent<ParticleSystemRenderer>().sortingOrder = 5;
        }

        /// <summary>The whole effect grows and shrinks with its object (GameFeel sets the size to the blast radius).</summary>
        static void Scaled(ParticleSystem root)
        {
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true)) { var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; }
            Lifted(root);
        }

        /// <summary>Pictures that face the camera are drawn half their size nearer to it, or the ground would cut off their lower half in a straight line.</summary>
        static void Lifted(ParticleSystem root)
        {
            foreach (var r in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                if (r.renderMode == ParticleSystemRenderMode.Billboard) r.pivot = new Vector3(0, 0, .5f);
                r.maxParticleSize = 5f;     // Unity makes everything smaller than half of the screen; the big rings would never reach their size
            }
        }
    }
}
