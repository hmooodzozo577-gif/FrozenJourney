using System.Collections;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Gameplay scene orchestrator: starts a new journey or restores the checkpoint, keeps the journey timer,
    /// and routes the two endings (GameOver with a cause, Victory with statistics).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public PenguinController player;
        public float JourneyTime { get; private set; }

        PlayerHealth _health;
        bool _ending;

        void Awake()
        {
            Instance = this;
            if (GetComponent<GameStateManager>() == null) gameObject.AddComponent<GameStateManager>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (player == null) player = PenguinController.Instance;
            _health = player != null ? player.GetComponent<PlayerHealth>() : null;
            if (_health != null) _health.Died += OnDied;
            GameSession.FishTotal = FishCollectible.CountTotal();
            GameSession.MaxHealth = _health != null ? _health.Max : 100f;
            SafeRespawnPoint.ClearLast();

            if (GameSession.RetryFromCheckpoint && GameSession.HasCheckpoint)
            {
                GameSession.RetryFromCheckpoint = false;
                GameSession.Retries++;
                CheckpointManager.Instance?.Restore();
                JourneyTime = GameSession.Checkpoint.journeyTime;
            }
            else
            {
                GameSession.RetryFromCheckpoint = false;
                GameSession.FishCollected = 0;
                JourneyTime = 0f;
            }
            GameStateManager.Instance.SetState(GameState.Playing);
            Debug.Log("[FJ] Gameplay started. Fish in level: " + GameSession.FishTotal);
        }

        void Update()
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.State == GameState.Playing)
            {
                JourneyTime += Time.deltaTime;
                GameSession.JourneyTime = JourneyTime;
            }
        }

        void OnDied(FailCause cause)
        {
            if (_ending) return;
            _ending = true;
            GameStateManager.Instance.SetState(GameState.Dead);
            if (player != null) player.Freeze();
            GameSession.LastFailCause = cause;
            GameSession.HealthRemaining = _health != null ? _health.Current : 0f;
            AudioManager.Play("SFX_Penguin_Sad");
            MusicController.Play("MUS_GameOver", 1.5f);
            Debug.Log("[FJ] Player defeated: " + cause);
            StartCoroutine(LoadAfter(SceneNames.GameOver, 2.0f, new Color(0.03f, 0.07f, 0.12f, 1f)));
        }

        public void Victory()
        {
            if (_ending) return;
            _ending = true;
            GameStateManager.Instance.SetState(GameState.Victory);
            if (player != null)
            {
                player.Freeze();
                player.GetComponent<PenguinAnimationController>()?.PlayVictory();
            }
            GameSession.HealthRemaining = _health != null ? _health.Current : 0f;
            GameSession.JourneyTime = JourneyTime;
            GameSession.JourneyCompleted = true;
            HUDController.Instance?.HideAll();
            AudioManager.Play("SFX_Penguin_Happy");
            Debug.Log($"[FJ] Journey complete. time={JourneyTime:0.0}s fish={GameSession.FishCollected}/{GameSession.FishTotal} health={GameSession.HealthRemaining:0}");
            StartCoroutine(LoadAfter(SceneNames.Victory, 1.6f, new Color(0.1f, 0.08f, 0.07f, 1f)));
        }

        IEnumerator LoadAfter(string scene, float delay, Color fade)
        {
            yield return new WaitForSeconds(delay);
            SceneLoader.Load(scene, 1.0f, 0.8f, false, fade);
        }

        // ---- Navigation used by Pause / GameOver / Victory ----
        public static void RestartFromCheckpoint()
        {
            if (!GameSession.HasCheckpoint) { RestartJourney(); return; }
            GameSession.RetryFromCheckpoint = true;
            SceneLoader.Load(SceneNames.Gameplay, 0.5f, 0.6f, true);
        }

        public static void RestartJourney()
        {
            GameSession.ResetJourney();
            SceneLoader.Load(SceneNames.Gameplay, 0.5f, 0.6f, true);
        }

        public static void QuitToMenu()
        {
            SceneLoader.Load(SceneNames.MainMenu);
        }
    }
}
