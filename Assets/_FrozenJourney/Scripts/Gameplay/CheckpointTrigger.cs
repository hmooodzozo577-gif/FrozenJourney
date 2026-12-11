using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Checkpoint marker volume. Saves once when the penguin walks through it.</summary>
    [RequireComponent(typeof(Collider))]
    public class CheckpointTrigger : MonoBehaviour
    {
        public string checkpointId = "CP_BeforeBear";
        public Transform spawn;
        public ParticleSystem activatedFx;
        public Light beacon;
        bool _used;

        public void MarkUsed()
        {
            _used = true;
            if (beacon != null) beacon.color = new Color(0.95f, 0.78f, 0.5f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (_used || other.GetComponentInParent<PenguinController>() == null) return;
            MarkUsed();
            CheckpointManager.Instance?.Save(checkpointId, spawn);
            if (activatedFx != null) activatedFx.Play();
            VFXManager.Play("VFX_FishCollect", transform.position + Vector3.up, Quaternion.identity, 2f);
        }
    }
}
