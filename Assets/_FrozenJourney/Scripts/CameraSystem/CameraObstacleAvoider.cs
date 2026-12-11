using Cinemachine;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Keeps the gameplay camera out of terrain, rocks, snowbanks, ice and tree crowns while keeping the penguin
    /// in view. Runs after the Cinemachine body stage:
    /// 1. sphere-cast from the penguin's head to the wanted camera position, and check that the lens can see the
    ///    penguin's body as well as its head (a low slide behind a crest can hide the body only);
    /// 2. if not, first try the same direction raised over the obstacle (higher pitch),
    ///    and only then pull the camera closer, never nearer than minDistance unless there is no other way;
    /// 3. keep the lens above the terrain surface.
    /// Moving in is immediate (no frame inside geometry); moving back out is smoothed.
    /// Replaces CinemachineCollider, which could leave the lens inside snowbanks or rocks for seconds.
    /// </summary>
    [ExecuteAlways]
    [AddComponentMenu("Frozen Journey/Camera Obstacle Avoider")]
    public class CameraObstacleAvoider : CinemachineExtension
    {
        public LayerMask obstacles;
        public float radius = 0.32f;
        public float pivotHeight = 0.75f;
        [Tooltip("Point on the penguin's body that must stay visible (height above its feet).")]
        public float bodyHeight = 0.3f;
        [Tooltip("Preferred minimum distance from the penguin's head.")]
        public float minDistance = 2.2f;
        [Tooltip("Speed (m/s) at which the camera returns to its normal distance once the obstacle is gone.")]
        public float releaseSpeed = 5f;
        public float groundClearance = 0.5f;

        static readonly float[] RaiseSteps = { 12f, 24f, 36f, 50f, 64f };
        float _dist = -1f;
        Vector3 _dir;

        public Vector3 LastPivot { get; private set; }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || !Application.isPlaying) return;
            var player = PenguinController.Instance;
            if (player == null) return;

            Vector3 pivot = player.transform.position + Vector3.up * pivotHeight;
            LastPivot = pivot;
            Vector3 wanted = state.CorrectedPosition;
            Vector3 offset = wanted - pivot;
            float wantDist = offset.magnitude;
            if (wantDist < 0.01f) return;
            Vector3 wantDir = offset / wantDist;

            // 1-2. Try the wanted direction, then raised ones. A direction is good when the lens has room
            // (at least minDistance) AND can see the penguin's body, not only its head: when it slides low
            // behind a crest, the head can be in view while the whole penguin is hidden.
            Vector3 body = player.transform.position + Vector3.up * bodyHeight;
            float need = Mathf.Min(wantDist, Mathf.Max(minDistance, wantDist * 0.8f));
            Vector3 axis = Vector3.Cross(Vector3.up, wantDir);
            if (axis.sqrMagnitude < 1e-4f) axis = Vector3.right;
            axis.Normalize();
            Vector3 dir = wantDir;
            float free = -1f;
            bool sees = false;
            for (int k = -1; k < RaiseSteps.Length; k++)
            {
                Vector3 d = k < 0 ? wantDir : Quaternion.AngleAxis(-RaiseSteps[k], axis) * wantDir;
                if (d.y > 0.95f) break;
                float f = FreeDistance(pivot, d, wantDist);
                bool s = SeesBody(pivot + d * f, body, pivot);
                if (s && f >= need - 0.01f) { dir = d; free = f; sees = true; break; }
                if (free < 0f || (s && !sees) || (s == sees && f > free + 0.05f)) { dir = d; free = f; sees = s; }
            }
            float targetDist = Mathf.Min(wantDist, free);

            // 3. Smooth outward motion, immediate inward motion.
            if (_dist < 0f || deltaTime < 0f) { _dist = targetDist; _dir = dir; }
            else
            {
                _dir = Vector3.Slerp(_dir, dir, 1f - Mathf.Exp(-10f * deltaTime)).normalized;
                // The smoothed direction must also be clear and see the penguin; otherwise snap to the safe one.
                if (FreeDistance(pivot, _dir, targetDist) < targetDist - 0.05f || (sees && !SeesBody(pivot + _dir * targetDist, body, pivot))) _dir = dir;
                _dist = targetDist < _dist ? targetDist : Mathf.MoveTowards(_dist, targetDist, releaseSpeed * deltaTime);
            }
            Vector3 pos = pivot + _dir * _dist;

            // A cast that starts inside a volume does not report it: if the lens still overlaps something, step in.
            for (int i = 0; i < 8 && _dist > 0.6f && Physics.CheckSphere(pos, radius * 0.8f, obstacles, QueryTriggerInteraction.Ignore); i++)
            {
                _dist = Mathf.Max(0.6f, _dist - 0.3f);
                pos = pivot + _dir * _dist;
            }

            // 4. Never below the terrain surface.
            var terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                float ground = terrain.SampleHeight(pos) + terrain.transform.position.y + groundClearance;
                if (pos.y < ground) pos.y = ground;
            }
            state.PositionCorrection += pos - state.CorrectedPosition;
        }

        bool SeesBody(Vector3 camPos, Vector3 body, Vector3 head)
        {
            return !Physics.Linecast(camPos, body, obstacles, QueryTriggerInteraction.Ignore)
                && !Physics.Linecast(camPos, head, obstacles, QueryTriggerInteraction.Ignore);
        }

        float FreeDistance(Vector3 from, Vector3 dir, float maxDist)
        {
            // Start the cast a little outside the penguin so its own collider and the ground under it are ignored.
            const float start = 0.35f;
            if (Physics.SphereCast(from + dir * start, radius, dir, out RaycastHit hit, Mathf.Max(0f, maxDist - start), obstacles, QueryTriggerInteraction.Ignore))
                return Mathf.Max(0.4f, start + hit.distance - 0.05f);
            return maxDist;
        }
    }
}
