using System.Collections.Generic;
using Cinemachine;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using static FrozenJourney.EditorTools.UIFactory;

namespace FrozenJourney.EditorTools
{
    /// <summary>Scenes 03 Intro and 06 Victory: Timeline assets with Cinemachine shot tracks and activation tracks.</summary>
    public static class CinematicScenesBuilder
    {
        // ------------------------------------------------------------ helpers
        static CinemachineVirtualCamera Vcam(Transform parent, string name, Vector3 pos, Transform look, float fov, float noise = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            if (look != null) go.transform.LookAt(look);
            var vc = go.AddComponent<CinemachineVirtualCamera>();
            vc.LookAt = look;
            vc.m_Lens.FieldOfView = fov;
            vc.m_Lens.NearClipPlane = 0.05f;
            vc.m_Lens.FarClipPlane = 4000;
            vc.Priority = 0;
            var comp = vc.AddCinemachineComponent<CinemachineComposer>();
            comp.m_HorizontalDamping = 0.4f; comp.m_VerticalDamping = 0.4f;
            comp.m_ScreenY = 0.55f;
            if (noise > 0)
            {
                var n = vc.AddCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
                n.m_NoiseProfile = AssetDatabase.LoadAssetAtPath<NoiseSettings>("Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_strong.asset");
                n.m_AmplitudeGain = noise; n.m_FrequencyGain = 1f;
            }
            return vc;
        }

        static CinematicActor Keys(GameObject go, CinematicManager clock, bool ground, params (float t, Vector3 p, float yaw)[] keys)
        {
            var a = go.AddComponent<CinematicActor>();
            a.clock = clock;
            a.snapToGround = ground;
            a.animator = go.GetComponentInChildren<Animator>();
            var list = new List<CinematicActor.Key>();
            foreach (var k in keys) list.Add(new CinematicActor.Key { time = k.t, position = k.p, yaw = k.yaw });
            a.keys = list.ToArray();
            return a;
        }

        static (float, Vector3, float) K(float t, float x, float y, float z, float yaw = 0) => (t, new Vector3(x, y, z), yaw);

        static TimelineAsset NewTimeline(string name)
        {
            string path = FJPaths.Cinematics + "/" + name + ".playable";
            if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(path) != null) AssetDatabase.DeleteAsset(path);
            var tl = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(tl, path);
            return tl;
        }

        static void Shot(CinemachineTrack track, PlayableDirector dir, CinemachineVirtualCamera cam, float start, float end)
        {
            var clip = track.CreateClip<CinemachineShot>();
            clip.start = start;
            clip.duration = end - start;
            clip.displayName = cam.name;
            var shot = (CinemachineShot)clip.asset;
            shot.DisplayName = cam.name;
            var exposed = GUID.Generate().ToString();
            shot.VirtualCamera.exposedName = exposed;
            dir.SetReferenceValue(exposed, cam);
        }

        static void Activation(TimelineAsset tl, PlayableDirector dir, GameObject target, string name, float start, float end)
        {
            var track = tl.CreateTrack<ActivationTrack>(null, name);
            var clip = track.CreateDefaultClip();
            clip.start = start; clip.duration = end - start;
            track.postPlaybackState = ActivationTrack.PostPlaybackState.LeaveAsIs;
            dir.SetGenericBinding(track, target);
        }

        static Vector3 G(float x, float z) { var p = new Vector3(x, 0, z); p.y = SceneKit.GroundHeight(p); return p; }

