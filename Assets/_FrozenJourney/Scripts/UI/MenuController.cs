using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>Main menu: Play, Settings, How to Play, Language (EN / AR), Credits and Quit (with confirmation).</summary>
    public class MenuController : MonoBehaviour
    {
        public Button playButton, settingsButton, howToButton, creditsButton, quitButton;
        public Button langEnButton, langArButton;
        public Graphic langEnSelected, langArSelected;
        public GameObject mainPanel, howToPanel, creditsPanel;
        public Button howToBack, creditsBack;
        public ConfirmDialog confirm;
        public LocalizedText footer;

        void Start()
        {
            Time.timeScale = 1f;
            MusicController.Play("MUS_MainMenu", 1.5f);
            playButton.onClick.AddListener(Play);
            settingsButton.onClick.AddListener(() => SceneLoader.Load(SceneNames.Settings, 0.3f, 0.4f));
            howToButton.onClick.AddListener(() => Open(howToPanel, howToBack));
            creditsButton.onClick.AddListener(() => Open(creditsPanel, creditsBack));
            quitButton.onClick.AddListener(AskQuit);
            howToBack.onClick.AddListener(CloseSubPanels);
            creditsBack.onClick.AddListener(CloseSubPanels);
            langEnButton.onClick.AddListener(() => SetLang("en"));
            langArButton.onClick.AddListener(() => SetLang("ar"));
            if (footer != null) footer.SetKey("MENU_FOOTER", Application.version);
            howToPanel.SetActive(false);
            creditsPanel.SetActive(false);
            if (confirm != null) confirm.gameObject.SetActive(false);
            RefreshLang();
            LocalizationManager.LanguageChanged += RefreshLang;
            Select(playButton);
        }

        void OnDestroy() { LocalizationManager.LanguageChanged -= RefreshLang; }

        void Play()
        {
            GameSession.ResetJourney();
            AudioManager.Play("SFX_UI_Confirm");
            SceneLoader.Load(SceneNames.Intro, 0.8f, 0.8f);
        }

        void SetLang(string lang)
        {
            SettingsManager.SetLanguage(lang);
        }

        void RefreshLang()
        {
            bool ar = LocalizationManager.IsRTL;
            if (langEnSelected != null) langEnSelected.enabled = !ar;
            if (langArSelected != null) langArSelected.enabled = ar;
        }

        void Open(GameObject panel, Button focus)
        {
            mainPanel.SetActive(false);
            panel.SetActive(true);
            Select(focus);
        }

        void CloseSubPanels()
        {
            bool wasHow = howToPanel.activeSelf;
            howToPanel.SetActive(false);
            creditsPanel.SetActive(false);
            mainPanel.SetActive(true);
            Select(wasHow ? howToButton : creditsButton);
        }

        void AskQuit()
        {
            confirm.Show("CONFIRM_QUIT_TITLE", "CONFIRM_QUIT_BODY_MENU", "CONFIRM_QUIT_YES", "CONFIRM_QUIT_NO", SceneLoader.Quit, () => Select(quitButton));
        }

        static void Select(Selectable s)
        {
            if (s != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(s.gameObject);
        }

        void Update()
        {
            if (!KeyboardPlayerInput.PausePressed) return;
            if (confirm != null && confirm.IsOpen) confirm.Close(false);
            else if (howToPanel.activeSelf || creditsPanel.activeSelf) CloseSubPanels();
            else AskQuit();
        }
    }
}
