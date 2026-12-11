using System.Collections;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Two-source music player with smooth crossfades (unscaled time, so it works while paused).
    /// Track ids: MUS_MainMenu, MUS_Intro, MUS_Exploration, MUS_Seal, MUS_Chase, MUS_Avalanche, MUS_GameOver, MUS_Victory.
    /// </summary>
    public class MusicController : MonoBehaviour
    {
        public static MusicController Instance { get; private set; }
        public string CurrentId { get; private set; }

        AudioSource _a, _b;
        bool _aActive = true;
        float _duck = 1f, _duckTarget = 1f;
        Coroutine _fade;
        float _activeTarget;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _a = MakeSource("Music_A");
            _b = MakeSource("Music_B");
            SettingsManager.OnAudioChanged += Refresh;
        }

        void OnDestroy() { if (Instance == this) SettingsManager.OnAudioChanged -= Refresh; }

        AudioSource MakeSource(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.ignoreListenerPause = true;
            s.volume = 0f;
            return s;
        }

        AudioSource Active => _aActive ? _a : _b;
        AudioSource Inactive => _aActive ? _b : _a;

        void Start()
        {
            var g = AudioManager.Instance != null ? AudioManager.Instance.GroupFor(AudioCategory.Music) : null;
            _a.outputAudioMixerGroup = g; _b.outputAudioMixerGroup = g;
        }

        public static void Play(string id, float fade = 1.5f, bool loop = true, bool restartIfSame = false)
        {
            if (Instance == null) return;
            Instance.PlayInternal(id, fade, loop, restartIfSame);
        }

        public static void Stop(float fade = 1.2f)
        {
            if (Instance == null) return;
            Instance.PlayInternal(null, fade, true, false);
        }

        /// <summary>Lower the music (pause menu, narration). 1 = full.</summary>
        public static void Duck(float amount) { if (Instance != null) Instance._duckTarget = Mathf.Clamp01(amount); }

        void PlayInternal(string id, float fade, bool loop, bool restartIfSame)
        {
            if (id == CurrentId && !restartIfSame && id != null) return;
            AudioClip clip = null;
            float vol = 1f;
            if (id != null && AudioManager.Instance != null)
            {
                var e = AudioManager.Instance.Library.Find(id);
                if (e != null && e.clips != null && e.clips.Length > 0) { clip = e.clips[0]; vol = e.volume; }
                else Debug.LogWarning("[FJ] Music not available (silent fallback): " + id);
            }
            CurrentId = id;
            var from = Active;
            var to = Inactive;
            _aActive = !_aActive;
            to.Stop();
            to.clip = clip;
            to.loop = loop;
            to.volume = 0f;
            if (clip != null) to.Play();
            _activeTarget = vol;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Crossfade(from, to, fade, vol));
        }

        IEnumerator Crossfade(AudioSource from, AudioSource to, float duration, float targetVol)
        {
            float fromStart = from.volume;
            float t = 0f;
            duration = Mathf.Max(0.01f, duration);
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float master = SettingsManager.Current.music * _duck;
                from.volume = Mathf.Lerp(fromStart, 0f, k);
                to.volume = Mathf.Lerp(0f, targetVol, k) * master;
                yield return null;
            }
            from.Stop();
            from.volume = 0f;
            _fade = null;
        }

        void Refresh()
        {
            if (_fade == null) Active.volume = _activeTarget * SettingsManager.Current.music * _duck;
        }

        void Update()
        {
            if (Mathf.Abs(_duck - _duckTarget) > 0.001f)
            {
                _duck = Mathf.MoveTowards(_duck, _duckTarget, Time.unscaledDeltaTime * 1.5f);
                Refresh();
            }
        }
    }
}
