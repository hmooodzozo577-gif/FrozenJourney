using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Anything the beak can hit (seals, the tutorial ice crystals).</summary>
    public interface IDamageable
    {
        /// <summary>Returns true if the hit landed (false if blocked or already defeated).</summary>
        bool TakeHit(int amount, Vector3 from);
    }

    /// <summary>
    /// Beak peck with aim assist: pressing peck turns the penguin toward the nearest seal or ice crystal within
    /// beakAssistRange (in any direction) and steps a little toward it. Then a short wind-up, an active window
    /// where a sphere in front of the beak checks for IDamageable targets (each target once per peck), and a cooldown.
    /// </summary>
    public class BeakAttack : MonoBehaviour
    {
        public GameBalance balance;
        public bool IsAttacking { get; private set; }
        /// <summary>The target the last peck aimed at (null if there was none in range).</summary>
        public EnemyHealth AimTarget { get; private set; }
        public event Action AttackStarted;
        public event Action<Vector3> HitLanded;

        int _damage = 1;
        float _range = 1.3f, _radius = 0.75f, _cooldown = 0.45f, _assist = 2.6f;
        float _nextAllowed;
        CharacterController _cc;
        readonly HashSet<IDamageable> _hitThisSwing = new HashSet<IDamageable>();
        readonly Collider[] _overlap = new Collider[24];

        const float WindupSeconds = 0.1f, ActiveSeconds = 0.16f, RecoverSeconds = 0.12f;
        const float MaxStep = 0.5f, KeepGap = 0.55f;

        void Awake()
        {
            var b = balance != null ? balance : GameBalance.Get();
            _damage = b.beakDamage; _range = b.beakRange; _radius = b.beakRadius; _cooldown = b.beakCooldown; _assist = b.beakAssistRange;
            _cc = GetComponent<CharacterController>();
        }

        public bool TryAttack()
        {
            if (IsAttacking || Time.time < _nextAllowed) return false;
            StartCoroutine(AttackRoutine());
            return true;
        }

        /// <summary>Nearest seal or crystal (not defeated) within the assist range, measured to its collider.</summary>
        public EnemyHealth FindAimTarget(out Vector3 closestPoint)
        {
            closestPoint = Vector3.zero;
            Vector3 origin = transform.position + Vector3.up * 0.35f;
            int n = Physics.OverlapSphereNonAlloc(origin, _assist, _overlap, ~0, QueryTriggerInteraction.Collide);
            EnemyHealth best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var col = _overlap[i];
                if (col == null || col.transform.IsChildOf(transform) || !col.enabled) continue;
                var hp = col.GetComponentInParent<EnemyHealth>();
                if (hp == null || hp.IsDefeated || !hp.isActiveAndEnabled) continue;
                Vector3 p = col.ClosestPoint(origin);
                Vector3 d = p - origin; d.y = 0f;
                float dist = d.magnitude;
                if (dist < bestD) { bestD = dist; best = hp; closestPoint = p; }
            }
            return best;
        }

        IEnumerator AttackRoutine()
        {
            IsAttacking = true;
            _hitThisSwing.Clear();

            // Aim assist: face the nearest target and close part of the gap during the wind-up.
            AimTarget = FindAimTarget(out Vector3 aimPoint);
            Vector3 step = Vector3.zero;
            if (AimTarget != null)
            {
                Vector3 to = aimPoint - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
                    step = to.normalized * Mathf.Clamp(to.magnitude - KeepGap, 0f, MaxStep);
                }
            }

            AttackStarted?.Invoke();
            AudioManager.PlayAt("SFX_Penguin_Peck", transform.position);
            float t = 0f;
            while (t < WindupSeconds)
            {
                float dt = Time.deltaTime;
                t += dt;
                if (step != Vector3.zero && _cc != null && _cc.enabled) _cc.Move(step * (dt / WindupSeconds));
                yield return null;
            }
            float active = ActiveSeconds;
            while (active > 0f)
            {
                Probe();
                active -= Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(RecoverSeconds);
            IsAttacking = false;
            _nextAllowed = Time.time + _cooldown * 0.5f;
        }

        public Vector3 StrikePoint => transform.position + transform.forward * (_range * 0.75f) + Vector3.up * 0.35f;

        void Probe()
        {
            int n = Physics.OverlapSphereNonAlloc(StrikePoint, _radius, _overlap, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var col = _overlap[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;
                var target = col.GetComponentInParent<IDamageable>();
                if (target == null || _hitThisSwing.Contains(target)) continue;
                _hitThisSwing.Add(target);
                if (target.TakeHit(_damage, transform.position))
                {
                    Vector3 p = col.ClosestPoint(StrikePoint);
                    VFXManager.Play("VFX_HitImpact", p);
                    AudioManager.PlayAt("SFX_Peck_Hit", p);
                    HitLanded?.Invoke(p);
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(StrikePoint, _radius);
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.35f, _assist);
        }
    }
}
