using System;
using UnityEngine;

namespace FrozenJourney.QA
{
    /// <summary>
    /// Command-line switches for automated testing of the real build (never active in normal play):
    ///   -fj-autoplay            drive the penguin with the QA autopilot
    ///   -fj-scenario NAME       full (default) | ar | quick | video (clean playthrough for a recording)
    ///   -fj-record-audio FILE   write the game's audio mix to a WAV file (for a gameplay video)
    ///   -fj-capture DIR         save screenshots (SCR_Scene_NN.png) and a QA event log to DIR
    ///   -fj-god                 ignore damage (debug only)
    ///   -fj-lang en|ar          force the language for this run
    /// </summary>
    public static class QACommandLine
    {
        public static bool Autoplay { get; private set; }
        public static bool GodMode { get; set; }
        public static string CaptureDir { get; private set; }
        public static string Scenario { get; private set; } = "full";
        public static string ForceLanguage { get; private set; }
        public static string RecordAudioPath { get; private set; }
        public static bool Active => Autoplay || !string.IsNullOrEmpty(CaptureDir);

        public static void Install(GameObject root)
        {
            Parse(Environment.GetCommandLineArgs());
            if (!string.IsNullOrEmpty(ForceLanguage)) SettingsManager.SetLanguage(ForceLanguage, true);
            if (Active && root.GetComponent<QADirector>() == null) root.AddComponent<QADirector>();
            if (!string.IsNullOrEmpty(RecordAudioPath) && root.GetComponent<QAAudioRecorder>() == null) root.AddComponent<QAAudioRecorder>();
        }

        public static void Parse(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                string next = i + 1 < args.Length ? args[i + 1] : null;
                switch (a)
                {
                    case "-fj-autoplay": Autoplay = true; break;
                    case "-fj-god": GodMode = true; break;
                    case "-fj-capture": CaptureDir = next; i++; break;
                    case "-fj-scenario": Scenario = (next ?? "full").ToLowerInvariant(); i++; break;
                    case "-fj-lang": ForceLanguage = next; i++; break;
                    case "-fj-record-audio": RecordAudioPath = next; i++; break;
                }
            }
        }

        /// <summary>For Play Mode tests.</summary>
        public static void ConfigureForTests(bool autoplay, string scenario)
        {
            Autoplay = autoplay;
            Scenario = scenario;
        }
    }
}
