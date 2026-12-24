using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The tutorial: a small scene with only its own screens. The game itself comes from the Breakwater scene (see Tutorial), and so do
    // the two heroes and the beach of the first screen. Its pictures: Tools/draw_tutorial_hand.py and Tools/draw_tutorial_art.py.
    internal static partial class ProLobby
    {
        const string TutorialScene = "Assets/_Project/Scenes/Tutorial.unity";
        const string HandArt = "Assets/_Project/Art/Breakwater/TutorialHand.png", LockArt = "Assets/_Project/Art/Breakwater/TutorialLock.png",
            RingArt = "Assets/_Project/Art/Breakwater/TutorialRing.png", SkyArt = "Assets/_Project/Art/Breakwater/TutorialSky.png";

        [MenuItem("HitMaster/Build Tutorial Scene")]
        public static void BuildTutorial()
        {
            if (Application.isPlaying) return;
            var before = SceneManager.GetActiveScene();
            if (before.path == TutorialScene)
            {
                Debug.LogWarning("Open " + GameScene + " first: the Tutorial scene is written anew.");
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            // only used when this scene is started on its own, until the game is loaded
            var cam = new GameObject("Camera until the game is there").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("1c3fae");
            cam.cullingMask = 0;
            cam.gameObject.SetActive(false);

            var go = new GameObject("Tutorial", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;    // over the match and the menu, under the opening screen
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = .1f;
            go.AddComponent<TabletScale>();
            go.AddComponent<GraphicRaycaster>();
            var view = go.AddComponent<Tutorial>();
            view.canvas = canvas;
            view.group = go.AddComponent<CanvasGroup>();
            view.ownCamera = cam.gameObject;
            view.sky = TutorialSky();
            AsControl(LockArt);
            AsControl(RingArt);
            var root = go.transform;

            TutorialGuides(root);
            TutorialPick(Stretch(root, "Pick"));
            TutorialName(Stretch(root, "Name"));
            var cover = Stretch(root, "Cover").gameObject.AddComponent<Image>();
            cover.color = Hex("1c3fae");
            AddPressFeel(root);

            EditorSceneManager.SaveScene(scene, TutorialScene);
            SceneManager.SetActiveScene(before);
            EditorSceneManager.CloseScene(scene, true);

            // in the build, after everything else
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == TutorialScene))
            {
                list.Add(new EditorBuildSettingsScene(TutorialScene, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        /// <summary>The daylight behind the beach: plain, no light falls on it.</summary>
        static Material TutorialSky()
        {
            var import = (TextureImporter)AssetImporter.GetAtPath(SkyArt);
            if (import.wrapModeU != TextureWrapMode.Repeat || import.wrapModeV != TextureWrapMode.Clamp || import.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                import.textureType = TextureImporterType.Default;
                import.wrapModeU = TextureWrapMode.Repeat;
                import.wrapModeV = TextureWrapMode.Clamp;
                import.textureCompression = TextureImporterCompression.CompressedHQ;
                import.SaveAndReimport();
            }
            string path = SkyArt.Replace(".png", ".mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")), path);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SkyArt));
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>What stands over the running match: the corners of auto aim, the words, the arrow, the hand and SKIP.</summary>
        static void TutorialGuides(Transform root)
        {
            // left and right of the player: where to run
            var sides = Stretch(root, "Sides");
            foreach (bool right in new[] { false, true })
            {
                // the pack's thin arrow, like a mark on the ground
                var arrow = Img(sides, right ? "R" : "L", "IconMisc/Icon_PictoIcon_Next01", Middle, 0, 0, 28, 48, Color.white);
                arrow.preserveAspect = false;
                arrow.rectTransform.localScale = new Vector3(right ? 1 : -1, 1, 1);
            }

            // auto aim has him. The same green as the aim line when it is locked on something
            var hold = Box(root, "Lock", Middle, 0, 0, 10, 10);
            Img(hold, "Corners", LockArt, Middle, 0, 0, 232, 232, Hex("7dff78"));
            var tag = Plate(hold, "Tag", Middle, 0, 192, 214, 50, Hex("1c5a2e"), Hex("0c2f1c"), 9, 0, 0, 9, 5);
            Txt(tag.transform, "Text", "AUTO AIM", 36, Middle, 0, 1, 210, 48, Hex("a6ff9a"));

            var hand = Box(root, "Hand", Middle, 0, 0, 10, 10);
            Img(hand, "Ring", RingArt, Middle, 0, 0, 200, 200);
            // our own glove (Tools/draw_tutorial_hand.py)
            var importer = (TextureImporter)AssetImporter.GetAtPath(HandArt);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            var finger = Img(hand, "Finger", HandArt, Middle, 0, 0, 236, 236);
            finger.rectTransform.pivot = new Vector2(.41f, .91f);    // the tip of the finger
            finger.rectTransform.anchoredPosition = Vector2.zero;
            finger.rectTransform.localEulerAngles = new Vector3(0, 0, 24);

            // a low sign right below SKIP: everything over the opponent's head stays free (his health, the numbers, the arrow)
            var coach = Stretch(root, "Coach");
            coach.gameObject.AddComponent<SafeArea>();
            var bubble = Plate(coach, "Bubble", Top, 0, -260, 800, 126, Hex("22388c"), Hex("0f1b4e"), 12, 0, 0, 12, 6).transform;
            Txt(bubble, "Title", "DRAG TO MOVE", 62, Middle, 0, 26, 770, 76, Yellow);
            Txt(bubble, "Line", "", 38, Middle, 0, -25, 780, 46);
            Img(bubble, "Done", "UI_Etc/Toggle01_Check_Green", Middle, -362, 14, 96, 106).preserveAspect = true;
            // how far it is: five marks on the lower edge
            var steps = Box(bubble, "Steps", Middle, 0, -66, 300, 20);
            for (int i = 0; i < 5; i++)
            {
                var mark = Plate(steps, "S" + i, Middle, (i - 2) * 58, 0, 46, 13, Hex("33478f"), Hex("33478f"), 4, 0, 0, 4, 4);
                Plate(mark.transform, "Now", Middle, 0, 0, 46, 13, Yellow, Hex("ffb01e"), 4, 0, 0, 4, 0);
                Plate(mark.transform, "On", Middle, 0, 0, 46, 13, Hex("7dff78"), Hex("37cf55"), 4, 0, 0, 4, 0);
            }
            var burst = Box(coach, "Burst", Top, -362, -246, 10, 10).gameObject.AddComponent<UiBurst>();
            burst.raycastTarget = false;
            burst.count = 16;
            burst.reach = 170;
            burst.size = 14;
            burst.fall = 160;
            burst.life = .7f;

            // over the bubble: nothing may cover who has to be hit
            var marks = Stretch(root, "Marks");
            Plate(marks, "Arrow", Middle, 0, 0, 92, 70, Yellow, Hex("ff9d1e"), 0, 0, 45, 45, 7);

            // where the MENU button is in other matches
            var skip = Stretch(root, "Skip");
            skip.gameObject.AddComponent<SafeArea>();
            var button = Img(skip, "Button", "Button/Button_Square06_Navy", Top, 0, -152, 150, 62);
            Press(button);
            Txt(button.transform, "Label", "SKIP", 34, Middle, 0, 3, 140, 44, Soft);
        }

        /// <summary>
        /// The words of the first screen. The heroes stand in the 3D picture behind it, and Tutorial.Pick.cs puts a name and a button
        /// at the feet of each. All of "Hero" is one button, from the word PICK up to over his head: a tap on him picks him, too.
        /// </summary>
        static void TutorialPick(Transform pick)
        {
            const float below = 236, above = 660;
            var hero = Img(pick, "Hero", null, Middle, 0, 0, 520, below + above, new Color(0, 0, 0, 0));
            var feet = new Vector2(.5f, below / (below + above));
            hero.rectTransform.pivot = feet;
            hero.rectTransform.anchoredPosition = Vector2.zero;
            Press(hero);
            var body = Box(hero.transform, "Body", feet, 0, 0, 10, 10);
            Txt(body, "Name", "HERO", 76, Middle, 0, -30, 500, 90);
            Txt(body, "Line", "", 36, Middle, 0, -84, 500, 46, Hex("fff3cf"));
            var go = Img(body, "Go", "Button/Button01_175_Green", Middle, 0, -166, 340, 106);
            Txt(go.transform, "Label", "PICK", 58, Middle, 0, 5, 320, 72);

            var burst = Box(pick, "Burst", Middle, 0, 0, 10, 10).gameObject.AddComponent<UiBurst>();
            burst.raycastTarget = false;
            burst.count = 40;
            burst.reach = 560;
            burst.size = 26;
            burst.life = .9f;

            var page = SafePage(pick, 1640);
            Txt(page, "Title", "PICK YOUR HERO", 116, Top, 0, -168, 1040, 140, Yellow);
            Txt(page, "Line", "THE ONE YOU PLAY IS YOURS TO KEEP", 42, Top, 0, -262, 1040, 60);
        }

        static void TutorialName(Transform name)
        {
            Rays(name, "Back", Hex("7a3cff")).raycastTarget = true;
            var page = SafePage(name, 1560);
            // everything you type into stands in the upper half: the keyboard comes up from below
            Txt(page, "Title", "YOU WON!", 132, Top, 0, -190, 1040, 160, Yellow);
            var face = Img(page, "Face", "Button/Button01_225_Green", Top, 0, -520, 470, 430);
            HeroWindow(face.transform, Middle, 0, 4, 444, 396, 62);
            Txt(page, "Ask", "WHAT'S YOUR NAME?", 62, Top, 0, -792, 1000, 76);
            CodeField(page, "Field", 0, 0, 640, 122);
            var field = page.Find("Field").GetComponent<TMP_InputField>();
            var r = (RectTransform)field.transform;
            r.anchorMin = r.anchorMax = Top;
            r.anchoredPosition = new Vector2(0, -902);
            field.characterLimit = PlayerProfile.NameMax;
            field.placeholder.GetComponent<TMP_Text>().text = "YOUR NAME";
            Txt(page, "Note", "", 34, Top, 0, -996, 1000, 44, Hex("ffb3a6"));
            BigButton(page, "Ok", "Green", Top, 0, -1112, 560, 150, "CONTINUE", 64);
            var later = Img(page, "Later", null, Top, 0, -1262, 420, 90, new Color(0, 0, 0, 0));
            Press(later);
            Txt(later.transform, "Label", "LATER", 40, Middle, 0, 0, 400, 56, Soft);
        }

        // ---- trying it out

        [MenuItem("HitMaster/Test/Start As A New Player")]
        static void NewPlayer()
        {
            if (Application.isPlaying) { Debug.LogWarning("Stop Play mode first, or use DEBUG > SYSTEM > NEW PLAYER."); return; }
            if (!EditorUtility.DisplayDialog("Start as a new player?",
                "Coins, cards, heroes and trophies saved in this editor are put aside (HitMaster > Test > Back To My Progress brings them back). The next Play starts with the tutorial.", "New player", "Cancel")) return;
            PlayerProfile.Cheat.PutAside();
        }

        [MenuItem("HitMaster/Test/Back To My Progress")]
        static void BringBack()
        {
            if (Application.isPlaying) { Debug.LogWarning("Stop Play mode first, or use DEBUG > SYSTEM > BACK TO MY PROGRESS."); return; }
            Debug.Log(PlayerProfile.Cheat.BringBack() ? "Your progress is back." : "Nothing was put aside.");
        }
    }
}
