using UnityEngine;
using UnityEngine.UI;

namespace CluckOfTheColosseum
{
    public class HUDController : MonoBehaviour
    {
        [Header("Player HUD")]
        [SerializeField] private Image playerHealthFill;
        [SerializeField] private Text playerHealthText;
        [SerializeField] private Image playerStaminaFill;
        [SerializeField] private Text playerStaminaText;
        [SerializeField] private Text goldText;
        [SerializeField] private Image playerPortraitImage;

        [Header("Enemy HUD")]
        [SerializeField] private GameObject enemyHudGroup;
        [SerializeField] private Image enemyHealthFill;
        [SerializeField] private Text enemyHealthText;
        [SerializeField] private Text enemyNameText;
        [SerializeField] private Text enemySubtitleText;
        [SerializeField] private Image enemyPortraitImage;
        [SerializeField] private Sprite regularEnemyPortrait;
        [SerializeField] private Sprite bossEnemyPortrait;
        [SerializeField] private GameObject bossPhase2Badge;

        [Header("Skill Cooldown Overlays (Radial 360)")]
        [SerializeField] private Image peckCooldownOverlay;
        [SerializeField] private Image jumpKickCooldownOverlay;
        [SerializeField] private Image blockActiveHighlight;
        [SerializeField] private Image dashCooldownOverlay;
        [SerializeField] private Text airStatusText;

        [Header("Wave & Center Banner")]
        [SerializeField] private Text waveIndicatorText;
        [SerializeField] private Text centerBannerText;

        [Header("Panels")]
        [SerializeField] private UpgradeUIController upgradeUI;
        [SerializeField] private GameObject endMatchPanel;
        [SerializeField] private Text endMatchTitleText;
        [SerializeField] private Text endMatchSubtitleText;
        [SerializeField] private Button retryWaveButton;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Animation")]
        [SerializeField] private float barSmoothSpeed = 12f;

        private GameManager gameManager;
        private FighterStats playerStats;
        private CombatController playerCombat;
        private FighterStats enemyStats;

        private float targetPlayerHP = 1f;
        private float targetPlayerStamina = 1f;
        private float targetEnemyHP = 1f;

        private string countdownBanner = string.Empty;
        private float bossBannerTimer;
        private float bannerPopTimer;