        // ================================================================ INTRO
        public static void BuildIntro()
        {
            if (SceneKit.IsProtected(SceneNames.Intro)) return;
            var scene = SceneKit.New();
            var set = MenuScenesBuilder.SnowSet("IntroSet", new Color(0.92f, 0.94f, 1f), 1f, new Vector3(12, 200, 0), "MAT_Sky_Storm", 0.006f, "VP_Intro", 41);
            var sun = RenderSettings.sun;
            var cam = SceneKit.MainCamera(new Vector3(-28, 16, -38), new Vector3(15, 30, 0), 35, true);
            var brain = cam.GetComponent<CinemachineBrain>();

            var cin = new GameObject("Cinematic");
            var dir = cin.AddComponent<PlayableDirector>();
            dir.playOnAwake = false;
            var mgr = cin.AddComponent<CinematicManager>();
            mgr.director = dir;
            mgr.duration = 37.5f;
            mgr.nextScene = SceneNames.Gameplay;

            // Actors
            var adults = new GameObject("Family_Adults");
            var a = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Penguin_Adult_A"), G(0, -6), Quaternion.identity, Vector3.one, adults.transform);
            var b = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Penguin_Adult_B"), G(0.8f, -8.5f), Quaternion.identity, Vector3.one, adults.transform);
            var chick = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Penguin_Chick"), G(-0.5f, -7.5f), Quaternion.identity, Vector3.one);
            chick.name = "Chick";
            Keys(a, mgr, true, K(0, 0, 0, -6), K(15, 0, 0, 6), K(18.5f, 2, 0, 14, 20));
            Keys(b, mgr, true, K(0, 0.8f, 0, -8.5f), K(15, 0.8f, 0, 3.5f), K(18.5f, 3, 0, 12, 25));
            var ca = Keys(chick, mgr, true, K(0, -0.5f, 0, -7.5f), K(15, -0.5f, 0, 4.5f), K(16.2f, -1.2f, 0, 3.6f, 200), K(19.5f, -1.2f, 0, 3.6f, 180),
                K(25.5f, -1.2f, 0, 3.6f, 180), K(27.5f, -1.2f, 0, 3.6f, 90), K(30, -1.2f, 0, 3.6f, 0), K(34, -1.2f, 0, 3.6f, 0), K(37.5f, -1.1f, 0, 6.2f, 0));
            ca.animKeys = new[]
            {
                new CinematicActor.AnimKey { time = 15.1f, parameter = "Hurt", type = 0 },
                new CinematicActor.AnimKey { time = 19.4f, parameter = "SadSit", type = 1 },
                new CinematicActor.AnimKey { time = 25.6f, parameter = "SadSit", type = 2 },
            };
            var chickHead = new GameObject("ChickLook"); chickHead.transform.SetParent(chick.transform, false); chickHead.transform.localPosition = new Vector3(0, 0.4f, 0);
            var familyLook = new GameObject("FamilyLook"); familyLook.transform.SetParent(a.transform, false); familyLook.transform.localPosition = new Vector3(0, 0.6f, -1.5f);
            var mountainLook = new GameObject("MountainLook"); mountainLook.transform.position = new Vector3(30, 250, 620);

            // Cameras
            var cams = new GameObject("Shots").transform;
            var s1 = Vcam(cams, "CM_Intro_S01", new Vector3(-28, 16, -38), familyLook.transform, 35);
            Keys(s1.gameObject, mgr, false, K(0, -28, 16, -38), K(5.5f, -23, 13.5f, -31));
            var s2 = Vcam(cams, "CM_Intro_S02", new Vector3(5, 0.9f, -6), chickHead.transform, 45);
            Keys(s2.gameObject, mgr, false, K(5, 4.5f, 0.9f, -5.5f), K(10.5f, 4.5f, 0.9f, -0.5f));
            var s3 = Vcam(cams, "CM_Intro_S03", new Vector3(-2.5f, 0.5f, 7.5f), familyLook.transform, 50, 0.6f);
            Keys(s3.gameObject, mgr, false, K(10.5f, -2.6f, 0.45f, 8.2f), K(15, -1.9f, 0.5f, 7.3f));
            var s4 = Vcam(cams, "CM_Intro_S04", new Vector3(5, 1.2f, 1), chickHead.transform, 55, 2.4f);
            Keys(s4.gameObject, mgr, false, K(15, 5, 1.2f, 1), K(19.5f, 4.2f, 1.1f, 1.8f));
            var s5 = Vcam(cams, "CM_Intro_S05", new Vector3(-1.2f, 12, 3.4f), chickHead.transform, 40);
            Keys(s5.gameObject, mgr, false, K(19.5f, -1.1f, 13, 3.3f), K(24, -1.2f, 11.5f, 3.45f));
            var s6 = Vcam(cams, "CM_Intro_S06", new Vector3(-1.2f, 1.1f, 1.4f), chickHead.transform, 42);
            var orbit = new List<(float, Vector3, float)>();
            for (int i = 0; i <= 6; i++)
            {
                float tk = 24 + i * 1.25f;
                float ang = Mathf.Deg2Rad * (180 + i * 30);
                orbit.Add((tk, new Vector3(-1.2f + Mathf.Sin(ang) * 2.2f, 1.1f, 3.6f + Mathf.Cos(ang) * 2.2f), 0));
            }
            Keys(s6.gameObject, mgr, false, orbit.ToArray());
            var s7 = Vcam(cams, "CM_Intro_S07", new Vector3(-0.7f, 0.9f, 2.2f), mountainLook.transform, 35);
            Keys(s7.gameObject, mgr, false, K(30, -0.6f, 1.0f, 2.1f), K(35, -0.7f, 0.75f, 2.3f));
            var s8 = Vcam(cams, "CM_Intro_S08", new Vector3(-1.2f, 1.95f, -0.8f), chickHead.transform, 55);
            Keys(s8.gameObject, mgr, false, K(33, -1.2f, 2.0f, -0.6f), K(37.5f, -1.1f, 1.95f, 1.9f));

            // Weather
            var storm = SceneKit.Place(VFXFactory.Load("VFX_Snowstorm"), Vector3.zero, Quaternion.identity, Vector3.one);
            var sf = storm.AddComponent<FollowTarget>(); sf.offset = new Vector3(-12, 4, 6);
            var env = cin.AddComponent<CinematicEnvironment>();
            env.clock = mgr;
            env.sun = sun;
            env.volume = Object.FindFirstObjectByType<UnityEngine.Rendering.Volume>();
            env.stormSystems = new[] { storm.GetComponent<ParticleSystem>() };
            env.stormMaxRates = new[] { 1400f };
            env.storm = Curve((0, 0), (8, 0.05f), (13, 0.8f), (15, 1f), (19.5f, 1f), (23, 0.15f), (28, 0f));
            env.fog = Curve((0, 0.006f), (10, 0.012f), (15, 0.045f), (17, 0.07f), (19.5f, 0.03f), (23, 0.012f), (30, 0.004f), (37.5f, 0.0025f));
            env.exposure = Curve((0, 0f), (12, -0.4f), (15.2f, 0.9f), (17, 0.4f), (21, -0.3f), (26, 0f), (32, 0.2f));
            env.sunIntensity = Curve((0, 1.0f), (14, 0.35f), (22, 0.45f), (28, 1.2f), (32, 1.8f), (37.5f, 1.5f));
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(new Color(0.9f, 0.93f, 1f), 0), new GradientColorKey(new Color(0.75f, 0.8f, 0.9f), 0.45f), new GradientColorKey(new Color(1f, 0.82f, 0.58f), 0.8f), new GradientColorKey(new Color(1f, 0.88f, 0.7f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            env.sunColor = grad;
            env.windVolume = Curve((0, 0.3f), (10, 0.6f), (15, 1.3f), (19.5f, 1.0f), (24, 0.35f), (37.5f, 0.25f));
            env.windLoop = "AMB_Snowstorm";
            var shaft = new GameObject("GoldenLight"); shaft.transform.position = new Vector3(30, 200, 560);
            var sl = shaft.AddComponent<Light>(); sl.type = LightType.Point; sl.range = 300; sl.intensity = 0f; sl.color = new Color(1f, 0.8f, 0.5f);

            // Timeline
            var tl = NewTimeline("TL_Intro");
            var cmTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras");
            dir.SetGenericBinding(cmTrack, brain);
            Shot(cmTrack, dir, s1, 0, 5);
            Shot(cmTrack, dir, s2, 5, 10.5f);
            Shot(cmTrack, dir, s3, 10.5f, 15);
            Shot(cmTrack, dir, s4, 15, 19.5f);
            Shot(cmTrack, dir, s5, 19.5f, 24);
            Shot(cmTrack, dir, s6, 24, 31.5f);
            Shot(cmTrack, dir, s7, 30, 35);
            Shot(cmTrack, dir, s8, 33, 37.5f);
            Activation(tl, dir, adults, "Family (lost in the storm)", 0, 18.5f);
            Activation(tl, dir, storm, "Snowstorm", 8, 24);
            dir.playableAsset = tl;
            EditorUtility.SetDirty(tl);

            // Subtitles (timing from VO_Intro_EN.srt) and timed cues
            mgr.subtitles = new[]
            {
                new CinematicManager.SubtitleCue { key = "VO_INTRO_01", start = 3f, end = 6f },
                new CinematicManager.SubtitleCue { key = "VO_INTRO_02", start = 6f, end = 10.5f },
                new CinematicManager.SubtitleCue { key = "VO_INTRO_03", start = 11.5f, end = 15f },
                new CinematicManager.SubtitleCue { key = "VO_INTRO_04", start = 15f, end = 18.5f },
                new CinematicManager.SubtitleCue { key = "VO_INTRO_05", start = 20f, end = 23.5f },
                new CinematicManager.SubtitleCue { key = "VO_INTRO_06", start = 24f, end = 29.5f },
            };
            mgr.events = new[]
            {
                new CinematicManager.TimedEvent { time = 0f, action = "music", arg = "MUS_Intro" },
                new CinematicManager.TimedEvent { time = 6.2f, action = "sfx", arg = "SFX_Penguin_Step_Snow" },
                new CinematicManager.TimedEvent { time = 15.1f, action = "sfx", arg = "SFX_Penguin_Hurt" },
                new CinematicManager.TimedEvent { time = 20.5f, action = "sfx", arg = "SFX_Penguin_Sad" },
                new CinematicManager.TimedEvent { time = 34f, action = "show", arg = "TitleCard" },
                new CinematicManager.TimedEvent { time = 36.8f, action = "hide", arg = "TitleCard" },
            };

            // UI
            var canvas = Canvas("CinematicUI", 10);
            var t = canvas.transform;
            Img(t, "LetterboxTop", null, Color.black, new Vector2(0.5f, 1), Vector2.zero, new Vector2(1920, 90), false, new Vector2(0.5f, 1)).rectTransform.anchorMin = new Vector2(0, 1);
            var top = t.Find("LetterboxTop") as RectTransform; top.anchorMax = new Vector2(1, 1); top.sizeDelta = new Vector2(0, 90);
            var bot = Img(t, "LetterboxBottom", null, Color.black, new Vector2(0.5f, 0), Vector2.zero, new Vector2(1920, 90), false, new Vector2(0.5f, 0)).rectTransform;
            bot.anchorMin = new Vector2(0, 0); bot.anchorMax = new Vector2(1, 0); bot.sizeDelta = new Vector2(0, 90);
            BuildSubtitleAndSkip(t, mgr);
            var title = At(t, "TitleCard", new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1200, 360));
            Img(title, "Logo", S("LOGO_FJ_Mark"), Color.white, new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(240, 160));
            var tt = Text(title, "Title", "GAME_TITLE", 104, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1200, 120), true);
            tt.outlineWidth = 0.12f; tt.outlineColor = new Color32(20, 40, 63, 200);
            var st = Text(title, "Subtitle", "GAME_SUBTITLE", 40, Frost, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(1000, 50), true);
            st.characterSpacing = 16;
            title.gameObject.SetActive(false);
            mgr.showTargets = new[] { title.gameObject };
            EventSystem();
            SceneKit.Save(scene, SceneNames.Intro);
        }

