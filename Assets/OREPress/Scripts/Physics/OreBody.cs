using UnityEngine;
namespace OrePress.Physics
{
    public sealed class OreBody : MonoBehaviour
    {
        public int Id {get; internal set;}
        public int Tier {get; internal set;}
        public Rigidbody2D Body {get; internal set;}
        public CircleCollider2D Shape {get; internal set;}
        public bool Crushed {get; internal set;}
        public Vector2 PositionPixels => FactoryPhysics.ToPixels(Body.position);
        public float Rotation => Body.rotation;
        internal FactoryPhysics Owner {get;set;}
        void OnCollisionEnter2D(Collision2D collision)
        {
            if(collision.gameObject.GetComponent<OreBody>()!=null)Owner?.RecordOreContact();
        }
    }
}