        private void Awake()
        {
            if (retryWaveButton != null)
            {
                retryWaveButton.onClick.AddListener(OnRetryWaveClicked);
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        private void Start()
        {
            BindToGameManager();
            HideAllModalPanels();
            SyncAllState();
        }

        private void OnDestroy()
        {
            UnbindAll();
        }

        private void Update()
        {
            if (gameManager == null)
            {
                BindToGameManager();
            }

            SmoothFillBar(playerHealthFill, targetPlayerHP);
            SmoothFillBar(playerStaminaFill, targetPlayerStamina);
            SmoothFillBar(enemyHealthFill, targetEnemyHP);

            SyncActiveTargetEnemyHud();
            UpdateSkillCooldowns();
            UpdateCenterBanner();
        }

        private void SyncActiveTargetEnemyHud()
        {
            if (gameManager == null || gameManager.CurrentState != MatchState.Fighting || gameManager.Player == null)
            {
                return;
            }

            // In Boss waves, keep Boss pinned on the main HUD bar while Boss is alive
            EnemyAIController primary = gameManager.GetPrimaryLivingEnemy();
            if (primary != null && primary.IsBoss && primary.Stats != null && !primary.Stats.IsDead)
            {
                if (enemyStats != primary.Stats)
                {
                    HandlePrimaryEnemyChanged(primary);
                }
                return;
            }

            Transform playerTarget = gameManager.Player.TargetEnemy;
            if (playerTarget == null)
            {
                return;
            }

            EnemyAIController targetedEnemy = playerTarget.GetComponent<EnemyAIController>();
            if (targetedEnemy != null && targetedEnemy.Stats != null && !targetedEnemy.Stats.IsDead && targetedEnemy.Stats != enemyStats)
            {
                HandlePrimaryEnemyChanged(targetedEnemy);
            }
        }

        private void BindToGameManager()
        {
            if (gameManager != null)
            {
                return;
            }

            gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }

            gameManager.OnMatchStateChanged += HandleMatchStateChanged;
            gameManager.OnWaveStarted += HandleWaveStarted;
            gameManager.OnCountdownTick += HandleCountdownTick;
            gameManager.OnBossPhase2Triggered += HandleBossPhase2Triggered;
            gameManager.OnEnemyDefeated += HandleEnemyDefeated;
            gameManager.OnPrimaryEnemyChanged += HandlePrimaryEnemyChanged;

            if (gameManager.Upgrades != null)
            {
                gameManager.Upgrades.OnGoldChanged += HandleGoldChanged;
            }

            BindPlayer(gameManager.Player);

            if (gameManager.CurrentEnemy != null && gameManager.CurrentWaveConfig != null)
            {
                HandleWaveStarted(gameManager.CurrentWaveIndex, gameManager.CurrentWaveConfig, gameManager.CurrentEnemy.Stats);
            }
        }

        private void BindPlayer(PlayerController player)
        {
            if (player == null)
            {
                return;
            }

            if (playerStats != null)
            {
                playerStats.OnHealthChanged -= HandlePlayerHealthChanged;
                playerStats.OnStaminaChanged -= HandlePlayerStaminaChanged;
            }

            playerCombat = player.Combat;
            playerStats = player.Stats;

            if (playerStats != null)
            {
                playerStats.OnHealthChanged += HandlePlayerHealthChanged;
                playerStats.OnStaminaChanged += HandlePlayerStaminaChanged;
                HandlePlayerHealthChanged(playerStats.CurrentHP, playerStats.MaxHP);
                HandlePlayerStaminaChanged(playerStats.CurrentStamina, playerStats.MaxStamina);
            }
        }

        private void BindEnemy(FighterStats stats)
        {
            if (enemyStats != null)
            {
                enemyStats.OnHealthChanged -= HandleEnemyHealthChanged;
            }

            enemyStats = stats;
            if (enemyStats != null)
            {
                enemyStats.OnHealthChanged += HandleEnemyHealthChanged;
                HandleEnemyHealthChanged(enemyStats.CurrentHP, enemyStats.MaxHP);
            }
        }

        private void UnbindAll()
        {
            if (gameManager != null)
            {
                gameManager.OnMatchStateChanged -= HandleMatchStateChanged;
                gameManager.OnWaveStarted -= HandleWaveStarted;
                gameManager.OnCountdownTick -= HandleCountdownTick;
                gameManager.OnBossPhase2Triggered -= HandleBossPhase2Triggered;
                gameManager.OnEnemyDefeated -= HandleEnemyDefeated;
                gameManager.OnPrimaryEnemyChanged -= HandlePrimaryEnemyChanged;
                if (gameManager.Upgrades != null)
                {
                    gameManager.Upgrades.OnGoldChanged -= HandleGoldChanged;
                }
            }

            if (playerStats != null)
            {
                playerStats.OnHealthChanged -= HandlePlayerHealthChanged;
                playerStats.OnStaminaChanged -= HandlePlayerStaminaChanged;
            }

            if (enemyStats != null)
            {
                enemyStats.OnHealthChanged -= HandleEnemyHealthChanged;
            }
        }

        private void SyncAllState()
        {
            if (gameManager == null)
            {
                return;
            }

            if (gameManager.Upgrades != null)
            {
                HandleGoldChanged(gameManager.Upgrades.ArenaGold);
            }

            HandleMatchStateChanged(gameManager.CurrentState);
        }

        private void HandleWaveStarted(int waveIndex, EnemyConfigSO config, FighterStats newEnemyStats)
        {
            if (enemyHudGroup != null)
            {
                enemyHudGroup.SetActive(true);
            }

            if (waveIndicatorText != null && gameManager != null)
            {
                string waveTag = string.Empty;
                if (config != null)
                {
                    int totalMinions = config.minionCount + config.rangedMinionCount;
                    if (config.isBoss && totalMinions > 0)
                    {
                        waveTag = $" — BOSS + {totalMinions} KEROCO";
                    }
                    else if (config.isBoss)
                    {
                        waveTag = " — BOSS ARENA";
                    }
                    else if (config.isTutorialWave)
                    {
                        waveTag = " — TUTORIAL";
                    }
                    else if (gameManager.TotalWaveEnemyCount > 1)
                    {
                        waveTag = $" — {gameManager.TotalWaveEnemyCount} MUSUH";
                    }
                }
                waveIndicatorText.text = $"WAVE {waveIndex + 1} / {gameManager.TotalWaves}{waveTag}";
            }

            if (enemyNameText != null && config != null)
            {
                enemyNameText.text = config.enemyName.ToUpperInvariant();
            }

            UpdateEnemyRemainingSubtitle(config);

            if (enemyPortraitImage != null && config != null)
            {
                Sprite chosen = config.isBoss && bossEnemyPortrait != null
                    ? bossEnemyPortrait
                    : regularEnemyPortrait;
                if (chosen != null)
                {
                    enemyPortraitImage.sprite = chosen;
                    enemyPortraitImage.enabled = true;
                }
            }

            if (bossPhase2Badge != null)
            {
                bossPhase2Badge.SetActive(false);
            }

            bossBannerTimer = 0f;
            BindEnemy(newEnemyStats);
            HideAllModalPanels();
        }

        private void HandleEnemyDefeated(EnemyAIController defeatedEnemy, int remainingAlive)
        {
            UpdateEnemyRemainingSubtitle(gameManager != null ? gameManager.CurrentWaveConfig : null);
        }

        private void HandlePrimaryEnemyChanged(EnemyAIController nextPrimary)
        {
            if (nextPrimary == null)
            {
                return;
            }

            BindEnemy(nextPrimary.Stats);

            if (enemyNameText != null && nextPrimary.Config != null)
            {
                enemyNameText.text = nextPrimary.Config.enemyName.ToUpperInvariant();
            }

            if (enemyPortraitImage != null)
            {
                Sprite chosen = nextPrimary.IsBoss && bossEnemyPortrait != null
                    ? bossEnemyPortrait
                    : regularEnemyPortrait;
                if (chosen != null)
                {
                    enemyPortraitImage.sprite = chosen;
                    enemyPortraitImage.enabled = true;
                }
            }

            if (bossPhase2Badge != null && !nextPrimary.IsBoss)
            {
                bossPhase2Badge.SetActive(false);
            }

            UpdateEnemyRemainingSubtitle(gameManager != null ? gameManager.CurrentWaveConfig : null);
        }

        private void UpdateEnemyRemainingSubtitle(EnemyConfigSO config)
        {
            if (enemySubtitleText == null)
            {
                return;
            }

            if (gameManager != null && gameManager.TotalWaveEnemyCount > 1)
            {
                int alive = gameManager.AliveEnemyCount;
                int total = gameManager.TotalWaveEnemyCount;
                enemySubtitleText.text = $"Sisa Musuh: {alive} / {total}";
            }
            else if (config != null)
            {
                enemySubtitleText.text = config.subtitle;
            }
        }

        private void HandleMatchStateChanged(MatchState state)
        {
            HideAllModalPanels();

            switch (state)
            {
                case MatchState.Upgrade:
                    if (upgradeUI != null)
                    {
                        upgradeUI.Show();
                    }
                    break;

                case MatchState.Victory:
                    ShowEndMatchPanel(
                        isVictory: true,
                        title: "COLOSSEUM CHAMPION!",
                        subtitle: "You conquered every challenger and claimed the Golden Comb!");
                    break;

                case MatchState.Defeat:
                    ShowEndMatchPanel(
                        isVictory: false,
                        title: "KNOCKED OUT!",
                        subtitle: "Rise from the arena sands and fight again!");
                    break;
            }
        }

        private void HandleCountdownTick(string label)
        {
            countdownBanner = label;
            if (!string.IsNullOrEmpty(label))
            {
                bannerPopTimer = 0.25f;
            }
        }

        private void HandleBossPhase2Triggered()
        {
            bossBannerTimer = 2.4f;
            bannerPopTimer = 0.35f;
            if (bossPhase2Badge != null)
            {
                bossPhase2Badge.SetActive(true);
            }
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            targetPlayerHP = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (playerHealthText != null)
            {
                playerHealthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            }
        }

        private void HandlePlayerStaminaChanged(float current, float max)
        {
            targetPlayerStamina = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (playerStaminaText != null)
            {
                playerStaminaText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            }
        }

        private void HandleEnemyHealthChanged(float current, float max)
        {
            targetEnemyHP = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (enemyHealthText != null)
            {
                enemyHealthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            }
        }

        private void HandleGoldChanged(int gold)
        {
            if (goldText != null)
            {
                goldText.text = $"GOLD: {gold}";
            }
        }

        private void UpdateSkillCooldowns()
        {
            if (playerCombat == null)
            {
                return;
            }

            if (peckCooldownOverlay != null)
            {
                peckCooldownOverlay.fillAmount = playerCombat.LightCooldownNormalized;
            }

            if (jumpKickCooldownOverlay != null)
            {
                jumpKickCooldownOverlay.fillAmount = playerCombat.HeavyCooldownNormalized;
            }

            if (dashCooldownOverlay != null)
            {
                dashCooldownOverlay.fillAmount = playerCombat.DashCooldownNormalized;
            }

            if (blockActiveHighlight != null)
            {
                blockActiveHighlight.enabled = playerCombat.IsBlocking;
            }

            if (airStatusText != null)
            {
                if (playerCombat.IsFluttering)
                {
                    airStatusText.text = "WING FLOAT — CLICK TO AIR KICK!";
                    airStatusText.enabled = true;
                }
                else if (playerCombat.IsAirborne)
                {
                    airStatusText.text = "HOLD SPACE TO FLOAT";
                    airStatusText.enabled = true;
                }
                else
                {
                    airStatusText.enabled = false;
                }
            }
        }

        private void UpdateCenterBanner()
        {
            if (bossBannerTimer > 0f)
            {
                bossBannerTimer = Mathf.Max(0f, bossBannerTimer - Time.deltaTime);
            }

            if (centerBannerText == null)
            {
                return;
            }

            string text = !string.IsNullOrEmpty(countdownBanner)
                ? countdownBanner
                : (bossBannerTimer > 0f ? "BOSS PHASE 2 — SHOCKWAVE RAGE!" : string.Empty);

            bool visible = !string.IsNullOrEmpty(text);
            centerBannerText.enabled = visible;
            if (!visible)
            {
                return;
            }

            centerBannerText.text = text;
            centerBannerText.color = bossBannerTimer > 0f && string.IsNullOrEmpty(countdownBanner)
                ? new Color(1f, 0.35f, 0.12f, 1f)
                : new Color(1f, 0.86f, 0.25f, 1f);

            if (bannerPopTimer > 0f)
            {
                bannerPopTimer = Mathf.Max(0f, bannerPopTimer - Time.deltaTime);
                float scale = 1f + (bannerPopTimer / 0.3f) * 0.28f;
                centerBannerText.rectTransform.localScale = Vector3.one * scale;
            }
            else
            {
                centerBannerText.rectTransform.localScale = Vector3.one;
            }
        }

        private void ShowEndMatchPanel(bool isVictory, string title, string subtitle)
        {
            if (endMatchPanel != null)
            {
                endMatchPanel.SetActive(true);
            }

            if (endMatchTitleText != null)
            {
                endMatchTitleText.text = title;
                endMatchTitleText.color = isVictory
                    ? new Color(1f, 0.84f, 0.25f, 1f)
                    : new Color(0.95f, 0.26f, 0.22f, 1f);
            }

            if (endMatchSubtitleText != null)
            {
                endMatchSubtitleText.text = subtitle;
            }

            if (retryWaveButton != null)
            {
                retryWaveButton.gameObject.SetActive(!isVictory);
            }
        }

        private void HideAllModalPanels()
        {
            if (upgradeUI != null)
            {
                upgradeUI.Hide();
            }

            if (endMatchPanel != null)
            {
                endMatchPanel.SetActive(false);
            }
        }

        private void SmoothFillBar(Image barImage, float target)
        {
            if (barImage == null)
            {
                return;
            }

            barImage.fillAmount = Mathf.Lerp(barImage.fillAmount, target, Mathf.Clamp01(barSmoothSpeed * Time.deltaTime));
        }

        private void OnRetryWaveClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            gameManager?.RetryCurrentWave();
        }

        private void OnPlayAgainClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            gameManager?.StartNewRun();
        }

        private void OnMainMenuClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            gameManager?.ReturnToMainMenu();
        }
    }
}
