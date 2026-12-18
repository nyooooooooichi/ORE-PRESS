using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using OrePress.Domain;

namespace OrePress
{
    // Development-only vertical slice: no asset placement is needed to test the first factory loop.
    public sealed class FactoryPreview : MonoBehaviour
    {
        static readonly Color Ink = new Color32(13, 19, 26, 255);
        static readonly Color Frame = new Color32(33, 47, 57, 255);
        static readonly Color Dark = new Color32(20, 30, 38, 255);
        static readonly Color Steel = new Color32(87, 108, 114, 255);
        static readonly Color TextColor = new Color32(235, 244, 234, 255);
        static readonly Color Muted = new Color32(156, 179, 181, 255);
        static readonly Color Gold = new Color32(250, 191, 69, 255);
        static readonly Color Mint = new Color32(81, 217, 166, 255);
        readonly List<Image> ores = new List<Image>();
        readonly List<int> visibleTiers = new List<int>();
        readonly List<RectTransform> beltMarks = new List<RectTransform>();
        readonly Dictionary<int, Sprite> oreSprites = new Dictionary<int, Sprite>();
        FactoryModel model;
        FactorySave save;
        Font font;
        RectTransform root, factory, ram, progress, overlay, tutorial;
        Text cash, stage, stageProgress, rate, count, pickup, status, buyLabel, mergeLabel, speedLabel, shopLabel, evolutionLabel, saveWarning;
        Button buyButton, mergeButton, speedButton, shopButton, evolutionButton;
        float rewardAge = 10, mergeAge = 10;
        bool paused, focused = true, settings;
        Vector2 lastSize;
        Rect lastSafe;
        int lastOreCount = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (SceneManager.GetActiveScene().name != "SampleScene" || FindFirstObjectByType<FactoryPreview>() != null) return;
            var root = new GameObject("ORE PRESS - Development Preview");
            root.AddComponent<FactoryPreview>();
#endif
        }

