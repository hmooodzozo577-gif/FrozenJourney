using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace FrozenJourney
{
    /// <summary>
    /// Central sound player: pooled one-shots (2D and 3D), managed loops, category volumes from settings,
    /// optional Audio Mixer routing. Unknown ids are skipped with a single warning (no null-clip errors).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public AudioLibrary Library { get; private set; }

        const int PoolSize = 28;
        readonly List<AudioSource> _pool = new List<AudioSource>();
        readonly List<(AudioSource src, AudioEntry entry, float baseVol)> _loops = new List<(AudioSource, AudioEntry, float)>();
        readonly HashSet<string> _warned = new HashSet<string>();
        readonly Dictionary<AudioCategory, AudioMixerGroup> _groups = new Dictionary<AudioCategory, AudioMixerGroup>();
        int _next;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Library = Resources.Load<AudioLibrary>("FJ_AudioLibrary");
            if (Library == null) Library = ScriptableObject.CreateInstance<AudioLibrary>();
            ResolveMixerGroups();
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("SFX_" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _pool.Add(src);
            }
            SettingsManager.OnAudioChanged += ApplyVolumes;
            ApplyVolumes();
        }

        void OnDestroy()
        {
            if (Instance == this) SettingsManager.OnAudioChanged -= ApplyVolumes;
        }

        void ResolveMixerGroups()
        {
            if (Library.mixer == null) return;
            void Map(AudioCategory c, string name)
            {
                var g = Library.mixer.FindMatchingGroups(name);
                if (g != null && g.Length > 0) _groups[c] = g[0];
            }
            Map(AudioCategory.SFX, "SFX");
            Map(AudioCategory.UI, "UI");
            Map(AudioCategory.Ambience, "Ambience");
            Map(AudioCategory.Music, "Music");
            Map(AudioCategory.Narration, "Narration");
        }

        public AudioMixerGroup GroupFor(AudioCategory c) => _groups.TryGetValue(c, out var g) ? g : null;

        public static float CategoryVolume(AudioCategory c)
        {
            var s = SettingsManager.Current;
            switch (c)
            {
                case AudioCategory.Music: return s.music;
                case AudioCategory.Narration: return s.narration;
                default: return s.sfx;
            }
        }

        void ApplyVolumes()
        {
            AudioListener.volume = SettingsManager.Current.master;
            foreach (var l in _loops)
                if (l.src != null) l.src.volume = l.baseVol * CategoryVolume(l.entry.category);
        }

        AudioEntry Resolve(string id)
        {
            var e = Library.Find(id);
            if (e == null || e.clips == null || e.clips.Length == 0)
            {
                if (_warned.Add(id)) Debug.LogWarning("[FJ] Sound not available (silent fallback): " + id);
                return null;
            }
            return e;
        }

        public static bool Has(string id)
        {
            if (Instance == null) return false;
            var e = Instance.Library.Find(id);
            return e != null && e.clips != null && e.clips.Length > 0;
        }

        AudioSource NextSource()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                var s = _pool[(_next + i) % _pool.Count];
                if (!s.isPlaying) { _next = (_next + i + 1) % _pool.Count; return s; }
            }
            var src = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            return src;
        }

        /// <summary>Plays a 2D one-shot (UI, player, music stingers).</summary>
        public static void Play(string id, float volumeScale = 1f) => Instance?.PlayInternal(id, null, volumeScale);

        /// <summary>Plays a one-shot at a world position (3D if the entry is spatial).</summary>
        public static void PlayAt(string id, Vector3 position, float volumeScale = 1f) => Instance?.PlayInternal(id, position, volumeScale);

        void PlayInternal(string id, Vector3? pos, float volumeScale)
        {
            var e = Resolve(id);
            if (e == null) return;
            var src = NextSource();
            src.clip = e.clips[Random.Range(0, e.clips.Length)];
            src.pitch = Random.Range(e.pitch.x, e.pitch.y);
            src.volume = e.volume * volumeScale * CategoryVolume(e.category);
            src.loop = false;
            src.outputAudioMixerGroup = GroupFor(e.category);
            src.ignoreListenerPause = e.category == AudioCategory.UI;
            if (pos.HasValue && e.spatial)
            {
                src.transform.position = pos.Value;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 2f;
                src.maxDistance = e.maxDistance;
                src.dopplerLevel = 0f;
            }
            else
            {
                src.transform.localPosition = Vector3.zero;
                src.spatialBlend = 0f;
            }
            src.Play();
        }

        /// <summary>Starts a loop. Attach to a transform for 3D loops. Returns the source to stop later.</summary>
        public static AudioSource PlayLoop(string id, Transform follow = null, float volumeScale = 1f)
        {
            if (Instance == null) return null;
            var e = Instance.Resolve(id);
            if (e == null) return null;
            var go = new GameObject("Loop_" + id);
            if (follow != null) go.transform.SetParent(follow, false);
            else go.transform.SetParent(Instance.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = e.clips[0];
            src.loop = true;
            float baseVol = e.volume * volumeScale;
            src.volume = baseVol * CategoryVolume(e.category);
            src.outputAudioMixerGroup = Instance.GroupFor(e.category);
            src.spatialBlend = (follow != null && e.spatial) ? 1f : 0f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 2f;
            src.maxDistance = e.maxDistance;
            src.dopplerLevel = 0f;
            src.Play();
            Instance._loops.Add((src, e, baseVol));
            return src;
        }

        public static void SetLoopVolume(AudioSource src, float volumeScale)
        {
            if (Instance == null || src == null) return;
            for (int i = 0; i < Instance._loops.Count; i++)
            {
                var l = Instance._loops[i];
                if (l.src != src) continue;
                float baseVol = l.entry.volume * volumeScale;
                Instance._loops[i] = (src, l.entry, baseVol);
                src.volume = baseVol * CategoryVolume(l.entry.category);
            }
        }

        public static void StopLoop(AudioSource src)
        {
            if (src == null) return;
            if (Instance != null) Instance._loops.RemoveAll(l => l.src == src || l.src == null);
            Destroy(src.gameObject);
        }

        /// <summary>Pauses world sounds (not UI) while the game is paused.</summary>
        public static void SetWorldPaused(bool paused)
        {
            if (Instance == null) return;
            foreach (var s in Instance._pool) if (s.isPlaying || paused == false) { if (paused) s.Pause(); else s.UnPause(); }
            foreach (var l in Instance._loops) if (l.src != null) { if (paused) l.src.Pause(); else l.src.UnPause(); }
        }

        void LateUpdate()
        {
            for (int i = _loops.Count - 1; i >= 0; i--) if (_loops[i].src == null) _loops.RemoveAt(i);
        }
    }
}
