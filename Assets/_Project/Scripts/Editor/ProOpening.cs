using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The opening screen: a tiny scene of its own that is first in the build and loads the game behind the logo.
    internal static partial class ProLobby
    {
        const string OpeningScene = "Assets/_Project/Scenes/Opening.unity";
        const string FromOpeningKey = "hm.playFromOpening";

        [MenuItem("HitMaster/Build Opening Scene")]
        public static void BuildOpening()
        {
            if (Application.isPlaying) return;
            foreach (string file in System.IO.Directory.GetFiles(OpeningFolder, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                bool cloud = file.Contains("Cloud");
                var type = cloud ? TextureImporterType.Sprite : TextureImporterType.Default;
                if (importer.textureType == type && importer.maxTextureSize == 4096 && !importer.mipmapEnabled) continue;
                importer.textureType = type;
                if (cloud) importer.spriteImportMode = SpriteImportMode.Single;
                importer.maxTextureSize = 4096;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            var before = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("6b3a8f");
            cam.cullingMask = 0;
            cam.tag = "MainCamera";

            var go = new GameObject("Opening", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;   // stays in front of the game while it starts
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = .1f;
            go.AddComponent<TabletScale>();
            go.AddComponent<GraphicRaycaster>();
            var screen = go.AddComponent<OpeningScreen>();
            screen.group = go.AddComponent<CanvasGroup>();

            var layout = JsonUtility.FromJson<OpeningLayout>(AssetDatabase.LoadAssetAtPath<TextAsset>(OpeningFolder + "layout.json").text);
            var block = Stretch(go.transform, "Block").gameObject.AddComponent<Image>();
            block.color = Hex("6b3a8f");

            // ---- the picture, standing on the bottom edge of the screen
            var world = Box(go.transform, "Scene", Bottom, 0, 0, layout.width, layout.height);
            world.pivot = new Vector2(.5f, 0);
            // evening sky: gold at the sea, pink above it, violet high up
            Plate(world, "Sky low", Bottom, 0, 1130, 2600, 560, Hex("ff8f7a"), Hex("ffd27a"), 0, 0, 0, 0, 0);
            Plate(world, "Sky middle", Bottom, 0, 1655, 2600, 510, Hex("c95f9c"), Hex("ff8f7a"), 0, 0, 0, 0, 0);
            Plate(world, "Sky high", Bottom, 0, 2505, 2600, 1210, Hex("5a3a9c"), Hex("c95f9c"), 0, 0, 0, 0, 0);
            var glow = Img(world, "Glow", "Popup/Common_Popup_Glow", Bottom, 330, 1120, 1150, 1150, new Color(1f, .93f, .62f, .75f));
            glow.preserveAspect = true;
            Img(world, "Sun", "Frame/BasicFrame_Circle77", Bottom, 330, 1110, 210, 210, Hex("fff3c4"));
            float[,] clouds = { { -420, 1690, 1.05f, 0 }, { 380, 1500, .8f, 1 }, { -120, 1980, 1.25f, 1 }, { 560, 2140, 1.4f, 0 } };
            for (int i = 0; i < 4; i++)
            {
                var art = AssetDatabase.LoadAssetAtPath<Sprite>(OpeningFolder + "Cloud" + clouds[i, 3] + ".png");
                var cloud = Img(world, "Cloud" + i, null, Bottom, clouds[i, 0], clouds[i, 1], art.rect.width * clouds[i, 2], art.rect.height * clouds[i, 2], new Color(1, 1, 1, .85f));
                cloud.sprite = art;
            }

            Layer(world, layout, "Beach");
            Shadow(world, layout.Place("Bomb"), 560, 120);
            Shadow(world, layout.Place("Blaze"), 330, 74);
            Shadow(world, layout.Place("Frost"), 330, 74);

            // Bombo and his bomb hop as one, from the point where it touches the sand
            var ground = layout.Place("Bomb");
            var rider = Box(world, "Rider", Bottom, ground.x, ground.y - 26, 10, 10);
            Layer(rider, layout, "Bomb", ground);
            Layer(rider, layout, "Bombo", ground).framesPerSecond = Rate(2.6f);
            var tip = layout.Place("Fuse");
            var flare = Img(rider, "Flare", "Popup/Common_Popup_Glow", Middle, tip.x - ground.x, tip.y - ground.y + 26, 190, 190, new Color(1f, .8f, .3f, .9f));
            flare.preserveAspect = true;
            var sparks = Box(rider, "Sparks", Middle, tip.x - ground.x, tip.y - ground.y + 26, 10, 10).gameObject.AddComponent<UiSparks>();
            sparks.color = Hex("fff2a0");
            sparks.count = 12;
            sparks.reach = 110;
            sparks.size = 13;
            sparks.life = .75f;
            Dust(world, ground, 9, 210, 36);

            Dust(world, layout.Place("Blaze"), 4, 100, 20);
            Layer(world, layout, "Blaze").framesPerSecond = Rate(1.4f);
            Dust(world, layout.Place("Frost"), 4, 100, 20);
            Layer(world, layout, "Frost").framesPerSecond = Rate(1.4f);
            Shadow(world, layout.Place("Chopper"), 520, 110);
            Dust(world, layout.Place("Chopper"), 7, 160, 30);
            Layer(world, layout, "Chopper").framesPerSecond = Rate(1.3f);
            var shade = Plate(world, "Shade", Bottom, 0, 170, 2600, 360, new Color(.2f, .07f, .24f, 0), new Color(.2f, .07f, .24f, .85f), 0, 0, 0, 0, 0);

            // ---- the name of the game, and how far it is
            var front = Stretch(go.transform, "Front");
            var logo = Img(front, "Logo", null, Top, 0, -250, 1020, 349);
            logo.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Breakwater/Title.png");
            logo.preserveAspect = true;
            var bar = Bar(front, "Bar", Bottom, 0, 150, 760, 58, "Slider/Slider_Level01_Fill_Yellow", .1f);
            Txt(bar, "Count", "0%", 36, Middle, 0, 1, 300, 48);
            Txt(front, "Tip", "", 34, Bottom, 0, 84, 1000, 46);
            var flash = Stretch(go.transform, "Flash").gameObject.AddComponent<Image>();
            flash.color = new Color(1, 1, 1, 0);
            flash.raycastTarget = false;

            EditorSceneManager.SaveScene(scene, OpeningScene);
            SceneManager.SetActiveScene(before);
            EditorSceneManager.CloseScene(scene, true);

            // first in the build, everything else stays as it is
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == OpeningScene);
            list.Insert(0, new EditorBuildSettingsScene(OpeningScene, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>Pictures per second for one round (left and right foot) in this many seconds. Their real run takes 0.7 s, which was too hectic for four at once.</summary>
        static float Rate(float round) => OpeningArt.Frames / round;

        const string OpeningFolder = "Assets/_Project/Art/Opening/";

        [System.Serializable]
        class OpeningLayout
        {
            [System.Serializable] public class Part { public string name; public float x, y, w, h; public int columns, frames; }
            [System.Serializable] public class Point { public string name; public float x, y; }
            public float width, height;
            public Part[] layers;
            public Point[] places;
            public Vector2 Place(string name)
            {
                foreach (var p in places) if (p.name == name) return new Vector2(p.x, p.y);
                return Vector2.zero;
            }
        }

        /// <summary>One photographed layer at its place in the picture. 'from' = the parent's own place, when it has one.</summary>
        static UiSheet Layer(Transform parent, OpeningLayout layout, string name, Vector2? from = null)
        {
            var part = System.Array.Find(layout.layers, l => l.name == name);
            var box = from == null
                ? Box(parent, name, Bottom, part.x, part.y, part.w, part.h)
                : Box(parent, name, Middle, part.x - from.Value.x, part.y - from.Value.y + 26, part.w, part.h);
            var image = box.gameObject.AddComponent<RawImage>();
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(OpeningFolder + name + ".png");
            image.raycastTarget = false;
            if (part.frames < 2) return null;
            var sheet = box.gameObject.AddComponent<UiSheet>();
            sheet.columns = part.columns;
            sheet.rows = (part.frames + part.columns - 1) / part.columns;
            return sheet;
        }

        static void Shadow(Transform parent, Vector2 at, float w, float h)
        {
            var shadow = Img(parent, "Shadow", "Popup/Common_Popup_Glow", Bottom, at.x, at.y, w, h, new Color(.24f, .1f, .16f, .6f));
            shadow.preserveAspect = false;
        }

        static void Dust(Transform parent, Vector2 at, int count, float reach, float size)
        {
            var dust = Box(parent, "Dust", Bottom, at.x, at.y, 10, 10).gameObject.AddComponent<UiSparks>();
            dust.dust = true;
            dust.count = count;
            dust.reach = reach;
            dust.size = size;
            dust.life = 1.2f;
            dust.color = new Color(1f, .86f, .66f, .7f);
            dust.end = new Color(1f, .8f, .6f, 0f);
            dust.raycastTarget = false;
        }

        // ---- in the editor Play starts the open scene right away; this switch goes through the opening screen, like a phone

        const string FromOpening = "HitMaster/Play From The Opening Screen";

        [MenuItem(FromOpening)]
        static void TogglePlayFromOpening()
        {
            EditorPrefs.SetBool(FromOpeningKey, !EditorPrefs.GetBool(FromOpeningKey, false));
            ApplyPlayStart();
        }

        [MenuItem(FromOpening, true)]
        static bool CheckPlayFromOpening()
        {
            Menu.SetChecked(FromOpening, EditorPrefs.GetBool(FromOpeningKey, false));
            return true;
        }

        [InitializeOnLoadMethod]
        static void ApplyPlayStart()
        {
            EditorSceneManager.playModeStartScene = EditorPrefs.GetBool(FromOpeningKey, false)
                ? AssetDatabase.LoadAssetAtPath<SceneAsset>(OpeningScene) : null;
        }
    }
}