        void Start()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            save = new FactorySave(Path.Combine(Application.persistentDataPath, "factory-preview-v1"));
            model = new FactoryModel(save.Load());
            if (EventSystem.current == null)
            {
                var ev = new GameObject("ORE PRESS Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                ev.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            Build();
            Refresh();
        }

        void Build()
        {
            var canvasObject = new GameObject("Factory Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var baseRect = canvasObject.GetComponent<RectTransform>();
            var fill = new GameObject("Background", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(baseRect, false);
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one; fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = Ink;
            root = new GameObject("Portrait Content", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(baseRect, false); root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.pivot = new Vector2(.5f, .5f); root.sizeDelta = new Vector2(540, 960);

            Label(root,"ORE PRESS",18,10,365,43,33,TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);
            MakeButton(root,"SETTINGS",404,15,118,35,Frame,()=>ShowSettings(),13);
            Label(root,"CASH",18,65,130,22,16,Muted);
            cash = Label(root,"$0",18,85,290,45,37,Gold,TextAnchor.MiddleLeft,FontStyle.Bold);
            count = Label(root,"",286,75,236,24,15,Muted,TextAnchor.MiddleRight);
            rate = Label(root,"",286,98,236,28,21,Mint,TextAnchor.MiddleRight,FontStyle.Bold);
            Box(root,12,140,516,67,Frame);
            stage = Label(root,"STAGE 1",24,147,230,27,19,TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);
            stageProgress = Label(root,"",260,147,254,27,17,TextColor,TextAnchor.MiddleRight);
            Box(root,24,179,492,17,Ink);
            progress = Box(root,24,179,0,17,Mint);

            factory = Box(root,12,218,516,371,Dark);
            Label(factory,"CRUSHING LINE",14,8,350,30,16,Muted,TextAnchor.MiddleLeft,FontStyle.Bold);
            // Original pixel-inspired steel structure, composed of crisp rectangles.
            Box(factory,25,47,466,285,Frame);
            Box(factory,38,58,440,256,Ink);
            Box(factory,57,68,23,249,Steel); Box(factory,436,68,23,249,Steel);
            Box(factory,45,60,426,45,Steel); Box(factory,45,60,426,7,new Color32(133,152,150,255));
            for (int i=0;i<9;i++) Box(factory,65+i*43,80,18,9,i%2==0?Gold:Ink);
            Box(factory,242,105,32,137,Steel);
            ram = Box(factory,90,105,336,35,new Color32(109,132,138,255));
            Box(ram,0,0,336,6,new Color32(177,195,190,255)); Box(ram,0,29,336,6,Gold);
            Box(factory,79,285,358,15,Steel);
            Box(factory,64,300,388,27,Ink);
            Box(factory,64,300,388,6,Steel); Box(factory,64,321,388,6,Steel);
            for (int i=0;i<14;i++) beltMarks.Add(Box(factory,69+i*27,308,11,10,Steel));
            for (int i=0;i<4;i++) { Box(factory,36,121+i*46,8,8,Gold); Box(factory,472,121+i*46,8,8,Gold); }
            pickup = Label(factory,"",70,40,376,42,29,Mint,TextAnchor.MiddleCenter,FontStyle.Bold);
            status = Label(factory,"",22,332,472,29,16,Muted,TextAnchor.MiddleCenter);
            // The sprites are inserted above the machine base but beneath the reward text.
            for (int i=0;i<FactoryBalance.MaxOre;i++)
            {
                var image = Box(factory,100,180,40,40,Color.white).GetComponent<Image>();
                image.raycastTarget = false; image.preserveAspect = true; image.gameObject.SetActive(false);
                image.transform.SetSiblingIndex(pickup.transform.GetSiblingIndex());
                ores.Add(image);
            }
            Label(root,"UPGRADES",18,598,340,27,18,TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);
            buyButton = UpgradeRow(root,"ADD ORE", "Increase output", 635,()=>{if(model.Buy()){Persist();Refresh();}});
            buyLabel = (Text)buyButton.GetComponentInChildren<Text>();
            mergeButton = UpgradeRow(root,"MERGE ORE","Combine two matching ores",712,()=>{if(model.Merge()){mergeAge=0;Persist();Refresh();}});
            mergeLabel = (Text)mergeButton.GetComponentInChildren<Text>();
            speedButton = UpgradeRow(root,"PRESS SPEED","Shorten each press cycle",789,()=>{if(model.UpgradeSpeed()){Persist();Refresh();}});
            speedLabel = (Text)speedButton.GetComponentInChildren<Text>();
            saveWarning = Label(root,"",18,866,505,20,13,Gold);
            shopButton=MakeButton(root,"SHOP",12,898,162,50,Frame,()=>ShowPreviewNotice("SHOP"));
            shopLabel=shopButton.GetComponentInChildren<Text>();
            MakeButton(root,"HOME",189,895,162,56,Mint,()=>{},19,Ink);
            evolutionButton=MakeButton(root,"EVOLUTION",366,898,162,50,Frame,()=>ShowPreviewNotice("EVOLUTION"));
            evolutionLabel=evolutionButton.GetComponentInChildren<Text>();
            if (!model.State.started) ShowTutorial();
            Fit();
        }

        Button UpgradeRow(RectTransform value,string title,string subtitle,int y,Action command)
        {
            var panel = Box(value,12,y,516,69,Frame);
            Label(panel,title,14,7,284,30,19,TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);
            Label(panel,subtitle,14,35,284,24,14,Muted);
            return MakeButton(panel,"",312,9,190,51,Mint,command,19,Ink);
        }

        static RectTransform Box(RectTransform parent,float x,float y,float w,float h,Color color)
        {
            var go = new GameObject("Panel",typeof(RectTransform),typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.anchorMin=rect.anchorMax=new Vector2(0,1); rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y); rect.sizeDelta=new Vector2(w,h);
            var image=go.GetComponent<Image>(); image.color=color; image.raycastTarget=false;
            return rect;
        }
        Text Label(RectTransform parent,string content,float x,float y,float w,float h,int size,Color color,
            TextAnchor anchor=TextAnchor.MiddleLeft,FontStyle style=FontStyle.Normal)
        {
            var go=new GameObject("Text",typeof(RectTransform),typeof(Text));
            var rect=go.GetComponent<RectTransform>(); rect.SetParent(parent,false); rect.anchorMin=rect.anchorMax=new Vector2(0,1);
            rect.pivot=new Vector2(0,1); rect.anchoredPosition=new Vector2(x,-y); rect.sizeDelta=new Vector2(w,h);
            var t=go.GetComponent<Text>(); t.text=content;t.font=font;t.fontSize=size;t.color=color;t.alignment=anchor;t.fontStyle=style;
            t.raycastTarget=false; t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Truncate;
            return t;
        }
        Button MakeButton(RectTransform parent,string title,float x,float y,float w,float h,Color color,Action action,int size=18,Color? textColor=null)
        {
            var rect=Box(parent,x,y,w,h,color); var image=rect.GetComponent<Image>(); image.raycastTarget=true;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors; colors.normalColor=Color.white;colors.highlightedColor=new Color(.92f,.96f,.96f,1);
            colors.pressedColor=new Color(.7f,.8f,.78f,1);colors.disabledColor=new Color(.37f,.45f,.48f,1);
            button.colors=colors; button.onClick.AddListener(()=>action());
            Label(rect,title,3,1,w-6,h-2,size,textColor??TextColor,TextAnchor.MiddleCenter,FontStyle.Bold);
            return button;
        }
        void Fit()
        {
            if (root==null) return;
            var safe=Screen.safeArea; var size=new Vector2(Screen.width,Screen.height);
            if (size==lastSize && safe==lastSafe) return;
            lastSize=size; lastSafe=safe;
            float scale=Mathf.Min(safe.width/540f,safe.height/960f);
            root.localScale=new Vector3(scale,scale,1);
            root.anchoredPosition=safe.center-size/2f;
        }
        void Refresh()
        {
            var s=model.State;
            cash.text="$"+FactoryBalance.Format(s.cash);
            stage.text=s.stageOneCleared?"STAGE 1 CLEAR":"STAGE 1";
            stageProgress.text="$"+FactoryBalance.Format(Math.Min(s.stageIncome,FactoryBalance.Target(1)))+" / $15K";
            progress.sizeDelta=new Vector2(492*Mathf.Clamp01((float)s.stageIncome/FactoryBalance.Target(1)),17);
            count.text="ORE "+FactoryBalance.Format(model.OreCount)+" / "+FactoryBalance.MaxOre;
            rate.text="$"+FactoryBalance.Format(model.PressValue)+" / PRESS";
            buyLabel.text=model.OreCount>=FactoryBalance.MaxOre?"MAX":"$"+FactoryBalance.Format(model.BuyPrice);
            mergeLabel.text=model.MergeTier<0?"NEED 2":"$"+FactoryBalance.Format(model.MergePrice);
            speedLabel.text=s.speed>=FactoryBalance.MaxSpeed?"MAX":"$"+FactoryBalance.Format(model.SpeedPrice);
            buyButton.interactable=model.CanBuy;mergeButton.interactable=model.CanMerge;speedButton.interactable=model.CanSpeed;
            shopButton.interactable=evolutionButton.interactable=s.stageOneCleared;
            shopLabel.text=s.stageOneCleared?"SHOP":"SHOP (LOCKED)";
            evolutionLabel.text=s.stageOneCleared?"EVOLUTION":"EVOLVE (LOCKED)";
            RebuildOreDisplay();
        }
        void RebuildOreDisplay()
        {
            visibleTiers.Clear();
            for(int i=0;i<model.State.ores.Length;i++) for(int j=0;j<model.State.ores[i];j++) visibleTiers.Add(i);
            lastOreCount=visibleTiers.Count;
            for(int i=0;i<ores.Count;i++)
            {
                bool visible=i<visibleTiers.Count;ores[i].gameObject.SetActive(visible);
                if(visible) ores[i].sprite=OreSprite(visibleTiers[i]);
            }
        }
        Sprite OreSprite(int tier)
        {
            if (oreSprites.TryGetValue(tier,out var sprite)) return sprite;
            Color32[] colors={new Color32(190,115,82,255),new Color32(154,172,181,255),new Color32(216,182,65,255),
                new Color32(65,199,150,255),new Color32(62,159,220,255),new Color32(156,97,225,255),
                new Color32(223,105,139,255),new Color32(92,226,224,255),new Color32(234,223,143,255),new Color32(238,240,239,255)};
            var baseColor=(Color)colors[tier];
            string[] shape={"....####....","...######...","..########..",".##########.","############","############","############",".##########.","..########..","...######...","....####....",".....##....."};
            var tex=new Texture2D(12,12,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<12;y++)for(int x=0;x<12;x++)
            {
                Color c=Color.clear;
                if(shape[y][x]=='#')
                {
                    bool outline=x==0||x==11||y==0||y==11||shape[y][x-1]==' '||shape[y][x-1]=='.'||shape[y][x+1]=='.'||shape[y-1][x]=='.'||shape[y+1][x]=='.';
                    c=outline?baseColor*.4f:(x+y<9?Color.Lerp(baseColor,Color.white,.33f):(x>7||y>7?Color.Lerp(baseColor,Ink,.25f):baseColor));c.a=1;
                }
                tex.SetPixel(x,11-y,c);
            }
            tex.Apply(); sprite=Sprite.Create(tex,new Rect(0,0,12,12),new Vector2(.5f,.5f),12);
            oreSprites[tier]=sprite;return sprite;
        }

        void Update()
        {
            if(model==null)return; Fit();
            if(paused||!focused||settings||!model.State.started)return;
            float dt=Mathf.Min(.25f,Time.unscaledDeltaTime);float previous=(float)model.CycleProgress;
            long earned=model.Advance(dt);
            if(earned>0||(float)model.CycleProgress<previous)
            {
                if(earned>0){pickup.text="+$"+FactoryBalance.Format(earned);rewardAge=0;}
                Persist();Refresh();
            }
            rewardAge+=dt;mergeAge+=dt;Animate();
        }
        void Animate()
        {
            float p=(float)model.CycleProgress;
            float press=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,1f,p));
            ram.anchoredPosition=new Vector2(90,-Mathf.Lerp(105,239,press));
            float falling=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.42f,p));
            int columns=Mathf.Max(1,Mathf.Min(10,lastOreCount));
            float spriteSize=Mathf.Min(44,324f/columns-4);
            for(int i=0;i<lastOreCount;i++)
            {
                int row=i/columns,col=i%columns;float x=258-(columns*spriteSize+(columns-1)*4)/2f+col*(spriteSize+4);
                float y=Mathf.Lerp(169-row*(spriteSize*.58f),284-spriteSize-row*(spriteSize*.55f),falling);
                var r=ores[i].rectTransform;r.anchoredPosition=new Vector2(x,-y);
                r.sizeDelta=new Vector2(spriteSize,spriteSize);r.localScale=Vector3.one*(mergeAge<.32f?1f+.10f*Mathf.Sin(mergeAge/.32f*Mathf.PI):1);
            }
            for(int i=0;i<beltMarks.Count;i++)beltMarks[i].anchoredPosition=new Vector2(69+(i*27+p*27)%378,-308);
            pickup.color=new Color(Mint.r,Mint.g,Mint.b,Mathf.Clamp01(1-rewardAge/0.8f));
            pickup.rectTransform.anchoredPosition=new Vector2(70,-(40-rewardAge*8));
            status.text=mergeAge<1?"ORE MERGED!":model.State.stageOneCleared?"STAGE 1 COMPLETE • NEXT STAGE IN DEVELOPMENT":"AUTOMATIC PRODUCTION";
        }

