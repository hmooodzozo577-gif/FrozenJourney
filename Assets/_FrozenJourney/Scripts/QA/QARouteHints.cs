using UnityEngine;

namespace FrozenJourney.QA
{
    /// <summary>
    /// Written by the level builder: the line a careful player would follow (sideways offset by route distance)
    /// and where the gaps between ice platforms are. Used only by the QA autopilot.
    /// </summary>
    public class QARouteHints : MonoBehaviour
    {
        public static QARouteHints Instance { get; private set; }
        public float[] lateralS = new float[0];
        public float[] lateralValue = new float[0];
        public float[] jumpAt = new float[0];

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public float LateralAt(float s)
        {
            if (lateralS.Length == 0) return 0f;
            if (s <= lateralS[0]) return lateralValue[0];
            for (int i = 0; i < lateralS.Length - 1; i++)
            {
                if (s < lateralS[i + 1])
                {
                    float t = Mathf.InverseLerp(lateralS[i], lateralS[i + 1], s);
                    return Mathf.Lerp(lateralValue[i], lateralValue[i + 1], t);
                }
            }
            return lateralValue[lateralValue.Length - 1];
        }
    }
}
