using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Distance along the curved route (not straight-line): travelled, remaining to the mountain and progress 0..1.
    /// The furthest point reached is kept so sideways wandering never makes progress go backwards.
    /// </summary>
    public class DistanceTracker : MonoBehaviour
    {
        public static DistanceTracker Instance { get; private set; }
        public RoutePath route;
        public Transform target;

        public float Current { get; private set; }
        public float Travelled { get; private set; }
        public float Lateral { get; private set; }
        public float Total => route != null ? route.TotalLength : 1f;
        public float Remaining => Mathf.Max(0f, Total - Travelled);
        public float Progress => Total > 0f ? Mathf.Clamp01(Travelled / Total) : 0f;
        public float DisplayRemaining => Remaining * GameBalance.Get().distanceDisplayScale;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (route == null) route = RoutePath.Instance;
            if (target == null && PenguinController.Instance != null) target = PenguinController.Instance.transform;
            if (route == null || target == null) return;
            Current = route.GetDistanceAlong(target.position, out float lat);
            Lateral = lat;
            if (Current > Travelled) Travelled = Current;
        }

        /// <summary>After teleports (checkpoint restore, respawn) re-read the position.</summary>
        public void Resync(bool resetTravelled)
        {
            if (route == null || target == null) return;
            Current = route.GetDistanceAlong(target.position, out float lat);
            Lateral = lat;
            Travelled = resetTravelled ? Current : Mathf.Max(Travelled, Current);
        }
    }
}
