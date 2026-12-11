using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// A rock on the chase route. Its trigger is a little larger than the solid collider; touching it while
    /// the bear is chasing makes the penguin stumble and be caught. Outside the chase it is just scenery.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ChaseObstacle : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PenguinController>() == null) return;
            var chase = ChaseManager.Instance;
            if (chase != null && chase.IsActive) chase.ObstacleHit(this);
        }
    }
}
