using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>
    /// Runs a Timeline cinematic (Cinemachine shots live on the Timeline) and everything keyed to its clock:
    /// localized subtitles, optional narration clips per cue (VO_Intro_EN_01... / VO_Intro_AR_01...),
    /// timed sounds/music/messages, hold-to-skip, and the transition when it ends.
    /// </summary>
    public class CinematicManager : MonoBehaviour
    {
        [Serializable]
        public class SubtitleCue
        {
            public string key;
            public float start;
            public float end;
            public string voicePrefix = "VO_Intro";
        }

        [Serializable]
        public class TimedEvent
        {
            public float time;
            public string action;   // sfx | music | show | hide | message
            public string arg;
            [NonSerialized] public bool fired;
        }

        public PlayableDirector director;
        public float duration = 37f;
        public SubtitleCue[] subtitles = new SubtitleCue[0];
        public TimedEvent[] events = new TimedEvent[0];
        public GameObject[] showTargets = new GameObject[0];

        [Header("UI")]
        public TMP_Text subtitleLabel;
        public CanvasGroup subtitleGroup;
        public Image skipRing;
        public CanvasGroup skipGroup;
        public TMP_Text messageLabel;
        public CanvasGroup messageGroup;

        [Header("Flow")]
        public bool allowSkip = true;
        public float skipHoldSeconds = 1f;
        public string nextScene;
        public UnityEvent onFinished = new UnityEvent();

        public float Time01 => duration > 0f ? Mathf.Clamp01(_t / duration) : 1f;
        public float Elapsed => _t;
        public bool Finished { get; private set; }

        float _t, _hold, _skipVisible;
        int _activeCue = -1;
        string _messageKey;

        void Start()
        {
            if (director != null)
            {
                director.extrapolationMode = DirectorWrapMode.Hold;
                director.time = 0;
                director.Play();
            }
            if (subtitleGroup != null) subtitleGroup.alpha = 0f;
            if (messageGroup != null) messageGroup.alpha = 0f;
            if (skipGroup != null) skipGroup.alpha = 0f;
            LocalizationManager.LanguageChanged += RefreshTexts;
        }

        void OnDestroy() { LocalizationManager.LanguageChanged -= RefreshTexts; }

        void RefreshTexts()
        {
            if (_activeCue >= 0 && subtitleLabel != null)
                TextDisplay.Apply(subtitleLabel, LocalizationManager.Get(subtitles[_activeCue].key), TextAlignmentOptions.Center, false);
            if (_messageKey != null && messageLabel != null)
                TextDisplay.Apply(messageLabel, LocalizationManager.Get(_messageKey), TextAlignmentOptions.Center, false);
        }

        void Update()
        {
            if (Finished) return;
            _t += Time.deltaTime;
            if (director != null && Mathf.Abs((float)director.time - _t) > 0.25f && _t < duration) director.time = _t;

            UpdateSubtitles();
            UpdateEvents();
            UpdateSkip();

            if (_t >= duration) Finish();
        }

        void UpdateSubtitles()
        {
            int cue = -1;
            for (int i = 0; i < subtitles.Length; i++)
                if (_t >= subtitles[i].start && _t < subtitles[i].end) { cue = i; break; }

            if (cue != _activeCue)
            {
                _activeCue = cue;
                if (cue >= 0)
                {
                    var c = subtitles[cue];
                    string lang = LocalizationManager.IsRTL ? "AR" : "EN";
                    string voiceId = $"{c.voicePrefix}_{lang}_{(cue + 1):00}";
                    bool hasVoice = AudioManager.Has(voiceId);
                    if (hasVoice) AudioManager.Play(voiceId);
                    bool show = SettingsManager.Current.subtitles || !hasVoice;
                    if (subtitleLabel != null && show)
                        TextDisplay.Apply(subtitleLabel, LocalizationManager.Get(c.key), TextAlignmentOptions.Center, false);
                    else if (subtitleLabel != null) subtitleLabel.text = string.Empty;
                }
            }
            if (subtitleGroup != null)
            {
                float target = _activeCue >= 0 ? 1f : 0f;
                subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, target, Time.deltaTime * 3f);
            }
            if (messageGroup != null)
                messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, _messageKey != null ? 1f : 0f, Time.deltaTime * 0.8f);
        }

        void UpdateEvents()
        {
            foreach (var e in events)
            {
                if (e.fired || _t < e.time) continue;
                e.fired = true;
                switch (e.action)
                {
                    case "sfx": AudioManager.Play(e.arg); break;
                    case "music": MusicController.Play(e.arg, 2f); break;
                    case "message":
                        _messageKey = e.arg;
                        if (messageLabel != null) TextDisplay.Apply(messageLabel, LocalizationManager.Get(e.arg), TextAlignmentOptions.Center, false);
                        break;
                    case "show":
                    case "hide":
                        foreach (var go in showTargets) if (go != null && go.name == e.arg) go.SetActive(e.action == "show");
                        break;
                }
            }
        }

        void UpdateSkip()
        {
            if (!allowSkip) return;
            bool held = false;
            var k = Keyboard.current;
            var g = Gamepad.current;
            var m = Mouse.current;
            if (k != null && (k.escapeKey.isPressed || k.spaceKey.isPressed || k.enterKey.isPressed)) held = true;
            if (g != null && (g.buttonSouth.isPressed || g.startButton.isPressed)) held = true;
            if (m != null && m.leftButton.isPressed) held = true;
            bool anyPress = (k != null && k.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
            if (anyPress) _skipVisible = 3f;
            _skipVisible -= Time.deltaTime;
            _hold = held ? _hold + Time.deltaTime : Mathf.Max(0f, _hold - Time.deltaTime * 2f);
            if (skipRing != null) skipRing.fillAmount = Mathf.Clamp01(_hold / skipHoldSeconds);
            if (skipGroup != null) skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, (_skipVisible > 0f || _hold > 0f || _t < 4f) ? 1f : 0f, Time.deltaTime * 3f);
            if (_hold >= skipHoldSeconds) Skip();
        }

        public void Skip()
        {
            if (Finished) return;
            Debug.Log("[FJ] Cinematic skipped at " + _t.ToString("0.0") + "s");
            AudioManager.Play("SFX_UI_Confirm");
            Finish();
        }

        void Finish()
        {
            if (Finished) return;
            Finished = true;
            if (subtitleGroup != null) subtitleGroup.alpha = 0f;
            if (skipGroup != null) skipGroup.alpha = 0f;
            onFinished?.Invoke();
            // Dark loading screen (the light tip text is readable on it; a white one looked like a blank screen).
            if (!string.IsNullOrEmpty(nextScene)) SceneLoader.Load(nextScene, 0.9f, 0.8f, true);
        }
    }
}
