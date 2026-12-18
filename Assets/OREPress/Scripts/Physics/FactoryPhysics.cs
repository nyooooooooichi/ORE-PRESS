using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrePress.Physics
{
    // A fixed-step, independent 2D physics scene. Real dynamic ores roll/collide until
    // the press reaches a supported ore. The press uses swept contact and a safety
    // clearance, then resizes the actual ore collider together with its sprite.
    public sealed class FactoryPhysics : IDisposable
    {
        public const int Capacity=20;
        public const float PixelsToWorld=.05f;
        public const float OreDiameter=18f;
        public const float PressCenterX=154f;
        public const float PressWidth=88f;
        public const float PressHeight=18f;
        public const float PressHomeY=61f;
        public const float FloorY=165f;
        public const float PressBottomY=FloorY-PressHeight*.5f-1f;
        public const float FixedStep=1f/120f;
        public const float Skin=.5f;
        public const float SquashRatio=.70f;
        public static readonly Vector2 FeedStart=new Vector2(7,103);
        public static readonly Vector2 FeedEnd=new Vector2(61,111);
        public static readonly Vector2 GuideStart=new Vector2(5,129);
        public static readonly Vector2 GuideEnd=new Vector2(103,FloorY);
        public static readonly Vector2 ReceiverStart=new Vector2(103,FloorY);
        public static readonly Vector2 ReceiverEnd=new Vector2(207,FloorY);
        public static readonly Vector2[] SpawnPoints={
            new Vector2(16,85),new Vector2(36,85),new Vector2(55,86),
            new Vector2(16,64),new Vector2(36,64),new Vector2(55,65),
            new Vector2(16,45),new Vector2(36,45),new Vector2(55,45)
        };
        public struct CrushEvent
        {
            public readonly int Id,FeedId,Tier;
            public readonly Vector2 Position;
            public CrushEvent(int id,int feedId,int tier,Vector2 position){Id=id;FeedId=feedId;Tier=tier;Position=position;}
        }
        enum Stroke {Waiting,Descending,Squash,Hold,Returning}
        readonly Scene scene;
        readonly PhysicsScene2D physics;
        readonly List<OreBody> bodies=new List<OreBody>();
        readonly Queue<int> pendingFeeds=new Queue<int>();
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];
        readonly PhysicsMaterial2D oreMaterial,beltMaterial,wallMaterial;
        readonly Collider2D feed,guide,receiver;
        readonly Rigidbody2D ram;
        readonly BoxCollider2D ramShape;
        Stroke stroke;
        OreBody target;
        float accumulator,holdTime,oreBottom;
        int nextId=1,nextFeedId=1;
        bool disposed;
        public IReadOnlyList<OreBody> Active=>bodies; // includes intact retained ores
        public int OreContacts {get;private set;}
        public int Queued=>pendingFeeds.Count;
        public int InLine {get {int n=0;foreach(var o in bodies)if(o.Phase==OrePhase.Feeding||o.Phase==OrePhase.Squeezing)n++;return n;}}
        public int StoredCount {get {int n=0;foreach(var o in bodies)if(o.Phase==OrePhase.Stored)n++;return n;}}
        public bool IsPressing=>stroke==Stroke.Descending||stroke==Stroke.Squash||stroke==Stroke.Hold;
        public float RamY=>ToPixels(ram.position).y;
        public float MaximumVisibleOverlap {get;private set;}
        public bool CanFeed=>!disposed&&pendingFeeds.Count<Capacity&&InLine+pendingFeeds.Count<Capacity;
        public event Action<CrushEvent> Crushed;
        public static Vector2 ToWorld(Vector2 pixel)=>new Vector2(pixel.x*PixelsToWorld,-pixel.y*PixelsToWorld);
        public static Vector2 ToPixels(Vector2 world)=>new Vector2(world.x/PixelsToWorld,-world.y/PixelsToWorld);
        public static Vector2 ShelfPosition(int slot)=>new Vector2(14+(slot%10)*21,218+(slot/10)*21);

        public FactoryPhysics()
        {
            scene=SceneManager.CreateScene("ORE Physics "+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physics=scene.GetPhysicsScene2D();
            oreMaterial=new PhysicsMaterial2D("Ore"){friction=.38f,bounciness=.10f};
            beltMaterial=new PhysicsMaterial2D("Conveyor"){friction=.43f,bounciness=.01f};
            wallMaterial=new PhysicsMaterial2D("Steel"){friction=.18f,bounciness=.01f};
            feed=Segment("Short infeed",FeedStart,FeedEnd,6,beltMaterial);
            guide=Segment("Open transfer ramp",GuideStart,GuideEnd,5,wallMaterial);
            receiver=Segment("Receiving plate",ReceiverStart,ReceiverEnd,7,beltMaterial);
            Segment("Left housing",new Vector2(3,34),new Vector2(3,137),5,wallMaterial,false);
            Segment("Right housing",new Vector2(209,86),new Vector2(209,172),5,wallMaterial,false);
            Segment("Entry upper guard",new Vector2(3,30),new Vector2(76,30),5,wallMaterial);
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
            Vector2 delta=b-a,center=(a+b)/2;
            // Offset by the exact surface normal, so top of collider = drawn surface.
            if(surface)center+=new Vector2(-delta.y,delta.x).normalized*thickness*.5f;
            var go=CreateObject(name,center);
            go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(-delta.y,delta.x)*Mathf.Rad2Deg);
            var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(delta.magnitude,thickness)*PixelsToWorld;
            box.sharedMaterial=material;return box;
        }
        bool FindSpawn(out Vector2 point)
        {
            foreach(var candidate in SpawnPoints)
            {
                bool free=true;
                foreach(var ore in bodies)
                    if((ore.Phase==OrePhase.Feeding||ore.Phase==OrePhase.Squeezing)&&
                        (ore.PositionPixels-candidate).sqrMagnitude<(OreDiameter+Skin)*(OreDiameter+Skin)){free=false;break;}
                if(free){point=candidate;return true;}
            }
            point=default;return false;
        }
        OreBody Reusable(int tier)
        {
            OreBody oldest=null;
            foreach(var ore in bodies)
                if(ore.Phase==OrePhase.Stored)
                {
                    if(oldest==null)oldest=ore;
                    if(ore.Tier==tier)return ore;
                }
            return oldest;
        }
        bool TrySpawnNow(int tier)
        {
            if(!FindSpawn(out var position))return false;
            OreBody ore;
            if(bodies.Count<Capacity)
            {
                var go=CreateObject("Ore "+nextId,position);
                var rb=go.AddComponent<Rigidbody2D>();rb.mass=.7f;rb.gravityScale=2.45f;rb.linearDamping=.12f;rb.angularDamping=.25f;
                rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;rb.interpolation=RigidbodyInterpolation2D.None;
                var shape=go.AddComponent<CapsuleCollider2D>();shape.direction=CapsuleDirection2D.Horizontal;
                shape.sharedMaterial=oreMaterial;
                ore=go.AddComponent<OreBody>();ore.Id=nextId++;ore.Body=rb;ore.Shape=shape;ore.Owner=this;
                bodies.Add(ore);
            }
            else
            {
                // Reinsert a retained whole ore only on an explicit new tap. It is never
                // destroyed/faded. This finite display prevents an infinite collector pile.
                ore=Reusable(tier);if(ore==null)return false;
            }
            ore.FeedId=nextFeedId++;ore.Tier=tier;ore.Paid=false;ore.Phase=OrePhase.Feeding;
            ore.Compression=1;ore.StorageSlot=-1;ore.TransferTime=0;
            var body=ore.Body;body.bodyType=RigidbodyType2D.Dynamic;body.simulated=true;
            body.position=ToWorld(position);body.rotation=0;
            ore.Shape.size=new Vector2(OreDiameter,OreDiameter)*PixelsToWorld;ore.Shape.enabled=true;
            body.linearVelocity=new Vector2(1.4f,-.1f);body.angularVelocity=-120f;
            return true;
        }
        public bool TryFeed(int tier)
        {
            if(tier<0||tier>9||!CanFeed)return false;
            if(pendingFeeds.Count==0&&TrySpawnNow(tier))return true;
            // Only overflow taps are queued, never dropped or spawned on top of another body.
            pendingFeeds.Enqueue(tier);return true;
        }
        internal void RecordOreContact()=>OreContacts++;

        public void Advance(float seconds,float cycle)
        {
            if(disposed||seconds<=0||float.IsNaN(seconds)||float.IsInfinity(seconds))return;
            accumulator+=Mathf.Min(.1f,seconds);cycle=Mathf.Max(.32f,cycle);
            int steps=0;while(accumulator>=FixedStep&&steps++<16){accumulator-=FixedStep;Step(cycle);}
        }
        void Step(float cycle)
        {
            if(pendingFeeds.Count>0&&TrySpawnNow(pendingFeeds.Peek()))pendingFeeds.Dequeue();
            foreach(var ore in bodies)
            {
                if(ore.Phase!=OrePhase.Feeding)continue;
                var p=ore.PositionPixels;
                if(ore.Shape.IsTouching(feed))Drive(ore.Body,3.25f,18f);
                else if(ore.Shape.IsTouching(guide))Drive(ore.Body,2.7f,12f);
                else if(ore.Shape.IsTouching(receiver))
                {
                    // Collect raw ores beneath the ram, not beyond its edge.
                    float vx=Mathf.Clamp((PressCenterX-p.x)*.095f,-2.15f,2.15f);
                    Drive(ore.Body,vx,12f);
                }
            }
            if(stroke==Stroke.Waiting&&EligibleReceiver()!=null)stroke=Stroke.Descending;
            if(stroke==Stroke.Descending)Descend(cycle);
            else if(stroke==Stroke.Squash)Compress(cycle);
            else if(stroke==Stroke.Hold)
            {
                holdTime+=FixedStep;
                if(holdTime>=Mathf.Max(.055f,cycle*.08f))stroke=Stroke.Returning;
            }
            else if(stroke==Stroke.Returning)Return(cycle);
            if(!physics.Simulate(FixedStep))return;
            EnsureVisibleClearance();
            UpdateTransfers();
            // A rare escape is caught on the entry side rather than erased or paid.
            foreach(var ore in bodies)
                if(ore.Phase==OrePhase.Feeding)
                {
                    var p=ore.PositionPixels;
                    if((p.y>270||p.x<-25||p.x>255)&&FindSpawn(out var entry))
                    {ore.Body.position=ToWorld(entry);ore.Body.linearVelocity=Vector2.zero;ore.Body.angularVelocity=0;}
                }
        }
        static void Drive(Rigidbody2D rb,float speed,float gain)
        {
            float force=Mathf.Clamp((speed-rb.linearVelocity.x)*gain,-55f,55f)*rb.mass;
            rb.AddForce(Vector2.right*force,ForceMode2D.Force);
        }
        bool InReceiver(OreBody ore)
        {
            var p=ore.PositionPixels;float radius=OreDiameter*.5f;
            // Contact/stack support in the clearly defined receiving area, never the infeed.
            return ore.Phase==OrePhase.Feeding&&!ore.Paid&&p.x>=PressCenterX-PressWidth*.5f+radius
                &&p.x<=PressCenterX+PressWidth*.5f-radius
                &&p.y>=FloorY-OreDiameter*2.25f&&p.y<=FloorY-radius+2
                &&Supported(ore,0);
        }
        bool Supported(OreBody ore,int depth)
        {
            if(ore.Shape.IsTouching(receiver))return true;
            if(depth>=Capacity)return false;
            foreach(var other in bodies)
                if(other!=ore&&other.Phase==OrePhase.Feeding&&
                   other.PositionPixels.y>ore.PositionPixels.y+OreDiameter*.2f&&
                   ore.Shape.IsTouching(other.Shape)&&Supported(other,depth+1))return true;
            return false;
        }
        OreBody EligibleReceiver()
        {
            OreBody top=null;
            foreach(var ore in bodies)if(InReceiver(ore)&&(top==null||ore.PositionPixels.y<top.PositionPixels.y))top=ore;
            return top;
        }
        void Descend(float cycle)
        {
            float current=RamY;
            float want=SafeRamY(Mathf.MoveTowards(current,PressBottomY,(PressBottomY-PressHomeY)/(cycle*.40f)*FixedStep),null);
            float distance=Mathf.Max(0,want-current);
            // Sweep the actual head collider through the proposed step, stopping before
            // contact rather than moving into the ore/letting the solver undo penetration.
            int count=ramShape.Cast(Vector2.down,hits,(distance+Skin+.15f)*PixelsToWorld);
            OreBody nearest=null;float closest=float.PositiveInfinity;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];if(hit.collider==null)continue;
                var ore=hit.collider.GetComponent<OreBody>();
                if(ore==null||ore.Owner!=this||ore.Phase!=OrePhase.Feeding)continue;
                if(hit.distance<closest){closest=hit.distance;nearest=ore;}
            }
            if(nearest!=null)
            {
                float end=current+Mathf.Max(0,closest/PixelsToWorld-Skin);
                SetRam(Mathf.Min(want,end));
                if(closest/PixelsToWorld<=distance+Skin+.15f)
                {
                    if(InReceiver(nearest))
                    {
                        // The swept collision has reached the ore surface. Freeze only this
                        // receiver body, preserve its identity, then squash the collider/sprite.
                        target=nearest;target.Phase=OrePhase.Squeezing;
                        target.Body.linearVelocity=Vector2.zero;target.Body.angularVelocity=0;
                        target.Body.bodyType=RigidbodyType2D.Kinematic;target.Body.rotation=0;
                        oreBottom=target.PositionPixels.y+OreDiameter*.5f;
                        stroke=Stroke.Squash;
                    }
                    else stroke=Stroke.Returning; // incoming/side obstruction: no false payout
                    return;
                }
            }
            else SetRam(want);
            if(RamY>=PressBottomY-.02f)stroke=Stroke.Returning;
        }
        float SafeRamY(float desired,OreBody ignore)
        {
            // Conservative bounding-circle clearance also protects against a body entering
            // horizontally between simulation steps, including a pile of rapid-feed ores.
            float allowed=desired;
            float left=PressCenterX-PressWidth*.5f,right=PressCenterX+PressWidth*.5f;
            foreach(var ore in bodies)
            {
                if(ore==ignore||ore.Phase!=OrePhase.Feeding)continue;
                var p=ore.PositionPixels;float radius=OreDiameter*.5f;
                if(p.x+radius<=left||p.x-radius>=right)continue;
                float dx=Mathf.Max(left-p.x,Mathf.Max(p.x-right,0));
                float top=p.y-Mathf.Sqrt(Mathf.Max(0,radius*radius-dx*dx));
                allowed=Mathf.Min(allowed,top-PressHeight*.5f-Skin);
            }
            return Mathf.Max(32f,allowed);
        }
        void Compress(float cycle)
        {
            if(target==null){stroke=Stroke.Returning;return;}
            float amount=FixedStep/Mathf.Max(.10f,cycle*.20f);
            float proposed=Mathf.MoveTowards(target.Compression,SquashRatio,amount*(1-SquashRatio));
            float desired=oreBottom-OreDiameter*proposed-PressHeight*.5f-Skin;
            float safe=SafeRamY(desired,target);
            // Limit the stroke if another uncompressed body is in the way.
            if(safe<desired-.02f)
            {
                stroke=Stroke.Returning;return;
            }
            // Shrink collider before lowering head, preserving bottom support.
            SetCompression(proposed);SetRam(safe);
            if(!target.Paid)
            {
                target.Paid=true;
                Crushed?.Invoke(new CrushEvent(target.Id,target.FeedId,target.Tier,target.PositionPixels));
            }
            if(proposed<=SquashRatio+.001f){holdTime=0;stroke=Stroke.Hold;}
        }
        void Return(float cycle)
        {
            float want=Mathf.MoveTowards(RamY,PressHomeY,(PressBottomY-PressHomeY)/(cycle*.32f)*FixedStep);
            // Raise first, then restore the ore collider only within the freed space.
            SetRam(want);
            if(target!=null)
            {
                float available=(oreBottom-(RamY+PressHeight*.5f+Skin))/OreDiameter;
                SetCompression(Mathf.Clamp(Mathf.Min(1,available),SquashRatio,1));
            }
            if(RamY<=PressHomeY+.02f)
            {
                if(target!=null)
                {
                    SetCompression(1);
                    if(target.Paid)BeginTransfer(target);
                    else
                    {
                        target.Phase=OrePhase.Feeding;target.Body.bodyType=RigidbodyType2D.Dynamic;target.Body.linearVelocity=Vector2.zero;
                    }
                    target=null;
                }
                stroke=Stroke.Waiting;
            }
        }
        void SetRam(float y)=>ram.position=ToWorld(new Vector2(PressCenterX,y));
        void SetCompression(float ratio)
        {
            if(target==null)return;
            target.Compression=ratio;
            target.Shape.size=new Vector2(OreDiameter,OreDiameter*ratio)*PixelsToWorld;
            target.Body.position=ToWorld(new Vector2(target.PositionPixels.x,oreBottom-OreDiameter*ratio*.5f));
        }
        void EnsureVisibleClearance()
        {
            float limit=SafeRamY(RamY,target);
            if(target!=null)
                limit=Mathf.Min(limit,oreBottom-OreDiameter*target.Compression-PressHeight*.5f-Skin);
            if(RamY>limit+.001f)
            {
                SetRam(Mathf.Max(32f,limit));
                if(stroke==Stroke.Descending||stroke==Stroke.Squash||stroke==Stroke.Hold)stroke=Stroke.Returning;
            }
            // Inspect actual collider separation post-step. This is only diagnostic; any
            // correction is made before the UI renders, without burying the ram in sprites.
            foreach(var ore in bodies)
            {
                if(ore.Phase!=OrePhase.Feeding&&ore.Phase!=OrePhase.Squeezing)continue;
                var separation=ramShape.Distance(ore.Shape);
                if(separation.isValid&&separation.isOverlapped)
                {
                    SetRam(Mathf.Max(32f,RamY+separation.distance/PixelsToWorld-Skin));
                    if(stroke!=Stroke.Waiting)stroke=Stroke.Returning;
                }
            }
            foreach(var ore in bodies)
                if(ore.Phase==OrePhase.Feeding||ore.Phase==OrePhase.Squeezing)
                {
                    var d=ramShape.Distance(ore.Shape);
                    if(d.isValid)MaximumVisibleOverlap=Mathf.Max(MaximumVisibleOverlap,Mathf.Max(0,-d.distance/PixelsToWorld));
                }
        }
        int FirstShelfSlot()
        {
            for(int i=0;i<Capacity;i++)
            {
                bool used=false;foreach(var ore in bodies)if(ore.StorageSlot==i){used=true;break;}
                if(!used)return i;
            }
            return 0;
        }
        void BeginTransfer(OreBody ore)
        {
            // The receiver's front outlet is a separate collection plane. Keep the same
            // ore and sprite, carry it visibly to a shelf slot; do not delete or fade it.
            ore.Phase=OrePhase.Transfer;ore.Shape.enabled=false;ore.Body.bodyType=RigidbodyType2D.Kinematic;
            ore.StorageSlot=FirstShelfSlot();ore.TransferStart=ore.PositionPixels;ore.TransferTime=0;
        }
        void UpdateTransfers()
        {
            foreach(var ore in bodies)
            {
                if(ore.Phase!=OrePhase.Transfer)continue;
                ore.TransferTime+=FixedStep;
                Vector2 end=ShelfPosition(ore.StorageSlot),from=ore.TransferStart;
                float t=Mathf.Clamp01(ore.TransferTime/.54f);
                Vector2 middle=new Vector2(from.x,196);
                Vector2 pos=t<.40f?Vector2.Lerp(from,middle,t/.40f):Vector2.Lerp(middle,end,(t-.40f)/.60f);
                ore.Body.position=ToWorld(pos);ore.Body.rotation=Mathf.Lerp(ore.Body.rotation,0,.4f);
                if(t>=1){ore.Phase=OrePhase.Stored;ore.Body.position=ToWorld(end);}
            }
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;Crushed=null;
            foreach(var ore in bodies)if(ore!=null)UnityEngine.Object.Destroy(ore.gameObject);
            bodies.Clear();pendingFeeds.Clear();
            if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            UnityEngine.Object.Destroy(oreMaterial);UnityEngine.Object.Destroy(beltMaterial);UnityEngine.Object.Destroy(wallMaterial);
        }
    }
}
