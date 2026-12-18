using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrePress.Physics
{
    // Independent Unity 2D physics scene. World coordinates are independent of the UI aspect ratio.
    // Input spawns bodies; only an actual descending press collider contact emits a crush event.
    public sealed class FactoryPhysics : IDisposable
    {
        public const int Capacity=20;
        public const float PixelsToWorld=.05f;
        public const float OreDiameter=18f;
        public const float PressCenterX=145f;
        public const float PressWidth=106f;
        public const float PressHeight=19f;
        public const float PressHomeY=65f;
        public const float PressBottomY=151f;
        public static readonly Vector2 FeedStart=new Vector2(5,101);
        public static readonly Vector2 FeedEnd=new Vector2(92,116);
        public const float FloorY=165f;
        public const float FixedStep=1f/120f;
        public struct CrushEvent
        {
            public readonly int Id,Tier;
            public readonly Vector2 Position;
            public CrushEvent(int id,int tier,Vector2 position){Id=id;Tier=tier;Position=position;}
        }
        enum Phase {Waiting,Descending,Returning}
        readonly Scene scene;
        readonly PhysicsScene2D physics;
        readonly List<OreBody> active=new List<OreBody>();
        readonly List<OreBody> pending=new List<OreBody>();
        readonly PhysicsMaterial2D oreMaterial, beltMaterial, wallMaterial;
        readonly Collider2D feed,floor;
        readonly Rigidbody2D ram;
        Phase phase;
        float accumulator;
        int nextId=1;
        bool disposed;
        public IReadOnlyList<OreBody> Active=>active;
        public int OreContacts {get;private set;}
        public bool IsPressing=>phase==Phase.Descending;
        public float RamY=>ToPixels(ram.position).y;
        public bool CanFeed=>!disposed&&active.Count<Capacity&&FindSpawn(out _);
        public event Action<CrushEvent> Crushed;
        public static Vector2 ToWorld(Vector2 pixel)=>new Vector2(pixel.x*PixelsToWorld,-pixel.y*PixelsToWorld);
        public static Vector2 ToPixels(Vector2 world)=>new Vector2(world.x/PixelsToWorld,-world.y/PixelsToWorld);

        public FactoryPhysics()
        {
            scene=SceneManager.CreateScene("ORE Physics "+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physics=scene.GetPhysicsScene2D();
            oreMaterial=new PhysicsMaterial2D("Ore Contact"){friction=.36f,bounciness=.14f};
            beltMaterial=new PhysicsMaterial2D("Conveyor Contact"){friction=.42f,bounciness=.02f};
            wallMaterial=new PhysicsMaterial2D("Steel Contact"){friction=.2f,bounciness=.02f};
            feed=Segment("Infeed conveyor",FeedStart,FeedEnd,6,beltMaterial);
            floor=Segment("Press anvil",new Vector2(4,FloorY),new Vector2(207,FloorY),8,beltMaterial);
            Segment("Left containment",new Vector2(1,30),new Vector2(1,175),5,wallMaterial);
            Segment("Right containment",new Vector2(207,35),new Vector2(207,175),5,wallMaterial);
            Segment("Top containment",new Vector2(1,28),new Vector2(207,28),5,wallMaterial);
            var go=CreateObject("Hydraulic ram",new Vector2(PressCenterX,PressHomeY));
            ram=go.AddComponent<Rigidbody2D>();ram.bodyType=RigidbodyType2D.Kinematic;ram.gravityScale=0;
            ram.interpolation=RigidbodyInterpolation2D.None;
            var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(PressWidth,PressHeight)*PixelsToWorld;box.sharedMaterial=wallMaterial;
            go.AddComponent<PressContact>().Owner=this;
        }
        GameObject CreateObject(string name,Vector2 pixels)
        {
            var go=new GameObject(name);go.transform.position=ToWorld(pixels);
            SceneManager.MoveGameObjectToScene(go,scene);return go;
        }
        Collider2D Segment(string name,Vector2 a,Vector2 b,float thickness,PhysicsMaterial2D material)
        {
            // Get a collider whose top face follows the visible belt/anvil surface.
            Vector2 delta=b-a;Vector2 center=(a+b)/2;
            bool horizontal=Mathf.Abs(delta.x)>=Mathf.Abs(delta.y);
            if(horizontal)center.y+=thickness/2; 
            var go=CreateObject(name,center);
            go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(-delta.y,delta.x)*Mathf.Rad2Deg);
            var collider=go.AddComponent<BoxCollider2D>();collider.size=new Vector2(delta.magnitude,thickness)*PixelsToWorld;
            collider.sharedMaterial=material;return collider;
        }
        bool FindSpawn(out Vector2 point)
        {
            // Several physical entry positions allow rapid taps and avoid overlapping colliders.
            // If the throat is crowded, show a temporary LINE FULL state rather than silently
            // spawning inside another ore or generating an invisible queue.
            Vector2[] positions={new Vector2(15,85),new Vector2(34,79),new Vector2(15,64),new Vector2(34,57),new Vector2(54,69),new Vector2(16,43)};
            foreach(var candidate in positions)
            {
                bool open=true;
                foreach(var ore in active)if(!ore.Crushed&&(ore.PositionPixels-candidate).sqrMagnitude<OreDiameter*OreDiameter){open=false;break;}
                if(open){point=candidate;return true;}
            }
            point=default;return false;
        }
        public bool TryFeed(int tier)
        {
            if(disposed||tier<0||tier>9||active.Count>=Capacity||!FindSpawn(out var position))return false;
            var go=CreateObject("Ore "+nextId,position);
            var rb=go.AddComponent<Rigidbody2D>();
            rb.bodyType=RigidbodyType2D.Dynamic;rb.mass=.7f;rb.gravityScale=2.6f;
            rb.linearDamping=.14f;rb.angularDamping=.35f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            rb.interpolation=RigidbodyInterpolation2D.None;
            var shape=go.AddComponent<CircleCollider2D>();shape.radius=OreDiameter*.5f*PixelsToWorld;shape.sharedMaterial=oreMaterial;
            var ore=go.AddComponent<OreBody>();ore.Id=nextId++;ore.Tier=tier;ore.Body=rb;ore.Shape=shape;ore.Owner=this;
            active.Add(ore);
            rb.linearVelocity=new Vector2(1.65f,-.15f);rb.angularVelocity=-130f;
            return true;
        }
        internal void RecordOreContact()=>OreContacts++;

        public void Advance(float activeSeconds,float cycleSeconds)
        {
            if(disposed||activeSeconds<=0||float.IsNaN(activeSeconds)||float.IsInfinity(activeSeconds))return;
            accumulator+=Mathf.Min(.1f,activeSeconds);cycleSeconds=Mathf.Max(.32f,cycleSeconds);
            int steps=0;
            while(accumulator>=FixedStep&&steps++<16)
            {
                accumulator-=FixedStep;Step(cycleSeconds);
            }
        }
        void Step(float cycle)
        {
            // Physical traction affects bodies in contact with a conveyor; it never teleports.
            foreach(var ore in active)
            {
                if(ore.Crushed)continue;
                var rb=ore.Body;var pos=ore.PositionPixels;
                if(ore.Shape.IsTouching(feed))
                    Drive(rb,2.9f,20f);
                else if(ore.Shape.IsTouching(floor)&&pos.x<PressCenterX-12)
                    Drive(rb,2.6f,16f);
            }
            if(phase==Phase.Waiting)
            {
                foreach(var ore in active)
                {
                    var pos=ore.PositionPixels;
                    if(!ore.Crushed&&pos.x>=98&&pos.y>=128&&pos.y<=FloorY+1){phase=Phase.Descending;break;}
                }
            }
            float current=RamY,target=current;
            if(phase==Phase.Descending)
                target=Mathf.MoveTowards(current,PressBottomY,(PressBottomY-PressHomeY)/(cycle*.47f)*FixedStep);
            else if(phase==Phase.Returning)
                target=Mathf.MoveTowards(current,PressHomeY,(PressBottomY-PressHomeY)/(cycle*.53f)*FixedStep);
            bool reachBottom=phase==Phase.Descending&&target>=PressBottomY-.01f;
            bool reachTop=phase==Phase.Returning&&target<=PressHomeY+.01f;
            ram.MovePosition(ToWorld(new Vector2(PressCenterX,target)));
            // PhysicsScene2D dispatches collider contacts; only ReportPressContact queues payouts.
            if(!physics.Simulate(FixedStep))return;
            ProcessCrushes();
            if(reachBottom)phase=Phase.Returning;else if(reachTop)phase=Phase.Waiting;
            // Fail-safe for genuinely escaped bodies: no reward for leaving the machine.
            for(int i=active.Count-1;i>=0;i--)
            {
                var body=active[i];var p=body.PositionPixels;
                if(p.y>245||p.x<-50||p.x>260){active.RemoveAt(i);DestroyBody(body);}
            }
        }
        static void Drive(Rigidbody2D body,float targetSpeed,float gain)
        {
            float force=Mathf.Clamp((targetSpeed-body.linearVelocity.x)*gain,-60f,60f)*body.mass;
            body.AddForce(Vector2.right*force,ForceMode2D.Force);
        }
        internal void ReportPressContact(Collision2D collision)
        {
            if(disposed||phase!=Phase.Descending||collision.contactCount==0)return;
            var ore=collision.gameObject.GetComponent<OreBody>();
            if(ore==null||ore.Owner!=this||ore.Crushed)return;
            Vector2 pos=ore.PositionPixels;
            // A valid crush is a real contact beneath the lowering head, not a side swipe.
            if(pos.y<=RamY+2f||Mathf.Abs(pos.x-PressCenterX)>PressWidth*.5f+OreDiameter*.2f)return;
            ore.Crushed=true;pending.Add(ore);
        }
        void ProcessCrushes()
        {
            foreach(var ore in pending)
            {
                if(!active.Remove(ore))continue;
                var e=new CrushEvent(ore.Id,ore.Tier,ore.PositionPixels);
                DestroyBody(ore);
                Crushed?.Invoke(e);
            }
            pending.Clear();
        }
        static void DestroyBody(OreBody ore)
        {
            ore.Shape.enabled=false;ore.Body.simulated=false;
            UnityEngine.Object.Destroy(ore.gameObject);
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;Crushed=null;
            foreach(var ore in active)if(ore!=null)DestroyBody(ore);
            active.Clear();pending.Clear();
            if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            UnityEngine.Object.Destroy(oreMaterial);UnityEngine.Object.Destroy(beltMaterial);UnityEngine.Object.Destroy(wallMaterial);
        }
    }
}
