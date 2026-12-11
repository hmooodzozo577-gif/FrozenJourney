using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FrozenJourney.EditorTools
{
    /// <summary>
    /// Menu: Frozen Journey > Setup Project / Generate Assets / Build All Scenes / Validate / Build Windows Game.
    /// Also the batch-mode entry points used from the command line:
    ///   Unity.exe -batchmode -projectPath . -executeMethod FrozenJourney.EditorTools.FJMenu.BatchBuildAll -quit
    /// </summary>
    public static class FJMenu
    {
        [MenuItem("Frozen Journey/1. Setup Project", priority = 1)]
        public static void SetupProject() => ProjectSetup.Run();

        [MenuItem("Frozen Journey/2. Generate Assets (textures, materials, meshes, audio, characters, VFX, prefabs)", priority = 2)]
        public static void GenerateAssets()
        {
            AssetFactory.Run();
            ProjectSetup.CreateFonts(CollectGlyphs());
            UIFactory.ResetCache();
            CharacterFactory.Run();
            VFXFactory.Run();
            PrefabFactory.Run();
            PortraitRenderer.Run();
        }

        [MenuItem("Frozen Journey/3. Build All Scenes", priority = 3)]
        public static void BuildAllScenes()
        {
            UIFactory.ResetCache();
            MenuScenesBuilder.BuildMainMenu();
            MenuScenesBuilder.BuildSettings();
            CinematicScenesBuilder.BuildIntro();
            GameplaySceneBuilder.Build();
            MenuScenesBuilder.BuildGameOver();
            CinematicScenesBuilder.BuildVictory();
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(SceneNames.PathOf(SceneNames.MainMenu));
        }

        [MenuItem("Frozen Journey/4. Validate Project", priority = 4)]
        public static void Validate() => ProjectValidator.Run();

        [MenuItem("Frozen Journey/5. Build Windows Game", priority = 5)]
        public static void BuildWindows() => BuildPlayer();

        [MenuItem("Frozen Journey/Rebuild Everything (1-4)", priority = 20)]
        public static void RebuildEverything()
        {
            SetupProject();
            GenerateAssets();
            BuildAllScenes();
            Validate();
        }

        // ---------------------------------------------------------------- batch entry points
        public static void BatchBuildAll() => RunBatch(() => { RebuildEverything(); });
        public static void BatchSetup() => RunBatch(SetupProject);
        public static void BatchScenes() => RunBatch(() => { BuildAllScenes(); Validate(); });
        public static void BatchBuildPlayer() => RunBatch(() => { if (!BuildPlayer()) throw new Exception("Build failed"); });
        public static void BatchEverything() => RunBatch(() => { RebuildEverything(); ShowcaseRenderer.Run(); if (!BuildPlayer()) throw new Exception("Build failed"); });
        public static void BatchRenders() => RunBatch(ShowcaseRenderer.Run);
        public static void BatchRendersAndPlayer() => RunBatch(() => { ShowcaseRenderer.Run(); if (!BuildPlayer()) throw new Exception("Build failed"); });

        static void RunBatch(Action a)
        {
            try { a(); }
            catch (Exception e)
            {
                Debug.LogError("[FJ] Batch step failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- helpers
        public static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = SceneNames.All.Select(s => new EditorBuildSettingsScene(SceneNames.PathOf(s), true)).ToArray();
            Debug.Log("[FJ] Build settings: " + string.Join(", ", SceneNames.All));
        }

        /// <summary>Every character the UI can show: ASCII, punctuation, and all EN/AR strings in their shaped forms.</summary>
        public static string CollectGlyphs()
        {
            var sb = new StringBuilder();
            for (char c = ' '; c <= '~'; c++) sb.Append(c);
            sb.Append("×…–—·«»’“”•%°");
            LocalizationManager.LoadFromCsv(File.ReadAllText(FJPaths.LocalizationResources + "/FJ_Localization.csv"));
            foreach (var key in LocalizationManager.Keys)
            {
                string en = LocalizationManager.GetIn("en", key), ar = LocalizationManager.GetIn("ar", key);
                sb.Append(en).Append(ar).Append(ArabicShaper.ShapeLogical(ar)).Append(ArabicShaper.ShapeLogical(ArabicShaper.StripHarakat(ar)));
            }
            // Full Arabic presentation-form range used by the shaper (so typed or future strings render too).
            for (int c = 0xFE70; c <= 0xFEFC; c++) if (c != 0xFE75) sb.Append((char)c);
            return new string(sb.ToString().Distinct().Where(c => !char.IsControl(c)).ToArray());
        }

        public static bool BuildPlayer()
        {
            ConfigureBuildSettings();
            string dir = Path.GetFullPath("Builds/Windows");
            Directory.CreateDirectory(dir);
            var opts = new BuildPlayerOptions
            {
                scenes = SceneNames.All.Select(SceneNames.PathOf).ToArray(),
                locationPathName = Path.Combine(dir, "FrozenJourney.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            var log = new StringBuilder();
            log.AppendLine("Frozen Journey - Windows build report");
            log.AppendLine("Date (UTC): " + DateTime.UtcNow.ToString("u"));
            log.AppendLine("Unity: " + Application.unityVersion);
            log.AppendLine("Result: " + s.result);
            log.AppendLine("Platform: " + s.platform);
            log.AppendLine("Output: " + s.outputPath);
            log.AppendLine("Total size (bytes): " + s.totalSize);
            log.AppendLine("Build time: " + s.totalTime);
            log.AppendLine("Errors: " + s.totalErrors + "  Warnings: " + s.totalWarnings);
            log.AppendLine("Scenes: " + string.Join(", ", opts.scenes));
            Directory.CreateDirectory("TestingEvidence");
            File.WriteAllText("TestingEvidence/build_report.txt", log.ToString());
            Debug.Log("[FJ] " + log);
            return s.result == BuildResult.Succeeded;
        }
    }

    /// <summary>Renders a portrait of the penguin chick for the HUD (real render of the in-game model).</summary>
    public static class PortraitRenderer
    {
        public static void Run()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var chick = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.Load("Characters/CHR_Penguin_Chick"));
            chick.transform.rotation = Quaternion.Euler(0, 200, 0);
            var light = new GameObject("Key").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.4f; light.color = new Color(1f, 0.96f, 0.9f);
            light.transform.rotation = Quaternion.Euler(30, 150, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.72f);
            var camGo = new GameObject("PortraitCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.fieldOfView = 24;
            cam.transform.position = new Vector3(-0.15f, 0.5f, -1.05f);
            cam.transform.LookAt(new Vector3(0, 0.47f, 0));
            var rt = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            // circular mask
            var px = tex.GetPixels();
            int opaque = 0;
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f));
                    var c = px[y * 256 + x];
                    if (c.a > 0.01f) opaque++;
                    c.a = Mathf.Clamp01(127f - d);
                    if (c.r + c.g + c.b < 0.001f && px[y * 256 + x].a < 0.01f) c = new Color(0.45f, 0.6f, 0.75f, c.a);
                    px[y * 256 + x] = c;
                }
            tex.SetPixels(px); tex.Apply();
            string path = FJPaths.UISprites + "/UI_Portrait_Penguin.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            Debug.Log("[FJ] Portrait rendered (" + opaque + " opaque px before mask).");
        }
    }

    /// <summary>Checks the generated project for missing scripts, broken references, missing strings and glyphs.</summary>
    public static class ProjectValidator
    {
        public static bool Run()
        {
            var sb = new StringBuilder();
            int errors = 0, warnings = 0;
            void Err(string m) { errors++; sb.AppendLine("ERROR   " + m); }
            void Warn(string m) { warnings++; sb.AppendLine("WARNING " + m); }
            void Ok(string m) { sb.AppendLine("OK      " + m); }

            sb.AppendLine("Frozen Journey - project validation " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("Unity " + Application.unityVersion);
            var build = EditorBuildSettings.scenes;
            if (build.Length == 6 && build.Select(b => Path.GetFileNameWithoutExtension(b.path)).SequenceEqual(SceneNames.All)) Ok("Build settings contain the six scenes in order");
            else Err("Build settings scene list is wrong: " + string.Join(",", build.Select(b => b.path)));

            LocalizationManager.LoadFromCsv(File.ReadAllText(FJPaths.LocalizationResources + "/FJ_Localization.csv"));
            Ok("Localization strings: " + LocalizationManager.Count);
            int missingAr = LocalizationManager.Keys.Count(k => string.IsNullOrEmpty(LocalizationManager.GetIn("ar", k)) || LocalizationManager.GetIn("ar", k) == k);
            if (missingAr == 0) Ok("Every string has an Arabic translation"); else Warn(missingAr + " strings have no Arabic text");

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FJPaths.FontResources + "/FJ_Plex_Bold SDF.asset");
            if (font != null)
            {
                string glyphs = FJMenu.CollectGlyphs();
                var missing = glyphs.Where(c => !font.HasCharacter(c, false, true)).ToList();
                if (missing.Count == 0) Ok("Font covers all " + glyphs.Length + " characters used by EN/AR strings");
                else Warn("Font lacks " + missing.Count + " characters: " + string.Join(" ", missing.Take(20).Select(c => ((int)c).ToString("X4"))));
            }
            else Err("Font asset missing");

            var usedKeys = new HashSet<string>();
            foreach (var sceneName in SceneNames.All)
            {
                string path = SceneNames.PathOf(sceneName);
                if (!File.Exists(path)) { Err("Scene missing: " + path); continue; }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int missingScripts = 0, nullRefs = 0, objects = 0;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        objects++;
                        missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        foreach (var mb in t.GetComponents<MonoBehaviour>())
                        {
                            if (mb == null) continue;
                            if (mb is LocalizedText lt && !string.IsNullOrEmpty(lt.key)) usedKeys.Add(lt.key);
                            if (!(mb.GetType().Namespace ?? "").StartsWith("FrozenJourney")) continue;
                            var so = new SerializedObject(mb);
                            var it = so.GetIterator();
                            while (it.NextVisible(true))
                            {
                                if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                                if (it.objectReferenceValue != null || it.objectReferenceInstanceIDValue != 0) continue;
                                if (IsOptional(mb, it.propertyPath)) continue;
                                nullRefs++;
                                Warn($"{sceneName}: {t.name}.{mb.GetType().Name}.{it.propertyPath} is empty");
                            }
                        }
                    }
                if (missingScripts == 0) Ok($"{sceneName}: {objects} objects, no missing scripts, {nullRefs} empty references");
                else Err($"{sceneName}: {missingScripts} missing scripts");
            }
            foreach (var k in usedKeys) if (!LocalizationManager.Has(k) && !k.StartsWith("[")) Err("Scene uses unknown string key: " + k);
            Ok("Scene text keys checked: " + usedKeys.Count);

            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(FJPaths.Resources + "/FJ_AudioLibrary.asset");
            if (lib != null) Ok("Audio library entries: " + lib.entries.Count + (lib.mixer != null ? " (routed through FJ_Mixer)" : " (no mixer)"));
            else Err("Audio library missing");
            var codeIds = new[] { "MUS_MainMenu", "MUS_Intro", "MUS_Exploration", "MUS_Seal", "MUS_Chase", "MUS_Avalanche", "MUS_GameOver", "MUS_Victory",
                "SFX_Penguin_Step_Snow", "SFX_Penguin_Jump", "SFX_Penguin_Land", "SFX_Penguin_SlideLoop", "SFX_Penguin_Peck", "SFX_Penguin_Hurt", "SFX_Fish_Collect",
                "SFX_Seal_Growl", "SFX_Seal_Attack", "SFX_Seal_Defeat", "SFX_Ice_Crack", "SFX_Ice_Break", "SFX_Bear_Roar", "SFX_Bear_Step", "SFX_Rock_Hit",
                "SFX_Snowball_Roll", "SFX_Avalanche_Rumble", "SFX_Avalanche_Impact", "AMB_Wind_Gentle", "AMB_Snowstorm", "SFX_UI_Hover", "SFX_UI_Click",
                "SFX_UI_Pause", "SFX_UI_Resume", "SFX_Victory_Celebrate" };
            if (lib != null) foreach (var id in codeIds) if (lib.Find(id) == null) Err("Audio id not in library: " + id);

            sb.AppendLine($"SUMMARY errors={errors} warnings={warnings}");
            Directory.CreateDirectory("TestingEvidence");
            File.WriteAllText("TestingEvidence/validation_report.txt", sb.ToString());
            Debug.Log("[FJ] Validation finished: errors=" + errors + " warnings=" + warnings + "\n" + sb);
            return errors == 0;
        }

        static bool IsOptional(MonoBehaviour mb, string prop)
        {
            if (prop == "m_Script") return true;
            if (mb is PenguinController && prop == "balance") return true;
            if (prop == "balance") return true;
            if (mb is WorldHealthBar && (prop == "player" || prop == "enemy")) return true;
            if (mb is FallZone && prop == "fallbackSpawn") return true;
            if (mb is CheckpointTrigger && prop == "activatedFx") return true;
            if (mb is FollowTarget && prop == "target") return true;
            if (mb is AvalancheManager && prop.StartsWith("snowballs")) return false;
            if (mb is RTLMirror) return true;
            if (mb is CinematicActor && prop == "animator") return true;
            if (mb is CinematicManager && (prop == "messageLabel" || prop == "messageGroup" || prop.StartsWith("showTargets"))) return true;
            if (mb is UIButtonFX && prop == "focusRing") return false;
            if (mb is HUDController && prop == "energyFrame") return true;
            if (mb is SettingsMenu && prop == "sceneDecor") return true;
            if (mb is ChaseManager && prop == "bearHidePoint") return false;
            if (mb is LocalizedText) return true;
            return false;
        }
    }
}
