using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

namespace DawnOfPlay.HitMaster.EditorTools
{
    internal static partial class LeagueStyle
    {
        static void Teams(MatchManager match,LobbyMenu lobby)
        {
            var feel=Object.FindFirstObjectByType<GameFeel>();
            feel.localFighter=match.player;
            feel.calloutFont=display;
            EditorUtility.SetDirty(feel);
            var menu=lobby.menuPanel.transform;
            var old=menu.Find("PlayTeams");
            if(old) Object.DestroyImmediate(old.gameObject);
            Layout(lobby.botButton.transform,0,150,660,150);
            var text=lobby.botButton.GetComponentInChildren<Text>(true);
            text.text="PLAY VS BOT";
            Type(text,display,54,Ink);
            var stages=Object.FindFirstObjectByType<StageSelector>();
            var bg=menu.Find("Stage");
            if (!menu.Find("Mode"))
            {
                Object.Instantiate(bg,menu).name="Mode";
                Object.Instantiate(stages.caption,menu).name="Format";
                Object.Instantiate(stages.previous,menu).name="ModePrevious";
                Object.Instantiate(stages.next,menu).name="ModeNext";
            }
            lobby.menuHint=menu.Find("Hint").GetComponent<Text>();
            lobby.modeCaption=menu.Find("Format").GetComponent<Text>();
            lobby.modeCaption.text="1v1";
            lobby.modePrevious=menu.Find("ModePrevious").GetComponent<Button>();
            lobby.modeNext=menu.Find("ModeNext").GetComponent<Button>();
            Layout(bg,-180,351,564,100);
            Layout(stages.caption.transform,-180,351,360,68);
            Type(stages.caption,display,40,Color.white,2);
            stages.caption.resizeTextForBestFit=true;
            stages.caption.resizeTextMinSize=30;
            stages.caption.resizeTextMaxSize=40;
            Layout(stages.previous.transform,-410,351,104,100);
            Layout(stages.next.transform,50,351,104,100);
            Layout(menu.Find("Mode"),294,351,336,100);
            Layout(lobby.modeCaption.transform,294,351,128,68);
            Type(lobby.modeCaption,display,44,Color.white,2);
            Layout(lobby.modePrevious.transform,178,351,104,100);
            Layout(lobby.modeNext.transform,410,351,104,100);
            EditorUtility.SetDirty(lobby);
            var team=match.GetComponent<TeamCourt>();
            if(!team) team=match.gameObject.AddComponent<TeamCourt>();
            match.court=team;
            EditorUtility.SetDirty(match);
            team.cameraRig=feel.cameraShake;
            team.stages=Object.FindFirstObjectByType<StageSelector>();
            var arena=team.stages.transform;
            team.scenery=new[]{arena.Find("Palm Keys"),arena.Find("Frost Outcrops"),arena.Find("Forge Outcrops"),arena.Find("Wild Grove")};
            var hud=match.hudRoot.transform;
            team.blue=hud.Find("YouLabel").GetComponent<Text>();
            team.red=hud.Find("EnemyLabel").GetComponent<Text>();
            team.home=hud.Find("TopBar_Player").GetComponent<FighterHud>();
            team.away=hud.Find("TopBar_Enemy").GetComponent<FighterHud>();
            if(!team.extras)
            {
                team.extras=new GameObject("Team Arena");
                team.extras.transform.SetParent(arena,false);
                team.extras.SetActive(false);
                var parent=team.extras.transform;
                team.ally=Bot(match.player,parent,match.enemyAI,true);
                team.rival=Bot(match.enemy,parent,match.enemyAI,false);
                team.allyHud=BotHud(match.player,team.ally);
                team.rivalHud=BotHud(match.enemy,team.rival);
                var path=Folder+"TeamCourt.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat)
                {
                    mat=new Material(Shader.Find("HitMaster/Team Court"));
                    AssetDatabase.CreateAsset(mat,path);
                }
                team.courts=new Renderer[2];
                var a=team.stages.GetComponent<Arena>();
                for(int side=0;side<2;side++)
                {
                    var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.name=side==0?"Blue court":"Red court";
                    q.transform.SetParent(parent,false);
                    q.transform.position=a.IslandCenter((Team)side);
                    q.transform.rotation=Quaternion.Euler(90,side==0?0:180,0);
                    q.transform.localScale=new Vector3(a.islandRadius*2.6f,a.islandRadius*2,1);
                    team.courts[side]=q.GetComponent<Renderer>();
                    team.courts[side].sharedMaterial=mat;
                }
            }
            EditorUtility.SetDirty(team);
        }

        static Fighter Bot(Fighter source,Transform parent,EnemyAI template,bool ally)
        {
            var f=Object.Instantiate(source,parent);
            f.name=ally?"Blue Partner":"Red Partner";
            if(f.TryGetComponent<PlayerController>(out var input)) Object.DestroyImmediate(input);
            if(!f.TryGetComponent<EnemyAI>(out var ai)) ai=f.gameObject.AddComponent<EnemyAI>();
            EditorUtility.CopySerialized(template,ai);
            ai.fighter=f;
            ai.firstThrowDelay+=ally?.32f:.7f;
            ai.enabled=true;
            ai.telegraph=ally||!template.telegraph?null:Object.Instantiate(template.telegraph,parent);
            if(ally) f.transform.Find("TeamRing").gameObject.SetActive(false);
            return f;
        }

        static FighterHud BotHud(Fighter lead,Fighter bot)
        {
            foreach(var h in Object.FindObjectsByType<FighterHud>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!h.followFighter || h.fighter!=lead)continue;
                var copy=Object.Instantiate(h,h.transform.parent);
                copy.name=bot.name+" Health";
                copy.gameObject.SetActive(false);
                copy.fighter=bot;
                copy.GetComponentInChildren<AmmoBar>(true).fighter=bot;
                return copy;
            }
            throw new System.InvalidOperationException("Missing health bar on "+lead.name);
        }
    }
}
