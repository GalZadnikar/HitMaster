using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The poison gas that ends long fights in the Arena mode (BrawlGas): two layers of clouds, the puffs that roll along its edge and the
    // skulls that rise out of it. The numbers of the rule are in BrawlGas. Its picture is drawn by Tools/draw_gas.py.
    public static partial class HitMasterBuilder
    {
        [MenuItem("HitMaster/Art/Build the poison gas")]
        public static void BuildPoisonGas()
        {
            var kit = AssetDatabase.LoadAssetAtPath<BrawlKit>(ArenaStage.KitFile);
            if (!kit || Application.isPlaying) { Debug.LogWarning("Build the base of the Arena mode first (not in Play mode)."); return; }
            const string picture = "Assets/_Project/Art/Breakwater/GasPuffs.png";
            var import = (TextureImporter)AssetImporter.GetAtPath(picture);
            import.textureType = TextureImporterType.Default;
            import.sRGBTexture = false;                 // heights and light, not a colour
            import.wrapMode = TextureWrapMode.Repeat;
            import.mipmapEnabled = true;
            import.maxTextureSize = 512;
            import.SaveAndReimport();

            // the lines on the ground (aim, rings) are drawn over the thick layer
            kit.gasGround = GasMaterial("PoisonGas", picture, 2950, m => { m.SetFloat("_Metres", 9); m.SetFloat("_Pace", .045f); m.SetFloat("_Thick", .94f); m.SetFloat("_Inset", 0); m.SetFloat("_Soft", .28f); });
            kit.gasAbove = GasMaterial("PoisonGasAbove", picture, 3010, m => { m.SetFloat("_Metres", 14); m.SetFloat("_Pace", .07f); m.SetFloat("_Thick", .34f); m.SetFloat("_Inset", .5f); m.SetFloat("_Soft", 1.3f); });

            var root = NewSystem("VFX_PoisonGas", null, ToonSprite("cloud_2x2_outlined"), false);
            var main = root.main;
            main.playOnAwake = false;                   // BrawlGas lets out one after the other where the edge is
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 2.7f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-.6f, .6f);
            main.startColor = new ParticleSystem.MinMaxGradient(Rgb("8fe04a"), Rgb("3fae4c"));
            main.maxParticles = 90;
            Sheet(root, 2);
            FadeInAndOut(root, .18f, .55f, .9f);
            SizeOverLife(root, new Keyframe(0, .45f), new Keyframe(.35f, 1), new Keyframe(1, 1.12f));
            var spin = root.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-.35f, .35f);
            root.GetComponent<ParticleSystemRenderer>().sortingOrder = -3;

            var skulls = NewSystem("Skulls", root.transform, LeagueMaterial("Cast_sym_skull", "Symbols/sym_skull"), false);
            main = skulls.main;
            main.playOnAwake = false;
            main.startLifetime = 1.7f;
            main.startSize = new ParticleSystem.MinMaxCurve(.8f, 1.15f);
            main.startColor = Rgb("e9ffb0");
            main.maxParticles = 12;
            FadeInAndOut(skulls, .2f, .5f, .85f);
            SizeOverLife(skulls, new Keyframe(0, .5f), new Keyframe(.25f, 1), new Keyframe(1, 1.05f));
            skulls.GetComponent<ParticleSystemRenderer>().sortingOrder = -2;

            Lifted(root);
            kit.gasClouds = SaveVfx(root.gameObject, "VFX_PoisonGas").GetComponent<ParticleSystem>();
            EditorUtility.SetDirty(kit);
            HandToMatches(kit);
            AssetDatabase.SaveAssets();
            Debug.Log("Poison gas built.");
        }

        /// <summary>Every other match has the same gas when it takes too long (MatchGas): the open scene's GameFeel gets its pictures. Save the scene afterwards.</summary>
        static void HandToMatches(BrawlKit kit)
        {
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (!feel) return;
            feel.gasGround = kit.gasGround;
            feel.gasAbove = kit.gasAbove;
            feel.gasClouds = kit.gasClouds;
            EditorUtility.SetDirty(feel);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(feel.gameObject.scene);
        }

        [MenuItem("HitMaster/Art/Poison gas for every match (hand it to the open scene)")]
        public static void GasForEveryMatch()
        {
            var kit = AssetDatabase.LoadAssetAtPath<BrawlKit>(ArenaStage.KitFile);
            if (!kit || !kit.gasGround || Application.isPlaying) { Debug.LogWarning("Build the poison gas first (not in Play mode)."); return; }
            HandToMatches(kit);
            Debug.Log("The open scene's matches have the poison gas. Save the scene.");
        }

        /// <summary>
        /// What comes in the event arena instead of the gas: that one floats in space, and green clouds looked out of place there (the user,
        /// 26 Dec 2026). The rule and the place it takes are the same (MatchGas, BrawlGas). Save the scene afterwards.
        /// </summary>
        [MenuItem("HitMaster/Art/Build the space storm (the gas of the event arena)")]
        public static void BuildSpaceStorm()
        {
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (!feel || Application.isPlaying) { Debug.LogWarning("Open the Breakwater scene (not in Play mode) first."); return; }
            const string picture = "Assets/_Project/Art/Breakwater/GasPuffs.png";
            void Ink(Material m, float metres, float pace, float thick, float inset, float soft, float hex)
            {
                m.SetColor("_Deep", Rgb("1b0a52"));
                m.SetColor("_Main", Rgb("6a26c8"));
                m.SetColor("_Light", Rgb("ff6ade"));
                m.SetColor("_Rim", Rgb("8ffcff"));
                m.SetFloat("_Metres", metres);
                m.SetFloat("_Pace", pace);
                m.SetFloat("_Thick", thick);
                m.SetFloat("_Inset", inset);
                m.SetFloat("_Soft", soft);
                m.SetFloat("_Hex", hex);
            }
            feel.stormGround = GasMaterial("SpaceStorm", picture, 2950, m => Ink(m, 11, .05f, .95f, 0, .12f, 1), "HitMaster/Space Storm");
            feel.stormAbove = GasMaterial("SpaceStormAbove", picture, 3010, m => Ink(m, 15, .08f, .26f, .7f, 1.4f, 0), "HitMaster/Space Storm");

            // glowing wisps that roll along its edge
            var root = NewSystem("VFX_SpaceStorm", null, ToonSprite("cloud_2x2_outlined"), false);
            var main = root.main;
            main.playOnAwake = false;                   // BrawlGas lets out one after the other where the edge is
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-.6f, .6f);
            main.startColor = new ParticleSystem.MinMaxGradient(Rgb("ff7ae6"), Rgb("7a3ae8"));
            main.maxParticles = 70;
            Sheet(root, 2);
            FadeInAndOut(root, .18f, .5f, .8f);
            SizeOverLife(root, new Keyframe(0, .4f), new Keyframe(.35f, 1), new Keyframe(1, 1.1f));
            var spin = root.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-.5f, .5f);
            root.GetComponent<ParticleSystemRenderer>().sortingOrder = -3;

            // lightning instead of skulls: a flash of three pictures, gone in a moment
            var bolts = NewSystem("Bolts", root.transform, LeagueMaterial("Cast_lightning_v1_3x3", "lightning_v1_3x3"), false);
            main = bolts.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.16f, .34f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.7f, 3.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(Rgb("c8ffff"), Rgb("ffc4ff"));
            main.maxParticles = 16;
            Sheet(bolts, 3, true);
            bolts.GetComponent<ParticleSystemRenderer>().sortingOrder = -2;

            Lifted(root);
            feel.stormClouds = SaveVfx(root.gameObject, "VFX_SpaceStorm").GetComponent<ParticleSystem>();
            EditorUtility.SetDirty(feel);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(feel.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Space storm built. Save the scene.");
        }

        static Material GasMaterial(string name, string picture, int queue, System.Action<Material> set, string look = "HitMaster/Poison Gas")
        {
            string path = "Assets/_Project/Art/Breakwater/" + name + ".mat";
            var shader = Shader.Find(look);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(shader), path);
            mat.shader = shader;
            mat.SetTexture("_Puffs", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            mat.SetColor("_Deep", Rgb("0c5a4a"));
            mat.SetColor("_Main", Rgb("35a84a"));
            mat.SetColor("_Light", Rgb("9be84a"));
            mat.SetColor("_Rim", Rgb("e6ff8a"));
            mat.renderQueue = queue;
            set(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void FadeInAndOut(ParticleSystem ps, float seen, float until, float most)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(most, seen), new GradientAlphaKey(most, until), new GradientAlphaKey(0, 1) });
            col.color = g;
        }
    }
}
