using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Tutorial ice crystals blocking a narrow pass: peck them to break through (teaches the beak attack).</summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class PracticeTarget : MonoBehaviour
    {
        public Renderer visual;
        public bool IsBroken { get; private set; }
        EnemyHealth _hp;
        Vector3 _scale;

        void Awake()
        {
            _hp = GetComponent<EnemyHealth>();
            _hp.Hit += OnHit;
            _hp.Defeated += OnBroken;
            _scale = visual != null ? visual.transform.localScale : Vector3.one;
        }

        void OnHit(Vector3 from)
        {
            AudioManager.PlayAt("SFX_Ice_Crack", transform.position);
            if (visual != null) visual.transform.localScale = _scale * (0.75f + 0.25f * _hp.Normalized);
        }

        void OnBroken()
        {
            IsBroken = true;
            AudioManager.PlayAt("SFX_Ice_Break", transform.position);
            VFXManager.Play("VFX_IceCollapse", transform.position + Vector3.up * 0.5f);
            gameObject.SetActive(false);
        }

        public void BreakSilently()
        {
            IsBroken = true;
            _hp.ForceDefeatedSilently();
            gameObject.SetActive(false);
        }
    }
}
