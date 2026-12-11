using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>
    /// Pause menu (Esc): Resume, Restart from checkpoint, Restart journey, Settings (overlay scene),
    /// Controls, Main menu (confirmed). Freezes time and world sounds; menus use unscaled time.
    /// </summary>
    public class PauseManager : MonoBehaviour
    {
        public static PauseManager Instance { get; private set; }
        public GameObject pausePanel, controlsPanel;
        public Button resume, restartCheckpoint, restartJourney, settings, controls, mainMenu, controlsBack;
        public ConfirmDialog confirm;

        public bool IsPaused { get; private set; }

        void Awake() { Instance = this; }
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SceneLoader.SettingsOverlayClosed -= OnSettingsClosed;
        }

        void Start()
        {
            pausePanel.SetActive(false);
            controlsPanel.SetActive(false);
            if (confirm != null) confirm.gameObject.SetActive(false);
            resume.onClick.AddListener(Resume);
            restartCheckpoint.onClick.AddListener(() => confirm.Show("CONFIRM_RESTART_TITLE", "CONFIRM_MENU_BODY", "PAUSE_RESTART_CP", "CONFIRM_MENU_NO", () => { Unfreeze(); GameManager.RestartFromCheckpoint(); }));
            restartJourney.onClick.AddListener(() => confirm.Show("CONFIRM_RESTART_TITLE", "CONFIRM_RESTART_BODY", "PAUSE_RESTART_JOURNEY", "CONFIRM_MENU_NO", () => { Unfreeze(); GameManager.RestartJourney(); }));
            settings.onClick.AddListener(OpenSettings);
            controls.onClick.AddListener(() => { pausePanel.SetActive(false); controlsPanel.SetActive(true); Select(controlsBack); });
            controlsBack.onClick.AddListener(() => { controlsPanel.SetActive(false); pausePanel.SetActive(true); Select(controls); });
            mainMenu.onClick.AddListener(() => confirm.Show("CONFIRM_MENU_TITLE", "CONFIRM_MENU_BODY", "CONFIRM_MENU_YES", "CONFIRM_MENU_NO", () => { Unfreeze(); GameManager.QuitToMenu(); }));
            SceneLoader.SettingsOverlayClosed += OnSettingsClosed;
        }

        void Update()
        {
            if (!KeyboardPlayerInput.PausePressed || SceneLoader.IsLoading) return;
            if (SceneLoader.SettingsOverlayOpen) return; // the settings scene handles its own Esc
            if (!IsPaused) { Pause(); return; }
            if (confirm != null && confirm.IsOpen) { confirm.Close(false); return; }
            if (controlsPanel.activeSelf) { controlsPanel.SetActive(false); pausePanel.SetActive(true); Select(controls); return; }
            Resume();
        }

        public void Pause()
        {
            var gsm = GameStateManager.Instance;
            if (gsm == null || gsm.State != GameState.Playing) return;
            IsPaused = true;
            gsm.SetState(GameState.Paused);
            Time.timeScale = 0f;
            AudioManager.SetWorldPaused(true);
            MusicController.Duck(0.35f);
            AudioManager.Play("SFX_UI_Pause");
            pausePanel.SetActive(true);
            restartCheckpoint.interactable = GameSession.HasCheckpoint;
            Select(resume);
        }

        public void Resume()
        {
            if (!IsPaused) return;
            Unfreeze();
            AudioManager.Play("SFX_UI_Resume");
        }

        void Unfreeze()
        {
            IsPaused = false;
            pausePanel.SetActive(false);
            controlsPanel.SetActive(false);
            Time.timeScale = 1f;
            AudioManager.SetWorldPaused(false);
            MusicController.Duck(1f);
            var gsm = GameStateManager.Instance;
            if (gsm != null && gsm.State == GameState.Paused) gsm.SetState(GameState.Playing);
        }

        void OpenSettings()
        {
            pausePanel.SetActive(false);
            SceneLoader.OpenSettingsOverlay();
        }

        void OnSettingsClosed()
        {
            if (!IsPaused) return;
            pausePanel.SetActive(true);
            Select(settings);
        }

        static void Select(Selectable s)
        {
            if (s != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(s.gameObject);
        }
    }
}
