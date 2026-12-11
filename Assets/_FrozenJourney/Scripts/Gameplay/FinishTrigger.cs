using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Summit destination. Only counts once the avalanche is complete (cannot be skipped).</summary>
    [RequireComponent(typeof(Collider))]
    public class FinishTrigger : MonoBehaviour
    {
        public string requiredFlag = "Avalanche";
        bool _done;

        void OnTriggerEnter(Collider other) => Check(other);
        void OnTriggerStay(Collider other) => Check(other);

        void Check(Collider other)
        {
            if (_done || other.GetComponentInParent<PenguinController>() == null) return;
            var pm = ProgressionManager.Instance;
            if (pm != null && !pm.IsComplete(requiredFlag)) return;
            _done = true;
            GameManager.Instance?.Victory();
        }
    }
}
