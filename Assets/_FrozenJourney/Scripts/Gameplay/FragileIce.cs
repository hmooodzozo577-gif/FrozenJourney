using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Fragile ice platform: Intact → Cracking (warning: cracked material, orange glow, shake, crack sound)
    /// → Collapsed (no collider, fragments, break sound). All collapsed platforms reset when the player
    /// respawns, so a section can never be left impossible to cross.
    /// </summary>
    public class FragileIce : MonoBehaviour
    {
        public enum State { Intact, Cracking, Collapsed }

        public Renderer visual;
        public Collider solid;
        public Material intactMaterial;
        public Material crackedMaterial;
        public float warningSeconds = -1f;

        public State Current { get; private set; } = State.Intact;
        public static readonly List<FragileIce> All = new List<FragileIce>();

        Vector3 _visualPos;
        MaterialPropertyBlock _mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        Coroutine _routine;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (visual != null) _visualPos = visual.transform.localPosition;
            if (warningSeconds <= 0f) warningSeconds = GameBalance.Get().iceWarningSeconds;
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDestroy() { All.Remove(this); }

        void OnTriggerEnter(Collider other) => TryTrigger(other);
        void OnTriggerStay(Collider other) => TryTrigger(other);

        void TryTrigger(Collider other)
        {
            if (Current != State.Intact) return;
            if (other.GetComponentInParent<PenguinController>() == null) return;
            _routine = StartCoroutine(CrackRoutine());
        }

        IEnumerator CrackRoutine()
        {
            Current = State.Cracking;
            if (visual != null && crackedMaterial != null) visual.sharedMaterial = crackedMaterial;
            AudioManager.PlayAt("SFX_Ice_Crack", transform.position);
            VFXManager.Play("VFX_IceCrack", transform.position + Vector3.up * 0.1f);
            HUDController.Instance?.ShowWarning("WARN_THIN_ICE", 1.2f, true);
            float t = 0f;
            bool secondCrack = false;
            while (t < warningSeconds)
            {
                t += Time.deltaTime;
                float k = t / warningSeconds;
                if (visual != null)
                {
                    visual.transform.localPosition = _visualPos + new Vector3(Mathf.Sin(t * 70f), 0f, Mathf.Cos(t * 63f)) * (0.025f * k);
                    visual.GetPropertyBlock(_mpb);
                    _mpb.SetColor(EmissionId, new Color(0.95f, 0.42f, 0.12f) * (0.5f + 1.5f * k));
                    visual.SetPropertyBlock(_mpb);
                }
                if (!secondCrack && k > 0.55f) { secondCrack = true; AudioManager.PlayAt("SFX_Ice_Crack", transform.position, 0.8f); }
                yield return null;
            }
            Collapse();
        }

        void Collapse()
        {
            Current = State.Collapsed;
            if (solid != null) solid.enabled = false;
            if (visual != null) visual.enabled = false;
            AudioManager.PlayAt("SFX_Ice_Break", transform.position);
            VFXManager.Play("VFX_IceCollapse", transform.position);
            _routine = null;
        }

        public void ResetIce()
        {
            if (_routine != null) { StopCoroutine(_routine); _routine = null; }
            Current = State.Intact;
            if (solid != null) solid.enabled = true;
            if (visual != null)
            {
                visual.enabled = true;
                visual.transform.localPosition = _visualPos;
                if (intactMaterial != null) visual.sharedMaterial = intactMaterial;
                visual.SetPropertyBlock(null);
            }
        }

        public static void ResetAll()
        {
            All.RemoveAll(i => i == null);
            foreach (var ice in All) if (ice.Current != State.Intact) ice.ResetIce();
        }
    }
}
