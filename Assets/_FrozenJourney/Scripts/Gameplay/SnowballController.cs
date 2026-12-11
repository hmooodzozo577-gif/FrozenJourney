using System;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// A giant snowball rolling down a predefined lane of the route (distance + sideways offset), so its path
    /// is reliable and readable. Reports whether it hit the penguin or was dodged.
    /// </summary>
    public class SnowballController : MonoBehaviour
    {
        public Transform visual;
        public ParticleSystem trail;
        public float radius = 1.6f;
        public float passBehind = 4f;

        public bool Finished { get; private set; }
        public bool HitPlayer { get; private set; }
        public float DistanceAlong => _s;
        public float Lateral => _lat;

        RoutePath _route;
        float _s, _lat, _speed, _endS;
        bool _reported;
        Action<SnowballController, bool> _onResult;
        AudioSource _roll;

        public void Launch(RoutePath route, float startS, float lateral, float speed, float endS, Action<SnowballController, bool> onResult)
        {
            _route = route; _s = startS; _lat = lateral; _speed = speed; _endS = endS; _onResult = onResult;
            transform.localScale = Vector3.one;
            transform.position = Place();
            _roll = AudioManager.PlayLoop("SFX_Snowball_Roll", transform, 1f);
            if (trail != null) trail.Play();
            AudioManager.PlayAt("SFX_Avalanche_Impact", transform.position, 0.7f);
        }

        Vector3 Place()
        {
            Vector3 p = _route.GetPosition(_s, _lat);
            return FJPhysics.SnapToGround(p, 40f) + Vector3.up * radius;
        }

        void Update()
        {
            if (_route == null || Finished) return;
            if (!GameStateManager.IsPlaying) return;
            float step = _speed * Time.deltaTime;
            _s -= step;
            Vector3 before = transform.position;
            transform.position = Place();
            if (visual != null)
            {
                Vector3 axis = Vector3.Cross(Vector3.up, (transform.position - before).normalized);
                if (axis.sqrMagnitude > 0.001f) visual.Rotate(axis, step / radius * Mathf.Rad2Deg, Space.World);
            }

            var player = PenguinController.Instance;
            if (!_reported && player != null)
            {
                Vector3 pc = player.transform.position + Vector3.up * 0.3f;
                if ((pc - transform.position).magnitude < radius + 0.25f)
                {
                    _reported = true; HitPlayer = true;
                    AudioManager.Play("SFX_Avalanche_Impact");
                    VFXManager.Play("VFX_AvalancheCloud", pc, Quaternion.identity, 0.8f);
                    CameraController.Shake(1.4f);
                    _onResult?.Invoke(this, false);
                }
                else
                {
                    float sp = DistanceTracker.Instance != null ? DistanceTracker.Instance.Current : 0f;
                    if (_s < sp - passBehind)
                    {
                        _reported = true;
                        _onResult?.Invoke(this, true);
                    }
                }
            }
            if (_s < _endS) End();
        }

        void End()
        {
            Finished = true;
            if (_roll != null) { AudioManager.StopLoop(_roll); _roll = null; }
            VFXManager.Play("VFX_AvalancheCloud", transform.position, Quaternion.identity, 0.6f);
            gameObject.SetActive(false);
        }

        void OnDisable()
        {
            if (_roll != null) { AudioManager.StopLoop(_roll); _roll = null; }
        }
    }
}
