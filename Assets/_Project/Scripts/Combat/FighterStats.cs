using System;
using UnityEngine;

namespace CluckOfTheColosseum
{
    public class FighterStats : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private FighterTeam team = FighterTeam.Player;
        [SerializeField] private string fighterName = "Gladiator Rooster";

        [Header("Health")]
        [SerializeField] private float maxHP = 100f;
        [SerializeField] private float currentHP = 100f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float currentStamina = 100f;
        [SerializeField] private float staminaRegenRate = 24f;
        [SerializeField] private float staminaRegenDelay = 0.8f;

        [Header("Combat")]
        [SerializeField] private float lightDamage = 12f;
        [SerializeField] private float heavyDamage = 28f;
        [SerializeField, Range(0f, 0.95f)] private float blockDamageReduction = 0.7f;
        [SerializeField] private float moveSpeed = 6.5f;

        private float baseMaxHP;
        private float baseLightDamage;
        private float baseHeavyDamage;
        private float baseStaminaRegenRate;
        private bool baseStatsCaptured;

        private float staminaRegenTimer;
        private bool staminaRegenPaused;

        public FighterTeam Team => team;
        public string FighterName => fighterName;
        public float MaxHP => maxHP;
        public float CurrentHP => currentHP;
        public float HealthNormalized => maxHP > 0f ? Mathf.Clamp01(currentHP / maxHP) : 0f;
        public float MaxStamina => maxStamina;
        public float CurrentStamina => currentStamina;
        public float StaminaNormalized => maxStamina > 0f ? Mathf.Clamp01(currentStamina / maxStamina) : 0f;
        public float StaminaRegenRate => staminaRegenRate;
        public float StaminaRegenDelay => staminaRegenDelay;
        public float LightDamage => lightDamage;
        public float HeavyDamage => heavyDamage;
        public float BlockDamageReduction => blockDamageReduction;
        public float MoveSpeed => moveSpeed;
        public bool IsDead { get; private set; }
        public bool IsInvulnerable { get; private set; }

        public event Action<float, float> OnHealthChanged;
        public event Action<float, float> OnStaminaChanged;
        public event Action OnDied;
        public event Action<DamageData, float, bool, bool> OnDamaged;
        public event Action<Vector3, float> OnKnockbackRequested;

        private void Awake()
        {
            CaptureBaseStats();
            currentHP = Mathf.Clamp(currentHP <= 0f ? maxHP : currentHP, 0f, maxHP);
            currentStamina = Mathf.Clamp(currentStamina <= 0f ? maxStamina : currentStamina, 0f, maxStamina);
            IsDead = currentHP <= 0f;
        }

