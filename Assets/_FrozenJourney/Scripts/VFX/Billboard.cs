using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Faces the camera (world-space bars, glows).</summary>
    public class Billboard : MonoBehaviour
    {
        Camera _cam;
        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position, Vector3.up);
        }
    }
}
