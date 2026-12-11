using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Every gameplay tuning value in one asset (Assets/_FrozenJourney/Resources/FJ_GameBalance.asset).
    /// Change values in the Inspector; systems read them at Awake. Defaults match the design brief.
    /// </summary>
    [CreateAssetMenu(menuName = "Frozen Journey/Game Balance", fileName = "FJ_GameBalance")]
    public class GameBalance : ScriptableObject
    {
        [Header("Penguin movement")]
        public float walkSpeed = 4f;
        [Tooltip("Walking back (S) speed as a share of walk speed.")]
        public float backwardSpeedFactor = 0.6f;
        [Tooltip("Movement speed kept while pecking (share of walk speed).")]
        public float attackMoveFactor = 0.7f;
        public float slideSpeed = 8f;
        public float jumpHeight = 1.5f;
        public float gravity = 22f;
        public float acceleration = 14f;
        public float deceleration = 18f;
        public float airControl = 0.65f;
        public float turnSpeedDegrees = 600f;
        public float slideSteer = 0.7f;

        [Header("Health")]
        public float maxHealth = 100f;
        public float invulnerabilitySeconds = 1f;
        public float sealAttackDamage = 15f;
        public float iceFallDamage = 25f;

        [Header("Slide energy")]
        public float maxSlideEnergy = 100f;
        public float slideDrainPerSecond = 20f;
        public float slideRegenPerSecond = 10f;
        public float fishEnergyRestore = 25f;
        public float minEnergyToSlide = 10f;

        [Header("Beak attack")]
        public int beakDamage = 1;
        public float beakRange = 1.3f;
        public float beakRadius = 0.75f;
        [Tooltip("Aim assist: a peck turns the penguin toward the nearest seal or crystal within this distance, in any direction.")]
        public float beakAssistRange = 2.6f;
        public float beakCooldown = 0.45f;

        [Header("Seal")]
        public int sealHealth = 3;
        public float sealAttackCooldown = 2f;
        public float sealWindupSeconds = 0.75f;
        public float sealDetectRange = 13f;

        [Header("Fragile ice")]
        public float iceWarningSeconds = 0.9f;

        [Header("Polar bear chase")]
        public float bearSpeed = 4.6f;
        public float bearStartGap = 16f;
        public float bearCatchDistance = 1.4f;
        public float bearMaxGap = 24f;

        [Header("Avalanche")]
        public int snowballCount = 3;
        public float snowballWarningSeconds = 1.7f;
        public float snowballSpeed = 12f;
        public float snowballRadius = 1.6f;
        public float snowballInterval = 1.6f;

        [Header("HUD")]
        [Tooltip("HUD distance = route metres x this story scale.")]
        public float distanceDisplayScale = 4f;

        static GameBalance _cached;
        /// <summary>Loads the project asset, or a default instance if it is missing.</summary>
        public static GameBalance Get()
        {
            if (_cached != null) return _cached;
            _cached = Resources.Load<GameBalance>("FJ_GameBalance");
            if (_cached == null) _cached = CreateInstance<GameBalance>();
            return _cached;
        }
    }
}
