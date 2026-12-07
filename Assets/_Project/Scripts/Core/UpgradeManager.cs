using System;
using UnityEngine;

namespace CluckOfTheColosseum
{
    public enum UpgradeType
    {
        MaxHealth,
        AttackDamage,
        StaminaRegen
    }

    public class UpgradeManager : MonoBehaviour
    {
        [Header("Upgrade Bonuses Per Level")]
        [SerializeField] private float hpBonusPerLevel = 25f;
        [SerializeField] private float damageBonusPerLevel = 5f;
        [SerializeField] private float staminaRegenBonusPerLevel = 6f;

        [Header("Gold Cost")]
        [SerializeField] private int baseUpgradeCost = 40;
        [SerializeField] private int costIncrementPerLevel = 25;

        public int ArenaGold { get; private set; }
        public int HealthLevel { get; private set; }
        public int DamageLevel { get; private set; }
        public int StaminaRegenLevel { get; private set; }

        public float TotalBonusHP => HealthLevel * hpBonusPerLevel;
        public float TotalBonusDamage => DamageLevel * damageBonusPerLevel;
        public float TotalBonusStaminaRegen => StaminaRegenLevel * staminaRegenBonusPerLevel;

        public event Action<int> OnGoldChanged;
        public event Action OnUpgradesChanged;

        public void ResetRun()
        {
            ArenaGold = 0;
            HealthLevel = 0;
            DamageLevel = 0;
            StaminaRegenLevel = 0;

            OnGoldChanged?.Invoke(ArenaGold);
            OnUpgradesChanged?.Invoke();
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            ArenaGold += amount;
            OnGoldChanged?.Invoke(ArenaGold);
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MaxHealth:
                    return HealthLevel;
                case UpgradeType.AttackDamage:
                    return DamageLevel;
                case UpgradeType.StaminaRegen:
                    return StaminaRegenLevel;
                default:
                    return 0;
            }
        }

        public int GetUpgradeCost(UpgradeType type)
        {
            return baseUpgradeCost + GetUpgradeLevel(type) * costIncrementPerLevel;
        }

        public bool CanAfford(UpgradeType type)
        {
            return ArenaGold >= GetUpgradeCost(type);
        }

        public bool TryPurchaseUpgrade(UpgradeType type, FighterStats playerStats = null)
        {
            int cost = GetUpgradeCost(type);
            if (ArenaGold < cost)
            {
                return false;
            }

            ArenaGold -= cost;
            switch (type)
            {
                case UpgradeType.MaxHealth:
                    HealthLevel++;
                    break;
                case UpgradeType.AttackDamage:
                    DamageLevel++;
                    break;
                case UpgradeType.StaminaRegen:
                    StaminaRegenLevel++;
                    break;
            }

            if (playerStats != null)
            {
                ApplyToPlayer(playerStats);
            }

            OnGoldChanged?.Invoke(ArenaGold);
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public void ApplyToPlayer(FighterStats playerStats)
        {
            if (playerStats == null)
            {
                return;
            }

            playerStats.ApplyUpgrades(TotalBonusHP, TotalBonusDamage, TotalBonusStaminaRegen);
        }

        public string GetUpgradeDescription(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MaxHealth:
                    return $"+{hpBonusPerLevel:0} Max HP";
                case UpgradeType.AttackDamage:
                    return $"+{damageBonusPerLevel:0} Damage";
                case UpgradeType.StaminaRegen:
                    return $"+{staminaRegenBonusPerLevel:0}/s Stamina Regen";
                default:
                    return string.Empty;
            }
        }
    }
}
