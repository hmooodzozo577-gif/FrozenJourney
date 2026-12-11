using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>Hover / focus / click feedback for menu buttons: gentle scale, gold focus ring, UI sounds.</summary>
    public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler, ISubmitHandler
    {
        public Graphic focusRing;
        public float hoverScale = 1.05f;
        public bool silent;

        bool _hover, _selected;
        Vector3 _base = Vector3.one;
        Selectable _sel;

        void Awake()
        {
            _base = transform.localScale;
            _sel = GetComponent<Selectable>();
            if (focusRing != null) focusRing.enabled = false;
        }

        void OnDisable()
        {
            _hover = _selected = false;
            transform.localScale = _base;
            if (focusRing != null) focusRing.enabled = false;
        }

        bool Interactable => _sel == null || _sel.IsInteractable();

        public void OnPointerEnter(PointerEventData e)
        {
            _hover = true;
            if (Interactable && !silent) AudioManager.Play("SFX_UI_Hover", 0.5f);
            if (Interactable && _sel != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData e) { _hover = false; }

        public void OnSelect(BaseEventData e)
        {
            _selected = true;
            if (focusRing != null) focusRing.enabled = true;
            if (!_hover && Interactable && !silent && !(e is PointerEventData)) AudioManager.Play("SFX_UI_Hover", 0.4f);
        }

        public void OnDeselect(BaseEventData e)
        {
            _selected = false;
            if (focusRing != null) focusRing.enabled = false;
        }

        public void OnPointerClick(PointerEventData e) { if (Interactable && !silent) AudioManager.Play("SFX_UI_Click"); }
        public void OnSubmit(BaseEventData e) { if (Interactable && !silent) AudioManager.Play("SFX_UI_Click"); }

        void Update()
        {
            float target = (_hover || _selected) && Interactable ? hoverScale : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, _base * target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }
    }
}
