namespace FrozenJourney.EditorTools
{
    /// <summary>Folder conventions used by every generator. Generated placeholders go to "Generated" sub-folders;
    /// final art dropped into the Art/Audio folders with the manifest file names is used instead.</summary>
    public static class FJPaths
    {
        public const string Root = "Assets/_FrozenJourney";
        public const string Generated = Root + "/Art/Generated";
        public const string Meshes = Generated + "/Meshes";
        public const string Materials = Root + "/Art/Materials";
        public const string Textures = Root + "/Art/Textures";
        public const string UISprites = Root + "/Art/UI";
        public const string Icons = Root + "/Art/UI/Icons";
        public const string Characters = Root + "/Art/Characters";
        public const string Animations = Root + "/Animations";
        public const string Prefabs = Root + "/Prefabs";
        public const string VFXResources = Root + "/Resources/VFX";
        public const string Resources = Root + "/Resources";
        public const string Fonts = Root + "/Fonts";
        public const string FontResources = Root + "/Resources/Fonts";
        public const string Audio = Root + "/Audio";
        public const string Scenes = Root + "/Scenes";
        public const string Cinematics = Root + "/Cinematics";
        public const string Settings = Root + "/Settings";
        public const string LocalizationResources = Root + "/Resources/Localization";
    }
}
