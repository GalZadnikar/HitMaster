using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    internal static partial class LeagueStyle
    {
        /// <summary>2v2 waiting room on the host panel: a START button and room for the player list.</summary>
        static void HostLobby(LobbyMenu lobby)
        {
            if (lobby == null || lobby.hostPanel == null || lobby.botButton == null) return;
            if (!display) display = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Rubik-BoldItalic.ttf");
            var host = lobby.hostPanel.transform;
            var title = host.Find("Title");
            lobby.hostTitle = title ? title.GetComponent<Text>() : null;

            var start = host.Find("Start");
            if (!start)
            {
                start = Object.Instantiate(lobby.botButton, host).transform;
                start.name = "Start";
            }
            var button = start.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            Layout(start, 0, -330, 560, 140);
            var label = start.GetComponentInChildren<Text>(true);
            label.text = "START";
            if (display) Type(label, display, 54, Ink);
            start.gameObject.SetActive(false);
            lobby.hostStart = button;

            Layout(lobby.hostInfo.transform, 0, 10, 1000, 540);
            Layout(lobby.hostCancel.transform, 0, -490, 460, 130);
            EditorUtility.SetDirty(lobby);
        }

        [MenuItem("HitMaster/Add 2v2 Lobby Controls")]
        public static void AddLobbyControls()
        {
            if (Application.isPlaying) return;
            var lobby = Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include);
            HostLobby(lobby);
            if (lobby != null) EditorSceneManager.MarkSceneDirty(lobby.gameObject.scene);
        }
    }
}
