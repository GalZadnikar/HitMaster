using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Gulp, the legendary hero: a hungry monster made of night sky with a black hole in his belly.
    // This builds everything of his (skin, orb, shot, black hole, moons, roster entry); HitMasterBuilder.GulpMotion.cs
    // makes his animations. Safe to run again. Balance numbers that were changed in the Inspector are kept.
    public static partial class HitMasterBuilder
    {
        const string DesignPath = "Assets/_Project/Art/Resources/HeroDesign/";
        internal const string LegendName = "Gulp";
        internal const int LegendIndex = 6;

        [MenuItem("HitMaster/Build Legendary Hero (Gulp)")]
        public static void BuildGulp()
        {
            var roster = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include);
            if (Application.isPlaying || roster == null) { Debug.LogWarning("Open the game scene (not in Play mode) to build Gulp."); return; }
            AddLegend(roster);
            SetRarities(roster);
            EditorUtility.SetDirty(roster);
            EditorSceneManager.MarkSceneDirty(roster.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[HitMaster] Gulp is in the roster (" + roster.list.Length + " heroes).");
        }

        internal static void SetRarities(Champions roster)
        {
            foreach (var def in roster.list)
                def.rarity = def.displayName == LegendName ? Rarity.Legendary
                    : def.displayName == "Blaze" || def.displayName == "Prism" || def.displayName == "Volt" ? Rarity.Epic
                    : def.displayName == "Bombo" || def.displayName == "Frost" || def.displayName == "Buzzy" ? Rarity.Rare : Rarity.Common;
        }

        internal static void AddLegend(Champions roster)
        {
            var old = roster.list.FirstOrDefault(d => d.displayName == LegendName);
            var def = old ?? new ChampionDef
            {
                displayName = LegendName, tagline = "Black hole that drags you in",
                description = "Throw the orb, then tap fire again: it opens into a black hole that drags the enemy to its middle and snaps shut. Get them out of position, or onto a trap.",
                kind = ShotKind.Void,
                health = 105f, moveSpeed = 3.9f,
                damage = 24f, projectileSpeed = 12.5f, range = 14f, windup = 0.16f, maxAmmo = 2, reloadTime = 2.2f, fireInterval = 0.35f,
                childDamage = 24f, childSpeed = 13f, childRange = 14f,
                bonuses = new[] { BonusType.RapidFire, BonusType.Heal, BonusType.Speed, BonusType.Damage, BonusType.Special },
                specialLabel = "FEAST", specialAnnouncement = "FEAST!",
            };
            def.color = Rgb("ffba26");
            def.shotHint = "<color=#FFDF69>Tap fire again</color> to open a black hole.";
            def.specialHint = "Bigger hole that swallows shots";
            def.lookParts = new[] { "MainBody06", "Mouth15", "Horn12" };                 // his eyes are painted on the skin (HitMaster/Cosmic)
            HeroDesign.InkParts("Mouth15");
            def.ownBody = SkyMaterial();
            def.ownDetail = GoldMaterial("Gulp_Face", "ffc53d", "ffe9a8");
            def.ownHorns = GoldMaterial("Gulp_Horns", "ffb21f", "fff0b8");
            def.ownBodyMesh = SkyBody();
            def.extras = BuildExtras();
            CardMaterials();
            BuildVoidShots(def);
            BuildCastVoid();
            def.portrait = AssetDatabase.LoadAssetAtPath<Sprite>(LeaguePath + LegendName + ".png");
            def.specialIcon = AssetDatabase.LoadAssetAtPath<Sprite>(LeaguePath + "Hole.png");
            def.cardArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Breakwater/HeroCards/" + LegendName + ".png");
            BuildGulpMotion();
            string path = LeaguePath + LegendName + ".overrideController";
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            RuntimeAnimatorController basis = roster.list[0].animations != null ? roster.list[0].animations.runtimeAnimatorController : null;
            if (!ac)
            {
                ac = new AnimatorOverrideController(basis);
                AssetDatabase.CreateAsset(ac, path);
            }
            if (basis != null) ac.runtimeAnimatorController = basis;
            BindMotion(ac, LegendName);
            def.animations = ac;
            if (old == null) roster.list = roster.list.Concat(new[] { def }).ToArray();
        }

        // ---------------------------------------------------------------- skin

        static Material Asset(string path, string shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find(shader);
            return mat;
        }

        static Material Keep(Material mat)
        {
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        static Material SkyMaterial() => Keep(Asset(LeaguePath + "Gulp_Skin.mat", "HitMaster/Cosmic"));

        /// <summary>The Party Monster atlas, all in gold: its light parts (teeth, eyes) stay the brightest.</summary>
        static Material GoldMaterial(string name, string gold, string rim)
        {
            var mat = Asset(LeaguePath + name + ".mat", "HitMaster/League");
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Breakwater/Azure Details.mat");
            mat.CopyPropertiesFromMaterial(source);
            mat.SetColor("_Team", Rgb(gold));
            mat.SetFloat("_Accent", .86f);
            mat.SetColor("_Rim", Rgb(rim));
            mat.SetColor("_Ink", Rgb("2a0a1e"));
            return Keep(mat);
        }

        /// <summary>What stands behind the heroes on their cards (HeroBackdrop): a comic picture, and the living sky of a legendary one.</summary>
        internal static void CardMaterials()
        {
            const string clouds = "Assets/_Project/Art/Breakwater/CardClouds.png";   // Tools/draw_card_clouds.py
            var importer = AssetImporter.GetAtPath(clouds) as TextureImporter;
            if (importer && (importer.sRGBTexture || importer.wrapMode != TextureWrapMode.Repeat))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }
            Keep(Asset(DesignPath + "ComicCard.mat", "HitMaster/UI Comic"));
            Keep(Asset(DesignPath + "GrayCard.mat", "HitMaster/UI Gray"));
            var sky = Asset(DesignPath + "CosmicCard.mat", "HitMaster/UI Cosmic");
            sky.SetTexture("_Clouds", AssetDatabase.LoadAssetAtPath<Texture2D>(clouds));
            sky.SetColor("_Night", Rgb("160750"));
            sky.SetColor("_Violet", Rgb("7a2cf0"));
            sky.SetColor("_Pink", Rgb("d92bdc"));
            sky.SetColor("_Blue", Rgb("2f52f2"));
            sky.SetColor("_Gold", Rgb("ffcc4d"));
            Keep(sky);
        }

        /// <summary>His body mesh: the same as the hero design's, plus every point's place in the modelled pose (TEXCOORD2).</summary>
        static Mesh SkyBody()
        {
            var source = Load<Mesh>(DesignPath + "MainBody06.asset");
            string path = DesignPath + "GulpBody.asset";
            var copy = Object.Instantiate(source);
            copy.name = "GulpBody";
            copy.SetUVs(2, source.vertices.ToList());
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old)
            {
                AssetDatabase.CreateAsset(copy, path);
                return copy;
            }
            EditorUtility.CopySerialized(copy, old);
            Object.DestroyImmediate(copy);
            EditorUtility.SetDirty(old);
            AssetDatabase.SaveAssetIfDirty(old);
            return old;
        }

        // ---------------------------------------------------------------- what he wears: a vortex under him, moons, stardust

        static HeroExtras BuildExtras()
        {
            var root = new GameObject("GulpExtras");
            var extras = root.AddComponent<HeroExtras>();

            var vortexMat = Asset(LeaguePath + "Gulp_Vortex.mat", "HitMaster/Black Hole");
            vortexMat.SetFloat("_Bite", .52f);
            Keep(vortexMat);
            var vortex = Primitive(PrimitiveType.Quad, "Vortex", root.transform, vortexMat);
            vortex.transform.localPosition = new Vector3(0, .035f, 0);
            vortex.transform.localRotation = Quaternion.Euler(90, 0, 0);
            vortex.transform.localScale = Vector3.one * 1.35f;
            var r = vortex.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var orbit = new GameObject("Moons").AddComponent<HeroOrbit>();
            orbit.transform.SetParent(root.transform, false);
            string[] tints = { "ffba26", "ff4fb8", "8a4bff" };
            float[] sizes = { .17f, .125f, .1f };
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2 / 3 + .4f;
                var moon = Primitive(PrimitiveType.Sphere, "Moon" + i, orbit.transform, GoldMaterial("Gulp_Moon" + i, tints[i], "ffffff"));
                moon.transform.localPosition = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (.98f + .06f * i);
                moon.transform.localScale = Vector3.one * sizes[i];
                moon.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            // stars that rise around him
            var dust = NewSystem("Stardust", root.transform, ToonSprite("sparkle2"), false);
            dust.transform.localPosition = Vector3.up * .15f;
            var main = dust.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 2;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.07f, .17f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(Rgb("ffe08a"), Rgb("ff7fd0"));
            main.maxParticles = 14;
            var emission = dust.emission;
            emission.rateOverTime = 7;
            var shape = dust.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .72f;
            shape.radiusThickness = .3f;
            shape.rotation = new Vector3(90, 0, 0);
            var velocity = dust.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(.35f, .95f);
            SizeOverLife(dust, new Keyframe(0, 0), new Keyframe(.3f, 1), new Keyframe(1, 0));

            extras.pieces = new[]
            {
                new HeroExtras.Piece { part = vortex },
                new HeroExtras.Piece { part = orbit.gameObject },
                new HeroExtras.Piece { part = dust.gameObject },
            };
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ChampDir + "/GulpExtras.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<HeroExtras>();
        }

        // ---------------------------------------------------------------- the orb in his hand, his shot and the hole

        static void BuildCastVoid()
        {
            var root = new GameObject("CastVoid");
            try
            {
                SpellOrb(root.transform, "Void", 3, null, 1.02f, .02f);
                PalmLayer(root.transform, "sparkle2", Rgb("ffd27a"), .17f, .7f, 9, .34f, .05f, 2.4f);
                PrefabUtility.SaveAsPrefabAsset(root, DesignPath + "CastVoid.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void BuildVoidShots(ChampionDef def)
        {
            var add = Load<Material>(MatDir + "/M_FX_SoftAdd.mat");
            var trail = Load<Material>(MatDir + "/M_FX_TrailAdd.mat");
            var shadow = Load<Material>(MatDir + "/M_BlobShadow.mat");
            var alpha = Load<Material>(MatDir + "/M_FX_SoftAlpha.mat");
            var pink = Rgb("ff4fb8");

            var orb = NewProjectile("Projectile_Void", ShotKind.Void, 1f, shadow, trail, add, pink, .3f, .7f, 6f, out _, out GameObject root);
            orb.radius = .42f;
            orb.minSplitDistance = 1.5f;
            orb.holePrefab = BuildHole();
            def.projectile = SaveProjectile(root, "Projectile_Void");

            var spit = NewProjectile("Projectile_Spit", ShotKind.Straight, .8f, shadow, trail, add, pink, .22f, .5f, 5f, out _, out root);
            spit.radius = .34f;
            spit.guideMaterial = alpha;
            def.childProjectile = SaveProjectile(root, "Projectile_Spit");
        }

        static BlackHole BuildHole()
        {
            var root = new GameObject("BlackHole");
            var hole = root.AddComponent<BlackHole>();
            var kept = AssetDatabase.LoadAssetAtPath<BlackHole>(ChampDir + "/BlackHole.prefab");
            if (kept != null)
            {
                // numbers tuned in the Inspector stay
                hole.radius = kept.radius;
                hole.biteRadius = kept.biteRadius;
                hole.duration = kept.duration;
                hole.pull = kept.pull;
                hole.powerSize = kept.powerSize;
                hole.powerDuration = kept.powerDuration;
                hole.maxSpit = kept.maxSpit;
            }

            var mat = Asset(LeaguePath + "BlackHole.mat", "HitMaster/Black Hole");
            mat.SetFloat("_Bite", hole.biteRadius / hole.radius);
            Keep(mat);
            var disc = Primitive(PrimitiveType.Quad, "Disc", root.transform, mat);
            disc.transform.localPosition = new Vector3(0, .07f, 0);
            disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
            disc.transform.localScale = Vector3.one * (hole.radius * 2 * 1.06f);
            hole.disc = disc.GetComponent<Renderer>();
            hole.disc.shadowCastingMode = ShadowCastingMode.Off;
            hole.disc.receiveShadows = false;

            var ball = new GameObject("Ball").transform;
            ball.SetParent(root.transform, false);
            ball.localPosition = Vector3.up * .85f;
            Orb(ball, "Void", 3, null, .81f * hole.radius, 1);
            hole.orb = ball;

            // stars that are dragged in from all around
            var inflow = NewSystem("Inflow", root.transform, ToonSprite("sparkle2"), false);
            inflow.transform.localPosition = Vector3.up * .5f;
            var main = inflow.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.38f, .6f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.18f, .42f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(Rgb("ffe08a"), Rgb("ff6cc8"));
            main.maxParticles = 40;
            var emission = inflow.emission;
            emission.rateOverTime = 46;
            var shape = inflow.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = hole.radius;
            shape.radiusThickness = .15f;
            shape.rotation = new Vector3(90, 0, 0);
            var velocity = inflow.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.radial = new ParticleSystem.MinMaxCurve(-2 * hole.radius);
            velocity.orbitalY = new ParticleSystem.MinMaxCurve(2.6f);
            SizeOverLife(inflow, new Keyframe(0, .2f), new Keyframe(.25f, 1), new Keyframe(1, .15f));
            hole.inflow = inflow;
            hole.closeVfx = BuildImpact("Void", "sparkle2", 1, "fff3c4", "ff4fb8", "6a2bd0", 1.45f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ChampDir + "/BlackHole.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<BlackHole>();
        }
    }
}
