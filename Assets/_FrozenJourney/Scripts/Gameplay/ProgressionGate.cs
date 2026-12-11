using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Invisible wall across the route that stays closed until its encounter is complete
    /// (seal defeated, all snowballs dodged). Stops required encounters being skipped.
    /// </summary>
    public class ProgressionGate : MonoBehaviour
    {
        public string requiredFlag;
        public Collider blocker;
        public bool IsOpen { get; private set; }

        void Awake() { if (blocker == null) blocker = GetComponent<Collider>(); }

        void Start()
        {
            var pm = ProgressionManager.Instance;
            if (pm != null)
            {
                if (!string.IsNullOrEmpty(requiredFlag) && pm.IsComplete(requiredFlag)) Open(true);
                pm.FlagCompleted += OnFlag;
            }
        }

        void OnDestroy()
        {
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.FlagCompleted -= OnFlag;
        }

        void OnFlag(string flag) { if (flag == requiredFlag) Open(); }

        public void Open(bool silent = false)
        {
            if (IsOpen) return;
            IsOpen = true;
            if (blocker != null) blocker.enabled = false;
            if (!silent) AudioManager.Play("SFX_UI_Objective", 0.7f);
        }
    }
}
