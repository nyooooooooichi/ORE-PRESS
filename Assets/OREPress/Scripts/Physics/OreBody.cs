using UnityEngine;
namespace OrePress.Physics
{
    public enum OrePhase { Feeding, Squeezing, Transfer, Stored }
    public sealed class OreBody : MonoBehaviour
    {
        public int Id {get; internal set;}
        public int FeedId {get; internal set;}
        public int Tier {get; internal set;}
        public Rigidbody2D Body {get; internal set;}
        public CapsuleCollider2D Shape {get; internal set;}
        public OrePhase Phase {get; internal set;}
        public bool Paid {get; internal set;}
        public float Compression {get; internal set;}=1f;
        public int StorageSlot {get; internal set;}=-1;
        internal FactoryPhysics Owner {get;set;}
        internal Vector2 TransferStart;
        internal float TransferTime;
        public Vector2 PositionPixels => FactoryPhysics.ToPixels(Body.position);
        public float Rotation => Body.rotation;
        void OnCollisionEnter2D(Collision2D collision)
        {
            if(collision.gameObject.GetComponent<OreBody>()!=null)Owner?.RecordOreContact();
        }
    }
}
