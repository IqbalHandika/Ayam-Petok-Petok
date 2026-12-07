using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CluckOfTheColosseum
{
    public enum AIState
    {
        Idle,
        Approach,
        Strafe,
        Telegraph,
        Attack,
        Recover,
        Staggered,
        Dead,
        HoverRise,
        Aiming,
        Firing
    }

    [RequireComponent(typeof(CombatController))]
    [RequireComponent(typeof(FighterStats))]
    public class EnemyAIController : MonoBehaviour
    {
        private static readonly List<EnemyAIController> ActiveRegistry = new List<EnemyAIController>();

        [Header("References")]
        [SerializeField] private EnemyConfigSO config;
        [SerializeField] private Transform targetPlayer;

        [Header("Movement & Tuning")]
        [SerializeField] private float turnSpeed = 10f;
        [SerializeField] private float strafeSwitchInterval = 1.6f;
        [SerializeField] private float allySeparationRadius = 2.35f;
        [SerializeField] private float allySeparationWeight = 1.35f;
        [SerializeField] private Color lightTelegraphColor = new Color(1f, 0.55f, 0.12f, 1f);
        [SerializeField] private Color heavyTelegraphColor = new Color(1f, 0.18f, 0.12f, 1f);
        [SerializeField] private Color shockwaveTelegraphColor = new Color(1f, 0.85f, 0.1f, 1f);
        [SerializeField] private Color aimTrackColor = new Color(1f, 0.78f, 0.12f, 0.92f);
        [SerializeField] private Color aimLockedColor = new Color(1f, 0.14f, 0.08f, 1f);

        private CombatController combat;
        private FighterStats stats;
        private CombatController playerCombat;

        private bool aiEnabled = true;
        private bool isPhase2Active;
        private bool isMinion;
        private float flankAngleOffsetDeg;
        private float attackCooldownTimer;
        private float shockwaveCooldownTimer;
        private float stateTimer;
        private float strafeDirection = 1f;
        private float strafeSwitchTimer;
        private float blockHoldTimer;
        private AttackType pendingAttack = AttackType.LightPeck;

        // Ranged Sky Egg Sniper runtime state
        private LineRenderer aimSightLine;
        private GameObject aimReticleMarker;
        private Material aimLineMaterial;
        private Material aimReticleMaterial;
        private Vector3 lockedAimPoint;
        private bool aimLocked;
        private int burstShotsRemaining;
        private float burstShotTimer;

        public AIState CurrentAIState { get; private set; } = AIState.Idle;
        public EnemyConfigSO Config => config;
        public bool IsPhase2Active => isPhase2Active;
        public bool IsBoss => config != null && config.isBoss;
        public bool IsRangedSniper => config != null && config.isRangedSniper;
        public bool IsAimingShot => CurrentAIState == AIState.Aiming || CurrentAIState == AIState.Firing;
        public bool IsMinion => isMinion;
        public FighterStats Stats => stats;
        public CombatController Combat => combat;

        public event Action<AIState> OnAIStateChanged;
        public event Action OnBossPhase2Entered;

        private void Awake()
        {
            combat = GetComponent<CombatController>();
            stats = GetComponent<FighterStats>();
        }

        private void OnEnable()
        {
            if (!ActiveRegistry.Contains(this))
            {
                ActiveRegistry.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveRegistry.Remove(this);
            HideAimVisuals();
        }

        private void OnDestroy()
        {
            if (aimReticleMarker != null)
            {
                Destroy(aimReticleMarker);
            }
            if (aimLineMaterial != null)
            {
                Destroy(aimLineMaterial);
            }
            if (aimReticleMaterial != null)
            {
                Destroy(aimReticleMaterial);
            }
        }

        private void Start()
        {
            if (config != null)
            {
                ApplyConfigStats();
            }

            if (targetPlayer != null)
            {
                playerCombat = targetPlayer.GetComponent<CombatController>();
            }
        }

        private void Update()
        {
            if (stats == null || combat == null)
            {
                return;
            }

            if (stats.IsDead || combat.CurrentState == FighterState.Dead)
            {
                if (CurrentAIState != AIState.Dead)
                {
                    EnterState(AIState.Dead);
                }
                return;
            }

            CheckBossPhase2Transition();

            if (!aiEnabled || targetPlayer == null)
            {
                if (CurrentAIState != AIState.Idle)
                {
                    EnterState(AIState.Idle);
                }
                return;
            }

            if (combat.CurrentState == FighterState.Staggered)
            {
                if (CurrentAIState != AIState.Staggered)
                {
                    EnterState(AIState.Staggered);
                }
                return;
            }

            TickTimers();

            switch (CurrentAIState)
            {
                case AIState.Idle:
                    UpdateIdle();
                    break;
                case AIState.Approach:
                    UpdateApproach();
                    break;
                case AIState.Strafe:
                    UpdateStrafe();
                    break;
                case AIState.Telegraph:
                    UpdateTelegraph();
                    break;
                case AIState.Attack:
                    UpdateAttack();
                    break;
                case AIState.HoverRise:
                    UpdateHoverRise();
                    break;
                case AIState.Aiming:
                    UpdateAiming();
                    break;
                case AIState.Firing:
                    UpdateFiring();
                    break;
                case AIState.Recover:
                    UpdateRecover();
                    break;
                case AIState.Staggered:
                    UpdateStaggered();
                    break;
            }
        }

        public void Initialize(EnemyConfigSO enemyConfig, Transform playerTarget)
        {
            config = enemyConfig;
            targetPlayer = playerTarget;
            playerCombat = playerTarget != null ? playerTarget.GetComponent<CombatController>() : null;
            isPhase2Active = false;
            isMinion = false;
            flankAngleOffsetDeg = 0f;

            ApplyConfigStats();

            if (IsRangedSniper)
            {
                EnsureAimVisuals();
                HideAimVisuals();
            }

            attackCooldownTimer = config != null ? config.attackCooldown * 0.6f : 1.0f;
            shockwaveCooldownTimer = config != null ? config.shockwaveCooldown * 0.4f : 4.0f;
            strafeDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            strafeSwitchTimer = strafeSwitchInterval;

            EnterState(AIState.Idle);
        }

        public void ConfigureFlankSlot(int slotIndex, int totalCount, bool minion)
        {
            isMinion = minion;
            strafeDirection = (slotIndex % 2 == 0) ? 1f : -1f;

            if (totalCount <= 1)
            {
                flankAngleOffsetDeg = 0f;
            }
            else if (IsRangedSniper)
            {
                flankAngleOffsetDeg = (slotIndex % 2 == 0) ? 75f : -75f;
            }
            else if (minion)
            {
                float[] minionAngles = { -68f, 68f, 145f, -145f };
                flankAngleOffsetDeg = minionAngles[Mathf.Abs(slotIndex) % minionAngles.Length];
            }
            else
            {
                flankAngleOffsetDeg = Mathf.Lerp(-58f, 58f, (float)slotIndex / Mathf.Max(1, totalCount - 1));
            }

            float baseCd = config != null ? config.attackCooldown : 1.35f;
            attackCooldownTimer = IsRangedSniper
                ? Mathf.Max(0.75f, baseCd * 0.55f + slotIndex * 0.25f)
                : Mathf.Max(0.25f, baseCd * 0.35f + slotIndex * 0.34f);
        }

        public void SetAIEnabled(bool enabled)
        {
            aiEnabled = enabled;
            if (!enabled)
            {
                HideAimVisuals();
                if (combat != null)
                {
                    combat.SetBlocking(false);
                    combat.SetTelegraphVisual(false, Color.clear);
                    combat.SetHoverLock(false);
                    combat.SetSniperAiming(false);
                }
                if (CurrentAIState != AIState.Dead)
                {
                    EnterState(AIState.Idle);
                }
            }
        }

        private void ApplyConfigStats()
        {
            if (config == null || stats == null)
            {
                return;
            }

            stats.ApplyConfig(
                config.enemyName,
                FighterTeam.Enemy,
                config.maxHP,
                config.lightDamage,
                config.heavyDamage,
                config.moveSpeed);

            transform.localScale = config.scale;

            if (config.applyBodyTint && combat != null)
            {
                combat.SetBaseVisualTint(config.bodyTint);
            }
        }

        private void CheckBossPhase2Transition()
        {
            if (config == null || !config.isBoss || isPhase2Active)
            {
                return;
            }

            if (stats.HealthNormalized < config.phase2HealthThreshold)
            {
                isPhase2Active = true;
                stats.SetMoveSpeed(config.moveSpeed * config.phase2SpeedMultiplier);
                attackCooldownTimer = Mathf.Min(attackCooldownTimer, 0.35f);
                shockwaveCooldownTimer = 0.5f;

                if (combat != null)
                {
                    combat.SetRageGlow(true, new Color(0.75f, 0.14f, 0.03f, 1f));
                }

                ArenaCameraController cam = ArenaCameraController.Instance;
                if (cam != null)
                {
                    cam.TriggerShake(0.24f, 0.25f);
                }

                OnBossPhase2Entered?.Invoke();
            }
        }

        private void TickTimers()
        {
            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer = Mathf.Max(0f, attackCooldownTimer - Time.deltaTime);
            }

            if (shockwaveCooldownTimer > 0f)
            {
                shockwaveCooldownTimer = Mathf.Max(0f, shockwaveCooldownTimer - Time.deltaTime);
            }

            if (blockHoldTimer > 0f)
            {
                blockHoldTimer = Mathf.Max(0f, blockHoldTimer - Time.deltaTime);
                if (blockHoldTimer <= 0f)
                {
                    combat.SetBlocking(false);
                }
            }
        }

        private void UpdateIdle()
        {
            if (targetPlayer != null && !IsTargetDead())
            {
                EnterState(IsRangedSniper ? AIState.Strafe : AIState.Approach);
            }
        }

        private void UpdateApproach()
        {
            if (IsTargetDead())
            {
                EnterState(AIState.Idle);
                return;
            }

            if (IsRangedSniper)
            {
                UpdateSniperPositioning();
                return;
            }

            Vector3 toTarget = GetFlatVectorToTarget(out float distance);
            combat.FaceDirection(toTarget, turnSpeed);

            float preferredRange = GetPreferredRange();

            if (CanStartBossShockwave(distance))
            {
                StartTelegraph(AttackType.BossShockwave);
                return;
            }

            if (distance <= preferredRange)
            {
                if (attackCooldownTimer <= 0f && UnityEngine.Random.value <= GetAggression())
                {
                    StartTelegraph(SelectMeleeAttack());
                }
                else
                {
                    EnterState(AIState.Strafe);
                }
                return;
            }

            Vector3 approachDir = toTarget.normalized;
            if (Mathf.Abs(flankAngleOffsetDeg) > 1f && distance > preferredRange * 0.9f && distance < 9.5f)
            {
                float blend = Mathf.Clamp01((distance - preferredRange * 0.85f) / 5.5f);
                approachDir = Quaternion.Euler(0f, flankAngleOffsetDeg * 0.45f * blend, 0f) * approachDir;
            }

            Vector3 separation = ComputeAllySeparation();
            Vector3 finalApproach = (approachDir + separation * allySeparationWeight).normalized;
            combat.Move(finalApproach, 1f);
        }

        private void UpdateStrafe()
        {
            if (IsTargetDead())
            {
                EnterState(AIState.Idle);
                return;
            }

            if (IsRangedSniper)
            {
                UpdateSniperPositioning();
                return;
            }

            Vector3 toTarget = GetFlatVectorToTarget(out float distance);
            Vector3 forward = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : transform.forward;
            combat.FaceDirection(forward, turnSpeed);

            float preferredRange = GetPreferredRange();

            TryReactiveBlock(distance);

            if (CanStartBossShockwave(distance))
            {
                StartTelegraph(AttackType.BossShockwave);
                return;
            }

            if (distance > preferredRange * 1.45f)
            {
                combat.SetBlocking(false);
                EnterState(AIState.Approach);
                return;
            }

            if (attackCooldownTimer <= 0f && distance <= preferredRange * 1.15f && blockHoldTimer <= 0f)
            {
                StartTelegraph(SelectMeleeAttack());
                return;
            }

            strafeSwitchTimer -= Time.deltaTime;
            if (strafeSwitchTimer <= 0f)
            {
                strafeDirection = -strafeDirection;
                strafeSwitchTimer = strafeSwitchInterval * UnityEngine.Random.Range(0.7f, 1.3f);
            }

            Vector3 strafeDir = Vector3.Cross(Vector3.up, forward) * strafeDirection;

            float radialAdjust = 0f;
            if (distance < preferredRange * 0.7f)
            {
                radialAdjust = -0.55f;
            }
            else if (distance > preferredRange * 1.05f)
            {
                radialAdjust = 0.55f;
            }

            Vector3 separation = ComputeAllySeparation();
            Vector3 moveDir = (strafeDir + forward * radialAdjust + separation * allySeparationWeight).normalized;
            combat.Move(moveDir, 0.78f);
        }

        // ==================== RANGED SKY EGG-SNIPER STATES ====================

        private void UpdateSniperPositioning()
        {
            Vector3 toTarget = GetFlatVectorToTarget(out float distance);
            Vector3 forward = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : transform.forward;
            combat.FaceDirection(forward, turnSpeed * 1.15f);

            float minKite = config != null ? config.minKiteDistance : 5.2f;
            float maxKite = config != null ? config.maxKiteDistance : 11.2f;

            // Ready to leap into the sky & float-aim an Egg Shot!
            if (attackCooldownTimer <= 0f && distance >= 3.2f && distance <= 16.5f)
            {
                StartSniperHoverRise();
                return;
            }

            // If player rushes right up into sniper's face, hop away to create distance!
            if (distance < minKite * 0.72f && combat.IsGrounded && attackCooldownTimer <= 0.6f)
            {
                StartSniperHoverRise();
                return;
            }

            strafeSwitchTimer -= Time.deltaTime;
            if (strafeSwitchTimer <= 0f)
            {
                strafeDirection = -strafeDirection;
                strafeSwitchTimer = strafeSwitchInterval * UnityEngine.Random.Range(0.7f, 1.2f);
            }

            Vector3 strafeDir = Vector3.Cross(Vector3.up, forward) * strafeDirection;
            float radial = 0f;
            if (distance < minKite)
            {
                radial = -1.15f; // Retreat backward away from player
            }
            else if (distance > maxKite)
            {
                radial = 0.85f;
            }

            // Gently steer away from the arena outer wall so sniper never traps itself in a corner
            Vector3 flatPos = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 wallRepel = flatPos.magnitude > 11.2f ? (-flatPos.normalized * 0.9f) : Vector3.zero;

            Vector3 separation = ComputeAllySeparation();
            Vector3 moveDir = (strafeDir * 0.85f + forward * radial + wallRepel + separation * allySeparationWeight);
            if (moveDir.sqrMagnitude > 0.001f)
            {
                combat.Move(moveDir.normalized, distance < minKite ? 1.0f : 0.82f);
            }
        }

        private void StartSniperHoverRise()
        {
            float targetAlt = config != null ? config.hoverAltitude : 2.85f;
            combat.TryJump();
            combat.SetHoverLock(true, targetAlt);
            stateTimer = 0.42f;
            EnterState(AIState.HoverRise);
        }

        private void UpdateHoverRise()
        {
            if (IsTargetDead())
            {
                combat.SetHoverLock(false);
                EnterState(AIState.Idle);
                return;
            }

            stateTimer -= Time.deltaTime;
            Vector3 toTarget = GetFlatVectorToTarget(out float distance);
            Vector3 forward = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : transform.forward;
            combat.FaceDirection(forward, turnSpeed * 1.3f);

            // Gently drift backward while rising if player is very close
            float minKite = config != null ? config.minKiteDistance : 5.2f;
            if (distance < minKite)
            {
                combat.Move(-forward, 0.75f);
            }

            float targetAlt = config != null ? config.hoverAltitude : 2.85f;
            if (transform.position.y >= targetAlt - 0.35f || stateTimer <= 0f)
            {
                BeginSniperAim();
            }
        }

        private void BeginSniperAim()
        {
            EnsureAimVisuals();
            aimLocked = false;
            float totalAim = config != null ? Mathf.Max(0.45f, config.aimDuration) : 1.12f;
            stateTimer = totalAim;
            lockedAimPoint = GetPlayerChestTargetPoint();

            combat.SetSniperAiming(true);
            AudioManager.Instance?.PlayEggAimLock(0.68f);
            EnterState(AIState.Aiming);
        }

        private void UpdateAiming()
        {
            if (IsTargetDead() || !combat.IsHoverLocked)
            {
                HideAimVisuals();
                combat.SetSniperAiming(false);
                combat.SetHoverLock(false);
                EnterState(AIState.Recover);
                return;
            }

            stateTimer -= Time.deltaTime;
            float totalAim = config != null ? Mathf.Max(0.45f, config.aimDuration) : 1.12f;
            float lockWindow = config != null ? Mathf.Clamp(config.aimLockWindow, 0.14f, totalAim * 0.55f) : 0.30f;

            // Phase A: track player cleanly; Phase B (final lockWindow): LOCK aim line so player can dodge/dash!
            if (stateTimer > lockWindow)
            {
                Vector3 liveTarget = GetPlayerChestTargetPoint();
                lockedAimPoint = Vector3.Lerp(lockedAimPoint, liveTarget, Mathf.Clamp01(Time.deltaTime * 11f));
                aimLocked = false;
            }
            else
            {
                aimLocked = true;
            }

            Vector3 aimOrigin = GetEggMuzzlePosition();
            Vector3 toAim = lockedAimPoint - aimOrigin;
            Vector3 flatFace = new Vector3(toAim.x, 0f, toAim.z);
            if (flatFace.sqrMagnitude > 0.01f)
            {
                combat.FaceDirection(flatFace, turnSpeed * 1.4f);
            }

            // Gentle aerial strafe drift during tracking phase only
            if (!aimLocked)
            {
                Vector3 strafe = Vector3.Cross(Vector3.up, flatFace.normalized) * (strafeDirection * 0.32f);
                combat.Move(strafe, 0.35f);
            }

            // Update glowing aiming telegraph line + target reticle + sniper body glow
            float progress = 1f - Mathf.Clamp01(stateTimer / totalAim);
            UpdateAimVisuals(aimOrigin, lockedAimPoint, progress, aimLocked);

            Color glow = aimLocked
                ? aimLockedColor * (0.85f + 0.55f * Mathf.Sin(Time.time * 38f))
                : aimTrackColor * 0.7f;
            combat.SetTelegraphVisual(true, glow);

            if (stateTimer <= 0f)
            {
                combat.SetTelegraphVisual(false, Color.clear);
                HideAimVisuals();

                burstShotsRemaining = config != null ? Mathf.Max(1, config.eggBurstCount) : 1;
                burstShotTimer = 0f;
                EnterState(AIState.Firing);
            }
        }

        private void UpdateFiring()
        {
            if (IsTargetDead())
            {
                combat.SetSniperAiming(false);
                combat.SetHoverLock(false);
                EnterState(AIState.Idle);
                return;
            }

            burstShotTimer -= Time.deltaTime;
            if (burstShotsRemaining > 0 && burstShotTimer <= 0f)
            {
                // For multi-egg burst (Wave 3 Elite Sniper), slightly refresh target on follow-up shot
                if (burstShotsRemaining < (config != null ? config.eggBurstCount : 1))
                {
                    lockedAimPoint = Vector3.Lerp(lockedAimPoint, GetPlayerChestTargetPoint(), 0.55f);
                }

                FireEggProjectile();
                burstShotsRemaining--;
                burstShotTimer = config != null ? Mathf.Max(0.14f, config.eggBurstInterval) : 0.24f;
                return;
            }

            if (burstShotsRemaining <= 0 && burstShotTimer <= 0f)
            {
                combat.SetSniperAiming(false);
                combat.SetHoverLock(false); // Smoothly flutter-descend back to the sand

                float baseCd = config != null ? config.attackCooldown : 2.1f;
                attackCooldownTimer = baseCd * UnityEngine.Random.Range(0.88f, 1.14f);
                EnterState(AIState.Recover);
            }
        }

        private void FireEggProjectile()
        {
            Vector3 muzzle = GetEggMuzzlePosition();
            Vector3 dir = (lockedAimPoint - muzzle);
            if (dir.sqrMagnitude < 0.01f)
            {
                dir = transform.forward;
            }
            dir.Normalize();

            combat.TriggerEggFireVisual();
            AudioManager.Instance?.PlayEggFire(0.95f);

            GameObject eggPrefab = config != null ? config.eggProjectilePrefab : null;
            GameObject eggObj;
            if (eggPrefab != null)
            {
                eggObj = Instantiate(eggPrefab, muzzle, Quaternion.LookRotation(dir, Vector3.up));
            }
            else
            {
                eggObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eggObj.name = "EggProjectileFallback";
                eggObj.transform.position = muzzle;
                eggObj.transform.localScale = new Vector3(0.32f, 0.32f, 0.44f);
                Collider col = eggObj.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }

            EggProjectile proj = eggObj.GetComponent<EggProjectile>();
            if (proj == null)
            {
                proj = eggObj.AddComponent<EggProjectile>();
            }

            float speed = config != null ? config.eggProjectileSpeed : 25f;
            float dmg = config != null ? config.eggDamage : 18f;
            proj.Launch(dir, speed, dmg, FighterTeam.Enemy, gameObject);
        }

        private Vector3 GetEggMuzzlePosition()
        {
            return transform.position + Vector3.up * (1.28f * transform.localScale.y) + transform.forward * (0.68f * transform.localScale.z);
        }

        private Vector3 GetPlayerChestTargetPoint()
        {
            if (targetPlayer == null)
            {
                return transform.position + transform.forward * 6f + Vector3.up * 0.95f;
            }
            return targetPlayer.position + Vector3.up * 0.92f;
        }

        private void EnsureAimVisuals()
        {
            if (aimSightLine == null)
            {
                GameObject lineObj = new GameObject("SniperAimSightLine");
                lineObj.transform.SetParent(transform, false);
                aimSightLine = lineObj.AddComponent<LineRenderer>();
                aimSightLine.useWorldSpace = true;
                aimSightLine.positionCount = 2;
                aimSightLine.numCapVertices = 4;
                aimSightLine.shadowCastingMode = ShadowCastingMode.Off;
                aimSightLine.receiveShadows = false;

                Shader unlit = Shader.Find("Sprites/Default");
                if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
                aimLineMaterial = new Material(unlit);
                aimSightLine.sharedMaterial = aimLineMaterial;
                aimSightLine.enabled = false;
            }

            if (aimReticleMarker == null)
            {
                aimReticleMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                aimReticleMarker.name = "SniperAimReticle";
                Collider col = aimReticleMarker.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit == null) unlit = Shader.Find("Sprites/Default");
                aimReticleMaterial = new Material(unlit);
                if (aimReticleMaterial.HasProperty("_BaseColor"))
                {
                    aimReticleMaterial.SetColor("_BaseColor", aimTrackColor);
                }
                else
                {
                    aimReticleMaterial.color = aimTrackColor;
                }

                Renderer rend = aimReticleMarker.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.sharedMaterial = aimReticleMaterial;
                    rend.shadowCastingMode = ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                }

                aimReticleMarker.transform.localScale = new Vector3(0.75f, 0.02f, 0.75f);
                aimReticleMarker.SetActive(false);
            }
        }

        private void UpdateAimVisuals(Vector3 origin, Vector3 targetPoint, float progress, bool locked)
        {
            if (aimSightLine != null)
            {
                aimSightLine.enabled = true;
                aimSightLine.SetPosition(0, origin);
                aimSightLine.SetPosition(1, targetPoint);

                float pulse = locked
                    ? (0.5f + 0.5f * Mathf.Sin(Time.time * 42f))
                    : (0.5f + 0.5f * Mathf.Sin(Time.time * 16f));

                float width = locked
                    ? Mathf.Lerp(0.065f, 0.125f, pulse)
                    : Mathf.Lerp(0.032f, 0.068f, progress);
                aimSightLine.startWidth = width * 0.75f;
                aimSightLine.endWidth = width;

                Color startCol = locked ? Color.Lerp(aimLockedColor, Color.white, pulse * 0.55f) : aimTrackColor;
                Color endCol = locked ? aimLockedColor : new Color(1f, 0.45f, 0.08f, 0.95f);
                aimSightLine.startColor = startCol;
                aimSightLine.endColor = endCol;
            }

            if (aimReticleMarker != null)
            {
                aimReticleMarker.SetActive(true);
                // Place ground indicator ring directly beneath the target point for crystal-clear dodge readability
                aimReticleMarker.transform.position = new Vector3(targetPoint.x, 0.06f, targetPoint.z);
                float ringSize = locked
                    ? Mathf.Lerp(0.65f, 0.95f, 0.5f + 0.5f * Mathf.Sin(Time.time * 40f))
                    : Mathf.Lerp(1.35f, 0.75f, progress);
                aimReticleMarker.transform.localScale = new Vector3(ringSize, 0.02f, ringSize);

                Color c = locked ? aimLockedColor : aimTrackColor;
                if (aimReticleMaterial != null)
                {
                    if (aimReticleMaterial.HasProperty("_BaseColor")) aimReticleMaterial.SetColor("_BaseColor", c);
                    else aimReticleMaterial.color = c;
                }
            }
        }

        private void HideAimVisuals()
        {
            if (aimSightLine != null)
            {
                aimSightLine.enabled = false;
            }
            if (aimReticleMarker != null)
            {
                aimReticleMarker.SetActive(false);
            }
        }

        // ==================== MELEE & SHARED STATES ====================

        private Vector3 ComputeAllySeparation()
        {
            if (ActiveRegistry.Count <= 1 || allySeparationRadius <= 0.05f)
            {
                return Vector3.zero;
            }

            Vector3 push = Vector3.zero;
            float radSq = allySeparationRadius * allySeparationRadius;

            for (int i = 0; i < ActiveRegistry.Count; i++)
            {
                EnemyAIController other = ActiveRegistry[i];
                if (other == null || other == this || other.Stats == null || other.Stats.IsDead)
                {
                    continue;
                }

                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float sqrMag = diff.sqrMagnitude;
                if (sqrMag > 0.0001f && sqrMag < radSq)
                {
                    float dist = Mathf.Sqrt(sqrMag);
                    float weight = (allySeparationRadius - dist) / allySeparationRadius;
                    if (other.IsBoss && !IsBoss)
                    {
                        weight *= 1.45f;
                    }
                    push += (diff / dist) * weight;
                }
            }

            return push;
        }

        private void UpdateTelegraph()
        {
            if (IsTargetDead())
            {
                combat.SetTelegraphVisual(false, Color.clear);
                EnterState(AIState.Idle);
                return;
            }

            stateTimer -= Time.deltaTime;

            float totalTelegraph = GetTelegraphDuration(pendingAttack);
            if (stateTimer > totalTelegraph * 0.4f)
            {
                Vector3 toTarget = GetFlatVectorToTarget(out _);
                combat.FaceDirection(toTarget, turnSpeed * 1.25f);
            }

            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 28f);
            Color baseTelegraph = GetTelegraphColor(pendingAttack);
            combat.SetTelegraphVisual(true, baseTelegraph * pulse);

            if (stateTimer <= 0f)
            {
                combat.SetTelegraphVisual(false, Color.clear);
                ExecutePendingAttack();
            }
        }

        private void UpdateAttack()
        {
            if (combat.CurrentState != FighterState.Attacking)
            {
                EnterState(AIState.Recover);
            }
        }

        private void UpdateRecover()
        {
            stateTimer -= Time.deltaTime;

            if (targetPlayer != null)
            {
                Vector3 toTarget = GetFlatVectorToTarget(out _);
                combat.FaceDirection(toTarget, turnSpeed * 0.6f);
            }

            if (stateTimer <= 0f)
            {
                if (IsRangedSniper)
                {
                    EnterState(AIState.Strafe);
                    return;
                }

                float distance = Vector3.Distance(transform.position, targetPlayer.position);
                EnterState(distance > GetPreferredRange() * 1.2f ? AIState.Approach : AIState.Strafe);
            }
        }

        private void UpdateStaggered()
        {
            if (combat.CurrentState != FighterState.Staggered)
            {
                EnterState(AIState.Strafe);
            }
        }

        private void StartTelegraph(AttackType attackType)
        {
            combat.SetBlocking(false);
            blockHoldTimer = 0f;
            pendingAttack = attackType;
            stateTimer = GetTelegraphDuration(attackType);
            EnterState(AIState.Telegraph);
        }

        private void ExecutePendingAttack()
        {
            bool started;

            if (pendingAttack == AttackType.BossShockwave && config != null)
            {
                started = combat.TryBossShockwaveAttack(config.shockwaveDamage, config.shockwaveRadius, targetPlayer);
                shockwaveCooldownTimer = config.shockwaveCooldown;
            }
            else if (pendingAttack == AttackType.HeavyJumpKick)
            {
                started = combat.TryHeavyAttack(targetPlayer);
                if (!started)
                {
                    started = combat.TryLightAttack(targetPlayer);
                }
            }
            else
            {
                started = combat.TryLightAttack(targetPlayer);
            }

            float baseCooldown = config != null ? config.attackCooldown : 1.5f;
            float phaseMult = isPhase2Active && config != null ? config.phase2CooldownMultiplier : 1f;
            attackCooldownTimer = baseCooldown * phaseMult * UnityEngine.Random.Range(0.85f, 1.15f);

            EnterState(started ? AIState.Attack : AIState.Recover);
        }

        private AttackType SelectMeleeAttack()
        {
            float heavyChance = config != null ? config.heavyAttackChance : 0.35f;
            if (isPhase2Active)
            {
                heavyChance = Mathf.Clamp01(heavyChance + 0.15f);
            }

            return UnityEngine.Random.value < heavyChance
                ? AttackType.HeavyJumpKick
                : AttackType.LightPeck;
        }

        private bool CanStartBossShockwave(float distanceToPlayer)
        {
            if (config == null || !config.isBoss || !isPhase2Active)
            {
                return false;
            }

            return shockwaveCooldownTimer <= 0f &&
                   attackCooldownTimer <= 0.25f &&
                   distanceToPlayer <= config.shockwaveRadius * 1.65f;
        }

        private void TryReactiveBlock(float distance)
        {
            if (playerCombat == null || blockHoldTimer > 0f || config == null)
            {
                return;
            }

            if (playerCombat.CurrentState == FighterState.Attacking && distance <= GetPreferredRange() * 1.25f)
            {
                if (UnityEngine.Random.value < config.blockReactionChance * Time.deltaTime * 12f)
                {
                    blockHoldTimer = 0.45f;
                    combat.SetBlocking(true);
                }
            }
        }

        private void EnterState(AIState nextState)
        {
            if ((CurrentAIState == AIState.Telegraph || CurrentAIState == AIState.Aiming) &&
                nextState != AIState.Telegraph && nextState != AIState.Aiming)
            {
                combat.SetTelegraphVisual(false, Color.clear);
                HideAimVisuals();
                combat.SetSniperAiming(false);
            }

            if (nextState == AIState.Staggered || nextState == AIState.Dead || nextState == AIState.Idle)
            {
                combat.SetBlocking(false);
                combat.SetHoverLock(false);
                combat.SetSniperAiming(false);
                HideAimVisuals();
                blockHoldTimer = 0f;
            }

            if (nextState == AIState.Recover)
            {
                float baseRecover = config != null ? config.recoverDuration : 0.65f;
                float mult = isPhase2Active && config != null ? config.phase2RecoverMultiplier : 1f;
                stateTimer = baseRecover * mult;
            }

            CurrentAIState = nextState;
            OnAIStateChanged?.Invoke(nextState);
        }

        private Vector3 GetFlatVectorToTarget(out float distance)
        {
            if (targetPlayer == null)
            {
                distance = float.MaxValue;
                return transform.forward;
            }

            Vector3 delta = targetPlayer.position - transform.position;
            delta.y = 0f;
            distance = delta.magnitude;
            return delta;
        }

        private bool IsTargetDead()
        {
            return targetPlayer == null || (playerCombat != null && playerCombat.CurrentState == FighterState.Dead);
        }

        private float GetPreferredRange()
        {
            return config != null ? config.preferredCombatRange : 2.4f;
        }

        private float GetAggression()
        {
            float baseAggro = config != null ? config.aggression : 0.5f;
            return isPhase2Active ? Mathf.Clamp01(baseAggro + 0.25f) : baseAggro;
        }

        private float GetTelegraphDuration(AttackType type)
        {
            if (config == null)
            {
                return 0.4f;
            }

            if (type == AttackType.BossShockwave)
            {
                return config.shockwaveTelegraphDuration;
            }

            return isPhase2Active ? Mathf.Max(0.28f, config.telegraphDuration * 0.85f) : config.telegraphDuration;
        }

        private Color GetTelegraphColor(AttackType type)
        {
            switch (type)
            {
                case AttackType.BossShockwave:
                    return shockwaveTelegraphColor;
                case AttackType.HeavyJumpKick:
                    return heavyTelegraphColor;
                default:
                    return lightTelegraphColor;
            }
        }
    }
}
