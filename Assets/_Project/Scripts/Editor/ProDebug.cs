using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The test panel (DebugMenu): its button and an empty sheet with tabs. The tabs fill themselves (DebugMenu.Tabs.cs).
    internal static partial class ProLobby
    {
        const string DebugName = "Debug Menu";

        [MenuItem("HitMaster/Build Debug Menu")]
        public static void BuildDebug()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            if (Application.isPlaying || scene.path != GameScene || !match)
            {
                Debug.LogWarning("Open " + GameScene + " (not in Play mode) to build the debug menu.");
                return;
            }
            var old = Object.FindFirstObjectByType<DebugMenu>(FindObjectsInactive.Include);
            bool everywhere = old && old.inAllBuilds;
            if (old) Object.DestroyImmediate(old.gameObject);

            var go = new GameObject(DebugName, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;    // over the tutorial (60), under the opening screen (100)
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = .1f;
            go.AddComponent<TabletScale>();
            go.AddComponent<GraphicRaycaster>();
            var view = go.AddComponent<DebugMenu>();
            view.inAllBuilds = everywhere;
            view.match = match;
            view.lobby = Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include);
            view.menu = Object.FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include);
            view.looks = new[] { "Blue", "Green", "Red", "Yellow", "Purple", "Gray" }.Select(c => Spr("Button/Button01_175_" + c));

            // ---- the small button
            var safe = Stretch(go.transform, "Safe");
            safe.gameObject.AddComponent<SafeArea>();
            var open = Img(safe, "Open", "Button/Button01_175_Purple", new Vector2(0, .5f), 70, 76, 124, 70);
            Press(open);
            var word = Txt(open.transform, "Label", "DEBUG", 26, Middle, 0, 3, 112, 40);
            word.enableAutoSizing = true;
            word.fontSizeMin = 14;
            word.fontSizeMax = 26;
            open.gameObject.AddComponent<CanvasGroup>().alpha = .85f;

            // ---- the sheet
            var panel = Stretch(go.transform, "Panel");
            var dim = Stretch(panel, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(.01f, .02f, .09f, .72f);
            Press(dim).transition = Selectable.Transition.None;
            var page = SafePage(panel, 1880);
            var sheet = Frame(page, "Sheet", Middle, 0, 0, 1050, 1800, Panel);
            sheet.raycastTarget = true;
            Txt(sheet.transform, "Title", "DEBUG", 62, Top, 0, -62, 700, 76, Yellow);
            var close = Img(sheet.transform, "Close", "Button/Button01_175_Red", TopRight, -72, -66, 96, 90);
            Press(close);
            Img(close.transform, "Icon", "IconMisc/Icon_PictoIcon_Close", Middle, 0, 4, 42, 42);
            Txt(sheet.transform, "Said", "", 30, Top, 0, -128, 1000, 42, Soft);
            var tabs = Box(sheet.transform, "Tabs", Top, 0, -254, 1010, 190);
            for (int i = 0; i < 7; i++)     // four and three
            {
                bool first = i < 4;
                var tab = Img(tabs, "T" + i, "Button/Button01_175_Blue", Middle, first ? (i - 1.5f) * 254 : (i - 5) * 338, first ? 48 : -48, first ? 244 : 326, 90);
                Press(tab);
                Txt(tab.transform, "Label", "TAB", 34, Middle, 0, 4, first ? 226 : 300, 50);
            }

            var frame = Box(sheet.transform, "View", Middle, 0, -180, 1000, 1400);
            frame.gameObject.AddComponent<RectMask2D>();
            var hit = frame.gameObject.AddComponent<Image>();   // drags between the buttons scroll too
            hit.color = new Color(0, 0, 0, 0);
            var content = Box(frame, "Content", new Vector2(.5f, 1), 0, 0, 1000, 1400);
            content.pivot = new Vector2(.5f, 1);
            var scroll = frame.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = frame;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;

            // ---- what the tabs are made of
            Txt(content, "Head", "HEAD", 34, new Vector2(0, 1), 0, 0, 1000, 46, Sky, Left);
            var note = Txt(content, "Note", "", 30, new Vector2(0, 1), 0, 0, 1000, 40, Soft, TextAlignmentOptions.TopLeft);
            note.textWrappingMode = TextWrappingModes.Normal;
            var knob = Img(content, "Knob", "Button/Button01_175_Blue", new Vector2(0, 1), 0, 0, 240, 96);
            Press(knob);
            var text = Txt(knob.transform, "Label", "KNOB", 34, Middle, 0, 4, 0, 0);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = new Vector2(-22, -16);
            text.enableAutoSizing = true;
            text.fontSizeMin = 16;
            text.fontSizeMax = 34;
            panel.gameObject.SetActive(false);

            EditorUtility.SetDirty(view);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static T[] Select<S, T>(this S[] from, System.Func<S, T> to) => System.Array.ConvertAll(from, s => to(s));

        // ---- phone builds: a development build always has the button

        const string Everywhere = "HitMaster/Debug Button In All Builds";

        [MenuItem(Everywhere)]
        static void ToggleEverywhere()
        {
            var view = Object.FindFirstObjectByType<DebugMenu>(FindObjectsInactive.Include);
            if (!view || Application.isPlaying) { Debug.LogWarning("Open " + GameScene + " (not in Play mode) first."); return; }
            Undo.RecordObject(view, "Debug button in all builds");
            view.inAllBuilds = !view.inAllBuilds;
            EditorUtility.SetDirty(view);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            EditorSceneManager.SaveScene(view.gameObject.scene);
        }

        [MenuItem(Everywhere, true)]
        static bool CheckEverywhere()
        {
            var view = Object.FindFirstObjectByType<DebugMenu>(FindObjectsInactive.Include);
            Menu.SetChecked(Everywhere, view && view.inAllBuilds);
            return view && !Application.isPlaying;
        }
    }
}
