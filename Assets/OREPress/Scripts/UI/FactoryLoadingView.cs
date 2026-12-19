using System;
using UnityEngine;
using UnityEngine.UI;

namespace OrePress
{
    // A separate blocking Canvas: the factory cannot accept input underneath it.
    // Only completed startup steps advance the target; display smoothing is cosmetic.
    public sealed class FactoryLoadingView : IDisposable
    {
        static readonly Color Navy = new Color32(8,24,33,255);
        static readonly Color Metal = new Color32(92,123,134,255);
        static readonly Color Dark = new Color32(13,26,32,255);
        static readonly Color Amber = new Color32(232,159,48,255);
        static readonly Color Highlight = new Color32(255,211,112,255);
        readonly GameObject host;
        readonly RectTransform view, background, logo, track, rim, fill, shine, retryRect, messageRect;
        readonly GameObject retryObject, messageObject;
        readonly Text message;
        readonly Texture2D backgroundTexture,logoTexture;
        readonly bool hasLogo;
        float displayed,target;
        bool retryRequested, disposed, offline;
        Vector2 lastSize;
        Rect lastSafe;

        public bool Filled => displayed>=.9999f;
        public bool RetryRequested => retryRequested;

        public FactoryLoadingView(Transform parent,Font font)
        {
            host=new GameObject("ORE PRESS Loading",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(Image));
            host.transform.SetParent(parent,false);
            var canvas=host.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
            var blocker=host.GetComponent<Image>();blocker.color=Navy;blocker.raycastTarget=true;
            var root=host.GetComponent<RectTransform>();
            view=CreateRect(root,"Portrait art area");
            backgroundTexture=ReadTexture("OrePressArt/loading_background");
            logoTexture=ReadTexture("OrePressArt/loading_logo");
            background=Raw(view,"Factory illustration",backgroundTexture);
            logo=Raw(view,"ORE PRESS logo",logoTexture);
            hasLogo=logoTexture!=null;
            if(!hasLogo)
            {
                var fallback=new GameObject("Title fallback",typeof(RectTransform),typeof(Text));
                fallback.transform.SetParent(logo,false);var rect=fallback.GetComponent<RectTransform>();
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                var title=fallback.GetComponent<Text>();title.font=font;title.text="ORE PRESS";
                title.alignment=TextAnchor.MiddleCenter;title.color=Highlight;title.resizeTextForBestFit=true;
                title.resizeTextMinSize=12;title.resizeTextMaxSize=100;title.raycastTarget=false;
            }
            // A frame, inset groove, amber fill, and restrained bright edge.
            track=Panel(view,"Loading rail outline",Dark);
            rim=Panel(track,"Steel rail",Metal);
            RectTransform groove=Panel(rim,"Inset groove",Dark);
            Stretch(groove,3,3,3,3);
            fill=Panel(groove,"Progress",Amber);
            fill.anchorMin=new Vector2(0,0);fill.anchorMax=new Vector2(0,1);
            fill.pivot=new Vector2(0,.5f);fill.anchoredPosition=Vector2.zero;fill.sizeDelta=Vector2.zero;
            shine=Panel(fill,"Progress reflection",Highlight);
            shine.anchorMin=new Vector2(0,.70f);shine.anchorMax=Vector2.one;
            shine.offsetMin=shine.offsetMax=Vector2.zero;

            messageRect=CreateRect(view,"Connection message");
            messageObject=messageRect.gameObject;
            message=messageObject.AddComponent<Text>();message.font=font;
            message.color=Color.white;message.alignment=TextAnchor.MiddleCenter;
            message.resizeTextForBestFit=true;message.resizeTextMinSize=12;message.resizeTextMaxSize=34;
            message.raycastTarget=false;messageObject.SetActive(false);
            retryRect=Panel(view,"Retry connection",Amber);retryObject=retryRect.gameObject;
            retryRect.GetComponent<Image>().raycastTarget=true;
            var retry=retryObject.AddComponent<Button>();retry.targetGraphic=retryRect.GetComponent<Image>();
            retry.onClick.AddListener(()=>retryRequested=true);
            var retryText=CreateRect(retryRect,"Retry label");Stretch(retryText,4,2,4,2);
            var label=retryText.gameObject.AddComponent<Text>();label.font=font;label.text="RETRY";
            label.color=Dark;label.alignment=TextAnchor.MiddleCenter;label.resizeTextForBestFit=true;
            label.resizeTextMinSize=12;label.resizeTextMaxSize=30;label.raycastTarget=false;
            retryObject.SetActive(false);
            Layout();
        }

