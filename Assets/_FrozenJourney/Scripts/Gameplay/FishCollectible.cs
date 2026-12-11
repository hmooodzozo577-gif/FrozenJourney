using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Glowing fish pickup: restores Slide Energy (never health), counts toward the fish total,
    /// cannot be collected twice and disappears after collection. Ids let checkpoints remember it.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FishCollectible : MonoBehaviour
    {
        public string fishId;
        public static readonly List<FishCollectible> All = new List<FishCollectible>();
        public static event Action<FishCollectible> Collected;
        public bool IsCollected { get; private set; }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDestroy() { All.Remove(this); }

        void Reset()
        {
            var c = GetComponent<Collider>();
            c.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (IsCollected) return;
            var energy = other.GetComponentInParent<SlideEnergySystem>();
            if (energy == null) return;
            var health = energy.GetComponent<PlayerHealth>();
            if (health != null && health.IsDead) return;
            Collect(energy);
        }

        public void Collect(SlideEnergySystem energy)
        {
            if (IsCollected) return;
            IsCollected = true;
            energy.Restore(energy.FishRestore);
            GameSession.FishCollected++;
            AudioManager.PlayAt("SFX_Fish_Collect", transform.position);
            VFXManager.Play("VFX_FishCollect", transform.position);
            Collected?.Invoke(this);
            gameObject.SetActive(false);
        }

        /// <summary>Checkpoint restore: already collected earlier in the journey.</summary>
        public void MarkCollectedSilently()
        {
            IsCollected = true;
            gameObject.SetActive(false);
        }

        public static int CountTotal()
        {
            All.RemoveAll(f => f == null);
            return All.Count;
        }
    }
}
