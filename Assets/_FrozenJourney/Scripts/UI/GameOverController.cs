using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>GameOver scene: the penguin sits sadly in the snow; cause message; retry / restart / menu.</summary>
    public class GameOverController : MonoBehaviour
    {
        public LocalizedText message;
        public Button retry, restart, menu;
        public Animator penguin;

        void Start()
        {
            Time.timeScale = 1f;
            MusicController.Play("MUS_GameOver", 1.5f);
            if (message != null) message.SetKey(GameSession.FailCauseKey(GameSession.LastFailCause));
            bool canRetry = GameSession.HasCheckpoint;
            retry.gameObject.SetActive(canRetry);
            if (!canRetry) CloseRetryGap();
            retry.onClick.AddListener(GameManager.RestartFromCheckpoint);
            restart.onClick.AddListener(GameManager.RestartJourney);
            menu.onClick.AddListener(GameManager.QuitToMenu);
            if (penguin != null) penguin.SetBool(PenguinAnimationController.SadSitHash, true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject((canRetry ? retry : restart).gameObject);
            Debug.Log("[FJ] GameOver shown. Cause=" + GameSession.LastFailCause + " checkpoint=" + canRetry);
        }

        /// <summary>Without a checkpoint the Retry button is hidden: move Restart and Menu up into its slot so no empty gap is left.</summary>
        void CloseRetryGap()
        {
            var top = ((RectTransform)retry.transform).anchoredPosition;
            var next = (RectTransform)restart.transform;
            Vector2 shift = top - next.anchoredPosition;
            next.anchoredPosition += shift;
            ((RectTransform)menu.transform).anchoredPosition += shift;
        }
    }
}