        void Persist()
        {
            if(save==null||model==null)return;
            bool ok=save.Save(model.State);
            if(saveWarning!=null)saveWarning.text=ok?"":"SAVE FAILED • CHECK DEVICE STORAGE";
        }
        RectTransform Popup(string title)
        {
            settings=true;
            overlay=Box(root,0,0,540,960,new Color(0,0,0,.88f));
            overlay.GetComponent<Image>().raycastTarget=true;
            var panel=Box(overlay,35,178,470,594,Frame);
            Label(panel,title,20,20,430,45,29,Gold,TextAnchor.MiddleCenter,FontStyle.Bold);
            return panel;
        }
        void ClosePopup()
        {
            if(overlay!=null){Destroy(overlay.gameObject);overlay=null;}
            settings=false;
        }
        void ShowTutorial()
        {
            tutorial=Popup("WELCOME TO ORE PRESS");
            Label(tutorial,"Start your crushing line with one free ore. Every press earns cash. Buy more ore, merge matching ores and speed up your machine.",25,95,420,220,22,TextColor,TextAnchor.MiddleCenter);
            MakeButton(tutorial,"CLAIM FREE ORE",25,354,420,70,Mint,()=>{if(model.Start()){Persist();Refresh();} ClosePopup();},22,Ink);
        }
        void ShowSettings()
        {
            if(settings)return;var panel=Popup("SETTINGS");
            Button soundButton=null,vibrationButton=null;
            soundButton=MakeButton(panel,model.State.sound?"SOUND: ON":"SOUND: OFF",24,90,422,52,Dark,()=>{
                model.State.sound=!model.State.sound;soundButton.GetComponentInChildren<Text>().text=model.State.sound?"SOUND: ON":"SOUND: OFF";Persist();});
            vibrationButton=MakeButton(panel,model.State.vibration?"VIBRATION: ON":"VIBRATION: OFF",24,153,422,52,Dark,()=>{
                model.State.vibration=!model.State.vibration;vibrationButton.GetComponentInChildren<Text>().text=model.State.vibration?"VIBRATION: ON":"VIBRATION: OFF";Persist();});
            var note=Label(panel,"",20,417,430,55,16,Muted,TextAnchor.MiddleCenter);
            MakeButton(panel,"SUPPORT",24,216,422,52,Dark,()=>note.text="Support is not configured in this development build.");
            MakeButton(panel,"PRIVACY POLICY",24,279,422,52,Dark,()=>note.text="Privacy policy: available before release.");
            MakeButton(panel,"RESTORE PURCHASES",24,342,422,52,Dark,()=>note.text="Store purchases are not enabled in this build.");
            MakeButton(panel,"RESUME",24,493,422,65,Mint,ClosePopup,21,Ink);
        }
        void ShowPreviewNotice(string title)
        {
            if(settings)return;var panel=Popup(title);
            Label(panel,"Unlocked! This screen is in development.",27,112,416,150,24,TextColor,TextAnchor.MiddleCenter);
            Label(panel,"PICKAXE: "+FactoryBalance.Format(model.State.pickaxe)+"    KEY: "+FactoryBalance.Format(model.State.keys),24,288,422,65,20,Gold,TextAnchor.MiddleCenter);
            MakeButton(panel,"HOME",24,493,422,65,Mint,ClosePopup,21,Ink);
        }

        void OnApplicationPause(bool value) { paused=value;if(value)Persist(); }
        void OnApplicationFocus(bool value) { focused=value;if(!value)Persist(); }
        void OnApplicationQuit() { Persist(); }
        void OnDestroy()
        {
            foreach(var s in oreSprites.Values) { if(s!=null){var t=s.texture;Destroy(s);Destroy(t);} }
        }
    }
}
