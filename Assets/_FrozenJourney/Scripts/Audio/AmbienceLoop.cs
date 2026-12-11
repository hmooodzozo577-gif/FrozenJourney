using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Plays an ambience loop (wind, storm) for as long as this object exists.</summary>
    public class AmbienceLoop : MonoBehaviour
    {
        public string loopId = "AMB_Wind_Gentle";
        [Range(0f, 1.5f)] public float volume = 1f;
        AudioSource _src;

        void Start() { _src = AudioManager.PlayLoop(loopId, null, volume); }
        void OnDestroy() { if (_src != null) AudioManager.StopLoop(_src); }
    }
}
