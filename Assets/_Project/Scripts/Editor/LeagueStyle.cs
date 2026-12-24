using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Apply after the champion builder creates its functional controls and wires the match.
    internal static partial class LeagueStyle
    {
        const string Art = "Assets/_Project/Art/Breakwater/";
        const string Folder = Art + "LeagueUI/";
        static readonly string[] Icons = { "Cleaver", "Flame", "Return", "Split", "Bomb", "Ice", "Hole", "Quills", "Mud", "Bee", "Beam" };   // one per ShotKind
        static readonly string[] Traits = { "CLEAN THROW", "FIRE POOL", "HITS TWICE", "SPLIT SHOT", "AREA BLAST", "ICE TRAIL", "BLACK HOLE", "QUILLS", "BIG BALL", "BEES", "BEAM" };
        static Font bold, display, regular;
        static readonly Color Ink = C("0a1430"), Gold = C("ffcf33"), Mist = C("bfd8f5");
        static Color C(string value) { ColorUtility.TryParseHtmlString("#" + value, out var c); return c; }
        static Sprite SpriteOf(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
        static void SetArt(Image image, string art, Color tint, float scale = 1)
        {
            image.sprite = SpriteOf(art);
            image.color = tint;
            image.type = image.sprite && image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = scale;
        }

        static RectTransform Layout(Transform t, float x, float y, float width, float height, float anchor = .5f)
        {
            var r = (RectTransform)t;
            r.anchorMin = r.anchorMax = new Vector2(.5f, anchor);
            r.pivot = Vector2.one * .5f;
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(width, height);
            return r;
        }

        static T Child<T>(Transform parent, string name) where T : Graphic
        {
            var t = parent.Find(name);
            if (t != null) return t.GetComponent<T>();
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var graphic = go.GetComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        static Image ImageAt(Transform parent, string name, string art, float x, float y, float w, float h,
                             Color? color = null, float anchor = .5f)
        {
            var image = Child<Image>(parent, name);
            Layout(image.transform, x, y, w, h, anchor);
            SetArt(image, art, color ?? Color.white);
            return image;
        }

        static void Type(Text text, Font font, int size, Color tint, int outline = 0)
        {
            text.font = font;
            text.fontStyle = FontStyle.Normal;
            text.fontSize = size;
            text.color = tint;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            var edge = text.GetComponent<Outline>();
            if (outline > 0 && !edge) edge = text.gameObject.AddComponent<Outline>();
            if (!edge) return;
            edge.enabled = outline > 0;
            edge.effectDistance = new Vector2(outline,-outline);
            edge.effectColor = Ink;
        }

        static Text TextAt(Transform parent, string name, string value, float x, float y, float w, float h,
                           int size, Color tint, float anchor = .5f)
        {
            var t = Child<Text>(parent, name);
            Layout(t.transform, x, y, w, h, anchor);
            t.text = value;
            Type(t, bold, size, tint);
            return t;
        }

        static void Cards(Button[] cards, ChampionDef[] defs, float y)
        {
            for (int i = 0; i < cards.Length; ++i)
            {
                var t = cards[i].transform;
                var def = defs[i];
                // five cards fill the tray at full size; a bigger roster is scaled down to fit
                float fit = Mathf.Min(1f, 5f / cards.Length + 0.045f);
                Layout(t, (i - (cards.Length - 1) * .5f) * 194 * fit, y, 176, 204, 0);
                t.localScale = Vector3.one * fit;
                var bg = ImageAt(t,"Bg","Card",0,0,176,204);
                bg.raycastTarget = true;
                var badge = ImageAt(t,"Badge","Frame",0,34,148,118,Color.Lerp(Ink,def.color,.42f));
                badge.transform.Find("Letter").gameObject.SetActive(false);
                var portrait = ImageAt(badge.transform,"Portrait","Frame",0,5,128,128);
                portrait.sprite = def.portrait;
                var text = TextAt(t,"Name",def.displayName.ToUpperInvariant(),0,-42,170,36,26,Color.white);
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 21;
                text.resizeTextMaxSize = 27;
                var trait = TextAt(t,"Trait",Traits[(int)def.kind],0,-74,166,35,23,Color.Lerp(def.color,Color.white,.4f));
                trait.resizeTextForBestFit=true;
                trait.resizeTextMinSize=18;
                trait.resizeTextMaxSize=23;
                var selected = ImageAt(t,"Selected","Selection",0,0,188,216);
                selected.transform.SetAsLastSibling();
                ImageAt(selected.transform,"Picked","Check",68,82,52,52);
                selected.gameObject.SetActive(false);
            }
        }

        static void Selector(ChampionSelect select, ChampionDef[] defs)
        {
            var t = select.transform;
            var tray = ImageAt(t,"Tray","PanelDark",0,316,1060,1160,null,0);
            tray.raycastTarget = true;
            tray.transform.SetAsFirstSibling();
            var header = TextAt(t,"Header","CHOOSE YOUR CHAMPION",0,-90,1020,98,61,Color.white,1);
            Type(header,display,61,Color.white,4);
            var name = select.nameText;
            Layout(name.transform,42,819,1000,112,0);
            Type(name,display,84,Color.white,4);
            Layout(select.taglineText.transform,0,744,1000,62,0);
            Type(select.taglineText,bold,37,Color.white);
            select.taglineText.supportRichText=true;
            Layout(select.descriptionText.transform,0,682,990,60,0);
            Type(select.descriptionText,regular,32,Mist);
            select.descriptionText.supportRichText = true;
            select.descriptionText.resizeTextForBestFit = true;
            select.descriptionText.resizeTextMinSize = 25;
            select.descriptionText.resizeTextMaxSize = 32;
            select.statsText.gameObject.SetActive(false);
            if(t.Find("Stat 3")) Object.DestroyImmediate(t.Find("Stat 3").gameObject);
            select.specialName=null;
            select.specialIcon=ImageAt(t,"Ability","Cleaver",-435,819,68,68,Gold,0);
            ImageAt(t,"Divider","Slot",0,636,908,4,C("446291"),0);
            select.comparison=TextAt(t,"Comparison","",0,601,930,52,27,Mist,0);
            select.differences=new Text[3];
            string[] labels = { "AMMO", "DAMAGE / HIT", "RELOAD" };
            for (int i = 0; i < labels.Length; ++i)
            {
                var slot = ImageAt(t,"Stat "+i,"PanelBlue",(i-1)*318,518,304,112,null,0).transform;
                TextAt(slot,"Key",labels[i],0,23,282,37,24,Mist);
                var value = TextAt(slot,"Value","",0,-15,155,59,40,Color.white);
                select.differences[i]=TextAt(slot,"Delta","",76,-15,130,54,30,Mist);
                if (i==0) select.ammoValue=value;
                else if (i==1) select.damageValue=value;
                else select.reloadValue=value;
            }
            Cards(select.cards,defs,321);
            Layout(select.confirm.transform,0,107,596,142,0);
            Type(select.confirm.GetComponentInChildren<Text>(true),display,56,Ink);
            var cam = select.previewCamera.transform;
            var backdrop = cam.Find("Spotlight");
            if (backdrop) Object.DestroyImmediate(backdrop.gameObject);
            cam.rotation = Quaternion.Euler(19.6f,0,0);
            var camera = cam.GetComponent<Unity.Cinemachine.CinemachineCamera>();
            camera.Lens.FieldOfView = 44;
            EditorUtility.SetDirty(camera);
        }

        static void Respawn(RespawnPicker picker, ChampionDef[] defs)
        {
            var t = picker.root.transform;
            var tray = ImageAt(t,"Tray","PanelDark",0,178,1060,825,null,0);
            tray.raycastTarget=true;
            Layout(picker.countdown.transform,0,517,960,90,0);
            Type(picker.countdown,display,68,Gold,3);
            TextAt(t,"Hint","CHOOSE YOUR CHAMPION",0,405,970,50,34,Mist,0);
            var track = ImageAt(t,"Track","Slot",0,456,848,14,Ink,0);
            var fill = ImageAt(track.transform,"Time","Slot",0,0,848,14,Gold);
            fill.type=Image.Type.Filled;
            fill.fillMethod=Image.FillMethod.Horizontal;
            picker.progress=fill;
            Cards(picker.cards,defs,245);
            Layout(picker.description.transform,0,69,990,87,0);
            Type(picker.description,bold,33,Color.white);
        }
        static void Results(VictoryScreen result)
        {
            var parent = result.root.GetComponent<Image>();
            SetArt(parent,"Finals",Color.white);
            var t = parent.transform.Find("SafeArea");
            result.crest = ImageAt(t,"Crest","Prize",0,738,326,152);
            result.winCrest = SpriteOf("Prize");
            result.loseCrest = SpriteOf("Broken");
            result.winColor=Gold;
            result.loseColor=C("ff7662");
            Layout(result.title.transform,0,565,1020,190);
            Type(result.title,display,146,Gold,7);
            var table = ImageAt(t,"Table","PanelDark",0,5,982,870);
            table.transform.SetAsFirstSibling();
            for(int i=0;i<6;i++)
            {
                float y = 110 - i*94;
                var band=ImageAt(table.transform,"Row "+i,"Frame",0,y-5,920,89,C(i%2==0?"203862":"172a50"));
                band.pixelsPerUnitMultiplier=1.6f;
                var label = t.Find("Row"+(i+1)).GetComponent<Text>();
                Layout(label.transform,0,y,430,68);
                Type(label,bold,32,Mist);
                foreach(var v in new[]{result.playerValues[i],result.enemyValues[i]})
                {
                    Layout(v.transform,v==result.playerValues[i]?-326:326,y,242,80);
                    Type(v,display,51,Color.white);
                }
            }
            Layout(result.score.transform,0,302,330,154);
            Type(result.score,display,94,Color.white,4);
            TextAt(t,"Score heading","FINAL SCORE",0,215,320,58,27,Mist);
            foreach(int side in new[]{-1,1})
            {
                bool ally = side<0;
                Color team = C(ally?"4dcaff":"ff7264");
                var circle=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Textures/T_UICircle.png");
                var plate = ImageAt(t,ally?"Home":"Away","Frame",side*326,366,162,162,team);
                plate.sprite=circle;
                plate.type=Image.Type.Simple;
                var inset=ImageAt(plate.transform,"Inset","Frame",0,0,146,146,Color.Lerp(Ink,team,.4f));
                inset.sprite=circle;
                inset.type=Image.Type.Simple;
                if(!inset.GetComponent<Mask>()) inset.gameObject.AddComponent<Mask>();
                var old=plate.transform.Find("Face");
                if(old) Object.DestroyImmediate(old.gameObject);
                var portrait = ImageAt(inset.transform,"Face","Chopper",0,10,186,186);
                var name=ally?result.playerName:result.enemyName;
                if(ally)result.playerPortrait=portrait; else result.enemyPortrait=portrait;
                Layout(name.transform,side*326,234,292,104);
                Type(name,bold,38,team);
            }
            Layout(result.playAgain.transform,0,-540,650,150);
            Layout(result.menu.transform,0,-707,450,125);
            Type(result.playAgain.GetComponentInChildren<Text>(true),display,56,Ink);
            Type(result.menu.GetComponentInChildren<Text>(true),display,46,Color.white,2);
        }

        static void Hud(Transform canvas)
        {
            foreach(var bar in canvas.GetComponentsInChildren<FighterHud>(true))
            {
                bool floating = bar.followFighter;
                SetArt(bar.GetComponent<Image>(),"Slot",C("091430"),floating?1.6f:1);
                SetArt(bar.chip.GetComponent<Image>(),"Slot",Color.white,floating?2:1.3f);
                SetArt(bar.fill.GetComponent<Image>(),"Health",C(bar.fighter.team==Team.Player?"39d6ff":"ff5c62"),floating?2:1.3f);
                if(!floating)continue;
                bar.worldOffset = Vector3.up*2.59f;
                ((RectTransform)bar.transform).sizeDelta=new Vector2(164,29);
                var ammo = bar.GetComponentInChildren<AmmoBar>(true);
                ammo.sprite=SpriteOf("Slot");
                ammo.border=3;
                ammo.gap=3;
                ammo.fullColor=Gold;
                ammo.reloadingColor=C("bb9166");
                ammo.backColor=Ink;
                var r = (RectTransform)ammo.transform;
                r.sizeDelta=new Vector2(-4,18);
                r.anchoredPosition=new Vector2(0,-2);
                EditorUtility.SetDirty(ammo);
            }
            foreach(var row in canvas.GetComponentsInChildren<BonusBar>(true))
            {
                row.spacing=4;
                for(int i=0;i<row.chips.Length;i++)
                {
                    var chip=row.chips[i];
                    chip.sizeDelta=new Vector2(77,92);
                    var label=row.labels[i];
                    Type(label,bold,20,Color.white);
                    label.resizeTextForBestFit=true;
                    label.resizeTextMinSize=12;
                    label.resizeTextMaxSize=20;
                    if(i==(int)BonusType.Special) row.specialIcon=chip.Find("Power").GetComponent<Image>();
                }
                EditorUtility.SetDirty(row);
            }
            var hud=canvas.Find("HUD");
            foreach(string n in new[]{"VsText","YouLabel","EnemyLabel","BannerText","MenuButton/Label"})
            {
                // the ones of the score bars have the menu's lettering since 23 Dec (ProControls)
                if(!hud.Find(n) || !hud.Find(n).TryGetComponent<Text>(out var text))continue;
                Type(text,display,text.fontSize,text.color,n=="BannerText"?5:2);
            }
        }

        internal static void Apply()
        {
            var match=Object.FindFirstObjectByType<MatchManager>();
            var scene=EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Breakwater.unity" || !match || Application.isPlaying) return;
            bold=AssetDatabase.LoadAssetAtPath<Font>(Folder+"Rubik-Bold.ttf");
            display=AssetDatabase.LoadAssetAtPath<Font>(Folder+"Rubik-BoldItalic.ttf");
            regular=AssetDatabase.LoadAssetAtPath<Font>(Folder+"Rubik-Regular.ttf");
            var roster=Object.FindFirstObjectByType<Champions>();
            var lobby=Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include);
            foreach(var def in roster.list)
            {
                if (!def.portrait) def.portrait = SpriteOf(def.displayName);
                def.specialIcon=SpriteOf(Icons[Mathf.Min((int)def.kind, Icons.Length - 1)]);
            }
            HitMasterBuilder.StyleRoster(roster,match.player.animator.runtimeAnimatorController);
            lobby.championSelect.opponentVisual=match.enemy.gameObject;
            EditorUtility.SetDirty(roster);
            foreach(var f in new[]{match.player,match.enemy})
            {
                f.earAndHornMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Headgear.mat");
                EditorUtility.SetDirty(f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(f);
            }
            foreach(var b in lobby.menuPanel.GetComponentsInChildren<Button>(true))
            {
                var label=b.GetComponentInChildren<Text>(true);
                if(!label)continue;
                Type(label,display,label.fontSize,label.color,b==lobby.botButton?0:2);
                if(b==lobby.championButton)
                {
                    label.resizeTextForBestFit=true;
                    label.resizeTextMinSize=28;
                    label.resizeTextMaxSize=42;
                }
            }
            Type(lobby.menuPanel.transform.Find("Hint").GetComponent<Text>(),regular,33,Mist);
            Type(lobby.menuPanel.transform.Find("Subtitle").GetComponent<Text>(),display,42,Color.white,2);
            Selector(lobby.championSelect,roster.list);
            Respawn(match.respawnPicker,roster.list);
            Results(match.victory);
            Hud(match.hudRoot.transform.parent);
            Teams(match,lobby);
            BuildControls(lobby);
            HostLobby(lobby);
            Meta(match, lobby);
            EditorUtility.SetDirty(match.victory);
            EditorUtility.SetDirty(match.respawnPicker);
            EditorUtility.SetDirty(lobby.championSelect);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("HitMaster/Refresh Breakwater UI")]
        public static void RefreshUI() => Apply();
    }
}
