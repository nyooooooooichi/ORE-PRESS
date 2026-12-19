using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using OrePress.Domain;
using OrePress.Physics;
using OrePress.Presentation;

namespace OrePress
{
    // Development preview. The same state and balance are shared across portrait and wide layouts.
    public sealed class FactoryPreview : MonoBehaviour
    {
        static readonly Color Ink = new Color32(12,18,27,255);
        static readonly Color Dark = new Color32(44,64,78,255);
        static readonly Color Panel = new Color32(70,103,116,255);
        static readonly Color Edge = new Color32(80,111,121,255);
        static readonly Color TextColor = new Color32(237,244,240,255);
        static readonly Color Muted = new Color32(159,181,195,255);
        static readonly Color Gold = new Color32(250,192,74,255);
        static readonly Color Mint = new Color32(99,224,182,255);
        static readonly Color RewardGreen = new Color32(117,250,130,255);
        static readonly Color Steel = new Color32(119,151,163,255);
        readonly List<Image> ores = new List<Image>();
        readonly List<RectTransform> oreFrames = new List<RectTransform>();
        readonly List<Image> seams = new List<Image>(FactoryPhysics.Capacity);
        const int MergeFxCapacity=10,MergeRayCount=8;
        int previousGhostCount,previousMergeGlintCount;
        sealed class MergeFx
        {
            public FactoryPhysics.MergeVisualData Data;
            public float Age;
            public bool Revealed;
        }
        readonly List<MergeFx> mergeEffects = new List<MergeFx>(MergeFxCapacity);
        readonly List<Image> mergeGhosts = new List<Image>(MergeFxCapacity*2);
        readonly List<Image> sparks = new List<Image>();
        readonly List<Image> mergeGlints = new List<Image>(MergeFxCapacity*MergeRayCount);
        readonly List<Text> rewardLabels = new List<Text>(FactoryPhysics.Capacity);
        readonly List<RectTransform> rewardLeaders = new List<RectTransform>(FactoryPhysics.Capacity);
        readonly List<PressFeedback.OreCredit> rewardOrder = new List<PressFeedback.OreCredit>(FactoryPhysics.Capacity);
        readonly List<Rect> rewardRects = new List<Rect>(FactoryPhysics.Capacity);
        readonly List<Vector2> rewardAnchors = new List<Vector2>(FactoryPhysics.Capacity);
        int laidOutStroke=-1;
        const float RewardLife=.37f,RewardHeight=26f;
        readonly List<PressVisuals.OrePose> poses = new List<PressVisuals.OrePose>(FactoryPhysics.Capacity);
        readonly List<ImpactGrain> grains = new List<ImpactGrain>(FactoryPhysics.Capacity*2);
        const float GrainLife=.145f;
        struct ImpactGrain
        {
            public Vector2 Origin,Velocity;
            public Color Tint;
            public float Size;
        }
        FactoryModel model;
        FactorySave save;
        FactoryArt art;
        FactoryPhysics line;
        AudioSource audioSource;
        PressFeedback feedback;
        RectTransform buyPulse;
        RectTransform buyMeter;
        Image mergeResult,ramImage;
        Text mergeBenefit,speedGrade,buyPrice;
        bool customFont;
        float clearAge=10,upgradeAge=10,mergeSoundRemaining;
        bool inletBusy;
        string lastUpgrade="";
        bool buyPressed;
        bool incomeDirty,savePending;
        float incomeSaveAge;
        Font font;
        Texture2D roundedTexture;
        Sprite roundedSprite;
        RectTransform canvasRoot, root, factory, machine, ram, shaft, shaftHighlight, progress, overlay;
        Text cash, stage, stageProgress, status, buyLabel, mergeLabel, speedLabel, shopLabel, evolutionLabel, saveWarning;
        Button buyButton, mergeButton, speedButton, shopButton, evolutionButton;
        float rewardAge=10, rootWidth, rootHeight, popupWidth;
        float frameX,frameY,frameScaleX,frameScaleY,progressWidth,factoryHeight;
        bool paused,focused=true,settings,loading=true;
        FactoryLoadingView loadingView;
        Vector2 lastSize;
        Rect lastSafe;
        string modal = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (SceneManager.GetActiveScene().name != "SampleScene" || FindFirstObjectByType<FactoryPreview>() != null) return;
            new GameObject("ORE PRESS - Development Preview").AddComponent<FactoryPreview>();
#endif
        }
        IEnumerator Start()
        {
            if(Application.isMobilePlatform)Screen.orientation=ScreenOrientation.Portrait;
            font=Resources.Load<Font>("OrePressArt/forge_pixel");customFont=font!=null;
            if(!customFont)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(EventSystem.current==null)
            {
                var ev=new GameObject("ORE PRESS Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
                ev.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            loadingView=new FactoryLoadingView(transform,font);
            loadingView.SetProgress(.12f);
            yield return null;
            // Detect the platform's offline state. A production internet-service
            // probe is still TBD; reachability is not proof of end-to-end connectivity.
            yield return WaitForReachability();
            CreateRoundedSurface();
            save=new FactorySave(Path.Combine(Application.persistentDataPath,"factory-preview-v1"));
            model=new FactoryModel(save.Load());
            loadingView.SetProgress(.36f);
            yield return null;
            art=new FactoryArt();
            line=new FactoryPhysics();
            line.RestoreInventory(model.State.ores);
            line.Crushed+=OnOreCrushed;
            audioSource=gameObject.AddComponent<AudioSource>();
            feedback=new PressFeedback(audioSource);
            loadingView.SetProgress(.72f);
            yield return null;
            var canvasObject=new GameObject("Factory Canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=20;
            canvasRoot=canvasObject.GetComponent<RectTransform>();
            var backdrop=new GameObject("Screen Background",typeof(RectTransform),typeof(Image));
            backdrop.transform.SetParent(canvasRoot,false);
            var rect=backdrop.GetComponent<RectTransform>();
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var background=backdrop.GetComponent<Image>();background.sprite=art.Get("forgeBackdrop");
            background.color=Color.white;background.raycastTarget=false;
            Fit();
            while(root==null){yield return null;Fit();}
            // The UI and inventory are now fully initialized, but production and
            // interaction stay blocked until the actual completed bar is displayed.
            loadingView.SetProgress(1f);
            while(!loadingView.Filled)yield return null;
            yield return null;
            yield return WaitForReachability();
            Fit();
            loadingView.Dispose();loadingView=null;loading=false;
        }

        IEnumerator WaitForReachability()
        {
            while(Application.internetReachability==NetworkReachability.NotReachable)
            {
                loadingView.ShowOffline();
                yield return new WaitUntil(()=>loadingView.RetryRequested);
                loadingView.ResumeLoading();
                yield return null;
            }
        }

        void Fit()
        {
            if(canvasRoot==null)return;
            Rect safe=Screen.safeArea;Vector2 size=new Vector2(Screen.width,Screen.height);
            if(safe.width<1||safe.height<1)return;
            if(root!=null&&size==lastSize&&safe==lastSafe)return;
            lastSize=size;lastSafe=safe;
            bool wide=safe.width/safe.height>=1.12f;
            // Use all usable pixels, not a narrow fixed aspect frame. Keep portrait mobile and
            // a separate responsive wide preview (e.g. the Unity Editor's Free Aspect view).
            float scale=wide?Mathf.Min(safe.width/960f,safe.height/620f):Mathf.Min(safe.width/540f,safe.height/840f);
            rootWidth=safe.width/scale;rootHeight=safe.height/scale;
            string oldModal=modal;
            if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
            overlay=null;settings=false;modal="";
            ores.Clear();oreFrames.Clear();seams.Clear();sparks.Clear();mergeGlints.Clear();mergeGhosts.Clear();previousGhostCount=previousMergeGlintCount=0;
            rewardLabels.Clear();rewardLeaders.Clear();laidOutStroke=-1;
            root=new GameObject("Responsive Content",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvasRoot,false);root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);
            root.pivot=new Vector2(.5f,.5f);root.sizeDelta=new Vector2(rootWidth,rootHeight);
            root.localScale=new Vector3(scale,scale,1);root.anchoredPosition=safe.center-size/2f;
            BuildLayout();
            Refresh();
            RenderPhysics();
            if(oldModal=="SETTINGS")ShowSettings();
            else if(oldModal=="SHOP"||oldModal=="EVOLUTION")ShowPreviewNotice(oldModal);
        }

        void BuildLayout()
        {
            var layout=new CompactFactoryLayout(rootWidth,rootHeight);
            float w=layout.Width,m=CompactFactoryLayout.Margin,g=CompactFactoryLayout.Gap;
            BuildHeader(w);
            // A single portrait/landscape arrangement: compact bars frame a full-width
            // working room. No always-visible statistics panel inside the play area.
            BuildFactory(m,layout.FactoryY,layout.FactoryWidth,layout.FactoryHeight);
            buyButton=MakeButton(root,"ADD ORE",m,layout.AddY,layout.FactoryWidth,
                CompactFactoryLayout.AddHeight,Gold,AddOre,23,Ink);
            InstallBuyPulse(buyButton);
            buyLabel=buyButton.GetComponentInChildren<Text>();
            buyLabel.rectTransform.anchoredPosition=new Vector2(68,-2);
            float priceWidth=Mathf.Min(164,layout.FactoryWidth*.34f);
            buyLabel.rectTransform.sizeDelta=new Vector2(layout.FactoryWidth-priceWidth-83,CompactFactoryLayout.AddHeight-4);
            buyLabel.alignment=TextAnchor.MiddleLeft;
            buyLabel.resizeTextForBestFit=true;buyLabel.resizeTextMinSize=16;buyLabel.resizeTextMaxSize=23;
            Art(buyPulse,"ore0",17,7,42,42);
            var plus=Label(buyPulse,"+",44,27,24,24,21,TextColor,TextAnchor.MiddleCenter,FontStyle.Bold);
            OutlineText(plus,1.3f);
            var cost=RoundedBox(buyPulse,layout.FactoryWidth-priceWidth-8,7,priceWidth,42,Dark);
            buyPrice=Label(cost,"FREE",5,1,priceWidth-10,40,24,Gold,TextAnchor.MiddleCenter,FontStyle.Bold);
            buyPrice.resizeTextForBestFit=true;buyPrice.resizeTextMinSize=15;buyPrice.resizeTextMaxSize=24;
            OutlineText(buyPrice,1);
            // A thin fill on the existing button teaches the cost of the next ore.
            buyMeter=Box(buyPulse,10,CompactFactoryLayout.AddHeight-5,0,3,Mint);
            mergeButton=MakeButton(root,"MERGE",m,layout.UpgradeY,layout.UpgradeWidth,
                CompactFactoryLayout.UpgradeHeight,Panel,MergeOre,16,TextColor);
            speedButton=MakeButton(root,"PRESS SPEED",m+layout.UpgradeWidth+g,layout.UpgradeY,
                layout.UpgradeWidth,CompactFactoryLayout.UpgradeHeight,Panel,
                UpgradeSpeed,16,TextColor);
            buyLabel=buyButton.GetComponentInChildren<Text>();
            mergeLabel=mergeButton.GetComponentInChildren<Text>();
            speedLabel=speedButton.GetComponentInChildren<Text>();
            var mergeRect=mergeButton.GetComponent<RectTransform>();
            var speedRect=speedButton.GetComponent<RectTransform>();
            mergeResult=Art(mergeRect,"merge",7,5,32,32);
            Art(speedRect,"speed",7,5,32,32);
            // Put the choice and its benefit in the same hit target.
            foreach(var label in new[]{mergeLabel,speedLabel})
            {
                label.rectTransform.anchoredPosition=new Vector2(43,-1);
                label.rectTransform.sizeDelta=new Vector2(layout.UpgradeWidth-48,21);
                label.alignment=TextAnchor.MiddleLeft;
                label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=16;OutlineText(label,1);
            }
            mergeBenefit=Label(mergeRect,"",43,21,layout.UpgradeWidth-48,19,13,Mint);
            speedGrade=Label(speedRect,"",43,21,layout.UpgradeWidth-48,19,13,TextColor);
            foreach(var detail in new[]{mergeBenefit,speedGrade}){detail.resizeTextForBestFit=true;detail.resizeTextMinSize=10;detail.resizeTextMaxSize=13;}
            float navW=layout.NavWidth,navY=layout.NavY,navH=CompactFactoryLayout.NavHeight;
            shopButton=NavButton("shop","SHOP",m,navY,navW,navH,false,()=>ShowPreviewNotice("SHOP"));
            shopLabel=shopButton.GetComponentInChildren<Text>();
            NavButton("home","HOME",m+navW+g,navY,navW,navH,true,null);
            evolutionButton=NavButton("evolution","EVOLUTION",m+2*(navW+g),navY,navW,navH,false,()=>ShowPreviewNotice("EVOLUTION"));
            evolutionLabel=evolutionButton.GetComponentInChildren<Text>();
            saveWarning=Label(root,"",m,rootHeight-10,w-2*m,10,10,Gold);
        }

        void BuildHeader(float w)
        {
            float margin=CompactFactoryLayout.Margin;
            var top=RoundedBox(root,margin,6,w-2*margin,56,Dark);
            float inner=w-2*margin,gearW=46,available=inner-gearW-12;
            float moneyW=available*.43f,goalW=available-moneyW;
            Label(top,"CASH",9,4,moneyW-13,15,13,Muted,TextAnchor.MiddleLeft,FontStyle.Bold);
            cash=Label(top,"$0",9,19,moneyW-13,32,28,Gold,TextAnchor.MiddleLeft,FontStyle.Bold);
            cash.resizeTextForBestFit=true;cash.resizeTextMinSize=16;cash.resizeTextMaxSize=28;OutlineText(cash,1.4f);
            Box(top,moneyW,12,1,32,new Color(Edge.r,Edge.g,Edge.b,.6f));
            float gx=moneyW+10;
            stage=Label(top,"STAGE 1",gx,4,goalW-14,19,17,Gold,TextAnchor.MiddleLeft,FontStyle.Bold);
            stage.resizeTextForBestFit=true;stage.resizeTextMinSize=11;stage.resizeTextMaxSize=17;OutlineText(stage,1);
            stageProgress=Label(top,"$0 / $15K",gx,22,goalW-14,17,14,TextColor,TextAnchor.MiddleLeft);
            stageProgress.resizeTextForBestFit=true;stageProgress.resizeTextMinSize=10;stageProgress.resizeTextMaxSize=14;
            progressWidth=goalW-16;
            Box(top,gx,41,progressWidth,9,Ink);
            progress=Box(top,gx+1,42,0,7,Mint);
            var gear=MakeButton(top,"",inner-gearW,6,42,44,Panel,ShowSettings);
            Art(gear.GetComponent<RectTransform>(),"gear",6,7,30,30);
        }

        void BuildFactory(float x,float y,float w,float h)
        {
            factoryHeight=h;
            factory=Box(root,x,y,w,h,Color.clear);
            // Seamless factory wall behind the machine instead of a separate inset card.
            // Keep visual feedback within the same working viewport.
            factory.gameObject.AddComponent<RectMask2D>();
            // Move only the machinery on impact; HUD, buttons and hit areas never shake.
            machine=new GameObject("Working chamber",typeof(RectTransform)).GetComponent<RectTransform>();
            machine.SetParent(factory,false);machine.anchorMin=machine.anchorMax=new Vector2(0,1);
            machine.pivot=new Vector2(0,1);machine.anchoredPosition=Vector2.zero;machine.sizeDelta=new Vector2(w,h);
            float room=FactoryPhysics.RoomWidth,frameHeight=FactoryPhysics.FrameHeight;
            float fy=Mathf.Min((w-26)/room,(h-52)/frameHeight),fx=fy;
            frameScaleX=fx;frameScaleY=fy;
            frameX=(w-room*fx)/2;
            frameY=Mathf.Max(10,Mathf.Min((h-frameHeight*fy)*.5f,h-frameHeight*fy-36));
            float center=w/2;
            Art(machine,"crown",frameX,frameY,room*fx,42*fy);
            float supportHeight=FactoryPhysics.FloorY+15-42;
            Art(machine,"supportLeft",frameX-2*fx,frameY+42*fy,10*fx,supportHeight*fy);
            Art(machine,"supportRight",frameX+295*fx,frameY+42*fy,10*fx,supportHeight*fy);
            // Use the exact same endpoints as the colliders, with a taller working
            // chamber and deeper ram. The short conveyor keeps its proven length.
            DrawSurface(FactoryPhysics.FeedStart,FactoryPhysics.FeedEnd,9,true);
            DrawSurface(FactoryPhysics.GuideStart,FactoryPhysics.GuideEnd,5,false);
            DrawSurface(FactoryPhysics.ReceiverStart,FactoryPhysics.ReceiverEnd,8,false);
            float bedWidth=FactoryPhysics.ReceiverEnd.x-FactoryPhysics.ReceiverStart.x;
            float bedX=frameX+FactoryPhysics.ReceiverStart.x*fx;
            Box(machine,bedX,frameY+(FactoryPhysics.FloorY+1)*fy,bedWidth*fx,2*fy,Gold);
            DrawWall(FactoryPhysics.LeftWallStart,FactoryPhysics.LeftWallEnd,4,Edge);
            DrawWall(FactoryPhysics.RightWallStart,FactoryPhysics.RightWallEnd,4,Edge);
            // Horizontal surface colliders extend down from their specified edge.
            Box(machine,frameX+FactoryPhysics.GuardStart.x*fx,frameY+FactoryPhysics.GuardStart.y*fy,
                (FactoryPhysics.GuardEnd.x-FactoryPhysics.GuardStart.x)*fx,4*fy,Edge);
            DrawWall(FactoryPhysics.ShieldStart,FactoryPhysics.ShieldEnd,4,Steel);
            Art(machine,"forgeBed",bedX,frameY+(FactoryPhysics.FloorY+8)*fy,bedWidth*fx,10*fy);
            shaft=Box(machine,frameX+(FactoryPhysics.PressCenterX-FactoryPhysics.ShaftWidth*.5f)*fx,
                frameY+FactoryPhysics.ShaftTopY*fy,FactoryPhysics.ShaftWidth*fx,12*fy,Steel);
            shaftHighlight=Box(shaft,3*fx,0,5*fx,12*fy,new Color32(192,212,207,255));
            for(int i=0;i<FactoryPhysics.Capacity;i++)
            {
                float size=FactoryPhysics.OreDiameter*fx;
                var parent=new GameObject("Physical ore visual",typeof(RectTransform)).GetComponent<RectTransform>();
                parent.SetParent(machine,false);parent.anchorMin=parent.anchorMax=new Vector2(0,1);
                parent.pivot=new Vector2(.5f,.5f);parent.sizeDelta=new Vector2(size,size);
                var orb=Art(parent,"ore0",0,0,size,size);
                orb.rectTransform.anchorMin=orb.rectTransform.anchorMax=new Vector2(.5f,.5f);
                orb.rectTransform.pivot=new Vector2(.5f,.5f);orb.rectTransform.anchoredPosition=Vector2.zero;
                var seam=Box(parent,0,0,size*.82f,size*.18f,Gold).GetComponent<Image>();
                var edge=seam.rectTransform;
                edge.anchorMin=edge.anchorMax=new Vector2(.5f,.5f);
                edge.pivot=new Vector2(.5f,.5f);
                edge.anchoredPosition=new Vector2(0,-size*.31f);
                seam.gameObject.SetActive(false);
                seams.Add(seam);
                parent.gameObject.SetActive(false);oreFrames.Add(parent);ores.Add(orb);
            }
            // Decorative merge inputs have no collider or reward. Draw behind the ram.
            for(int i=0;i<MergeFxCapacity*2;i++)
            {
                var ghost=Art(machine,"ore0",0,0,FactoryPhysics.OreDiameter*fx,FactoryPhysics.OreDiameter*fy);
                ghost.rectTransform.pivot=new Vector2(.5f,.5f);
                ghost.gameObject.SetActive(false);mergeGhosts.Add(ghost);
            }
            ram=Art(machine,"forgeRam",frameX+FactoryPhysics.PressLeft*fx,
                frameY+(FactoryPhysics.PressHomeY-FactoryPhysics.PressHeight/2)*fy,
                FactoryPhysics.PressWidth*fx,FactoryPhysics.PressHeight*fy).rectTransform;
            ramImage=ram.GetComponent<Image>();
            for(int i=0;i<FactoryPhysics.Capacity*2;i++)
            {
                var grain=Box(machine,center,frameY+(FactoryPhysics.FloorY-14)*fy,2*fy,2*fy,Gold).GetComponent<Image>();
                grain.rectTransform.pivot=new Vector2(.5f,.5f);
                grain.gameObject.SetActive(false);sparks.Add(grain);
            }
            for(int i=0;i<MergeFxCapacity*MergeRayCount;i++)
            {
                var glint=Box(machine,center,0,3*fx,3*fy,Gold).GetComponent<Image>();
                glint.rectTransform.pivot=new Vector2(.5f,.5f);
                glint.gameObject.SetActive(false);mergeGlints.Add(glint);
            }
            // Preallocate one local label per possible owned body. Leaders sit
            // behind ALL labels and only appear if a crowded label was displaced.
            for(int i=0;i<FactoryPhysics.Capacity;i++)
            {
                var leader=Box(factory,0,0,0,1.3f,RewardGreen);
                leader.pivot=new Vector2(0,.5f);leader.gameObject.SetActive(false);
                rewardLeaders.Add(leader);
            }
            for(int i=0;i<FactoryPhysics.Capacity;i++)
            {
                var label=Label(factory,"",0,0,60,RewardHeight,21,RewardGreen,
                    TextAnchor.MiddleCenter,FontStyle.Bold);
                label.horizontalOverflow=HorizontalWrapMode.Overflow;
                var outline=label.gameObject.AddComponent<Outline>();
                outline.effectColor=new Color(0,0,0,.97f);outline.effectDistance=new Vector2(1.7f,-1.7f);
                label.gameObject.SetActive(false);rewardLabels.Add(label);
            }
            // Only brief feedback/error text; no permanent rate/ore/status banner.
            status=Label(factory,"",10,h-32,w-20,26,17,TextColor,TextAnchor.MiddleCenter,FontStyle.Bold);
            status.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-1);
        }

        void DrawWall(Vector2 a,Vector2 b,float thickness,Color tint)
        {
            Art(machine,"forgeWall",frameX+(a.x-thickness*.5f)*frameScaleX,frameY+a.y*frameScaleY,
                thickness*frameScaleX,(b.y-a.y)*frameScaleY);
        }
        void DrawSurface(Vector2 a,Vector2 b,float thickness,bool belt)
        {
            Vector2 delta=(b-a)*frameScaleX;
            float x=frameX+a.x*frameScaleX,y=frameY+a.y*frameScaleY;
            RectTransform t=belt?Art(machine,"belt",x,y,delta.magnitude,thickness*frameScaleY).rectTransform:
                Art(machine,"forgeRail",x,y,delta.magnitude,thickness*frameScaleY).rectTransform;
            t.pivot=new Vector2(0,1);
            t.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }

        Button NavButton(string icon,string title,float x,float y,float w,float h,bool selected,Action action)
        {
            var rect=RoundedBox(root,x,y,w,h,selected?new Color32(177,116,39,255):Panel);
            if(selected)Box(rect,12,4,w-24,2,Gold);
            Art(rect,icon,9,(h-29)*.5f,29,29);
            var navText=Label(rect,title,42,0,w-48,h,13,TextColor,TextAnchor.MiddleCenter,FontStyle.Bold);
            navText.resizeTextForBestFit=true;navText.resizeTextMinSize=10;navText.resizeTextMaxSize=13;OutlineText(navText,1);
            if(action==null)return null;
            var button=rect.gameObject.AddComponent<Button>();
            button.targetGraphic=rect.GetComponent<Image>();button.targetGraphic.raycastTarget=true;
            var colors=button.colors;colors.disabledColor=new Color(.45f,.51f,.54f,1);button.colors=colors;
            button.onClick.AddListener(()=>action());
            return button;
        }

        // One small original nine-slice surface for the HUD, buttons and modal.
        // The corner radius stays constant instead of stretching on wide screens.
        void CreateRoundedSurface()
        {
            const int size=48;
            roundedTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            roundedTexture.name="ORE stepped steel UI";roundedTexture.filterMode=FilterMode.Point;
            roundedTexture.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int dx=Mathf.Min(x,size-1-x),dy=Mathf.Min(y,size-1-y);
                // Three stepped corner cuts, with a dark outline and directional bevel.
                int cut=dx<2?8:dx<4?4:dx<8?2:0;
                if(dy<cut){pixels[y*size+x]=new Color32(0,0,0,0);continue;}
                int edge=Mathf.Min(dx,dy-cut);
                byte shade=edge<2?(byte)36:edge<4?(byte)92:
                    (y>=size-6?(byte)255:y<=5?(byte)130:dx<6?(byte)195:(byte)235);
                pixels[y*size+x]=new Color32(shade,shade,shade,255);
            }
            roundedTexture.SetPixels32(pixels);roundedTexture.Apply(false,true);
            roundedSprite=Sprite.Create(roundedTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),
                100f,0,SpriteMeshType.FullRect,new Vector4(14,14,14,14));
            roundedSprite.name="ORE rounded UI";
        }
        RectTransform RoundedBox(RectTransform parent,float x,float y,float w,float h,Color color)
        {
            var rect=Box(parent,x,y,w,h,color);
            var image=rect.GetComponent<Image>();image.sprite=roundedSprite;image.type=Image.Type.Sliced;
            return rect;
        }
        static RectTransform Box(RectTransform parent,float x,float y,float w,float h,Color color)
        {
            var go=new GameObject("Panel",typeof(RectTransform),typeof(Image));var t=go.GetComponent<RectTransform>();
            t.SetParent(parent,false);t.anchorMin=t.anchorMax=new Vector2(0,1);t.pivot=new Vector2(0,1);
            t.anchoredPosition=new Vector2(x,-y);t.sizeDelta=new Vector2(w,h);
            var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;return t;
        }
        Image Art(RectTransform parent,string name,float x,float y,float w,float h)
        {
            var image=Box(parent,x,y,w,h,Color.white).GetComponent<Image>();
            image.sprite=art.Get(name);image.raycastTarget=false;return image;
        }
        Text Label(RectTransform parent,string content,float x,float y,float w,float h,int size,Color color,
            TextAnchor anchor=TextAnchor.MiddleLeft,FontStyle style=FontStyle.Normal)
        {
            var go=new GameObject("Text",typeof(RectTransform),typeof(Text));var t=go.GetComponent<RectTransform>();
            t.SetParent(parent,false);t.anchorMin=t.anchorMax=new Vector2(0,1);t.pivot=new Vector2(0,1);
            t.anchoredPosition=new Vector2(x,-y);t.sizeDelta=new Vector2(w,h);
            var label=go.GetComponent<Text>();label.text=content;label.font=font;label.fontSize=size;
            label.color=color;label.alignment=anchor;label.fontStyle=customFont?FontStyle.Normal:style;label.raycastTarget=false;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;
            return label;
        }
        static void OutlineText(Text label,float amount)
        {
            var outline=label.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color(0,0,0,.86f);outline.effectDistance=new Vector2(amount,-amount);
        }
        Button MakeButton(RectTransform parent,string title,float x,float y,float w,float h,Color color,Action action,int size=18,Color? textColor=null)
        {
            var rect=RoundedBox(parent,x,y,w,h,color);var image=rect.GetComponent<Image>();image.raycastTarget=true;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.92f,.96f,.96f,1);
            colors.pressedColor=new Color(.7f,.8f,.78f,1);colors.disabledColor=new Color(.37f,.45f,.48f,1);button.colors=colors;
            button.onClick.AddListener(()=>action());
            Label(rect,title,3,1,w-6,h-2,size,textColor??TextColor,TextAnchor.MiddleCenter,FontStyle.Bold);
            return button;
        }

        // Only presentation changes: standard Button.onClick still decides when the
        // purchase is committed. Pointer-down gives instant feedback even while the
        // release will later perform a synchronous save.
        void InstallBuyPulse(Button button)
        {
            buyPressed=false;
            var hitbox=button.GetComponent<RectTransform>();
            var original=button.GetComponent<Image>();
            var label=button.GetComponentInChildren<Text>();
            // Scale only the visible child. The original clickable rectangle stays
            // exactly the same size even when a finger touches its outer edge.
            buyPulse=RoundedBox(hitbox,0,0,hitbox.sizeDelta.x,hitbox.sizeDelta.y,original.color);
            buyPulse.anchorMin=Vector2.zero;buyPulse.anchorMax=Vector2.one;
            buyPulse.pivot=new Vector2(.5f,.5f);buyPulse.offsetMin=buyPulse.offsetMax=Vector2.zero;
            label.rectTransform.SetParent(buyPulse,false);
            var visual=buyPulse.GetComponent<Image>();
            original.color=new Color(1,1,1,0);original.raycastTarget=true;
            original.canvasRenderer.cullTransparentMesh=false;
            button.targetGraphic=visual;
            var colors=button.colors;colors.fadeDuration=.025f;button.colors=colors;
            var trigger=button.gameObject.AddComponent<EventTrigger>();
            var down=new EventTrigger.Entry{eventID=EventTriggerType.PointerDown};
            down.callback.AddListener(data=>{
                if(!button.IsInteractable())return;
                if(data is PointerEventData pointer&&pointer.button!=PointerEventData.InputButton.Left)return;
                buyPressed=true;buyPulse.localScale=new Vector3(.965f,.935f,1);
            });
            var up=new EventTrigger.Entry{eventID=EventTriggerType.PointerUp};
            up.callback.AddListener(_=>buyPressed=false);
            var exit=new EventTrigger.Entry{eventID=EventTriggerType.PointerExit};
            exit.callback.AddListener(_=>buyPressed=false);
            trigger.triggers.Add(down);trigger.triggers.Add(up);trigger.triggers.Add(exit);
        }
        void UpdateBuyPulse()
        {
            if(buyPulse==null||buyButton==null)return;
            if(!buyButton.IsInteractable()||settings||paused||!focused)buyPressed=false;
            Vector3 target=buyPressed?new Vector3(.965f,.935f,1):Vector3.one;
            buyPulse.localScale=Vector3.MoveTowards(buyPulse.localScale,target,Time.unscaledDeltaTime*2.9f);
        }

        void Refresh()
        {
            var s=model.State;
            cash.text="$"+FactoryBalance.Format(s.cash);
            stage.text=s.stageOneCleared?"STAGE 1 CLEAR":"STAGE 1";
            stageProgress.text="$"+FactoryBalance.Format(Math.Min(s.stageIncome,FactoryBalance.Target(1)))+" / $15K";
            progress.sizeDelta=new Vector2(Mathf.Max(0,progressWidth-2)*Mathf.Clamp01((float)s.stageIncome/FactoryBalance.Target(1)),7);
            buyLabel.fontSize=23;
            buyLabel.text=model.OreCount>=FactoryBalance.MaxOre?"MAX ORES":"ADD ORE";
            buyPrice.text=!s.started?"FREE":model.OreCount>=FactoryBalance.MaxOre?"FULL":"$"+FactoryBalance.Format(model.BuyPrice);
            int tier=model.MergeTier;
            mergeLabel.text=tier<0?"MERGE":"MERGE · $"+FactoryBalance.Format(model.MergePrice);
            mergeResult.sprite=tier<0?art.Get("merge"):art.Ore(tier+1);
            mergeBenefit.text=tier<0?"Need 2 matching ores":"+$"+FactoryBalance.Format(model.MergeGain)+" per press";
            mergeBenefit.color=tier<0?Muted:Mint;
            speedGrade.text="Level "+s.speed+" / "+FactoryBalance.MaxSpeed;
            bool showMeter=s.started&&model.OreCount<FactoryBalance.MaxOre&&s.cash<model.BuyPrice;
            buyMeter.gameObject.SetActive(showMeter);
            if(showMeter)buyMeter.sizeDelta=new Vector2(Mathf.Max(0,buyPulse.rect.width-20)*(float)((double)s.cash/model.BuyPrice),3);
            speedLabel.text=s.speed>=FactoryBalance.MaxSpeed?"PRESS SPEED · MAX":"PRESS SPEED · $"+FactoryBalance.Format(model.SpeedPrice);
            mergeButton.interactable=model.CanMerge;speedButton.interactable=model.CanSpeed;
            shopButton.interactable=evolutionButton.interactable=s.stageOneCleared;
            shopLabel.text=s.stageOneCleared?"SHOP":"SHOP · LOCKED";
            evolutionLabel.text=s.stageOneCleared?"EVOLUTION":"EVOLVE · LOCKED";
            RefreshInventory();
        }
        void RefreshInventory()
        {
            if(line==null||buyButton==null)return;
            inletBusy=model.OreCount<FactoryBalance.MaxOre&&!line.CanAdd;
            buyButton.interactable=model.CanBuy&&!inletBusy;
            buyLabel.color=buyButton.interactable?Ink:TextColor;
            buyPrice.color=buyButton.interactable?Gold:Muted;
        }
        void AddOre()
        {
            if(loading||settings||line==null||!line.CanAdd)return;
            var result=model.AddOre(_=>Persist());
            if(result!=AddOreResult.Rejected)
            {
                // Nothing is manufactured from a free feed button. The paid/free
                // inventory entry and its actual physical ore are one-to-one.
                if(!line.TryAddOre(0))Debug.LogError("ORE PRESS inventory/spawn mismatch");
                else feedback.PlayAdd(model.State.sound);
            }
            Refresh();RenderPhysics();
        }
        void MergeOre()
        {
            if(loading||settings||line==null)return;
            int tier=model.MergeTier;
            long gain=model.MergeGain;
            if(tier<0||!line.CanMergeTier(tier)||!model.Merge(_=>Persist()))return;
            if(!line.TryMerge(tier,out _,out var visual))Debug.LogError("ORE PRESS inventory/merge mismatch");
            else BeginMergeEffect(visual);
            lastUpgrade="MERGED  ·  +$"+FactoryBalance.Format(gain)+" PER PRESS";
            upgradeAge=0;Refresh();RenderPhysics();
        }
        void UpgradeSpeed()
        {
            if(loading||settings||!model.UpgradeSpeed(_=>Persist()))return;
            lastUpgrade="PRESS SPEED  ·  LEVEL "+model.State.speed;
            upgradeAge=0;Refresh();RenderPhysics();
        }
        void OnOreCrushed(FactoryPhysics.PressImpact impact)
        {
            // All ores in the footprint have already been marked for this exact
            // physical stroke. Apply each credit once, then local labels and one sound.
            bool alreadyClear=model.State.stageOneCleared;
            if(!feedback.Apply(impact,model))return;
            // A real paid contact wins over cosmetic arrival; reveal that tier now.
            foreach(var hit in impact.Hits)
            {
                var fx=FindMergeEffect(hit.Id);
                if(fx!=null&&fx.Age<PressVisuals.MergeGatherSeconds)RevealMerge(fx);
            }
            if(!alreadyClear&&model.State.stageOneCleared)clearAge=0;
            rewardAge=0;incomeDirty=true;
            BuildGrains(impact);
        }
        void Update()
        {
            if(loading){loadingView?.Tick(Time.unscaledDeltaTime);return;}
            if(model==null||art==null||line==null)return;
            Fit();
            UpdateBuyPulse();
            if(root==null||paused||!focused||settings||!model.State.started)return;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            rewardAge+=dt;upgradeAge+=dt;clearAge+=dt;incomeSaveAge+=dt;
            line.Advance(dt,(float)FactoryBalance.CycleSeconds(model.State.speed));
            if(incomeDirty)
            {
                incomeDirty=false;
                savePending=true;Refresh();
                if(clearAge==0)Persist();
            }
            else RefreshInventory();
            // Batch frequent press income saves; purchases and app pause/quit still
            // persist synchronously, so the starter cannot be granted twice.
            if(savePending&&incomeSaveAge>=1f){incomeSaveAge=0;Persist();}
            AdvanceMergeEffects(dt);
            if(mergeSoundRemaining>0)
            {
                if(feedback.TryPlayMerge(model.State.sound))mergeSoundRemaining=0;
                else mergeSoundRemaining=Mathf.Max(0,mergeSoundRemaining-dt);
            }
            RenderPhysics();
        }
        MergeFx FindMergeEffect(int resultId)
        {
            for(int i=0;i<mergeEffects.Count;i++)if(mergeEffects[i].Data.ResultId==resultId)return mergeEffects[i];
            return null;
        }
        void BeginMergeEffect(FactoryPhysics.MergeVisualData data)
        {
            // Chains supersede their own inputs; independent merges stay visible.
            for(int i=mergeEffects.Count-1;i>=0;i--)
                if(mergeEffects[i].Data.ResultId==data.ResultId||mergeEffects[i].Data.ResultId==data.ConsumedId)
                    mergeEffects.RemoveAt(i);
            if(mergeEffects.Count>=MergeFxCapacity)mergeEffects.RemoveAt(0);
            var effect=new MergeFx{Data=data,Age=0};
            mergeEffects.Add(effect);
            foreach(var ore in line.Active)
                if(ore.Id==data.ResultId&&ore.Compression<.999f){RevealMerge(effect);break;}
        }
        void RevealMerge(MergeFx effect)
        {
            effect.Age=Mathf.Max(effect.Age,PressVisuals.MergeGatherSeconds);
            if(effect.Revealed)return;
            effect.Revealed=true;
            // Coalesce rapid reveals; wait briefly for the exclusive press channel.
            if(model.State.sound)mergeSoundRemaining=.18f;
        }
        void AdvanceMergeEffects(float dt)
        {
            for(int i=mergeEffects.Count-1;i>=0;i--)
            {
                var effect=mergeEffects[i];effect.Age+=dt;
                if(effect.Age>=PressVisuals.MergeVisualSeconds){mergeEffects.RemoveAt(i);continue;}
                if(effect.Age>=PressVisuals.MergeGatherSeconds&&!effect.Revealed)RevealMerge(effect);
            }
        }
        void RenderMergeEffects(IReadOnlyList<OreBody> bodies,float fx,float fy)
        {
            int ghostCount=0,glintCount=0;
            for(int i=0;i<mergeEffects.Count;i++)
            {
                var effect=mergeEffects[i];int resultIndex=-1;
                for(int j=0;j<bodies.Count;j++)if(bodies[j].Id==effect.Data.ResultId){resultIndex=j;break;}
                if(resultIndex<0)continue;
                var data=effect.Data;
                var result=poses[resultIndex].Center;
                if(effect.Age<PressVisuals.MergeGatherSeconds)
                {
                    float t=PressVisuals.MergeGatherFraction(effect.Age);
                    for(int source=0;source<2;source++)
                    {
                        var ghost=mergeGhosts[ghostCount++];var rect=ghost.rectTransform;
                        Vector2 start=source==0?data.ResultOrigin:data.ConsumedOrigin;
                        Vector2 point=PressVisuals.MergeSourcePosition(start,result,effect.Age);
                        float rotation=source==0?data.ResultRotation:data.ConsumedRotation;
                        ghost.sprite=art.Ore(data.SourceTier);
                        ghost.color=Color.Lerp(Color.white,PressVisuals.ParticleColor(data.SourceTier,true),t*.5f);
                        rect.anchoredPosition=new Vector2(frameX+point.x*fx,-(frameY+point.y*fy));
                        rect.sizeDelta=new Vector2(FactoryPhysics.OreDiameter*fx,FactoryPhysics.OreDiameter*fy);
                        rect.localScale=Vector3.one*(1-t*.16f);
                        rect.localRotation=Quaternion.Euler(0,0,rotation+(source==0?1:-1)*t*35f);
                        if(!ghost.gameObject.activeSelf)ghost.gameObject.SetActive(true);
                    }
                    continue;
                }
                float progress=PressVisuals.MergeBurstFraction(effect.Age);
                float radius=PressVisuals.MergeBurstRadius(effect.Age);
                for(int k=0;k<MergeRayCount;k++)
                {
                    var glint=mergeGlints[glintCount++];var rect=glint.rectTransform;
                    float angle=(k*45f)*Mathf.Deg2Rad;
                    var dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    var point=result+dir*radius;
                    Color tint=PressVisuals.ParticleColor(bodies[resultIndex].Tier,k%2==0);
                    tint.a=1-progress;
                    glint.color=tint;
                    rect.anchoredPosition=new Vector2(frameX+point.x*fx,-(frameY+point.y*fy));
                    rect.sizeDelta=new Vector2((k%2==0?6:3)*fx*(1-progress*.65f),2.3f*fy);
                    rect.localRotation=Quaternion.Euler(0,0,-k*45f);
                    if(!glint.gameObject.activeSelf)glint.gameObject.SetActive(true);
                }
            }
            for(int i=ghostCount;i<previousGhostCount;i++)mergeGhosts[i].gameObject.SetActive(false);
            for(int i=glintCount;i<previousMergeGlintCount;i++)mergeGlints[i].gameObject.SetActive(false);
            previousGhostCount=ghostCount;previousMergeGlintCount=glintCount;
        }

        void BuildGrains(FactoryPhysics.PressImpact impact)
        {
            grains.Clear();
            int pairs=impact.Hits.Count==1?2:1;
            foreach(var hit in impact.Hits)
            {
                var pose=PressVisuals.Pose(hit.Position,OreBody.MinimumCompression);
                for(int pair=0;pair<pairs;pair++)
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        grains.Add(new ImpactGrain{
                            Origin=pose.Center+new Vector2(sign*FactoryPhysics.Radius*pose.Width*.64f,
                                pair==0?-.35f:.8f),
                            Velocity=new Vector2(sign*(35+pair*15+(hit.Id%3)*4),-8-pair*10),
                            Tint=PressVisuals.ParticleColor(hit.Tier,pair==0),
                            Size=pair==0?1.7f:2.1f
                        });
                    }
            }
        }
        void RenderPhysics()
        {
            if(line==null||ram==null)return;
            float fx=frameScaleX,fy=frameScaleY;
            machine.anchoredPosition=PressVisuals.ImpactShake(rewardAge)*Mathf.Min(1.6f,fy);
            var bodies=line.Active;
            poses.Clear();
            for(int i=0;i<bodies.Count;i++)
                poses.Add(PressVisuals.Pose(bodies[i].PositionPixels,bodies[i].Compression));
            // The visible press follows the compressed column; the independent
            // physical ram/circle contacts remain guarded by FactoryPhysics.
            float visibleRam=PressVisuals.HeadY(line.RamY,poses);
            float ramTop=frameY+(visibleRam-FactoryPhysics.PressHeight/2)*fy;
            ram.anchoredPosition=new Vector2(frameX+FactoryPhysics.PressLeft*fx,-ramTop);
            shaft.sizeDelta=new Vector2(FactoryPhysics.ShaftWidth*fx,
                Mathf.Max(0,ramTop-(frameY+FactoryPhysics.ShaftTopY*fy)));
            shaftHighlight.sizeDelta=new Vector2(5*fx,shaft.sizeDelta.y);
            for(int i=0;i<ores.Count;i++)
            {
                var image=ores[i];var parent=oreFrames[i];bool visible=i<bodies.Count;parent.gameObject.SetActive(visible);
                if(!visible)continue;
                var body=bodies[i];var pose=poses[i];
                var sprite=art.Ore(body.Tier);
                if(image.sprite!=sprite)image.sprite=sprite;
                parent.anchoredPosition=new Vector2(frameX+pose.Center.x*fx,-(frameY+pose.Center.y*fy));
                parent.localScale=new Vector3(pose.Width,pose.Height,1);
                image.rectTransform.localRotation=Quaternion.Euler(0,0,body.Rotation);
                var effect=FindMergeEffect(body.Id);
                bool gathering=effect!=null&&effect.Age<PressVisuals.MergeGatherSeconds;
                image.enabled=!gathering;
                float shine=effect!=null?PressVisuals.MergeFlash(effect.Age):0;
                image.color=Color.Lerp(Color.white,PressVisuals.ParticleColor(body.Tier,true),shine*.85f);
                if(pose.Height<1)shine=Mathf.Max(shine,(1-pose.Height)/(1-OreBody.MinimumCompression));
                var seam=seams[i];seam.gameObject.SetActive(!gathering&&shine>0);
                if(shine>0)
                {
                    var tint=PressVisuals.ParticleColor(body.Tier,true);
                    tint.a=shine*.92f;seam.color=tint;
                }
            }
            RenderMergeEffects(bodies,fx,fy);
            float fade=Mathf.Clamp01(1-rewardAge/GrainLife);
            for(int i=0;i<sparks.Count;i++)
            {
                Image spark=sparks[i];bool visible=i<grains.Count&&fade>0;
                spark.gameObject.SetActive(visible);if(!visible)continue;
                var grain=grains[i];Vector2 position=grain.Origin+grain.Velocity*rewardAge+
                    new Vector2(0,36*rewardAge*rewardAge);
                spark.rectTransform.sizeDelta=new Vector2(grain.Size*fx,grain.Size*fy);
                spark.rectTransform.anchoredPosition=new Vector2(frameX+position.x*fx,-(frameY+position.y*fy));
                Color tint=grain.Tint;tint.a=fade*.9f;spark.color=tint;
            }
            RenderRewardLabels();
            status.text=clearAge<2.2f?"STAGE 1 CLEAR  ·  +"+FactoryBalance.StageOnePickaxeReward+" PICKAXE":
                upgradeAge<1.15f?lastUpgrade:inletBusy?"INLET BUSY":
                !model.State.started?"Tap ADD ORE to start":
                model.State.bought==0&&model.State.stageIncome==0?"The press works automatically":
                model.State.bought==0&&model.State.stageIncome<=4*FactoryBalance.OreValue(0)?"Each hit pays. Your ore stays.":"";
            ramImage.color=rewardAge<.038f?new Color(1f,.94f,.8f,1f):Color.white;
        }
        void LayoutRewardLabels()
        {
            rewardOrder.Clear();rewardRects.Clear();rewardAnchors.Clear();
            foreach(var credit in feedback.Credits)
                if(credit.Amount>0)rewardOrder.Add(credit);
            // Lay out highest/leftmost contacts first; every label retains its
            // own ID/amount/position even when several origins overlap.
            rewardOrder.Sort((a,b)=>{
                int y=a.Position.y.CompareTo(b.Position.y);
                return y!=0?y:a.Position.x.CompareTo(b.Position.x);
            });
            float roomW=factory.sizeDelta.x,roomH=factoryHeight-36f;
            for(int i=0;i<rewardOrder.Count;i++)
            {
                var credit=rewardOrder[i];
                var label=rewardLabels[i];
                label.text="+$"+FactoryBalance.Format(credit.Amount);
                float width=Mathf.Clamp(Mathf.Ceil(label.preferredWidth+8),32f,150f);
                // Anchor at the actual ore's top at contact, never the batch centroid.
                Vector2 anchor=new Vector2(frameX+credit.Position.x*frameScaleX,
                    frameY+(credit.Position.y-FactoryPhysics.Radius)*frameScaleY);
                Rect rect=PressVisuals.PlaceReward(anchor,width,RewardHeight,roomW,roomH,rewardRects);
                rewardRects.Add(rect);rewardAnchors.Add(anchor);
                label.rectTransform.sizeDelta=rect.size;
            }
            laidOutStroke=feedback.LastStrokeId;
        }
        void RenderRewardLabels()
        {
            if(feedback==null)return;
            if(laidOutStroke!=feedback.LastStrokeId&&rewardAge<RewardLife)LayoutRewardLabels();
            float alpha=1-Mathf.Clamp01((rewardAge-.22f)/(RewardLife-.22f));
            float rise=Mathf.Min(rewardAge,RewardLife)*40f;
            for(int i=0;i<rewardLabels.Count;i++)
            {
                var label=rewardLabels[i];var leader=rewardLeaders[i];
                bool show=rewardAge<RewardLife&&i<rewardRects.Count;
                if(label.gameObject.activeSelf!=show)label.gameObject.SetActive(show);
                if(!show)
                {
                    if(leader.gameObject.activeSelf)leader.gameObject.SetActive(false);
                    continue;
                }
                Rect rect=rewardRects[i];
                label.rectTransform.anchoredPosition=new Vector2(rect.x,-rect.y+rise);
                Color tint=Color.Lerp(RewardGreen,PressVisuals.ParticleColor(rewardOrder[i].Tier,true),.12f);
                tint.a=alpha;label.color=tint;
                Vector2 anchor=rewardAnchors[i];
                Vector2 end=new Vector2(rect.center.x,Mathf.Clamp(anchor.y,rect.y-rise,rect.yMax-rise));
                // Most labels are close enough to need no line. For crowded piles,
                // briefly connect a displaced label to its exact origin.
                Vector2 delta=end-anchor;
                bool connect=rewardAge<.20f&&
                    (Mathf.Abs(rect.center.x-anchor.x)>14f||
                     Mathf.Abs(rect.yMax-anchor.y)>20f);
                if(leader.gameObject.activeSelf!=connect)leader.gameObject.SetActive(connect);
                if(connect)
                {
                    leader.sizeDelta=new Vector2(delta.magnitude,1.3f);
                    leader.anchoredPosition=new Vector2(anchor.x,-anchor.y);
                    leader.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                    tint.a=.35f*(1-Mathf.Clamp01(rewardAge/.20f));
                    leader.GetComponent<Image>().color=tint;
                }
            }
        }
        bool Persist()
        {
            if(save==null||model==null)return false;bool ok=save.Save(model.State);
            if(ok){savePending=false;incomeSaveAge=0;}
            if(saveWarning!=null)saveWarning.text=ok?"":"SAVE FAILED • CHECK DEVICE STORAGE";
            return ok;
        }
        RectTransform Popup(string title)
        {
            settings=true;modal=title;mergeSoundRemaining=0;
            overlay=Box(root,0,0,rootWidth,rootHeight,new Color(0,0,0,.85f));overlay.GetComponent<Image>().raycastTarget=true;
            popupWidth=Mathf.Min(470,rootWidth-30);
            var panel=RoundedBox(overlay,(rootWidth-popupWidth)/2,(rootHeight-594)/2,popupWidth,594,Panel);
            RoundedBox(panel,20,8,popupWidth-40,4,Gold);Label(panel,title,18,20,popupWidth-36,45,27,Gold,TextAnchor.MiddleCenter,FontStyle.Bold);
            return panel;
        }
        void ClosePopup(){if(overlay!=null){Destroy(overlay.gameObject);overlay=null;}settings=false;modal="";}
        void ShowSettings()
        {
            if(settings)return;var panel=Popup("SETTINGS");
            Button sound=null,vibration=null;float w=popupWidth-48;
            sound=MakeButton(panel,model.State.sound?"SOUND: ON":"SOUND: OFF",24,90,w,52,Dark,()=>{
                model.State.sound=!model.State.sound;if(!model.State.sound)feedback?.Stop();sound.GetComponentInChildren<Text>().text=model.State.sound?"SOUND: ON":"SOUND: OFF";Persist();});
            vibration=MakeButton(panel,model.State.vibration?"VIBRATION: ON":"VIBRATION: OFF",24,153,w,52,Dark,()=>{
                model.State.vibration=!model.State.vibration;vibration.GetComponentInChildren<Text>().text=model.State.vibration?"VIBRATION: ON":"VIBRATION: OFF";Persist();});
            var note=Label(panel,"",20,417,popupWidth-40,55,16,Muted,TextAnchor.MiddleCenter);
            MakeButton(panel,"SUPPORT",24,216,w,52,Dark,()=>note.text="Support is not configured in this development build.");
            MakeButton(panel,"PRIVACY POLICY",24,279,w,52,Dark,()=>note.text="Privacy policy: available before release.");
            MakeButton(panel,"RESTORE PURCHASES",24,342,w,52,Dark,()=>note.text="Store purchases are not enabled in this build.");
            MakeButton(panel,"RESUME",24,493,w,65,Mint,ClosePopup,21,Ink);
        }
        void ShowPreviewNotice(string title)
        {
            if(settings)return;var panel=Popup(title);
            Label(panel,"Unlocked! This screen is in development.",27,112,popupWidth-54,150,24,TextColor,TextAnchor.MiddleCenter);
            Label(panel,"PICKAXE: "+FactoryBalance.Format(model.State.pickaxe)+"    KEY: "+FactoryBalance.Format(model.State.keys),24,288,popupWidth-48,65,20,Gold,TextAnchor.MiddleCenter);
            MakeButton(panel,"HOME",24,493,popupWidth-48,65,Mint,ClosePopup,21,Ink);
        }
        void OnApplicationPause(bool value){paused=value;if(value){buyPressed=false;mergeSoundRemaining=0;feedback?.Stop();if(!loading)Persist();}}
        void OnApplicationFocus(bool value){focused=value;if(!value){buyPressed=false;mergeSoundRemaining=0;feedback?.Stop();if(!loading)Persist();}}
        void OnApplicationQuit(){if(!loading)Persist();}
        void OnDestroy()
        {
            loadingView?.Dispose();
            if(line!=null){line.Crushed-=OnOreCrushed;line.Dispose();}
            art?.Dispose();
            feedback?.Dispose();
            if(roundedSprite!=null)Destroy(roundedSprite);
            if(roundedTexture!=null)Destroy(roundedTexture);
        }
    }
}
