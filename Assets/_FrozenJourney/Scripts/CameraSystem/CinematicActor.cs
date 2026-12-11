using System;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Moves a character along keyed positions on the cinematic clock and drives its Animator
    /// (Speed from movement, plus keyed bool/trigger parameters).
    /// </summary>
    public class CinematicActor : MonoBehaviour
    {
        [Serializable]
        public struct Key
        {
            public float time;
            public Vector3 position;
            public float yaw;
        }

        [Serializable]
        public class AnimKey
        {
            public float time;
            public string parameter;
            public int type;      // 0 trigger, 1 bool true, 2 bool false, 3 int
            public int value;
            [NonSerialized] public bool fired;
        }

        public CinematicManager clock;
        public Animator animator;
        public Key[] keys = new Key[0];
        public AnimKey[] animKeys = new AnimKey[0];
        public bool snapToGround = true;
        static readonly int SpeedHash = Animator.StringToHash("Speed");
        Vector3 _last;

        void Start()
        {
            _last = transform.position;
            Evaluate(0f);
        }

        void Update()
        {
            if (clock == null) return;
            Evaluate(clock.Elapsed);
        }

        void Evaluate(float t)
        {
            if (keys.Length > 0)
            {
                int i = 0;
                while (i < keys.Length - 1 && keys[i + 1].time <= t) i++;
                Vector3 pos; float yaw;
                if (i >= keys.Length - 1 || t <= keys[0].time)
                {
                    var k = t <= keys[0].time ? keys[0] : keys[keys.Length - 1];
                    pos = k.position; yaw = k.yaw;
                }
                else
                {
                    var a = keys[i]; var b = keys[i + 1];
                    float u = Mathf.InverseLerp(a.time, b.time, t);
                    u = Mathf.SmoothStep(0f, 1f, u);
                    pos = Vector3.Lerp(a.position, b.position, u);
                    yaw = Mathf.LerpAngle(a.yaw, b.yaw, u);
                }
                if (snapToGround) pos = FJPhysics.SnapToGround(pos, 5f);
                transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            }
            if (animator != null && Time.deltaTime > 0f)
            {
                Vector3 d = transform.position - _last; d.y = 0f;
                animator.SetFloat(SpeedHash, d.magnitude / Time.deltaTime, 0.15f, Time.deltaTime);
            }
            _last = transform.position;
            if (animator == null) return;
            foreach (var k in animKeys)
            {
                if (k.fired || t < k.time) continue;
                k.fired = true;
                switch (k.type)
                {
                    case 0: animator.SetTrigger(k.parameter); break;
                    case 1: animator.SetBool(k.parameter, true); break;
                    case 2: animator.SetBool(k.parameter, false); break;
                    case 3: animator.SetInteger(k.parameter, k.value); break;
                }
            }
        }
    }
}
