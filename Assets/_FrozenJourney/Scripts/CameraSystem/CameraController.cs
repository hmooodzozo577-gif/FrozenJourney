using Cinemachine;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Gameplay camera on top of a Cinemachine virtual camera. A rig target follows the penguin and turns with
    /// the route (not with every sideways step), so the road ahead stays readable. Adds slide speed feedback
    /// (FOV + distance), combat framing that keeps the seal in view, chase tension, a brief look at the bear's
    /// entrance, and impulse-based shake. A Cinemachine Collider keeps the lens out of terrain, rocks and trees.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }

        public CinemachineVirtualCamera vcam;
        public Transform rigTarget;
        public Transform lookTarget;
        public CinemachineImpulseSource impulse;

        [Header("Framing")]
        public Vector3 followOffset = new Vector3(0f, 1.9f, -4.3f);
        public float normalFov = 55f;
        public float slideFov = 63f;
        public float chaseFov = 60f;
        public float slideExtraDistance = 0.9f;
        public float combatExtraDistance = 1.4f;
        public float yawSmoothTime = 0.35f;

        PenguinController _player;
        CinemachineTransposer _transposer;
        CinemachineBasicMultiChannelPerlin _noise;
        Transform _combatTarget, _tempLook, _showcase;
        float _showcaseUntil;
        bool Showcasing => _showcase != null && Time.time < _showcaseUntil;
        float _tempLookUntil;
        bool _chase;
        float _yaw, _yawVel, _fov, _extraDist, _lookBlend;

        void Awake()
        {
            Instance = this;
            if (vcam != null)
            {
                _transposer = vcam.GetCinemachineComponent<CinemachineTransposer>();
                _noise = vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
            }
            _fov = normalFov;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            _player = PenguinController.Instance;
            if (_player != null) _yaw = Quaternion.LookRotation(_player.RouteForward).eulerAngles.y;
            SnapToPlayer();
        }

        public void SnapToPlayer()
        {
            if (_player == null || rigTarget == null) return;
            if (RoutePath.Instance != null) _yaw = Quaternion.LookRotation(RoutePath.Instance.GetTangentAtPosition(_player.transform.position)).eulerAngles.y;
            rigTarget.SetPositionAndRotation(_player.transform.position + Vector3.up * 0.45f, Quaternion.Euler(0f, _yaw, 0f));
            if (lookTarget != null) lookTarget.position = _player.transform.position + Vector3.up * 0.55f;
            if (vcam != null) vcam.PreviousStateIsValid = false;
        }

        void LateUpdate()
        {
            if (_player == null) { _player = PenguinController.Instance; if (_player == null) return; }
            float dt = Time.deltaTime;

            // Route-aligned yaw
            Vector3 fwd = _player.RouteForward;
            float targetYaw = Quaternion.LookRotation(fwd).eulerAngles.y;
            if (Showcasing)
            {
                // Swing round behind the penguin's shoulder to face what it is looking at (the bear's entrance).
                Vector3 to = _showcase.position - _player.transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f) targetYaw = Quaternion.LookRotation(to).eulerAngles.y;
            }
            _yaw = Mathf.SmoothDampAngle(_yaw, targetYaw, ref _yawVel, Showcasing ? 0.3f : yawSmoothTime);
            rigTarget.SetPositionAndRotation(
                Vector3.Lerp(rigTarget.position, _player.transform.position + Vector3.up * 0.45f, 1f - Mathf.Exp(-14f * dt)),
                Quaternion.Euler(0f, _yaw, 0f));

            // Look point: penguin, blended toward the seal in combat or the bear on its entrance.
            Vector3 look = _player.transform.position + Vector3.up * 0.55f + fwd * 1.2f;
            Transform extra = null;
            if (_tempLook != null && Time.time < _tempLookUntil) extra = _tempLook;
            else if (_combatTarget != null && _combatTarget.gameObject.activeInHierarchy) extra = _combatTarget;
            _lookBlend = Mathf.MoveTowards(_lookBlend, extra != null ? 1f : 0f, dt * 2.5f);
            if (extra != null) look = Vector3.Lerp(look, (extra.position + Vector3.up * 0.6f + _player.transform.position) * 0.5f, _lookBlend * (extra == _tempLook ? 0.45f : 0.55f));
            _showBlend = Mathf.MoveTowards(_showBlend, Showcasing ? 1f : 0f, dt * 1.8f);
            if (_showBlend > 0f && _showcase != null)
                look = Vector3.Lerp(look, _showcase.position + Vector3.up * 1.4f, Mathf.SmoothStep(0f, 1f, _showBlend) * 0.9f);
            if (lookTarget != null) lookTarget.position = Vector3.Lerp(lookTarget.position, look, 1f - Mathf.Exp(-8f * dt));

            // Distance and FOV
            float wantFov = Showcasing ? 30f : (_player.IsSliding ? slideFov : (_chase ? chaseFov : normalFov));
            float wantExtra = (_player.IsSliding ? slideExtraDistance : 0f) + (_combatTarget != null ? combatExtraDistance : 0f);
            _fov = Mathf.Lerp(_fov, wantFov, 1f - Mathf.Exp(-4f * dt));
            _extraDist = Mathf.Lerp(_extraDist, wantExtra, 1f - Mathf.Exp(-3f * dt));
            if (vcam != null) vcam.m_Lens.FieldOfView = _fov;
            if (_transposer != null)
            {
                Vector3 o = followOffset;
                o.z -= _extraDist;
                o.y += _extraDist * 0.35f;
                _transposer.m_FollowOffset = o;
            }
            LogVisibility();
            if (_noise != null)
            {
                float want = _chase ? 0.55f : (_player.IsSliding ? 0.25f : 0f);
                _noise.m_AmplitudeGain = Mathf.MoveTowards(_noise.m_AmplitudeGain, want, dt);
            }
        }

        float _nextDiag;
        /// <summary>QA runs only: every 0.5 s, log when the penguin is off screen or hidden from the lens.</summary>
        void LogVisibility()
        {
            if (!QA.QACommandLine.Active || Time.time < _nextDiag || _player == null) return;
            _nextDiag = Time.time + 0.5f;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 body = _player.transform.position + Vector3.up * 0.3f;
            Vector3 vp = cam.WorldToViewportPoint(body);
            bool onScreen = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
            int mask = ~(1 << LayerMask.NameToLayer(FJLayers.Player) | 1 << LayerMask.NameToLayer(FJLayers.Trigger) | 1 << LayerMask.NameToLayer(FJLayers.Blocker));
            bool blocked = Physics.Linecast(cam.transform.position, body, out RaycastHit hit, mask, QueryTriggerInteraction.Ignore);
            if (onScreen && !blocked) return;
            var t = Terrain.activeTerrain;
            float above = t != null ? cam.transform.position.y - (t.SampleHeight(cam.transform.position) + t.transform.position.y) : 0f;
            Debug.Log($"[FJ] CAMDIAG hidden: onScreen={onScreen} vp=({vp.x:0.00},{vp.y:0.00},{vp.z:0.0}) blockedBy={(blocked ? hit.collider.name + "/" + LayerMask.LayerToName(hit.collider.gameObject.layer) : "-")} " +
                      $"cam={cam.transform.position} fwd={cam.transform.forward} camAboveTerrain={above:0.00} penguin={_player.transform.position} sliding={_player.IsSliding} chase={_chase} look={(lookTarget != null ? lookTarget.position.ToString() : "-")}");
        }

        public void SetCombatTarget(Transform t) { _combatTarget = t; }
        public void ClearCombatTarget() { _combatTarget = null; }
        public void SetChaseMode(bool on) { _chase = on; }

        float _showBlend;
        /// <summary>Short reveal shot: the camera swings round and zooms in on t for the given time, then returns.</summary>
        public void Showcase(Transform t, float seconds)
        {
            _showcase = t;
            _showcaseUntil = Time.time + seconds;
        }

        public void LookAtTemporarily(Transform t, float seconds)
        {
            _tempLook = t;
            _tempLookUntil = Time.time + seconds;
        }

        /// <summary>Small camera shake through Cinemachine Impulse (strength ~0..1.5).</summary>
        public static void Shake(float strength)
        {
            if (Instance == null || Instance.impulse == null || strength <= 0.01f) return;
            Instance.impulse.GenerateImpulse(Random.insideUnitSphere.normalized * (0.12f * strength));
        }
    }
}
