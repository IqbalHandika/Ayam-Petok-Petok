using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CluckOfTheColosseum
{
    public enum MatchState
    {
        Menu,
        Countdown,
        Fighting,
        Upgrade,
        Victory,
        Defeat
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private ArenaCameraController arenaCamera;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private Transform playerSpawnPoint;
        [SerializeField] private Transform enemySpawnPoint;

        [Header("Wave Progression")]
        [SerializeField] private List<EnemyConfigSO> waveConfigs = new List<EnemyConfigSO>();
        [SerializeField] private GameObject defaultEnemyPrefab;
        [SerializeField] private GameObject rangedEnemyPrefab;
        [SerializeField] private GameObject eggProjectilePrefab;
        [SerializeField] private bool autoStartOnSceneLoad = true;
        [SerializeField] private bool enforceFourWaveEscalation = true;

        [Header("Timing")]
        [SerializeField] private float countdownStepDuration = 0.7f;
        [SerializeField] private float postKODelay = 1.25f;

        [Header("Scenes")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string arenaSceneName = "ArenaBattle";

        private readonly List<EnemyAIController> activeEnemies = new List<EnemyAIController>();
        private readonly Dictionary<EnemyAIController, Action> enemyDeathHandlers = new Dictionary<EnemyAIController, Action>();
        private readonly List<EnemyConfigSO> runtimeCreatedConfigs = new List<EnemyConfigSO>();

        private EnemyAIController primaryEnemy;
        private Coroutine flowRoutine;
        private bool waveRosterNormalized;

        public MatchState CurrentState { get; private set; } = MatchState.Menu;
        public int CurrentWaveIndex { get; private set; }
        public int TotalWaves => waveConfigs != null ? waveConfigs.Count : 0;
        public EnemyConfigSO CurrentWaveConfig =>
            waveConfigs != null && CurrentWaveIndex >= 0 && CurrentWaveIndex < waveConfigs.Count
                ? waveConfigs[CurrentWaveIndex]
                : null;
        public bool IsTutorialWave => CurrentWaveConfig != null && CurrentWaveConfig.isTutorialWave;
        public PlayerController Player => playerController;
        public EnemyAIController CurrentEnemy => GetPrimaryLivingEnemy();
        public IReadOnlyList<EnemyAIController> ActiveEnemies => activeEnemies;
        public int TotalWaveEnemyCount => activeEnemies.Count;
        public int AliveEnemyCount => CountAliveEnemies();
        public UpgradeManager Upgrades => upgradeManager;

        public event Action<MatchState> OnMatchStateChanged;
        public event Action<int, EnemyConfigSO, FighterStats> OnWaveStarted;
        public event Action<string> OnCountdownTick;
        public event Action OnBossPhase2Triggered;
        public event Action<EnemyAIController, int> OnEnemyDefeated;
        public event Action<EnemyAIController> OnPrimaryEnemyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (upgradeManager == null)
            {
                upgradeManager = GetComponent<UpgradeManager>();
                if (upgradeManager == null)
                {
                    upgradeManager = gameObject.AddComponent<UpgradeManager>();
                }
            }

            if (playerController == null)
            {
                playerController = FindAnyObjectByType<PlayerController>();
            }

            if (arenaCamera == null)
            {
                arenaCamera = FindAnyObjectByType<ArenaCameraController>();
            }

            EnsureFourWaveProgression();
            EnsureSupportOverlays();
        }

        private void Start()
        {
            AudioManager.Instance?.PlayArenaBGM();

            if (autoStartOnSceneLoad && playerController != null && waveConfigs.Count > 0)
            {
                StartNewRun();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFighterEvents();
            for (int i = 0; i < runtimeCreatedConfigs.Count; i++)
            {
                if (runtimeCreatedConfigs[i] != null)
                {
                    Destroy(runtimeCreatedConfigs[i]);
                }
            }
            runtimeCreatedConfigs.Clear();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void StartNewRun()
        {
            StopFlowRoutine();
            Time.timeScale = 1f;

            upgradeManager.ResetRun();
            CurrentWaveIndex = 0;
            StartWave(CurrentWaveIndex);
        }

        public void StartWave(int waveIndex)
        {
            if (waveConfigs == null || waveConfigs.Count == 0)
            {
                Debug.LogWarning("[GameManager] No EnemyConfigSO waves assigned.");
                return;
            }

            StopFlowRoutine();
            UnsubscribeFighterEvents();
            ClearActiveEnemies();

            CurrentWaveIndex = Mathf.Clamp(waveIndex, 0, waveConfigs.Count - 1);
            EnemyConfigSO waveConfig = waveConfigs[CurrentWaveIndex];

            Vector3 pSpawnPos = playerSpawnPoint != null ? playerSpawnPoint.position : new Vector3(0f, 0.05f, -5.5f);
            Quaternion pSpawnRot = playerSpawnPoint != null ? playerSpawnPoint.rotation : Quaternion.identity;
            Vector3 eSpawnPos = enemySpawnPoint != null ? enemySpawnPoint.position : new Vector3(0f, 0.05f, 5.5f);

            // Reset player & apply persistent run upgrades
            if (playerController != null)
            {
                playerController.SetInputEnabled(false);
                if (playerController.Stats != null)
                {
                    upgradeManager.ApplyToPlayer(playerController.Stats);
                }
                playerController.Combat.ResetForRound(pSpawnPos, pSpawnRot);
            }

            SpawnWaveEnemies(waveConfig, pSpawnPos, eSpawnPos);

            primaryEnemy = GetPrimaryLivingEnemy();
            Transform focusEnemyTransform = primaryEnemy != null ? primaryEnemy.transform : null;

            if (playerController != null)
            {
                playerController.SetTarget(focusEnemyTransform);
            }

            if (arenaCamera != null)
            {
                arenaCamera.SetTargets(
                    playerController != null ? playerController.transform : null,
                    focusEnemyTransform);
            }

            SubscribeFighterEvents();
            OnWaveStarted?.Invoke(CurrentWaveIndex, waveConfig, primaryEnemy != null ? primaryEnemy.Stats : null);

            flowRoutine = StartCoroutine(CountdownThenFightRoutine());
        }

        public EnemyAIController GetBestTargetFor(Vector3 position, Vector3 facingDir)
        {
            EnemyAIController best = null;
            float bestScore = float.MaxValue;
            Vector3 flatFacing = new Vector3(facingDir.x, 0f, facingDir.z);
            bool hasFacing = flatFacing.sqrMagnitude > 0.01f;
            if (hasFacing) flatFacing.Normalize();

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyAIController enemy = activeEnemies[i];
                if (enemy == null || enemy.Stats == null || enemy.Stats.IsDead)
                {
                    continue;
                }

                Vector3 delta = enemy.transform.position - position;
                delta.y = 0f;
                float dist = delta.magnitude;

                // Slight preference for enemies in front of the player
                float facingBonus = 0f;
                if (hasFacing && dist > 0.05f)
                {
                    float dot = Vector3.Dot(flatFacing, delta / dist);
                    facingBonus = (1f - dot) * 1.15f;
                }

                float score = dist + facingBonus;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }

            return best;
        }

        public EnemyAIController GetPrimaryLivingEnemy()
        {
            // Always prioritize a living Boss for the main HUD bar
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyAIController enemy = activeEnemies[i];
                if (enemy != null && enemy.IsBoss && enemy.Stats != null && !enemy.Stats.IsDead)
                {
                    return enemy;
                }
            }

            if (primaryEnemy != null && primaryEnemy.Stats != null && !primaryEnemy.Stats.IsDead)
            {
                return primaryEnemy;
            }

            if (playerController != null)
            {
                EnemyAIController nearest = GetBestTargetFor(playerController.transform.position, playerController.transform.forward);
                if (nearest != null)
                {
                    return nearest;
                }
            }

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyAIController enemy = activeEnemies[i];
                if (enemy != null && enemy.Stats != null && !enemy.Stats.IsDead)
                {
                    return enemy;
                }
            }

            return activeEnemies.Count > 0 ? activeEnemies[0] : null;
        }

        public bool PurchaseUpgrade(UpgradeType type)
        {
            if (CurrentState != MatchState.Upgrade)
            {
                return false;
            }

            FighterStats pStats = playerController != null ? playerController.Stats : null;
            bool bought = upgradeManager.TryPurchaseUpgrade(type, pStats);
            if (bought)
            {
                AudioManager.Instance?.PlayLevelUp();
            }
            return bought;
        }

        public void ProceedToNextWave()
        {
            if (CurrentState != MatchState.Upgrade)
            {
                return;
            }

            int nextWave = CurrentWaveIndex + 1;
            if (nextWave < waveConfigs.Count)
            {
                StartWave(nextWave);
            }
            else
            {
                SetMatchState(MatchState.Victory);
            }
        }

        public void RetryCurrentWave()
        {
            StartWave(CurrentWaveIndex);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                StartNewRun();
            }
        }

        public void LoadArenaScene()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(arenaSceneName))
            {
                SceneManager.LoadScene(arenaSceneName);
            }
        }

        private void EnsureFourWaveProgression()
        {
            if (!enforceFourWaveEscalation || waveRosterNormalized)
            {
                return;
            }

            waveRosterNormalized = true;

            // If scene still holds the legacy 3-wave list (Wave1, Wave2, Boss), upgrade seamlessly to 4-wave escalation:
            // Wave 1: Tutorial (1 Rookie), Wave 2: 1 Armored Melee + 1 Sky Egg Sniper,
            // Wave 3: 2 Iron Centurion Melees + 1 Elite 2-Burst Sniper, Wave 4: Boss + 2 Keroco Melees + 1 Royal Sniper
            if (waveConfigs != null && waveConfigs.Count == 3 && waveConfigs[2] != null && waveConfigs[2].isBoss)
            {
                EnemyConfigSO origW1 = waveConfigs[0];
                EnemyConfigSO origW2 = waveConfigs[1];
                EnemyConfigSO origBoss = waveConfigs[2];

                GameObject gruntPrefab = origW1 != null && origW1.enemyPrefab != null
                    ? origW1.enemyPrefab
                    : (origW2 != null && origW2.enemyPrefab != null ? origW2.enemyPrefab : defaultEnemyPrefab);
                GameObject sniperPrefab = rangedEnemyPrefab != null ? rangedEnemyPrefab : gruntPrefab;
                GameObject bossPrefab = origBoss.enemyPrefab != null ? origBoss.enemyPrefab : gruntPrefab;

                // Wave 1: Tutorial Duel (1 Rookie Rooster)
                EnemyConfigSO w1 = CreateRuntimeConfig(
                    "Wave1_TutorialRooster",
                    "Rookie Rooster",
                    "Tutorial Warmup (1v1)",
                    gruntPrefab,
                    isBoss: false,
                    isTutorial: true,
                    spawnCount: 1,
                    minionCount: 0,
                    minionCfg: null,
                    maxHP: 100f,
                    lightDmg: 9f,
                    heavyDmg: 18f,
                    speed: 5.1f,
                    scale: Vector3.one,
                    gold: 65,
                    aggro: 0.48f,
                    cooldown: 1.55f,
                    range: 2.35f,
                    telegraph: 0.44f,
                    recover: 0.68f,
                    heavyChance: 0.28f,
                    blockChance: 0.16f);

                // Wave 2 Sky Egg Sniper companion
                EnemyConfigSO w2Sniper = CreateRangedSniperConfig(
                    "Wave2_SkyEggSniper",
                    "Sky Egg Sniper",
                    "Ranged Hover Bombardier",
                    sniperPrefab,
                    maxHP: 105f,
                    eggDamage: 17f,
                    eggSpeed: 24.5f,
                    hoverAlt: 2.85f,
                    aimDuration: 1.12f,
                    aimLockWindow: 0.30f,
                    burstCount: 1,
                    cooldown: 2.15f,
                    moveSpeed: 5.4f,
                    gold: 35);

                // Wave 2: 1 Armored Melee + 1 Sky Egg Sniper!
                EnemyConfigSO w2 = CreateRuntimeConfig(
                    "Wave2_MeleeAndSniper",
                    "Armored Rooster",
                    "Melee + Sky Egg Sniper",
                    gruntPrefab,
                    isBoss: false,
                    isTutorial: false,
                    spawnCount: 1,
                    minionCount: 0,
                    minionCfg: null,
                    maxHP: 135f,
                    lightDmg: 13f,
                    heavyDmg: 26f,
                    speed: 5.55f,
                    scale: new Vector3(1.10f, 1.10f, 1.10f),
                    gold: 105,
                    aggro: 0.74f,
                    cooldown: 1.18f,
                    range: 2.45f,
                    telegraph: 0.38f,
                    recover: 0.50f,
                    heavyChance: 0.42f,
                    blockChance: 0.30f);
                w2.rangedMinionCount = 1;
                w2.rangedMinionConfig = w2Sniper;

                // Wave 3 Elite 2-Burst Sky Egg Sniper
                EnemyConfigSO w3Sniper = CreateRangedSniperConfig(
                    "Wave3_EliteEggSniper",
                    "Elite Egg Sniper",
                    "Double-Egg Hover Ace",
                    sniperPrefab,
                    maxHP: 120f,
                    eggDamage: 18f,
                    eggSpeed: 26.5f,
                    hoverAlt: 3.05f,
                    aimDuration: 1.00f,
                    aimLockWindow: 0.28f,
                    burstCount: 2,
                    cooldown: 2.05f,
                    moveSpeed: 5.65f,
                    gold: 45);

                // Wave 3: 2 Iron Centurion Melees + 1 Elite 2-Burst Sky Egg Sniper (3 Enemies)
                EnemyConfigSO w3 = CreateRuntimeConfig(
                    "Wave3_TripleFlock",
                    "Iron Centurion",
                    "2 Melees + Elite Sniper",
                    gruntPrefab,
                    isBoss: false,
                    isTutorial: false,
                    spawnCount: 2,
                    minionCount: 0,
                    minionCfg: null,
                    maxHP: 140f,
                    lightDmg: 14f,
                    heavyDmg: 28f,
                    speed: 5.8f,
                    scale: new Vector3(1.14f, 1.14f, 1.14f),
                    gold: 150,
                    aggro: 0.80f,
                    cooldown: 1.08f,
                    range: 2.5f,
                    telegraph: 0.36f,
                    recover: 0.46f,
                    heavyChance: 0.46f,
                    blockChance: 0.34f);
                w3.rangedMinionCount = 1;
                w3.rangedMinionConfig = w3Sniper;

                // Boss Minion Melee Keroco Profile (2 agile melee guards)
                EnemyConfigSO kerocoMeleeCfg = CreateRuntimeConfig(
                    "BossMinion_KerocoGuard",
                    "Arena Keroco",
                    "Emperor's Guard",
                    gruntPrefab,
                    isBoss: false,
                    isTutorial: false,
                    spawnCount: 1,
                    minionCount: 0,
                    minionCfg: null,
                    maxHP: 95f,
                    lightDmg: 12f,
                    heavyDmg: 24f,
                    speed: 5.7f,
                    scale: new Vector3(0.95f, 0.95f, 0.95f),
                    gold: 30,
                    aggro: 0.72f,
                    cooldown: 1.32f,
                    range: 2.35f,
                    telegraph: 0.38f,
                    recover: 0.52f,
                    heavyChance: 0.36f,
                    blockChance: 0.24f);

                // Boss Minion Royal Sky Egg Sniper (1 ranged hover guard)
                EnemyConfigSO kerocoSniperCfg = CreateRangedSniperConfig(
                    "BossMinion_RoyalEggSniper",
                    "Royal Egg Sniper",
                    "Emperor's Sky Guard",
                    sniperPrefab,
                    maxHP: 95f,
                    eggDamage: 18f,
                    eggSpeed: 26f,
                    hoverAlt: 3.15f,
                    aimDuration: 1.02f,
                    aimLockWindow: 0.28f,
                    burstCount: 2,
                    cooldown: 2.25f,
                    moveSpeed: 5.55f,
                    gold: 35);

                // Wave 4: Final Boss + 2 Melee Keroco + 1 Royal Sky Egg Sniper (Boss + 3 Keroco)
                EnemyConfigSO w4 = CreateRuntimeConfig(
                    "Wave4_BossAndGuards",
                    "Emperor Cluckius",
                    "Grand Champion + 3 Keroco",
                    bossPrefab,
                    isBoss: true,
                    isTutorial: false,
                    spawnCount: 1,
                    minionCount: 2,
                    minionCfg: kerocoMeleeCfg,
                    maxHP: 340f,
                    lightDmg: 20f,
                    heavyDmg: 38f,
                    speed: 6.1f,
                    scale: new Vector3(1.38f, 1.38f, 1.38f),
                    gold: 260,
                    aggro: 0.90f,
                    cooldown: 0.96f,
                    range: 2.9f,
                    telegraph: 0.36f,
                    recover: 0.44f,
                    heavyChance: 0.52f,
                    blockChance: 0.38f);
                w4.rangedMinionCount = 1;
                w4.rangedMinionConfig = kerocoSniperCfg;

                w4.phase2HealthThreshold = 0.55f;
                w4.phase2CooldownMultiplier = 0.54f;
                w4.phase2SpeedMultiplier = 1.28f;
                w4.phase2RecoverMultiplier = 0.65f;
                w4.shockwaveDamage = 42f;
                w4.shockwaveRadius = 5.5f;
                w4.shockwaveCooldown = 4.4f;
                w4.shockwaveTelegraphDuration = 0.48f;

                waveConfigs = new List<EnemyConfigSO> { w1, w2, w3, w4 };
            }
        }

        private EnemyConfigSO CreateRangedSniperConfig(
            string assetName,
            string enemyName,
            string subtitle,
            GameObject prefab,
            float maxHP,
            float eggDamage,
            float eggSpeed,
            float hoverAlt,
            float aimDuration,
            float aimLockWindow,
            int burstCount,
            float cooldown,
            float moveSpeed,
            int gold)
        {
            EnemyConfigSO cfg = CreateRuntimeConfig(
                assetName,
                enemyName,
                subtitle,
                prefab,
                isBoss: false,
                isTutorial: false,
                spawnCount: 1,
                minionCount: 0,
                minionCfg: null,
                maxHP: maxHP,
                lightDmg: 10f,
                heavyDmg: eggDamage,
                speed: moveSpeed,
                scale: new Vector3(1.02f, 1.02f, 1.02f),
                gold: gold,
                aggro: 0.85f,
                cooldown: cooldown,
                range: 8.5f,
                telegraph: aimDuration,
                recover: 0.52f,
                heavyChance: 0.5f,
                blockChance: 0.15f);

            cfg.isRangedSniper = true;
            cfg.eggProjectilePrefab = eggProjectilePrefab;
            cfg.hoverAltitude = hoverAlt;
            cfg.aimDuration = aimDuration;
            cfg.aimLockWindow = aimLockWindow;
            cfg.eggProjectileSpeed = eggSpeed;
            cfg.eggDamage = eggDamage;
            cfg.eggBurstCount = Mathf.Max(1, burstCount);
            cfg.eggBurstInterval = 0.24f;
            cfg.minKiteDistance = 5.4f;
            cfg.maxKiteDistance = 11.4f;
            return cfg;
        }

        private EnemyConfigSO CreateRuntimeConfig(
            string assetName,
            string enemyName,
            string subtitle,
            GameObject prefab,
            bool isBoss,
            bool isTutorial,
            int spawnCount,
            int minionCount,
            EnemyConfigSO minionCfg,
            float maxHP,
            float lightDmg,
            float heavyDmg,
            float speed,
            Vector3 scale,
            int gold,
            float aggro,
            float cooldown,
            float range,
            float telegraph,
            float recover,
            float heavyChance,
            float blockChance)
        {
            EnemyConfigSO cfg = ScriptableObject.CreateInstance<EnemyConfigSO>();
            cfg.name = assetName;
            cfg.enemyName = enemyName;
            cfg.subtitle = subtitle;
            cfg.enemyPrefab = prefab;
            cfg.isBoss = isBoss;
            cfg.isTutorialWave = isTutorial;
            cfg.spawnCount = Mathf.Max(1, spawnCount);
            cfg.minionCount = Mathf.Max(0, minionCount);
            cfg.minionConfig = minionCfg;
            cfg.maxHP = maxHP;
            cfg.lightDamage = lightDmg;
            cfg.heavyDamage = heavyDmg;
            cfg.moveSpeed = speed;
            cfg.scale = scale;
            cfg.applyBodyTint = false;
            cfg.goldReward = gold;
            cfg.aggression = aggro;
            cfg.attackCooldown = cooldown;
            cfg.preferredCombatRange = range;
            cfg.telegraphDuration = telegraph;
            cfg.recoverDuration = recover;
            cfg.heavyAttackChance = heavyChance;
            cfg.blockReactionChance = blockChance;
            runtimeCreatedConfigs.Add(cfg);
            return cfg;
        }

        private void EnsureSupportOverlays()
        {
            if (FindAnyObjectByType<WaveTutorialOverlay>() == null)
            {
                GameObject tutObj = new GameObject("WaveTutorialOverlay");
                tutObj.AddComponent<WaveTutorialOverlay>();
            }

            if (FindAnyObjectByType<EnemyOverheadHealthBarManager>() == null)
            {
                GameObject hpObj = new GameObject("EnemyOverheadHealthBarManager");
                hpObj.AddComponent<EnemyOverheadHealthBarManager>();
            }
        }

        private void SpawnWaveEnemies(EnemyConfigSO waveConfig, Vector3 playerSpawnPos, Vector3 baseEnemySpawnPos)
        {
            int primaryCount = Mathf.Max(1, waveConfig.spawnCount);
            int minionCount = Mathf.Max(0, waveConfig.minionCount);
            int rangedCount = Mathf.Max(0, waveConfig.rangedMinionCount);
            int totalToSpawn = primaryCount + minionCount + rangedCount;

            GameObject primaryPrefab = waveConfig.enemyPrefab != null ? waveConfig.enemyPrefab : defaultEnemyPrefab;
            if (primaryPrefab == null)
            {
                Debug.LogError($"[GameManager] Missing enemy prefab for wave {CurrentWaveIndex + 1} ({waveConfig.enemyName}).");
                return;
            }

            Vector3 spawnDir = baseEnemySpawnPos - playerSpawnPos;
            spawnDir.y = 0f;
            float baseDist = spawnDir.magnitude > 1f ? spawnDir.magnitude : 11f;
            Vector3 centerOrigin = Vector3.zero;
            float spawnRadius = Mathf.Clamp(baseDist * 0.55f, 5.2f, 8.2f);
            float baseAngleDeg = Mathf.Atan2(baseEnemySpawnPos.x, baseEnemySpawnPos.z) * Mathf.Rad2Deg;

            // Spawn primary enemy/enemies in an arc facing the player
            for (int i = 0; i < primaryCount; i++)
            {
                float arcOffset = primaryCount == 1
                    ? (rangedCount > 0 && !waveConfig.isBoss ? -22f : 0f)
                    : Mathf.Lerp(-38f, 38f, (float)i / (primaryCount - 1));
                float angleRad = (baseAngleDeg + arcOffset) * Mathf.Deg2Rad;
                Vector3 pos = centerOrigin + new Vector3(Mathf.Sin(angleRad) * spawnRadius, 0.05f, Mathf.Cos(angleRad) * spawnRadius);
                Quaternion rot = LookFlatRotation(pos, playerSpawnPos);

                string label = primaryCount > 1
                    ? $"Wave{CurrentWaveIndex + 1}_{waveConfig.enemyName.Replace(" ", string.Empty)}_{i + 1}"
                    : $"Wave{CurrentWaveIndex + 1}_{waveConfig.enemyName.Replace(" ", string.Empty)}";

                SpawnSingleEnemy(primaryPrefab, waveConfig, pos, rot, label, i, totalToSpawn, isMinion: false);
            }

            // Spawn melee keroco minions flanking around the Boss
            if (minionCount > 0)
            {
                EnemyConfigSO minionCfg = waveConfig.minionConfig != null
                    ? waveConfig.minionConfig
                    : CreateFallbackMinionConfig();
                GameObject minionPrefab = minionCfg.enemyPrefab != null ? minionCfg.enemyPrefab : defaultEnemyPrefab;
                if (minionPrefab == null) minionPrefab = primaryPrefab;

                float minionRadius = Mathf.Clamp(spawnRadius + 1.0f, 6.0f, 9.0f);
                for (int m = 0; m < minionCount; m++)
                {
                    float arcOffset = minionCount == 1
                        ? -42f
                        : Mathf.Lerp(-56f, 56f, (float)m / (minionCount - 1));
                    float angleRad = (baseAngleDeg + arcOffset) * Mathf.Deg2Rad;
                    Vector3 pos = centerOrigin + new Vector3(Mathf.Sin(angleRad) * minionRadius, 0.05f, Mathf.Cos(angleRad) * minionRadius);
                    Quaternion rot = LookFlatRotation(pos, playerSpawnPos);

                    string label = $"Wave{CurrentWaveIndex + 1}_KerocoGuard_{m + 1}";
                    SpawnSingleEnemy(minionPrefab, minionCfg, pos, rot, label, primaryCount + m, totalToSpawn, isMinion: true);
                }
            }

            // Spawn Ranged Sky Egg Snipers in back-flank elevated-ready positions
            if (rangedCount > 0)
            {
                EnemyConfigSO sniperCfg = waveConfig.rangedMinionConfig != null
                    ? waveConfig.rangedMinionConfig
                    : CreateRangedSniperConfig("Fallback_SkyEggSniper", "Sky Egg Sniper", "Ranged Hover Bombardier",
                        rangedEnemyPrefab != null ? rangedEnemyPrefab : defaultEnemyPrefab,
                        105f, 17f, 25f, 2.9f, 1.1f, 0.3f, 1, 2.2f, 5.5f, 35);

                if (sniperCfg.eggProjectilePrefab == null && eggProjectilePrefab != null)
                {
                    sniperCfg.eggProjectilePrefab = eggProjectilePrefab;
                }

                GameObject sniperPrefab = sniperCfg.enemyPrefab != null
                    ? sniperCfg.enemyPrefab
                    : (rangedEnemyPrefab != null ? rangedEnemyPrefab : primaryPrefab);

                float sniperRadius = Mathf.Clamp(spawnRadius + 2.4f, 7.6f, 10.6f);
                for (int r = 0; r < rangedCount; r++)
                {
                    float arcOffset = rangedCount == 1
                        ? (waveConfig.isBoss ? 0f : 32f)
                        : Mathf.Lerp(-48f, 48f, (float)r / (rangedCount - 1));
                    float angleRad = (baseAngleDeg + arcOffset) * Mathf.Deg2Rad;
                    Vector3 pos = centerOrigin + new Vector3(Mathf.Sin(angleRad) * sniperRadius, 0.05f, Mathf.Cos(angleRad) * sniperRadius);
                    Quaternion rot = LookFlatRotation(pos, playerSpawnPos);

                    string label = $"Wave{CurrentWaveIndex + 1}_SkyEggSniper_{r + 1}";
                    SpawnSingleEnemy(sniperPrefab, sniperCfg, pos, rot, label, primaryCount + minionCount + r, totalToSpawn, isMinion: waveConfig.isBoss);
                }
            }
        }

        private EnemyConfigSO CreateFallbackMinionConfig()
        {
            return CreateRuntimeConfig(
                "Fallback_KerocoGuard",
                "Arena Keroco",
                "Boss Minion",
                defaultEnemyPrefab,
                isBoss: false,
                isTutorial: false,
                spawnCount: 1,
                minionCount: 0,
                minionCfg: null,
                maxHP: 75f,
                lightDmg: 10f,
                heavyDmg: 20f,
                speed: 5.5f,
                scale: new Vector3(0.94f, 0.94f, 0.94f),
                gold: 25,
                aggro: 0.62f,
                cooldown: 1.5f,
                range: 2.35f,
                telegraph: 0.42f,
                recover: 0.6f,
                heavyChance: 0.3f,
                blockChance: 0.2f);
        }

        private void SpawnSingleEnemy(
            GameObject prefab,
            EnemyConfigSO cfg,
            Vector3 spawnPos,
            Quaternion spawnRot,
            string objName,
            int slotIndex,
            int totalCount,
            bool isMinion)
        {
            GameObject enemyObj = Instantiate(prefab, spawnPos, spawnRot);
            enemyObj.name = objName;

            EnemyAIController enemyAI = enemyObj.GetComponent<EnemyAIController>();
            if (enemyAI == null)
            {
                enemyAI = enemyObj.AddComponent<EnemyAIController>();
            }

            enemyAI.Initialize(cfg, playerController != null ? playerController.transform : null);
            enemyAI.ConfigureFlankSlot(slotIndex, totalCount, isMinion);
            enemyAI.SetAIEnabled(false);
            enemyAI.Combat.ResetForRound(spawnPos, spawnRot);

            activeEnemies.Add(enemyAI);
        }

        private static Quaternion LookFlatRotation(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.Euler(0f, 180f, 0f);
        }

        private void ClearActiveEnemies()
        {
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                if (activeEnemies[i] != null)
                {
                    Destroy(activeEnemies[i].gameObject);
                }
            }
            activeEnemies.Clear();
            primaryEnemy = null;
        }

        private int CountAliveEnemies()
        {
            int alive = 0;
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyAIController e = activeEnemies[i];
                if (e != null && e.Stats != null && !e.Stats.IsDead)
                {
                    alive++;
                }
            }
            return alive;
        }

        private IEnumerator CountdownThenFightRoutine()
        {
            SetMatchState(MatchState.Countdown);

            string[] steps = { "3", "2", "1" };
            for (int i = 0; i < steps.Length; i++)
            {
                AudioManager.Instance?.PlayCountdownBeep();
                OnCountdownTick?.Invoke(steps[i]);
                yield return new WaitForSeconds(countdownStepDuration);
            }

            AudioManager.Instance?.PlayFightHorn();
            OnCountdownTick?.Invoke("FIGHT!");
            SetMatchState(MatchState.Fighting);
            SetCombatActive(true);

            yield return new WaitForSeconds(0.6f);
            OnCountdownTick?.Invoke(string.Empty);
            flowRoutine = null;
        }

        private void HandleSingleEnemyDied(EnemyAIController deadEnemy)
        {
            if (CurrentState != MatchState.Fighting)
            {
                return;
            }

            // Disable collider on defeated chicken so player isn't blocked by corpses in multi-enemy waves
            if (deadEnemy != null)
            {
                CharacterController cc = deadEnemy.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.enabled = false;
                }
                deadEnemy.SetAIEnabled(false);
            }

            int remaining = CountAliveEnemies();
            OnEnemyDefeated?.Invoke(deadEnemy, remaining);

            if (remaining > 0)
            {
                // Award small bonus gold immediately for knocking out a minion/squadmate
                if (deadEnemy != null && deadEnemy.IsMinion && deadEnemy.Config != null)
                {
                    upgradeManager.AddGold(deadEnemy.Config.goldReward);
                }

                // Smoothly switch focus to the next living enemy
                primaryEnemy = GetPrimaryLivingEnemy();
                Transform nextTransform = primaryEnemy != null ? primaryEnemy.transform : null;
                if (playerController != null)
                {
                    playerController.SetTarget(nextTransform);
                }
                if (arenaCamera != null)
                {
                    arenaCamera.SetTargets(playerController != null ? playerController.transform : null, nextTransform);
                }

                OnPrimaryEnemyChanged?.Invoke(primaryEnemy);
                return;
            }

            // All enemies in this wave defeated!
            StopFlowRoutine();
            SetCombatActive(false);

            EnemyConfigSO waveConfig = CurrentWaveConfig;
            if (waveConfig != null)
            {
                upgradeManager.AddGold(waveConfig.goldReward);
            }

            flowRoutine = StartCoroutine(HandleRoundWonRoutine());
        }

        private void HandlePlayerDied()
        {
            if (CurrentState != MatchState.Fighting)
            {
                return;
            }

            StopFlowRoutine();
            SetCombatActive(false);
            AudioManager.Instance?.PlayPlayerKO();
            flowRoutine = StartCoroutine(HandleRoundLostRoutine());
        }

        private void HandleBossPhase2Entered()
        {
            AudioManager.Instance?.PlayBossPhase2();
            OnBossPhase2Triggered?.Invoke();
        }

        private IEnumerator HandleRoundWonRoutine()
        {
            OnCountdownTick?.Invoke("K.O.!");
            yield return new WaitForSeconds(postKODelay);
            OnCountdownTick?.Invoke(string.Empty);

            bool isFinalWave = CurrentWaveIndex >= waveConfigs.Count - 1;
            if (isFinalWave)
            {
                AudioManager.Instance?.PlayVictory();
            }
            SetMatchState(isFinalWave ? MatchState.Victory : MatchState.Upgrade);
            flowRoutine = null;
        }

        private IEnumerator HandleRoundLostRoutine()
        {
            OnCountdownTick?.Invoke("DEFEATED!");
            yield return new WaitForSeconds(postKODelay);
            OnCountdownTick?.Invoke(string.Empty);

            SetMatchState(MatchState.Defeat);
            flowRoutine = null;
        }

        private void SetCombatActive(bool active)
        {
            if (playerController != null)
            {
                playerController.SetInputEnabled(active);
            }

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyAIController enemy = activeEnemies[i];
                if (enemy != null && enemy.Stats != null && !enemy.Stats.IsDead)
                {
                    enemy.SetAIEnabled(active);
                }
            }
        }

        private void SubscribeFighterEvents()
        {
            if (playerController != null && playerController.Stats != null)
            {
                playerController.Stats.OnDied += HandlePlayerDied;
            }

            enemyDeathHandlers.Clear();
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyAIController enemy = activeEnemies[i];
                if (enemy == null) continue;

                if (enemy.Stats != null)
                {
                    EnemyAIController captured = enemy;
                    Action deathHandler = () => HandleSingleEnemyDied(captured);
                    enemyDeathHandlers[captured] = deathHandler;
                    captured.Stats.OnDied += deathHandler;
                }

                enemy.OnBossPhase2Entered += HandleBossPhase2Entered;
            }
        }

        private void UnsubscribeFighterEvents()
        {
            if (playerController != null && playerController.Stats != null)
            {
                playerController.Stats.OnDied -= HandlePlayerDied;
            }

            foreach (KeyValuePair<EnemyAIController, Action> kvp in enemyDeathHandlers)
            {
                if (kvp.Key != null && kvp.Key.Stats != null)
                {
                    kvp.Key.Stats.OnDied -= kvp.Value;
                }
            }
            enemyDeathHandlers.Clear();

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                if (activeEnemies[i] != null)
                {
                    activeEnemies[i].OnBossPhase2Entered -= HandleBossPhase2Entered;
                }
            }
        }

        private void SetMatchState(MatchState newState)
        {
            CurrentState = newState;
            OnMatchStateChanged?.Invoke(newState);
        }

        private void StopFlowRoutine()
        {
            if (flowRoutine != null)
            {
                StopCoroutine(flowRoutine);
                flowRoutine = null;
            }
        }
    }
}
