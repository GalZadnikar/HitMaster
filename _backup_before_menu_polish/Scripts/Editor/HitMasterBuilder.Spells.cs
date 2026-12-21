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

        static void Flame(Transform parent, Color tint, float size, float y)
        {
            var ps = PalmLayer(parent, "candle", tint, size, .53f, 5, 0, .24f);
            ps.transform.localPosition = Vector3.up * y;
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 3;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0,0,1,.999f));
        }

        [MenuItem("HitMaster/Art/Bake hand spells and combat particles")]
        public static void BakeSpells()
        {
            foreach (string key in new[] { "Fire", "Splitter", "Frost" })
            {
                var root = new GameObject("Cast" + key);
                try
                {
                    if (key == "Fire")
                    {
                        Flame(root.transform, new Color(1,.24f,.025f), .69f, -.065f);
                        Flame(root.transform, new Color(1,.84f,.12f), .43f, -.12f);
                        PalmLayer(root.transform, "sparkle2", new Color(1,.68f,.08f), .105f,.5f,19,.156f,.61f);
                    }
                    else if (key == "Splitter")
                    {
                        PalmLayer(root.transform, "portal_ring_twisty", new Color(.71f,.22f,1), .54f,.95f,2.4f,0,0,4);
                        PalmLayer(root.transform, "sparkle2", new Color(1,.71f,1), .38f,.79f,3,0,0,-2);
                        PalmLayer(root.transform, "sparkle", new Color(1,.51f,.98f), .17f,.63f,18,.235f,.08f,2);
                    }
                    else
                    {
                        PalmLayer(root.transform, "portal_ring_twisty", new Color(.07f,.73f,1), .52f,.9f,2.7f,0,0,-3);
                        PalmLayer(root.transform, "snowflake", new Color(.84f,1,1), .34f,.93f,2.1f,0,0,1.3f);
                        PalmLayer(root.transform, "snowflake", new Color(.48f,.94f,1), .115f,.7f,15,.21f,-.21f,3);
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Project/Art/Resources/HeroDesign/" + root.name + ".prefab");
                }
                finally { Object.DestroyImmediate(root); }
            }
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
