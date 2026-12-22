using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Photographs the parts of the opening picture from the real game: the beach of Breakwater, the heroes running at the
    /// camera (20 frames of one round each), and Bombo on a giant bomb behind them. The raw pictures go to Temp/OpeningArt;
    /// Tools/pack_opening_art.py trims and packs them into Art/Opening. Works in Play mode in the main menu.
    /// </summary>
    public static class OpeningArt
    {
        public const int Width = 1560, Height = 1920, Frames = 20;
        const string Raw = "Temp/OpeningArt/";
        const int Photo = 31;

        static readonly Vector3 Eye = new Vector3(0f, 2.05f, -15.4f), Look = new Vector3(0f, 1.95f, -5f);
        const float View = 47f;
        static readonly string[] Names = { "Chopper", "Blaze", "Frost", "Bombo" };
        static readonly int[] Heroes = { 0, 1, 5, 4 };
        static readonly Vector3[] Spots = { new Vector3(0.1f, 0f, -8.7f), new Vector3(-1.5f, 0f, -5.5f), new Vector3(1.42f, 0f, -5.3f), new Vector3(0.62f, 3.02f, -2.5f) };
        static readonly float[] Turns = { 176f, 170f, 188f, 180f };
        static readonly Vector3 BombAt = new Vector3(-0.1f, 0f, -2.6f);
        const float BombSize = 7.2f;

        [MenuItem("HitMaster/Art/Photograph the opening scene (Play mode)")]
        public static void Shoot()
        {
            var match = Object.FindFirstObjectByType<MatchManager>();
            var party = Object.FindFirstObjectByType<PartyStage>();
            if (!Application.isPlaying || match == null || match.InMatch || party == null)
            {
                Debug.LogWarning("Press Play and stay in the main menu, then run this again.");
                return;
            }
            if (HeroCards.Busy(12f)) return;
            Directory.CreateDirectory(Raw);
            Object.FindFirstObjectByType<MetaMenu>().enabled = false;
            party.gameObject.SetActive(true);           // it went off with the menu, and the guests live on it
            match.enemy.gameObject.SetActive(false);
            var stage = party.GetComponent<MenuStage>();
            stage.enabled = false;                      // brings the arena's palms and rocks back
            stage.wall.gameObject.SetActive(false);
            stage.floor.gameObject.SetActive(false);
            var stages = Object.FindFirstObjectByType<StageSelector>();
            stages.Apply(0);
            match.player.SetChampion(Heroes[0]);
            party.Open(match.player, match.playerSpawn.position);
            party.Show(new[] { Heroes[1], Heroes[2], Heroes[3] });
            party.enabled = false;

            var bomb = new GameObject("Giant bomb", typeof(MeshFilter), typeof(MeshRenderer));
            bomb.GetComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("HeroDesign/Bombo");
            bomb.GetComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("HeroDesign/Matte");
            var fuse = Resources.Load<GameObject>("HeroDesign/Fuse");
            if (fuse != null) Object.Instantiate(fuse, bomb.transform, false).transform.localPosition = new Vector3(.125f, .4f, 0f);
            var box = bomb.GetComponent<MeshFilter>().sharedMesh.bounds;
            bomb.transform.localScale = Vector3.one * BombSize;
            bomb.transform.rotation = Quaternion.Euler(0f, 0f, 38f);
            bomb.transform.position = BombAt + Vector3.up * (.224f * BombSize - .1f);

            var all = new List<Renderer[]>();
            for (int i = 0; i < Names.Length; i++)
            {
                var f = party.At(i);
                f.controlLocked = true;
                f.transform.position = Spots[i];
                f.transform.rotation = Quaternion.Euler(0f, Turns[i], 0f);
            }
            int frame = -1;
            double next = EditorApplication.timeSinceStartup + 1.2;
            int drawn = 0;
            void Tick()
            {
                if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
                // a pose is only there after the game has drawn it: without this wait the first picture of the run was the
                // standing pose, and every hero twitched once per round
                if (EditorApplication.timeSinceStartup < next || Time.frameCount < drawn + 3) return;
                next = EditorApplication.timeSinceStartup + .06;
                drawn = Time.frameCount;
                if (frame < 0)
                {
                    for (int i = 0; i < Names.Length; i++)
                    {
                        party.At(i).enabled = false;    // the poses are set by hand from here on
                        party.At(i).transform.SetPositionAndRotation(Spots[i], Quaternion.Euler(0f, Turns[i], 0f));
                        all.Add(Array.FindAll(party.At(i).GetComponentsInChildren<Renderer>(false), r => r.name != "TeamRing" && r.name != "Contact"));
                    }
                    Snap("beach", null, all);
                    File.WriteAllText(Raw + "places.txt", Places(bomb));
                    Snap("bomb", bomb.GetComponentsInChildren<Renderer>(false), all);
                    frame = 0;
                    Pose(party, 0f);
                    drawn = Time.frameCount;
                    return;
                }
                for (int i = 0; i < Names.Length; i++) Snap(Names[i] + "_" + frame, party.At(i).GetComponentsInChildren<Renderer>(false), all);
                if (++frame < Frames) { Pose(party, frame / (float)Frames); drawn = Time.frameCount; return; }
                EditorApplication.update -= Tick;
                Debug.Log("Opening pictures are in " + Raw + ". Leave Play mode and run Tools/pack_opening_art.py.");
            }
            EditorApplication.update += Tick;
        }

        /// <summary>Where the feet, the bomb and its fuse are in the picture (pixels from the bottom left), for shadows, dust and sparks.</summary>
        static string Places(GameObject bomb)
        {
            var go = new GameObject("Measure");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = View;
            cam.aspect = Width / (float)Height;
            cam.transform.position = Eye;
            cam.transform.LookAt(Look);
            string At(string name, Vector3 world)
            {
                var v = cam.WorldToViewportPoint(world);
                return name + " " + (v.x * Width).ToString("0") + " " + (v.y * Height).ToString("0") + "\n";
            }
            string text = "";
            for (int i = 0; i < 3; i++) text += At(Names[i], Spots[i]);
            text += At("Bomb", BombAt);
            var tip = bomb.GetComponentInChildren<ParticleSystem>();
            text += At("Fuse", tip != null ? tip.transform.position : bomb.transform.TransformPoint(new Vector3(.125f, .4f, 0f)));
            Object.Destroy(go);
            return text;
        }

        static void Pose(PartyStage party, float t)
        {
            for (int i = 0; i < Names.Length; i++)
            {
                var a = party.At(i).animator;
                a.speed = 0f;
                a.SetFloat("MoveX", 0f);
                a.SetFloat("MoveZ", Names[i] == "Bombo" ? 0f : 1f);     // he only stands on his bomb and breathes
                a.Play("Locomotion", 0, (t + i * .23f) % 1f);
            }
        }

        /// <summary>These renderers alone (or everything but the heroes when null), over nothing, from the opening camera.</summary>
        static void Snap(string name, Renderer[] only, List<Renderer[]> heroes)
        {
            var moved = new List<(GameObject go, int layer)>();
            if (only != null)
                foreach (var r in only)
                {
                    if (r.name == "TeamRing" || r.name == "Contact") continue;
                    moved.Add((r.gameObject, r.gameObject.layer));
                    r.gameObject.layer = Photo;
                }
            var hidden = new List<Renderer>();
            if (only == null)
            {
                foreach (var f in Object.FindObjectsByType<Fighter>(FindObjectsSortMode.None))
                    foreach (var r in f.GetComponentsInChildren<Renderer>(false)) if (r.enabled) { r.enabled = false; hidden.Add(r); }
                var bomb = GameObject.Find("Giant bomb");
                foreach (var r in bomb.GetComponentsInChildren<Renderer>(false)) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            }
            var go = new GameObject("Opening photo");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.cullingMask = only != null ? 1 << Photo : ~((1 << 5) | (1 << Photo));
            cam.allowHDR = false;
            cam.fieldOfView = View;
            cam.farClipPlane = 400f;
            cam.enabled = false;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            cam.transform.position = Eye;
            cam.transform.LookAt(Look);
            var target = new RenderTexture(Width * 2, Height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = target;
            Shader.SetGlobalFloat("_InkScale", 1.5f);
            cam.Render();
            Shader.SetGlobalFloat("_InkScale", 0f);
            var small = RenderTexture.GetTemporary(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(target, small);
            RenderTexture.active = small;
            var picture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Raw + name + ".png", picture.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(small);
            Object.Destroy(target);
            Object.Destroy(picture);
            Object.Destroy(go);
            foreach (var (g, layer) in moved) g.layer = layer;
            foreach (var r in hidden) r.enabled = true;
        }
    }
}
