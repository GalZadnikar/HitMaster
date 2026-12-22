using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    public static partial class HitMasterBuilder
    {
        static Material ToonSprite(string texture)
        {
            var mat = LeagueMaterial("Cast_" + texture, texture);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        static ParticleSystem PalmLayer(Transform parent, string texture, Color tint, float size,
            float life, float rate, float radius = 0, float drift = 0, float spin = 0)
        {
            var ps = NewSystem(texture, parent, ToonSprite(texture), false);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.loop = true;
            main.prewarm = true;
            main.duration = 1;
            main.startColor = tint;
            main.startSize = size;
            main.startLifetime = life;
            main.maxParticles = 18;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            if (radius > 0)
            {
                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = radius;
                main.startSize = new ParticleSystem.MinMaxCurve(size * .45f, size);
                main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            }
            if (drift != 0)
            {
                var velocity = ps.velocityOverLifetime;
                velocity.enabled = true;
                velocity.y = new ParticleSystem.MinMaxCurve(drift);
            }
            if (spin != 0)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = spin;
            }
            ColorOverLife(ps, Color.white, Color.white, .5f);
            SizeOverLife(ps, new Keyframe(0,0), new Keyframe(.24f,1), new Keyframe(.61f,.93f), new Keyframe(1,0));
            ps.GetComponent<ParticleSystemRenderer>().sortingOrder = parent.childCount;
            return ps;
        }

        /// <summary>Small flame shapes flicking off the fireball (one frame of the sheet each).</summary>
        static void Cinders(ParticleSystem ps)
        {
            ps.transform.localPosition = Vector3.up * .2f;
            var main = ps.main;
            main.startRotation = 0;
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 3;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0,0,1,.999f));
        }

        // Ink, shadow, main, bright, hottest per spell.
        static readonly string[][] SpellColors = {
            new[] { "3a0714", "e0290c", "ff7612", "ffcf2b", "fffbd2" },
            new[] { "10245e", "1f6fe0", "43b4ff", "a8eaff", "ffffff" },
            new[] { "2a0750", "7a1fd6", "b445ff", "f08cff", "fff4ff" },
            new[] { "1c0633", "6a1fd0", "ff4fb8", "ffb72e", "fff6d2" }
        };

        /// <summary>The solid orb in the middle of a held spell (shader HitMaster/Hand Spell), 'size' metres across.</summary>
        static void SpellOrb(Transform parent, string key, int kind, string emblem, float size, float up)
        {
            string path = LeaguePath + "Orb_" + key + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("HitMaster/Hand Spell"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find("HitMaster/Hand Spell");
            mat.SetFloat("_Kind", kind);
            string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" };
            for (int i = 0; i < names.Length; i++)
                if (ColorUtility.TryParseHtmlString("#" + SpellColors[kind][i], out var c)) mat.SetColor(names[i], c);
            mat.SetTexture("_Emblem", emblem != null ? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Epic Toon FX/Textures/" + emblem + ".png") : null);
            mat.SetFloat("_EmblemSize", kind == 1 ? .86f : 1f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);

            var orb = new GameObject("Orb", typeof(MeshFilter), typeof(MeshRenderer));
            orb.transform.SetParent(parent, false);
            orb.transform.localPosition = Vector3.up * up;
            orb.transform.localScale = Vector3.one * size;
            orb.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var r = orb.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        [MenuItem("HitMaster/Art/Bake hand spells only")]
        public static void BakeHandSpells()
        {
            foreach (string key in new[] { "Fire", "Splitter", "Frost" })
            {
                var root = new GameObject("Cast" + key);
                try
                {
                    if (key == "Fire")
                    {
                        SpellOrb(root.transform, key, 0, null, 1.14f, .17f);
                        PalmLayer(root.transform, "sparkle2", new Color(1,.86f,.25f), .13f,.62f,11,.17f,.85f).transform.localPosition = Vector3.up * .16f;
                        Cinders(PalmLayer(root.transform, "candle", new Color(1,.45f,.06f), .17f,.55f,7,.15f,.95f));
                    }
                    else if (key == "Splitter")
                    {
                        SpellOrb(root.transform, key, 2, "sparkle2", .74f, 0);
                        PalmLayer(root.transform, "sparkle2", new Color(1,.62f,1), .17f,.7f,9,.3f,.1f,2);
                    }
                    else
                    {
                        SpellOrb(root.transform, key, 1, "snowflake", .74f, 0);
                        PalmLayer(root.transform, "snowflake", new Color(.93f,1,1), .15f,.8f,9,.29f,-.22f,2.4f);
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Project/Art/Resources/HeroDesign/" + root.name + ".prefab");
                }
                finally { Object.DestroyImmediate(root); }
            }
        }

        [MenuItem("HitMaster/Art/Bake hand spells and combat particles")]
        public static void BakeSpells()
        {
            BakeHandSpells();
            var add = Load<Material>(MatDir + "/M_FX_SoftAdd.mat");
            var alpha = Load<Material>(MatDir + "/M_FX_SoftAlpha.mat");
            var ring = Load<Material>(MatDir + "/M_FX_RingAdd.mat");
            var star = Load<Material>(MatDir + "/M_FX_StarAdd.mat");
            BuildHitVfx("VFX_Hit", 1.3f, add, alpha, ring, star);
            BuildHitVfx("VFX_KO", 2.1f, add, alpha, ring, star);
            BuildThrowVfx(add, ring);
        }
    }
}
