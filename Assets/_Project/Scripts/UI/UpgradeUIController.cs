using UnityEngine;
using UnityEngine.UI;

namespace CluckOfTheColosseum
{
    public class UpgradeUIController : MonoBehaviour
    {
        [Header("Panel Root")]
        [SerializeField] private GameObject panelRoot;

        [Header("Header & Summary")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text goldText;
        [SerializeField] private Text statsSummaryText;

        [Header("Upgrade Buttons")]
        [SerializeField] private Button hpUpgradeButton;
        [SerializeField] private Text hpUpgradeLabel;
        [SerializeField] private Button damageUpgradeButton;
        [SerializeField] private Text damageUpgradeLabel;
        [SerializeField] private Button staminaUpgradeButton;
        [SerializeField] private Text staminaUpgradeLabel;

        [Header("Continue")]
        [SerializeField] private Button nextChallengerButton;
        [SerializeField] private Text nextChallengerLabel;

        private GameManager gameManager;

        private void Awake()
        {
            if (hpUpgradeButton != null)
            {
                hpUpgradeButton.onClick.AddListener(() => OnUpgradeClicked(UpgradeType.MaxHealth));
            }

            if (damageUpgradeButton != null)
            {
                damageUpgradeButton.onClick.AddListener(() => OnUpgradeClicked(UpgradeType.AttackDamage));
            }

            if (staminaUpgradeButton != null)
            {
                staminaUpgradeButton.onClick.AddListener(() => OnUpgradeClicked(UpgradeType.StaminaRegen));
            }

            if (nextChallengerButton != null)
            {
                nextChallengerButton.onClick.AddListener(OnNextChallengerClicked);
            }
        }

        private void OnEnable()
        {
            BindGameManager();
        }

        private void OnDisable()
        {
            UnbindGameManager();
        }

        public void Show()
        {
            BindGameManager();
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }
            RefreshUI();
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void RefreshUI()
        {
            BindGameManager();
            if (gameManager == null || gameManager.Upgrades == null)
            {
                return;
            }

            UpgradeManager upg = gameManager.Upgrades;
            if (titleText != null)
            {
                titleText.text = $"ROUND {gameManager.CurrentWaveIndex + 1} VICTORY — UPGRADE YOUR GLADIATOR";
            }

            if (goldText != null)
            {
                goldText.text = $"ARENA GOLD: {upg.ArenaGold}";
            }

            UpdateUpgradeOption(hpUpgradeButton, hpUpgradeLabel, upg, UpgradeType.MaxHealth, "VITALITY");
            UpdateUpgradeOption(damageUpgradeButton, damageUpgradeLabel, upg, UpgradeType.AttackDamage, "SPUR POWER");
            UpdateUpgradeOption(staminaUpgradeButton, staminaUpgradeLabel, upg, UpgradeType.StaminaRegen, "WING ENDURANCE");

            if (statsSummaryText != null && gameManager.Player != null && gameManager.Player.Stats != null)
            {
                FighterStats p = gameManager.Player.Stats;
                statsSummaryText.text =
                    $"MAX HP: {p.MaxHP:0}   |   PECK: {p.LightDamage:0}   |   HEAVY: {p.HeavyDamage:0}   |   STAMINA REGEN: {p.StaminaRegenRate:0}/s";
            }

            if (nextChallengerLabel != null)
            {
                int nextRound = gameManager.CurrentWaveIndex + 2;
                string label = nextRound >= gameManager.TotalWaves
                    ? "FACE FINAL BOSS CHAMPION"
                    : $"NEXT CHALLENGER (WAVE {nextRound}/{gameManager.TotalWaves})";
                nextChallengerLabel.text = label;
            }
        }

        private void UpdateUpgradeOption(Button btn, Text label, UpgradeManager upg, UpgradeType type, string title)
        {
            int level = upg.GetUpgradeLevel(type);
            int cost = upg.GetUpgradeCost(type);
            string desc = upg.GetUpgradeDescription(type);
            bool canAfford = upg.CanAfford(type);

            if (btn != null)
            {
                btn.interactable = canAfford;
            }

            if (label != null)
            {
                label.text = $"{title}  (Lv.{level})\n{desc}\nCOST: {cost} GOLD";
            }
        }

        private void OnUpgradeClicked(UpgradeType type)
        {
            BindGameManager();
            if (gameManager != null && gameManager.PurchaseUpgrade(type))
            {
                RefreshUI();
            }
        }

        private void OnNextChallengerClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            BindGameManager();
            if (gameManager != null)
            {
                Hide();
                gameManager.ProceedToNextWave();
            }
        }

        private void BindGameManager()
        {
            if (gameManager != null)
            {
                return;
            }

            gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.Upgrades != null)
            {
                gameManager.Upgrades.OnGoldChanged += HandleGoldChanged;
                gameManager.Upgrades.OnUpgradesChanged += RefreshUI;
            }
        }

        private void UnbindGameManager()
        {
            if (gameManager != null && gameManager.Upgrades != null)
            {
                gameManager.Upgrades.OnGoldChanged -= HandleGoldChanged;
                gameManager.Upgrades.OnUpgradesChanged -= RefreshUI;
            }
            gameManager = null;
        }

        private void HandleGoldChanged(int _)
        {
            RefreshUI();
        }
    }
}
