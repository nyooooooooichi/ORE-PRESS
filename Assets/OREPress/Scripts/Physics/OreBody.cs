using UnityEngine;

namespace OrePress.Physics
{
    // One live instance per owned ore. Only a deliberate merge can remove an instance.
    public sealed class OreBody : MonoBehaviour
    {
        public int Id { get; internal set; }
        public int Tier { get; internal set; }
        public Rigidbody2D Body { get; internal set; }
        public CircleCollider2D Shape { get; internal set; }
        public bool Arrived { get; internal set; }
        public int LastStroke { get; internal set; } = -1;
        public int Hits { get; internal set; }
        internal FactoryPhysics Owner { get; set; }
        internal float ImpactAge = 10f;
        public float Compression => 1f - .24f * Mathf.Clamp01(1f - ImpactAge / .17f);
        public Vector2 PositionPixels => FactoryPhysics.ToPixels(Body.position);
        public float Rotation => Body.rotation;
        void OnCollisionEnter2D(Collision2D collision)
        {
            if(collision.gameObject.GetComponent<OreBody>() != null) Owner?.RecordOreContact();
        }
    }
}
