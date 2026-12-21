using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace DawnOfPlay.HitMaster.EditorTools
{
    internal static partial class LeagueStyle
    {
        static Button Clickable(Image image)
        {
            image.raycastTarget = true;
            if (!image.TryGetComponent<Button>(out var button)) button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        static void BuildControls(LobbyMenu lobby)
        {
            var menu = lobby.menuPanel.transform;
            var gear = ImageAt(menu,"Settings","PanelBlue",-94,-94,124,124,null,1);
            var rect = gear.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            lobby.settingsButton = Clickable(gear);
            var icon = Child<GearIcon>(gear.transform,"Gear");
            if (!icon.GetComponent<CanvasRenderer>()) icon.gameObject.AddComponent<CanvasRenderer>();
            Layout(icon.transform,0,4,75,75);
            icon.raycastTarget = false;

            var panel = ImageAt(menu.parent,"ControlSettings","PanelDark",0,0,916,820);
            lobby.settingsPanel = panel.gameObject;
            var t = panel.transform;
            var title = TextAt(t,"Title","SETTINGS",0,282,810,120,81,Color.white);
            Type(title,display,81,Color.white,4);
            var row = ImageAt(t,"Control","PanelBlue",0,98,810,158);
            var name = TextAt(row.transform,"Name","FINGER AIM",-116,4,500,78,50,Color.white);
            Type(name,display,50,Color.white,2);
            var toggle = ImageAt(row.transform,"FingerAim","Slot",248,4,212,90);
            lobby.fingerToggle = Clickable(toggle);
            lobby.fingerState = TextAt(toggle.transform,"State","OFF",0,0,205,78,45,Ink);
            lobby.fingerHint = TextAt(t,"Instructions","",0,-74,762,184,39,Mist);
            Type(lobby.fingerHint,regular,39,Mist);
            if (!lobby.settingsDone)
            {
                lobby.settingsDone = Object.Instantiate(lobby.botButton,t);
                lobby.settingsDone.name = "SettingsDone";
            }
            Layout(lobby.settingsDone.transform,0,-273,520,143);
            var done=lobby.settingsDone.GetComponentInChildren<Text>(true);
            Type(done,display,52,Ink);
            done.text="DONE";
            lobby.settingsPanel.SetActive(false);
            var sticks = lobby.match.playerController.sticks;
            sticks.menuButton = (RectTransform)lobby.leaveButton.transform;
            EditorUtility.SetDirty(sticks);
            EditorUtility.SetDirty(lobby);
        }

        public static void RefreshControls()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path!="Assets/_Project/Scenes/Breakwater.unity") return;
            display=AssetDatabase.LoadAssetAtPath<Font>(Folder+"Rubik-BoldItalic.ttf");
            bold=AssetDatabase.LoadAssetAtPath<Font>(Folder+"Rubik-Bold.ttf");
            regular=AssetDatabase.LoadAssetAtPath<Font>(Folder+"Rubik-Regular.ttf");
            BuildControls(Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include));
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
