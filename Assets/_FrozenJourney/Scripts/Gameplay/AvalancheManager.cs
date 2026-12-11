using System.Collections;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Final avalanche: three snowballs roll down the slope one after another. Each is announced by a rumble,
    /// a HUD warning and a glowing lane on the snow aimed at the penguin's current lane, so a sidestep always
    /// avoids it. A direct hit ends the journey. The summit gate opens only after 3/3 are dodged.
    /// </summary>
    public class AvalancheManager : MonoBehaviour
    {
        public enum Phase { Waiting, Running, Complete, Failed }
        public static AvalancheManager Instance { get; private set; }

        public SnowballController[] snowballs = new SnowballController[0];
        public LaneWarning laneWarning;
        public Transform avalancheSource;
        public float startDistance = 600f;
        public float spawnAhead = 42f;
        public float maxSpawnDistance = 720f;
        public float laneLimit = 4.5f;

        public Phase Current { get; private set; } = Phase.Waiting;
        public int Dodged { get; private set; }
        public int Total => _b.snowballCount;
        /// <summary>Lane of the snowball currently being warned about or rolling (for the HUD and QA autopilot).</summary>
        public float? ThreatLateral { get; private set; }
        public SnowballController ActiveBall { get; private set; }

        GameBalance _b;

        void Awake()
        {
            Instance = this;
            _b = GameBalance.Get();
            foreach (var s in snowballs) if (s != null) s.gameObject.SetActive(false);
            if (laneWarning != null) laneWarning.Hide();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (Current != Phase.Waiting) return;
            var tracker = DistanceTracker.Instance;
            if (tracker == null || !GameStateManager.IsPlaying) return;
            var pm = ProgressionManager.Instance;
            if (tracker.Travelled >= startDistance && (pm == null || !pm.IsComplete("Avalanche"))) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Current = Phase.Running;
            Debug.Log("[FJ] Avalanche started");
            MusicController.Play("MUS_Avalanche", 1.2f);
            AudioManager.Play("SFX_Avalanche_Rumble");
            CameraController.Shake(0.8f);
            if (avalancheSource != null) VFXManager.Play("VFX_AvalancheCloud", avalancheSource.position, Quaternion.identity, 3f);
            HUDController.Instance?.ShowAvalancheCounter(0, Total);
            HUDController.Instance?.ShowWarning("WARN_AVALANCHE", 2.2f, true);
            yield return new WaitForSeconds(1.2f);

            var route = RoutePath.Instance;
            for (int i = 0; i < Total && Current == Phase.Running; i++)
            {
                var tracker = DistanceTracker.Instance;
                while (!GameStateManager.IsPlaying) yield return null;
                float lane = Mathf.Clamp(tracker.Lateral, -laneLimit, laneLimit);
                float sSpawn = Mathf.Min(tracker.Current + spawnAhead, maxSpawnDistance);
                ThreatLateral = lane;
                if (laneWarning != null) laneWarning.Show(route, tracker.Current - 8f, sSpawn, lane, _b.snowballRadius * 2f);
                AudioManager.Play("SFX_Avalanche_Rumble", 0.8f);
                HUDController.Instance?.ShowWarning("WARN_AVALANCHE", _b.snowballWarningSeconds, true);
                yield return new WaitForSeconds(_b.snowballWarningSeconds);

                var ball = i < snowballs.Length ? snowballs[i] : null;
                if (ball == null) { Dodged++; continue; }
                bool? result = null;
                ball.gameObject.SetActive(true);
                ball.radius = _b.snowballRadius;
                ActiveBall = ball;
                ball.Launch(route, sSpawn, lane, _b.snowballSpeed, tracker.Current - 30f, (b, dodged) => result = dodged);
                CameraController.Shake(0.5f);
                while (result == null) yield return null;
                if (laneWarning != null) laneWarning.Hide();
                ThreatLateral = null;
                if (result == false)
                {
                    Current = Phase.Failed;
                    var p = PenguinController.Instance;
                    if (p != null) { p.Freeze(); p.GetComponent<PlayerHealth>()?.Kill(FailCause.Snowball); }
                    Debug.Log("[FJ] Avalanche failed at snowball " + (i + 1));
                    yield break;
                }
                Dodged++;
                ActiveBall = null;
                AudioManager.Play("SFX_UI_Objective", 0.6f);
                HUDController.Instance?.ShowAvalancheCounter(Dodged, Total);
                Debug.Log("[FJ] Snowball dodged " + Dodged + "/" + Total);
                yield return new WaitForSeconds(_b.snowballInterval);
            }

            if (Current == Phase.Running)
            {
                Current = Phase.Complete;
                ProgressionManager.Instance?.Complete("Avalanche");
                HUDController.Instance?.HideAvalancheCounter(2f);
                HUDController.Instance?.SetObjective("OBJ_SUMMIT", true);
                MusicController.Play("MUS_Exploration", 3f);
            }
        }
    }
}
