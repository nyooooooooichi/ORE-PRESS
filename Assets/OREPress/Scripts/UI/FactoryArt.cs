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
        }
        void Add(string name,int x,int y,int width,int height)
        {
            sprites.Add(name, Sprite.Create(texture, new Rect(x,texture.height-y-height,width,height),new Vector2(.5f,.5f), 1, 0, SpriteMeshType.FullRect));
        }
        public Sprite Ore(int tier) => oreSprites[tier];
        public Sprite Get(string name) => sprites[name];
        public void Dispose()
        {
            foreach(var sprite in sprites.Values) UnityEngine.Object.Destroy(sprite);
            sprites.Clear();UnityEngine.Object.Destroy(texture);
        }
    }
}
