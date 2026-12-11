using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace FrozenJourney.EditorTools
{
    /// <summary>
    /// Frozen Journey > Setup Project: layers/tags, physics matrix, player settings, three quality levels
    /// (Low / Medium / High URP assets), TextMeshPro essentials and the IBM Plex Sans Arabic font assets.
    /// Safe to run repeatedly.
    /// </summary>
    public static class ProjectSetup
    {
        public static void Run()
        {
            EnsureFolders();
            SetupTagsAndLayers();
            SetupPhysics();
            SetupPlayer();
            SetupQuality();
            ImportTMPEssentials();
            AssetDatabase.SaveAssets();
            Debug.Log("[FJ] Project setup complete.");
        }

        public static void EnsureFolders()
        {
            foreach (var f in new[] { FJPaths.Generated, FJPaths.Meshes, FJPaths.Materials, FJPaths.Textures, FJPaths.UISprites, FJPaths.Icons,
                         FJPaths.Characters, FJPaths.Animations, FJPaths.Prefabs, FJPaths.VFXResources, FJPaths.Fonts, FJPaths.FontResources,
                         FJPaths.Scenes, FJPaths.Cinematics, FJPaths.Settings, FJPaths.LocalizationResources })
                CreateFolderRecursive(f);
        }

        public static void CreateFolderRecursive(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            CreateFolderRecursive(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void SetupTagsAndLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            void SetLayer(int index, string name)
            {
                var p = layers.GetArrayElementAtIndex(index);
                if (string.IsNullOrEmpty(p.stringValue) || p.stringValue == name) p.stringValue = name;
            }
            SetLayer(6, FJLayers.Player);
            SetLayer(7, FJLayers.Enemy);
            SetLayer(8, FJLayers.Environment);
            SetLayer(9, FJLayers.Ice);
            SetLayer(10, FJLayers.Blocker);
            SetLayer(11, FJLayers.Props);
            SetLayer(12, FJLayers.CameraBlock);
            tm.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupPhysics()
        {
            int player = LayerMask.NameToLayer(FJLayers.Player);
            int enemy = LayerMask.NameToLayer(FJLayers.Enemy);
            int blocker = LayerMask.NameToLayer(FJLayers.Blocker);
            if (player < 0 || blocker < 0) return;
            // Invisible gates block only the player; enemies ignore them.
            for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(blocker, i, i != player);
            Physics.IgnoreLayerCollision(enemy, enemy, true);
            // Camera-only volumes never touch bodies or characters; the camera finds them with sphere casts.
            int camBlock = LayerMask.NameToLayer(FJLayers.CameraBlock);
            if (camBlock >= 0) for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(camBlock, i, true);
            Physics.gravity = new Vector3(0, -22f, 0);
        }

        static void SetupPlayer()
        {
            PlayerSettings.companyName = "Mohammed Ziyad";
            PlayerSettings.productName = "Frozen Journey - The Way Home";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(UnityEditor.Build.NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(FJPaths.UISprites + "/FJ_AppIcon.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        /// <summary>Builds Low / Medium / High from the template PC asset and assigns them to quality levels.</summary>
        static void SetupQuality()
        {
            var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pc == null) { Debug.LogWarning("[FJ] PC_RPAsset missing; quality levels not configured."); return; }
            UniversalRenderPipelineAsset Make(string name, float shadowDist, int msaa, float scale, bool soft)
            {
                string path = FJPaths.Settings + "/URP_" + name + ".asset";
                if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path) == null) AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset", path);
                var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                a.shadowDistance = shadowDist;
                a.msaaSampleCount = msaa;
                a.renderScale = scale;
                var so = new SerializedObject(a);
                var soft1 = so.FindProperty("m_SoftShadowsSupported"); if (soft1 != null) soft1.boolValue = soft;
                var hdr = so.FindProperty("m_SupportsHDR"); if (hdr != null) hdr.boolValue = true;
                var res = so.FindProperty("m_MainLightShadowmapResolution"); if (res != null) res.intValue = name == "High" ? 2048 : (name == "Medium" ? 1024 : 512);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
                return a;
            }
            var low = Make("Low", 35f, 1, 0.85f, false);
            var med = Make("Medium", 60f, 2, 1f, true);
            var high = Make("High", 90f, 4, 1f, true);

            GraphicsSettings.defaultRenderPipeline = med;
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var arr = qs.FindProperty("m_QualitySettings");
            while (arr.arraySize < 3) arr.InsertArrayElementAtIndex(arr.arraySize - 1);
            while (arr.arraySize > 3) arr.DeleteArrayElementAtIndex(arr.arraySize - 1);
            string[] names = { "Low", "Medium", "High" };
            var assets = new[] { low, med, high };
            for (int i = 0; i < 3; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = names[i];
                var rp = e.FindPropertyRelative("customRenderPipeline"); if (rp != null) rp.objectReferenceValue = assets[i];
                var vs = e.FindPropertyRelative("vSyncCount"); if (vs != null) vs.intValue = 1;
                var aniso = e.FindPropertyRelative("anisotropicTextures"); if (aniso != null) aniso.intValue = i == 0 ? 0 : 1;
                var lod = e.FindPropertyRelative("lodBias"); if (lod != null) lod.floatValue = i == 0 ? 0.7f : (i == 1 ? 1f : 1.5f);
                var tex = e.FindPropertyRelative("globalTextureMipmapLimit"); if (tex != null) tex.intValue = i == 0 ? 1 : 0;
                var parts = e.FindPropertyRelative("particleRaycastBudget"); if (parts != null) parts.intValue = 64;
            }
            var cur = qs.FindProperty("m_CurrentQuality"); if (cur != null) cur.intValue = 1;
            var perPlatform = qs.FindProperty("m_PerPlatformDefaultQuality");
            if (perPlatform != null)
                for (int i = 0; i < perPlatform.arraySize; i++) perPlatform.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 1;
            qs.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ImportTMPEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return;
            var pkg = Directory.GetDirectories("Library/PackageCache", "com.unity.ugui*").FirstOrDefault();
            if (pkg == null) { Debug.LogError("[FJ] ugui package not found"); return; }
            string path = Path.Combine(pkg, "Package Resources", "TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(path, false);
            AssetDatabase.Refresh();
            Debug.Log("[FJ] Imported TMP Essential Resources");
        }

        /// <summary>Creates dynamic SDF font assets from the OFL fonts and pre-fills them with every glyph the game uses.</summary>
        public static void CreateFonts(string allText)
        {
            string[,] fonts = { { "IBMPlexSansArabic-Regular.ttf", "FJ_Plex_Regular SDF" }, { "IBMPlexSansArabic-Bold.ttf", "FJ_Plex_Bold SDF" } };
            for (int i = 0; i < fonts.GetLength(0); i++)
            {
                var src = AssetDatabase.LoadAssetAtPath<Font>(FJPaths.Fonts + "/" + fonts[i, 0]);
                if (src == null) { Debug.LogError("[FJ] Font missing: " + fonts[i, 0]); continue; }
                string path = FJPaths.FontResources + "/" + fonts[i, 1] + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (existing != null) AssetDatabase.DeleteAsset(path);
                var fa = TMP_FontAsset.CreateFontAsset(src, 72, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                fa.name = fonts[i, 1];
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = fonts[i, 1] + " Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = fonts[i, 1] + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                fa.TryAddCharacters(allText, out string missing);
                if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[FJ] Glyphs missing from " + fonts[i, 0] + ": " + string.Join(" ", missing.Select(c => ((int)c).ToString("X4")).Distinct().Take(40)));
                // keep atlas textures written by TryAddCharacters
                foreach (var t in fa.atlasTextures) if (t != null && !AssetDatabase.Contains(t)) { t.name = fonts[i, 1] + " Atlas+"; AssetDatabase.AddObjectToAsset(t, fa); }
                EditorUtility.SetDirty(fa);
            }
            AssetDatabase.SaveAssets();
            var regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FJPaths.FontResources + "/FJ_Plex_Regular SDF.asset");
            var bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FJPaths.FontResources + "/FJ_Plex_Bold SDF.asset");
            var settingsGuid = AssetDatabase.FindAssets("t:TMP_Settings").FirstOrDefault();
            if (settingsGuid != null && regular != null)
            {
                var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(AssetDatabase.GUIDToAssetPath(settingsGuid));
                var so = new SerializedObject(settings);
                so.FindProperty("m_defaultFontAsset").objectReferenceValue = regular;
                var fb = so.FindProperty("m_fallbackFontAssets");
                if (fb != null && bold != null) { fb.ClearArray(); }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
