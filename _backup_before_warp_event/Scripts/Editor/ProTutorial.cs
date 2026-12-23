using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The tutorial: a small scene with only its own screens. The game itself comes from the Breakwater scene (see Tutorial).
    internal static partial class ProLobby
    {
        const string TutorialScene = "Assets/_Project/Scenes/Tutorial.unity";
        const string HandArt = "Assets/_Project/Art/Breakwater/TutorialHand.png";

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

        /// <summary>What stands over the running match: the words, the arrow, the hand and SKIP.</summary>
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

            var hand = Box(root, "Hand", Middle, 0, 0, 10, 10);
            Img(hand, "Ring", "IconMisc/Icon_ImageIcon_Tutorial_LineCircle", Middle, 0, 0, 210, 210, Yellow);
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

            var coach = Stretch(root, "Coach");
            coach.gameObject.AddComponent<SafeArea>();
            var bubble = Plate(coach, "Bubble", Top, 0, -280, 880, 168, Hex("2b57d6"), Hex("16307f"), 14, 0, 0, 14, 7).transform;
            Txt(bubble, "Title", "MOVE", 68, Middle, 0, 40, 840, 84, Yellow);
            var line = Txt(bubble, "Line", "", 36, Middle, 0, -34, 830, 88);
            line.textWrappingMode = TextWrappingModes.Normal;
            line.lineSpacing = -18;
            Img(bubble, "Done", "UI_Etc/Toggle01_Check_Green", Middle, -400, 26, 104, 116).preserveAspect = true;
            var pips = Box(bubble, "Pips", Middle, 0, -88, 300, 50);
            var row = pips.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            row.childControlWidth = row.childControlHeight = false;
            row.spacing = 14;
            for (int i = 0; i < 6; i++)
            {
                var pip = Img(pips, "P" + i, "Frame/BasicFrame_Circle77", Middle, 0, 0, 46, 46, Deep);
                Img(pip.transform, "On", "Frame/BasicFrame_Circle77", Middle, 0, 0, 34, 34, Green);
            }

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

        static void TutorialPick(Transform pick)
        {
            Rays(pick, "Back", Hex("2168ff")).raycastTarget = true;
            var page = SafePage(pick, 1640);
            Txt(page, "Title", "PICK YOUR HERO", 116, Middle, 0, 590, 1040, 140, Yellow);
            Txt(page, "Line", "THE ONE YOU PLAY IS YOURS TO KEEP", 44, Middle, 0, 490, 1040, 60);

            var card = Img(page, "Card", "Button/Button01_225_Green", Middle, 0, 0, 480, 740);
            Press(card);
            Img(card.transform, "Foot", "Frame/BasicFrame_Round20", Bottom, 0, 166, 450, 302, Hex("0b1640"));
            HeroWindow(card.transform, Top, 0, -224, 456, 426, 70);
            RarityLook(card.transform, card, Top, 0, -438, 316, 54, 40);
            Txt(card.transform, "Name", "HERO", 66, Bottom, 0, 222, 440, 80);
            Txt(card.transform, "Line", "", 32, Bottom, 0, 162, 440, 44, Soft);
            var go = Img(card.transform, "Go", "Button/Button01_175_Green", Bottom, 0, 76, 380, 108);
            Txt(go.transform, "Label", "PICK", 56, Middle, 0, 5, 340, 72);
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
