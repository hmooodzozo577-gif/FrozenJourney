using System;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Player health (0..max). No natural regeneration and no healing from fish: the only way health goes up
    /// is restoring the exact value saved at a checkpoint. One second of invulnerability after a hit.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        public GameBalance balance;
        public float Max { get; private set; } = 100f;
        public float Current { get; private set; } = 100f;
        public bool IsDead { get; private set; }
        public bool IsInvulnerable => Time.time < _invulnerableUntil;
        public FailCause DeathCause { get; private set; }
        public float Normalized => Max > 0f ? Current / Max : 0f;

        /// <summary>(current, max)</summary>
        public event Action<float, float> HealthChanged;
        /// <summary>(amount, source position)</summary>
        public event Action<float, Vector3> Damaged;
        public event Action<FailCause> Died;

        float _invulnerableUntil;
        float _invulnSeconds = 1f;

        void Awake()
        {
            var b = balance != null ? balance : GameBalance.Get();
            Max = b.maxHealth;
            _invulnSeconds = b.invulnerabilitySeconds;
            Current = Max;
        }

        /// <summary>Applies damage. Returns true if it was applied.</summary>
        public bool TakeDamage(float amount, FailCause cause, Vector3 source, bool ignoreInvulnerability = false)
        {
            if (IsDead || amount <= 0f) return false;
            if (!ignoreInvulnerability && IsInvulnerable) return false;
            if (QA.QACommandLine.GodMode) amount = 0f;
            Current = Mathf.Clamp(Current - amount, 0f, Max);
            _invulnerableUntil = Time.time + _invulnSeconds;
            HealthChanged?.Invoke(Current, Max);
            Damaged?.Invoke(amount, source);
            if (Current <= 0f) Die(cause);
            return true;
        }

        /// <summary>Immediate defeat (bear capture, chase stumble, snowball) regardless of health.</summary>
        public void Kill(FailCause cause)
        {
            if (IsDead) return;
            if (QA.QACommandLine.GodMode) return;
            Die(cause);
        }

        void Die(FailCause cause)
        {
            IsDead = true;
            DeathCause = cause;
            Died?.Invoke(cause);
        }

        /// <summary>Checkpoint restore only. Never above max.</summary>
        public void SetHealth(float value)
        {
            Current = Mathf.Clamp(value, 1f, Max);
            HealthChanged?.Invoke(Current, Max);
        }
    }
}
