using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    public static partial class HitMasterBuilder
    {
        /// <summary>
        /// Adds the quick chat to the open game scene with the League UI skin: the EmoteChat rules on the
        /// MatchManager's object and an "EmoteChat" UI group in the HUD (open button, panel, bubbles).
        /// Safe to run again: the UI group is rebuilt, the catalogue and tuning on EmoteChat are kept.
        /// </summary>
        [MenuItem("HitMaster/Add Emote Chat")]
        public static void AddEmoteChat()
        {
            if (Application.isPlaying) return;
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            if (match == null || match.hudRoot == null)
            {
                Debug.LogError("[HitMaster] This scene doesn't look like a HitMaster game scene (MatchManager / HUD missing).");
                return;
            }

            var chat = Object.FindFirstObjectByType<EmoteChat>(FindObjectsInactive.Include);
            if (chat == null) chat = Undo.AddComponent<EmoteChat>(match.gameObject);
            chat.match = match;
            EditorUtility.SetDirty(chat);

            Transform hud = match.hudRoot.transform;
            var old = hud.Find("EmoteChat");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            var root = FullRect("EmoteChat", hud);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Add Emote Chat");
            var view = root.gameObject.AddComponent<EmoteChatView>();
            view.chat = chat;
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            view.cam = feel != null ? feel.cam : null;

            // ---- bubbles (under the buttons)
            var bubbles = FullRect("Bubbles", root);
            view.bubbleLayer = bubbles;
            var bubbleBg = MakeImage("BubbleTemplate", bubbles, null, Color.white, new Vector2(300f, 120f));
            Anchor(bubbleBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 120f));
            bubbleBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            var bubble = bubbleBg.gameObject.AddComponent<EmoteBubble>();
            bubble.background = bubbleBg;
            var bubbleIcon = MakeImage("Icon", bubbleBg.transform, null, Color.white, new Vector2(110f, 110f));
            bubbleIcon.preserveAspect = true;
            bubbleIcon.enabled = false;
            bubble.icon = bubbleIcon;
            bubble.animated = Player("Anim", bubbleBg.transform, 190f);
            bubble.label = MakeText("Label", bubbleBg.transform, "HAHA", 44, Color.white);
            Stretch(bubble.label.rectTransform);
            bubbleBg.gameObject.SetActive(false);
            view.bubbleTemplate = bubble;

            // ---- open button (left edge, above the move stick)
            var open = MakeButton("OpenButton", root, "...", new Vector2(130f, 130f), ButtonSecondary, 60);
            Anchor((RectTransform)open.transform, new Vector2(0f, 0.5f), new Vector2(95f, -150f), new Vector2(130f, 130f));
            view.openButton = open;
            view.openGroup = open.gameObject.AddComponent<CanvasGroup>();

            // ---- panel
            var panelImage = MakeImage("Panel", root, null, new Color(0.08f, 0.1f, 0.16f, 0.92f), new Vector2(1000f, 700f));
            panelImage.raycastTarget = true;
            Anchor(panelImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(1000f, 700f)); // clear of the sticks
            view.panel = panelImage.gameObject;

            view.emoteGrid = Grid("Emotes", panelImage.transform, new Vector2(0f, -30f), new Vector2(172f, 130f), 5);
            view.emoteButtonTemplate = MakeButton("EmoteButtonTemplate", view.emoteGrid, "EMOTE", new Vector2(172f, 130f), ButtonSecondary, 34);
            var buttonIcon = MakeImage("Icon", view.emoteButtonTemplate.transform, null, Color.white, new Vector2(110f, 110f));
            buttonIcon.preserveAspect = true;
            buttonIcon.enabled = false;
            Player("Anim", view.emoteButtonTemplate.transform, 118f);
            view.emoteButtonTemplate.gameObject.SetActive(false);

            view.phraseGrid = Grid("Phrases", panelImage.transform, new Vector2(0f, -336f), new Vector2(296f, 100f), 3);
            view.phraseButtonTemplate = MakeButton("PhraseButtonTemplate", view.phraseGrid, "Phrase", new Vector2(296f, 100f), new Color(0.9f, 0.92f, 0.96f), 34);
            view.phraseButtonTemplate.gameObject.SetActive(false);

            var mute = MakeButton("MuteButton", panelImage.transform, "MUTE", new Vector2(300f, 90f), new Color(0.75f, 0.25f, 0.25f), 36);
            Anchor((RectTransform)mute.transform, new Vector2(0f, 0f), new Vector2(186f, 75f), new Vector2(300f, 90f));
            view.muteButton = mute;
            view.muteLabel = mute.GetComponentInChildren<Text>(true);

            var close = MakeButton("CloseButton", panelImage.transform, "X", new Vector2(110f, 90f), ButtonSecondary, 44);
            Anchor((RectTransform)close.transform, new Vector2(1f, 0f), new Vector2(-91f, 75f), new Vector2(110f, 90f));
            view.closeButton = close;

            LeagueStyle.StyleChat(view);
            panelImage.gameObject.SetActive(false);
            EditorUtility.SetDirty(view);
            EditorSceneManager.MarkSceneDirty(match.gameObject.scene);
            Debug.Log("[HitMaster] Emote chat added to " + match.gameObject.scene.name + " (HUD/EmoteChat, rules on " + chat.gameObject.name + ").");
        }

        /// <summary>A square RawImage that plays animated emotes (hidden until one plays).</summary>
        static EmoteSheetPlayer Player(string name, Transform parent, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(size, size);
            var raw = go.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.enabled = false;
            var player = go.AddComponent<EmoteSheetPlayer>();
            player.image = raw;
            return player;
        }

        // ------------------------------------------------------------------ animated emotes (from GIFs)

        const string EmoteDir = "Assets/_Project/Art/Emotes";

        [System.Serializable]
        class EmoteSheetInfo
        {
            public string id, label, sheet;
            public int frames, columns;
            public float fps;
        }

        [System.Serializable]
        class EmoteSheetList
        {
            public List<EmoteSheetInfo> emotes;
        }

        /// <summary>
        /// Reads Art/Emotes/emotes.json (written by Tools/gif_to_emote_sheets.py), fixes the sheets' import settings and
        /// makes them the emote catalogue of the open scene, in the file's order. Then rebuilds the chat UI.
        /// Entries of the old catalogue that have no sheet are dropped; a static sprite set by hand is kept by id.
        /// </summary>
        [MenuItem("HitMaster/Import Emote Sheets (animated emotes from GIFs)")]
        public static void ImportEmoteSheets()
        {
            if (Application.isPlaying) return;
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(EmoteDir + "/emotes.json");
            if (json == null)
            {
                Debug.LogError("[HitMaster] " + EmoteDir + "/emotes.json not found - run Tools/gif_to_emote_sheets.py first.");
                return;
            }
            var list = JsonUtility.FromJson<EmoteSheetList>(json.text);
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            if (list == null || list.emotes == null || match == null) return;
            var chat = Object.FindFirstObjectByType<EmoteChat>(FindObjectsInactive.Include);
            if (chat == null) chat = Undo.AddComponent<EmoteChat>(match.gameObject);
            Undo.RecordObject(chat, "Import Emote Sheets");

            var catalogue = new List<EmoteDef>();
            foreach (var info in list.emotes)
            {
                string path = EmoteDir + "/" + info.sheet;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogWarning("[HitMaster] Emote sheet missing: " + path);
                    continue;
                }
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();

                var previous = chat.emotes.Find(e => e.id == info.id);
                catalogue.Add(new EmoteDef
                {
                    id = info.id,
                    label = info.label,
                    sprite = previous != null ? previous.sprite : null,
                    sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(path),
                    frames = info.frames,
                    columns = Mathf.Max(1, info.columns),
                    fps = info.fps,
                });
            }
            if (catalogue.Count == 0) return;
            chat.emotes = catalogue;
            chat.botOnKill = EmoteIndices(catalogue, "laugh", "clown", "shh");
            chat.botOnDeath = EmoteIndices(catalogue, "scream", "puke", "freeze");
            EditorUtility.SetDirty(chat);
            AddEmoteChat();
            Debug.Log("[HitMaster] " + catalogue.Count + " animated emotes in the catalogue of " + match.gameObject.scene.name + ".");
        }

        static int[] EmoteIndices(List<EmoteDef> catalogue, params string[] ids)
        {
            var found = new List<int>();
            foreach (string id in ids)
            {
                int index = catalogue.FindIndex(e => e.id == id);
                if (index >= 0) found.Add(index);
            }
            if (found.Count == 0) found.Add(0);
            return found.ToArray();
        }

        /// <summary>Rows of equally sized cells, hanging from the top of the panel.</summary>
        static RectTransform Grid(string name, Transform parent, Vector2 position, Vector2 cell, int columns)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = position;
            const float gap = 16f;
            rt.sizeDelta = new Vector2(columns * cell.x + (columns - 1) * gap, cell.y * 2f + gap);
            var grid = go.AddComponent<GridLayoutGroup>();
            grid.cellSize = cell;
            grid.spacing = new Vector2(gap, gap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperCenter;
            return rt;
        }
    }

    internal static partial class LeagueStyle
    {
        internal static void StyleChat(EmoteChatView view)
        {
            display = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Rubik-BoldItalic.ttf");
            bold = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Rubik-Bold.ttf");
            var tray = view.panel.transform;
            Layout(tray, 0, 810, 1000, 680, 0);
            SetArt(view.panel.GetComponent<Image>(), "PanelDark", Color.white);
            var title = TextAt(tray, "Title", "QUICK CHAT", -88, -68, 560, 88, 52, Gold, 1);
            Type(title, display, 52, Gold, 2);
            title.alignment = TextAnchor.MiddleLeft;
            ChatIcon(tray, -432, -68, 1);
            Layout(view.muteButton.transform, 242, -68, 220, 84, 1);
            ChatButton(view.muteButton, "Card", Color.white, bold, 32);
            Layout(view.closeButton.transform, 417, -68, 100, 84, 1);
            ChatButton(view.closeButton, "Health", C("ff5467"), bold, 44);

            view.emoteGrid.anchoredPosition = new Vector2(0, -130);
            ChatButton(view.emoteButtonTemplate, "PanelBlue", Color.white, display, 30);
            Layout(view.emoteButtonTemplate.transform.Find("Anim"), 0, 4, 112, 112);
            Layout(view.emoteButtonTemplate.transform.Find("Icon"), 0, 4, 110, 110);
            view.phraseGrid.anchoredPosition = new Vector2(0, -428);
            ChatButton(view.phraseButtonTemplate, "Health", C("43d6ff"), display, 40);

            var bubble = view.bubbleTemplate;
            SetArt((Image)bubble.background, "Health", Color.white);
            bubble.mineColor = C("43d6ff");
            bubble.othersColor = C("ff6476");
            FitChatLabel(bubble.label, display, 40);
            ChatButton(view.openButton, "PanelDark", Color.white, bold, 36);
            view.openButton.GetComponentInChildren<Text>(true).enabled = false;
            ChatIcon(view.openButton.transform, 0, 0, .5f);
        }

        /// <summary>The round-cornered dark button with the chat bubble, as it always was on the match screen.</summary>
        internal static void ChatOpenButton(Image button)
        {
            SetArt(button, "PanelDark", Color.white);
            ChatIcon(button.transform, 0, 0, .5f);
        }

        static void ChatButton(Button button, string art, Color tint, Font font, int size)
        {
            SetArt(button.image, art, tint);
            FitChatLabel(button.GetComponentInChildren<Text>(true), font, size);
        }

        static void FitChatLabel(Text label, Font font, int size)
        {
            Type(label, font, size, Color.white, 2);
            label.rectTransform.offsetMin = new Vector2(12, 4);
            label.rectTransform.offsetMax = new Vector2(-12, -4);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 20;
            label.resizeTextMaxSize = size;
        }

        static void ChatIcon(Transform parent, float x, float y, float anchor)
        {
            var face = ImageAt(parent, "ChatIcon", "Slot", x, y + 4, 76, 54, C("38d6ff"), anchor);
            ImageAt(face.transform, "Tail", "Slot", -16, -24, 21, 21, face.color)
                .transform.localRotation = Quaternion.Euler(0, 0, 45);
            for (int i = 0; i < 3; i++)
                ImageAt(face.transform, "Dot" + i, "Slot", (i - 1) * 19, 0, 11, 11, Ink);
        }
    }
}
