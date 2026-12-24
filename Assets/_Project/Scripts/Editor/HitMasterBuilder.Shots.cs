using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // What the shots look like in flight: the same thing the hero holds, a solid trail in its colours, a glow on the
    // ground in the thrower's team colour, and an impact of its own. Gameplay numbers on the prefabs are not touched.
    public static partial class HitMasterBuilder
    {
        // Ink, outer, main, bright, core.
        static Dictionary<string, string[]> TrailColors => new Dictionary<string, string[]>
        {
            { "Fire", SpellColors[0] },
            { "Frost", SpellColors[1] },
            { "Arcane", SpellColors[2] },
            { "Azure", new[] { "0c2a66", "1c7cff", "5fc4ff", "cdf2ff", "ffffff" } },
            { "Flare", new[] { "5a0d18", "e8343a", "ff7a5c", "ffd3b0", "ffffff" } },
            { "Leaf", new[] { "0b4636", "169a6c", "49dfad", "c3ff5a", "f6ffd2" } },
            { "Void", SpellColors[3] },
            { "Fuse", new[] { "46210a", "c8500f", "ff9a24", "ffe06a", "fffbe0" } },
            { "Quill", new[] { "2a1409", "7a4322", "e8b67c", "fff0d8", "ffffff" } },
            { "Volt", new[] { "1a1266", "3a4bff", "ffe53b", "fff9b0", "ffffff" } },
            { "Mud", new[] { "2e170c", "6b3d1f", "a8683a", "d9a066", "f6dcae" } },
            { "Honey", new[] { "4a2408", "d97a0a", "ffc21f", "ffe98a", "fffbe0" } },
        };

        static readonly string[] ShotPrefabs =
        {
            ChampDir + "/Projectile_Fireball.prefab", ChampDir + "/Projectile_Frostball.prefab", ChampDir + "/Projectile_Bolt.prefab",
            ChampDir + "/Projectile_Shard.prefab", ChampDir + "/Projectile_Void.prefab", ChampDir + "/Projectile_Spit.prefab", ChampDir + "/Projectile_Bomb.prefab", ChampDir + "/Projectile_Boomerang.prefab",
            "Assets/_Project/Art/Breakwater/Azure Throw.prefab", "Assets/_Project/Art/Breakwater/Flare Throw.prefab",
            ChampDir + "/Projectile_Quill.prefab", ChampDir + "/Projectile_Mud.prefab", ChampDir + "/Projectile_Bee.prefab", ChampDir + "/Projectile_Beam.prefab", ChampDir + "/Projectile_Sister.prefab",
        };

        [MenuItem("HitMaster/Art/Dress projectiles (orbs, trails, impacts)")]
        public static void DressShots()
        {
            foreach (string path in ShotPrefabs)
                using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
                    DressShot(scope.prefabContentsRoot, System.IO.Path.GetFileNameWithoutExtension(path));
            BuildFuse();
            if (AssetDatabase.LoadAssetAtPath<SkinBook>(BookPath)) BuildSkins();    // their shots are variants of these
        }

        static Color Rgb(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        static Material TrailMaterial(string key, float rough, float scroll, float lines)
        {
            string path = LeaguePath + "Trail_" + key + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("HitMaster/Toon Trail");
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" };
            for (int i = 0; i < names.Length; i++) mat.SetColor(names[i], Rgb(TrailColors[key][i]));
            mat.SetFloat("_Rough", rough);
            mat.SetFloat("_Scroll", scroll);
            mat.SetFloat("_Lines", lines);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        static TrailRenderer Ribbon(Transform parent, string name, Material mat, float time, float width, Vector3 at, float head = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = mat;
            trail.time = time;
            trail.widthMultiplier = width;
            trail.widthCurve = new AnimationCurve(new Keyframe(0, head), new Keyframe(.35f, .86f), new Keyframe(1, .12f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.black, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            trail.colorGradient = g;
            trail.minVertexDistance = .06f;
            trail.numCapVertices = 4;
            trail.numCornerVertices = 2;
            trail.textureMode = LineTextureMode.Tile;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            return trail;
        }

        /// <summary>Bits left hanging in the air along the path.</summary>
        static ParticleSystem Wake(Transform parent, string name, string texture, Color a, Color b, float size, float life, float perMetre, float spread, float gravity = 0, float spin = 3)
        {
            var ps = NewSystem(name, parent, ToonSprite(texture), false);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.1f, spread * 2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.maxParticles = 60;
            var emission = ps.emission;
            emission.rateOverDistance = perMetre;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = spread;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-spin, spin);
            SizeOverLife(ps, new Keyframe(0, .3f), new Keyframe(.2f, 1), new Keyframe(1, 0));
            return ps;
        }

        /// <summary>A soft pool of light on the ground under the shot, in the thrower's team colour.</summary>
        static Renderer TeamGlow(Transform root, float size)
        {
            string path = LeaguePath + "Shot_Glow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(LeagueMaterial("Cast_glow1", "glow1"));
                AssetDatabase.CreateAsset(mat, path);
            }
            var glow = Primitive(PrimitiveType.Quad, "TeamGlow", root, mat);
            glow.transform.localPosition = new Vector3(0, -.93f, 0);
            glow.transform.localRotation = Quaternion.Euler(90, 0, 0);
            glow.transform.localScale = Vector3.one * size;
            var r = glow.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        static void Orb(Transform spin, string key, int kind, string emblem, float size, float length)
        {
            SpellOrb(spin, key, kind, emblem, size, 0);
            var held = spin.Find("Orb").GetComponent<MeshRenderer>();
            string path = LeaguePath + "Shot_" + key + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(held.sharedMaterial);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.CopyPropertiesFromMaterial(held.sharedMaterial);
            mat.SetFloat("_Align", 1);
            mat.SetFloat("_Long", length);
            mat.SetFloat("_Speed", 1.6f);
            mat.SetFloat("_Glow", .6f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            held.sharedMaterial = mat;
        }

        static GameObject HeroProp(Transform spin, string key, Vector3 position, Quaternion rotation, float scale)
        {
            const string design = "Assets/_Project/Art/Resources/HeroDesign/";
            var go = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(spin, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshFilter>().sharedMesh = Load<Mesh>(design + key + ".asset");
            go.GetComponent<MeshRenderer>().sharedMaterial = Load<Material>(design + "Matte.mat");
            return go;
        }

        static readonly HashSet<string> ShotParts = new HashSet<string> { "Trail", "Trail2", "Sparkles", "Puffs", "TeamGlow" };

        static void DressShot(GameObject root, string name)
        {
            var p = root.GetComponent<Projectile>();
            var spin = p.spinVisual;
            bool cleaver = name.EndsWith("Throw");
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                if (ShotParts.Contains(root.transform.GetChild(i).name)) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            for (int i = spin.childCount - 1; i >= 0; i--)
                if (!cleaver || ShotParts.Contains(spin.GetChild(i).name)) Object.DestroyImmediate(spin.GetChild(i).gameObject);
            p.trail = null;
            p.sparkles = null;
            p.tintTrail = false;
            var t = root.transform;
            spin.localRotation = Quaternion.identity;

            if (name.Contains("Fireball"))
            {
                spin.localScale = Vector3.one;
                p.spinSpeed = 0;
                Orb(spin, "Fire", 0, null, 1.55f, 1.75f);
                p.trail = Ribbon(t, "Trail", TrailMaterial("Fire", 1.1f, 3.5f, 0), .3f, .78f, Vector3.zero);
                p.sparkles = Wake(t, "Sparkles", "sparkle2", Rgb("ffe07a"), Rgb("ff8a1f"), .3f, .55f, 3.2f, .28f, -.15f);
                p.impactVfx = BuildImpact("Fire", "candle", 3, "ff7612", "ffcf2b", "7a1408", 1f);
            }
            else if (name.Contains("Frostball"))
            {
                spin.localScale = Vector3.one;
                p.spinSpeed = 0;
                Orb(spin, "Frost", 1, "snowflake", 1.08f, 1);
                p.trail = Ribbon(t, "Trail", TrailMaterial("Frost", .75f, 2.4f, .7f), .28f, .66f, Vector3.zero);
                p.sparkles = Wake(t, "Sparkles", "snowflake", Color.white, Rgb("8fe0ff"), .36f, .6f, 2.8f, .26f, .12f);
                p.impactVfx = BuildImpact("Frost", "snowflake", 1, "e9fbff", "8fe0ff", "bfe9ff", .95f);
            }
            else if (name.Contains("Bolt") || name.Contains("Shard"))
            {
                bool shard = name.Contains("Shard");
                spin.localScale = Vector3.one;
                p.spinSpeed = 0;
                Orb(spin, "Splitter", 2, "sparkle2", shard ? .74f : 1.02f, 1);
                p.trail = Ribbon(t, "Trail", TrailMaterial("Arcane", .5f, 3f, .45f), shard ? .2f : .28f, shard ? .44f : .58f, Vector3.zero);
                p.sparkles = Wake(t, "Sparkles", "sparkle2", Rgb("ffd6ff"), Rgb("d07bff"), shard ? .24f : .32f, .5f, shard ? 2.2f : 3f, .22f);
                p.impactVfx = BuildImpact("Arcane", "sparkle2", 1, "ffd6ff", "b445ff", "8a3fd0", shard ? .7f : .95f);
            }
            else if (name.Contains("Void") || name.Contains("Spit"))
            {
                bool spit = name.Contains("Spit");
                spin.localScale = Vector3.one;
                p.spinSpeed = 0;
                Orb(spin, "Void", 3, null, spit ? 1.05f : 1.55f, 1);
                p.trail = Ribbon(t, "Trail", TrailMaterial("Void", .6f, 3f, .5f), spit ? .22f : .34f, spit ? .42f : .66f, Vector3.zero);
                p.sparkles = Wake(t, "Sparkles", "sparkle2", Rgb("ffe08a"), Rgb("ff6cc8"), spit ? .24f : .36f, .6f, spit ? 2.2f : 3.4f, .3f);
                p.impactVfx = BuildImpact("Spit", "sparkle2", 1, "fff3c4", "ff4fb8", "6a2bd0", spit ? .75f : .9f);
            }
            else if (name.Contains("Bomb"))
            {
                spin.localScale = Vector3.one;
                HeroProp(spin, "Bombo", Vector3.zero, Quaternion.identity, 1.5f);
                Fuse(spin, new Vector3(.125f, .4f, 0) * 1.5f, 1.4f);
                p.trail = Ribbon(t, "Trail", TrailMaterial("Fuse", 1.2f, 3f, 0), .26f, .34f, Vector3.zero);
                p.sparkles = Wake(t, "Sparkles", "cloud_2x2_outlined", Rgb("e9e2ee"), Rgb("b9adc6"), .5f, .55f, 1.5f, .1f, -.05f, 1.5f);
                Sheet(p.sparkles, 2);
            }
            else if (name.Contains("Boomerang"))
            {
                const float s = 1.18f;
                spin.localScale = Vector3.one;
                p.spinSpeed = 1250;
                HeroProp(spin, "Boomer", new Vector3(-.17f, 0, -.36f) * s, Quaternion.Euler(90, 0, 0), s);
                var leaf = TrailMaterial("Leaf", .35f, 2f, .25f);
                p.trail = Ribbon(spin, "Trail", leaf, .15f, .24f, new Vector3(.29f, 0, .33f) * s);
                Ribbon(spin, "Trail2", leaf, .15f, .24f, new Vector3(-.17f, 0, -.43f) * s);
                p.sparkles = Wake(t, "Sparkles", "sparkle2", Rgb("f0ffb0"), Rgb("49dfad"), .26f, .45f, 1.8f, .4f);
                p.impactVfx = BuildImpact("Leaf", "sparkle2", 1, "f0ffb0", "49dfad", "2f8f6b", .8f);
            }
            else if (cleaver)
            {
                string side = name.StartsWith("Azure") ? "Azure" : "Flare";
                p.trail = Ribbon(t, "Trail", TrailMaterial(side, .3f, 2.4f, .8f), .2f, .86f, Vector3.zero, .7f);
                p.sparkles = Wake(t, "Sparkles", "sparkle2", Color.white, Rgb(TrailColors[side][2]), .24f, .4f, 2f, .3f);
                p.impactVfx = BuildImpact(side, "sparkle2", 1, "ffffff", TrailColors[side][2], TrailColors[side][1], .85f);
            }
            if (DressNewShot(p, spin, t, name) && p.beams.Length > 0) { EditorUtility.SetDirty(p); return; }
            p.tintRenderers = new[] { TeamGlow(t, name.Contains("Shard") ? 1.5f : name.EndsWith("Quill") ? 1.1f : 2.1f) };
            EditorUtility.SetDirty(p);
        }

        static void Sheet(ParticleSystem ps, int tiles, bool animate = false)
        {
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = tiles;
            if (animate) sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, .999f));
            else
            {
                sheet.frameOverTime = 0;
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0, .999f);
            }
        }

        // ---------------------------------------------------------------- the bomb's burning fuse

        static ParticleSystem Fuse(Transform parent, Vector3 at, float scale)
        {
            var ps = NewSystem("Fuse", parent, ToonSprite("sparkle2"), false);
            ps.transform.localPosition = at;
            var main = ps.main;
            main.loop = true;
            main.prewarm = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.12f, .3f);
            main.startSize = new ParticleSystem.MinMaxCurve(.08f * scale, .2f * scale);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.4f, 1.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(Rgb("fff3a8"), Rgb("ff9a24"));
            main.maxParticles = 24;
            var emission = ps.emission;
            emission.rateOverTime = 34;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .015f;
            SizeOverLife(ps, new Keyframe(0, 1), new Keyframe(1, 0));
            return ps;
        }

        /// <summary>The same sparks for the bomb in Bombo's hand.</summary>
        static void BuildFuse()
        {
            var fuse = Fuse(null, Vector3.zero, 1);
            PrefabUtility.SaveAsPrefabAsset(fuse.gameObject, "Assets/_Project/Art/Resources/HeroDesign/Fuse.prefab");
            Object.DestroyImmediate(fuse.gameObject);
        }

        // ---------------------------------------------------------------- impacts

        /// <summary>Flash, ground ring, flying bits and a puff in the shot's own colours. Added on top of the common hit effect.</summary>
        static GameObject BuildImpact(string key, string bit, int bitTiles, string light, string main, string puff, float scale)
        {
            string name = "VFX_Impact_" + key;
            var flash = NewSystem(name, null, ToonSprite("explosion_spike02"), false);
            var m = flash.main;
            m.duration = 1;
            m.stopAction = ParticleSystemStopAction.Destroy;
            m.startLifetime = .17f;
            m.startSize = 2.5f * scale;
            m.startColor = Rgb(light);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            Burst(flash, 1);
            SizeOverLife(flash, new Keyframe(0, .45f), new Keyframe(.4f, 1), new Keyframe(1, .15f));

            var inner = NewSystem("Core", flash.transform, ToonSprite("explosion_spike02"), false);
            m = inner.main;
            m.startLifetime = .21f;
            m.startSize = 1.5f * scale;
            m.startColor = Rgb(main);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            Burst(inner, 1);
            SizeOverLife(inner, new Keyframe(0, .5f), new Keyframe(.35f, 1), new Keyframe(1, 0));
            inner.GetComponent<ParticleSystemRenderer>().sortingOrder = 1;

            var ring = NewSystem("Ring", flash.transform, ToonSprite("slash_circle01"), false);
            m = ring.main;
            m.startLifetime = .36f;
            m.startSize = 3.1f * scale;
            m.startColor = Rgb(main);
            Burst(ring, 1);
            ColorOverLife(ring, Color.white, Color.white, .35f);
            SizeOverLife(ring, new Keyframe(0, .2f, 0, 4), new Keyframe(.45f, .88f), new Keyframe(1, 1));

            var bits = NewSystem("Bits", flash.transform, ToonSprite(bit), false);
            m = bits.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.3f, .62f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f * scale, 7.5f * scale);
            m.startSize = new ParticleSystem.MinMaxCurve(.24f * scale, .56f * scale);
            m.startRotation = bitTiles > 1 ? new ParticleSystem.MinMaxCurve(-.6f, .6f) : new ParticleSystem.MinMaxCurve(0, 6.28f);
            m.startColor = new ParticleSystem.MinMaxGradient(Rgb(light), Rgb(main));
            m.gravityModifier = .7f;
            Burst(bits, 13);
            Cone(bits, 70, .2f, new Vector3(-90, 0, 0));
            Drag(bits, 1.4f, .12f);
            if (bitTiles > 1) Sheet(bits, bitTiles, true);
            SizeOverLife(bits, new Keyframe(0, .6f), new Keyframe(.2f, 1), new Keyframe(1, 0));
            bits.GetComponent<ParticleSystemRenderer>().sortingOrder = 2;

            var smoke = NewSystem("Puff", flash.transform, ToonSprite("cloud_2x2_outlined"), false);
            m = smoke.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f * scale, 2.8f * scale);
            m.startSize = new ParticleSystem.MinMaxCurve(.6f * scale, 1.05f * scale);
            m.startRotation = new ParticleSystem.MinMaxCurve(-.5f, .5f);
            m.startColor = Rgb(puff);
            Burst(smoke, 5);
            Cone(smoke, 80, .25f, new Vector3(-90, 0, 0));
            Drag(smoke, .8f, .1f);
            Sheet(smoke, 2);
            ColorOverLife(smoke, Color.white, Color.white, .55f);
            SizeOverLife(smoke, new Keyframe(0, .4f), new Keyframe(.3f, 1), new Keyframe(1, .35f));
            smoke.GetComponent<ParticleSystemRenderer>().sortingOrder = -1;
            return SaveVfx(flash.gameObject, name);
        }

        // ---------------------------------------------------------------- shadows and edges per quality level

        /// <summary>
        /// Smooth edges and soft shadows on phones and in the editor. Phones used to draw at 80% size without
        /// anti-aliasing and with hard shadows; 4x anti-aliasing is cheap on phone graphics chips.
        /// </summary>
        [MenuItem("HitMaster/Art/Apply shadow and edge quality")]
        public static void ApplyPictureQuality()
        {
            foreach (string name in new[] { "Mobile_RPAsset", "PC_RPAsset" })
            {
                bool phone = name.StartsWith("Mobile");
                var asset = AssetDatabase.LoadAssetAtPath<Object>("Assets/_Project/Settings/" + name + ".asset");
                var so = new SerializedObject(asset);
                so.FindProperty("m_MSAA").intValue = 4;
                so.FindProperty("m_RenderScale").floatValue = 1;
                so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
                so.FindProperty("m_SoftShadowsSupported").boolValue = true;
                so.FindProperty("m_SoftShadowQuality").intValue = phone ? 2 : 3;
                so.FindProperty("m_ShadowDistance").floatValue = 45;
                if (phone)
                {
                    so.FindProperty("m_ShadowDepthBias").floatValue = .6f;
                    so.FindProperty("m_ShadowNormalBias").floatValue = .6f;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
            }
        }
    }
}
