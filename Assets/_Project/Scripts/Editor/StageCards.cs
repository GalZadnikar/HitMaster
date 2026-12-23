using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Photographs every arena for the loading screen. Works in Play mode in the main menu.
    /// Run HitMaster > Build Match Screens afterwards to use new pictures.
    /// </summary>
    public static class StageCards
    {
        const string Folder = "Assets/_Project/Art/Breakwater/StageCards/";

        [MenuItem("HitMaster/Art/Photograph stages for the loading screen (Play mode)")]
        public static void Shoot() => Shoot(-1);

        [MenuItem("HitMaster/Art/Photograph the event arena only (Play mode)")]
        public static void ShootEvent()
        {
            var stages = Object.FindFirstObjectByType<StageSelector>();
            if (stages != null) Shoot(System.Array.FindIndex(stages.stages, s => s.eventOnly));
        }

        /// <summary>'only' below zero = all of them.</summary>
        static void Shoot(int only)
        {
            var match = Object.FindFirstObjectByType<MatchManager>();
            var stages = Object.FindFirstObjectByType<StageSelector>();
            if (!Application.isPlaying || match == null || match.InMatch)
            {
                Debug.LogWarning("Press Play and stay in the main menu, then run this again.");
                return;
            }
            Directory.CreateDirectory(Folder);
            var menuStage = Object.FindFirstObjectByType<MenuStage>();
            if (menuStage != null) menuStage.gameObject.SetActive(false);   // gives the arena back
            match.player.gameObject.SetActive(false);
            match.enemy.gameObject.SetActive(false);
            int current = stages.Current;
            for (int i = 0; i < stages.stages.Length; i++)
            {
                if (only >= 0 && i != only) continue;
                stages.Apply(i);
                File.WriteAllBytes(Folder + stages.stages[i].title + ".png", Take());
            }
            stages.Apply(current);
            match.player.gameObject.SetActive(true);
            match.enemy.gameObject.SetActive(true);
            if (menuStage != null) menuStage.gameObject.SetActive(true);
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(Folder, "*.png"))
            {
                if (only >= 0 && Path.GetFileNameWithoutExtension(file) != stages.stages[only].title) continue;
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            Debug.Log("Stage pictures saved in " + Folder);
        }

        static byte[] Take()
        {
            const int w = 1120, h = 436;
            var go = new GameObject("Stage photo");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            cam.fieldOfView = 25f;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.transform.position = new Vector3(13f, 13.5f, -27f);
            cam.transform.LookAt(new Vector3(-.3f, 0f, -.6f));
            var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            // small and behind lettering: a bit lighter and stronger than the arena itself
            var pixels = picture.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color.RGBToHSV(pixels[i], out float hue, out float s, out float v);
                pixels[i] = Color.HSVToRGB(hue, Mathf.Min(1f, s * 1.08f), Mathf.Min(1f, v * 1.45f));
            }
            picture.SetPixels(pixels);
            RenderTexture.active = null;
            byte[] png = picture.EncodeToPNG();
            cam.targetTexture = null;
            Object.Destroy(target);
            Object.Destroy(picture);
            Object.Destroy(go);
            return png;
        }
    }
}
