using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrozenJourney
{
    [Serializable]
    public class RegionInfo
    {
        public string id = "R01";
        public string objectiveKey = "OBJ_R01";
        public float startDistance;
        public string music = "MUS_Exploration";
        public float fogDensity = 0.006f;
        public Color sunColor = new Color(1f, 0.96f, 0.9f);
        public float sunIntensity = 1.2f;
    }

    /// <summary>
    /// Tracks which of the six regions the penguin is in (by distance along the route, forward only) and which
    /// required encounters are complete ("Seal1", "Seal2", "Chase", "Avalanche"). Encounters cannot be skipped
    /// (gates) or re-triggered (flags). Also blends fog and sunlight per region.
    /// </summary>
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }
        public RegionInfo[] regions = new RegionInfo[0];
        public Light sun;

        public int CurrentRegion { get; private set; } = -1;
        public RegionInfo Region => CurrentRegion >= 0 && CurrentRegion < regions.Length ? regions[CurrentRegion] : null;
        public event Action<int> RegionEntered;
        public event Action<string> FlagCompleted;

        readonly HashSet<string> _completed = new HashSet<string>();
        float _fogTarget;
        Color _sunTarget;
        float _sunIntensityTarget;
        bool _suppressMusic;

        void Awake()
        {
            Instance = this;
            _fogTarget = RenderSettings.fogDensity;
            if (sun != null) { _sunTarget = sun.color; _sunIntensityTarget = sun.intensity; }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool IsComplete(string flag) => _completed.Contains(flag);
        public IEnumerable<string> CompletedFlags => _completed;

        public void Complete(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !_completed.Add(flag)) return;
            FlagCompleted?.Invoke(flag);
        }

        /// <summary>Checkpoint restore.</summary>
        public void RestoreFlags(IEnumerable<string> flags)
        {
            foreach (var f in flags) _completed.Add(f);
        }

        public void SetRegionSilently(int index)
        {
            _suppressMusic = true;
            EnterRegion(index);
            _suppressMusic = false;
            RenderSettings.fogDensity = _fogTarget;
            if (sun != null) { sun.color = _sunTarget; sun.intensity = _sunIntensityTarget; }
        }

        void Update()
        {
            var tracker = DistanceTracker.Instance;
            if (tracker != null)
            {
                float s = tracker.Travelled;
                int idx = CurrentRegion;
                while (idx + 1 < regions.Length && s >= regions[idx + 1].startDistance) idx++;
                if (idx > CurrentRegion) EnterRegion(idx);
            }
            RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, _fogTarget, 0.004f * Time.deltaTime);
            if (sun != null)
            {
                sun.color = Color.Lerp(sun.color, _sunTarget, Time.deltaTime * 0.4f);
                sun.intensity = Mathf.MoveTowards(sun.intensity, _sunIntensityTarget, Time.deltaTime * 0.3f);
            }
        }

        void EnterRegion(int index)
        {
            if (index <= CurrentRegion || index >= regions.Length) return;
            CurrentRegion = index;
            var r = regions[index];
            _fogTarget = r.fogDensity;
            _sunTarget = r.sunColor;
            _sunIntensityTarget = r.sunIntensity;
            if (!_suppressMusic && !string.IsNullOrEmpty(r.music)) MusicController.Play(r.music, 2.5f);
            HUDController.Instance?.SetObjective(r.objectiveKey, !_suppressMusic);
            RegionEntered?.Invoke(index);
        }
    }
}
