using UnityEngine;

namespace CluckOfTheColosseum
{
    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "Cluck of the Colosseum/Enemy Config")]
    public class EnemyConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string enemyName = "Rookie Rooster";
        public string subtitle = "Arena Challenger";
        public GameObject enemyPrefab;
        public bool isBoss;

        [Header("Wave Composition")]
        public bool isTutorialWave;
        [Min(1)] public int spawnCount = 1;
        [Min(0)] public int minionCount = 0;
        public EnemyConfigSO minionConfig;
        [Min(0)] public int rangedMinionCount = 0;
        public EnemyConfigSO rangedMinionConfig;

        [Header("Core Stats")]
        public float maxHP = 90f;
        public float lightDamage = 10f;
        public float heavyDamage = 22f;
        public float moveSpeed = 5.2f;
        public Vector3 scale = Vector3.one;
        public Color bodyTint = new Color(0.82f, 0.24f, 0.2f, 1f);
        public bool applyBodyTint = true;
        public int goldReward = 50;

        [Header("AI Behavior")]
        [Range(0f, 1f)] public float aggression = 0.5f;
        public float attackCooldown = 1.6f;
        public float preferredCombatRange = 2.4f;
        public float telegraphDuration = 0.4f;
        public float recoverDuration = 0.65f;
        [Range(0f, 1f)] public float heavyAttackChance = 0.35f;
        [Range(0f, 1f)] public float blockReactionChance = 0.2f;

        [Header("Ranged Sky Egg Sniper")]
        public bool isRangedSniper;
        public GameObject eggProjectilePrefab;
        public float hoverAltitude = 2.85f;
        public float aimDuration = 1.12f;
        public float aimLockWindow = 0.30f;
        public float eggProjectileSpeed = 25f;
        public float eggDamage = 18f;
        [Min(1)] public int eggBurstCount = 1;
        public float eggBurstInterval = 0.24f;
        public float minKiteDistance = 5.2f;
        public float maxKiteDistance = 11.2f;

        [Header("Boss Phase 2 (HP < Threshold)")]
        [Range(0.1f, 0.9f)] public float phase2HealthThreshold = 0.5f;
        public float phase2CooldownMultiplier = 0.62f;
        public float phase2SpeedMultiplier = 1.22f;
        public float phase2RecoverMultiplier = 0.72f;
        public float shockwaveDamage = 34f;
        public float shockwaveRadius = 5.0f;
        public float shockwaveCooldown = 6.0f;
        public float shockwaveTelegraphDuration = 0.55f;
    }
}
