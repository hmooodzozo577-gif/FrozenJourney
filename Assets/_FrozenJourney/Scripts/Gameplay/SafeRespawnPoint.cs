using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Trigger on solid ground (shore, stable ice). Remembers the last one the penguin stood in so a fall
    /// through fragile ice returns it to a nearby safe ledge.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SafeRespawnPoint : MonoBehaviour
    {
        public static SafeRespawnPoint Last { get; private set; }
        public Transform spawn;

        public Vector3 SpawnPosition => (spawn != null ? spawn : transform).position;
        public float SpawnYaw => (spawn != null ? spawn : transform).eulerAngles.y;

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PenguinController>() != null) Last = this;
        }

        public static void ClearLast() { Last = null; }
    }
}
