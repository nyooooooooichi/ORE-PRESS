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
        public const float OreDiameter = 20f;
        public const float NormalGravity = 2.2f;
        public const float Radius = OreDiameter * .5f;
        public const float PressLeft = 78f, PressRight = 295f;
        public const float PressCenterX = (PressLeft + PressRight) * .5f;
        public const float PressWidth = PressRight - PressLeft;
        public const float PressHeight = 24f;
        public const float PressHomeY = 61f;
        // Translate the proven short inlet and floor together. Extra height is
        // reserved for the working chamber, not a longer conveyor.
        public const float InletOffsetY = 40f;
        public const float FloorY = 164f + InletOffsetY;
        public const float FrameHeight = FloorY + 20f;
        public const float ShaftWidth = 24f;
        public const float ShaftTopY = 36f;
        public const float FixedStep = 1f / 120f;
        public const float Skin = .12f;
        public const float ContactTolerance = .22f;
        public const float BraceGap = 3.6f;
        public const float RestoreSpacing = OreDiameter + .65f;
        public static int BedRowCapacity => Mathf.FloorToInt((ReceiverEnd.x-ReceiverStart.x-4f)/RestoreSpacing);
        public static float BraceSeconds(float cycle) => Mathf.Clamp(cycle*.033f,.025f,.041f);
        public static float ImpactSeconds(float cycle) => Mathf.Clamp(cycle*.075f,.058f,.090f);
        // A real visible continuation of the downward stroke after first contact.
        public static float SquashSeconds(float cycle) => Mathf.Clamp(cycle*.031f,.025f,.039f);
        // Allocate one whole solver step per late grade, alternating descent
        // and lift. A fractional reduction alone disappears at 120 Hz.
        static int FastSteps(float cycle) => Mathf.Clamp(Mathf.FloorToInt((.32f-cycle)*100f+.5f),0,8);
        public static float ApproachSeconds(float cycle) => cycle>=.32f ? cycle*.30f :
            (.32f*.30f - (FastSteps(cycle)/2)*FixedStep);
        public static float LiftSeconds(float cycle) => cycle>=.32f ? cycle*.33f :
            (.32f*.33f - ((FastSteps(cycle)+1)/2)*FixedStep);
        // Even maximum speed keeps a short pocket of time for a visible hop.
        static float WaitSeconds(float cycle) => Mathf.Max(.080f,cycle*.09f);
        // Keep the 27x6 belt run. The wider exit and higher guard tip
        // prevent two circles bridging the belt lip and the vertical shield.
        public static readonly Vector2 FeedStart = new Vector2(3,99+InletOffsetY);
        public static readonly Vector2 FeedEnd = new Vector2(30,105+InletOffsetY);
        public static readonly Vector2 GuideStart = new Vector2(5,118+InletOffsetY);
        public static readonly Vector2 GuideEnd = new Vector2(77,FloorY);
        public static readonly Vector2 ReceiverStart = GuideEnd;
        public static readonly Vector2 ReceiverEnd = new Vector2(296,FloorY);
        public static readonly Vector2 LeftWallStart = new Vector2(3,46), LeftWallEnd = new Vector2(3,124+InletOffsetY);
        public static readonly Vector2 RightWallStart = new Vector2(298,43), RightWallEnd = new Vector2(298,FloorY+8);
        public static readonly Vector2 ShieldStart = new Vector2(75,42), ShieldEnd = new Vector2(75,127);
        public static readonly Vector2 GuardStart = new Vector2(3,42), GuardEnd = new Vector2(74,42);
        // Larger circles are kept clear of the inlet guard, belt and vertical shield.
        // Three columns have room for the full physical diameter, even during rapid buys.
        static readonly Vector2[] Entry = {
            new Vector2(16,128),new Vector2(39,128),new Vector2(61,128),
            new Vector2(16,105),new Vector2(39,105),new Vector2(61,105),
            new Vector2(16,82),new Vector2(39,82),new Vector2(61,82),
            new Vector2(16,59),new Vector2(39,59),new Vector2(61,59)
        };
        public struct CrushEvent
        {
            public readonly int Id, StrokeId, Tier;
            public readonly Vector2 Position;
            public CrushEvent(int id,int strokeId,int tier,Vector2 position)
            { Id=id;StrokeId=strokeId;Tier=tier;Position=position; }
        }
        // A single immutable impact batch is the only payout/presentation event.
        // Each included ore is hit once on this stroke, even if it is beneath another.
        public sealed class PressImpact
        {
            public int StrokeId { get; }
            public IReadOnlyList<CrushEvent> Hits { get; }
            public Vector2 Position { get; }
            public Vector2 AnchorPosition { get; }
            internal PressImpact(int strokeId,CrushEvent[] hits,Vector2 anchor)
            {
                StrokeId=strokeId;Hits=Array.AsReadOnly(hits);AnchorPosition=anchor;
                Vector2 sum=Vector2.zero;foreach(var hit in hits)sum+=hit.Position;
                Position=hits.Length>0?sum/hits.Length:anchor;
            }
        }
        enum Stroke { Waiting, Approach, Brace, Strike, Impact, Up }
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
        float accumulator, phaseTime, impactRamY, approachStartY, recoverySeconds, squeezeSeconds;
        int nextId=1, strokeId;
        bool released, disposed;
        public IReadOnlyList<OreBody> Active => bodies;
        public int OreContacts { get; private set; }
        public int StrokeCount => strokeId;
        public bool IsPressing => stroke==Stroke.Approach || stroke==Stroke.Brace || stroke==Stroke.Strike || stroke==Stroke.Impact;
        public float RamY => ToPixels(ram.position).y;
        public float MaximumVisibleOverlap { get; private set; }
        public bool CanAdd => !disposed && bodies.Count<Capacity && FindEntry(out _);
        public event Action<PressImpact> Crushed;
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
            rb.mass=.55f;rb.gravityScale=NormalGravity;rb.linearDamping=.14f;rb.angularDamping=.14f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;rb.interpolation=RigidbodyInterpolation2D.None;
            var shape=go.AddComponent<CircleCollider2D>();
            shape.radius=Radius*PixelsToWorld;shape.sharedMaterial=oreMaterial;
            var ore=go.AddComponent<OreBody>();
            ore.Id=nextId++;ore.Tier=tier;ore.Body=rb;ore.Shape=shape;ore.Owner=this;ore.Arrived=arrived;
            rb.linearVelocity=arrived?Vector2.zero:new Vector2(1.45f,-.05f);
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
                {
                    var ore=CreateOre(tier,RestorePosition(index++,total),false);
                    // Restoring ownership is not a new conveyor feed. Let the physical
                    // layers settle under gravity rather than pushing every ore right.
                    ore.Body.linearVelocity=Vector2.zero;ore.Body.angularVelocity=0;
                }
        }
        public bool CanMergeTier(int tier)
        {
            if(tier<0||tier>=9)return false;
            int n=0;foreach(var ore in bodies)if(ore.Tier==tier&&++n>=2)return true;
            return false;
        }
        // Immutable visual receipt of the exact two bodies already selected by the
        // merge transaction. No particles or animation enter the physics simulation.
        public readonly struct MergeVisualData
        {
            public readonly int ResultId,ConsumedId,SourceTier;
            public readonly Vector2 ResultOrigin,ConsumedOrigin;
            public readonly float ResultRotation,ConsumedRotation;
            public MergeVisualData(int resultId,int consumedId,int sourceTier,Vector2 resultOrigin,
                Vector2 consumedOrigin,float resultRotation,float consumedRotation)
            {
                ResultId=resultId;ConsumedId=consumedId;SourceTier=sourceTier;
                ResultOrigin=resultOrigin;ConsumedOrigin=consumedOrigin;
                ResultRotation=resultRotation;ConsumedRotation=consumedRotation;
            }
        }
        public bool TryMerge(int tier) => TryMerge(tier,out _);
        public bool TryMerge(int tier,out int resultId) => TryMerge(tier,out resultId,out _);
        public bool TryMerge(int tier,out int resultId,out MergeVisualData visual)
        {
            resultId=-1;visual=default;
            if(!CanMergeTier(tier))return false;
            OreBody first=null,second=null;
            foreach(var ore in bodies)
                if(ore.Tier==tier){if(first==null)first=ore;else{second=ore;break;}}
            // Merge is the sole gameplay action that reduces body count; the other body
            // becomes the higher tier at its existing physical position.
            if(second.Arrived&&!first.Arrived){var temp=first;first=second;second=temp;}
            visual=new MergeVisualData(first.Id,second.Id,tier,first.PositionPixels,second.PositionPixels,
                first.Rotation,second.Rotation);
            first.Tier++;resultId=first.Id;
            struck.Remove(second);chamber.Remove(second);bodies.Remove(second);
            second.Shape.enabled=false;second.Body.simulated=false;UnityEngine.Object.Destroy(second.gameObject);
            return true;
        }
        internal void RecordOreContact()=>OreContacts++;
        public void Advance(float seconds,float cycle)
        {
            if(disposed||seconds<=0||float.IsNaN(seconds)||float.IsInfinity(seconds))return;
            accumulator+=Mathf.Min(.1f,seconds);cycle=Mathf.Max(.24f,cycle);
            int steps=0;
            while(accumulator>=FixedStep&&steps++<16)
            {
                accumulator-=FixedStep;
                bool wasImpact=stroke==Stroke.Impact;
                float previousAge=phaseTime;
                Step(cycle);
                // A slow display frame can otherwise consume the entire flat pose.
                // Keep pending solver time; never manufacture another hit or reward.
                if(wasImpact&&stroke==Stroke.Impact&&previousAge<squeezeSeconds&&phaseTime>=squeezeSeconds&&
                    accumulator>=ImpactSeconds(cycle)-phaseTime)break;
            }
        }
        // First contact starts the squeeze; hold flat after the short travel.
        // Recovery begins only when the physical head starts retracting.
        internal float CompressionFor(OreBody ore)
        {
            if(ore.LastStroke!=strokeId||ore.Hits==0)return 1f;
            if(stroke==Stroke.Impact)return OreBody.SqueezeAt(phaseTime,squeezeSeconds);
            if(stroke==Stroke.Up)return OreBody.CompressionAt(OreBody.CompressionHold+phaseTime,recoverySeconds);
            return 1f;
        }
        // Use complete non-overlapping rows, including a full second row.
        // Never duplicate an upper-row slot when capacity exceeds the first row.
        public static Vector2 RestorePosition(int index,int count)
        {
            int row=index/BedRowCapacity,slot=index%BedRowCapacity;
            int rowCount=Mathf.Min(count-row*BedRowCapacity,BedRowCapacity);
            float y=FloorY-Radius-.12f-row*RestoreSpacing;
            return new Vector2(TargetX(slot,rowCount),y);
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
            ResolveArrivals();
            foreach(var ore in bodies)
            {
                var p=ore.PositionPixels;
                ore.RollRemaining=Mathf.Max(0,ore.RollRemaining-FixedStep);
                ore.LipAssistRemaining=Mathf.Max(0,ore.LipAssistRemaining-FixedStep);
                if(ore.ReboundRemaining>0)
                {
                    ore.ReboundRemaining=Mathf.Max(0,ore.ReboundRemaining-FixedStep);
                    if(ore.ReboundRemaining<=0)ore.Body.gravityScale=NormalGravity;
                }
                // A larger ore can get held at the guide junction by a resident
                // instead of touching the guide itself. Keep a forward assist in this
                // small region, plus a rate-limited hop only with head clearance.
                bool atLip=p.x<ReceiverStart.x&&p.x>=ReceiverStart.x-Radius*1.6f&&
                    p.y>FloorY-OreDiameter*2.4f;
                if(atLip&&bodies.Count>BedRowCapacity&&ore.LipAssistRemaining<=0&&
                    ore.Body.linearVelocity.x<.65f&&Mathf.Abs(ore.Body.linearVelocity.y)<2.5f&&
                    RamY+PressHeight*.5f<FloorY-OreDiameter*2.8f)
                {
                    ore.LipAssistRemaining=.22f;
                    ore.Body.AddForce(new Vector2(2.4f,7.7f)*ore.Body.mass,ForceMode2D.Impulse);
                }
                if(p.x>=ReceiverStart.x-Radius*.25f&&p.x<=ReceiverEnd.x&&p.y>FloorY-3*OreDiameter)
                    chamber.Add(ore);
                else if(ore.Shape.IsTouching(feed))Drive(ore.Body,3.6f,17f);
                else if(ore.Shape.IsTouching(guide))Drive(ore.Body,3.0f,14f);
                if(atLip)Drive(ore.Body,2.8f,10f);
            }
            // Physically distribute the pile over a wide bed, avoiding a jam at the
            // bottom of the guide. Apply forces only; never snap ore positions to slots.
            chamber.Sort((a,b)=>a.PositionPixels.x.CompareTo(b.PositionPixels.x));
            for(int i=0;i<chamber.Count;i++)
            {
                var ore=chamber[i];
                bool crowded=chamber.Count>BedRowCapacity;
                float limit=crowded?1.55f:2.1f;
                float x=ore.PositionPixels.x;
                float target=TargetX(i,chamber.Count);
                // Sparse bodies roll freely after a strike. Keep the existing
                // strong lane-clearing assistance near the lip and right wall.
                bool nearEdge=x<ReceiverStart.x+Radius*2.6f||x>ReceiverEnd.x-Radius*2.6f;
                bool rolling=ore.Arrived&&ore.RollRemaining>0&&!nearEdge;
                float vx=Mathf.Clamp((target-x)*.14f,-limit,limit);
                if(rolling)
                {
                    // Weak centering is enough to keep the bounce in the bed.
                    // It must not cancel the actual horizontal collision motion.
                    Drive(ore.Body,vx,crowded?2.4f:.85f);
                }
                else Drive(ore.Body,vx,crowded?7f:12f);
            }
            phaseTime+=FixedStep;
            switch(stroke)
            {
                case Stroke.Waiting:
                    if(phaseTime>=WaitSeconds(cycle)&&HasReadyOre())
                    {
                        strokeId++;stroke=Stroke.Approach;phaseTime=0;
                        approachStartY=RamY;struck.Clear();
                    }
                    break;
                case Stroke.Approach: Approach(cycle);break;
                case Stroke.Brace:
                    // A tiny anticipation beat just above the pile. Never penetrate
                    // if an ore rolls into the footprint during the beat.
                    SetRam(Mathf.Min(RamY,SafeBottom()-PressHeight*.5f-BraceGap));
                    if(phaseTime>=BraceSeconds(cycle)){stroke=Stroke.Strike;phaseTime=0;}
                    break;
                case Stroke.Strike: Strike(cycle);break;
                case Stroke.Impact:
                    if(phaseTime>=ImpactSeconds(cycle))
                    {
                        recoverySeconds=Mathf.Min(OreBody.CompressionRecovery,LiftSeconds(cycle)*.55f);
                        stroke=Stroke.Up;phaseTime=0;
                    }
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
                    ore.Body.position=ToWorld(entry);ore.Body.linearVelocity=Vector2.zero;ore.Body.angularVelocity=0;ore.Body.gravityScale=NormalGravity;ore.ReboundRemaining=0;ore.RollRemaining=0;ore.LipAssistRemaining=0;ore.Arrived=false;
                }
            }
        }
        static bool InsideReceiver(Vector2 p)
        {
            return p.x>=ReceiverStart.x-Radius*.25f&&p.x<=ReceiverEnd.x
                &&p.y>=PressHomeY+PressHeight*.5f+Radius&&p.y<=FloorY+1;
        }
        // Propagate supported arrival through a stack, independent of iteration order.
        // An ore still falling in from the belt cannot earn until it reaches this bed.
        void ResolveArrivals()
        {
            bool changed;
            do
            {
                changed=false;
                foreach(var ore in bodies)
                {
                    if(ore.Arrived||!InsideReceiver(ore.PositionPixels))continue;
                    bool supported=ore.Shape.IsTouching(receiver);
                    if(!supported)
                        foreach(var other in bodies)
                            if(other!=ore&&other.Arrived&&InsideReceiver(other.PositionPixels)&&
                                ore.Shape.IsTouching(other.Shape)){supported=true;break;}
                    if(supported){ore.Arrived=true;changed=true;}
                }
            }while(changed);
        }
        bool Ready(OreBody ore)
        {
            var p=ore.PositionPixels;
            return ore.Arrived&&InsideReceiver(p)&&p.x>=ReceiverStart.x
                &&!float.IsPositiveInfinity(ContactY(p));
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
        void Approach(float cycle)
        {
            float t=Mathf.Clamp01(phaseTime/ApproachSeconds(cycle));
            // Accelerate into the stroke rather than crawling down at a uniform pace.
            float next=Mathf.Lerp(approachStartY,FloorY-PressHeight*.5f,Mathf.Pow(t,1.55f));
            float limit=SafeBottom()-PressHeight*.5f-BraceGap;
            SetRam(Mathf.Min(next,limit));
            if(next>=limit-.001f){stroke=Stroke.Brace;phaseTime=0;}
        }
        void Strike(float cycle)
        {
            float desiredBottom=RamY+PressHeight*.5f+
                Mathf.Max(BraceGap/.018f,(FloorY-PressHomeY)/Mathf.Max(.065f,cycle*.24f))*FixedStep;
            float safe=SafeBottom();
            SetRam(Mathf.Min(desiredBottom,safe)-PressHeight*.5f);
            if(desiredBottom<safe)return;

            // A genuine eligible top/edge contact anchors this strike. The head stops
            // at that circle, but the entire supported footprint (including the
            // buried ores of a stack) is compressed and rewarded together.
            OreBody anchor=null;
            float firstSurface=float.PositiveInfinity;
            foreach(var ore in bodies)
            {
                float surface=ContactY(ore.PositionPixels);
                if(Ready(ore)&&surface<=safe+Skin+ContactTolerance&&surface<firstSurface)
                {anchor=ore;firstSurface=surface;}
            }
            impactRamY=RamY;released=false;phaseTime=0;
            squeezeSeconds=SquashSeconds(cycle);
            recoverySeconds=Mathf.Min(OreBody.CompressionRecovery,LiftSeconds(cycle)*.55f);
            if(anchor==null){stroke=Stroke.Up;return;}
            var hits=new List<CrushEvent>(bodies.Count);
            foreach(var ore in bodies)
            {
                if(!Ready(ore)||ore.LastStroke==strokeId)continue;
                ore.LastStroke=strokeId;ore.Hits++;struck.Add(ore);
                hits.Add(new CrushEvent(ore.Id,strokeId,ore.Tier,ore.PositionPixels));
            }
            stroke=Stroke.Impact;
            Crushed?.Invoke(new PressImpact(strokeId,hits.ToArray(),anchor.PositionPixels));
        }
        // A short physical bounce uses a faster gravity during its flight only.
        // This allows a readable arc even at high press grades, without teleporting,
        // extending an ordinary stroke until the ore happens to settle, or extra pay.
        public readonly struct ReboundPlan
        {
            public readonly Vector2 Velocity;
            public readonly float GravityScale,Seconds;
            public ReboundPlan(Vector2 velocity,float gravityScale,float seconds)
            { Velocity=velocity;GravityScale=gravityScale;Seconds=seconds; }
            public float IdealHeight => Velocity.y*Velocity.y/(2f*9.81f*GravityScale*PixelsToWorld);
        }
        public static ReboundPlan PlanRebound(float x,int id,int stroke,int count,float cycle,float liftAge)
        {
            bool crowded=count>BedRowCapacity;
            float direction=(id+stroke)%2==0?1f:-1f;
            float left=ReceiverStart.x+Radius*2.2f,right=ReceiverEnd.x-Radius*2.2f;
            if(x<left)direction=1;
            else if(x>right)direction=-1;
            float tempo=Mathf.Clamp01((cycle-.24f)/(1.25f-.24f));
            float side=crowded?Mathf.Lerp(.9f,1.4f,tempo):Mathf.Lerp(1.45f,3.0f,tempo);
            // Leave a margin before the next descent reaches an ore; use a shared
            // launch arc for crowded rows rather than uneven large vertical kicks.
            float available=Mathf.Max(0,LiftSeconds(cycle)-liftAge)+WaitSeconds(cycle)+ApproachSeconds(cycle)*.62f;
            float flight=Mathf.Clamp(available*.90f,.09f,.57f);
            float height=crowded?Mathf.Lerp(7f,16f,tempo):Mathf.Lerp(11f,34f,tempo);
            float gravity=Mathf.Clamp(8f*height*PixelsToWorld/(flight*flight),NormalGravity*9.81f,18f*9.81f);
            float up=Mathf.Min(gravity*flight*.5f,Mathf.Sqrt(2f*gravity*height*PixelsToWorld));
            // Prevent exceptional crowded launches from entering the upper inlet.
            return new ReboundPlan(new Vector2(direction*side,up),gravity/9.81f,2f*up/gravity+FixedStep*2);
        }
        public static Vector2 ReboundVelocity(float x,int id,int stroke,int count,float cycle,float liftAge) =>
            PlanRebound(x,id,stroke,count,cycle,liftAge).Velocity;
        void Retract(float cycle)
        {
            // Fast initial lift, easing to home. Never lower the ram during return.
            float t=Mathf.Clamp01(phaseTime/LiftSeconds(cycle));
            float y=Mathf.Lerp(impactRamY,PressHomeY,1-(1-t)*(1-t));
            SetRam(Mathf.Min(RamY,Mathf.Min(y,SafeBottom()-PressHeight*.5f)));
            // Recover the visible shape first; then release the SAME circular bodies
            // with actual velocity. With space, they hop and roll; dense beds and
            // rapid speed grades use lower hops, preserving the next contact window.
            if(!released&&phaseTime>=recoverySeconds&&
                (RamY<=impactRamY-28f||RamY<=PressHomeY+.01f))
            {
                released=true;
                foreach(var ore in struck)
                    if(ore!=null)
                    {
                        var plan=PlanRebound(ore.PositionPixels.x,ore.Id,strokeId,bodies.Count,cycle,phaseTime);
                        Vector2 release=plan.Velocity;
                        ore.Body.gravityScale=plan.GravityScale;ore.ReboundRemaining=plan.Seconds;
                        Vector2 velocity=ore.Body.linearVelocity;
                        // Aim for a bounded launch rather than accumulating impulses
                        // across strokes. A falling body is not pulled farther down.
                        Vector2 delta=new Vector2(release.x-velocity.x,Mathf.Max(0,release.y-velocity.y));
                        ore.Body.AddForce(delta*ore.Body.mass,ForceMode2D.Impulse);
                        float roll=-release.x/(Radius*PixelsToWorld)*Mathf.Rad2Deg;
                        ore.Body.angularVelocity=Mathf.Lerp(ore.Body.angularVelocity,roll,.65f);
                        ore.RollRemaining=plan.Seconds+(bodies.Count>BedRowCapacity?.06f:.18f);
                    }
            }
            if(RamY<=PressHomeY+.01f&&(released||struck.Count==0)){stroke=Stroke.Waiting;phaseTime=0;}
        }
        void ProtectHead()
        {
            // A moving ore may approach during a fixed step. Lift before the UI renders;
            // let the current stroke process the actual contact instead of aborting it.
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
