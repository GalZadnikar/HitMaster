using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Photographs every hero, weapon in hand, on a transparent background for the cards on the heroes page.
    /// Works in Play mode while the menu is open, so the pose, outfit and weapon are the real ones.
    /// Run HitMaster > Build Main Menu afterwards to put new pictures on the cards.
    /// </summary>
    public static class HeroCards
    {
        const string Folder = "Assets/_Project/Art/Breakwater/HeroCards/";
        const int Size = 512, Photo = 31;
        /// <summary>Outlines on the pictures, against the ones on the screen: small pictures need thicker lines.</summary>
        const float Ink = 3.6f;

        static double _busyUntil;

        /// <summary>A second start while the pictures are being taken would mix up the heroes.</summary>
        internal static bool Busy(float seconds)
        {
            if (EditorApplication.timeSinceStartup < _busyUntil) return true;
            _busyUntil = EditorApplication.timeSinceStartup + seconds;
            return false;
        }

        [MenuItem("HitMaster/Art/Photograph heroes for the cards (Play mode)")]
        public static void Shoot() => Shoot(0);

        /// <summary>Only the legendary: his card and his small portrait.</summary>
        [MenuItem("HitMaster/Art/Photograph Gulp only (Play mode)")]
        public static void ShootLegend() => Shoot(HitMasterBuilder.LegendIndex);

        internal const string SeasonFolder = "Assets/_Project/Art/Breakwater/Season/";

        /// <summary>Where the fire burns in the season picture: its middle and width, in parts of the picture from the bottom left.</summary>
        [System.Serializable] internal class FirePlace { public float x, y, size; }

        /// <summary>
        /// The hero on the season button: Blaze with an empty hand, and once more only the claws that lie in front of his
        /// fireball. The fire between the two is alive (shader HitMaster/UI Fire).
        /// </summary>
        [MenuItem("HitMaster/Art/Photograph the season hero (Play mode)")]
        public static void ShootSeason()
        {
            if (Busy(4f)) return;
            var match = Object.FindFirstObjectByType<MatchManager>();
            if (!Application.isPlaying || match == null || match.InMatch)
            {
                Debug.LogWarning("Press Play and stay in the main menu, then run this again.");
                return;
            }
            const int blaze = 1;
            var hero = match.player;
            int before = hero.ChampionIndex;
            float ready = 0f;
            void Tick()
            {
                if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
                if (ready == 0f) { hero.SetChampion(blaze); ready = Time.time + 1f; return; }
                if (Time.time < ready) return;
                EditorApplication.update -= Tick;
                Directory.CreateDirectory(SeasonFolder);
                Renderer fire = null;
                var held = hero.GetComponentsInChildren<Renderer>(false);
                foreach (var r in held) if (r.sharedMaterial != null && r.sharedMaterial.shader.name == "HitMaster/Hand Spell") fire = r;
                if (fire == null) { Debug.LogWarning("Blaze has no fire in his hand right now. Try again."); return; }
                var bare = System.Array.FindAll(held, r => !r.transform.IsChildOf(fire.transform.parent) && r != fire);

                // the same view as his card
                Vector3 look = hero.transform.position + new Vector3(-0.2f, 1.08f, 0f), from = look + new Vector3(-1.5f, 0.35f, -4.7f);
                File.WriteAllBytes(SeasonFolder + "Blaze.png", Snap(bare, from, look, 20f, Size, Ink));

                // the fire in plain magenta shows what is in front of it
                var block = new MaterialPropertyBlock();
                foreach (string name in new[] { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" }) block.SetColor(name, Color.magenta);
                block.SetFloat("_Glow", 0f);
                fire.SetPropertyBlock(block);
                var both = new System.Collections.Generic.List<Renderer>(bare) { fire };
                var keyed = new Texture2D(2, 2);
                keyed.LoadImage(Snap(both.ToArray(), from, look, 20f, Size, Ink));
                fire.SetPropertyBlock(null);

                var go = new GameObject("Measure");
                var cam = go.AddComponent<Camera>();
                cam.enabled = false;
                cam.fieldOfView = 20f;
                cam.aspect = 1f;
                cam.transform.position = from;
                cam.transform.LookAt(look);
                var at = cam.WorldToViewportPoint(fire.transform.position);
                Object.Destroy(go);
                var place = new FirePlace { x = at.x, y = at.y, size = fire.transform.lossyScale.x / (2f * at.z * Mathf.Tan(10f * Mathf.Deg2Rad)) };
                File.WriteAllText(SeasonFolder + "fire.json", JsonUtility.ToJson(place, true));

                var picture = new Texture2D(2, 2);
                picture.LoadImage(File.ReadAllBytes(SeasonFolder + "Blaze.png"));
                Color[] pixels = picture.GetPixels(), key = keyed.GetPixels();
                float half = place.size * 0.5f, ball = half * 0.43f, middle = place.y - half * 0.42f;
                for (int i = 0; i < pixels.Length; i++)
                {
                    float x = (i % Size + 0.5f) / Size, y = (i / Size + 0.5f) / Size;
                    bool near = Mathf.Abs(x - place.x) < half && y < middle - ball * 0.3f && y > middle - ball * 2f;
                    float covered = Mathf.Clamp01(Mathf.Min(key[i].r, key[i].b) - key[i].g);
                    pixels[i].a *= near ? 1f - Mathf.Clamp01(covered * 1.15f) : 0f;
                }
                picture.SetPixels(pixels);
                File.WriteAllBytes(SeasonFolder + "Claws.png", picture.EncodeToPNG());
                Object.Destroy(picture);
                Object.Destroy(keyed);
                hero.SetChampion(before);
                AssetDatabase.Refresh();
                Debug.Log("Season hero saved in " + SeasonFolder + ". Leave Play mode and run HitMaster > Refresh Season Button.");
            }
            EditorApplication.update += Tick;
        }

        static void Shoot(int hero)
        {
            if (Busy(15f)) return;
            var match = Object.FindFirstObjectByType<MatchManager>();
            if (!Application.isPlaying || match == null || match.InMatch)
            {
                Debug.LogWarning("Press Play and stay in the main menu, then run this again.");
                return;
            }
            Directory.CreateDirectory(Folder);
            int before = match.player.ChampionIndex;
            float ready = 0f;
            void Tick()
            {
                if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
                if (ready == 0f) { match.player.SetChampion(hero); ready = Time.time + 1f; return; }
                if (Time.time < ready) return;
                File.WriteAllBytes(Folder + Champions.Get(hero).displayName + ".png", Take(match.player, hero == 5));
                File.WriteAllBytes("Assets/_Project/Art/Breakwater/LeagueUI/" + Champions.Get(hero).displayName + ".png", Portrait(match.player, hero < HitMasterBuilder.LegendIndex));     // the first six wear nothing tall
                ready = 0f;
                if (++hero < Champions.Count) return;
                EditorApplication.update -= Tick;
                match.player.SetChampion(before);
                AssetDatabase.Refresh();
                foreach (string file in Directory.GetFiles(Folder, "*.png"))
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = true;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
                for (int i = 0; i < Champions.Count; i++) AsPicture("Assets/_Project/Art/Breakwater/LeagueUI/" + Champions.Get(i).displayName + ".png");
                Debug.Log("Hero card pictures saved in " + Folder);
            }
            EditorApplication.update += Tick;
        }

        /// <summary>The same two pictures for every hero skin. The list of skins gets them at once.</summary>
        [MenuItem("HitMaster/Skins/Photograph skins (Play mode)")]
        public static void ShootSkins()
        {
            if (Busy(22f)) return;
            var match = Object.FindFirstObjectByType<MatchManager>();
            if (!Application.isPlaying || match == null || match.InMatch)
            {
                Debug.LogWarning("Press Play and stay in the main menu, then run this again.");
                return;
            }
            Directory.CreateDirectory(HitMasterBuilder.SkinCardDir);
            int before = match.player.Look;
            var looks = new System.Collections.Generic.List<int>();
            for (int hero = 0; hero < Champions.Count; hero++)
                for (int skin = 1; skin <= Skins.Of(hero).Length; skin++) looks.Add(Skins.Look(hero, skin));
            int at = 0;
            float ready = 0f;
            void Tick()
            {
                if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
                if (ready == 0f) { match.player.SetChampion(looks[at]); ready = Time.time + 1f; return; }
                if (Time.time < ready) return;
                string path = HitMasterBuilder.SkinCardDir + Skins.Get(looks[at]).id;
                File.WriteAllBytes(path + ".png", Take(match.player, Skins.HeroIn(looks[at]) == 5));
                File.WriteAllBytes(path + "_face.png", Portrait(match.player));
                ready = 0f;
                if (++at < looks.Count) return;
                EditorApplication.update -= Tick;
                match.player.SetChampion(before);
                AssetDatabase.Refresh();
                var book = AssetDatabase.LoadAssetAtPath<SkinBook>(HitMasterBuilder.BookPath);
                foreach (var skin in book.list)
                {
                    skin.cardArt = AsPicture(HitMasterBuilder.SkinCardDir + skin.id + ".png");
                    skin.portrait = AsPicture(HitMasterBuilder.SkinCardDir + skin.id + "_face.png");
                    ProLobby.Measure(HitMasterBuilder.SkinCardDir + skin.id + ".png", out skin.cardHead, out skin.cardSides);
                }
                EditorUtility.SetDirty(book);
                AssetDatabase.SaveAssetIfDirty(book);
                Debug.Log("Pictures of " + looks.Count + " skins saved in " + HitMasterBuilder.SkinCardDir);
            }
            EditorApplication.update += Tick;
        }

        static Sprite AsPicture(string file)
        {
            var importer = AssetImporter.GetAtPath(file) as TextureImporter;
            if (importer == null) return null;
            if (importer.textureType != TextureImporterType.Sprite || !importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = true;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(file);
        }

        static byte[] Take(Fighter fighter, bool leftHanded)
        {
            if (fighter.ChampionIndex == HitMasterBuilder.LegendIndex)
            {
                // the legendary floats and has horns: the whole of him, more from the front so the orb leaves his face free
                var parts = new System.Collections.Generic.List<Renderer>(fighter.GetComponentsInChildren<Renderer>(false));
                parts.RemoveAll(p => p.name == "Vortex" || p.name == "Bubbles" || p.GetComponentInParent<HeroOrbit>());
                Vector3 middle = fighter.transform.position + new Vector3(-0.16f, 1.36f, 0f);
                return Snap(parts.ToArray(), middle + new Vector3(0.25f, 0.2f, -4.9f), middle, 22.5f, Size, Ink);
            }
            // chest up, from the side of the weapon and slightly below the eyes
            float side = leftHanded ? 1f : -1f;
            var all = fighter.GetComponentsInChildren<Renderer>(false);
            byte[] picture = null;
            // tall hair, horns and feelers must not be cut off: then the camera looks a little higher
            for (int step = 0; step < 5; step++)
            {
                Vector3 look = fighter.transform.position + new Vector3(side * 0.2f, 1.08f + 0.07f * step, 0f);
                picture = Snap(all, look + new Vector3(side * 1.5f, 0.35f, -4.7f), look, 20f + 0.5f * step, Size, Ink);
                if (!TouchesTop(picture)) break;
            }
            return picture;
        }

        static bool TouchesTop(byte[] png)
        {
            var t = new Texture2D(2, 2);
            t.LoadImage(png);
            var row = t.GetPixels(0, t.height - 3, t.width, 1);
            Object.Destroy(t);
            foreach (var c in row) if (c.a > 0.5f) return true;
            return false;
        }

        /// <summary>Head and shoulders from the front, empty hands: the small round picture beside names and in lists.</summary>
        static byte[] Portrait(Fighter fighter, bool closer = false)
        {
            var parts = new System.Collections.Generic.List<Renderer>();
            foreach (var part in fighter.visual.GetComponentsInChildren<Renderer>(false))
                if (!(part is ParticleSystemRenderer) && part.name != "Vortex" && !part.GetComponentInParent<HeroOrbit>()) parts.Add(part);
            Vector3 look = fighter.transform.position + new Vector3(0f, closer ? 1.35f : 1.5f, 0f);
            return Snap(parts.ToArray(), look + new Vector3(0f, 0.15f, -6f), look, closer ? 12.3f : 14f, 320, Ink);
        }

        /// <summary>A picture of these renderers alone, on a transparent background. 'ink' = outline thickness.</summary>
        static byte[] Snap(Renderer[] renderers, Vector3 from, Vector3 look, float view, int Size, float ink)
        {
            var layers = new int[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                layers[i] = renderers[i].gameObject.layer;
                if (renderers[i].name != "TeamRing" && renderers[i].name != "Contact") renderers[i].gameObject.layer = Photo;
            }
            var go = new GameObject("Hero photo");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.cullingMask = 1 << Photo;
            cam.allowHDR = false;
            cam.fieldOfView = view;
            cam.enabled = false;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            cam.transform.position = from;
            cam.transform.LookAt(look);
            var target = new RenderTexture(Size * 2, Size * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = target;
            Shader.SetGlobalFloat("_InkScale", ink);    // the heroes fill the picture, so their outlines have to grow with them
            cam.Render();
            Shader.SetGlobalFloat("_InkScale", 0f);
            var small = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(target, small);
            RenderTexture.active = small;
            var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = null;
            var pixels = picture.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                // the picture was drawn on black: divide the black back out of soft edges
                float a = pixels[i].a;
                if (a <= 0.004f) { pixels[i] = Color.clear; continue; }
                pixels[i] = new Color(Mathf.Min(1f, pixels[i].r / a), Mathf.Min(1f, pixels[i].g / a), Mathf.Min(1f, pixels[i].b / a), a);
            }
            picture.SetPixels(pixels);
            byte[] png = picture.EncodeToPNG();
            for (int i = 0; i < renderers.Length; i++) renderers[i].gameObject.layer = layers[i];
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(small);
            Object.Destroy(target);
            Object.Destroy(picture);
            Object.Destroy(go);
            return png;
        }
    }
}
