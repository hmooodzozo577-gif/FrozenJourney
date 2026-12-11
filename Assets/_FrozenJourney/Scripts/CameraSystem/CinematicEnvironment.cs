using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FrozenJourney
{
    /// <summary>
    /// Weather and grading on the cinematic clock: snowstorm strength, fog, sun and exposure curves
    /// (calm dawn → whiteout storm → clearing with a golden light on the mountain).
    /// </summary>
    public class CinematicEnvironment : MonoBehaviour
    {
        public CinematicManager clock;
        public ParticleSystem[] stormSystems = new ParticleSystem[0];
        public float[] stormMaxRates = new float[0];
        public AnimationCurve storm = AnimationCurve.Linear(0, 0, 1, 0);
        public AnimationCurve fog = AnimationCurve.Constant(0, 1, 0.01f);
        public AnimationCurve sunIntensity = AnimationCurve.Constant(0, 1, 1f);
        public Gradient sunColor = new Gradient();
        public AnimationCurve exposure = AnimationCurve.Constant(0, 1, 0f);
        public Light sun;
        public Volume volume;
        public string windLoop = "AMB_Wind_Strong";
        public AnimationCurve windVolume = AnimationCurve.Constant(0, 1, 0.5f);

        ColorAdjustments _color;
        AudioSource _wind;

        void Start()
        {
            if (volume != null && volume.profile != null) volume.profile.TryGet(out _color);
            if (!string.IsNullOrEmpty(windLoop)) _wind = AudioManager.PlayLoop(windLoop, null, windVolume.Evaluate(0f));
        }

        void OnDestroy() { if (_wind != null) AudioManager.StopLoop(_wind); }

        void Update()
        {
            if (clock == null) return;
            float t = clock.Elapsed;
            float s = storm.Evaluate(t);
            for (int i = 0; i < stormSystems.Length; i++)
            {
                if (stormSystems[i] == null) continue;
                var em = stormSystems[i].emission;
                float max = i < stormMaxRates.Length ? stormMaxRates[i] : 200f;
                em.rateOverTime = max * s;
            }
            RenderSettings.fogDensity = fog.Evaluate(t);
            if (sun != null)
            {
                sun.intensity = sunIntensity.Evaluate(t);
                sun.color = sunColor.Evaluate(Mathf.Clamp01(t / Mathf.Max(1f, clock.duration)));
            }
            if (_color != null) _color.postExposure.value = exposure.Evaluate(t);
            if (_wind != null) AudioManager.SetLoopVolume(_wind, windVolume.Evaluate(t));
        }
    }
}
