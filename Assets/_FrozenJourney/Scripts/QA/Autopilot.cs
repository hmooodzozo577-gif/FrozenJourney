using UnityEngine;

namespace FrozenJourney.QA
{
    /// <summary>
    /// QA autopilot that plays the real game through the same input interface as the keyboard:
    /// follows the route, jumps the ice gaps, pecks the tutorial crystals, fights the seals using the
    /// telegraph (sidestep the lunge, peck during recovery), slides and steers around rocks in the chase,
    /// and sidesteps warned snowball lanes. It never teleports or edits game state.
    /// </summary>
    public class Autopilot : MonoBehaviour
    {
        public bool failChaseOnPurpose;
        public ScriptedPlayerInput Input { get; } = new ScriptedPlayerInput();

        PenguinController _p;
        int _jumpIndex;
        float _dodgeSide = 1f, _lastPeck, _rockAvoidLat, _rockAvoidUntil;
        float _lastS;

        void Start()
        {
            _p = GetComponent<PenguinController>();
            _p.InputSource = Input;
        }

        void Update()
        {
            if (_p == null) return;
            var tracker = DistanceTracker.Instance;
            var route = RoutePath.Instance;
            if (tracker == null || route == null) return;
            float s = tracker.Current;
            float lat = tracker.Lateral;
            var hints = QARouteHints.Instance;
            float desiredLat = hints != null ? hints.LateralAt(s + 1.5f) : 0f;
            float forward = 1f;
            Input.slide = false;

            // Scripted jumps over the gaps between ice platforms.
            if (hints != null)
            {
                while (_jumpIndex < hints.jumpAt.Length && s > hints.jumpAt[_jumpIndex] + 1.2f) _jumpIndex++;
                if (_jumpIndex < hints.jumpAt.Length && s >= hints.jumpAt[_jumpIndex] && _p.IsGrounded)
                {
                    Input.PressJump();
                    Debug.Log($"[FJ] QA jump at s={s:0.0} (hint {hints.jumpAt[_jumpIndex]:0.0})");
                    _jumpIndex++;
                }
            }
            // Respawned behind a jump point: rewind the jump list.
            if (s < _lastS - 3f && hints != null)
            {
                _jumpIndex = 0;
                while (_jumpIndex < hints.jumpAt.Length && hints.jumpAt[_jumpIndex] < s - 0.2f) _jumpIndex++;
            }
            _lastS = s;

            // Edge jump: if there is no ground just ahead (lake shore, gap between platforms), jump.
            if (_p.IsGrounded && _p.Speed > 1.5f)
            {
                Vector3 dirH = _p.HorizontalVelocity.normalized;
                Vector3 probe = transform.position + dirH * 0.45f + Vector3.up * 0.4f;
                if (!Physics.Raycast(probe, Vector3.down, 1.6f, FJPhysics.GroundMask, QueryTriggerInteraction.Ignore))
                {
                    Input.PressJump();
                    Debug.Log($"[FJ] QA edge jump at s={s:0.0}");
                }
            }

            // Demonstrate the belly slide on the tutorial slope.
            var tut = FindFirstObjectByType<TutorialManager>();
            if (tut != null && !tut.Finished && tut.CurrentIndex >= 0 && tut.steps[tut.CurrentIndex].type == TutorialManager.StepType.Slide) Input.slide = true;

            // Tutorial crystals: stop in front and peck.
            foreach (var t in FindObjectsByType<PracticeTarget>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(t.transform.position, transform.position);
                if (d < 1.55f) { forward = 0f; TryPeck(); }
                else if (d < 6f) desiredLat = route.GetDistanceAlong(t.transform.position, out float tl) > s ? tl : desiredLat;
            }

            // Seal encounters.
            bool sealFight = false;
            foreach (var seal in FindObjectsByType<SealController>(FindObjectsSortMode.None))
            {
                if (seal.Current == SealController.State.Defeated) continue;
                Vector3 toSeal = seal.transform.position - transform.position; toSeal.y = 0f;
                float d = toSeal.magnitude;
                if (d > 14f) continue;
                sealFight = true;
                route.GetDistanceAlong(seal.transform.position, out float sealLat);
                switch (seal.Current)
                {
                    case SealController.State.Windup:
                    case SealController.State.Attack:
                        if (d < 5.5f)
                        {
                            if (Mathf.Abs(lat - sealLat) < 0.3f) _dodgeSide = lat > 0f ? -1f : 1f;
                            desiredLat = sealLat + _dodgeSide * 2.6f;
                            forward = 0f;
                        }
                        break;
                    case SealController.State.Recover:
                    case SealController.State.Approach:
                    case SealController.State.Alert:
                    case SealController.State.Detect:
                    case SealController.State.Idle:
                    case SealController.State.Hurt:
                        // Walk up to its head and peck while it can be hit.
                        Vector3 head = seal.transform.position + seal.transform.forward * 1.3f;
                        float headS = route.GetDistanceAlong(head, out float headLat);
                        desiredLat = headLat;
                        float dh = Vector3.Distance(new Vector3(head.x, 0, head.z), new Vector3(transform.position.x, 0, transform.position.z));
                        forward = dh > 0.9f ? 1f : 0.25f;
                        // The penguin cannot walk backward: if the seal is behind, wait and face it sideways; it comes to us.
                        if (headS < s - 0.3f) { forward = 0f; desiredLat = sealLat + (lat > sealLat ? 0.6f : -0.6f); }
                        if (dh < 1.4f && seal.Current != SealController.State.Hurt) TryPeck();
                        break;
                }
                break;
            }

            // Polar bear chase: slide when there is energy, steer around rocks.
            var chase = ChaseManager.Instance;
            if (chase != null && chase.IsActive)
            {
                if (failChaseOnPurpose) { Input.move = Vector2.zero; return; }
                var energy = _p.GetComponent<SlideEnergySystem>();
                Input.slide = energy != null && (_p.IsSliding ? energy.Current > 2f : energy.Current > 30f);
                AvoidRocks(route, s, lat, ref desiredLat);
                // Grab fish that are nearly in line.
                SteerToFish(route, s, lat, ref desiredLat, 1.6f);
            }
            else if (!sealFight && (chase == null || chase.Current != ChaseManager.Phase.Chasing))
            {
                SteerToFish(route, s, lat, ref desiredLat, 1.2f);
            }

            // Avalanche: get out of the warned lane.
            var ava = AvalancheManager.Instance;
            if (ava != null && ava.ThreatLateral.HasValue)
            {
                float threat = ava.ThreatLateral.Value;
                float clear = GameBalance.Get().snowballRadius + 1.6f;
                if (Mathf.Abs(lat - threat) < clear + 0.6f)
                {
                    float side = threat > 0f ? -1f : 1f;
                    desiredLat = Mathf.Clamp(threat + side * (clear + 1.2f), -route.halfWidth + 1f, route.halfWidth - 1f);
                    if (Mathf.Abs(desiredLat - threat) < clear) desiredLat = threat - side * (clear + 1.2f);
                }
                else desiredLat = lat;
                if (ava.ActiveBall != null) forward = 0.6f;
            }

            float steer = Mathf.Clamp((desiredLat - lat) * 1.2f, -1f, 1f);
            if (Mathf.Abs(desiredLat - lat) < 0.15f) steer = 0f;
            Input.move = new Vector2(steer, forward);
        }

