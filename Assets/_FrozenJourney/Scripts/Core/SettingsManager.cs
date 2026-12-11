using System;
using UnityEngine;

namespace FrozenJourney
{
    [Serializable]
    public class GameSettings
    {
        public float master = 0.85f;
        public float music = 0.7f;
        public float sfx = 0.85f;
        public float narration = 1f;
        public int quality = 1;              // 0 Low, 1 Medium, 2 High
        public int width;                    // 0 = keep current
        public int height;
        public bool fullscreen = true;
        public string language = "en";
        public bool subtitles = true;

        public GameSettings Clone() => (GameSettings)MemberwiseClone();
    }

    /// <summary>
    /// Loads, applies and saves player settings (PlayerPrefs). Audio and language apply immediately;
    /// display settings (quality, resolution, fullscreen) apply on Apply().
    /// </summary>
    public class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance { get; private set; }
        public static GameSettings Current => Instance != null ? Instance._current : (_fallback ??= new GameSettings());
        static GameSettings _fallback;
        public static event Action OnAudioChanged;
        public static event Action OnLanguageChanged;
        public static event Action OnSettingsApplied;

        const string Prefix = "FJ.";
        GameSettings _current;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _current = Load();
            ApplyQuality(_current.quality);
        }

        public static GameSettings Defaults()
        {
            var d = new GameSettings
            {
                width = Screen.currentResolution.width,
                height = Screen.currentResolution.height,
                fullscreen = true,
                quality = 1
            };
            return d;
        }

        static GameSettings Load()
        {
            var s = new GameSettings
            {
                master = PlayerPrefs.GetFloat(Prefix + "master", 0.85f),
                music = PlayerPrefs.GetFloat(Prefix + "music", 0.7f),
                sfx = PlayerPrefs.GetFloat(Prefix + "sfx", 0.85f),
                narration = PlayerPrefs.GetFloat(Prefix + "narration", 1f),
                quality = PlayerPrefs.GetInt(Prefix + "quality", 1),
                width = PlayerPrefs.GetInt(Prefix + "width", Screen.width),
                height = PlayerPrefs.GetInt(Prefix + "height", Screen.height),
                fullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", Screen.fullScreen ? 1 : 0) == 1,
                language = PlayerPrefs.GetString(Prefix + "language", "en"),
                subtitles = PlayerPrefs.GetInt(Prefix + "subtitles", 1) == 1
            };
            if (s.language != "en" && s.language != "ar") s.language = "en";
            return s;
        }

        public static void Save()
        {
            var s = Current;
            PlayerPrefs.SetFloat(Prefix + "master", s.master);
            PlayerPrefs.SetFloat(Prefix + "music", s.music);
            PlayerPrefs.SetFloat(Prefix + "sfx", s.sfx);
            PlayerPrefs.SetFloat(Prefix + "narration", s.narration);
            PlayerPrefs.SetInt(Prefix + "quality", s.quality);
            PlayerPrefs.SetInt(Prefix + "width", s.width);
            PlayerPrefs.SetInt(Prefix + "height", s.height);
            PlayerPrefs.SetInt(Prefix + "fullscreen", s.fullscreen ? 1 : 0);
            PlayerPrefs.SetString(Prefix + "language", s.language);
            PlayerPrefs.SetInt(Prefix + "subtitles", s.subtitles ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Live audio preview (heard immediately; saved on Apply or by SetAudio(save:true)).</summary>
        public static void SetAudio(float master, float music, float sfx, float narration, bool save)
        {
            var s = Current;
            s.master = Mathf.Clamp01(master); s.music = Mathf.Clamp01(music);
            s.sfx = Mathf.Clamp01(sfx); s.narration = Mathf.Clamp01(narration);
            OnAudioChanged?.Invoke();
            if (save) Save();
        }

        public static void SetLanguage(string lang, bool save = true)
        {
            if (lang != "en" && lang != "ar") lang = "en";
            if (Current.language == lang) return;
            Current.language = lang;
            if (save) Save();
            OnLanguageChanged?.Invoke();
        }

        /// <summary>Copies the edited settings in, applies display options and saves.</summary>
        public static void Apply(GameSettings edited)
        {
            var s = Current;
            bool langChanged = s.language != edited.language;
            s.master = edited.master; s.music = edited.music; s.sfx = edited.sfx; s.narration = edited.narration;
            s.quality = Mathf.Clamp(edited.quality, 0, 2);
            s.width = edited.width; s.height = edited.height; s.fullscreen = edited.fullscreen;
            s.subtitles = edited.subtitles; s.language = edited.language;
            ApplyQuality(s.quality);
            if (s.width > 0 && s.height > 0)
                Screen.SetResolution(s.width, s.height, s.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            Save();
            OnAudioChanged?.Invoke();
            if (langChanged) OnLanguageChanged?.Invoke();
            OnSettingsApplied?.Invoke();
        }

        static void ApplyQuality(int level)
        {
            int count = QualitySettings.names.Length;
            if (count == 0) return;
            QualitySettings.SetQualityLevel(Mathf.Clamp(level, 0, count - 1), true);
        }
    }
}
