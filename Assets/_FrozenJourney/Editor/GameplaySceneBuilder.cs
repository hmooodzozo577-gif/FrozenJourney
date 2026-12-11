using Cinemachine;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FrozenJourney.EditorTools
{
    /// <summary>Scene 04 — Gameplay: systems, player, camera rig, level, encounters, HUD and pause menu.</summary>
    public static class GameplaySceneBuilder
    {
        public static void Build()
        {
            if (SceneKit.IsProtected(SceneNames.Gameplay)) { Debug.LogWarning("[FJ] Gameplay is labelled FJ_Final; skipped."); return; }
            var scene = SceneKit.New();
            var lv = new LevelBuilder();

            // ---------------- lighting
            var lighting = SceneKit.Group("Lighting");
            var sun = SceneKit.Sun(new Vector3(24, 200, 0), new Color(1f, 0.95f, 0.88f), 1.35f);
            sun.transform.SetParent(lighting.transform, true);
            SceneKit.Atmosphere("MAT_Sky_Cold", new Color(0.78f, 0.85f, 0.93f), 0.0018f, new Color(0.62f, 0.72f, 0.86f), new Color(0.56f, 0.63f, 0.73f), new Color(0.42f, 0.47f, 0.55f));
            SceneKit.GlobalVolume("VP_Gameplay").transform.SetParent(lighting.transform, true);

            // ---------------- level
            var level = SceneKit.Group("Level");
            lv.Build(level.transform);
            var enc = level.transform.Find("--- Encounters ---");

            // ---------------- systems
            var sys = new GameObject("GameSystems");
            var gm = sys.AddComponent<GameManager>();
            sys.AddComponent<GameStateManager>();
            sys.AddComponent<CheckpointManager>();
            var pm = sys.AddComponent<ProgressionManager>();
            var dt = sys.AddComponent<DistanceTracker>();
            dt.route = lv.route;
            pm.sun = sun;
            Color sunWarm = new Color(1f, 0.95f, 0.88f), sunCold = new Color(0.86f, 0.9f, 1f);
            pm.regions = new[]
            {
                new RegionInfo { id = "R01", objectiveKey = "OBJ_R01", startDistance = 0, music = "MUS_Exploration", fogDensity = 0.0018f, sunColor = sunWarm, sunIntensity = 1.35f },
                new RegionInfo { id = "R02", objectiveKey = "OBJ_R02", startDistance = lv.r02, music = "", fogDensity = 0.0022f, sunColor = sunWarm, sunIntensity = 1.25f },
                new RegionInfo { id = "R03", objectiveKey = "OBJ_R03", startDistance = lv.r03, music = "", fogDensity = 0.002f, sunColor = new Color(0.95f, 0.96f, 1f), sunIntensity = 1.3f },
                new RegionInfo { id = "R04", objectiveKey = "OBJ_R04", startDistance = lv.r04, music = "", fogDensity = 0.0026f, sunColor = sunCold, sunIntensity = 1.15f },
                new RegionInfo { id = "R05", objectiveKey = "OBJ_R01", startDistance = lv.r05, music = "", fogDensity = 0.0034f, sunColor = sunCold, sunIntensity = 1.0f },
                new RegionInfo { id = "R06", objectiveKey = "OBJ_R06", startDistance = lv.r06, music = "", fogDensity = 0.0022f, sunColor = new Color(1f, 0.9f, 0.8f), sunIntensity = 1.05f },
            };

            // ---------------- player
            var spawnPos = lv.At(3, 0, 0.05f);
            var player = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Penguin_Player"), spawnPos, lv.Facing(3), Vector3.one);
            player.name = "Player_Penguin";
            gm.player = player.GetComponent<PenguinController>();
            dt.target = player.transform;

            // ---------------- encounters
            var tut = new GameObject("TutorialManager"); tut.transform.SetParent(enc, false);
            var tm = tut.AddComponent<TutorialManager>();
            tm.practiceTargets = lv.practice;
            tm.steps = new[]
            {
                new TutorialManager.Step { type = TutorialManager.StepType.Move, showAtDistance = 0.3f, titleKey = "HOW_MOVE_TITLE", bodyKey = "HOW_MOVE_BODY", keyLabel = "W" },
                new TutorialManager.Step { type = TutorialManager.StepType.Strafe, showAtDistance = 8f, titleKey = "TUT_STRAFE_TITLE", bodyKey = "TUT_STRAFE_BODY", keyLabel = "A  D" },
                new TutorialManager.Step { type = TutorialManager.StepType.Jump, showAtDistance = 20f, titleKey = "HOW_JUMP_TITLE", bodyKey = "HOW_JUMP_BODY", keyLabel = "Space" },
                new TutorialManager.Step { type = TutorialManager.StepType.Bars, showAtDistance = 40f, titleKey = "TUT_BARS_TITLE", bodyKey = "TUT_BARS_BODY", keyLabel = "HP" },
                new TutorialManager.Step { type = TutorialManager.StepType.Slide, showAtDistance = 56f, titleKey = "HOW_SLIDE_TITLE", bodyKey = "HOW_SLIDE_BODY", keyLabel = "Shift" },
                new TutorialManager.Step { type = TutorialManager.StepType.Fish, showAtDistance = 82f, titleKey = "HOW_FISH_TITLE", bodyKey = "HOW_FISH_BODY", keyLabel = "+25" },
                new TutorialManager.Step { type = TutorialManager.StepType.Peck, showAtDistance = 100f, titleKey = "HOW_PECK_TITLE", bodyKey = "TUT_PECK_BODY", keyLabel = "E" },
            };
            foreach (var s in new[] { 88f, 92f, 96f }) lv.AddFish(s, 0);

            // Seals
            var g1 = lv.Gate(lv.gate1, "Seal1", "Gate_Seal1");
            var seal1 = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Seal"), lv.At(lv.seal1, 0), lv.Facing(lv.seal1, true), Vector3.one, enc);
            seal1.name = "Seal_01"; var sc1 = seal1.GetComponent<SealController>(); sc1.encounterId = "Seal1"; sc1.gate = g1;
            lv.AddFish(135, -2); lv.AddFish(140, 2); lv.AddFish(185, 0); lv.AddFish(190, 0);
            lv.AddFish(lv.lake1End + 5, 0);
            var g2 = lv.Gate(lv.gate2, "Seal2", "Gate_Seal2");
            var seal2 = SceneKit.Place(PrefabFactory.Load("Characters/CHR_Seal"), lv.At(lv.seal2, 0), lv.Facing(lv.seal2, true), Vector3.one, enc);
            seal2.name = "Seal_02"; var sc2 = seal2.GetComponent<SealController>(); sc2.encounterId = "Seal2"; sc2.gate = g2;
            sc2.recoverSeconds = 1.5f;
            lv.AddFish(lv.seal2 - 18, -2); lv.AddFish(lv.seal2 - 14, 2);
            lv.AddFish(lv.gate2 + 10, 0); lv.AddFish(lv.gate2 + 15, 2); lv.AddFish(lv.gate2 + 20, -2);

            // Checkpoint before the chase
            var cp = SceneKit.Place(PrefabFactory.Load("Gameplay/PROP_Checkpoint_01"), lv.At(lv.checkpoint, 0), lv.Facing(lv.checkpoint), Vector3.one, enc);
            cp.GetComponent<CheckpointTrigger>().checkpointId = "CP_BeforeBear";

            // Chase
            var chaseGo = new GameObject("ChaseManager"); chaseGo.transform.SetParent(enc, false);
            var chase = chaseGo.AddComponent<ChaseManager>();
            chase.startDistance = lv.chaseStart; chase.escapeDistance = lv.escape;
            var hide = new GameObject("BearHidePoint"); hide.transform.SetParent(chaseGo.transform, false);
            hide.transform.position = lv.At(lv.chaseStart - 4, -12);
            chase.bearHidePoint = hide.transform;
            var bear = SceneKit.Place(PrefabFactory.Load("Characters/CHR_PolarBear"), hide.transform.position, lv.Facing(lv.chaseStart), Vector3.one, chaseGo.transform);
            bear.name = "PolarBear";
            chase.bear = bear.GetComponent<PolarBearController>();
            var rocks = SceneKit.Group("ChaseRocks").transform; rocks.SetParent(chaseGo.transform, false);
            for (int j = 0; j < LevelBuilder.RockLat.Length; j++)
            {
                float s = lv.RockS(j);
                if (s > lv.escape - 8) break;
                float scale = 1.6f + (j % 3) * 0.15f;
                var r = new GameObject("ChaseRock_" + (j + 1).ToString("00"));
                r.transform.SetParent(rocks, false);
                r.transform.position = lv.At(s, LevelBuilder.RockLat[j], -0.2f);
                var trig = r.AddComponent<SphereCollider>(); trig.isTrigger = true; trig.radius = 1.15f * scale; trig.center = new Vector3(0, 0.75f * scale, 0);
                r.AddComponent<ChaseObstacle>();
                r.layer = LayerMask.NameToLayer(FJLayers.Props);
                SceneKit.Place(PrefabFactory.Load("Environment/ENV_Boulder_Snow_01"), r.transform.position, Quaternion.Euler(0, j * 47, 0), Vector3.one * scale, r.transform);
                if (j % 2 == 0 && j + 1 < LevelBuilder.RockLat.Length)
                {
                    float next = LevelBuilder.RockLat[j + 1];
                    lv.AddFish(s + 5.5f, next > 0 ? next - 3.6f : next + 3.6f);
                }
            }
            lv.AddFish(lv.chaseStart + 4, 0); lv.AddFish(lv.chaseStart + 8, 2);

            // Avalanche
            var avaGo = new GameObject("AvalancheManager"); avaGo.transform.SetParent(enc, false);
            var ava = avaGo.AddComponent<AvalancheManager>();
            ava.startDistance = lv.avaStart; ava.maxSpawnDistance = lv.avaGate + 8; ava.laneLimit = 4.5f;
            ava.snowballs = new SnowballController[3];
            for (int i = 0; i < 3; i++)
            {
                var b = SceneKit.Place(PrefabFactory.Load("Gameplay/ENV_Snowball_01"), lv.At(lv.avaGate + 20, 0, 2), Quaternion.identity, Vector3.one, avaGo.transform);
                b.name = "Snowball_" + (i + 1);
                ava.snowballs[i] = b.GetComponent<SnowballController>();
            }
            var lane = SceneKit.Place(PrefabFactory.Load("Gameplay/FX_LaneWarning"), Vector3.zero, Quaternion.identity, Vector3.one, avaGo.transform);
            ava.laneWarning = lane.GetComponent<LaneWarning>();
            var src = new GameObject("AvalancheSource"); src.transform.SetParent(avaGo.transform, false);
            src.transform.position = lv.At(lv.avaGate + 40, 0, 12);
            ava.avalancheSource = src.transform;
            lv.Gate(lv.avaGate, "Avalanche", "Gate_Avalanche");
            lv.AddFish(lv.avaStart + 15, 0); lv.AddFish(lv.avaStart + 55, 0);

            // Summit / finish
            var fin = new GameObject("FinishTrigger"); fin.transform.SetParent(enc, false);
            fin.transform.SetPositionAndRotation(lv.At(lv.finish, 0, 1.5f), lv.Facing(lv.finish));
            var fbc = fin.AddComponent<BoxCollider>(); fbc.isTrigger = true; fbc.size = new Vector3(16, 4, 3);
            fin.AddComponent<FinishTrigger>();
            fin.layer = LayerMask.NameToLayer(FJLayers.Trigger);
            var beacon = new GameObject("SummitBeacon"); beacon.transform.SetParent(fin.transform, false);
            beacon.transform.localPosition = new Vector3(0, 6, 8);
            var bl = beacon.AddComponent<Light>(); bl.type = LightType.Point; bl.range = 25; bl.intensity = 3f; bl.color = new Color(1f, 0.82f, 0.55f);
            SceneKit.Place(VFXFactory.Load("VFX_Snow_Victory"), lv.At(lv.finish + 6, 0, 2), Quaternion.identity, Vector3.one, fin.transform);

            // ---------------- camera
            BuildCamera(player.transform, lv);

            // ---------------- atmosphere
            SceneKit.FallingSnow();
            var wind = SceneKit.Place(VFXFactory.Load("VFX_GroundWind"), Vector3.zero, Quaternion.identity, Vector3.one);
            var wf = wind.AddComponent<FollowTarget>(); wf.offset = new Vector3(-8, -1.5f, 10);
            var ambience = new GameObject("Ambience");
            ambience.AddComponent<AmbienceLoop>().loopId = "AMB_Wind_Gentle";

            // ---------------- UI
            GameplayUI.BuildHUD();
            GameplayUI.BuildPause();
            UIFactory.EventSystem();

            lv.ExportLayoutJson();
            SceneKit.Save(scene, SceneNames.Gameplay);
            LevelInfo = lv;
        }

        public static LevelBuilder LevelInfo;

        static void BuildCamera(Transform player, LevelBuilder lv)
        {
            var cam = SceneKit.MainCamera(player.position + new Vector3(0, 2, -4.5f), new Vector3(15, 0, 0), 55, true, 4000);
            var rigGo = new GameObject("CameraRig");
            var rig = new GameObject("RigTarget").transform; rig.SetParent(rigGo.transform, false);
            rig.position = player.position + Vector3.up * 0.45f; rig.rotation = player.rotation;
            var look = new GameObject("LookTarget").transform; look.SetParent(rigGo.transform, false);
            look.position = player.position + Vector3.up * 0.55f;
            var vcGo = new GameObject("CM_Gameplay"); vcGo.transform.SetParent(rigGo.transform, false);
            vcGo.transform.position = cam.transform.position;
            var vc = vcGo.AddComponent<CinemachineVirtualCamera>();
            vc.Follow = rig; vc.LookAt = look;
            vc.m_Lens.FieldOfView = 55; vc.m_Lens.NearClipPlane = 0.08f; vc.m_Lens.FarClipPlane = 4000;
            vc.Priority = 10;
            var tr = vc.AddCinemachineComponent<CinemachineTransposer>();
            tr.m_BindingMode = CinemachineTransposer.BindingMode.LockToTargetWithWorldUp;
            tr.m_FollowOffset = new Vector3(0, 1.9f, -4.3f);
            tr.m_XDamping = 0.6f; tr.m_YDamping = 0.5f; tr.m_ZDamping = 0.6f; tr.m_YawDamping = 1.5f;
            var comp = vc.AddCinemachineComponent<CinemachineComposer>();
            comp.m_TrackedObjectOffset = Vector3.zero;
            comp.m_HorizontalDamping = 0.6f; comp.m_VerticalDamping = 0.6f;
            comp.m_ScreenY = 0.58f;
            comp.m_DeadZoneWidth = 0.05f; comp.m_DeadZoneHeight = 0.05f;
            var noise = vc.AddCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
            noise.m_NoiseProfile = AssetDatabase.LoadAssetAtPath<NoiseSettings>("Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_mild.asset");
            noise.m_AmplitudeGain = 0f; noise.m_FrequencyGain = 1.2f;
            // Visible geometry only (terrain, rocks, ice, snowbanks, tree crowns); invisible walls and characters are ignored.
            var avoid = vcGo.AddComponent<CameraObstacleAvoider>();
            avoid.obstacles = LayerMask.GetMask(FJLayers.Environment, FJLayers.Props, FJLayers.Ice, FJLayers.CameraBlock);
            vcGo.AddComponent<CinemachineImpulseListener>();
            var cc = rigGo.AddComponent<CameraController>();
            cc.vcam = vc; cc.rigTarget = rig; cc.lookTarget = look;
            var imp = rigGo.AddComponent<CinemachineImpulseSource>();
            cc.impulse = imp;
        }
    }
}
