using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Sound, particles and camera feedback for player events (steps, jumps, slides, damage).</summary>
    public class PlayerFeedback : MonoBehaviour
    {
        [Tooltip("Particle system parented to the penguin, emitting while sliding.")]
        public ParticleSystem slideTrail;
        public FootprintSystem footprints;

        PenguinController _ctrl;
        PlayerHealth _health;
        SlideEnergySystem _energy;
        AudioSource _slideLoop;
        bool _lowEnergyWarned;

        void Awake()
        {
            _ctrl = GetComponent<PenguinController>();
            _health = GetComponent<PlayerHealth>();
            _energy = GetComponent<SlideEnergySystem>();
            if (slideTrail != null) { var em = slideTrail.emission; em.enabled = false; }
        }

        void OnEnable()
        {
            _ctrl.Footstep += OnStep;
            _ctrl.Jumped += OnJump;
            _ctrl.Landed += OnLand;
            _ctrl.SlideStarted += OnSlideStart;
            _ctrl.SlideEnded += OnSlideEnd;
            _health.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            _ctrl.Footstep -= OnStep;
            _ctrl.Jumped -= OnJump;
            _ctrl.Landed -= OnLand;
            _ctrl.SlideStarted -= OnSlideStart;
            _ctrl.SlideEnded -= OnSlideEnd;
            _health.Damaged -= OnDamaged;
            if (_slideLoop != null) AudioManager.StopLoop(_slideLoop);
        }

        bool OnIce()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 0.6f, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.gameObject.layer == LayerMask.NameToLayer(FJLayers.Ice);
            return false;
        }

        void OnStep(bool left)
        {
            bool ice = OnIce();
            AudioManager.Play(ice ? "SFX_Penguin_Step_Ice" : (_ctrl.Speed > 3f ? "SFX_Penguin_Run_Snow" : "SFX_Penguin_Step_Snow"), 0.55f);
            if (!ice)
            {
                Vector3 side = transform.right * (left ? -0.07f : 0.07f);
                if (footprints != null) footprints.Place(transform.position + side, transform.rotation, left);
                if (_ctrl.Speed > 2.5f) VFXManager.Play("VFX_SnowStep", transform.position + side + Vector3.up * 0.05f, Quaternion.identity, 0.7f);
            }
        }

        void OnJump()
        {
            AudioManager.Play("SFX_Penguin_Jump", 0.8f);
            VFXManager.Play("VFX_JumpPuff", transform.position + Vector3.up * 0.05f);
        }

        void OnLand(float airTime)
        {
            AudioManager.Play(OnIce() ? "SFX_Penguin_Step_Ice" : "SFX_Penguin_Land", Mathf.Clamp(airTime * 1.5f, 0.4f, 1f));
            VFXManager.Play("VFX_LandPuff", transform.position + Vector3.up * 0.05f, Quaternion.identity, Mathf.Clamp(airTime * 1.6f, 0.6f, 1.3f));
        }

        void OnSlideStart()
        {
            AudioManager.Play("SFX_Penguin_SlideStart", 0.8f);
            if (_slideLoop == null) _slideLoop = AudioManager.PlayLoop("SFX_Penguin_SlideLoop", null, 0.7f);
            if (slideTrail != null) { var em = slideTrail.emission; em.enabled = true; if (!slideTrail.isPlaying) slideTrail.Play(); }
        }

        void OnSlideEnd()
        {
            if (_slideLoop != null) { AudioManager.StopLoop(_slideLoop); _slideLoop = null; }
            AudioManager.Play("SFX_Penguin_SlideEnd", 0.6f);
            if (slideTrail != null) { var em = slideTrail.emission; em.enabled = false; }
        }

        void OnDamaged(float amount, Vector3 from)
        {
            if (amount <= 0f) return;
            AudioManager.Play("SFX_Penguin_Hurt");
            VFXManager.Play("VFX_HitImpact", transform.position + Vector3.up * 0.35f);
            CameraController.Shake(0.6f);
        }

        void Update()
        {
            if (_energy == null) return;
            if (_energy.Normalized < 0.15f && _ctrl.IsSliding && !_lowEnergyWarned)
            {
                _lowEnergyWarned = true;
                AudioManager.Play("SFX_UI_LowEnergy", 0.6f);
                HUDController.Instance?.ShowWarning("WARN_LOW_ENERGY", 1.4f, false);
            }
            if (_energy.Normalized > 0.4f) _lowEnergyWarned = false;
        }
    }
}
