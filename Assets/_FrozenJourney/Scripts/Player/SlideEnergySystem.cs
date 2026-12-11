using System;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Belly-slide stamina, fully independent of health. Drains while sliding, regenerates otherwise,
    /// fish restore a fixed amount, and a minimum amount is needed to start a slide.
    /// </summary>
    public class SlideEnergySystem : MonoBehaviour
    {
        public GameBalance balance;
        public float Max { get; private set; } = 100f;
        public float Current { get; private set; } = 100f;
        public float DrainPerSecond { get; private set; } = 20f;
        public float RegenPerSecond { get; private set; } = 10f;
        public float MinToStart { get; private set; } = 10f;
        public float FishRestore { get; private set; } = 25f;

        public bool CanStartSlide => Current >= MinToStart;
        public bool IsEmpty => Current <= 0.0001f;
        public float Normalized => Max > 0f ? Current / Max : 0f;

        public event Action<float, float> EnergyChanged;
        public event Action<float> Restored;

        float _lastBroadcast = -1f;

        void Awake()
        {
            var b = balance != null ? balance : GameBalance.Get();
            Configure(b.maxSlideEnergy, b.slideDrainPerSecond, b.slideRegenPerSecond, b.minEnergyToSlide, b.fishEnergyRestore);
        }

        public void Configure(float max, float drain, float regen, float minToStart, float fishRestore)
        {
            Max = max; DrainPerSecond = drain; RegenPerSecond = regen; MinToStart = minToStart; FishRestore = fishRestore;
            Current = Max;
        }

        /// <summary>Called every frame by the controller.</summary>
        public void Tick(bool sliding, float dt)
        {
            float before = Current;
            if (sliding) Current = Mathf.Max(0f, Current - DrainPerSecond * dt);
            else Current = Mathf.Min(Max, Current + RegenPerSecond * dt);
            if (Mathf.Abs(Current - _lastBroadcast) > 0.05f || (Current != before && (Current <= 0f || Current >= Max)))
            {
                _lastBroadcast = Current;
                EnergyChanged?.Invoke(Current, Max);
            }
        }

        public void Restore(float amount)
        {
            Current = Mathf.Clamp(Current + amount, 0f, Max);
            _lastBroadcast = Current;
            EnergyChanged?.Invoke(Current, Max);
            Restored?.Invoke(amount);
        }

        public void SetEnergy(float value)
        {
            Current = Mathf.Clamp(value, 0f, Max);
            _lastBroadcast = Current;
            EnergyChanged?.Invoke(Current, Max);
        }
    }
}
