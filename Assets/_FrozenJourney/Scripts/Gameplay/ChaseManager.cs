using System.Collections;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Scripted polar bear chase along the route. The bear bursts out of the trees (roar, tremor, chase music,
    /// RUN! banner) while the player keeps control, then follows the route at a configurable speed slightly
    /// faster than walking, so sliding (and fish for energy) is needed to stay ahead. Hitting a chase rock or
    /// letting the bear close the gap ends the run. Reaching the escape line ends the chase.
    /// </summary>
    public class ChaseManager : MonoBehaviour
    {
        public enum Phase { Waiting, Reveal, Chasing, Escaped, Caught }

        public static ChaseManager Instance { get; private set; }
        public PolarBearController bear;
        public Transform bearHidePoint;
        public float startDistance = 420f;
        public float escapeDistance = 580f;
        [Tooltip("Reveal shot length: the penguin stops and turns, the camera shows the bear, then the chase starts.")]
        public float revealSeconds = 3.6f;

        public Phase Current { get; private set; } = Phase.Waiting;
        public float Gap { get; private set; }
        public bool IsActive => Current == Phase.Reveal || Current == Phase.Chasing;
        public float BearDistanceAlong => _sBear;

        GameBalance _b;
        float _sBear, _bearLat, _phaseStart;
        Vector3 _revealFrom;

        void Awake()
        {
            Instance = this;
            _b = GameBalance.Get();
            if (bear != null) bear.gameObject.SetActive(false);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var tracker = DistanceTracker.Instance;
            var route = RoutePath.Instance;
            var player = PenguinController.Instance;
            if (tracker == null || route == null || player == null || bear == null) return;
            if (!GameStateManager.IsPlaying && Current != Phase.Caught) return;
            float sPlayer = tracker.Current;

            switch (Current)
            {
                case Phase.Waiting:
                    var pm = ProgressionManager.Instance;
                    if (tracker.Travelled >= startDistance && (pm == null || !pm.IsComplete("Chase"))) BeginReveal(sPlayer);
                    break;

                case Phase.Reveal:
                {
                    // The bear walks out of the trees during the first half of the shot, then roars on the path.
                    float t = (Time.time - _phaseStart) / revealSeconds;
                    _sBear = Mathf.Max(_sBear, sPlayer - _b.bearStartGap);
                    Vector3 target = Grounded(route.GetPosition(_sBear, _bearLat));
                    bear.transform.position = Vector3.Lerp(_revealFrom, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 2.2f)));
                    Vector3 look = bear.transform.position - player.transform.position; look.y = 0f;
                    if (look.sqrMagnitude > 0.01f)
                        player.transform.rotation = Quaternion.Slerp(player.transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 5f);
                    Vector3 dir = target - _revealFrom; dir.y = 0f;
                    if (dir.sqrMagnitude > 0.01f && t < 0.35f) bear.transform.rotation = Quaternion.LookRotation(dir);
                    else bear.transform.rotation = Quaternion.Slerp(bear.transform.rotation, Quaternion.LookRotation(route.GetTangentAt(_sBear)), Time.deltaTime * 4f);
                    if (t >= 1f) BeginChase();
                    break;
                }

                case Phase.Chasing:
                {
                    Gap = sPlayer - _sBear;
                    float speed = _b.bearSpeed;
                    if (Gap > _b.bearMaxGap) speed *= 1.7f;               // keep the pressure on
                    else if (Gap < 4f) speed = Mathf.Min(speed, player.Speed + 0.6f); // menace, no teleport-like lunges
                    _sBear += speed * Time.deltaTime;
                    _bearLat = Mathf.MoveTowards(_bearLat, tracker.Lateral, 2.2f * Time.deltaTime);
                    Vector3 pos = Grounded(route.GetPosition(_sBear, _bearLat));
                    bear.transform.position = pos;
                    Vector3 face = route.GetTangentAt(_sBear) + route.GetRightAt(_sBear) * Mathf.Clamp(tracker.Lateral - _bearLat, -1f, 1f) * 0.3f;
                    bear.transform.rotation = Quaternion.Slerp(bear.transform.rotation, Quaternion.LookRotation(face.normalized), Time.deltaTime * 6f);
                    HUDController.Instance?.SetBearDistance(Gap);
                    if (Gap <= _b.bearCatchDistance) Capture(FailCause.Bear);
                    else if (tracker.Travelled >= escapeDistance) Escape();
                    break;
                }
            }
        }

        Vector3 Grounded(Vector3 p)
        {
            return FJPhysics.SnapToGround(p, 20f);
        }

        void BeginReveal(float sPlayer)
        {
            Current = Phase.Reveal;
            _phaseStart = Time.time;
            _sBear = sPlayer - _b.bearStartGap;
            _bearLat = DistanceTracker.Instance.Lateral;
            bear.gameObject.SetActive(true);
            _revealFrom = bearHidePoint != null ? bearHidePoint.position : Grounded(RoutePath.Instance.GetPosition(_sBear, -9f));
            bear.transform.position = _revealFrom;
            bear.SetState(PolarBearController.State.Emerge);
            MusicController.Play("MUS_Chase", 0.8f);
            StartCoroutine(RevealBeats());
            // Reveal shot: the penguin stops and looks back while the camera shows the bear clearly.
            PenguinController.Instance?.Freeze();
            CameraController.Instance?.Showcase(bear.transform, revealSeconds - 0.6f);
            CameraController.Instance?.SetChaseMode(true);
            HUDController.Instance?.SetObjective("OBJ_R05", true);
            HUDController.Instance?.ShowBearMeter(true);
            Debug.Log($"[FJ] Chase started: player s={sPlayer:0.0}, bear s={_sBear:0.0}");
        }

        IEnumerator RevealBeats()
        {
            yield return new WaitForSeconds(revealSeconds * 0.45f);
            if (Current == Phase.Reveal)
            {
                bear.SetState(PolarBearController.State.Roar);
                CameraController.Shake(0.6f);
            }
        }

        void BeginChase()
        {
            Current = Phase.Chasing;
            bear.SetState(PolarBearController.State.Run);
            var player = PenguinController.Instance;
            if (player != null && GameStateManager.IsPlaying) player.ControlsEnabled = true;
            HUDController.Instance?.ShowBanner("BANNER_RUN");
        }

        /// <summary>Called by chase rocks.</summary>
        public void ObstacleHit(ChaseObstacle rock)
        {
            if (!IsActive) return;
            AudioManager.PlayAt("SFX_Rock_Hit", rock.transform.position);
            VFXManager.Play("VFX_HitImpact", PenguinController.Instance.transform.position + Vector3.up * 0.3f, Quaternion.identity, 1.4f);
            Capture(FailCause.Chase);
        }

        void Capture(FailCause cause)
        {
            if (Current == Phase.Caught) return;
            Debug.Log($"[FJ] Chase capture ({cause}): gap={Gap:0.0} m, player s={DistanceTracker.Instance.Current:0.0}, bear s={_sBear:0.0}");
            Current = Phase.Caught;
            var player = PenguinController.Instance;
            player.Freeze();
            StartCoroutine(CaptureRoutine(cause));
        }

        IEnumerator CaptureRoutine(FailCause cause)
        {
            var player = PenguinController.Instance;
            var route = RoutePath.Instance;
            // The bear closes in and rears up over the penguin (non-graphic), then the screen fades.
            Vector3 from = bear.transform.position;
            Vector3 dir = player.transform.position - from; dir.y = 0f;
            Vector3 to = player.transform.position - dir.normalized * 1.6f;
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                bear.transform.position = Vector3.Lerp(from, Grounded(to), t / 0.6f);
                if (dir.sqrMagnitude > 0.01f) bear.transform.rotation = Quaternion.LookRotation(dir);
                yield return null;
            }
            bear.SetState(PolarBearController.State.Capture);
            HUDController.Instance?.ShowBearMeter(false);
            player.GetComponent<PlayerHealth>()?.Kill(cause);
            Debug.Log("[FJ] Chase failed: " + cause);
        }

        void Escape()
        {
            Current = Phase.Escaped;
            bear.SetState(PolarBearController.State.GiveUp);
            ProgressionManager.Instance?.Complete("Chase");
            CameraController.Instance?.SetChaseMode(false);
            HUDController.Instance?.ShowBearMeter(false);
            HUDController.Instance?.ShowToast("TOAST_ESCAPED");
            MusicController.Play("MUS_Exploration", 3f);
            StartCoroutine(BearRetreat());
            Debug.Log("[FJ] Chase escaped");
        }

        IEnumerator BearRetreat()
        {
            yield return new WaitForSeconds(1.6f);
            Vector3 start = bear.transform.position;
            Vector3 away = -bear.transform.forward;
            bear.transform.rotation = Quaternion.LookRotation(away);
            float t = 0f;
            while (t < 3f)
            {
                t += Time.deltaTime;
                bear.transform.position = Grounded(start + away * (t * 3f));
                yield return null;
            }
            bear.gameObject.SetActive(false);
        }
    }
}
