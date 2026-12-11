using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>Victory scene: plays the reunion cinematic, then shows the journey summary and buttons.</summary>
    public class VictoryController : MonoBehaviour
    {
        public CinematicManager cinematic;
        public CanvasGroup resultsGroup;
        public GameObject resultsPanel, creditsPanel;
        public TMP_Text timeValue, fishValue, healthValue, retriesValue;
        public Button playAgain, menu, credits, creditsBack;

        bool _shown;

        void Start()
        {
            Time.timeScale = 1f;
            MusicController.Play("MUS_Victory", 1.5f, false);
            resultsPanel.SetActive(false);
            creditsPanel.SetActive(false);
            if (cinematic != null) cinematic.onFinished.AddListener(ShowResults);
            else ShowResults();
            playAgain.onClick.AddListener(() => { GameSession.ResetJourney(); SceneLoader.Load(SceneNames.Intro, 0.8f, 0.8f); });
            menu.onClick.AddListener(GameManager.QuitToMenu);
            credits.onClick.AddListener(() => { resultsPanel.SetActive(false); creditsPanel.SetActive(true); ShowQuote(false); Select(creditsBack); });
            creditsBack.onClick.AddListener(() => { creditsPanel.SetActive(false); resultsPanel.SetActive(true); ShowQuote(true); Select(credits); });
        }

        void ShowResults()
        {
            if (_shown) return;
            _shown = true;
            resultsPanel.SetActive(true);
            if (resultsGroup != null) resultsGroup.alpha = 0f;
            timeValue.text = GameSession.FormatTime(GameSession.JourneyTime);
            fishValue.text = $"{GameSession.FishCollected} / {GameSession.FishTotal}";
            healthValue.text = $"{Mathf.CeilToInt(GameSession.HealthRemaining)} / {Mathf.RoundToInt(GameSession.MaxHealth)}";
            retriesValue.text = GameSession.Retries.ToString();
            Select(playAgain);
            Debug.Log($"[FJ] Victory summary: time={timeValue.text} fish={fishValue.text} health={healthValue.text} retries={GameSession.Retries}");
        }

        void Update()
        {
            if (_shown && resultsGroup != null) resultsGroup.alpha = Mathf.MoveTowards(resultsGroup.alpha, 1f, Time.unscaledDeltaTime * 1.5f);
            if (_shown && creditsPanel.activeSelf && KeyboardPlayerInput.PausePressed)
            {
                creditsPanel.SetActive(false); resultsPanel.SetActive(true); ShowQuote(true); Select(credits);
            }
        }

        static void Select(Selectable s)
        {
            if (s != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(s.gameObject);
        }

        /// <summary>The closing quote sits behind the credits panel; hide it while the credits are open.</summary>
        void ShowQuote(bool on)
        {
            if (cinematic != null && cinematic.messageGroup != null) cinematic.messageGroup.gameObject.SetActive(on);
        }
    }
}