        private void Update()
        {
            if (IsDead || staminaRegenPaused)
            {
                return;
            }

            if (staminaRegenTimer > 0f)
            {
                staminaRegenTimer -= Time.deltaTime;
                return;
            }

            if (currentStamina < maxStamina)
            {
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * Time.deltaTime);
                OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            }
        }

        public float TakeDamage(float amount, Vector3 knockbackDir, float knockbackForce, bool isBlocking)
        {
            DamageData data = new DamageData
            {
                Amount = amount,
                KnockbackDirection = knockbackDir,
                KnockbackForce = knockbackForce,
                AttackType = AttackType.LightPeck,
                HitstopDuration = 0.045f,
                StaggerDuration = 0.2f,
                GuardStaminaDamage = Mathf.Max(12f, amount * 0.85f),
                HitPoint = transform.position + Vector3.up * 0.9f,
                Attacker = null
            };

            return TakeDamage(data, isBlocking);
        }

        public float TakeDamage(DamageData data, bool isBlocking)
        {
            if (IsDead || IsInvulnerable || data.Amount <= 0f)
            {
                return 0f;
            }

            bool blocked = isBlocking && currentStamina > 0f;
            bool guardBroken = false;
            float finalDamage = data.Amount;
            float appliedKnockback = data.KnockbackForce;

            if (blocked)
            {
                finalDamage = data.Amount * (1f - blockDamageReduction);
                float guardCost = data.GuardStaminaDamage > 0f ? data.GuardStaminaDamage : Mathf.Max(12f, data.Amount * 0.85f);
                DrainStamina(guardCost);

                if (currentStamina <= 0.01f)
                {
                    guardBroken = true;
                    appliedKnockback *= 0.85f;
                }
                else
                {
                    appliedKnockback *= 0.4f;
                }
            }

            currentHP = Mathf.Max(0f, currentHP - finalDamage);
            OnHealthChanged?.Invoke(currentHP, maxHP);

            Vector3 flatKnockback = data.KnockbackDirection;
            flatKnockback.y = 0f;
            if (flatKnockback.sqrMagnitude > 0.0001f && appliedKnockback > 0f)
            {
                OnKnockbackRequested?.Invoke(flatKnockback.normalized, appliedKnockback);
            }

            OnDamaged?.Invoke(data, finalDamage, blocked, guardBroken);

            if (currentHP <= 0f)
            {
                IsDead = true;
                OnDied?.Invoke();
            }

            return finalDamage;
        }

        public bool TryConsumeStamina(float amount)
        {
            if (IsDead)
            {
                return false;
            }

            if (amount <= 0f)
            {
                return true;
            }

            if (currentStamina < amount)
            {
                return false;
            }

            currentStamina = Mathf.Max(0f, currentStamina - amount);
            staminaRegenTimer = staminaRegenDelay;
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            return true;
        }

        public void DrainStamina(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            currentStamina = Mathf.Max(0f, currentStamina - amount);
            staminaRegenTimer = staminaRegenDelay;
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }

        public void HealFull()
        {
            IsDead = false;
            IsInvulnerable = false;
            currentHP = maxHP;
            currentStamina = maxStamina;
            staminaRegenTimer = 0f;
            staminaRegenPaused = false;

            OnHealthChanged?.Invoke(currentHP, maxHP);
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }

        public void SetInvulnerable(bool invulnerable)
        {
            IsInvulnerable = invulnerable;
        }

        public void SetStaminaRegenPaused(bool paused)
        {
            staminaRegenPaused = paused;
            if (paused)
            {
                staminaRegenTimer = Mathf.Max(staminaRegenTimer, staminaRegenDelay * 0.5f);
            }
        }

        public void SetMoveSpeed(float newMoveSpeed)
        {
            moveSpeed = Mathf.Max(0.5f, newMoveSpeed);
        }

        public void ApplyConfig(string newName, FighterTeam newTeam, float newMaxHP, float newLightDamage, float newHeavyDamage, float newMoveSpeed)
        {
            fighterName = string.IsNullOrWhiteSpace(newName) ? fighterName : newName;
            team = newTeam;
            maxHP = Mathf.Max(1f, newMaxHP);
            lightDamage = Mathf.Max(1f, newLightDamage);
            heavyDamage = Mathf.Max(1f, newHeavyDamage);
            moveSpeed = Mathf.Max(0.5f, newMoveSpeed);

            baseStatsCaptured = false;
            CaptureBaseStats();
            HealFull();
        }

        public void ApplyUpgrades(float bonusHP, float bonusDamage, float bonusStaminaRegen)
        {
            CaptureBaseStats();

            maxHP = Mathf.Max(1f, baseMaxHP + bonusHP);
            lightDamage = Mathf.Max(1f, baseLightDamage + bonusDamage);
            heavyDamage = Mathf.Max(1f, baseHeavyDamage + bonusDamage * 1.6f);
            staminaRegenRate = Mathf.Max(1f, baseStaminaRegenRate + bonusStaminaRegen);

            currentHP = Mathf.Min(currentHP, maxHP);
            OnHealthChanged?.Invoke(currentHP, maxHP);
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }

        public void NotifyAllStats()
        {
            OnHealthChanged?.Invoke(currentHP, maxHP);
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }

        private void CaptureBaseStats()
        {
            if (baseStatsCaptured)
            {
                return;
            }

            baseMaxHP = maxHP;
            baseLightDamage = lightDamage;
            baseHeavyDamage = heavyDamage;
            baseStaminaRegenRate = staminaRegenRate;
            baseStatsCaptured = true;
        }
    }
}
