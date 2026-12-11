using System.Collections;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Scripted seal blocker: Idle → Detect → Alert → Approach → Windup (telegraph) → Attack (lunge) → Recover,
    /// with Hurt reactions and a non-graphic Defeated state (it retreats). Hits are blocked during the
    /// wind-up and lunge. After a lunge the seal is dazed (Recover): it glows cyan with stars over its head and
    /// every peck lands, so "dodge, then peck" is the reliable way to win. Each lunge can damage the player once.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class SealController : MonoBehaviour
    {
        public enum State { Idle, Detect, Alert, Approach, Windup, Attack, Recover, Hurt, Defeated }

        public string encounterId = "Seal1";
        public Animator animator;
        public Renderer[] flashRenderers;
        public Collider bodyCollider;
        public ProgressionGate gate;
        public GameObject worldHealthBar;
        [Tooltip("Hidden ice hole the seal dives into when it gives up.")]
        public Transform escapeHole;

        [Header("Behaviour")]
        public float engageRange = 2.6f;
        public float lungeDistance = 2.2f;
        public float lungeSeconds = 0.32f;
        public float moveSpeed = 1.7f;
        [Tooltip("How far the seal may move from its spot. Must cover the arena up to the gate (8 m ahead), because the penguin cannot walk backward.")]
        public float leash = 11f;
        [Tooltip("Dazed time after a lunge; every peck lands during it.")]
        public float recoverSeconds = 1.8f;
        public float hurtSeconds = 0.4f;
        public float mouthOffset = 1.3f;

        public State Current { get; private set; } = State.Idle;
        public float StateTime => Time.time - _stateStart;
        public bool IsEngaged => Current != State.Idle && Current != State.Defeated;
        public EnemyHealth Health => _hp;

        EnemyHealth _hp;
        GameBalance _b;
        Vector3 _home;
        float _stateStart, _nextAttack;
        bool _hitDone;
        Vector3 _lungeDir;
        MaterialPropertyBlock _mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int AnimState = Animator.StringToHash("State");
        static readonly int AnimHurt = Animator.StringToHash("Hurt");
        Color _ember = new Color(0.89f, 0.38f, 0.25f);
        Color _dazed = new Color(0.35f, 0.85f, 1f);
        float _nextStars;
        bool _blockHintShown;

        void Awake()
        {
            _b = GameBalance.Get();
            _hp = GetComponent<EnemyHealth>();
            _hp.ResetHealth(_b.sealHealth);
            _hp.canBeHit = () => Current != State.Windup && Current != State.Attack && Current != State.Defeated;
            _hp.Hit += OnHit;
            _hp.Blocked += OnBlocked;
            _hp.Defeated += OnDefeated;
            _home = transform.position;
            _mpb = new MaterialPropertyBlock();
            if (worldHealthBar != null) worldHealthBar.SetActive(false);
        }

        void Enter(State s)
        {
            if (QA.QACommandLine.Active && s != Current) Debug.Log($"[FJ] {name}: {Current} -> {s} (player {FlatDistanceToPlayer():0.0} m)");
            Current = s;
            _stateStart = Time.time;
            if (animator != null) animator.SetInteger(AnimState, (int)s);
        }

        PenguinController Player => PenguinController.Instance;

        float FlatDistanceToPlayer()
        {
            if (Player == null) return 999f;
            Vector3 d = Player.transform.position - transform.position; d.y = 0f;
            return d.magnitude;
        }

        void FacePlayer(float degreesPerSecond)
        {
            if (Player == null) return;
            Vector3 d = Player.transform.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degreesPerSecond * Time.deltaTime);
        }

        void Update()
        {
            if (Current == State.Defeated || Player == null) return;
            if (!GameStateManager.IsPlaying) { SetFlash(0f); return; }
            float dist = FlatDistanceToPlayer();
            var playerHealth = Player.GetComponent<PlayerHealth>();
            if (playerHealth != null && playerHealth.IsDead) { Enter(State.Idle); SetFlash(0f); return; }

            switch (Current)
            {
                case State.Idle:
                    if (dist < _b.sealDetectRange) Enter(State.Detect);
                    break;
                case State.Detect:
                    FacePlayer(120f);
                    if (StateTime > 0.4f) BeginAlert();
                    break;
                case State.Alert:
                    FacePlayer(180f);
                    if (StateTime > 0.9f) Enter(State.Approach);
                    break;
                case State.Approach:
                    FacePlayer(220f);
                    if (dist > engageRange)
                    {
                        Vector3 step = transform.forward * moveSpeed * Time.deltaTime;
                        Vector3 next = transform.position + step;
                        Vector3 fromHome = next - _home; fromHome.y = 0f;
                        // At the leash edge the seal slides along it instead of freezing in place.
                        if (fromHome.magnitude > leash) next = new Vector3(_home.x, next.y, _home.z) + fromHome.normalized * leash;
                        transform.position = Ground(next);
                    }
                    if (dist <= engageRange + 0.4f && Time.time >= _nextAttack) BeginWindup();
                    break;
                case State.Windup:
                    if (StateTime < _b.sealWindupSeconds * 0.4f) FacePlayer(260f);   // aim locks early so a sidestep works
                    SetFlash(Mathf.Clamp01(StateTime / _b.sealWindupSeconds));
                    if (StateTime >= _b.sealWindupSeconds) BeginAttack();
                    break;
                case State.Attack:
                    UpdateLunge();
                    break;
                case State.Recover:
                    // Dazed: a slow cyan pulse and stars over the head show the opening.
                    SetFlash(0.35f + 0.25f * Mathf.Sin(StateTime * 12f), _dazed);
                    if (Time.time >= _nextStars)
                    {
                        _nextStars = Time.time + 0.4f;
                        VFXManager.Play("VFX_DazedStars", transform.position + transform.forward * 0.9f + Vector3.up * 0.95f);
                    }
                    if (StateTime > recoverSeconds) { SetFlash(0f); Enter(State.Approach); }
                    break;
                case State.Hurt:
                    if (StateTime < 0.25f && Player != null)
                    {
                        Vector3 away = transform.position - Player.transform.position; away.y = 0f;
                        Vector3 next = transform.position + away.normalized * 2.5f * Time.deltaTime;
                        Vector3 fromHome = next - _home; fromHome.y = 0f;
                        if (fromHome.magnitude < leash) transform.position = Ground(next);
                    }
                    if (StateTime > hurtSeconds)
                    {
                        // Counter-attack quickly if the penguin stays close: step aside after a hit.
                        _nextAttack = Mathf.Min(_nextAttack, Time.time + 0.2f);
                        Enter(State.Approach);
                    }
                    break;
            }
        }

        Vector3 Ground(Vector3 p)
        {
            return FJPhysics.SnapToGround(p, 3f);
        }

        void BeginAlert()
        {
            Enter(State.Alert);
            AudioManager.PlayAt("SFX_Seal_Growl", transform.position);
            MusicController.Play("MUS_Seal", 1.2f);
            HUDController.Instance?.ShowEnemy(_hp);
            if (worldHealthBar != null) worldHealthBar.SetActive(true);
            CameraController.Instance?.SetCombatTarget(transform);
        }

        void BeginWindup()
        {
            Enter(State.Windup);
            AudioManager.PlayAt("SFX_Seal_Telegraph", transform.position);
        }

        void BeginAttack()
        {
            Enter(State.Attack);
            _hitDone = false;
            _lungeDir = transform.forward;
            AudioManager.PlayAt("SFX_Seal_Attack", transform.position);
        }

        void UpdateLunge()
        {
            float t = StateTime / lungeSeconds;
            if (t <= 1f)
            {
                Vector3 next = transform.position + _lungeDir * (lungeDistance / lungeSeconds) * Time.deltaTime;
                Vector3 fromHome = next - _home; fromHome.y = 0f;
                if (fromHome.magnitude < leash + 1.5f) transform.position = Ground(next);
                if (!_hitDone && t > 0.25f) CheckLungeHit();
            }
            else
            {
                SetFlash(0f);
                _nextAttack = Time.time + _b.sealAttackCooldown;
                VFXManager.Play("VFX_LandPuff", transform.position + _lungeDir * mouthOffset, Quaternion.identity, 1.4f);
                Enter(State.Recover);
                _nextStars = 0f;
                HUDController.Instance?.ShowToast("HUD_SEAL_OPEN", 1.2f);
            }
        }

        void CheckLungeHit()
        {
            if (Player == null) return;
            Vector3 mouth = transform.position + _lungeDir * mouthOffset + Vector3.up * 0.35f;
            Vector3 playerCenter = Player.transform.position + Vector3.up * 0.3f;
            if ((playerCenter - mouth).magnitude < 1.05f)
            {
                _hitDone = true;
                var ph = Player.GetComponent<PlayerHealth>();
                if (ph != null && ph.TakeDamage(_b.sealAttackDamage, FailCause.Health, transform.position))
                {
                    Player.Knockback(_lungeDir * 6f, 4f);
                    VFXManager.Play("VFX_HitImpact", playerCenter);
                }
            }
        }

        void OnHit(Vector3 from)
        {
            // While dazed the seal only flinches and stays open, so quick pecks all count.
            if (Current != State.Recover) Enter(State.Hurt);
            if (animator != null) animator.SetTrigger(AnimHurt);
            AudioManager.PlayAt("SFX_Seal_Hurt", transform.position);
            StartCoroutine(HitFlash());
            CameraController.Shake(0.3f);
        }

        void OnBlocked()
        {
            AudioManager.PlayAt("SFX_Seal_Block", transform.position, 0.8f);
            VFXManager.Play("VFX_BlockSpark", transform.position + transform.forward * 1.0f + Vector3.up * 0.5f);
            if (!_blockHintShown)
            {
                _blockHintShown = true;
                HUDController.Instance?.ShowToast("HUD_SEAL_BLOCKED", 2.4f);
            }
        }

        IEnumerator HitFlash()
        {
            SetFlash(1f, Color.white);
            yield return new WaitForSeconds(0.08f);
            if (Current != State.Recover) SetFlash(0f);
        }

        void SetFlash(float amount, Color? color = null)
        {
            if (flashRenderers == null) return;
            Color c = (color ?? _ember) * (amount * 1.6f);
            foreach (var r in flashRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionId, c);
                r.SetPropertyBlock(_mpb);
            }
        }

        void OnDefeated()
        {
            Enter(State.Defeated);
            SetFlash(0f);
            AudioManager.PlayAt("SFX_Seal_Defeat", transform.position);
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (worldHealthBar != null) worldHealthBar.SetActive(false);
            HUDController.Instance?.HideEnemy(1.2f);
            CameraController.Instance?.ClearCombatTarget();
            CameraController.Instance?.LookAtTemporarily(transform, 3.6f);   // keep the seal's exit in view
            if (gate != null) gate.Open();
            ProgressionManager.Instance?.Complete(encounterId);
            MusicController.Play("MUS_Exploration", 2.5f);
            StartCoroutine(Retreat());
        }

        IEnumerator Retreat()
        {
            // Non-graphic defeat: the seal is dazed for a moment, an ice hole cracks open beside it,
            // it belly-slides to the hole and dives in with a splash, and the hole freezes over.
            Quaternion rot0 = transform.rotation;
            float t = 0f, nextStars = 0f;
            while (t < 1.0f)
            {
                t += Time.deltaTime;
                transform.rotation = rot0 * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 13f) * 7f * (1f - t));
                SetFlash(0.3f * (1f - t), _dazed);
                if (t >= nextStars) { nextStars = t + 0.35f; VFXManager.Play("VFX_DazedStars", transform.position + transform.forward * 0.9f + Vector3.up * 0.95f); }
                yield return null;
            }
            SetFlash(0f);
            transform.rotation = rot0;

            // Hole ahead of the seal (further along the path, in front of the camera) and to the side away
            // from the penguin, so the player sees the exit instead of it happening behind the camera.
            var route = RoutePath.Instance;
            float sSeal = route != null ? route.GetDistanceAlong(transform.position) : 0f;
            Vector3 side = route != null ? route.GetRightAt(sSeal) : transform.right;
            Vector3 ahead = route != null ? route.GetTangentAt(sSeal) : transform.forward;
            if (Player != null && Vector3.Dot(Player.transform.position - transform.position, side) > 0f) side = -side;
            Vector3 holePos = Ground(transform.position + ahead * 3.2f + side * 2.6f);
            Transform hole = escapeHole;
            if (hole != null)
            {
                hole.SetParent(transform.parent, true);
                hole.position = holePos + Vector3.up * 0.03f;
                hole.rotation = Quaternion.LookRotation(side);
                hole.gameObject.SetActive(true);
                hole.localScale = Vector3.one * 0.01f;
                VFXManager.Play("VFX_IceCrack", holePos, Quaternion.identity, 1.3f);
                AudioManager.PlayAt("SFX_Ice_Crack", holePos);
            }
            for (t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                if (hole != null) hole.localScale = Vector3.one * Mathf.SmoothStep(0.01f, 1f, t / 0.35f);
                Vector3 to = holePos - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 10f);
                yield return null;
            }
            if (hole != null) hole.localScale = Vector3.one;

            // Belly-slide to the hole.
            float speed = 0f, nextPuff = 0f;
            for (t = 0f; t < 2f; t += Time.deltaTime)
            {
                Vector3 to = holePos - transform.position; to.y = 0f;
                if (to.magnitude < 0.25f) break;
                speed = Mathf.MoveTowards(speed, 6f, 14f * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 12f);
                transform.position = Ground(transform.position + to.normalized * Mathf.Min(to.magnitude, speed * Time.deltaTime));
                if (t >= nextPuff) { nextPuff = t + 0.12f; VFXManager.Play("VFX_SnowStep", transform.position, Quaternion.identity, 1.6f); }
                yield return null;
            }

            // Dive: nose down and sink through the hole.
            AudioManager.PlayAt("SFX_Splash", holePos);
            VFXManager.Play("VFX_Splash", holePos, Quaternion.identity, 1.3f);
            Vector3 start = transform.position;
            Quaternion dive = transform.rotation * Quaternion.Euler(55f, 0f, 0f);
            for (t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                float k = t / 0.45f;
                transform.position = Vector3.Lerp(start, holePos + Vector3.down * 1.6f, k * k);
                transform.rotation = Quaternion.Slerp(transform.rotation, dive, Time.deltaTime * 10f);
                yield return null;
            }
            foreach (var r in GetComponentsInChildren<Renderer>()) if (hole == null || !r.transform.IsChildOf(hole)) r.enabled = false;
            yield return new WaitForSeconds(0.5f);

            // The hole freezes over.
            if (hole != null)
            {
                for (t = 0f; t < 0.7f; t += Time.deltaTime)
                {
                    hole.localScale = Vector3.one * Mathf.Lerp(1f, 0.01f, Mathf.SmoothStep(0f, 1f, t / 0.7f));
                    yield return null;
                }
                hole.gameObject.SetActive(false);
            }
            gameObject.SetActive(false);
        }

        /// <summary>Checkpoint restore: the encounter was already completed.</summary>
        public void ForceDefeated()
        {
            _hp.ForceDefeatedSilently();
            Current = State.Defeated;
            if (gate != null) gate.Open(true);
            gameObject.SetActive(false);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + transform.forward * mouthOffset, 1.05f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Application.isPlaying ? _home : transform.position, leash);
        }
    }
}