        void AvoidRocks(RoutePath route, float s, float lat, ref float desiredLat)
        {
            if (Time.time < _rockAvoidUntil) { desiredLat = _rockAvoidLat; return; }
            int mask = LayerMask.GetMask(FJLayers.Props);
            foreach (var rock in FindObjectsByType<ChaseObstacle>(FindObjectsSortMode.None))
            {
                float rs = route.GetDistanceAlong(rock.transform.position, out float rl);
                float ahead = rs - s;
                if (ahead < -1f || ahead > 12f) continue;
                var col = rock.GetComponent<Collider>();
                float half = col != null ? Mathf.Max(col.bounds.extents.x, col.bounds.extents.z) : 1f;
                float need = half + 0.9f;
                if (Mathf.Abs(lat - rl) < need)
                {
                    float left = rl - need - 0.4f, right = rl + need + 0.4f;
                    float lim = route.halfWidth - 0.8f;
                    bool leftOk = left > -lim && !Blocked(route, rs, left, rock);
                    bool rightOk = right < lim && !Blocked(route, rs, right, rock);
                    float pick = (leftOk && (!rightOk || Mathf.Abs(left - lat) < Mathf.Abs(right - lat))) ? left : right;
                    _rockAvoidLat = pick;
                    _rockAvoidUntil = Time.time + 0.35f;
                    desiredLat = pick;
                    return;
                }
            }
        }

        bool Blocked(RoutePath route, float s, float lateral, ChaseObstacle self)
        {
            foreach (var rock in FindObjectsByType<ChaseObstacle>(FindObjectsSortMode.None))
            {
                if (rock == self) continue;
                float rs = route.GetDistanceAlong(rock.transform.position, out float rl);
                if (Mathf.Abs(rs - s) < 5f && Mathf.Abs(rl - lateral) < 2f) return true;
            }
            return false;
        }

        void SteerToFish(RoutePath route, float s, float lat, ref float desiredLat, float maxLateral)
        {
            foreach (var f in FishCollectible.All)
            {
                if (f == null || f.IsCollected || !f.gameObject.activeInHierarchy) continue;
                float fs = route.GetDistanceAlong(f.transform.position, out float fl);
                float ahead = fs - s;
                if (ahead > 0.5f && ahead < 7f && Mathf.Abs(fl - lat) < maxLateral) { desiredLat = fl; return; }
            }
        }

        void TryPeck()
        {
            if (Time.time - _lastPeck < 0.5f) return;
            _lastPeck = Time.time;
            Input.PressAttack();
        }
    }
}
