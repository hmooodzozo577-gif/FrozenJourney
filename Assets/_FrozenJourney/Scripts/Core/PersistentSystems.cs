using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Creates the one persistent root ("[FJ Systems]") before the first scene loads, so every scene
    /// can be played directly in the Editor and no scene owns a duplicate singleton.
    /// </summary>
    public static class PersistentSystems
    {
        public static GameObject Root { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Root != null) return;
            Root = new GameObject("[FJ Systems]");
            Object.DontDestroyOnLoad(Root);
            Root.AddComponent<SettingsManager>();
            Root.AddComponent<LocalizationManager>();
            Root.AddComponent<AudioManager>();
            Root.AddComponent<MusicController>();
            Root.AddComponent<SceneLoader>();
            Root.AddComponent<VFXManager>();
            QA.QACommandLine.Install(Root);
        }
    }
}
