using System.Collections.Generic;
using UnityEngine;
using OrePress.Physics;

namespace OrePress.Presentation
{
    // A render-only deformation shared by ores and the visible press face.
    // The live circle collider and physical ram stay at their safe contact positions.
    public static class PressVisuals
    {
        // One label follows the hit centroid, with a safe inset at either edge.
        public static float RewardLeft(float center,float labelWidth,float roomWidth) =>
            Mathf.Clamp(center-labelWidth*.5f,8,roomWidth-labelWidth-8);

        // Brief, bounded recoil in design pixels. The UI stays fixed; only the
        // chamber moves together with its colliders' rendered positions.
        public static Vector2 ImpactShake(float age)
        {
            float t=Mathf.Clamp01(age/.095f);
            float envelope=(1-t)*(1-t);
            return new Vector2(Mathf.Sin(t*3*Mathf.PI)*.65f,
                -Mathf.Cos(t*2*Mathf.PI)*1.7f)*envelope;
        }

        public const float SpreadFactor=.65f;
        public readonly struct OrePose
        {
            public readonly Vector2 Center;
            public readonly float Width,Height;
            public OrePose(Vector2 center,float width,float height)
            { Center=center;Width=width;Height=height; }
            public float Bottom => Center.y+FactoryPhysics.Radius*Height;
        }
        public static OrePose Pose(Vector2 physical,float compression)
        {
            float height=Mathf.Clamp(compression,OreBody.MinimumCompression,1);
            if(height>=.9999f)return new OrePose(physical,1,1);
            float radius=FactoryPhysics.Radius;
            float floor=FactoryPhysics.FloorY;
            // At the guide's tip an ore may still be above the horizontal plate.
            // Preserve its local base instead of drawing it through the slope.
            if(physical.x<FactoryPhysics.ReceiverStart.x+radius)
                floor=Mathf.Min(floor,physical.y+radius);
            float center=Mathf.Min(physical.y,floor-radius);
            if(Mathf.Abs(physical.y+radius-floor)<2f)center=floor-radius;
            // Compress the whole column about the receiver, so stacked ores retain
            // their vertical support and the bottom ore remains planted on the bed.
            float y=floor-(floor-center)*height;
            float width=1+(1-height)*SpreadFactor;
            // A temporary spread must also respect the chamber's right wall.
            width=Mathf.Max(1,Mathf.Min(width,(FactoryPhysics.ReceiverEnd.x-physical.x)/radius));
            return new OrePose(new Vector2(physical.x,y),width,height);
        }
        public static float SurfaceY(OrePose pose)
        {
            float dx=Mathf.Max(FactoryPhysics.PressLeft-pose.Center.x,
                Mathf.Max(pose.Center.x-FactoryPhysics.PressRight,0));
            float halfWidth=FactoryPhysics.Radius*pose.Width;
            if(dx>=halfWidth)return float.PositiveInfinity;
            float ratio=dx/halfWidth;
            return pose.Center.y-FactoryPhysics.Radius*pose.Height*Mathf.Sqrt(Mathf.Max(0,1-ratio*ratio));
        }
        public static float HeadY(float physicalRamY,IReadOnlyList<OrePose> poses)
        {
            float height=1;
            foreach(var pose in poses)height=Mathf.Min(height,pose.Height);
            if(height>=.9999f)return physicalRamY;
            float normalBottom=physicalRamY+FactoryPhysics.PressHeight*.5f;
            float projected=FactoryPhysics.FloorY-(FactoryPhysics.FloorY-normalBottom)*height;
            // Follow the flattened stack visually, but stop at the first visible
            // ore surface, including nearby uncompressed and partially overlapped ores.
            float limit=FactoryPhysics.FloorY-FactoryPhysics.Skin;
            foreach(var pose in poses)limit=Mathf.Min(limit,SurfaceY(pose)-FactoryPhysics.Skin);
            return Mathf.Min(projected,limit)-FactoryPhysics.PressHeight*.5f;
        }

        // Exact highlight swatches of the ten original atlas ore palettes.
        static readonly Color32[] BaseColors={
            new Color32(213,138,80,255),new Color32(166,186,194,255),
            new Color32(255,208,92,255),new Color32(94,224,165,255),
            new Color32(114,185,238,255),new Color32(196,147,236,255),
            new Color32(237,130,155,255),new Color32(117,237,241,255),
            new Color32(255,227,139,255),new Color32(219,237,238,255)
        };
        static readonly Color32[] LightColors={
            new Color32(255,208,138,255),new Color32(231,232,216,255),
            new Color32(255,240,172,255),new Color32(180,255,206,255),
            new Color32(196,236,255,255),new Color32(243,201,255,255),
            new Color32(255,202,212,255),new Color32(200,255,244,255),
            new Color32(255,249,207,255),new Color32(255,255,255,255)
        };
        public static Color ParticleColor(int tier,bool light)
        {
            tier=Mathf.Clamp(tier,0,BaseColors.Length-1);
            return light?LightColors[tier]:BaseColors[tier];
        }
    }

    // Layout math kept independent of Canvas so it can be tested on common aspects.
    public readonly struct CompactFactoryLayout
    {
        public const float Margin=10,Gap=6,HeaderHeight=66,NavHeight=42,UpgradeHeight=42,AddHeight=56;
        public readonly float Width,Height,FactoryY,FactoryHeight,AddY,UpgradeY,NavY;
        public CompactFactoryLayout(float width,float height)
        {
            Width=width;Height=height;
            NavY=height-Margin-NavHeight;
            UpgradeY=NavY-Gap-UpgradeHeight;
            AddY=UpgradeY-Gap-AddHeight;
            FactoryY=HeaderHeight+Gap;
            FactoryHeight=AddY-Gap-FactoryY;
        }
        public float FactoryWidth=>Width-2*Margin;
        public float UpgradeWidth=>(Width-2*Margin-Gap)*.5f;
        public float NavWidth=>(Width-2*Margin-2*Gap)/3f;
    }
}
