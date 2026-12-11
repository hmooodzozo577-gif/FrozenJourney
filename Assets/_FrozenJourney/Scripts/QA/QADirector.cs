using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FrozenJourney.QA
{
    /// <summary>
    /// Automated walkthrough of the real game, used to produce genuine test evidence. It presses the same
    /// buttons a player would (Button.onClick), lets the autopilot play, captures screenshots at key moments
    /// and writes a timestamped event log (qa_events.csv). Scenario "full" deliberately loses the bear chase
    /// once to exercise GameOver and Retry from checkpoint, then finishes the journey.
    /// </summary>
    public class QADirector : MonoBehaviour
    {
        string _dir;
        readonly StringBuilder _log = new StringBuilder("time_s,scene,event,detail\n");
        bool _chaseFailedOnce;
        int _shot;

        void Awake()
        {
            _dir = QACommandLine.CaptureDir;
            if (!string.IsNullOrEmpty(_dir)) Directory.CreateDirectory(_dir);
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.logMessageReceived += OnLog;
            Log("qa_start", "scenario=" + QACommandLine.Scenario + " lang=" + LocalizationManager.Language + " screen=" + Screen.width + "x" + Screen.height);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.logMessageReceived -= OnLog;
            Flush();
        }

        float _maxSeconds = 1100f;
        float _nextBeat;

        IEnumerator AbortRoutine()
        {
            yield return Capture("QA_Abort");
            Quit();
        }
        int _gameOvers;

        void Update()
        {
            // Safety net: an automated run always ends (time limit, or too many defeats in a row).
            if (Time.realtimeSinceStartup > _maxSeconds || _gameOvers > 4)
            {
                Log("qa_abort", "time=" + Time.realtimeSinceStartup.ToString("0") + " gameOvers=" + _gameOvers);
                enabled = false;
                StartCoroutine(AbortRoutine());
                return;
            }
            // Heartbeat every 10 s of gameplay, so a stalled run can be diagnosed from the event log.
            var p = PenguinController.Instance;
            if (p != null && RoutePath.Instance != null && Time.realtimeSinceStartup >= _nextBeat)
            {
                _nextBeat = Time.realtimeSinceStartup + 10f;
                float s = RoutePath.Instance.GetDistanceAlong(p.transform.position, out float lat);
                var hp = p.GetComponent<PlayerHealth>();
                var sb = new StringBuilder();
                foreach (var seal in FindObjectsByType<SealController>(FindObjectsSortMode.None))
                {
                    float ss = RoutePath.Instance.GetDistanceAlong(seal.transform.position, out float sl);
                    sb.Append(' ').Append(seal.name).Append('=').Append(seal.Current).Append("@s").Append(ss.ToString("0.0")).Append("/lat").Append(sl.ToString("0.0"));
                }
                Log("heartbeat", $"s={s:0.0} lat={lat:0.0} hp={(hp != null ? hp.Current : -1):0}{sb}");
            }
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (msg.StartsWith("[FJ]")) Log("game", msg.Substring(5).Replace(',', ';'));
            else if (type == LogType.Exception || type == LogType.Error) Log("ERROR", (msg + " " + stack).Replace(',', ';').Replace('\n', ' '));
        }

        void Log(string evt, string detail = "")
        {
            _log.Append(Time.realtimeSinceStartup.ToString("0.00")).Append(',')
                .Append(SceneManager.GetActiveScene().name).Append(',').Append(evt).Append(',').Append(detail).Append('\n');
        }

        void Flush()
        {
            if (string.IsNullOrEmpty(_dir)) return;
            File.WriteAllText(Path.Combine(_dir, "qa_events_" + QACommandLine.Scenario + ".csv"), _log.ToString(), Encoding.UTF8);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Log("scene_loaded", scene.name + (mode == LoadSceneMode.Additive ? " (additive)" : ""));
            if (mode == LoadSceneMode.Additive) return;
            StopAllCoroutines();
            switch (scene.name)
            {
                case SceneNames.MainMenu: StartCoroutine(MainMenuFlow()); break;
                case SceneNames.Settings: StartCoroutine(SettingsFlow()); break;
                case SceneNames.Intro: StartCoroutine(IntroFlow()); break;
                case SceneNames.Gameplay: StartCoroutine(GameplayFlow()); break;
                case SceneNames.GameOver: StartCoroutine(GameOverFlow()); break;
                case SceneNames.Victory: StartCoroutine(VictoryFlow()); break;
            }
        }

        string Lang => LocalizationManager.IsRTL ? "_AR" : "";

        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            if (string.IsNullOrEmpty(_dir)) yield break;
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            string file = $"SCR_{name}{Lang}.png";
            File.WriteAllBytes(Path.Combine(_dir, file), tex.EncodeToPNG());
            Log("screenshot", file + " " + tex.width + "x" + tex.height);
            Destroy(tex);
            _shot++;
            Flush();
        }

        static T Find<T>() where T : Object => FindFirstObjectByType<T>();

        static void Click(Button b, string label)
        {
            if (b == null) { Debug.LogWarning("[FJ] QA could not find button " + label); return; }
            Debug.Log("[FJ] QA click: " + label);
            b.onClick.Invoke();
        }

        IEnumerator WaitLoaded()
        {
            while (SceneLoader.IsLoading) yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
        }

        // ---------------- Scene flows ----------------
        IEnumerator MainMenuFlow()
        {
            yield return WaitLoaded();
            yield return new WaitForSecondsRealtime(2.5f);
            var menu = Find<MenuController>();
            yield return Capture("MainMenu_01");
            if (QACommandLine.Scenario == "quick") { Click(menu.playButton, "Play"); yield break; }
            if (QACommandLine.Scenario == "video")
            {
                // Clean recording: a look at How to Play, then straight into the journey.
                yield return new WaitForSecondsRealtime(1.5f);
                Click(menu.howToButton, "How to Play");
                yield return new WaitForSecondsRealtime(5f);
                Click(menu.howToBack, "Back");
                yield return new WaitForSecondsRealtime(1.2f);
                Click(menu.playButton, "Play");
                yield break;
            }
            Click(menu.howToButton, "How to Play");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("MainMenu_02_HowToPlay");
            Click(menu.howToBack, "Back");
            Click(menu.creditsButton, "Credits");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("MainMenu_03_Credits");
            Click(menu.creditsBack, "Back");
            yield return new WaitForSecondsRealtime(0.4f);
            if (!_visitedSettings)
            {
                _visitedSettings = true;
                Click(menu.settingsButton, "Settings");
                yield break;
            }
            Click(menu.quitButton, "Quit (opens confirmation)");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("MainMenu_04_QuitConfirm");
            menu.confirm.Close(false);
            yield return new WaitForSecondsRealtime(0.3f);
            Click(menu.playButton, "Play");
        }

        bool _visitedSettings;

        IEnumerator SettingsFlow()
        {
            yield return WaitLoaded();
            yield return new WaitForSecondsRealtime(1.2f);
            var s = Find<SettingsMenu>();
            yield return Capture("Settings_01");
            // Exercise a setting change and the unsaved-changes dialog, then discard.
            s.music.value = 0.5f;
            Click(s.qualityButtons[2], "Quality High");
            yield return new WaitForSecondsRealtime(0.3f);
            Click(s.back, "Back (unsaved)");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("Settings_02_UnsavedDialog");
            Click(s.confirm.yesButton, "Discard");
        }

        IEnumerator IntroFlow()
        {
            yield return WaitLoaded();
            var cin = Find<CinematicManager>();
            float[] times = { 2.5f, 7.5f, 12.5f, 17f, 21.5f, 27f, 32f, 35.2f };
            for (int i = 0; i < times.Length; i++)
            {
                while (cin != null && cin.Elapsed < times[i] && !cin.Finished) yield return null;
                if (cin == null || cin.Finished) break;
                yield return Capture($"Intro_{i + 1:00}");
                if (QACommandLine.Scenario != "full" && QACommandLine.Scenario != "video" && i >= 2) { cin.Skip(); yield break; }
            }
        }

        IEnumerator GameplayFlow()
        {
            yield return WaitLoaded();
            var player = PenguinController.Instance;
            var pilot = player.gameObject.AddComponent<Autopilot>();
            pilot.failChaseOnPurpose = QACommandLine.Scenario == "full" && !_chaseFailedOnce;
            Log("autopilot", "failChaseOnPurpose=" + pilot.failChaseOnPurpose + " retry=" + GameSession.Retries);
            var tracker = DistanceTracker.Instance;
            bool fromCheckpoint = GameSession.Retries > 0;
            if (!fromCheckpoint)
            {
                yield return new WaitForSeconds(2.5f);
                yield return Capture("Gameplay_01_Start");
                yield return WaitUntilTutorialCard();
                yield return Capture("Gameplay_02_Tutorial");
                if (QACommandLine.Scenario == "ar")
                {
                    yield return new WaitForSeconds(4f);
                    PauseManager.Instance.Pause();
                    yield return new WaitForSecondsRealtime(0.6f);
                    yield return Capture("Gameplay_Pause");
                    PauseManager.Instance.Resume();
                    yield return new WaitForSeconds(0.5f);
                    player.GetComponent<PlayerHealth>().Kill(FailCause.Ice);
                    yield break;
                }
                yield return WaitForSeal("Seal1");
                yield return Capture("Gameplay_03_Seal1");
                yield return new WaitForSeconds(2.5f);
                yield return Capture("Gameplay_04_Seal1_Fight");
                while (FindAnyIceCracking() == null) yield return null;
                yield return new WaitForSeconds(0.35f);
                yield return Capture("Gameplay_05_FragileIce");
                yield return WaitForSeal("Seal2");
                yield return new WaitForSeconds(1.5f);
                yield return Capture("Gameplay_06_Seal2");
                while (!GameSession.HasCheckpoint) yield return null;
                yield return new WaitForSeconds(0.3f);
                yield return Capture("Gameplay_07_Checkpoint");
                bool video = QACommandLine.Scenario == "video";
                PauseManager.Instance.Pause();
                yield return new WaitForSecondsRealtime(video ? 2.5f : 0.6f);
                yield return Capture("Gameplay_08_Pause");
                Click(PauseManager.Instance.controls, "Controls");
                yield return new WaitForSecondsRealtime(video ? 4f : 0.5f);
                yield return Capture("Gameplay_09_Controls");
                Click(PauseManager.Instance.controlsBack, "Back");
                PauseManager.Instance.Resume();
            }
            var chase = ChaseManager.Instance;
            while (chase.Current == ChaseManager.Phase.Waiting) yield return null;
            yield return new WaitForSeconds(0.8f);
            yield return Capture(fromCheckpoint ? "Gameplay_11_ChaseRetry" : "Gameplay_10_BearReveal");
            if (pilot.failChaseOnPurpose)
            {
                _chaseFailedOnce = true;
                yield break; // the bear catches the idle penguin → GameOver
            }
            yield return new WaitForSeconds(4f);
            yield return Capture("Gameplay_12_Chase");
            var ava = AvalancheManager.Instance;
            while (ava.Current == AvalancheManager.Phase.Waiting) yield return null;
            while (!ava.ThreatLateral.HasValue) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Capture("Gameplay_13_AvalancheWarning");
            while (ava.ActiveBall == null && ava.Current == AvalancheManager.Phase.Running) yield return null;
            yield return new WaitForSeconds(1.6f);
            yield return Capture("Gameplay_14_Snowball");
            while (ava.Current == AvalancheManager.Phase.Running) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Capture("Gameplay_15_AvalancheDone");
        }

        IEnumerator WaitUntilTutorialCard()
        {
            var hud = HUDController.Instance;
            float t = 0f;
            while (hud != null && hud.tutorialGroup != null && hud.tutorialGroup.alpha < 0.95f && t < 10f) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator WaitForSeal(string id)
        {
            SealController seal = null;
            foreach (var s in FindObjectsByType<SealController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (s.encounterId == id) seal = s;
            if (seal == null) yield break;
            while (seal.Current == SealController.State.Idle || seal.Current == SealController.State.Detect) yield return null;
            yield return new WaitForSeconds(0.7f);
        }

        static FragileIce FindAnyIceCracking()
        {
            foreach (var i in FragileIce.All) if (i != null && i.Current == FragileIce.State.Cracking) return i;
            return null;
        }

        IEnumerator GameOverFlow()
        {
            _gameOvers++;
            yield return WaitLoaded();
            yield return new WaitForSecondsRealtime(2f);
            yield return Capture("GameOver_01");
            var go = Find<GameOverController>();
            if (QACommandLine.Scenario == "ar") { yield return new WaitForSecondsRealtime(0.5f); Quit(); yield break; }
            if (GameSession.HasCheckpoint) Click(go.retry, "Retry from checkpoint");
            else Click(go.restart, "Restart journey");
        }

        IEnumerator VictoryFlow()
        {
            yield return WaitLoaded();
            var cin = Find<CinematicManager>();
            float[] times = { 2f, 6f, 10f, 14f, 19f };
            for (int i = 0; i < times.Length; i++)
            {
                while (cin != null && cin.Elapsed < times[i] && !cin.Finished) yield return null;
                if (cin == null || cin.Finished) break;
                yield return Capture($"Victory_{i + 1:00}");
            }
            while (cin != null && !cin.Finished) yield return null;
            bool video = QACommandLine.Scenario == "video";
            yield return new WaitForSecondsRealtime(video ? 5f : 2f);
            yield return Capture("Victory_Results");
            var vc = Find<VictoryController>();
            Click(vc.credits, "Credits");
            yield return new WaitForSecondsRealtime(video ? 6f : 0.8f);
            yield return Capture("Victory_Credits");
            yield return new WaitForSecondsRealtime(video ? 1f : 0.5f);
            Quit();
        }

        void Quit()
        {
            Log("qa_end", "screenshots=" + _shot);
            Flush();
            Application.Quit();
        }
    }
}
