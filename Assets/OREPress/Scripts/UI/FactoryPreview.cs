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
        readonly List<Image> sparks = new List<Image>();
        FactoryModel model;
        FactorySave save;
        FactoryArt art;
        FactoryPhysics line;
        AudioSource audioSource;
        AudioClip feedSound, crushSound;
        Vector2 lastCrushPosition;
        long shownReward;
        Font font;
        RectTransform canvasRoot, root, factory, ram, shaft, progress, overlay;
        Text cash, stage, stageProgress, rate, count, pickup, status, buyLabel, mergeLabel, speedLabel, shopLabel, evolutionLabel, saveWarning;
        Button buyButton, mergeButton, speedButton, shopButton, evolutionButton, feedButton;
        Text feedLabel;
        float rewardAge=10, mergeAge=10, rootWidth, rootHeight, popupWidth;
        float frameX,frameY,frameScaleX,frameScaleY,progressWidth,factoryWidth;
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
            line.Crushed+=OnOreCrushed;
            audioSource=gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake=false;audioSource.spatialBlend=0;
            feedSound=MakeSound(false);crushSound=MakeSound(true);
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
            ores.Clear();sparks.Clear();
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
                float rowH=(navY-header-67)/3;
                buyButton=UpgradeCard(sx+8,header+40,sidebar-16,rowH,"ore0","ADD ORE","Unlock merge stock",AddOre);
                mergeButton=UpgradeCard(sx+8,header+40+rowH+4,sidebar-16,rowH,"merge","MERGE ORE","Combine matching ores",()=>{if(model.Merge()){mergeAge=0;Persist();Refresh();}});
                speedButton=UpgradeCard(sx+8,header+40+(rowH+4)*2,sidebar-16,rowH,"speed","PRESS SPEED","Faster crushing",()=>{if(model.UpgradeSpeed()){Persist();Refresh();}});
            }
            else
            {
                const float upgradesHeight=112;
                float upgradesY=navY-gap-upgradesHeight;
                BuildFactory(margin,header,w-2*margin,upgradesY-header-gap);
                float card=(w-2*margin-2*gap)/3;
                buyButton=UpgradeCard(margin,upgradesY,card,upgradesHeight,"ore0","ADD ORE","For higher tiers",AddOre);
                mergeButton=UpgradeCard(margin+card+gap,upgradesY,card,upgradesHeight,"merge","MERGE","Match 2 ores",()=>{if(model.Merge()){mergeAge=0;Persist();Refresh();}});
                speedButton=UpgradeCard(margin+(card+gap)*2,upgradesY,card,upgradesHeight,"speed","PRESS SPEED","Faster cycles",()=>{if(model.UpgradeSpeed()){Persist();Refresh();}});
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
            factoryWidth=w;
            factory=Box(root,x,y,w,h,Dark);
            Art(factory,"room",2,2,w-4,h-4);
            Box(factory,0,0,w,2,Edge);Box(factory,0,h-2,w,2,Edge);
            Box(factory,0,0,2,h,Edge);Box(factory,w-2,0,2,h,Edge);
            // Render the same normalized coordinates and surfaces used by the physics scene.
            float fy=Mathf.Min((w-28)/224f,(h-145)/254f),fx=fy;
            frameScaleX=fx;frameScaleY=fy;
            frameX=(w-224*fx)/2;
            frameY=52+(h-145-254*fy)/2;
            float center=w/2;
            Art(factory,"crown",frameX,frameY,224*fx,48*fy);
            Art(factory,"supportLeft",frameX-2*fx,frameY+48*fy,8*fx,124*fy);
            Art(factory,"supportRight",frameX+208*fx,frameY+48*fy,17*fx,124*fy);
            // Short belt, open gap, sloped guide and a distinct flat receiving plate.
            DrawSurface(FactoryPhysics.FeedStart,FactoryPhysics.FeedEnd,6,true);
            DrawSurface(FactoryPhysics.GuideStart,FactoryPhysics.GuideEnd,5,false);
            DrawSurface(FactoryPhysics.ReceiverStart,FactoryPhysics.ReceiverEnd,7,false);
            Box(factory,frameX+103*fx,frameY+166*fy,104*fx,2*fy,Gold);
            Box(factory,frameX+.5f*fx,frameY+34*fy,5*fx,103*fy,Edge);
            Box(factory,frameX+206.5f*fx,frameY+86*fy,5*fx,86*fy,Edge);
            Box(factory,frameX+3*fx,frameY+30*fy,73*fx,5*fy,Edge);
            // The front outlet carries intact ores to a separate visible collection tray.
            Box(factory,frameX+3*fx,frameY+176*fy,210*fx,73*fy,new Color32(17,29,40,240));
            Art(factory,"belt",frameX+3*fx,frameY+190*fy,210*fx,10*fy);
            Box(factory,frameX+3*fx,frameY+205*fy,210*fx,44*fy,Panel);
            Box(factory,frameX+3*fx,frameY+249*fy,210*fx,2*fy,Steel);
            shaft=Box(factory,frameX+(FactoryPhysics.PressCenterX-8)*fx,frameY+36*fy,16*fx,12*fy,Steel);
            Box(shaft,1,0,3*fx,12*fy,new Color32(192,212,207,255));
            for(int i=0;i<FactoryPhysics.Capacity;i++)
            {
                Image image=Art(factory,"ore0",center,frameY+48*fy,FactoryPhysics.OreDiameter*fx,FactoryPhysics.OreDiameter*fy);
                image.rectTransform.pivot=new Vector2(.5f,.5f);
                image.gameObject.SetActive(false);ores.Add(image);
            }
            ram=Art(factory,"ram",frameX+(FactoryPhysics.PressCenterX-FactoryPhysics.PressWidth/2)*fx,
                frameY+(FactoryPhysics.PressHomeY-FactoryPhysics.PressHeight/2)*fy,FactoryPhysics.PressWidth*fx,FactoryPhysics.PressHeight*fy).rectTransform;
            for(int i=0;i<12;i++)
            {
                var spark=Box(factory,center,frameY+155*fy,4*fy,4*fy,i%3==0?Gold:Mint).GetComponent<Image>();
                spark.gameObject.SetActive(false);sparks.Add(spark);
            }
            var info=Box(factory,8,8,w-16,44,new Color32(12,20,29,235));
            count=Label(info,"",10,2,(w-36)*.6f,40,14,Muted,TextAnchor.MiddleLeft,FontStyle.Bold);
            rate=Label(info,"",10+(w-36)*.6f,2,(w-36)*.4f,40,17,Mint,TextAnchor.MiddleRight,FontStyle.Bold);
            pickup=Label(factory,"",8,50,w-16,45,34,Gold,TextAnchor.MiddleCenter,FontStyle.Bold);
            status=Label(factory,"",12,h-81,w-24,25,13,Muted,TextAnchor.MiddleCenter,FontStyle.Bold);
            float feedW=Mathf.Min(w-32,324);
            feedButton=MakeButton(factory,"FEED ORE",(w-feedW)/2,h-54,feedW,44,Gold,FeedOne,22,Ink);
            feedLabel=feedButton.GetComponentInChildren<Text>();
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

        void Refresh()
        {
            var s=model.State;
            cash.text="$"+FactoryBalance.Format(s.cash);
            stage.text=s.stageOneCleared?"STAGE 1 CLEAR":"STAGE 1";
            stageProgress.text="$"+FactoryBalance.Format(Math.Min(s.stageIncome,FactoryBalance.Target(1)))+" / $15K";
            progress.sizeDelta=new Vector2(progressWidth*Mathf.Clamp01((float)s.stageIncome/FactoryBalance.Target(1)),7);
            rate.text="$"+FactoryBalance.Format(model.NextOreValue)+" / ORE";
            buyLabel.fontSize=14;
            buyLabel.text=!s.started?"ADD ORE · FREE":model.OreCount>=FactoryBalance.MaxOre?"MAX":"ADD ORE · $"+FactoryBalance.Format(model.BuyPrice);
            mergeLabel.text=model.MergeTier<0?"NEED 2":"$"+FactoryBalance.Format(model.MergePrice);
            speedLabel.text=s.speed>=FactoryBalance.MaxSpeed?"MAX":"$"+FactoryBalance.Format(model.SpeedPrice);
            buyButton.interactable=model.CanBuy;mergeButton.interactable=model.CanMerge;speedButton.interactable=model.CanSpeed;
            shopButton.interactable=evolutionButton.interactable=s.stageOneCleared;
            shopLabel.text=s.stageOneCleared?"SHOP":"SHOP · LOCKED";
            evolutionLabel.text=s.stageOneCleared?"EVOLUTION":"EVOLVE · LOCKED";
            RefreshFeed();
        }
        void RefreshFeed()
        {
            if(feedButton==null||line==null)return;
            count.text="IN LINE "+(line.InLine+line.Queued)+"  •  OWNED "+FactoryBalance.Format(model.OreCount);
            bool ready=model.State.started&&line.CanFeed;
            feedButton.interactable=ready;
            feedLabel.text=ready?"FEED ORE":model.State.started?"LINE FULL":"ADD ORE FIRST";
        }
        void AddOre()
        {
            if(settings||line==null)return;
            var result=model.AddOre(_=>Persist());
            if(result==AddOreResult.FreeGranted)FeedOne();
            else if(result==AddOreResult.Purchased)Persist();
            Refresh();
        }
        void FeedOne()
        {
            if(!model.State.started||settings||line==null)return;
            if(line.TryFeed(model.NextOreTier))
            {
                if(model.State.sound)audioSource.PlayOneShot(feedSound,.55f);
                RefreshFeed();RenderPhysics();
            }
        }
        void OnOreCrushed(FactoryPhysics.CrushEvent hit)
        {
            // This is the only revenue call in the preview, reached from a real collider contact.
            long earned=model.CreditCrush(hit.Tier);
            shownReward=rewardAge<.12f?shownReward+earned:earned;
            lastCrushPosition=hit.Position;rewardAge=0;
            pickup.text="+$"+FactoryBalance.Format(shownReward);
            if(model.State.sound)audioSource.PlayOneShot(crushSound,.8f);
            Persist();Refresh();
        }
        void Update()
        {
            if(model==null||art==null||line==null)return;
            Fit();
            if(root==null||paused||!focused||settings||!model.State.started)return;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            rewardAge+=dt;mergeAge+=dt;
            line.Advance(dt,(float)FactoryBalance.CycleSeconds(model.State.speed));
            RefreshFeed();RenderPhysics();
        }
        void RenderPhysics()
        {
            if(line==null||ram==null)return;
            float fx=frameScaleX,fy=frameScaleY;
            float ramTop=frameY+(line.RamY-FactoryPhysics.PressHeight/2)*fy;
            ram.anchoredPosition=new Vector2(frameX+(FactoryPhysics.PressCenterX-FactoryPhysics.PressWidth/2)*fx,-ramTop);
            shaft.sizeDelta=new Vector2(16*fx,Mathf.Max(8*fy,ramTop-(frameY+36*fy)));
            var bodies=line.Active;
            for(int i=0;i<ores.Count;i++)
            {
                var image=ores[i];bool visible=i<bodies.Count;image.gameObject.SetActive(visible);
                if(!visible)continue;
                var body=bodies[i];var pos=body.PositionPixels;
                var sprite=art.Get("ore"+body.Tier);
                if(image.sprite!=sprite)image.sprite=sprite;
                var t=image.rectTransform;t.anchoredPosition=new Vector2(frameX+pos.x*fx,-(frameY+pos.y*fy));
                t.sizeDelta=new Vector2(FactoryPhysics.OreDiameter*fx,FactoryPhysics.OreDiameter*fy*body.Compression);
                t.localRotation=Quaternion.Euler(0,0,body.Rotation);
            }
            float fade=Mathf.Clamp01(1-rewardAge/.45f);
            float impactX=frameX+lastCrushPosition.x*fx,impactY=frameY+lastCrushPosition.y*fy;
            for(int i=0;i<sparks.Count;i++)
            {
                Image spark=sparks[i];spark.gameObject.SetActive(fade>0);
                if(fade<=0)continue;
                float angle=(i/12f)*Mathf.PI*2;
                float dist=(5+rewardAge*90)*fy;
                spark.rectTransform.anchoredPosition=new Vector2(impactX+Mathf.Cos(angle)*dist,-(impactY+Mathf.Sin(angle)*dist));
                var color=i%3==0?Gold:Mint;color.a=fade;spark.color=color;
            }
            pickup.color=new Color(Gold.r,Gold.g,Gold.b,Mathf.Clamp01(1-rewardAge/.75f));
            pickup.rectTransform.anchoredPosition=new Vector2(8,-Mathf.Max(50,impactY-64-rewardAge*48));
            status.text=mergeAge<1?"ORE MERGED!":model.State.stageOneCleared?"STAGE 1 COMPLETE":line.IsPressing?"CRUSHING":!model.State.started?"START WITH ADD ORE":"COLLECTED "+line.StoredCount+(line.Queued>0?" · QUEUE "+line.Queued:"");
            // Real contact causes a brief metallic flash, without moving the collision geometry.
            ram.GetComponent<Image>().color=rewardAge<.085f?new Color(1f,.86f,.53f,1f):Color.white;
        }
        static AudioClip MakeSound(bool crush)
        {
            // Short original synthesized metal/stone sound, not sourced from another game.
            const int sampleRate=22050;float duration=crush ? .32f : .075f;
            var samples=new float[Mathf.CeilToInt(sampleRate*duration)];
            var random=new System.Random(crush?819:218);
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)sampleRate;
                float noise=(float)(random.NextDouble()*2-1);
                float thud=Mathf.Sin(2*Mathf.PI*(crush?91:280)*t)*Mathf.Exp(-t*(crush?25:65));
                float ring=(Mathf.Sin(2*Mathf.PI*719*t)+.46f*Mathf.Sin(2*Mathf.PI*1469*t))*Mathf.Exp(-t*(crush?23:80));
                float ct=Mathf.Max(0,t-.035f);
                float coin=crush && t>=.035f ? .26f*(Mathf.Sin(2*Mathf.PI*1318*ct)+.55f*Mathf.Sin(2*Mathf.PI*1976*ct))*Mathf.Exp(-ct*17):0;
                samples[i]=Mathf.Clamp(coin+(crush ? .44f : .15f)*thud+.18f*ring+.24f*noise*Mathf.Exp(-t*98),-1,1);
            }
            var clip=AudioClip.Create(crush?"Original hydraulic impact":"Original ore feed",samples.Length,1,sampleRate,false);
            clip.SetData(samples,0);return clip;
        }

        bool Persist()
        {
            if(save==null||model==null)return false;bool ok=save.Save(model.State);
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
                model.State.sound=!model.State.sound;sound.GetComponentInChildren<Text>().text=model.State.sound?"SOUND: ON":"SOUND: OFF";Persist();});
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
        void OnApplicationPause(bool value){paused=value;if(value)Persist();}
        void OnApplicationFocus(bool value){focused=value;if(!value)Persist();}
        void OnApplicationQuit(){Persist();}
        void OnDestroy()
        {
            if(line!=null){line.Crushed-=OnOreCrushed;line.Dispose();}
            art?.Dispose();
            if(feedSound!=null)Destroy(feedSound);
            if(crushSound!=null)Destroy(crushSound);
        }
    }
}
