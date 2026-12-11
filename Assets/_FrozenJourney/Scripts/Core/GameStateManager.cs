using System;
using UnityEngine;

namespace FrozenJourney
{
    public enum GameState { Playing, Paused, Cinematic, Dead, Victory }

    /// <summary>
    /// Single source of truth for the Gameplay scene state. Player input, pause and HUD read it,
    /// so controls are blocked during cinematics, pause, death and victory.
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        public static GameStateManager Instance { get; private set; }
        public GameState State { get; private set; } = GameState.Playing;
        public event Action<GameState, GameState> OnStateChanged;

        public static bool IsPlaying => Instance == null || (Instance.State == GameState.Playing && !SceneLoader.IsLoading);

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void SetState(GameState next)
        {
            if (next == State) return;
            var prev = State;
            State = next;
            OnStateChanged?.Invoke(prev, next);
        }
    }
}
