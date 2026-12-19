using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrePress
{
    // The PNG is stored as a TextAsset so Unity import compression cannot blur the original pixel grid.
    // Atlas rectangles use top-left coordinates; no third-party artwork is incorporated.
    public sealed class FactoryArt : IDisposable
    {
        readonly Texture2D texture;
        readonly List<Texture2D> generatedTextures = new List<Texture2D>();
        readonly Sprite[] oreSprites = new Sprite[10];
        readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public FactoryArt()
        {
            var asset = Resources.Load<TextAsset>("OrePressArt/factory_atlas");
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (asset == null || !ImageConversion.LoadImage(texture, asset.bytes, true))
            {
                UnityEngine.Object.Destroy(texture);
                throw new InvalidOperationException("ORE PRESS pixel atlas is missing or invalid.");
            }
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Add("room",0,0,256,256);
            Add("frame",256,0,224,192);
            Add("crown",256,0,224,48);
            Add("supportLeft",256,48,28,124);
            Add("supportRight",452,48,28,124);
            // Trim transparent borders so the bottom pixel actually meets the ore.
            Add("ram",257,196,158,27);
            Add("belt",257,225,222,29);
            Add("hopper",0,256,96,48);
            for(int i=0;i<oreSprites.Length;i++)
            {
                string key="ore"+i;
                Add(key,i*24,320,24,24);
                oreSprites[i]=Get(key);
            }
            string[] icons={"merge","speed","home","shop","evolution","gear"};
            for(int i=0;i<icons.Length;i++) Add(icons[i],i*24,350,24,24);
            // Original procedural steelwork; authored in pixels, not sampled from a reference.
            Generate("forgeBackdrop",180,320,BackdropPixel);
            Generate("forgeRail",64,12,RailPixel);
            Generate("forgeWall",10,64,WallPixel);
            Generate("forgeRam",158,27,RamPixel);
            Generate("forgeBed",96,16,BedPixel);
        }
        void Add(string name,int x,int y,int width,int height)
        {
            sprites.Add(name, Sprite.Create(texture, new Rect(x,texture.height-y-height,width,height),new Vector2(.5f,.5f), 1, 0, SpriteMeshType.FullRect));
        }
        void Generate(string name,int width,int height,Func<int,int,int,int,Color32> pixel)
        {
            var generated=new Texture2D(width,height,TextureFormat.RGBA32,false);
            generated.name=name;generated.filterMode=FilterMode.Point;generated.wrapMode=TextureWrapMode.Clamp;
            var colors=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                colors[(height-y-1)*width+x]=pixel(x,y,width,height);
            generated.SetPixels32(colors);generated.Apply(false,true);
            generatedTextures.Add(generated);
            sprites.Add(name,Sprite.Create(generated,new Rect(0,0,width,height),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect));
        }
        static Color32 C(int r,int g,int b) => new Color32((byte)r,(byte)g,(byte)b,255);
        static Color32 BackdropPixel(int x,int y,int w,int h)
        {
            // Staggered workshop plating and a restrained teal light over the work zone.
            // Seams and fasteners stay low contrast so ores and payouts read first.
            int row=y/48,localY=y%48;
            int localX=(x+(row%2)*34)%68;
            float dx=(x-w*.5f)/(w*.5f),dy=(y-h*.49f)/(h*.55f);
            int glow=Mathf.RoundToInt(17*Mathf.Clamp01(1-dx*dx-dy*dy));
            int grain=((x*31+y*57+x*y*3)&7)/3;
            int plate=((x+(row%2)*34)/68+row)%3;
            if(localY==0||localX==0)return C(9+glow/3,17+glow/2,23+glow/2);
            if(localY==1||localX==1)return C(22+glow,37+glow,46+glow);
            bool boltX=localX==4||localX==5||localX==63||localX==64;
            bool boltY=localY==4||localY==5||localY==43||localY==44;
            if(boltX&&boltY)return C(11,20,27);
            if((localX==5||localX==64)&&(localY==3||localY==42))return C(52,65,70);
            return C(13+glow+plate+grain,24+glow+plate+grain,33+glow+plate+grain);
        }
        static Color32 RailPixel(int x,int y,int w,int h)
        {
            if(y==0)return C(209,224,215);
            if(y==1)return C(146,183,186);
            if(y==h-1)return C(14,26,34);
            if(y>=h-3)return C(39,62,69);
            if(x==0||x==w-1)return C(39,62,69);
            if((x==4||x==w-5)&&y>=4&&y<=7)return C(40,50,53);
            return y<5?C(98,136,143):C(70,101,110);
        }
        static Color32 WallPixel(int x,int y,int w,int h)
        {
            if(x==0||x==w-1)return C(22,37,45);
            if(x==1||x==w-2)return C(148,179,181);
            if(x==2||x==w-3)return C(105,139,145);
            if(y%20==0)return C(54,77,85);
            return C(68,93,103);
        }
        static Color32 RamPixel(int x,int y,int w,int h)
        {
            if(x==0||x==w-1||y==0||y==h-1)return C(15,26,33);
            if(y==1)return C(175,199,201);
            if(y<5)return C(91,131,141);
            if(y>=h-5)return y==h-5?C(228,180,82):C(91,119,124);
            if(y==h-6)return C(31,45,48);
            if((x<24||x>=w-24)&&y>=7&&y<19)
                return ((x+y)/6)%2==0?C(208,150,52):C(37,47,51);
            if((x-31)%30<2 && x>=31 && x<w-24 && y>=8 && y<19)return C(57,83,90);
            return y<10?C(123,153,154):C(82,110,117);
        }
        static Color32 BedPixel(int x,int y,int w,int h)
        {
            if(y==0)return C(186,207,202);
            if(y==1)return C(120,155,157);
            if(y>=h-2||x==0||x==w-1)return C(19,33,39);
            if(y>5&&y<h-4&&x%24>=9&&x%24<=13)return C(34,55,60);
            return y<5?C(83,119,125):C(47,76,83);
        }
        public Sprite Ore(int tier) => oreSprites[tier];
        public Sprite Get(string name) => sprites[name];
        public void Dispose()
        {
            foreach(var sprite in sprites.Values) UnityEngine.Object.Destroy(sprite);
            sprites.Clear();
            foreach(var generated in generatedTextures) UnityEngine.Object.Destroy(generated);
            generatedTextures.Clear();UnityEngine.Object.Destroy(texture);
        }
    }
}
