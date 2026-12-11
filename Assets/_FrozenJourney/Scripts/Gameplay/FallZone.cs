using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Freezing water under the ice sections. Falling in costs health (25 by default) and returns the penguin
    /// to the last safe ledge, or ends the journey if health reaches zero.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FallZone : MonoBehaviour
    {
        public FailCause cause = FailCause.Ice;
        public Transform fallbackSpawn;
        bool _busy;

        void OnTriggerEnter(Collider other)
        {
            if (_busy) return;
            var ctrl = other.GetComponentInParent<PenguinController>();
            if (ctrl == null) return;
            var health = ctrl.GetComponent<PlayerHealth>();
            if (health == null || health.IsDead) return;
            _busy = true;
            if (RoutePath.Instance != null)
            {
                float fs = RoutePath.Instance.GetDistanceAlong(ctrl.transform.position, out float flat);
                Debug.Log($"[FJ] Fell into the water at s={fs:0.0} lateral={flat:0.0}");
            }
            AudioManager.PlayAt("SFX_Splash", ctrl.transform.position);
            VFXManager.Play("VFX_Splash", ctrl.transform.position);
            health.TakeDamage(GameBalance.Get().iceFallDamage, cause, ctrl.transform.position, true);
            if (health.IsDead) { _busy = false; return; }
            ctrl.ControlsEnabled = false;
            SceneLoader.FlashCover(0.7f, new Color(0.04f, 0.1f, 0.18f, 1f), () =>  // dark "under water" fade, not a white screen
            {
                // The flash runs on the persistent SceneLoader: skip if this scene was unloaded meanwhile.
                if (this == null || ctrl == null) return;
                Respawn(ctrl);
                ctrl.ControlsEnabled = true;
                _busy = false;
            });
        }

        void Respawn(PenguinController ctrl)
        {
            var sp = SafeRespawnPoint.Last;
            Vector3 pos = sp != null ? sp.SpawnPosition : (fallbackSpawn != null ? fallbackSpawn.position : ctrl.transform.position + Vector3.up * 2f);
            float yaw = sp != null ? sp.SpawnYaw : ctrl.transform.eulerAngles.y;
            ctrl.Teleport(pos + Vector3.up * 0.1f, yaw);
            FragileIce.ResetAll();
        }
    }
}
