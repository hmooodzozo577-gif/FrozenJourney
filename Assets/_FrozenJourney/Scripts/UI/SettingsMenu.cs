using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>
    /// Settings scene UI (also opened additively over the paused game). Volumes are heard immediately;
    /// quality, resolution, fullscreen, subtitles and language are saved with Apply. Back with unapplied
    /// changes asks before discarding. Reset restores defaults (language is kept).
    /// </summary>
    public class SettingsMenu : MonoBehaviour
    {
        public Slider master, music, sfx, narration;
        public TMP_Text masterValue, musicValue, sfxValue, narrationValue;
        public Button[] qualityButtons = new Button[3];
        public Graphic[] qualitySelected = new Graphic[3];
        public TMP_Dropdown resolution;
        public Toggle fullscreen;
        public Toggle subtitles;
        public Button langEn, langAr;
        public Graphic langEnSelected, langArSelected;
        public Button apply, reset, back;
        public ConfirmDialog confirm;
        public CanvasGroup savedToast;

        [Header("Overlay handling")]
        public Camera sceneCamera;
        public EventSystem ownEventSystem;
        public Image backdrop;
        public GameObject sceneDecor;

        GameSettings _edited;
        List<Vector2Int> _resolutions = new List<Vector2Int>();
        bool _overlay, _populating;
        float _savedUntil;

        void Awake()
        {
            _overlay = SceneLoader.SettingsOverlayOpen;
            if (_overlay)
            {
                if (sceneCamera != null) sceneCamera.gameObject.SetActive(false);
                if (sceneDecor != null) sceneDecor.SetActive(false);
                if (ownEventSystem != null && FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length > 1) ownEventSystem.gameObject.SetActive(false);
                if (backdrop != null) backdrop.color = new Color(0.03f, 0.07f, 0.12f, 0.78f);
            }
        }

        void Start()
        {
            if (!_overlay) MusicController.Play("MUS_MainMenu", 1.5f);
            _edited = SettingsManager.Current.Clone();
            BuildResolutions();
            Populate();

            master.onValueChanged.AddListener(v => { _edited.master = v; PreviewAudio(); });
            music.onValueChanged.AddListener(v => { _edited.music = v; PreviewAudio(); });
            sfx.onValueChanged.AddListener(v => { _edited.sfx = v; PreviewAudio(); });
            narration.onValueChanged.AddListener(v => { _edited.narration = v; PreviewAudio(); });
            for (int i = 0; i < qualityButtons.Length; i++)
            {
                int q = i;
                qualityButtons[i].onClick.AddListener(() => { _edited.quality = q; RefreshSelections(); });
            }
            resolution.onValueChanged.AddListener(i =>
            {
                if (_populating || i < 0 || i >= _resolutions.Count) return;
                _edited.width = _resolutions[i].x; _edited.height = _resolutions[i].y;
            });
            fullscreen.onValueChanged.AddListener(v => { if (!_populating) _edited.fullscreen = v; });
            subtitles.onValueChanged.AddListener(v => { if (!_populating) _edited.subtitles = v; });
            langEn.onClick.AddListener(() => SetLanguage("en"));
            langAr.onClick.AddListener(() => SetLanguage("ar"));
            apply.onClick.AddListener(Apply);
            reset.onClick.AddListener(ResetDefaults);
            back.onClick.AddListener(Back);
            if (confirm != null) confirm.gameObject.SetActive(false);
            if (savedToast != null) savedToast.alpha = 0f;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(master.gameObject);
        }

        void BuildResolutions()
        {
            _resolutions = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct()
                .Where(r => r.x >= 1024 && r.y >= 600).OrderBy(r => r.x * 10000 + r.y).ToList();
            var current = new Vector2Int(Screen.width, Screen.height);
            if (!_resolutions.Contains(current)) _resolutions.Add(current);
            if (_edited.width > 0 && !_resolutions.Contains(new Vector2Int(_edited.width, _edited.height)))
                _resolutions.Add(new Vector2Int(_edited.width, _edited.height));
            _resolutions = _resolutions.OrderBy(r => r.x * 10000 + r.y).ToList();
            resolution.ClearOptions();
            resolution.AddOptions(_resolutions.Select(r => $"{r.x} × {r.y}").ToList());
        }

        void Populate()
        {
            _populating = true;
            master.SetValueWithoutNotify(_edited.master);
            music.SetValueWithoutNotify(_edited.music);
            sfx.SetValueWithoutNotify(_edited.sfx);
            narration.SetValueWithoutNotify(_edited.narration);
            var want = new Vector2Int(_edited.width > 0 ? _edited.width : Screen.width, _edited.height > 0 ? _edited.height : Screen.height);
            int idx = _resolutions.IndexOf(want);
            resolution.SetValueWithoutNotify(idx >= 0 ? idx : _resolutions.Count - 1);
            resolution.RefreshShownValue();
            fullscreen.SetIsOnWithoutNotify(_edited.fullscreen);
            subtitles.SetIsOnWithoutNotify(_edited.subtitles);
            _populating = false;
            RefreshSelections();
            RefreshValues();
        }

        void RefreshValues()
        {
            if (masterValue != null) masterValue.text = Mathf.RoundToInt(_edited.master * 100) + "%";
            if (musicValue != null) musicValue.text = Mathf.RoundToInt(_edited.music * 100) + "%";
            if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(_edited.sfx * 100) + "%";
            if (narrationValue != null) narrationValue.text = Mathf.RoundToInt(_edited.narration * 100) + "%";
        }

        void RefreshSelections()
        {
            for (int i = 0; i < qualitySelected.Length; i++) if (qualitySelected[i] != null) qualitySelected[i].enabled = _edited.quality == i;
            bool ar = _edited.language == "ar";
            if (langEnSelected != null) langEnSelected.enabled = !ar;
            if (langArSelected != null) langArSelected.enabled = ar;
        }

        void PreviewAudio()
        {
            SettingsManager.SetAudio(_edited.master, _edited.music, _edited.sfx, _edited.narration, false);
            RefreshValues();
        }

        void SetLanguage(string lang)
        {
            _edited.language = lang;
            SettingsManager.SetLanguage(lang, false); // live preview, saved on Apply
            RefreshSelections();
        }

        bool IsDirty()
        {
            var s = SettingsManager.Current;
            // Current holds the live-previewed audio/language, so compare against the saved prefs.
            return !Mathf.Approximately(PlayerPrefs.GetFloat("FJ.master", s.master), _edited.master)
                || !Mathf.Approximately(PlayerPrefs.GetFloat("FJ.music", s.music), _edited.music)
                || !Mathf.Approximately(PlayerPrefs.GetFloat("FJ.sfx", s.sfx), _edited.sfx)
                || !Mathf.Approximately(PlayerPrefs.GetFloat("FJ.narration", s.narration), _edited.narration)
                || PlayerPrefs.GetString("FJ.language", "en") != _edited.language
                || s.quality != _edited.quality
                || (_edited.width > 0 && (s.width != _edited.width || s.height != _edited.height))
                || s.fullscreen != _edited.fullscreen
                || s.subtitles != _edited.subtitles;
        }

        void Apply()
        {
            SettingsManager.Apply(_edited);
            _edited = SettingsManager.Current.Clone();
            AudioManager.Play("SFX_UI_Confirm");
            _savedUntil = Time.unscaledTime + 1.6f;
            Debug.Log($"[FJ] Settings applied: quality={_edited.quality} res={_edited.width}x{_edited.height} fullscreen={_edited.fullscreen} lang={_edited.language}");
        }

        void ResetDefaults()
        {
            var d = SettingsManager.Defaults();
            d.language = _edited.language;
            _edited = d;
            Populate();
            PreviewAudio();
        }

        void Back()
        {
            if (IsDirty())
            {
                confirm.Show("SET_UNSAVED_TITLE", "SET_UNSAVED_BODY", "SET_DISCARD", "SET_KEEP", Discard);
                return;
            }
            Leave();
        }

        void Discard()
        {
            // Restore what is saved on disk.
            SettingsManager.SetAudio(PlayerPrefs.GetFloat("FJ.master", 0.85f), PlayerPrefs.GetFloat("FJ.music", 0.7f),
                PlayerPrefs.GetFloat("FJ.sfx", 0.85f), PlayerPrefs.GetFloat("FJ.narration", 1f), false);
            SettingsManager.SetLanguage(PlayerPrefs.GetString("FJ.language", "en"), false);
            Leave();
        }

        void Leave()
        {
            if (_overlay) SceneLoader.CloseSettingsOverlay();
            else SceneLoader.Load(SceneNames.MainMenu, 0.3f, 0.4f);
        }

        void Update()
        {
            if (savedToast != null) savedToast.alpha = Mathf.MoveTowards(savedToast.alpha, Time.unscaledTime < _savedUntil ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (!KeyboardPlayerInput.PausePressed) return;
            if (confirm != null && confirm.IsOpen) confirm.Close(false);
            else Back();
        }
    }
}
