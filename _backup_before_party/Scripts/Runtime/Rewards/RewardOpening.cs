using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    // Preview uses temporary rolls. PresentPack/PresentChest accept results from the game's economy.
    public sealed partial class RewardOpening : MonoBehaviour
    {
        public Camera lens;
        public Font lettering;
        public Shader metal, stage;
        public Sprite[] heroes;
        public Sprite coinIcon;
        int fixedTier = -1;
        bool Legendary => !pack && tier==(int)Tier.Legendary;
        bool FixedChest => fixedTier >= 0;
        public AudioClip impact, rip, burst, chime, windup, fanfare;
        public bool preview = true;
        public bool startWithPack;
        [Range(0,1)] public float upgradeChance = .55f;
        public enum Tier { Common, Rare, Epic, Legendary }
        public readonly struct Drop
        {
            public readonly Sprite portrait;
            public readonly string title;
            public readonly int quantity;
            public Drop(Sprite portrait, string title, int quantity)
            {
                this.portrait = portrait;
                this.title = title;
                this.quantity = quantity;
            }
        }

        enum Phase { Ready, Opening, Reveal, Summary }
        Phase phase;
        bool pack;
        int tier, taps, index;
        float age, clock, hit, advance;
        readonly string[] ranks = {"COMMON","RARE","EPIC","LEGENDARY"};
        readonly Color[] accents = {Ink("39EAA1"),Ink("29BEFF"),Ink("D058FF"),Ink("FFAC19")};
        readonly List<Drop> drops = new();
        readonly List<UnityEngine.Object> owned = new();
        Action finished;
        Func<Tier,IEnumerable<Drop>> chestRoll;
        AudioSource sound, fanfareSource;
        Material sky, wrapper, strip;
        RectTransform hud, pouch, seal, card, back, row, controls, halo, background, fan;
        Text heading, hint, counter, status;
        Image flash;
        readonly Image[] steps = new Image[3];
        readonly Image[] sparks = new Image[54];
        Sprite round;
        static Color Ink(string hex) => ColorUtility.TryParseHtmlString("#"+hex,out var c) ? c : Color.white;
        static readonly Color Navy = Ink("16103C"), Cream = Ink("FFF19A");

        T Own<T>(T obj) where T:UnityEngine.Object { owned.Add(obj); return obj; }
        void OnDestroy() { foreach(var obj in owned) if(obj) Destroy(obj); }
        Material Surface(Shader shader,int kind)
        {
            var m = Own(new Material(shader));
            if(shader==stage) m.SetFloat("_Kind",kind);
            return m;
        }
        static Transform Node(string label, Transform parent)
        {
            var tr = new GameObject(label).transform;
            tr.SetParent(parent,false);
            return tr;
        }
        static RectTransform Box(Transform parent,string label,float w,float h,float x=0,float y=0)
        {
            var r = (RectTransform)new GameObject(label,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,y);
            return r;
        }
        RectTransform Plane(Transform parent,float z,float scale,int order)
        {
            var r = Box(parent,"Layer",720,1280);
            r.localPosition = Vector3.forward*z;
            r.localScale = Vector3.one*scale;
            var canvas = r.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = lens;
            canvas.sortingOrder = order;
            return r;
        }
        Image Tile(Transform parent,Color color,float w,float h,float x=0,float y=0,Sprite art=null)
        {
            var im = Box(parent,"Tile",w,h,x,y).gameObject.AddComponent<Image>();
            im.sprite = art ? art : round;
            if(!art) im.type = Image.Type.Sliced;
            im.color = color;
            return im;
        }
        Text Caption(Transform parent,string value,int size,float y,Color color,float width=690)
        {
            var txt = Box(parent,"Label",width,size*1.6f,0,y).gameObject.AddComponent<Text>();
            txt.font = lettering;
            txt.fontSize = size;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = value;
            txt.color = color;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 10;
            txt.resizeTextMaxSize = size;
            var shadow = txt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Navy;
            shadow.effectDistance = new Vector2(0,-size*.072f);
            return txt;
        }
        void Awake()
        {
            sound = gameObject.AddComponent<AudioSource>();
            fanfareSource = gameObject.AddComponent<AudioSource>();
            var texture = Own(new Texture2D(64,64,TextureFormat.RGBA32,false));
            for(int y=0;y<64;y++)
            for(int x=0;x<64;x++)
            {
                float dx=Mathf.Max(0,Mathf.Abs(x-31.5f)-12);
                float dy=Mathf.Max(0,Mathf.Abs(y-31.5f)-12);
                texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(20-Mathf.Sqrt(dx*dx+dy*dy))));
            }
            texture.Apply();
            round = Own(Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f,100,0,
                SpriteMeshType.FullRect,new Vector4(21,21,21,21)));
            sky = Surface(stage,0);
            var bg = Plane(lens.transform,20,20/1200f,-10);
            background = Box(bg,"Sunburst",2200,2200);
            background.gameObject.AddComponent<RawImage>().material = sky;
            BuildChest();
            BuildPack();
            hud = Plane(lens.transform,6,.005f,10);
            halo = Box(hud,"Particles",1,1);
            for(int i=0;i<sparks.Length;i++) sparks[i]=Tile(halo,Color.white,12,22);
            fan = Box(hud,"Rising cards",1,1);
            for(int i=0;i<3;i++)
            {
                var outline=Tile(fan,Cream,154,211);
                Tile(outline.transform,Navy,140,196);
                Tile(outline.transform,Ink("6649DD"),111,166);
                Tile(outline.transform,Cream,68,68).transform.localRotation=Quaternion.Euler(0,0,45);
                Tile(outline.transform,Navy,44,44).transform.localRotation=Quaternion.Euler(0,0,45);
            }
            row = Box(hud,"Rewards",1,1);
            heading = Caption(hud,"",78,380,Color.white);
            status = Caption(hud,"",30,460,Cream);
            counter = Caption(hud,"",31,-315,Color.white);
            hint = Caption(hud,"",42,-404,Cream);
            for(int i=0;i<3;i++) steps[i]=Tile(hud,Navy,87,20,(i-1)*105,-300);
            controls = Box(hud,"Preview controls",660,158,0,-519);
            for(int i=0;i<2;i++)
            {
                var tab=Tile(controls,Navy,308,68,(i-.5f)*324,39);
                Caption(tab.transform,i==0?"UPGRADE":"CARD PACK",30,0,Color.white,270);
            }
            for(int i=0;i<4;i++)
            {
                var tab=Tile(controls,Navy,151,66,(i-1.5f)*162,-40);
                Caption(tab.transform,ranks[i],24,0,Color.Lerp(accents[i],Color.white,.52f),141);
            }
            flash = Tile(hud,Color.clear,2400,2400);
            ResetStage(startWithPack);
        }

        void BuildPack()
        {
            pouch = Plane(transform,0,.01f,0);
            wrapper = Surface(stage,1);
            strip = Surface(stage,2);
            Box(pouch,"Foil",390,552).gameObject.AddComponent<RawImage>().material=wrapper;
            Tile(pouch,Navy,218,218,0,16).transform.localRotation=Quaternion.Euler(0,0,45);
            Tile(pouch,Color.white,246,246,0,26,heroes[1]);
            Caption(pouch,"BREAKWATER",46,-107,Color.white,350);
            var band = Tile(pouch,Ink("FB9713"),254,53,0,-172);
            Caption(band.transform,"HERO SERIES",28,0,Color.white,240);
            seal = Box(pouch,"Strip",390,552);
            seal.pivot = new Vector2(.5f,.92f);
            seal.anchoredPosition = Vector2.up*231.84f;
            seal.gameObject.AddComponent<RawImage>().material = strip;
        }

        public void PresentPack(IEnumerable<Drop> rewards, Action onComplete)
        {
            preview = false;
            finished = onComplete;
            ResetStage(true);
            drops.AddRange(rewards);
        }
        public void PresentChest(Func<Tier,IEnumerable<Drop>> resolve, Action onComplete)
        {
            preview = false;
            finished = onComplete;
            chestRoll = resolve;
            ResetStage(false);
        }

        // Call after GrantChest. Leaving before the tap keeps the chest in inventory.
        public bool PresentOwnedChest(Tier rarity, Action onComplete)
        {
            if(Champions.Count==0 || PlayerProfile.ChestCount(rarity)==0) return false;
            preview=false;
            finished=onComplete;
            ResetStage(false,(int)rarity);
            return true;
        }

        void ClearCards()
        {
            foreach(Transform child in row) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        }
        void ResetStage(bool isPack,int fixedRarity=-1)
        {
            fixedTier=fixedRarity;
            pack=isPack;
            phase=Phase.Ready;
            age=0;
            hit=advance=10;
            tier=pack?1:Mathf.Max(0,fixedTier);
            taps=index=0;
            drops.Clear();
            ClearCards();
            status.text=pack?"HERO SERIES":FixedChest?"TREASURE CHEST":"UPGRADE CHEST";
            heading.text=pack?"CARD PACK":ranks[tier];
            hint.text=pack?"TAP TO TEAR":FixedChest?"TAP TO OPEN":"TAP TO UPGRADE";
            counter.text=pack && preview ? (PlayerProfile.PackFocusCards+PlayerProfile.PackRandomCards)+" CARDS" : "";
            if(FixedChest) counter.text="COINS  +  HERO CARDS";
            controls.gameObject.SetActive(preview);
            int selected=FixedChest?tier+2:pack?1:0;
            for(int i=0;i<6;i++) controls.GetChild(i).GetComponent<Image>().color =
                i==selected? Ink("4157C7"):Navy;
            Accent();
        }
        void Accent()
        {
            Color c=accents[tier];
            vault.gameObject.SetActive(FixedChest);
            crown.gameObject.SetActive(Legendary);
            capsule.gameObject.SetActive(!FixedChest && !pack);
            for(int i=0;i<lights.Length;i++) lights[i].gameObject.SetActive(i<taps);
            sky.SetFloat("_Royal",Legendary?1:0);
            sky.SetColor("_Tint",c);
            enamel.SetColor("_Tint",c);
            jewel.SetColor("_Tint",Color.Lerp(c,Color.white,.52f)*2);
            heading.color=pack?Color.white:Color.Lerp(c,Color.white,.43f);
        }
        void Sample()
        {
            var counts=new int[heroes.Length];
            if(pack)
            {
                counts[1]=PlayerProfile.PackFocusCards;
                for(int i=0;i<PlayerProfile.PackRandomCards;i++) counts[Random.Range(0,counts.Length)]++;
            }
            else
            {
                drops.Add(new Drop(coinIcon,"Coins",PlayerProfile.ChestCoins((Tier)tier)));
                counts[Random.Range(0,counts.Length)]=PlayerProfile.ChestCards((Tier)tier);
            }
            for(int i=0;i<counts.Length;i++)
                if(counts[i]>0) drops.Add(new Drop(heroes[i],heroes[i].name,counts[i]));
            if(pack) drops.Sort((a,b)=>a.quantity.CompareTo(b.quantity));
        }
        void Play(AudioClip clip,float pitch=1)
        {
            sound.pitch=pitch;
            sound.PlayOneShot(clip,.55f);
        }
        public void Tap()
        {
            if(phase==Phase.Ready)
            {
                if(hit<.33f) return;
                if(!pack && !FixedChest && taps<3)
                {
                    taps++;
                    hit=0;
                    bool up=Random.value<upgradeChance;
                    if(up) tier++;
                    heading.text=ranks[tier];
                    status.text=up?"UPGRADED!":"UPGRADE CHEST";
                    hint.text=taps==3?"TAP TO OPEN":"TAP TO UPGRADE";
                    Play(up?chime:impact,.88f+taps*.14f);
                    Accent();
                    return;
                }
                phase=Phase.Opening;
                age=0;
                controls.gameObject.SetActive(false);
                heading.text=status.text=hint.text=counter.text="";
                if(preview) Sample();
                else if(FixedChest)
                {
                    if(!PlayerProfile.TryOpenChest((Tier)tier,out int coins,out int hero,out int count))
                    {
                        Summary();
                        heading.text="UNAVAILABLE";
                        return;
                    }
                    drops.Add(new Drop(coinIcon,"Coins",coins));
                    var def=Champions.Get(hero);
                    if(count>0) drops.Add(new Drop(def.portrait,def.displayName,count));
                }
                else if(!pack) drops.AddRange(chestRoll((Tier)tier));
                Play(impact,.8f);
                sound.PlayOneShot(windup,.65f);
                if(Legendary) fanfareSource.PlayOneShot(fanfare,.78f);
            }
            else if(phase==Phase.Reveal && age>.46f)
            {
                if(++index<drops.Count) ShowCard();
                else Summary();
            }
            else if(phase==Phase.Summary && age>.36f)
            {
                if(preview) ResetStage(pack,fixedTier);
                else
                {
                    gameObject.SetActive(false);
                    var callback=finished;
                    finished=null;
                    chestRoll=null;
                    callback?.Invoke();
                }
            }
        }
        RectTransform Face(Drop drop)
        {
            var r=Box(row,"Hero",380,510);
            Tile(r,Navy,380,510);
            Tile(r,Cream,364,494);
            Tile(r,Navy,346,476);
            Tile(r,accents[tier],322,316,0,65);
            if(drop.portrait) Tile(r,Color.white,312,312,0,63,drop.portrait).preserveAspect=true;
            Caption(r,drop.title.ToUpperInvariant(),48,-133,Color.white,328);
            Caption(r,"+"+drop.quantity,58,-197,Cream,320);
            return r;
        }
        void ShowCard()
        {
            ClearCards();
            age=advance=0;
            phase=Phase.Reveal;
            back=Box(row,"Card back",380,510);
            Tile(back,Navy,380,510);
            Tile(back,accents[tier],358,488);
            Tile(back,Navy,202,202).transform.localRotation=Quaternion.Euler(0,0,45);
            Caption(back,"?",155,0,Cream);
            card=Face(drops[index]);
            status.text=pack?"CARD PACK":ranks[tier]+" CHEST";
            heading.text=drops[index].portrait==coinIcon?"COINS":"HERO CARDS";
            counter.text=$"{index+1}  /  {drops.Count}";
            hint.text=index+1<drops.Count?"TAP FOR NEXT":"VIEW ALL";
            Play(chime,.95f+.09f*index);
        }
        void Summary()
        {
            ClearCards();
            phase=Phase.Summary;
            age=0;
            heading.text="REWARDS";
            counter.text="";
            hint.text=preview?"OPEN AGAIN":"CONTINUE";
            controls.gameObject.SetActive(preview);
            int cols=drops.Count<=4?2:3;
            int rows=Mathf.CeilToInt((float)drops.Count/cols);
            float scale=Mathf.Min(.68f,650f/(cols*400),620f/(Mathf.Max(1,rows)*535));
            for(int i=0;i<drops.Count;i++)
            {
                var r=Face(drops[i]);
                int line=i/cols, n=Mathf.Min(cols,drops.Count-line*cols);
                r.anchoredPosition=new Vector2((i%cols-(n-1)*.5f)*400,((rows-1)*.5f-line)*535)*scale;
                r.localScale=Vector3.one*scale;
            }
            Play(burst,1.4f);
        }

        static float Ease(float t)
        {
            t=1-Mathf.Clamp01(t);
            return 1-t*t*t;
        }
        static float Bounce(float t)
        {
            t=Mathf.Clamp01(t)-1;
            return 1+2.6f*t*t*t+1.6f*t*t;
        }
        // Hold at peak tension for a beat, then release the seal and let the reward fan clear it.
        float Release => pack ? 1.08f : Legendary ? 1.27f : .94f;
        float FlashStart => Release + (Legendary ? .53f : .34f);
        float RevealStart => FlashStart + .34f;

        void Update()
        {
            float dt=Time.unscaledDeltaTime;
            clock+=dt;
            hit+=dt;
            advance+=dt;
            age+=dt;
            float frameHeight=Mathf.Max(1280,720/lens.aspect);
            float frameWidth=frameHeight*lens.aspect;
            background.localScale=Vector3.one*Mathf.Max(1,Mathf.Max(frameHeight,frameWidth)/2180);
            lens.fieldOfView=2*Mathf.Atan(frameHeight/2400)*Mathf.Rad2Deg;
            if(Pointer.current!=null && Pointer.current.press.wasPressedThisFrame)
            {
                Vector2 p=(Pointer.current.position.ReadValue()/Screen.height-Vector2.up*.5f)*frameHeight;
                p.x-=frameWidth*.5f;
                if(controls.gameObject.activeSelf && p.y < -442 && Mathf.Abs(p.x)<324)
                {
                    if(Mathf.Abs(p.y+480)<36) ResetStage(p.x>0);
                    else if(Mathf.Abs(p.y+559)<36) ResetStage(false,Mathf.FloorToInt((p.x+324)/162));
                }
                else Tap();
            }
            if(phase==Phase.Opening)
            {
                if(age>=Release && age-dt<Release) Play(pack?rip:impact,1.08f);
                if(age>=FlashStart && age-dt<FlashStart) Play(burst,1.24f);
                if(age>=RevealStart)
                {
                    if(drops.Count>0) ShowCard();
                    else Summary();
                }
            }
            Animate();
        }

        void Animate()
        {
            bool opening=phase==Phase.Opening;
            bool show=phase==Phase.Ready || opening;
            float t=opening?age:0;
            float tension=Mathf.SmoothStep(0,1,t/.79f);
            float pull=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.86f));
            float zoom=tension-.27f*pull;
            float tear=Ease((t-Release)/.46f);
            float spin=Mathf.SmoothStep(0,1,(t-.09f)/.76f);
            float kick=Mathf.Sin(Mathf.Clamp01(hit/.32f)*Mathf.PI);
            float tremor=Mathf.Sin(t*78)*tension*(1-tear)*Mathf.Clamp01((t-.46f)*4);
            float strain=pack ? Mathf.SmoothStep(0,1,(t-.79f)/.29f)*(1-tear) : 0;
            float charge=tension+.48f*kick;
            float peak=Legendary ? Mathf.SmoothStep(0,1,(t-.8f)/.47f) : 0;
            float pulse=peak*(1-tear);
            zoom+=.11f*strain-.32f*pulse;
            sky.SetFloat("_Wave",opening ? Mathf.Clamp01((t-Release)/.57f) : 0);
            sky.SetFloat("_Peak",peak);
            sky.SetFloat("_Charge",charge);
            wrapper.SetFloat("_Charge",charge+.54f*strain);
            strip.SetFloat("_Charge",charge+.54f*strain);
            float bob=Mathf.Sin(clock*2.7f);
            lens.transform.localPosition=new Vector3(zoom*.44f+.06f*tremor,zoom*.64f,-12+zoom*2.6f-tear*.8f);
            lens.transform.localRotation=Quaternion.Euler(zoom*1.6f,-zoom*2,zoom*-5+tear*7);
            sky.SetFloat("_Clock",clock);
            wrapper.SetFloat("_Clock",clock);
            strip.SetFloat("_Clock",clock);
            pouch.gameObject.SetActive(show&&pack);
            chest.gameObject.SetActive(show&&!pack);
            chest.localPosition=new Vector3(.06f*tremor,bob*.105f-.19f*kick-.14f*zoom+.37f*pull+.44f*pulse,0);
            chest.localRotation=Quaternion.Euler(-14+4*kick,-15+Mathf.Sin(clock*1.6f)*8+360*spin,6*kick+2*tremor);
            chest.localScale=.01f*(1-.18f*pull)*new Vector3(1+.1f*kick,1-.16f*kick,1);
            var lid = FixedChest ? hinge : capsuleLid;
            lid.localRotation=Quaternion.Euler(112*Bounce((t-Release)/.43f),0,0);
            pouch.localScale=.01f*new Vector3(1-.065f*tension*(1-tear)-.035f*strain,1+.08f*tension*(1-tear)+.044f*strain,1);
            pouch.localPosition=new Vector3(.055f*tremor,bob*.105f-tear*3.4f-.35f*tension,0);
            pouch.localRotation=Quaternion.Euler(5,Mathf.Sin(clock*2)*14-zoom*11+33*pull,-5+2*bob+tear*14-9*pull);
            seal.anchoredPosition=new Vector2(tear*347+3*tremor+7*strain,231.84f+tear*633+3*tension+5*strain);
            seal.localRotation=Quaternion.Euler(tear*56,0,-tear*52+strain*2.2f);
            heading.transform.localScale=Vector3.one*(1+.11f*kick);
            hint.transform.localScale=Vector3.one*(1+.032f*bob);
            for(int i=0;i<3;i++)
            {
                steps[i].gameObject.SetActive(!pack&&!FixedChest&&phase==Phase.Ready);
                steps[i].color=i<taps?Cream:Navy;
            }
            if(phase==Phase.Reveal)
            {
                float turn= Mathf.SmoothStep(0,1,age/.41f);
                card.gameObject.SetActive(turn>=.5f);
                back.gameObject.SetActive(turn<.5f);
                row.localRotation=Quaternion.Euler(0,turn<.5f?180*turn:180*(turn-1),-13*(1-turn));
                row.localScale=Vector3.one*(.35f+.65f*Bounce(age/.48f));
                row.anchoredPosition=Vector2.down*(1-Ease(age/.45f))*340;
            }
            else
            {
                row.localRotation=Quaternion.identity;
                row.anchoredPosition=Vector2.zero;
                row.localScale=Vector3.one*(phase==Phase.Summary?Bounce(age/.38f):1);
            }
            float rise=Ease((t-Release-.07f)/.48f);
            fan.gameObject.SetActive(rise>0);
            if(rise>0)
            {
                for(int i=0;i<3;i++)
                {
                    int side=i==2?0:i*2-1;
                    Transform piece=fan.GetChild(i);
                    piece.localPosition=new Vector3(side*rise*167, (pack?135:0)+rise*(286-75*Mathf.Abs(side)),0);
                    piece.localRotation=Quaternion.Euler(0,0,-side*rise*27);
                    piece.localScale=Vector3.one*rise;
                }
            }
            float flare=opening?Mathf.SmoothStep(0,1,(t-FlashStart)/.20f):0;
            if(phase==Phase.Reveal&&index==0) flare=1-Ease(age/.31f);
            flash.color=new Color(1,1,1,flare);
            Particles(Mathf.Min(hit,advance));
        }

        void Particles(float since)
        {
            for(int i=0;i<sparks.Length;i++)
            {
                float a=i*2.4f+clock*.12f;
                float u=Mathf.Repeat(i*.618f+clock*.19f,1);
                float radius=260+100*u+40*Mathf.Sin(7*i);
                float size=11*Mathf.Sin(u*Mathf.PI);
                float y=0;
                if(i>=18)
                {
                    float f=Mathf.Clamp01(since/(.55f+.12f*(i%5)));
                    radius=Ease(f)*(360+43*(i%6));
                    size=21*(1-f);
                    y=-320*f*f;
                }
                if(phase==Phase.Opening && i>=18)
                {
                    float inward=Mathf.Clamp01((age-.012f*(i%20))/.72f);
                    radius=600-484*inward;
                    size=18*Mathf.Sin(inward*Mathf.PI);
                    y=0;
                }
                if(Legendary && i>=18)
                {
                    // A second gold shower falls behind the rewards after the first burst.
                    float fall=Mathf.Repeat(i*.618f+clock*.45f,1);
                    float wave=1-Mathf.Clamp01(since/1.2f);
                    radius=300+72*Mathf.Sin(13*i);
                    size=(11+13*wave)*Mathf.Sin(fall*Mathf.PI);
                    y=(.5f-fall)*1180;
                    a=i%2==0?.23f:Mathf.PI-.23f;
                    if(phase==Phase.Opening && age<Release)
                    {
                        a=i*2.4f+age*5;
                        radius=330-104*Mathf.Clamp01(age/Release);
                        y=0;
                    }
                }
                var s=sparks[i];
                s.rectTransform.anchoredPosition=new Vector2(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius*(i<18?.76f:1.3f)+y);
                s.rectTransform.localRotation=Quaternion.Euler(0,0,i*35+clock*155);
                s.rectTransform.localScale=Vector3.one*(size/14);
                s.color=i%3==0?Cream:i%3==1?Color.white:accents[tier];
            }
        }
    }
}
