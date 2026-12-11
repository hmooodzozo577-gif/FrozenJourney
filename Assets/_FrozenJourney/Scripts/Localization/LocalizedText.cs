using TMPro;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Binds a TextMeshPro label to a localization key. Refreshes on language change, mirrors alignment
    /// for Arabic and shapes Arabic text. Use SetKey / SetArgs / SetLiteral from code for dynamic values.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        public string key;
        [Tooltip("Upper-case the English string (HUD labels).")]
        public bool upperEnglish;
        public bool mirrorAlignment = true;

        TMP_Text _label;
        TextAlignmentOptions _authored;
        bool _init;
        object[] _args;
        string _literal;
        float _lastWidth = -1f;

        public TMP_Text Label { get { Init(); return _label; } }

        void Init()
        {
            if (_init) return;
            _init = true;
            _label = GetComponent<TMP_Text>();
            _authored = _label.alignment;
        }

        void OnEnable()
        {
            Init();
            LocalizationManager.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() { LocalizationManager.LanguageChanged -= Refresh; }

        void OnRectTransformDimensionsChange()
        {
            if (!_init || !isActiveAndEnabled || !LocalizationManager.IsRTL) return;
            float w = _label.rectTransform.rect.width;
            if (Mathf.Abs(w - _lastWidth) > 1f) Refresh();
        }

        public void SetKey(string newKey, params object[] args)
        {
            key = newKey; _args = args; _literal = null;
            Refresh();
        }

        public void SetArgs(params object[] args) { _args = args; Refresh(); }

        /// <summary>Show a literal (already logical) string, e.g. a resolution "1920 × 1080".</summary>
        public void SetLiteral(string text) { _literal = text; Refresh(); }

        public void Refresh()
        {
            Init();
            string s = _literal ?? (string.IsNullOrEmpty(key) ? _label.text : LocalizationManager.Get(key, _args));
            if (upperEnglish && !LocalizationManager.IsRTL) s = s.ToUpperInvariant();
            _lastWidth = _label.rectTransform.rect.width;
            TextDisplay.Apply(_label, s, _authored, mirrorAlignment);
        }
    }
}
