using System;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Hit points for anything the beak can damage. The owner decides when hits are blocked.</summary>
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        public int maxHits = 3;
        public string displayNameKey = "HUD_SEAL";
        public int Current { get; private set; }
        public bool IsDefeated => Current <= 0;
        public float Normalized => maxHits > 0 ? (float)Current / maxHits : 0f;

        /// <summary>Return false to block a hit (e.g. while the seal is winding up).</summary>
        public Func<bool> canBeHit;

        public event Action<int, int> HealthChanged;
        public event Action<Vector3> Hit;
        public event Action Blocked;
        public event Action Defeated;

        void Awake() { Current = maxHits; }

        public void ResetHealth(int hits)
        {
            maxHits = hits;
            Current = hits;
            HealthChanged?.Invoke(Current, maxHits);
        }

        public bool TakeHit(int amount, Vector3 from)
        {
            if (IsDefeated) return false;
            if (canBeHit != null && !canBeHit()) { Blocked?.Invoke(); return false; }
            Current = Mathf.Max(0, Current - amount);
            HealthChanged?.Invoke(Current, maxHits);
            Hit?.Invoke(from);
            if (Current == 0) Defeated?.Invoke();
            return true;
        }

        /// <summary>Checkpoint restore: mark as already defeated without events.</summary>
        public void ForceDefeatedSilently() { Current = 0; }
    }
}
