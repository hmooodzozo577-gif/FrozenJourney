using System;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Third-person penguin controller (CharacterController). Movement is relative to the route direction:
    /// W moves forward along the route, S walks back more slowly, A/D sideways. The penguin turns to face where
    /// it walks, except while pecking (the beak keeps its aim). Supports jump (coyote time + buffer), belly slide
    /// (forward only, uses Slide Energy) and the beak attack with aim assist.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PenguinController : MonoBehaviour
    {
        public static PenguinController Instance { get; private set; }

        [Tooltip("Optional override; otherwise Resources/FJ_GameBalance is used.")]
        public GameBalance balance;

        public IPlayerInput InputSource { get; set; } = new KeyboardPlayerInput();
        public bool ControlsEnabled { get; set; } = true;

        public Vector3 HorizontalVelocity { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsSliding { get; private set; }
        public float Speed => HorizontalVelocity.magnitude;
        public float TurnRate { get; private set; }
        public Vector3 RouteForward { get; private set; } = Vector3.forward;
        public bool HasControl => ControlsEnabled && GameStateManager.IsPlaying && (_health == null || !_health.IsDead);

        public event Action Jumped;
        public event Action<float> Landed;
        public event Action SlideStarted;
        public event Action SlideEnded;
        public event Action<bool> Footstep;

        public CharacterController Controller { get; private set; }
        SlideEnergySystem _energy;
        PlayerHealth _health;
        BeakAttack _beak;
        GameBalance _b;

        float _coyote, _jumpBuffer, _airTime, _stepDist, _lastYaw;
        bool _leftFoot, _wasGrounded = true;
        const float StandHeight = 0.6f, SlideHeight = 0.32f;

        void Awake()
        {
            Instance = this;
            Controller = GetComponent<CharacterController>();
            _energy = GetComponent<SlideEnergySystem>();
            _health = GetComponent<PlayerHealth>();
            _beak = GetComponent<BeakAttack>();
            _b = balance != null ? balance : GameBalance.Get();
            _lastYaw = transform.eulerAngles.y;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool control = HasControl;
            var input = InputSource;
            Vector2 move = control ? input.Move : Vector2.zero;
            bool jump = control && input.JumpPressed;
            bool slideHeld = control && input.SlideHeld;
            bool attack = control && input.AttackPressed;

            // Route frame
            if (RoutePath.Instance != null) RouteForward = RoutePath.Instance.GetTangentAtPosition(transform.position);
            Vector3 fwd = RouteForward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);

            IsGrounded = Controller.isGrounded;
            if (IsGrounded) { _coyote = 0.12f; } else { _coyote -= dt; }
            if (jump) _jumpBuffer = 0.15f; else _jumpBuffer -= dt;

            // Slide state
            if (!IsSliding && slideHeld && move.y >= 0f && IsGrounded && _energy != null && _energy.CanStartSlide && (_beak == null || !_beak.IsAttacking))
                BeginSlide();
            else if (IsSliding && (!slideHeld || _energy == null || _energy.IsEmpty || !control))
                EndSlide();
            if (_energy != null) _energy.Tick(IsSliding, dt);
            if (IsSliding && _energy != null && _energy.IsEmpty) EndSlide();

            // Horizontal movement
            Vector3 desired;
            float targetSpeed;
            if (IsSliding)
            {
                desired = (fwd + right * move.x * _b.slideSteer).normalized;
                targetSpeed = _b.slideSpeed;
            }
            else
            {
                desired = fwd * move.y + right * move.x;
                if (desired.sqrMagnitude > 1f) desired.Normalize();
                targetSpeed = _b.walkSpeed;
                if (move.y < -0.1f) targetSpeed *= _b.backwardSpeedFactor;
                if (_beak != null && _beak.IsAttacking) targetSpeed *= _b.attackMoveFactor;
            }
            Vector3 target = desired * targetSpeed;
            float rate = target.sqrMagnitude > HorizontalVelocity.sqrMagnitude ? _b.acceleration : _b.deceleration;
            if (!IsGrounded) rate *= _b.airControl;
            HorizontalVelocity = Vector3.MoveTowards(HorizontalVelocity, target, rate * dt);

            // Jump and gravity
            if (_jumpBuffer > 0f && _coyote > 0f)
            {
                _jumpBuffer = 0f; _coyote = 0f;
                if (IsSliding) EndSlide();
                VerticalVelocity = Mathf.Sqrt(2f * _b.gravity * _b.jumpHeight);
                Jumped?.Invoke();
            }
            else if (IsGrounded && VerticalVelocity < 0f) VerticalVelocity = -3f;
            else VerticalVelocity -= _b.gravity * dt;

            Controller.Move((HorizontalVelocity + Vector3.up * VerticalVelocity) * dt);

            // Facing
            Vector3 flat = HorizontalVelocity; flat.y = 0f;
            if (flat.sqrMagnitude > 0.09f && (_beak == null || !_beak.IsAttacking))
            {
                var look = Quaternion.LookRotation(flat.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, _b.turnSpeedDegrees * dt);
            }
            float yaw = transform.eulerAngles.y;
            TurnRate = Mathf.Lerp(TurnRate, Mathf.DeltaAngle(_lastYaw, yaw) / dt, 10f * dt);
            _lastYaw = yaw;

            // Landing
            bool grounded = Controller.isGrounded;
            if (!grounded) _airTime += dt;
            if (grounded && !_wasGrounded && _airTime > 0.12f) Landed?.Invoke(_airTime);
            if (grounded) _airTime = 0f;
            _wasGrounded = grounded;

            // Footsteps (distance based, so they always match speed)
            if (grounded && !IsSliding && Speed > 0.6f)
            {
                _stepDist += Speed * dt;
                if (_stepDist > 0.34f) { _stepDist = 0f; _leftFoot = !_leftFoot; Footstep?.Invoke(_leftFoot); }
            }

            if (attack && _beak != null && !IsSliding) _beak.TryAttack();
        }

        void BeginSlide()
        {
            IsSliding = true;
            Controller.height = SlideHeight;
            Controller.center = new Vector3(0f, SlideHeight * 0.5f, 0f);
            // Burst of speed into the slide
            HorizontalVelocity = RouteForward * Mathf.Max(Speed, _b.walkSpeed + 1.5f);
            SlideStarted?.Invoke();
        }

        void EndSlide()
        {
            if (!IsSliding) return;
            IsSliding = false;
            Controller.height = StandHeight;
            Controller.center = new Vector3(0f, StandHeight * 0.5f, 0f);
            SlideEnded?.Invoke();
        }

        /// <summary>Pushes the penguin (damage reactions).</summary>
        public void Knockback(Vector3 impulse, float upward = 3f)
        {
            impulse.y = 0f;
            HorizontalVelocity += impulse;
            VerticalVelocity = Mathf.Max(VerticalVelocity, upward);
        }

        /// <summary>Stops all motion (death, victory, cinematics).</summary>
        public void Freeze()
        {
            EndSlide();
            HorizontalVelocity = Vector3.zero;
            ControlsEnabled = false;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            EndSlide();
            Controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Controller.enabled = true;
            HorizontalVelocity = Vector3.zero;
            VerticalVelocity = 0f;
            _lastYaw = yaw;
            Physics.SyncTransforms();
        }
    }
}
