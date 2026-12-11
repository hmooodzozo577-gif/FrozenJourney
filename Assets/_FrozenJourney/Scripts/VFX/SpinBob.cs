using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Gentle spin and bob for pickups and props.</summary>
    public class SpinBob : MonoBehaviour
    {
        public float spinDegrees = 70f;
        public float bobHeight = 0.12f;
        public float bobSpeed = 2f;
        Vector3 _base;
        float _phase;

        void Start() { _base = transform.localPosition; _phase = Random.value * 6f; }

        void Update()
        {
            transform.Rotate(0f, spinDegrees * Time.deltaTime, 0f, Space.World);
            transform.localPosition = _base + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + _phase) * bobHeight);
        }
    }
}
