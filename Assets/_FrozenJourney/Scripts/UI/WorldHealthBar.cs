using UnityEngine;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>Small world-space bar that floats above the penguin (or an enemy) and faces the camera.</summary>
    public class WorldHealthBar : MonoBehaviour
    {
        public PlayerHealth player;
        public EnemyHealth enemy;
        public Transform follow;
        public Vector3 offset = new Vector3(0f, 0.95f, 0f);
        public Image fill;
        public CanvasGroup group;
        public bool alwaysVisible = true;

        Camera _cam;
        float _shown = 1f, _visibleUntil;

        void LateUpdate()
        {
            if (follow != null) transform.position = follow.position + offset;
            if (_cam == null) _cam = Camera.main;
            if (_cam != null) transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position, Vector3.up);

            float target = 1f;
            if (player != null) target = player.Normalized;
            else if (enemy != null) target = enemy.Normalized;
            if (Mathf.Abs(target - _shown) > 0.001f) _visibleUntil = Time.time + 3f;
            _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime * 1.5f);
            if (fill != null)
            {
                fill.fillAmount = _shown;
                if (player != null) fill.color = _shown > 0.5f ? new Color(0.945f, 0.969f, 0.98f) : (_shown > 0.25f ? new Color(0.75f, 0.89f, 0.94f) : new Color(0.886f, 0.376f, 0.247f));
            }
            if (group != null)
            {
                bool dead = player != null && player.IsDead;
                bool visible = !dead && (alwaysVisible || Time.time < _visibleUntil || _shown < 0.999f);
                group.alpha = Mathf.MoveTowards(group.alpha, visible ? 0.95f : 0f, Time.deltaTime * 3f);
            }
        }
    }
}