        static void BuildSubtitleAndSkip(Transform t, CinematicManager mgr)
        {
            var sub = At(t, "Subtitles", new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(1500, 130), new Vector2(0.5f, 0));
            var sg = sub.gameObject.AddComponent<CanvasGroup>();
            var bg = Img(sub, "Bg", S("UI_Pill"), A(Midnight, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 120), true);
            var label = Text(sub, "Text", "VO_INTRO_01", 36, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1420, 116), false, false);
            label.text = string.Empty;
            mgr.subtitleLabel = label; mgr.subtitleGroup = sg;
            var skip = At(t, "Skip", new Vector2(1, 0), new Vector2(-50, 30), new Vector2(520, 56), new Vector2(1, 0));
            var skg = skip.gameObject.AddComponent<CanvasGroup>();
            var m = skip.gameObject.AddComponent<RTLMirror>(); m.reverseLayout = false; m.flipFillOrigin = false;
            Img(skip, "RingBg", S("UI_Ring"), A(Snow, 0.3f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(48, 48));
            var ring = Img(skip, "Ring", S("UI_Ring"), Gold, new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(48, 48));
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = 2; ring.fillAmount = 0; ring.preserveAspect = false;
            var lt = Text(skip, "Label", "INTRO_SKIP", 22, Snow, TextAlignmentOptions.Right, new Vector2(1, 0.5f), new Vector2(-66, 0), new Vector2(440, 44), false, true, false, new Vector2(1, 0.5f));
            var lm = lt.gameObject.AddComponent<RTLMirror>(); lm.reverseLayout = false; lm.flipFillOrigin = false;
            mgr.skipRing = ring; mgr.skipGroup = skg;
            var msg = At(t, "Message", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1500, 160));
            mgr.messageGroup = msg.gameObject.AddComponent<CanvasGroup>();
            var mt = Text(msg, "Text", "VIC_QUOTE", 56, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 150), true, false);
            mt.text = string.Empty; mt.fontStyle = FontStyles.Italic;
            mt.outlineWidth = 0.1f; mt.outlineColor = new Color32(20, 40, 63, 180);
            mgr.messageLabel = mt;
        }

        static AnimationCurve Curve(params (float t, float v)[] keys)
        {
            var c = new AnimationCurve();
            foreach (var k in keys) c.AddKey(new Keyframe(k.t, k.v));
            for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); }
            return c;
        }

        // ================================================================ VICTORY
        public static void BuildVictory()
        {
            if (SceneKit.IsProtected(SceneNames.Victory)) return;
            var scene = SceneKit.New();
            var set = MenuScenesBuilder.SnowSet("SummitSet", new Color(1f, 0.8f, 0.58f), 1.5f, new Vector3(7, 160, 0), "MAT_Sky_Warm", 0.0025f, "VP_Warm", 51);
            var cam = SceneKit.MainCamera(new Vector3(0.6f, 0.7f, -10), new Vector3(5, 0, 0), 45, true);
            var brain = cam.GetComponent<CinemachineBrain>();
            var motes = SceneKit.Place(VFXFactory.Load("VFX_Snow_Victory"), new Vector3(0, 2, 4), Quaternion.identity, Vector3.one);
            var glow = new GameObject("WarmFill"); glow.transform.position = new Vector3(0.5f, 3, 5);
            var gl = glow.AddComponent<Light>(); gl.type = LightType.Point; gl.range = 14; gl.intensity = 2f; gl.color = new Color(1f, 0.8f, 0.55f);

            var cin = new GameObject("Cinematic");
            var dir = cin.AddComponent<PlayableDirector>(); dir.playOnAwake = false;
            var mgr = cin.AddComponent<CinematicManager>();
            mgr.director = dir; mgr.duration = 22f; mgr.allowSkip = true; mgr.nextScene = "";

            var a = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Penguin_Adult_A"), G(-0.5f, 6), Quaternion.Euler(0, 180, 0), Vector3.one);
            var b = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Penguin_Adult_B"), G(0.9f, 6.4f), Quaternion.Euler(0, 190, 0), Vector3.one);
            var chick = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Penguin_Chick"), G(0, -8), Quaternion.identity, Vector3.one);
            chick.name = "Chick";
            var ka = Keys(a, mgr, true, K(0, -0.5f, 0, 6, 160), K(4, -0.5f, 0, 6, 160), K(6, -0.5f, 0, 6, 180), K(10.5f, -0.4f, 0, 5.4f, 180), K(22, -0.4f, 0, 5.4f, 175));
            var kb = Keys(b, mgr, true, K(0, 0.9f, 0, 6.4f, 210), K(4.5f, 0.9f, 0, 6.4f, 210), K(6.5f, 0.9f, 0, 6.4f, 190), K(10.5f, 0.7f, 0, 5.8f, 195), K(22, 0.7f, 0, 5.8f, 195));
            var kc = Keys(chick, mgr, true, K(0, 0, 0, -8), K(6.5f, 0, 0, 1.2f), K(7.2f, 0, 0, 1.4f), K(10.4f, 0.1f, 0, 4.4f, 0), K(22, 0.1f, 0, 4.4f, 0));
            kc.animKeys = new[]
            {
                new CinematicActor.AnimKey { time = 7.0f, parameter = "Victory", type = 0 },
                new CinematicActor.AnimKey { time = 10.4f, parameter = "Reunion", type = 1 },
            };
            ka.animKeys = new[] { new CinematicActor.AnimKey { time = 7.2f, parameter = "Victory", type = 0 }, new CinematicActor.AnimKey { time = 10.4f, parameter = "Reunion", type = 1 } };
            kb.animKeys = new[] { new CinematicActor.AnimKey { time = 7.4f, parameter = "Victory", type = 0 }, new CinematicActor.AnimKey { time = 10.6f, parameter = "Reunion", type = 1 } };
            var chickLook = new GameObject("ChickLook"); chickLook.transform.SetParent(chick.transform, false); chickLook.transform.localPosition = new Vector3(0, 0.4f, 0);
            var familyLook = new GameObject("FamilyLook"); familyLook.transform.position = G(0.2f, 5.6f) + Vector3.up * 0.8f;
            var cams = new GameObject("Shots").transform;
            var v1 = Vcam(cams, "CM_Victory_Approach", new Vector3(0.6f, 0.6f, -10), chickLook.transform, 45);
            Keys(v1.gameObject, mgr, false, K(0, 0.7f, 0.65f, -10.2f), K(4, 0.7f, 0.7f, -5.2f));
            var v2 = Vcam(cams, "CM_Victory_FamilyReveal", new Vector3(-6, 2.5f, -3), familyLook.transform, 40);
            Keys(v2.gameObject, mgr, false, K(4, -6, 2.4f, -3), K(7, -5.2f, 2.0f, -1.5f));
            var v3 = Vcam(cams, "CM_Victory_Jump", new Vector3(2.4f, 0.8f, 1.5f), chickLook.transform, 42);
            Keys(v3.gameObject, mgr, false, K(7, 2.6f, 0.8f, 0.6f), K(10.5f, 2.3f, 0.85f, 2.6f));
            var v4 = Vcam(cams, "CM_Victory_Reunion", new Vector3(1.8f, 1.2f, 3), familyLook.transform, 38);
            Keys(v4.gameObject, mgr, false, K(10.5f, 1.9f, 1.0f, 2.4f), K(15, 1.6f, 1.15f, 2.9f));
            // Final wide shot: pull back over the family and tilt up to the sunlit mountain.
            var vista = new GameObject("VistaLook"); vista.transform.position = new Vector3(8, 40, 160);
            var v5 = Vcam(cams, "CM_Victory_Wide", new Vector3(3, 2, 0), familyLook.transform, 45);
            Keys(v5.gameObject, mgr, false, K(14, 2.2f, 1.4f, 0.8f), K(18, -1.5f, 2.6f, -6), K(22, -3, 3.4f, -12));
            var v5b = Vcam(cams, "CM_Victory_Vista", new Vector3(-3, 3.4f, -12), vista.transform, 50);
            Keys(v5b.gameObject, mgr, false, K(17, -2.5f, 3.0f, -10), K(22, -3, 3.6f, -13));

            var tl = NewTimeline("TL_Victory");
            var cmTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras");
            dir.SetGenericBinding(cmTrack, brain);
            Shot(cmTrack, dir, v1, 0, 4);
            Shot(cmTrack, dir, v2, 4, 7);
            Shot(cmTrack, dir, v3, 7, 10.5f);
            Shot(cmTrack, dir, v4, 10.5f, 15.5f);
            Shot(cmTrack, dir, v5, 14, 18.5f);
            Shot(cmTrack, dir, v5b, 16.5f, 22);
            Activation(tl, dir, motes, "Victory motes", 9, 22);
            dir.playableAsset = tl;
            EditorUtility.SetDirty(tl);
            mgr.events = new[]
            {
                new CinematicManager.TimedEvent { time = 4.2f, action = "sfx", arg = "SFX_Penguin_Happy" },
                new CinematicManager.TimedEvent { time = 7.0f, action = "sfx", arg = "SFX_Victory_Celebrate" },
                new CinematicManager.TimedEvent { time = 10.5f, action = "sfx", arg = "SFX_Penguin_Happy" },
                new CinematicManager.TimedEvent { time = 15.5f, action = "message", arg = "VIC_QUOTE" },
            };

            var canvas = Canvas("VictoryUI", 10);
            var t = canvas.transform;
            BuildSubtitleAndSkip(t, mgr);
            var vc = canvas.gameObject.AddComponent<VictoryController>();
            vc.cinematic = mgr;
            var results = Stretch(t, "ResultsPanel");
            vc.resultsGroup = results.gameObject.AddComponent<CanvasGroup>();
            var panel = Panel(results, "Panel", new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(820, 560), 0.85f);
            Img(panel.transform, "Icon", Icon("Victory"), Gold, new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(54, 54));
            Text(panel.transform, "Title", "VIC_TITLE", 54, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -116), new Vector2(760, 64), true);
            Text(panel.transform, "Complete", "VIC_COMPLETE", 26, Frost, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -164), new Vector2(760, 36), true, true, true);
            string[] labels = { "VIC_TIME", "VIC_FISH", "VIC_HEALTH", "VIC_RETRIES" };
            var vals = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                float y = -214 - i * 50;
                var l = Text(panel.transform, "Stat_" + labels[i], labels[i], 26, Mist, TextAlignmentOptions.Left, new Vector2(0.5f, 1), new Vector2(-300, y), new Vector2(380, 44), false, true, false, new Vector2(0, 0.5f));
                var lm = l.gameObject.AddComponent<RTLMirror>(); lm.reverseLayout = false; lm.flipFillOrigin = false;
                vals[i] = Text(panel.transform, "Value_" + labels[i], "0", 28, Snow, TextAlignmentOptions.Right, new Vector2(0.5f, 1), new Vector2(300, y), new Vector2(240, 44), true, false, false, new Vector2(1, 0.5f), false);
                var vm = vals[i].gameObject.AddComponent<RTLMirror>(); vm.reverseLayout = false; vm.flipFillOrigin = false;
            }
            vc.timeValue = vals[0]; vc.fishValue = vals[1]; vc.healthValue = vals[2]; vc.retriesValue = vals[3];
            vc.playAgain = Button(panel.transform, "PlayAgain", "VIC_PLAY_AGAIN", true, new Vector2(0.5f, 0), new Vector2(-260, 60), new Vector2(240, 70), Icon("Restart"), 24);
            vc.menu = Button(panel.transform, "Menu", "VIC_MENU", false, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(240, 70), Icon("Home"), 24);
            vc.credits = Button(panel.transform, "Credits", "VIC_CREDITS", false, new Vector2(0.5f, 0), new Vector2(260, 60), new Vector2(240, 70), Icon("Victory"), 24);
            vc.resultsPanel = results.gameObject;
            var cred = Stretch(t, "CreditsPanel");
            cred.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.09f, 0.6f);
            MenuScenesBuilder.BuildCreditsPanel(cred, out var back);
            vc.creditsBack = back;
            vc.creditsPanel = cred.gameObject;
            EventSystem();
            SceneKit.Save(scene, SceneNames.Victory);
        }
    }
}
