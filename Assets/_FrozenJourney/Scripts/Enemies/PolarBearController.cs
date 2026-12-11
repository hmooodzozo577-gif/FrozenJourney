using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Polar bear presentation: animation states, heavy footsteps, roars and camera tremor. Movement along the
    /// route is driven by <see cref="ChaseManager"/> (a reliable scripted chase, not free roaming).
    /// </summary>
    public class PolarBearController : MonoBehaviour
    {
        public enum State { Hidden, Emerge, Roar, Run, Capture, GiveUp }
        public Animator animator;
        public float stepInterval = 0.34f;
        public State Current { get; private set; } = State.Hidden;

        static readonly int AnimState = Animator.StringToHash("State");
        float _stepTimer;
        AudioSource _breath;

        public void SetState(State s)
        {
            Current = s;
            if (animator != null) animator.SetInteger(AnimState, (int)s);
            switch (s)
            {
                case State.Emerge:
                    AudioManager.PlayAt("SFX_Bear_Emerge", transform.position);
                    VFXManager.Play("VFX_TreeSnowDump", transform.position + Vector3.up * 2f, Quaternion.identity, 1.4f);
                    break;
                case State.Roar:
                    AudioManager.Play("SFX_Bear_Roar");
                    CameraController.Shake(1.2f);
                    break;
                case State.Run:
                    if (_breath == null) _breath = AudioManager.PlayLoop("SFX_Bear_Breath", transform, 0.8f);
                    break;
                case State.Capture:
                    AudioManager.Play("SFX_Bear_Roar", 1f);
                    break;
                case State.GiveUp:
                    AudioManager.PlayAt("SFX_Bear_RoarFar", transform.position);
                    if (_breath != null) { AudioManager.StopLoop(_breath); _breath = null; }
                    break;
            }
        }

        void Update()
        {
            if (Current != State.Run && Current != State.Emerge) return;
            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = Current == State.Run ? stepInterval : stepInterval * 1.6f;
                AudioManager.PlayAt("SFX_Bear_Step", transform.position);
                VFXManager.Play("VFX_BearStep", transform.position + transform.forward * 0.8f, Quaternion.identity, 1.2f);
                var p = PenguinController.Instance;
                if (p != null)
                {
                    float d = Vector3.Distance(p.transform.position, transform.position);
                    CameraController.Shake(Mathf.Clamp01(1f - d / 22f) * 0.35f);
                }
            }
        }

        void OnDisable()
        {
            if (_breath != null) { AudioManager.StopLoop(_breath); _breath = null; }
        }
    }
}
