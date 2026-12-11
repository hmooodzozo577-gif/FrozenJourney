namespace FrozenJourney
{
    /// <summary>Scene names in Build Settings order (0..5). Scene files live in Assets/_FrozenJourney/Scenes.</summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Settings = "Settings";
        public const string Intro = "Intro";
        public const string Gameplay = "Gameplay";
        public const string GameOver = "GameOver";
        public const string Victory = "Victory";

        public static readonly string[] All = { MainMenu, Settings, Intro, Gameplay, GameOver, Victory };
        public const string ScenesFolder = "Assets/_FrozenJourney/Scenes/";
        public static string PathOf(string scene) => ScenesFolder + scene + ".unity";
    }

    /// <summary>Layer and tag names configured by Frozen Journey > Setup Project.</summary>
    public static class FJLayers
    {
        public const string Player = "Player";
        public const string Enemy = "Enemy";
        public const string Environment = "Environment";
        public const string Ice = "Ice";
        public const string Blocker = "Blocker";
        public const string Props = "Props";
        /// <summary>Volumes only the gameplay camera collides with (ice formations, tree crowns). No physics contacts.</summary>
        public const string CameraBlock = "CameraBlock";
        public const string Trigger = "Ignore Raycast";
        public const string PlayerTag = "Player";
    }

    /// <summary>Shared physics masks.</summary>
    public static class FJPhysics
    {
        static int _ground = -1;
        /// <summary>Walkable / ground geometry only (ignores player, enemies, invisible blockers and triggers).</summary>
        public static int GroundMask
        {
            get
            {
                if (_ground == -1) _ground = UnityEngine.LayerMask.GetMask("Default", FJLayers.Environment, FJLayers.Ice);
                return _ground;
            }
        }

        public static UnityEngine.Vector3 SnapToGround(UnityEngine.Vector3 p, float above = 20f)
        {
            if (UnityEngine.Physics.Raycast(p + UnityEngine.Vector3.up * above, UnityEngine.Vector3.down, out var hit, above * 3f, GroundMask, UnityEngine.QueryTriggerInteraction.Ignore))
                p.y = hit.point.y;
            return p;
        }
    }
}
