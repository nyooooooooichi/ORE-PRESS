using UnityEngine;
namespace OrePress.Physics
{
    // Both first contact and subsequent sustained contact use the same one-shot guard.
    public sealed class PressContact : MonoBehaviour
    {
        internal FactoryPhysics Owner;
        void OnCollisionEnter2D(Collision2D collision) => Owner?.ReportPressContact(collision);
        void OnCollisionStay2D(Collision2D collision) => Owner?.ReportPressContact(collision);
    }
}
