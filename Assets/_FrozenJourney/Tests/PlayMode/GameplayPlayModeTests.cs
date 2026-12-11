using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FrozenJourney.Tests
{
    /// <summary>
    /// Play Mode tests on the real scenes. They drive the game through public components only
    /// (input interface, triggers, managers) and check the rules from the design brief.
    /// </summary>
    public class GameplayPlayModeTests
    {
        static IEnumerator LoadGameplay(bool fromCheckpoint = false)
        {
            if (!fromCheckpoint) GameSession.ResetJourney();
            GameSession.RetryFromCheckpoint = fromCheckpoint;
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            yield return new WaitForSeconds(0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            QA.QACommandLine.GodMode = false;
        }

        static PenguinController Player => PenguinController.Instance;

        static void Teleport(float s, float lateral = 0f, float lift = 0.4f)
        {
            var p = RoutePath.Instance.GetPosition(s, lateral);
            p = FJPhysics.SnapToGround(p, 30f) + Vector3.up * lift;
            Player.Teleport(p, Quaternion.LookRotation(RoutePath.Instance.GetTangentAt(s)).eulerAngles.y);
            DistanceTracker.Instance.Resync(true);
        }

        [UnityTest]
        public IEnumerator Gameplay_Scene_Loads_With_All_Systems()
        {
            yield return LoadGameplay();
            Assert.IsNotNull(Player, "player");
            Assert.IsNotNull(HUDController.Instance, "HUD");
            Assert.IsNotNull(PauseManager.Instance, "pause menu");
            Assert.IsNotNull(ChaseManager.Instance, "chase");
            Assert.IsNotNull(AvalancheManager.Instance, "avalanche");
            Assert.AreEqual(2, Object.FindObjectsByType<SealController>(FindObjectsSortMode.None).Length, "two seal encounters");
            Assert.Greater(FragileIce.All.Count, 10, "fragile ice platforms");
            Assert.Greater(GameSession.FishTotal, 20, "fish placed along the route");
            Assert.AreEqual(6, ProgressionManager.Instance.regions.Length, "six regions");
            Assert.Greater(RoutePath.Instance.TotalLength, 600f);
            var log = GameObject.Find("FallenLog");
            Assert.IsNotNull(log, "tutorial log");
            Vector3 tangent = RoutePath.Instance.GetTangentAtPosition(log.transform.position);
            Assert.Less(Mathf.Abs(Vector3.Dot(log.transform.right, tangent)), 0.2f, "the tutorial log lies across the path (its long axis is local X)");
        }

        [UnityTest]
        public IEnumerator Player_Moves_Forward_Jumps_And_Slides()
        {
            yield return LoadGameplay();
            var input = new ScriptedPlayerInput();
            Player.InputSource = input;
            float s0 = DistanceTracker.Instance.Current;
            input.move = new Vector2(0, 1);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(DistanceTracker.Instance.Current - s0, 3.5f, "walked forward at about 4 m/s");
            Assert.Greater(Player.Speed, 3.5f);
            float y0 = Player.transform.position.y, peak = y0, t = 0f;
            input.PressJump();
            // Track the highest point of the jump rather than sampling at a fixed time (robust to slow frames).
            while (t < 1.4f) { t += Time.deltaTime; peak = Mathf.Max(peak, Player.transform.position.y); yield return null; }
            Assert.Greater(peak - y0, 0.8f, "jump gains height");
            Assert.IsTrue(Player.IsGrounded, "lands again");
            input.slide = true;
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(Player.IsSliding);
            Assert.Greater(Player.Speed, 7f, "sliding is faster (8 m/s)");
            float e = Player.GetComponent<SlideEnergySystem>().Current;
            Assert.Less(e, 95f, "sliding uses energy");
            input.slide = false;
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(Player.IsSliding);
        }

        [UnityTest]
        public IEnumerator Backward_Input_Walks_Back_More_Slowly()
        {
            yield return LoadGameplay();
            var input = new ScriptedPlayerInput { move = new Vector2(0, 1) };
            Player.InputSource = input;
            yield return new WaitForSeconds(1.5f);   // walk away from the start first
            float s0 = DistanceTracker.Instance.Current;
            float travelled = DistanceTracker.Instance.Travelled;
            input.move = new Vector2(0, -1);
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(s0 - DistanceTracker.Instance.Current, 1.5f, "S walks back along the route");
            Assert.Less(Player.Speed, GameBalance.Get().walkSpeed * 0.7f, "walking back is slower than walking forward");
            Vector3 tangent = RoutePath.Instance.GetTangentAtPosition(Player.transform.position);
            Assert.Less(Vector3.Dot(Player.transform.forward, tangent), -0.5f, "the penguin turns to face where it walks");
            Assert.GreaterOrEqual(DistanceTracker.Instance.Travelled, travelled, "progress (distance to the mountain) is not lost");
        }

        [UnityTest]
        public IEnumerator Peck_Aim_Assist_Hits_A_Crystal_Beside_The_Penguin()
        {
            yield return LoadGameplay();
            var crystal = Object.FindObjectsByType<PracticeTarget>(FindObjectsSortMode.None).First();
            var hp = crystal.GetComponent<EnemyHealth>();
            float s = RoutePath.Instance.GetDistanceAlong(crystal.transform.position);
            // Stand in front of the crystal but face sideways, so a plain forward peck would miss it.
            Vector3 p = FJPhysics.SnapToGround(RoutePath.Instance.GetPosition(s - 1.4f, 0f), 30f) + Vector3.up * 0.4f;
            float yaw = Quaternion.LookRotation(RoutePath.Instance.GetTangentAt(s)).eulerAngles.y + 90f;
            Player.Teleport(p, yaw);
            var input = new ScriptedPlayerInput();
            Player.InputSource = input;
            yield return new WaitForSeconds(0.4f);
            int before = hp.Current;
            input.PressAttack();
            yield return new WaitForSeconds(0.6f);
            Assert.Less(hp.Current, before, "the peck turned toward the crystal and landed");
        }

        [UnityTest]
        public IEnumerator Camera_Stays_Out_Of_Scenery_And_Keeps_The_Penguin_In_View()
        {
            yield return LoadGameplay();
            QA.QACommandLine.GodMode = true;
            var cam = Camera.main;
            var avoid = Object.FindAnyObjectByType<CameraObstacleAvoider>();
            Assert.IsNotNull(avoid, "obstacle avoider on the gameplay camera");
            var input = new ScriptedPlayerInput();
            Player.InputSource = input;
            var crystal = Object.FindObjectsByType<PracticeTarget>(FindObjectsSortMode.None).First();
            float sc = RoutePath.Instance.GetDistanceAlong(crystal.transform.position);
            int checks = 0;
            foreach (float s in new[] { 15f, 40f, 70f, sc - 8f, sc - 3f })
                foreach (float side in new[] { -1f, 1f })
                {
                    Teleport(s, side * 3f);
                    CameraController.Instance.SnapToPlayer();
                    input.move = new Vector2(side, 0.3f);   // press into the side of the path, like a player hugging the edge
                    yield return new WaitForSeconds(1.6f);
                    input.move = Vector2.zero;
                    yield return new WaitForSeconds(0.4f);
                    Vector3 head = Player.transform.position + Vector3.up * 0.5f;
                    Vector3 c = cam.transform.position;
                    Assert.IsFalse(Physics.CheckSphere(c, 0.12f, avoid.obstacles, QueryTriggerInteraction.Ignore), $"camera inside scenery at s={s:0} side={side}");
                    bool hidden = Physics.Linecast(c, head, out RaycastHit block, avoid.obstacles, QueryTriggerInteraction.Ignore)
                                  || Physics.Linecast(c, Player.transform.position + Vector3.up * 0.25f, out block, avoid.obstacles, QueryTriggerInteraction.Ignore);
                    Assert.IsFalse(hidden, $"penguin hidden from the camera at s={s:0} side={side} by {(hidden ? block.collider.name + " (layer " + LayerMask.LayerToName(block.collider.gameObject.layer) + ", " + block.distance.ToString("0.00") + " m of " + Vector3.Distance(c, head).ToString("0.00") + ")" : "")}, lateral {Player.transform.position}");
                    checks++;
                }
            Assert.AreEqual(10, checks);
        }

        [UnityTest]
        public IEnumerator Fish_Restores_Energy_Never_Health_And_Cannot_Be_Collected_Twice()
        {
            yield return LoadGameplay();
            var energy = Player.GetComponent<SlideEnergySystem>();
            var health = Player.GetComponent<PlayerHealth>();
            health.TakeDamage(20, FailCause.Health, Vector3.zero, true);
            energy.SetEnergy(40);
            var fish = FishCollectible.All.First(f => f != null && !f.IsCollected);
            int before = GameSession.FishCollected;
            fish.Collect(energy);
            Assert.AreEqual(65f, energy.Current, 0.5f, "+25 slide energy");
            Assert.AreEqual(80f, health.Current, 0.01f, "health unchanged by fish");
            Assert.AreEqual(before + 1, GameSession.FishCollected);
            Assert.IsFalse(fish.gameObject.activeSelf, "fish disappears");
            fish.Collect(energy);
            Assert.AreEqual(before + 1, GameSession.FishCollected, "no duplicate collection");
        }

        [UnityTest]
        public IEnumerator Seal_Blocks_Path_Telegraphs_Attacks_And_Is_Defeated_By_Three_Pecks()
        {
            yield return LoadGameplay();
            QA.QACommandLine.GodMode = true;
            var seal = Object.FindObjectsByType<SealController>(FindObjectsSortMode.None).First(s => s.encounterId == "Seal1");
            Assert.IsFalse(seal.gate.IsOpen, "gate closed before the fight");
            float s = RoutePath.Instance.GetDistanceAlong(seal.transform.position);
            Teleport(s - 6f);
            Player.InputSource = new ScriptedPlayerInput();
            float t = 0;
            while (seal.Current != SealController.State.Windup && t < 8f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(SealController.State.Windup, seal.Current, "seal winds up (telegraph) before attacking");
            Assert.IsFalse(seal.Health.TakeHit(1, Player.transform.position), "hits are blocked during the wind-up");
            int landed = 0;
            t = 0;
            while (landed < 3 && t < 20f)
            {
                if (seal.Current == SealController.State.Recover || seal.Current == SealController.State.Approach)
                    if (seal.Health.TakeHit(1, Player.transform.position)) landed++;
                t += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(3, landed, "three beak hits");
            Assert.AreEqual(SealController.State.Defeated, seal.Current);
            Assert.IsTrue(seal.gate.IsOpen, "route unlocked after defeat");
            Assert.IsTrue(ProgressionManager.Instance.IsComplete("Seal1"));
        }

        [UnityTest]
        public IEnumerator Seal_Lunge_Deals_15_Damage_Once()
        {
            yield return LoadGameplay();
            var seal = Object.FindObjectsByType<SealController>(FindObjectsSortMode.None).First(s => s.encounterId == "Seal1");
            float s = RoutePath.Instance.GetDistanceAlong(seal.transform.position);
            Teleport(s - 2.4f);
            Player.InputSource = new ScriptedPlayerInput();
            var health = Player.GetComponent<PlayerHealth>();
            float t = 0;
            while (health.Current >= 100f && t < 10f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(85f, health.Current, 0.01f, "one seal attack = 15 damage");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(85f, health.Current, 0.01f, "the same lunge cannot hit twice");
        }

        [UnityTest]
        public IEnumerator Fragile_Ice_Cracks_Then_Collapses_And_Resets()
        {
            yield return LoadGameplay();
            var ice = FragileIce.All.First(i => i != null);
            Player.Teleport(ice.transform.position + Vector3.up * 0.3f, 0);
            Player.InputSource = new ScriptedPlayerInput();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(FragileIce.State.Cracking, ice.Current, "warning period first");
            // Wait for the collapse itself (the penguin then falls and a respawn resets the ice, so a fixed
            // wait could miss the Collapsed state on a slow frame).
            float t = 0f;
            bool collapsed = false, colliderOff = false;
            while (t < 2f && !collapsed)
            {
                t += Time.deltaTime;
                if (ice.Current == FragileIce.State.Collapsed) { collapsed = true; colliderOff = !ice.solid.enabled; }
                yield return null;
            }
            Assert.IsTrue(collapsed, "the ice collapses after its warning");
            Assert.IsTrue(colliderOff, "no collider after collapse");
            FragileIce.ResetAll();
            Assert.AreEqual(FragileIce.State.Intact, ice.Current);
            Assert.IsTrue(ice.solid.enabled);
        }

        [UnityTest]
        public IEnumerator Falling_Through_Ice_Costs_25_And_Returns_To_Safe_Ledge()
        {
            yield return LoadGameplay();
            var stable = Object.FindObjectsByType<SafeRespawnPoint>(FindObjectsSortMode.None).First(p => p.name.StartsWith("Shore_Before_Lake1"));
            Player.Teleport(stable.SpawnPosition + Vector3.up * 0.2f, 0);
            Player.InputSource = new ScriptedPlayerInput();
            yield return new WaitForSeconds(0.3f);
            var ice = FragileIce.All.First(i => i != null);
            Player.Teleport(ice.transform.position + Vector3.up * 0.3f, 0);
            var health = Player.GetComponent<PlayerHealth>();
            float t = 0;
            while (health.Current >= 100f && t < 6f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(75f, health.Current, 0.01f, "fall damage 25");
            yield return new WaitForSeconds(1.2f);
            Assert.Less(Vector3.Distance(Player.transform.position, stable.SpawnPosition), 2.5f, "back on the safe ledge");
            Assert.AreEqual(FragileIce.State.Intact, ice.Current, "platforms reset, no softlock");
        }

        [UnityTest]
        public IEnumerator Checkpoint_Saves_And_Retry_Restores_Exact_State()
        {
            yield return LoadGameplay();
            var health = Player.GetComponent<PlayerHealth>();
            health.TakeDamage(30, FailCause.Health, Vector3.zero, true);
            ProgressionManager.Instance.Complete("Seal1");
            ProgressionManager.Instance.Complete("Seal2");
            var cp = Object.FindFirstObjectByType<CheckpointTrigger>();
            Player.Teleport(cp.transform.position + Vector3.up * 0.3f, cp.transform.eulerAngles.y);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(GameSession.HasCheckpoint, "checkpoint saved on contact");
            Assert.AreEqual(70f, GameSession.Checkpoint.health, 0.01f);
            yield return LoadGameplay(true);
            Assert.AreEqual(70f, Player.GetComponent<PlayerHealth>().Current, 0.01f, "health restored exactly, no free healing");
            Assert.Less(Vector3.Distance(Player.transform.position, GameSession.Checkpoint.position), 1.5f, "spawn at checkpoint");
            Assert.IsTrue(ProgressionManager.Instance.IsComplete("Seal2"), "completed encounters persist");
            Assert.AreEqual(ChaseManager.Phase.Waiting, ChaseManager.Instance.Current, "chase reset");
            Assert.AreEqual(1, GameSession.Retries);
        }

        [UnityTest]
        public IEnumerator Bear_Catches_An_Idle_Penguin_And_Shows_GameOver()
        {
            yield return LoadGameplay();
            var chase = ChaseManager.Instance;
            Teleport(chase.startDistance + 1f);
            Player.InputSource = new ScriptedPlayerInput();
            float t = 0;
            while (SceneManager.GetActiveScene().name != SceneNames.GameOver && t < 40f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneNames.GameOver, SceneManager.GetActiveScene().name);
            Assert.AreEqual(FailCause.Bear, GameSession.LastFailCause);
        }

        [UnityTest]
        public IEnumerator Chase_Rock_Collision_Ends_The_Chase()
        {
            yield return LoadGameplay();
            var chase = ChaseManager.Instance;
            Teleport(chase.startDistance + 1f);
            var input = new ScriptedPlayerInput();
            Player.InputSource = input;
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(chase.IsActive);
            var rock = Object.FindObjectsByType<ChaseObstacle>(FindObjectsSortMode.None).OrderBy(r => r.transform.position.z).First();
            Player.Teleport(rock.transform.position + Vector3.up * 0.4f - Player.transform.forward * 0.3f, Player.transform.eulerAngles.y);
            float t = 0;
            while (SceneManager.GetActiveScene().name != SceneNames.GameOver && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(FailCause.Chase, GameSession.LastFailCause);
        }

        [UnityTest]
        public IEnumerator Avalanche_Three_Snowballs_In_Sequence_Then_Gate_Opens()
        {
            yield return LoadGameplay();
            ProgressionManager.Instance.Complete("Chase");
            var ava = AvalancheManager.Instance;
            Teleport(ava.startDistance + 1f);
            var pilot = Player.gameObject.AddComponent<QA.Autopilot>();
            bool sequential = true;
            SnowballController lastBall = null;
            int launches = 0;
            float t = 0;
            while (ava.Current != AvalancheManager.Phase.Complete && ava.Current != AvalancheManager.Phase.Failed && t < 60f)
            {
                // A new snowball may only be launched after every earlier one was resolved (dodged).
                if (ava.ActiveBall != null && ava.ActiveBall != lastBall)
                {
                    if (ava.Dodged != launches) sequential = false;
                    launches++;
                    lastBall = ava.ActiveBall;
                }
                t += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(AvalancheManager.Phase.Complete, ava.Current, "all three dodged by the autopilot");
            Assert.AreEqual(3, ava.Dodged);
            Assert.IsTrue(sequential, "one snowball at a time");
            Assert.IsTrue(ProgressionManager.Instance.IsComplete("Avalanche"));
        }

        [UnityTest]
        public IEnumerator Snowball_Hit_Triggers_GameOver()
        {
            yield return LoadGameplay();
            ProgressionManager.Instance.Complete("Chase");
            var ava = AvalancheManager.Instance;
            Teleport(ava.startDistance + 1f);
            Player.InputSource = new ScriptedPlayerInput();
            float t = 0;
            while (SceneManager.GetActiveScene().name != SceneNames.GameOver && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(FailCause.Snowball, GameSession.LastFailCause, "standing in the warned lane is a direct hit");
        }

        [UnityTest]
        public IEnumerator Victory_Needs_Avalanche_Then_Loads_Victory_Scene()
        {
            yield return LoadGameplay();
            var finish = Object.FindFirstObjectByType<FinishTrigger>();
            Player.InputSource = new ScriptedPlayerInput();
            Player.Teleport(finish.transform.position, finish.transform.eulerAngles.y);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(SceneNames.Gameplay, SceneManager.GetActiveScene().name, "finish ignored before the avalanche (cannot skip)");
            ProgressionManager.Instance.Complete("Avalanche");
            Player.Teleport(finish.transform.position + Vector3.up * 0.2f, finish.transform.eulerAngles.y);
            float t = 0;
            while (SceneManager.GetActiveScene().name != SceneNames.Victory && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneNames.Victory, SceneManager.GetActiveScene().name);
            Assert.IsTrue(GameSession.JourneyCompleted);
        }

        [UnityTest]
        public IEnumerator Pause_Freezes_Time_And_Resume_Restores()
        {
            yield return LoadGameplay();
            PauseManager.Instance.Pause();
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(PauseManager.Instance.pausePanel.activeSelf);
            Assert.AreEqual(GameState.Paused, GameStateManager.Instance.State);
            Assert.IsFalse(PauseManager.Instance.restartCheckpoint.interactable, "no checkpoint yet");
            PauseManager.Instance.Resume();
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(GameState.Playing, GameStateManager.Instance.State);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Language_Switch_Shapes_Arabic_And_Persists()
        {
            yield return LoadGameplay();
            SettingsManager.SetLanguage("ar");
            yield return null;
            var label = Object.FindObjectsByType<LocalizedText>(FindObjectsSortMode.None).First(l => l.key == "HUD_HEALTH");
            Assert.IsTrue(label.Label.text.Any(c => c >= 'ﹰ' && c <= '﻿'), "Arabic rendered with joined presentation forms");
            Assert.AreEqual("ar", PlayerPrefs.GetString("FJ.language"));
            SettingsManager.SetLanguage("en");
            yield return null;
            Assert.AreEqual("HEALTH", label.Label.text);
        }

        [UnityTest]
        public IEnumerator Scene_Flow_Menu_Intro_Skip_Gameplay()
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return new WaitForSeconds(1f);
            var menu = Object.FindFirstObjectByType<MenuController>();
            Assert.IsNotNull(menu);
            menu.playButton.onClick.Invoke();
            float t = 0;
            while (SceneManager.GetActiveScene().name != SceneNames.Intro && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneNames.Intro, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(1.5f);
            Object.FindFirstObjectByType<CinematicManager>().Skip();
            t = 0;
            while (SceneManager.GetActiveScene().name != SceneNames.Gameplay && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneNames.Gameplay, SceneManager.GetActiveScene().name);
        }
    }
}
