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
        internal float RollRemaining { get; set; }
        internal float ReboundRemaining { get; set; }
        internal float LipAssistRemaining { get; set; }
        // Continue inward briefly at contact, then hold until the press starts its return;
        // the recovery curve then restores the original shape. The physical circle and the ore identity never change.
        public const float MinimumCompression=.28f;
        public const float ContactCompression=.86f;
        public static float SqueezeAt(float age,float duration)
        {
            float t=Mathf.Clamp01(age/Mathf.Max(.001f,duration));
            return Mathf.Lerp(ContactCompression,MinimumCompression,1-(1-t)*(1-t));
        }
        public const float CompressionHold=.060f;
        public const float CompressionRecovery=.075f;
        public static float CompressionAt(float age,float recoverySeconds=CompressionRecovery)
        {
            float t=Mathf.Clamp01((age-CompressionHold)/Mathf.Max(.001f,recoverySeconds));
            float ease=t*t*(3-2*t);
            return Mathf.Lerp(MinimumCompression,1f,ease);
        }
        public float Compression => Owner!=null?Owner.CompressionFor(this):1f;
        public Vector2 PositionPixels => FactoryPhysics.ToPixels(Body.position);
        public float Rotation => Body.rotation;
        void OnCollisionEnter2D(Collision2D collision)
        {
            if(collision.gameObject.GetComponent<OreBody>() != null) Owner?.RecordOreContact();
        }
    }
}
