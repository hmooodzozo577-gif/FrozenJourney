using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>Reusable modal: localized title/body and two buttons. The safe option has default focus.</summary>
    public class ConfirmDialog : MonoBehaviour
    {
        public LocalizedText title;
        public LocalizedText body;
        public Button yesButton;
        public Button noButton;
        public LocalizedText yesLabel;
        public LocalizedText noLabel;

        Action _onYes, _onNo;
        GameObject _returnFocus;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            yesButton.onClick.AddListener(() => Close(true));
            noButton.onClick.AddListener(() => Close(false));
        }

        public void Show(string titleKey, string bodyKey, string yesKey, string noKey, Action onYes, Action onNo = null)
        {
            _onYes = onYes; _onNo = onNo;
            _returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            gameObject.SetActive(true);
            title.SetKey(titleKey);
            body.SetKey(bodyKey);
            yesLabel.SetKey(yesKey);
            noLabel.SetKey(noKey);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(noButton.gameObject);
        }

        public void Close(bool yes)
        {
            gameObject.SetActive(false);
            if (EventSystem.current != null && _returnFocus != null && _returnFocus.activeInHierarchy) EventSystem.current.SetSelectedGameObject(_returnFocus);
            if (yes) _onYes?.Invoke(); else _onNo?.Invoke();
        }
    }
}
