using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrePress.Physics
{
    // Persistent physical inventory. Exact circle/rectangle contact geometry stops the
    // ram at the first actual ore surface, including an ore at the edge of a pile.
    // No despawn, transfer, queue, or automatic creation on a press stroke.
    public sealed class FactoryPhysics : IDisposable
    {
        public const int Capacity = 20;
        public const float PixelsToWorld = .05f;
        public const float RoomWidth = 300f;
        public const float OreDiameter = 11.2f;
        public const float Radius = OreDiameter * .5f;
        public const float PressLeft = 64f, PressRight = 295f;
        public const float PressCenterX = (PressLeft + PressRight) * .5f;
        public const float PressWidth = PressRight - PressLeft;
        public const float PressHeight = 16f;
        public const float PressHomeY = 61f;
        public const float FloorY = 164f;
        public const float FixedStep = 1f / 120f;
        public const float Skin = .12f;
        public const float ContactTolerance = .22f;
        public static readonly Vector2 FeedStart = new Vector2(7,99);
        public static readonly Vector2 FeedEnd = new Vector2(34,105);
        public static readonly Vector2 GuideStart = new Vector2(5,118);
        public static readonly Vector2 GuideEnd = new Vector2(63,FloorY);
        public static readonly Vector2 ReceiverStart = GuideEnd;
        public static readonly Vector2 ReceiverEnd = new Vector2(296,FloorY);
        public static readonly Vector2 LeftWallStart = new Vector2(3,33), LeftWallEnd = new Vector2(3,124);
        public static readonly Vector2 RightWallStart = new Vector2(298,43), RightWallEnd = new Vector2(298,172);
        public static readonly Vector2 ShieldStart = new Vector2(62,29), ShieldEnd = new Vector2(62,116);
        public static readonly Vector2 GuardStart = new Vector2(3,29), GuardEnd = new Vector2(61,29);
        static readonly Vector2[] Entry = {
            new Vector2(14,85),new Vector2(28,85),new Vector2(42,88),new Vector2(54,91),
            new Vector2(14,71),new Vector2(28,71),new Vector2(42,74),new Vector2(54,77),
            new Vector2(14,57),new Vector2(28,57),new Vector2(42,60),new Vector2(54,63),
            new Vector2(14,43),new Vector2(28,43),new Vector2(42,46),new Vector2(54,49)
        };
        public struct CrushEvent
        {
            public readonly int Id, StrokeId, Tier;
            public readonly Vector2 Position;
            public CrushEvent(int id,int strokeId,int tier,Vector2 position)
            { Id=id;StrokeId=strokeId;Tier=tier;Position=position; }
        }
        enum Stroke { Waiting, Down, Impact, Up }
        readonly Scene scene;
        readonly PhysicsScene2D physics;
        readonly List<OreBody> bodies = new List<OreBody>();
        readonly List<OreBody> chamber = new List<OreBody>();
        readonly List<OreBody> struck = new List<OreBody>();
        readonly PhysicsMaterial2D oreMaterial, beltMaterial, wallMaterial;
        readonly Collider2D feed, guide, receiver;
        readonly Rigidbody2D ram;
        readonly BoxCollider2D ramShape;
        Stroke stroke;
        float accumulator, phaseTime, impactRamY;
        int nextId=1, strokeId;
        bool released, disposed;
        public IReadOnlyList<OreBody> Active => bodies;
        public int OreContacts { get; private set; }
        public int StrokeCount => strokeId;
        public bool IsPressing => stroke==Stroke.Down || stroke==Stroke.Impact;
        public float RamY => ToPixels(ram.position).y;
        public float MaximumVisibleOverlap { get; private set; }
        public bool CanAdd => !disposed && bodies.Count<Capacity && FindEntry(out _);
        public event Action<CrushEvent> Crushed;
        public static Vector2 ToWorld(Vector2 pixels) => new Vector2(pixels.x*PixelsToWorld,-pixels.y*PixelsToWorld);
        public static Vector2 ToPixels(Vector2 world) => new Vector2(world.x/PixelsToWorld,-world.y/PixelsToWorld);

        public FactoryPhysics()
        {
            scene=SceneManager.CreateScene("ORE Physics "+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physics=scene.GetPhysicsScene2D();
            oreMaterial=new PhysicsMaterial2D("Ore"){friction=.3f,bounciness=.14f};
            beltMaterial=new PhysicsMaterial2D("Conveyor"){friction=.45f,bounciness=.02f};
            wallMaterial=new PhysicsMaterial2D("Steel"){friction=.15f,bounciness=.04f};
            feed=Segment("Short infeed",FeedStart,FeedEnd,9,beltMaterial);
            guide=Segment("Open guide",GuideStart,GuideEnd,5,wallMaterial);
            receiver=Segment("Receiving bed",ReceiverStart,ReceiverEnd,8,beltMaterial);
            Segment("Left wall",LeftWallStart,LeftWallEnd,4,wallMaterial,false);
            Segment("Right wall",RightWallStart,RightWallEnd,4,wallMaterial,false);
            Segment("Entry guard",GuardStart,GuardEnd,4,wallMaterial);
            Segment("Infeed shield",ShieldStart,ShieldEnd,4,wallMaterial,false);
            var go=CreateObject("Hydraulic ram",new Vector2(PressCenterX,PressHomeY));
            ram=go.AddComponent<Rigidbody2D>();ram.bodyType=RigidbodyType2D.Kinematic;ram.gravityScale=0;
            ram.interpolation=RigidbodyInterpolation2D.None;
            ramShape=go.AddComponent<BoxCollider2D>();ramShape.size=new Vector2(PressWidth,PressHeight)*PixelsToWorld;
            ramShape.sharedMaterial=wallMaterial;
        }
        GameObject CreateObject(string name,Vector2 pixels)
        {
            var go=new GameObject(name);go.transform.position=ToWorld(pixels);
            SceneManager.MoveGameObjectToScene(go,scene);return go;
        }
        Collider2D Segment(string name,Vector2 a,Vector2 b,float thickness,PhysicsMaterial2D material,bool surface=true)
        {
            Vector2 delta=b-a,center=(a+b)*.5f;
            if(surface)center+=new Vector2(-delta.y,delta.x).normalized*thickness*.5f;
            var go=CreateObject(name,center);
            go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(-delta.y,delta.x)*Mathf.Rad2Deg);
            var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(delta.magnitude,thickness)*PixelsToWorld;
            box.sharedMaterial=material;return box;
        }
        bool IsFree(Vector2 p,OreBody ignore=null)
        {
            foreach(var ore in bodies)
                if(ore!=ignore && (ore.PositionPixels-p).sqrMagnitude < (OreDiameter+.65f)*(OreDiameter+.65f))return false;
            return true;
        }
        bool FindEntry(out Vector2 position,OreBody ignore=null)
        {
            foreach(var p in Entry)if(IsFree(p,ignore)){position=p;return true;}
            position=default;return false;
        }
        OreBody CreateOre(int tier,Vector2 position,bool arrived)
        {
            var go=CreateObject("Ore "+nextId,position);
            var rb=go.AddComponent<Rigidbody2D>();
            rb.mass=.55f;rb.gravityScale=2.2f;rb.linearDamping=.14f;rb.angularDamping=.14f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;rb.interpolation=RigidbodyInterpolation2D.None;
            var shape=go.AddComponent<CircleCollider2D>();
            shape.radius=Radius*PixelsToWorld;shape.sharedMaterial=oreMaterial;
            var ore=go.AddComponent<OreBody>();
            ore.Id=nextId++;ore.Tier=tier;ore.Body=rb;ore.Shape=shape;ore.Owner=this;ore.Arrived=arrived;
            rb.linearVelocity=arrived?Vector2.zero:new Vector2(1.05f,-.05f);
            rb.angularVelocity=arrived?0:-120;
            bodies.Add(ore);return ore;
        }
        // The UI calls this exclusively after a successful persisted ADD ORE transaction.
        public bool TryAddOre(int tier)
        {
            if(disposed||tier<0||tier>=10||bodies.Count>=Capacity||!FindEntry(out var p))return false;
            CreateOre(tier,p,false);return true;
        }
        // Rebuild exactly the saved ownership on startup, with no reward on restoration.
        public void RestoreInventory(int[] inventory)
        {
            if(disposed||bodies.Count!=0||inventory==null||inventory.Length!=10)throw new InvalidOperationException("Invalid inventory restore");
            int total=0;foreach(int n in inventory){if(n<0||n>Capacity-total)throw new ArgumentException("Invalid ore count");total+=n;}
            int index=0;
            for(int tier=0;tier<inventory.Length;tier++)
                for(int i=0;i<inventory[tier];i++)
                    CreateOre(tier,new Vector2(TargetX(index++,total),FloorY-Radius-.12f),false);
        }
        public bool CanMergeTier(int tier)
        {
            if(tier<0||tier>=9)return false;
            int n=0;foreach(var ore in bodies)if(ore.Tier==tier&&++n>=2)return true;
            return false;
        }
        public bool TryMerge(int tier)
        {
            if(!CanMergeTier(tier))return false;
            OreBody first=null,second=null;
            foreach(var ore in bodies)
                if(ore.Tier==tier){if(first==null)first=ore;else{second=ore;break;}}
            // Merge is the sole gameplay action that reduces body count; the other body
            // becomes the higher tier at its existing physical position.
            if(second.Arrived&&!first.Arrived){var temp=first;first=second;second=temp;}
            first.Tier++;first.ImpactAge=0;
            struck.Remove(second);chamber.Remove(second);bodies.Remove(second);
            second.Shape.enabled=false;second.Body.simulated=false;UnityEngine.Object.Destroy(second.gameObject);
            return true;
        }
        internal void RecordOreContact()=>OreContacts++;
        public void Advance(float seconds,float cycle)
        {
            if(disposed||seconds<=0||float.IsNaN(seconds)||float.IsInfinity(seconds))return;
            accumulator+=Mathf.Min(.1f,seconds);cycle=Mathf.Max(.32f,cycle);
            int steps=0;while(accumulator>=FixedStep&&steps++<16){accumulator-=FixedStep;Step(cycle);}
        }
        public static float TargetX(int index,int count)
        {
            float mid=(ReceiverStart.x+ReceiverEnd.x)*.5f;
            if(count<=1)return mid;
            float span=Mathf.Min((count-1)*(OreDiameter+4f),ReceiverEnd.x-ReceiverStart.x-OreDiameter-3f);
            return mid-span*.5f+index*(span/(count-1));
        }
        static void Drive(Rigidbody2D body,float speed,float gain)
        {
            float force=Mathf.Clamp((speed-body.linearVelocity.x)*gain,-50f,50f)*body.mass;
            body.AddForce(Vector2.right*force,ForceMode2D.Force);
        }
        void Step(float cycle)
        {
            chamber.Clear();
            foreach(var ore in bodies)
            {
                ore.ImpactAge+=FixedStep;
                var p=ore.PositionPixels;
                if(p.x>=ReceiverStart.x-Radius*.25f&&p.x<=ReceiverEnd.x&&p.y>FloorY-3*OreDiameter)
                {
                    if(!ore.Arrived)
                    {
                        if(ore.Shape.IsTouching(receiver))ore.Arrived=true;
                        else foreach(var other in bodies)
                            if(other!=ore&&other.Arrived&&ore.Shape.IsTouching(other.Shape)){ore.Arrived=true;break;}
                    }
                    chamber.Add(ore);
                }
                else if(ore.Shape.IsTouching(feed))Drive(ore.Body,3.0f,17f);
                else if(ore.Shape.IsTouching(guide))Drive(ore.Body,2.5f,14f);
            }
            // Physically distribute the pile over a wide bed, avoiding a jam at the
            // bottom of the guide. Apply forces only; never snap ore positions to slots.
            chamber.Sort((a,b)=>a.PositionPixels.x.CompareTo(b.PositionPixels.x));
            for(int i=0;i<chamber.Count;i++)
            {
                var ore=chamber[i];
                float vx=Mathf.Clamp((TargetX(i,chamber.Count)-ore.PositionPixels.x)*.14f,-2.1f,2.1f);
                Drive(ore.Body,vx,12f);
            }
            phaseTime+=FixedStep;
            switch(stroke)
            {
                case Stroke.Waiting:
                    if(phaseTime>=cycle*.10f&&HasReadyOre()){strokeId++;stroke=Stroke.Down;phaseTime=0;struck.Clear();}
                    break;
                case Stroke.Down: Descend(cycle);break;
                case Stroke.Impact:
                    if(phaseTime>=Mathf.Max(.045f,cycle*.08f)){stroke=Stroke.Up;phaseTime=0;}
                    break;
                case Stroke.Up: Retract(cycle);break;
            }
            if(!physics.Simulate(FixedStep))return;
            ProtectHead();
            foreach(var ore in bodies)
            {
                Vector2 p=ore.PositionPixels;
                // Exceptional physics escape: restore the same owned object to a clear
                // entry, never delete it or award a coin for recovery.
                if((p.y>FloorY+60||p.x<-20||p.x>RoomWidth+20)&&FindEntry(out var entry,ore))
                {
                    ore.Body.position=ToWorld(entry);ore.Body.linearVelocity=Vector2.zero;ore.Body.angularVelocity=0;ore.Arrived=false;
                }
            }
        }
        bool Ready(OreBody ore)
        {
            var p=ore.PositionPixels;
            return ore.Arrived&&p.x>=ReceiverStart.x&&p.x<=ReceiverEnd.x
                &&p.y>=FloorY-3*OreDiameter&&p.y<=FloorY+1;
        }
        bool HasReadyOre()
        {
            foreach(var ore in bodies)if(Ready(ore))return true;
            return false;
        }
        // Contact y of a horizontal head underside with a circular ore.
        // Positive infinity means the ore does not overlap the head horizontally.
        public static float ContactY(Vector2 center)
        {
            float dx=Mathf.Max(PressLeft-center.x,Mathf.Max(center.x-PressRight,0));
            if(dx>=Radius)return float.PositiveInfinity;
            return center.y-Mathf.Sqrt(Radius*Radius-dx*dx);
        }
        float SafeBottom()
        {
            float bottom=FloorY-Skin;
            foreach(var ore in bodies)bottom=Mathf.Min(bottom,ContactY(ore.PositionPixels)-Skin);
            return bottom;
        }
        void SetRam(float y)=>ram.position=ToWorld(new Vector2(PressCenterX,y));
        void Descend(float cycle)
        {
            float desiredBottom=RamY+PressHeight*.5f+
                (FloorY-PressHomeY)/(Mathf.Max(.12f,cycle*.43f))*FixedStep;
            float safe=SafeBottom();
            SetRam(Mathf.Min(desiredBottom,safe)-PressHeight*.5f);
            if(desiredBottom<safe)return;
            // No conflicting second gate for a contact at the edge of the chamber:
            // one physical sweep reaches the circle surface and starts the impact.
            foreach(var ore in bodies)
            {
                float surface=ContactY(ore.PositionPixels);
                if(surface>safe+Skin+ContactTolerance||!Ready(ore)||ore.LastStroke==strokeId)continue;
                ore.LastStroke=strokeId;ore.Hits++;ore.ImpactAge=0;struck.Add(ore);
                Crushed?.Invoke(new CrushEvent(ore.Id,strokeId,ore.Tier,ore.PositionPixels));
            }
            impactRamY=RamY;released=false;phaseTime=0;
            stroke=struck.Count>0?Stroke.Impact:Stroke.Up;
        }
        void Retract(float cycle)
        {
            float y=Mathf.MoveTowards(RamY,PressHomeY,(FloorY-PressHomeY)/Mathf.Max(.10f,cycle*.29f)*FixedStep);
            SetRam(Mathf.Min(y,SafeBottom()-PressHeight*.5f));
            // Tiny physical rebound after clearance, so an ore stays lively in the same
            // bed instead of being transported elsewhere or getting trapped under a pile.
            if(!released&&(RamY<=impactRamY-13f||RamY<=PressHomeY+.01f))
            {
                released=true;
                foreach(var ore in struck)
                    if(ore!=null)
                    {
                        float direction=(ore.Id+strokeId)%2==0?1f:-1f;
                        ore.Body.AddForce(new Vector2(direction*.65f,1.65f+(ore.Id%3)*.20f)*ore.Body.mass,ForceMode2D.Impulse);
                    }
            }
            if(RamY<=PressHomeY+.01f){stroke=Stroke.Waiting;phaseTime=0;}
        }
        void ProtectHead()
        {
            // A moving ore may approach during a fixed step. Lift before the UI renders;
            // if descending, let the next step process the contact instead of aborting it.
            float limit=SafeBottom()-PressHeight*.5f;
            if(RamY>limit)SetRam(limit);
            foreach(var ore in bodies)
            {
                var p=ore.PositionPixels;
                float dx=Mathf.Max(PressLeft-p.x,Mathf.Max(p.x-PressRight,0));
                float dy=Mathf.Max(Mathf.Abs(p.y-RamY)-PressHeight*.5f,0);
                MaximumVisibleOverlap=Mathf.Max(MaximumVisibleOverlap,Mathf.Max(0,Radius-Mathf.Sqrt(dx*dx+dy*dy)));
            }
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;Crushed=null;
            bodies.Clear();chamber.Clear();struck.Clear();
            if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            UnityEngine.Object.Destroy(oreMaterial);UnityEngine.Object.Destroy(beltMaterial);UnityEngine.Object.Destroy(wallMaterial);
        }
    }
}