        static Texture2D ReadTexture(string resource)
        {
            var bytes=Resources.Load<TextAsset>(resource);
            if(bytes==null){Debug.LogWarning("Missing loading illustration: "+resource);return null;}
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!ImageConversion.LoadImage(texture,bytes.bytes,true))
            {UnityEngine.Object.Destroy(texture);Debug.LogWarning("Invalid loading illustration: "+resource);return null;}
            texture.name=resource;
            // Full-resolution original key art, displayed proportionally rather than stretched.
            texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
            return texture;
        }
        static RectTransform CreateRect(Transform parent,string name)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;
            return rect;
        }
        static RectTransform Raw(Transform parent,string name,Texture texture)
        {
            var rect=CreateRect(parent,name);
            var image=rect.gameObject.AddComponent<RawImage>();image.texture=texture;
            image.color=texture!=null?Color.white:Color.clear;image.raycastTarget=false;
            return rect;
        }
        static RectTransform Panel(Transform parent,string name,Color color)
        {
            var rect=CreateRect(parent,name);
            var image=rect.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;
            return rect;
        }
        static void Stretch(RectTransform rect,float left,float bottom,float right,float top)
        {
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(left,bottom);rect.offsetMax=new Vector2(-right,-top);
        }
        static void Pose(RectTransform rect,Vector2 position,float width,float height)
        {rect.anchoredPosition=position;rect.sizeDelta=new Vector2(width,height);}

        void Layout()
        {
            Vector2 screen=new Vector2(Screen.width,Screen.height);
            Rect safe=Screen.safeArea;
            if(screen.x<=0||screen.y<=0)return;
            if(safe.width<1||safe.height<1)safe=new Rect(Vector2.zero,screen);
            if(screen==lastSize&&safe==lastSafe)return;
            lastSize=screen;lastSafe=safe;
            // Portrait phones fill the display. Wide editor previews retain a centered
            // portrait composition instead of stretching the artwork or hiding the press.
            float width=Mathf.Min(screen.x,screen.y*.60f);
            Pose(view,Vector2.zero,width,screen.y);
            float ratio=backgroundTexture!=null?(float)backgroundTexture.width/backgroundTexture.height:9f/16f;
            float coverHeight=Mathf.Max(screen.y,width/ratio);
            Pose(background,Vector2.zero,coverHeight*ratio,coverHeight);

            float left=Mathf.Max(safe.xMin,(screen.x-width)*.5f);
            float right=Mathf.Min(safe.xMax,(screen.x+width)*.5f);
            float bottom=safe.yMin,top=safe.yMax;
            float safeW=Mathf.Max(1,right-left),safeH=Mathf.Max(1,top-bottom);
            float cx=(left+right)*.5f-screen.x*.5f;
            float logoRatio=hasLogo?(float)logoTexture.width/logoTexture.height:2.4f;
            float logoW=Mathf.Min(safeW*.95f,safeH*.19f*logoRatio);
            Pose(logo,new Vector2(cx,top-screen.y*.5f-safeH*.155f),logoW,logoW/logoRatio);
            float barW=safeW*.69f,barH=Mathf.Clamp(safeW*.036f,12,34);
            float barY=bottom-screen.y*.5f+safeH*.096f;
            Pose(track,new Vector2(cx,barY),barW,barH);
            Stretch(rim,2,2,2,2);
            Pose(messageRect,new Vector2(cx,barY+safeH*.052f),safeW*.86f,safeH*.045f);
            Pose(retryRect,new Vector2(cx,barY),safeW*.38f,Mathf.Max(44,safeH*.055f));
            Repaint();
        }
        public void SetProgress(float value){target=Mathf.Max(target,Mathf.Clamp01(value));}
        public void ShowOffline()
        {
            retryRequested=false;offline=true;track.gameObject.SetActive(false);
            message.text="NO CONNECTION";messageObject.SetActive(true);retryObject.SetActive(true);
        }
        public void ResumeLoading()
        {
            retryRequested=false;offline=false;messageObject.SetActive(false);retryObject.SetActive(false);
            track.gameObject.SetActive(true);
        }
        public void Tick(float dt)
        {
            if(disposed)return;
            Layout();
            if(!offline)
            {
                displayed=Mathf.MoveTowards(displayed,target,Mathf.Max(0,dt)*1.8f);
                Repaint();
            }
        }
        void Repaint()
        {
            if(fill.parent is RectTransform groove)
            {
                float width=Mathf.Max(0,groove.rect.width)*displayed;
                fill.sizeDelta=new Vector2(width,0);
                fill.gameObject.SetActive(width>.01f);
            }
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(host!=null){host.SetActive(false);UnityEngine.Object.Destroy(host);}
            if(backgroundTexture!=null)UnityEngine.Object.Destroy(backgroundTexture);
            if(logoTexture!=null)UnityEngine.Object.Destroy(logoTexture);
        }
    }
}
