using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Keeps an effect (falling snow, wind) centred on a target such as the main camera.</summary>
    public class FollowTarget : MonoBehaviour
    {
        public Transform target;
        public bool useMainCamera = true;
        public Vector3 offset = new Vector3(0f, 8f, 6f);
        public bool followRotationY = true;

        void LateUpdate()
        {
            if (target == null && useMainCamera && Camera.main != null) target = Camera.main.transform;
            if (target == null) return;
            if (followRotationY)
            {
                var yaw = Quaternion.Euler(0f, target.eulerAngles.y, 0f);
                transform.position = target.position + yaw * offset;
                transform.rotation = yaw;
            }
            else transform.position = target.position + offset;
        }
    }
}
