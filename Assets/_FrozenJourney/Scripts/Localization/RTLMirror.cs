using UnityEngine;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>
    /// Mirrors a UI element for right-to-left (Arabic) layout: anchors and position, horizontal layout order,
    /// bar fill origin and directional icons. Never put it on logos, Play icons or numbers.
    /// </summary>
    [DisallowMultipleComponent]
    public class RTLMirror : MonoBehaviour
    {
        public bool mirrorAnchors = true;
        public bool reverseLayout = true;
        public bool flipFillOrigin = true;
        public bool flipScaleX;
        [Tooltip("Optional sprite used in right-to-left layout (e.g. a gradient that must face the other way).")]
        public Sprite rtlSprite;
        Sprite _ltrSprite;

        bool _captured;
        Vector2 _aMin, _aMax, _pivot, _pos;
        bool _rev;
        int _fill;
        Vector3 _scale;

        void Capture()
        {
            if (_captured) return;
            _captured = true;
            var rt = transform as RectTransform;
            if (rt != null) { _aMin = rt.anchorMin; _aMax = rt.anchorMax; _pivot = rt.pivot; _pos = rt.anchoredPosition; }
            var h = GetComponent<HorizontalLayoutGroup>();
            if (h != null) _rev = h.reverseArrangement;
            var img = GetComponent<Image>();
            if (img != null) { _fill = img.fillOrigin; _ltrSprite = img.sprite; }
            _scale = transform.localScale;
        }

        void OnEnable()
        {
            Capture();
            LocalizationManager.LanguageChanged += Apply;
            Apply();
        }

        void OnDisable() { LocalizationManager.LanguageChanged -= Apply; }

        public void Apply()
        {
            Capture();
            bool rtl = LocalizationManager.IsRTL;
            var rt = transform as RectTransform;
            if (rt != null && mirrorAnchors)
            {
                rt.anchorMin = rtl ? new Vector2(1f - _aMax.x, _aMin.y) : _aMin;
                rt.anchorMax = rtl ? new Vector2(1f - _aMin.x, _aMax.y) : _aMax;
                rt.pivot = rtl ? new Vector2(1f - _pivot.x, _pivot.y) : _pivot;
                rt.anchoredPosition = rtl ? new Vector2(-_pos.x, _pos.y) : _pos;
            }
            var h = GetComponent<HorizontalLayoutGroup>();
            if (h != null && reverseLayout) h.reverseArrangement = rtl ? !_rev : _rev;
            var img = GetComponent<Image>();
            if (img != null && flipFillOrigin && img.type == Image.Type.Filled && img.fillMethod == Image.FillMethod.Horizontal)
                img.fillOrigin = rtl ? 1 - _fill : _fill;
            if (img != null && rtlSprite != null) img.sprite = rtl ? rtlSprite : _ltrSprite;
            if (flipScaleX) transform.localScale = rtl ? new Vector3(-Mathf.Abs(_scale.x), _scale.y, _scale.z) : _scale;
        }
    }
}
