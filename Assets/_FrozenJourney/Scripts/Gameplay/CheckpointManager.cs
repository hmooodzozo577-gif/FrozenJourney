using System.Linq;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Saves the journey state at the checkpoint before the polar bear chase and restores it on retry:
    /// position, health (exactly as saved), slide energy, fish collected (and which ones), completed
    /// encounters and region. Everything after the checkpoint (bear, rocks, avalanche, music, camera)
    /// resets because the Gameplay scene is reloaded.
    /// </summary>
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Save(string id, Transform spawn)
        {
            var player = PenguinController.Instance;
            if (player == null) return;
            var health = player.GetComponent<PlayerHealth>();
            var energy = player.GetComponent<SlideEnergySystem>();
            var pm = ProgressionManager.Instance;
            var cp = new CheckpointData
            {
                valid = true,
                checkpointId = id,
                position = spawn != null ? spawn.position : player.transform.position,
                yaw = spawn != null ? spawn.eulerAngles.y : player.transform.eulerAngles.y,
                health = health != null ? health.Current : 100f,
                slideEnergy = energy != null ? energy.Current : 100f,
                fishCollected = GameSession.FishCollected,
                collectedFishIds = FishCollectible.All.Where(f => f != null && f.IsCollected).Select(f => f.fishId).ToList(),
                completedFlags = pm != null ? pm.CompletedFlags.ToList() : new System.Collections.Generic.List<string>(),
                regionIndex = pm != null ? pm.CurrentRegion : 0,
                journeyTime = GameManager.Instance != null ? GameManager.Instance.JourneyTime : 0f
            };
            GameSession.Checkpoint = cp;
            AudioManager.Play("SFX_UI_Checkpoint");
            HUDController.Instance?.ShowToast("TOAST_CHECKPOINT");
            Debug.Log($"[FJ] Checkpoint saved: {id} health={cp.health:0} energy={cp.slideEnergy:0} fish={cp.fishCollected}");
        }

        /// <summary>Applies GameSession.Checkpoint to the freshly loaded Gameplay scene.</summary>
        public void Restore()
        {
            var cp = GameSession.Checkpoint;
            if (cp == null || !cp.valid) return;
            var player = PenguinController.Instance;
            var pm = ProgressionManager.Instance;
            if (pm != null) pm.RestoreFlags(cp.completedFlags);

            foreach (var seal in FindObjectsByType<SealController>(FindObjectsSortMode.None))
                if (pm != null && pm.IsComplete(seal.encounterId)) seal.ForceDefeated();
            foreach (var fish in FishCollectible.All.ToArray())
                if (fish != null && cp.collectedFishIds.Contains(fish.fishId)) fish.MarkCollectedSilently();
            foreach (var tut in FindObjectsByType<TutorialManager>(FindObjectsSortMode.None)) tut.SkipAll();
            foreach (var trig in FindObjectsByType<CheckpointTrigger>(FindObjectsSortMode.None)) trig.MarkUsed();

            GameSession.FishCollected = cp.fishCollected;
            if (player != null)
            {
                player.Teleport(cp.position, cp.yaw);
                player.GetComponent<PlayerHealth>()?.SetHealth(cp.health);
                player.GetComponent<SlideEnergySystem>()?.SetEnergy(cp.slideEnergy);
            }
            DistanceTracker.Instance?.Resync(true);
            if (pm != null) pm.SetRegionSilently(cp.regionIndex);
            Debug.Log($"[FJ] Checkpoint restored: {cp.checkpointId} health={cp.health:0}");
        }
    }
}
