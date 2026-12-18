using System;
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
        static readonly Color Dark = new Color32(20,31,44,255);
        static readonly Color Panel = new Color32(34,49,64,255);
        static readonly Color Edge = new Color32(61,83,101,255);
        static readonly Color TextColor = new Color32(237,244,240,255);
        static readonly Color Muted = new Color32(159,181,195,255);
        static readonly Color Gold = new Color32(250,192,74,255);
        static readonly Color Mint = new Color32(99,224,182,255);
        static readonly Color Steel = new Color32(119,151,163,255);
        readonly List<Image> ores = new List<Image>();
        readonly List<RectTransform> oreFrames = new List<RectTransform>();
        readonly List<Image> sparks = new List<Image>();
        FactoryModel model;
        FactorySave save;
        FactoryArt art;
        FactoryPhysics line;
        AudioSource audioSource;
        PressFeedback feedback;
        RectTransform buyPulse;
        bool buyPressed;
        Vector2 lastCrushPosition;
        long shownReward;
        bool incomeDirty,savePending;
        float incomeSaveAge;
        Font font;
        RectTransform canvasRoot, root, factory, ram, shaft, shaftHighlight, progress, overlay;
        Text cash, stage, stageProgress, rate, count, pickup, status, buyLabel, mergeLabel, speedLabel, shopLabel, evolutionLabel, saveWarning;
        Button buyButton, mergeButton, speedButton, shopButton, evolutionButton;
        float rewardAge=10, mergeAge=10, rootWidth, rootHeight, popupWidth;
        float frameX,frameY,frameScaleX,frameScaleY,progressWidth;
        bool paused,focused=true,settings;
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
        void Start()
        {
            if(Application.isMobilePlatform)Screen.orientation=ScreenOrientation.Portrait;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            save=new FactorySave(Path.Combine(Application.persistentDataPath,"factory-preview-v1"));
            model=new FactoryModel(save.Load());
            art=new FactoryArt();
            line=new FactoryPhysics();
            line.RestoreInventory(model.State.ores);
            line.Crushed+=OnOreCrushed;
            audioSource=gameObject.AddComponent<AudioSource>();
            feedback=new PressFeedback(audioSource);
            if(EventSystem.current==null)
            {
                var ev=new GameObject("ORE PRESS Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
                ev.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var canvasObject=new GameObject("Factory Canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=20;
            canvasRoot=canvasObject.GetComponent<RectTransform>();
            var backdrop=new GameObject("Screen Background",typeof(RectTransform),typeof(Image));
            backdrop.transform.SetParent(canvasRoot,false);
            var rect=backdrop.GetComponent<RectTransform>();
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            backdrop.GetComponent<Image>().color=Ink;backdrop.GetComponent<Image>().raycastTarget=false;
            Fit();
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
            ores.Clear();oreFrames.Clear();sparks.Clear();
            root=new GameObject("Responsive Content",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvasRoot,false);root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);
            root.pivot=new Vector2(.5f,.5f);root.sizeDelta=new Vector2(rootWidth,rootHeight);
            root.localScale=new Vector3(scale,scale,1);root.anchoredPosition=safe.center-size/2f;
            BuildLayout(wide);
            Refresh();
            RenderPhysics();
            if(oldModal=="SETTINGS")ShowSettings();
            else if(oldModal=="SHOP"||oldModal=="EVOLUTION")ShowPreviewNotice(oldModal);
        }

        void BuildLayout(bool wide)
        {
            float w=rootWidth,h=rootHeight;
            const float margin=12,header=122,navH=62,gap=10;
            float navY=h-navH-margin;
            BuildHeader(w);
            if(wide)
            {
                float sidebar=Mathf.Clamp(w*.29f,285,390);
                float workWidth=w-sidebar-3*margin;
                BuildFactory(margin,header,workWidth,navY-header-gap);
                float sx=margin+workWidth+margin;
                Box(root,sx,header,sidebar,navY-header-gap,Dark);
                Label(root,"UPGRADES",sx+12,header+8,sidebar-24,26,18,Muted,TextAnchor.MiddleLeft,FontStyle.Bold);
                float rowH=(navY-header-62)/2;
                mergeButton=UpgradeCard(sx+8,header+40,sidebar-16,rowH,"merge","MERGE ORE","Combine matching ores",MergeOre);
                speedButton=UpgradeCard(sx+8,header+44+rowH,sidebar-16,rowH,"speed","PRESS SPEED","Faster crushing",()=>{if(model.UpgradeSpeed()){Persist();Refresh();}});
            }
            else
            {
                const float upgradesHeight=112;
                float upgradesY=navY-gap-upgradesHeight;
                BuildFactory(margin,header,w-2*margin,upgradesY-header-gap);
                float card=(w-2*margin-gap)/2;
                mergeButton=UpgradeCard(margin,upgradesY,card,upgradesHeight,"merge","MERGE ORE","Match 2 ores",MergeOre);
                speedButton=UpgradeCard(margin+card+gap,upgradesY,card,upgradesHeight,"speed","PRESS SPEED","Faster cycles",()=>{if(model.UpgradeSpeed()){Persist();Refresh();}});
            }
            buyLabel=buyButton.GetComponentInChildren<Text>();
            mergeLabel=mergeButton.GetComponentInChildren<Text>();
            speedLabel=speedButton.GetComponentInChildren<Text>();
            float navW=(w-2*margin-2*gap)/3;
            shopButton=NavButton("shop","SHOP",margin,navY,navW,navH,false,()=>ShowPreviewNotice("SHOP"));
            shopLabel=shopButton.GetComponentInChildren<Text>();
            NavButton("home","HOME",margin+navW+gap,navY,navW,navH,true,null);
            evolutionButton=NavButton("evolution","EVOLUTION",margin+2*(navW+gap),navY,navW,navH,false,()=>ShowPreviewNotice("EVOLUTION"));
            evolutionLabel=evolutionButton.GetComponentInChildren<Text>();
            saveWarning=Label(root,"",margin,h-12,w-2*margin,12,11,Gold);
        }

        void BuildHeader(float w)
        {
            Label(root,"ORE PRESS",14,7,w-87,36,29,TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);
            var gear=MakeButton(root,"",w-60,7,48,36,Panel,ShowSettings);
            Art(gear.GetComponent<RectTransform>(),"gear",12,6,24,24);
            float left=(w-36)*.48f,right=w-36-left;
            var money=Box(root,12,48,left,64,Panel);
            Box(money,0,0,left,3,Gold);
            Label(money,"CASH",10,5,left-20,19,14,Muted,TextAnchor.MiddleLeft,FontStyle.Bold);
            cash=Label(money,"$0",10,23,left-20,35,29,Gold,TextAnchor.MiddleLeft,FontStyle.Bold);
            var goal=Box(root,24+left,48,right,64,Panel);
            stage=Label(goal,"STAGE 1",10,5,right-20,20,16,TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);
            stageProgress=Label(goal,"$0 / $15K",10,25,right-20,19,14,Muted,TextAnchor.MiddleLeft);
            progressWidth=right-20;
            Box(goal,10,48,progressWidth,7,Ink);
            progress=Box(goal,10,48,0,7,Mint);
        }

        void BuildFactory(float x,float y,float w,float h)
        {
            factory=Box(root,x,y,w,h,Dark);
            Art(factory,"room",2,2,w-4,h-4);
            Box(factory,0,0,w,2,Edge);Box(factory,0,h-2,w,2,Edge);
            Box(factory,0,0,2,h,Edge);Box(factory,w-2,0,2,h,Edge);
            float room=FactoryPhysics.RoomWidth;
            float fy=Mathf.Min((w-28)/room,(h-125)/184f),fx=fy;
            frameScaleX=fx;frameScaleY=fy;
            frameX=(w-room*fx)/2;
            frameY=52+Mathf.Max(0,(h-125-184*fy)*.5f);
            float center=w/2;
            Art(factory,"crown",frameX,frameY,room*fx,42*fy);
            Art(factory,"supportLeft",frameX-2*fx,frameY+42*fy,8*fx,137*fy);
            Art(factory,"supportRight",frameX+295*fx,frameY+42*fy,10*fx,137*fy);
            // A compact open infeed, real sloped guide, and broad level press bed.
            DrawSurface(FactoryPhysics.FeedStart,FactoryPhysics.FeedEnd,9,true);
            DrawSurface(FactoryPhysics.GuideStart,FactoryPhysics.GuideEnd,5,false);
            DrawSurface(FactoryPhysics.ReceiverStart,FactoryPhysics.ReceiverEnd,8,false);
            Box(factory,frameX+63*fx,frameY+165*fy,233*fx,2*fy,Gold);
            Box(factory,frameX+fx,frameY+33*fy,4*fx,91*fy,Edge);
            Box(factory,frameX+296*fx,frameY+43*fy,4*fx,129*fy,Edge);
            Box(factory,frameX+3*fx,frameY+29*fy,58*fx,4*fy,Edge);
            Box(factory,frameX+60*fx,frameY+29*fy,4*fx,87*fy,Steel);
            Box(factory,frameX+63*fx,frameY+172*fy,233*fx,10*fy,Panel);
            // No outlet, bin, or storage plane. Every bought ore stays on the working bed.
            shaft=Box(factory,frameX+(FactoryPhysics.PressCenterX-9)*fx,frameY+36*fy,18*fx,12*fy,Steel);
            shaftHighlight=Box(shaft,2*fx,0,4*fx,12*fy,new Color32(192,212,207,255));
            for(int i=0;i<FactoryPhysics.Capacity;i++)
            {
                float size=FactoryPhysics.OreDiameter*fx;
                var parent=new GameObject("Physical ore visual",typeof(RectTransform)).GetComponent<RectTransform>();
                parent.SetParent(factory,false);parent.anchorMin=parent.anchorMax=new Vector2(0,1);
                parent.pivot=new Vector2(.5f,.5f);parent.sizeDelta=new Vector2(size,size);
                var orb=Art(parent,"ore0",0,0,size,size);
                orb.rectTransform.anchorMin=orb.rectTransform.anchorMax=new Vector2(.5f,.5f);
                orb.rectTransform.pivot=new Vector2(.5f,.5f);orb.rectTransform.anchoredPosition=Vector2.zero;
                parent.gameObject.SetActive(false);oreFrames.Add(parent);ores.Add(orb);
            }
            ram=Art(factory,"ram",frameX+FactoryPhysics.PressLeft*fx,
                frameY+(FactoryPhysics.PressHomeY-FactoryPhysics.PressHeight/2)*fy,
                FactoryPhysics.PressWidth*fx,FactoryPhysics.PressHeight*fy).rectTransform;
            for(int i=0;i<4;i++)
            {
                var spark=Box(factory,center,frameY+150*fy,2.5f*fy,2.5f*fy,i%2==0?Gold:Steel).GetComponent<Image>();
                spark.gameObject.SetActive(false);sparks.Add(spark);
            }
            var info=Box(factory,8,8,w-16,44,new Color32(12,20,29,235));
            count=Label(info,"",10,2,(w-36)*.48f,40,16,Muted,TextAnchor.MiddleLeft,FontStyle.Bold);
            rate=Label(info,"",10+(w-36)*.48f,2,(w-36)*.52f,40,15,Mint,TextAnchor.MiddleRight,FontStyle.Bold);
            pickup=Label(factory,rewardAge<.27f&&shownReward>0?"+$"+FactoryBalance.Format(shownReward):"",8,50,w-16,45,32,Gold,TextAnchor.MiddleCenter,FontStyle.Bold);
            status=Label(factory,"",12,h-92,w-24,23,14,Muted,TextAnchor.MiddleCenter,FontStyle.Bold);
            float buyW=Mathf.Min(w-26,370);
            buyButton=MakeButton(factory,"ADD ORE",(w-buyW)/2,h-64,buyW,54,Gold,AddOre,22,Ink);
            InstallBuyPulse(buyButton);
        }

        void DrawSurface(Vector2 a,Vector2 b,float thickness,bool belt)
        {
            Vector2 delta=(b-a)*frameScaleX;
            float x=frameX+a.x*frameScaleX,y=frameY+a.y*frameScaleY;
            RectTransform t=belt?Art(factory,"belt",x,y,delta.magnitude,thickness*frameScaleY).rectTransform:
                Box(factory,x,y,delta.magnitude,thickness*frameScaleY,Steel);
            t.pivot=new Vector2(0,1);
            t.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }

        Button UpgradeCard(float x,float y,float w,float h,string icon,string title,string hint,Action action)
        {
            var card=Box(root,x,y,w,h,Panel);
            Box(card,0,0,w,3,Edge);
            Art(card,icon,9,9,28,28);
            Label(card,title,42,5,w-48,28,w<170?12:17,TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);

            Label(card,hint,10,38,w-20,23,13,Muted,TextAnchor.MiddleLeft);
            return MakeButton(card,"",8,h-43,w-16,35,Mint,action,18,Ink);
        }
        Button NavButton(string icon,string title,float x,float y,float w,float h,bool selected,Action action)
        {
            var rect=Box(root,x,y,w,h,selected?new Color32(38,77,70,255):Panel);
            Box(rect,0,0,w,3,selected?Mint:Edge);
            Art(rect,icon,w/2-13,5,26,26);
            Label(rect,title,4,33,w-8,24,15,selected?Mint:TextColor,TextAnchor.MiddleCenter,FontStyle.Bold);
            if(action==null)return null;
            var button=rect.gameObject.AddComponent<Button>();
            button.targetGraphic=rect.GetComponent<Image>();button.targetGraphic.raycastTarget=true;
            var colors=button.colors;colors.disabledColor=new Color(.45f,.51f,.54f,1);button.colors=colors;
            button.onClick.AddListener(()=>action());
            return button;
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
            label.color=color;label.alignment=anchor;label.fontStyle=style;label.raycastTarget=false;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;
            return label;
        }
        Button MakeButton(RectTransform parent,string title,float x,float y,float w,float h,Color color,Action action,int size=18,Color? textColor=null)
        {
            var rect=Box(parent,x,y,w,h,color);var image=rect.GetComponent<Image>();image.raycastTarget=true;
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
            buyPulse=Box(hitbox,0,0,hitbox.sizeDelta.x,hitbox.sizeDelta.y,original.color);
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
            progress.sizeDelta=new Vector2(progressWidth*Mathf.Clamp01((float)s.stageIncome/FactoryBalance.Target(1)),7);
            rate.text=model.OreCount==0?"$0 / HIT":"TOP ORE  $"+FactoryBalance.Format(model.NextOreValue)+" / HIT";
            buyLabel.fontSize=22;
            buyLabel.text=!s.started?"ADD ORE · FREE":model.OreCount>=FactoryBalance.MaxOre?"MAX ORES":"ADD ORE · $"+FactoryBalance.Format(model.BuyPrice);
            mergeLabel.text=model.MergeTier<0?"NEED 2":"$"+FactoryBalance.Format(model.MergePrice);
            speedLabel.text=s.speed>=FactoryBalance.MaxSpeed?"MAX":"$"+FactoryBalance.Format(model.SpeedPrice);
            buyButton.interactable=model.CanBuy&&line.CanAdd;mergeButton.interactable=model.CanMerge;speedButton.interactable=model.CanSpeed;
            shopButton.interactable=evolutionButton.interactable=s.stageOneCleared;
            shopLabel.text=s.stageOneCleared?"SHOP":"SHOP · LOCKED";
            evolutionLabel.text=s.stageOneCleared?"EVOLUTION":"EVOLVE · LOCKED";
            RefreshInventory();
        }
        void RefreshInventory()
        {
            if(line==null||buyButton==null)return;
            count.text="ORES "+line.Active.Count+" / "+FactoryBalance.MaxOre;
            buyButton.interactable=model.CanBuy&&line.CanAdd;
        }
        void AddOre()
        {
            if(settings||line==null||!line.CanAdd)return;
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
            if(settings||line==null)return;
            int tier=model.MergeTier;
            if(tier<0||!line.CanMergeTier(tier)||!model.Merge(_=>Persist()))return;
            if(!line.TryMerge(tier))Debug.LogError("ORE PRESS inventory/merge mismatch");
            mergeAge=0;Refresh();RenderPhysics();
        }
        void OnOreCrushed(FactoryPhysics.PressImpact impact)
        {
            // All ores in the footprint have already been marked for this exact
            // physical stroke. Apply one total, one popup, and one exclusive sound.
            if(!feedback.Apply(impact,model))return;
            shownReward=feedback.Total;lastCrushPosition=feedback.Position;
            rewardAge=0;incomeDirty=true;
            if(pickup!=null)
            {
                pickup.text=shownReward>0?"+$"+FactoryBalance.Format(shownReward):"";
                pickup.color=Gold;
            }
        }
        void Update()
        {
            if(model==null||art==null||line==null)return;
            Fit();
            UpdateBuyPulse();
            if(root==null||paused||!focused||settings||!model.State.started)return;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            rewardAge+=dt;mergeAge+=dt;incomeSaveAge+=dt;
            line.Advance(dt,(float)FactoryBalance.CycleSeconds(model.State.speed));
            if(incomeDirty)
            {
                incomeDirty=false;
                savePending=true;Refresh();
            }
            // Batch frequent press income saves; purchases and app pause/quit still
            // persist synchronously, so the starter cannot be granted twice.
            if(savePending&&incomeSaveAge>=1f){incomeSaveAge=0;Persist();}
            RefreshInventory();RenderPhysics();
        }
        void RenderPhysics()
        {
            if(line==null||ram==null)return;
            float fx=frameScaleX,fy=frameScaleY;
            float ramTop=frameY+(line.RamY-FactoryPhysics.PressHeight/2)*fy;
            ram.anchoredPosition=new Vector2(frameX+(FactoryPhysics.PressCenterX-FactoryPhysics.PressWidth/2)*fx,-ramTop);
            shaft.sizeDelta=new Vector2(18*fx,Mathf.Max(8*fy,ramTop-(frameY+36*fy)));
            shaftHighlight.sizeDelta=new Vector2(4*fx,shaft.sizeDelta.y);
            var bodies=line.Active;
            for(int i=0;i<ores.Count;i++)
            {
                var image=ores[i];var parent=oreFrames[i];bool visible=i<bodies.Count;parent.gameObject.SetActive(visible);
                if(!visible)continue;
                var body=bodies[i];var pos=body.PositionPixels;
                var sprite=art.Get("ore"+body.Tier);
                if(image.sprite!=sprite)image.sprite=sprite;
                // Visual-only squash stays within the actual circular shape. Keep its top
                // against the head and rotate the child independently of vertical scale.
                float squash=body.Compression;
                pos.y-=FactoryPhysics.Radius*(1-squash);
                parent.anchoredPosition=new Vector2(frameX+pos.x*fx,-(frameY+pos.y*fy));
                parent.localScale=new Vector3(1,squash,1);
                image.rectTransform.localRotation=Quaternion.Euler(0,0,body.Rotation);
            }
            float fade=Mathf.Clamp01(1-rewardAge/.105f);
            float impactX=frameX+lastCrushPosition.x*fx,impactY=frameY+lastCrushPosition.y*fy;
            for(int i=0;i<sparks.Count;i++)
            {
                Image spark=sparks[i];spark.gameObject.SetActive(fade>0);
                if(fade<=0)continue;
                float angle=(i/(float)sparks.Count)*Mathf.PI*2;
                float dist=(2+rewardAge*54)*fy;
                spark.rectTransform.anchoredPosition=new Vector2(impactX+Mathf.Cos(angle)*dist,-(impactY+Mathf.Sin(angle)*dist));
                var color=i%2==0?Gold:Steel;color.a=fade;spark.color=color;
            }
            // Existing single reward label: full stroke total is already assigned.
            // Hold it readable for the first beat, then fade before the next fast hit.
            float textFade=1-Mathf.Clamp01((rewardAge-.12f)/.15f);
            pickup.color=new Color(Gold.r,Gold.g,Gold.b,textFade);
            pickup.rectTransform.anchoredPosition=new Vector2(8,-Mathf.Max(50,impactY-58-Mathf.Min(rewardAge,.27f)*52));
            if(textFade<=0)pickup.text="";
            status.text=mergeAge<1?"ORE MERGED!":!model.State.started?"ADD YOUR FIRST ORE":line.IsPressing?"PRESSING":model.OreCount>=FactoryBalance.MaxOre?"MAX ORES":!line.CanAdd?"INLET BUSY":"";
            // Real contact causes a brief metallic flash, without moving the collision geometry.
            ram.GetComponent<Image>().color=rewardAge<.045f?new Color(1f,.91f,.72f,1f):Color.white;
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
            settings=true;modal=title;
            overlay=Box(root,0,0,rootWidth,rootHeight,new Color(0,0,0,.85f));overlay.GetComponent<Image>().raycastTarget=true;
            popupWidth=Mathf.Min(470,rootWidth-30);
            var panel=Box(overlay,(rootWidth-popupWidth)/2,(rootHeight-594)/2,popupWidth,594,Panel);
            Box(panel,0,0,popupWidth,4,Gold);Label(panel,title,18,20,popupWidth-36,45,27,Gold,TextAnchor.MiddleCenter,FontStyle.Bold);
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
        void OnApplicationPause(bool value){paused=value;if(value){buyPressed=false;feedback?.Stop();Persist();}}
        void OnApplicationFocus(bool value){focused=value;if(!value){buyPressed=false;feedback?.Stop();Persist();}}
        void OnApplicationQuit(){Persist();}
        void OnDestroy()
        {
            if(line!=null){line.Crushed-=OnOreCrushed;line.Dispose();}
            art?.Dispose();
            feedback?.Dispose();
        }
    }
}
