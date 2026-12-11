using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Feeds the penguin Animator from gameplay state. Parameter names are shared by the placeholder
    /// AnimatorController and any final rig (use an AnimatorOverrideController to swap clips).
    /// </summary>
    public class PenguinAnimationController : MonoBehaviour
    {
        public Animator animator;

        public static readonly int SpeedHash = Animator.StringToHash("Speed");
        public static readonly int TurnHash = Animator.StringToHash("Turn");
        public static readonly int GroundedHash = Animator.StringToHash("Grounded");
        public static readonly int VerticalHash = Animator.StringToHash("VerticalSpeed");
        public static readonly int SlidingHash = Animator.StringToHash("Sliding");
        public static readonly int JumpHash = Animator.StringToHash("Jump");
        public static readonly int AttackHash = Animator.StringToHash("Attack");
        public static readonly int HurtHash = Animator.StringToHash("Hurt");
        public static readonly int DefeatedHash = Animator.StringToHash("Defeated");
        public static readonly int SadSitHash = Animator.StringToHash("SadSit");
        public static readonly int VictoryHash = Animator.StringToHash("Victory");
        public static readonly int ReunionHash = Animator.StringToHash("Reunion");

        PenguinController _ctrl;
        PlayerHealth _health;
        BeakAttack _beak;

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _ctrl = GetComponent<PenguinController>();
            _health = GetComponent<PlayerHealth>();
            _beak = GetComponent<BeakAttack>();
        }

        void OnEnable()
        {
            if (_ctrl != null) _ctrl.Jumped += OnJump;
            if (_beak != null) _beak.AttackStarted += OnAttack;
            if (_health != null) { _health.Damaged += OnDamaged; _health.Died += OnDied; }
        }

        void OnDisable()
        {
            if (_ctrl != null) _ctrl.Jumped -= OnJump;
            if (_beak != null) _beak.AttackStarted -= OnAttack;
            if (_health != null) { _health.Damaged -= OnDamaged; _health.Died -= OnDied; }
        }

        void Update()
        {
            if (animator == null || _ctrl == null) return;
            animator.SetFloat(SpeedHash, _ctrl.Speed, 0.08f, Time.deltaTime);
            animator.SetFloat(TurnHash, Mathf.Clamp(_ctrl.TurnRate / 220f, -1f, 1f), 0.15f, Time.deltaTime);
            animator.SetBool(GroundedHash, _ctrl.IsGrounded);
            animator.SetFloat(VerticalHash, _ctrl.VerticalVelocity);
            animator.SetBool(SlidingHash, _ctrl.IsSliding);
        }

        void OnJump() { if (animator) animator.SetTrigger(JumpHash); }
        void OnAttack() { if (animator) animator.SetTrigger(AttackHash); }
        void OnDamaged(float amount, Vector3 from) { if (animator && amount > 0f) animator.SetTrigger(HurtHash); }
        void OnDied(FailCause cause) { if (animator) animator.SetBool(DefeatedHash, true); }

        public void PlayVictory() { if (animator) animator.SetTrigger(VictoryHash); }
        public void SetReunion(bool on) { if (animator) animator.SetBool(ReunionHash, on); }
    }
}
