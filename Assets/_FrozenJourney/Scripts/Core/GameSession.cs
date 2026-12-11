using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Why the journey ended in failure. Mapped to GO_MSG_* strings on the GameOver scene.</summary>
    public enum FailCause { None, Health, Ice, Bear, Chase, Snowball }

    /// <summary>Snapshot taken at a checkpoint. Restored exactly (no free health).</summary>
    [Serializable]
    public class CheckpointData
    {
        public bool valid;
        public string checkpointId;
        public Vector3 position;
        public float yaw;
        public float health;
        public float slideEnergy;
        public int fishCollected;
        public List<string> collectedFishIds = new List<string>();
        public List<string> completedFlags = new List<string>();
        public int regionIndex;
        public float journeyTime;
    }

    /// <summary>
    /// Cross-scene state of one journey (static so it survives scene loads).
    /// Gameplay writes it; GameOver and Victory read it.
    /// </summary>
    public static class GameSession
    {
        public static FailCause LastFailCause = FailCause.None;
        public static CheckpointData Checkpoint = new CheckpointData();
        public static bool RetryFromCheckpoint;

        // Statistics shown on the Victory screen.
        public static float JourneyTime;          // seconds of play in the current attempt chain
        public static int FishCollected;
        public static int FishTotal;
        public static float HealthRemaining;
        public static float MaxHealth = 100f;
        public static int Retries;
        public static bool JourneyCompleted;

        public static bool HasCheckpoint => Checkpoint != null && Checkpoint.valid;

        /// <summary>Full restart: wipes progress, checkpoint and statistics.</summary>
        public static void ResetJourney()
        {
            LastFailCause = FailCause.None;
            Checkpoint = new CheckpointData();
            RetryFromCheckpoint = false;
            JourneyTime = 0f;
            FishCollected = 0;
            HealthRemaining = MaxHealth;
            Retries = 0;
            JourneyCompleted = false;
        }

        public static string FailCauseKey(FailCause cause)
        {
            switch (cause)
            {
                case FailCause.Ice: return "GO_MSG_ICE";
                case FailCause.Bear: return "GO_MSG_BEAR";
                case FailCause.Chase: return "GO_MSG_CHASE";
                case FailCause.Snowball: return "GO_MSG_SNOWBALL";
                default: return "GO_MSG_HEALTH";
            }
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return string.Format("{0:00}:{1:00}", s / 60, s % 60);
        }
    }
}
