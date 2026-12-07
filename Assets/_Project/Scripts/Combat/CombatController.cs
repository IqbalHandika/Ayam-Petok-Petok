using System;
using System.Collections;
using UnityEngine;

namespace CluckOfTheColosseum
{
    public enum FighterState
    {
        Idle,
        Moving,
        Attacking,
        Blocking,
        Dashing,
        Staggered,
        Dead
    }

    [RequireComponent(typeof(FighterStats))]
    [RequireComponent(typeof(CharacterController))]
    public class CombatController : MonoBehaviour
    {
        private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

        private static int activeHitstopCount;
        private static float savedTimeScale = 1f;

        [Header("References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Hitbox hitbox;
        [SerializeField] private ParticleSystem featherBurstVfx;

        [Header("Arena Constraints")]
        [SerializeField] private float arenaRadius = 14.1f;
        [SerializeField] private float gravity = -26f;

        [Header("Light Attack (Peck)")]
        [SerializeField] private float lightStaminaCost = 12f;
        [SerializeField] private float lightCooldown = 0.32f;
        [SerializeField] private float lightWindup = 0.08f;
        [SerializeField] private float lightActiveDuration = 0.12f;
        [SerializeField] private float lightRecovery = 0.14f;
        [SerializeField] private float lightHitRadius = 1.05f;
        [SerializeField] private float lightKnockback = 5.5f;
        [SerializeField] private float lightStepSpeed = 4.5f;
        [SerializeField] private float comboResetWindow = 0.85f;

        [Header("Heavy Attack (Jump Kick / Spur Strike)")]
        [SerializeField] private float heavyStaminaCost = 28f;
        [SerializeField] private float heavyCooldown = 1.35f;
        [SerializeField] private float heavyWindup = 0.18f;
        [SerializeField] private float heavyActiveDuration = 0.18f;
        [SerializeField] private float heavyRecovery = 0.30f;
        [SerializeField] private float heavyHitRadius = 1.35f;
        [SerializeField] private float heavyKnockback = 13.5f;
        [SerializeField] private float heavyLeapForwardSpeed = 9.5f;
        [SerializeField] private float heavyJumpHeight = 1.4f;

        [Header("Wing Block")]
        [SerializeField] private float blockMoveSpeedMultiplier = 0.42f;
        [SerializeField] private float guardBreakStaggerDuration = 0.75f;

        [Header("Feather Dash (Evade)")]
        [SerializeField] private float dashStaminaCost = 20f;
        [SerializeField] private float dashCooldown = 1.05f;
        [SerializeField] private float dashDuration = 0.25f;
        [SerializeField] private float dashSpeed = 16f;

        [Header("Jump & Wing Flutter Float")]
        [SerializeField] private float jumpForce = 10.5f;
        [SerializeField] private float jumpStaminaCost = 0f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float flutterMaxFallSpeed = -1.6f;
        [SerializeField] private float flutterGravityScale = 0.18f;
        [SerializeField] private float flutterStaminaPerSecond = 10f;
        [SerializeField] private float airControlMultiplier = 0.88f;
        [SerializeField] private float wingFlapSpeed = 28f;
        [SerializeField] private float wingFlapAngle = 48f;

        [Header("Air Kick (Flutter Kick)")]
        [SerializeField] private float airKickStaminaCost = 8f;
        [SerializeField] private float airKickCooldown = 0.24f;
        [SerializeField] private float airKickDuration = 0.18f;
        [SerializeField] private float airKickDamageMultiplier = 0.9f;
        [SerializeField] private float airKickHeavyDamageMultiplier = 0.85f;
        [SerializeField] private float airKickHitRadius = 1.45f;
        [SerializeField] private float airKickKnockback = 7.5f;
        [SerializeField] private float airKickHeavyKnockback = 14f;
        [SerializeField] private float airKickFlutterLift = 1.6f;

        [Header("Feedback")]
        [SerializeField] private float lightHitstop = 0.04f;
        [SerializeField] private float heavyHitstop = 0.075f;
        [SerializeField] private float knockbackDrag = 9.5f;
        [SerializeField] private float hitFlashDuration = 0.12f;
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.92f, 0.75f, 1f);
        [SerializeField] private Color blockFlashColor = new Color(0.45f, 0.85f, 1f, 1f);

        private FighterStats stats;
        private CharacterController characterController;
        private Renderer[] visualRenderers;
        private MaterialPropertyBlock propertyBlock;

        private Vector3 visualRootDefaultLocalPos = Vector3.zero;
        private Quaternion visualRootDefaultLocalRot = Quaternion.identity;
        private Vector3 visualRootDefaultLocalScale = Vector3.one;
        private bool visualDefaultsCaptured;

        private Transform leftWing;
        private Transform rightWing;
        private Transform leftLeg;
        private Transform rightLeg;
        private Quaternion leftWingDefaultRot;
        private Quaternion rightWingDefaultRot;
        private Vector3 leftLegDefaultPos;
        private Vector3 rightLegDefaultPos;
        private Quaternion leftLegDefaultRot;
        private Quaternion rightLegDefaultRot;

        private Vector3 knockbackVelocity;
        private float verticalVelocity;
        private float groundedGraceTimer;
        private bool jumpHeld;
        private bool isAirKicking;
        private bool isHeavyAirKick;
        private int airKickLegToggle;
        private bool isMovingThisFrame;
        private float footstepTimer;
        private float flutterSoundTimer;
        private bool hoverLocked;
        private float hoverTargetAltitude = 2.8f;

        private float lightCooldownTimer;
        private float heavyCooldownTimer;
        private float dashCooldownTimer;
        private float airKickCooldownTimer;

        private int lightComboStep;
        private float lastLightAttackTime = -10f;

        private Coroutine actionRoutine;
        private Coroutine flashRoutine;
        private Coroutine staggerRoutine;

        private bool isTelegraphing;
        private Color telegraphTint = Color.red;
        private bool isHitFlashing;
        private Color currentFlashColor = Color.white;
        private Color customBaseTint;
        private bool hasCustomBaseTint;
        private bool isRageGlowing;
        private Color rageGlowColor = new Color(0.7f, 0.12f, 0.03f, 1f);
        private bool hasSkeletalAnimator;
        private bool ownsHitstop;

        public FighterState CurrentState { get; private set; } = FighterState.Idle;
        public FighterStats Stats => stats;
        public Transform VisualRoot => visualRoot;
        public int LightComboStep => lightComboStep;
        public bool HasSkeletalAnimator => hasSkeletalAnimator;
        public bool IsBusy => CurrentState == FighterState.Attacking ||
                              CurrentState == FighterState.Dashing ||
                              CurrentState == FighterState.Staggered ||
                              CurrentState == FighterState.Dead;
        public bool IsBlocking => CurrentState == FighterState.Blocking;
        public bool IsGrounded => characterController != null && characterController.isGrounded && verticalVelocity <= 0.1f;
        public bool IsAirborne => !IsGrounded && groundedGraceTimer <= 0f;
        public bool IsFluttering { get; private set; }
        public bool IsAirKicking => isAirKicking;
        public bool IsHoverLocked => hoverLocked;
        public bool IsSniperAiming { get; private set; }

        public float LightCooldownNormalized => lightCooldown > 0f ? Mathf.Clamp01(lightCooldownTimer / lightCooldown) : 0f;
        public float HeavyCooldownNormalized => heavyCooldown > 0f ? Mathf.Clamp01(heavyCooldownTimer / heavyCooldown) : 0f;
        public float DashCooldownNormalized => dashCooldown > 0f ? Mathf.Clamp01(dashCooldownTimer / dashCooldown) : 0f;

        public event Action<FighterState> OnStateChanged;
        public event Action<AttackType> OnAttackStarted;
        public event Action<AttackType, Vector3, bool> OnHitLanded;
        public event Action OnDashStarted;
        public event Action OnBlockImpact;
        public event Action OnJumpStarted;
        public event Action OnEggFireTriggered;

        private void Awake()
        {
            stats = GetComponent<FighterStats>();
            characterController = GetComponent<CharacterController>();

            if (hitbox == null)
            {
                hitbox = GetComponent<Hitbox>();
                if (hitbox == null)
                {
                    hitbox = gameObject.AddComponent<Hitbox>();
                }
            }

            CaptureVisualDefaults();

            Animator anim = visualRoot != null ? visualRoot.GetComponentInChildren<Animator>(true) : null;
            hasSkeletalAnimator = anim != null && anim.runtimeAnimatorController != null;

            propertyBlock = new MaterialPropertyBlock();
            RefreshVisualRenderers();
        }

        private void CaptureVisualDefaults()
        {
            if (visualDefaultsCaptured)
            {
                return;
            }

            if (visualRoot == null)
            {
                Transform foundVisual = transform.Find("VisualRoot");
                visualRoot = foundVisual != null ? foundVisual : transform;
            }

            if (visualRoot != null)
            {
                visualRootDefaultLocalPos = visualRoot.localPosition;
                visualRootDefaultLocalRot = visualRoot.localRotation;
                visualRootDefaultLocalScale = visualRoot.localScale.sqrMagnitude > 0.0001f
                    ? visualRoot.localScale
                    : Vector3.one;
                visualDefaultsCaptured = true;
            }
        }

        private void OnEnable()
        {
            stats.OnDamaged += HandleDamaged;
            stats.OnKnockbackRequested += HandleKnockback;
            stats.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            stats.OnDamaged -= HandleDamaged;
            stats.OnKnockbackRequested -= HandleKnockback;
            stats.OnDied -= HandleDied;
            ReleaseHitstopIfOwned();
        }

        private void Update()
        {
            TickCooldowns();
            ApplyExternalPhysics();

            if (!IsBusy && CurrentState != FighterState.Blocking)
            {
                SetState(isMovingThisFrame ? FighterState.Moving : FighterState.Idle);
            }

            TickMovementAndFlutterAudio();
            isMovingThisFrame = false;
            UpdateVisualGuardPose();
            UpdateVisualAirbornePose();
        }

        public void RefreshVisualRenderers()
        {
            visualRenderers = visualRoot != null
                ? visualRoot.GetComponentsInChildren<Renderer>(true)
                : GetComponentsInChildren<Renderer>(true);
            CacheVisualLimbs();
            ApplyVisualPropertyBlock();
        }

        private void CacheVisualLimbs()
        {
            if (visualRoot == null)
            {
                return;
            }

            leftWing = FindChildRecursive(visualRoot, "LeftWing");
            rightWing = FindChildRecursive(visualRoot, "RightWing");
            leftLeg = FindChildRecursive(visualRoot, "LeftLeg");
            rightLeg = FindChildRecursive(visualRoot, "RightLeg");

            if (leftWing != null) leftWingDefaultRot = leftWing.localRotation;
            if (rightWing != null) rightWingDefaultRot = rightWing.localRotation;
            if (leftLeg != null)
            {
                leftLegDefaultPos = leftLeg.localPosition;
                leftLegDefaultRot = leftLeg.localRotation;
            }
            if (rightLeg != null)
            {
                rightLegDefaultPos = rightLeg.localPosition;
                rightLegDefaultRot = rightLeg.localRotation;
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null)
            {
                return null;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName)
                {
                    return child;
                }

                Transform nested = FindChildRecursive(child, targetName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        public void SetBaseVisualTint(Color tint)
        {
            customBaseTint = tint;
            hasCustomBaseTint = true;
            ApplyVisualPropertyBlock();
        }

        public void SetRageGlow(bool active, Color glowColor)
        {
            isRageGlowing = active;
            rageGlowColor = glowColor;
            ApplyVisualPropertyBlock();
        }

        public void SetHasSkeletalAnimator(bool hasAnimator)
        {
            CaptureVisualDefaults();
            hasSkeletalAnimator = hasAnimator;
            if (hasAnimator && visualDefaultsCaptured)
            {
                ResetVisualPose();
            }
        }

        public void SetTelegraphVisual(bool active, Color tint)
        {
            isTelegraphing = active;
            telegraphTint = tint;
            ApplyVisualPropertyBlock();

            if (!hasSkeletalAnimator && visualRoot != null && CurrentState != FighterState.Attacking)
            {
                if (active)
                {
                    visualRoot.localPosition = visualRootDefaultLocalPos + new Vector3(0f, -0.1f, -0.15f);
                    visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(-12f, 0f, 0f);
                }
                else
                {
                    ResetVisualPose();
                }
            }
        }

        public void SetArenaRadius(float radius)
        {
            arenaRadius = Mathf.Max(2f, radius);
        }

        public void Move(Vector3 worldMoveDirection, float speedMultiplier = 1f)
        {
            bool blockedByGroundAttack = CurrentState == FighterState.Attacking && !isAirKicking;
            if (CurrentState == FighterState.Dead ||
                blockedByGroundAttack ||
                CurrentState == FighterState.Dashing ||
                CurrentState == FighterState.Staggered)
            {
                return;
            }

            worldMoveDirection.y = 0f;
            if (worldMoveDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Vector3 dir = worldMoveDirection.normalized;
            float blockMult = CurrentState == FighterState.Blocking ? blockMoveSpeedMultiplier : 1f;
            float airMult = IsGrounded ? 1f : airControlMultiplier;
            float moveStep = stats.MoveSpeed * speedMultiplier * blockMult * airMult;

            MoveCharacter(dir * (moveStep * Time.deltaTime));
            isMovingThisFrame = true;
        }

        public void SetJumpHeld(bool held)
        {
            jumpHeld = held;
        }

        public void SetHoverLock(bool enabled, float altitude = 2.8f)
        {
            hoverLocked = enabled;
            hoverTargetAltitude = Mathf.Max(0.8f, altitude);
            if (!enabled)
            {
                IsSniperAiming = false;
            }
        }

        public void SetSniperAiming(bool aiming)
        {
            IsSniperAiming = aiming;
        }

        public void TriggerEggFireVisual()
        {
            OnEggFireTriggered?.Invoke();
        }

        public bool TryJump()
        {
            if (IsBusy)
            {
                return false;
            }

            if (!IsGrounded && groundedGraceTimer <= 0f)
            {
                return false;
            }

            if (!stats.TryConsumeStamina(jumpStaminaCost))
            {
                return false;
            }

            if (CurrentState == FighterState.Blocking)
            {
                SetBlocking(false);
            }

            verticalVelocity = jumpForce;
            groundedGraceTimer = 0f;
            OnJumpStarted?.Invoke();
            AudioManager.Instance?.PlayJump();
            TriggerFeatherBurst(transform.position + Vector3.up * 0.25f);
            return true;
        }

        public void FaceDirection(Vector3 worldDirection, float turnSpeed = 14f)
        {
            if (CurrentState == FighterState.Dead)
            {
                return;
            }

            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Quaternion targetRot = Quaternion.LookRotation(worldDirection.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(turnSpeed * Time.deltaTime));
        }

        public void SnapFaceDirection(Vector3 worldDirection)
        {
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(worldDirection.normalized, Vector3.up);
        }

        public void SetBlocking(bool shouldBlock)
        {
            if (CurrentState == FighterState.Dead ||
                CurrentState == FighterState.Attacking ||
                CurrentState == FighterState.Dashing ||
                CurrentState == FighterState.Staggered)
            {
                return;
            }

            if (shouldBlock && IsGrounded && stats.CurrentStamina > 2f)
            {
                SetState(FighterState.Blocking);
                stats.SetStaminaRegenPaused(true);
            }
            else if (CurrentState == FighterState.Blocking)
            {
                stats.SetStaminaRegenPaused(false);
                SetState(FighterState.Idle);
                ResetVisualPose();
            }
        }

        public bool TryLightAttack(Transform autoFaceTarget = null)
        {
            if (!IsGrounded && groundedGraceTimer <= 0f)
            {
                return TryAirKick(autoFaceTarget, isHeavy: false);
            }

            if (IsBusy || lightCooldownTimer > 0f)
            {
                return false;
            }

            if (!stats.TryConsumeStamina(lightStaminaCost))
            {
                return false;
            }

            if (Time.time - lastLightAttackTime <= comboResetWindow)
            {
                lightComboStep = (lightComboStep + 1) % 3;
            }
            else
            {
                lightComboStep = 0;
            }

            lastLightAttackTime = Time.time;
            lightCooldownTimer = lightCooldown;

            SoftFaceTarget(autoFaceTarget);
            StartActionCoroutine(LightAttackRoutine(lightComboStep));
            return true;
        }

        public bool TryHeavyAttack(Transform autoFaceTarget = null)
        {
            if (!IsGrounded && groundedGraceTimer <= 0f)
            {
                return TryAirKick(autoFaceTarget, isHeavy: true);
            }

            if (IsBusy || heavyCooldownTimer > 0f)
            {
                return false;
            }

            if (!stats.TryConsumeStamina(heavyStaminaCost))
            {
                return false;
            }

            heavyCooldownTimer = heavyCooldown;
            SoftFaceTarget(autoFaceTarget);
            StartActionCoroutine(HeavyJumpKickRoutine());
            return true;
        }

        public bool TryAirKick(Transform autoFaceTarget = null, bool isHeavy = false)
        {
            if (CurrentState == FighterState.Dead ||
                CurrentState == FighterState.Staggered ||
                CurrentState == FighterState.Dashing ||
                isAirKicking)
            {
                return false;
            }

            if (isHeavy)
            {
                if (heavyCooldownTimer > 0f)
                {
                    return false;
                }
            }
            else if (airKickCooldownTimer > 0f)
            {
                return false;
            }

            float cost = isHeavy ? heavyStaminaCost * 0.65f : airKickStaminaCost;
            if (!stats.TryConsumeStamina(cost))
            {
                return false;
            }

            if (isHeavy)
            {
                heavyCooldownTimer = heavyCooldown * 0.75f;
            }
            else
            {
                airKickCooldownTimer = airKickCooldown;
            }

            if (IsFluttering || jumpHeld)
            {
                verticalVelocity = Mathf.Max(verticalVelocity, airKickFlutterLift);
            }

            airKickLegToggle = 1 - airKickLegToggle;
            SoftFaceTarget(autoFaceTarget);
            StartActionCoroutine(AirKickRoutine(isHeavy));
            return true;
        }

        public bool TryBossShockwaveAttack(float damage, float shockwaveRadius, Transform target = null)
        {
            if (IsBusy)
            {
                return false;
            }

            SoftFaceTarget(target);
            StartActionCoroutine(BossShockwaveRoutine(damage, shockwaveRadius, target));
            return true;
        }

        public bool TryDash(Vector3 worldDirection)
        {
            if (IsBusy || dashCooldownTimer > 0f)
            {
                return false;
            }

            if (!stats.TryConsumeStamina(dashStaminaCost))
            {
                return false;
            }

            dashCooldownTimer = dashCooldown;

            worldDirection.y = 0f;
            Vector3 dashDir = worldDirection.sqrMagnitude > 0.01f ? worldDirection.normalized : transform.forward;
            SnapFaceDirection(dashDir);

            StartActionCoroutine(DashRoutine(dashDir));
            return true;
        }

        public void ResetForRound(Vector3 spawnPos, Quaternion spawnRot)
        {
            StopAllActionCoroutines();
            ReleaseHitstopIfOwned();

            knockbackVelocity = Vector3.zero;
            verticalVelocity = 0f;
            hoverLocked = false;
            IsSniperAiming = false;
            groundedGraceTimer = 0f;
            jumpHeld = false;
            IsFluttering = false;
            isAirKicking = false;
            isHeavyAirKick = false;
            lightCooldownTimer = 0f;
            heavyCooldownTimer = 0f;
            dashCooldownTimer = 0f;
            airKickCooldownTimer = 0f;
            lightComboStep = 0;
            isTelegraphing = false;
            isHitFlashing = false;
            isRageGlowing = false;

            if (characterController != null)
            {
                characterController.enabled = false;
                transform.SetPositionAndRotation(spawnPos, spawnRot);
                characterController.enabled = true;
            }
            else
            {
                transform.SetPositionAndRotation(spawnPos, spawnRot);
            }

            stats.HealFull();
            SetState(FighterState.Idle);
            ResetVisualPose();
            ApplyVisualPropertyBlock();
        }

        private IEnumerator LightAttackRoutine(int comboIndex)
        {
            stats.SetStaminaRegenPaused(true);
            SetState(FighterState.Attacking);
            OnAttackStarted?.Invoke(AttackType.LightPeck);

            float comboDamageMult = comboIndex == 2 ? 1.35f : 1f;
            float comboKnockbackMult = comboIndex == 2 ? 1.45f : 1f;
            float lungeSign = comboIndex == 1 ? -1f : 1f;

            // Windup
            float elapsed = 0f;
            while (elapsed < lightWindup)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, lightWindup));
                if (!hasSkeletalAnimator && visualRoot != null)
                {
                    visualRoot.localPosition = visualRootDefaultLocalPos + new Vector3(0f, 0.05f * t, -0.18f * t);
                    visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(-14f * t, 12f * lungeSign * t, 0f);
                }
                yield return null;
            }

            // Active hitbox window
            AudioManager.Instance?.PlayPeckSwing(stats.Team == FighterTeam.Player ? 0.78f : 0.45f);
            hitbox.BeginSwing();
            elapsed = 0f;
            while (elapsed < lightActiveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, lightActiveDuration));

                MoveCharacter(transform.forward * (lightStepSpeed * Time.deltaTime));

                if (!hasSkeletalAnimator && visualRoot != null)
                {
                    visualRoot.localPosition = visualRootDefaultLocalPos + new Vector3(0f, 0.04f, Mathf.Lerp(-0.12f, 0.42f, t));
                    visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(Mathf.Lerp(-10f, 28f, t), -10f * lungeSign * t, 0f);
                }

                hitbox.CheckHits(
                    hitbox.OriginPosition,
                    lightHitRadius,
                    stats.Team,
                    transform,
                    (target, hitPoint) => ApplyHitToTarget(
                        target,
                        stats.LightDamage * comboDamageMult,
                        lightKnockback * comboKnockbackMult,
                        AttackType.LightPeck,
                        lightHitstop,
                        0.16f,
                        hitPoint));

                yield return null;
            }

            // Recovery
            elapsed = 0f;
            while (elapsed < lightRecovery)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, lightRecovery));
                if (!hasSkeletalAnimator && visualRoot != null)
                {
                    visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, visualRootDefaultLocalPos, t);
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, visualRootDefaultLocalRot, t);
                }
                yield return null;
            }

            if (!hasSkeletalAnimator) ResetVisualPose();
            stats.SetStaminaRegenPaused(false);
            actionRoutine = null;
            if (CurrentState != FighterState.Dead && CurrentState != FighterState.Staggered)
            {
                SetState(FighterState.Idle);
            }
        }

        private IEnumerator HeavyJumpKickRoutine()
        {
            stats.SetStaminaRegenPaused(true);
            SetState(FighterState.Attacking);
            OnAttackStarted?.Invoke(AttackType.HeavyJumpKick);

            // Windup crouch
            float elapsed = 0f;
            while (elapsed < heavyWindup)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, heavyWindup));
                if (!hasSkeletalAnimator && visualRoot != null)
                {
                    visualRoot.localPosition = visualRootDefaultLocalPos + new Vector3(0f, -0.18f * t, -0.2f * t);
                    visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(-22f * t, 0f, 0f);
                }
                yield return null;
            }

            // Forward leap + active strike window
            AudioManager.Instance?.PlayJumpKickSwing(stats.Team == FighterTeam.Player ? 0.92f : 0.65f);
            hitbox.BeginSwing();
            elapsed = 0f;
            while (elapsed < heavyActiveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, heavyActiveDuration));
                float arcHeight = Mathf.Sin(t * Mathf.PI) * heavyJumpHeight;

                MoveCharacter(transform.forward * (heavyLeapForwardSpeed * Time.deltaTime));

                if (visualRoot != null)
                {
                    if (hasSkeletalAnimator)
                    {
                        visualRoot.localPosition = visualRootDefaultLocalPos + new Vector3(0f, arcHeight * 0.55f, 0f);
                    }
                    else
                    {
                        visualRoot.localPosition = visualRootDefaultLocalPos + new Vector3(0f, arcHeight, 0.35f * t);
                        visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(Mathf.Lerp(-20f, 38f, t), 0f, 0f);
                    }
                }

                hitbox.CheckHits(
                    hitbox.OriginPosition + transform.forward * 0.25f,
                    heavyHitRadius,
                    stats.Team,
                    transform,
                    (target, hitPoint) => ApplyHitToTarget(
                        target,
                        stats.HeavyDamage,
                        heavyKnockback,
                        AttackType.HeavyJumpKick,
                        heavyHitstop,
                        0.32f,
                        hitPoint));

                yield return null;
            }

            // Landing recovery
            elapsed = 0f;
            while (elapsed < heavyRecovery)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, heavyRecovery));
                if (visualRoot != null)
                {
                    visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, visualRootDefaultLocalPos, t);
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, visualRootDefaultLocalRot, t);
                }
                yield return null;
            }

            ResetVisualPose();
            stats.SetStaminaRegenPaused(false);
            actionRoutine = null;
            if (CurrentState != FighterState.Dead && CurrentState != FighterState.Staggered)
            {
                SetState(FighterState.Idle);
            }
        }

        private IEnumerator BossShockwaveRoutine(float damage, float shockwaveRadius, Transform target)
        {
            stats.SetStaminaRegenPaused(true);
            SetState(FighterState.Attacking);
            OnAttackStarted?.Invoke(AttackType.BossShockwave);

            const float leapDuration = 0.42f;
            const float slamRecovery = 0.55f;
            float jumpPeak = 3.2f;

            Vector3 leapDirection = transform.forward;
            float leapSpeed = 4.5f;
            if (target != null)
            {
                Vector3 toTarget = target.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.25f)
                {
                    leapDirection = toTarget.normalized;
                    leapSpeed = Mathf.Clamp(toTarget.magnitude / leapDuration * 0.65f, 2f, 10f);
                    SnapFaceDirection(leapDirection);
                }
            }

            float elapsed = 0f;
            while (elapsed < leapDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / leapDuration);
                float arc = Mathf.Sin(t * Mathf.PI) * jumpPeak;

                MoveCharacter(leapDirection * (leapSpeed * Time.deltaTime));

                if (visualRoot != null)
                {
                    visualRoot.localPosition = visualRootDefaultLocalPos + new Vector3(0f, arc, 0f);
                    if (!hasSkeletalAnimator)
                    {
                        visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(Mathf.Lerp(-30f, 35f, t), 0f, 0f);
                    }
                }

                yield return null;
            }

            // Slam impact AoE
            ResetVisualPose();
            AudioManager.Instance?.PlayBossShockwave(1.0f);
            hitbox.BeginSwing();
            hitbox.CheckHits(
                transform.position + Vector3.up * 0.5f,
                shockwaveRadius,
                stats.Team,
                transform,
                (hitTarget, hitPoint) => ApplyHitToTarget(
                    hitTarget,
                    damage,
                    heavyKnockback * 1.3f,
                    AttackType.BossShockwave,
                    heavyHitstop * 1.25f,
                    0.45f,
                    hitPoint));

            SpawnShockwaveRingVisual(transform.position + Vector3.up * 0.08f, shockwaveRadius);

            ArenaCameraController cam = ArenaCameraController.Instance;
            if (cam != null)
            {
                cam.TriggerShake(0.32f, 0.24f);
            }

            yield return new WaitForSeconds(slamRecovery);

            stats.SetStaminaRegenPaused(false);
            actionRoutine = null;
            if (CurrentState != FighterState.Dead && CurrentState != FighterState.Staggered)
            {
                SetState(FighterState.Idle);
            }
        }

        private IEnumerator DashRoutine(Vector3 dashDir)
        {
            stats.SetStaminaRegenPaused(true);
            stats.SetInvulnerable(true);
            SetState(FighterState.Dashing);
            OnDashStarted?.Invoke();
            AudioManager.Instance?.PlayDash();
            TriggerFeatherBurst(transform.position + Vector3.up * 0.8f);

            float elapsed = 0f;
            while (elapsed < dashDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, dashDuration));
                float speedCurve = Mathf.Lerp(1.2f, 0.55f, t);

                MoveCharacter(dashDir * (dashSpeed * speedCurve * Time.deltaTime));

                if (!hasSkeletalAnimator && visualRoot != null)
                {
                    visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(22f, 0f, 0f);
                    visualRoot.localScale = new Vector3(
                        visualRootDefaultLocalScale.x * 0.9f,
                        visualRootDefaultLocalScale.y * 0.88f,
                        visualRootDefaultLocalScale.z * 1.18f);
                }

                yield return null;
            }

            stats.SetInvulnerable(false);
            stats.SetStaminaRegenPaused(false);
            ResetVisualPose();
            actionRoutine = null;

            if (CurrentState != FighterState.Dead && CurrentState != FighterState.Staggered)
            {
                SetState(FighterState.Idle);
            }
        }

        private IEnumerator AirKickRoutine(bool isHeavy)
        {
            isAirKicking = true;
            isHeavyAirKick = isHeavy;
            SetState(FighterState.Attacking);
            OnAttackStarted?.Invoke(AttackType.AirKick);
            AudioManager.Instance?.PlayAirKick(isHeavy ? 0.95f : 0.76f);

            float damage = isHeavy
                ? stats.HeavyDamage * airKickHeavyDamageMultiplier
                : stats.LightDamage * airKickDamageMultiplier;
            float kb = isHeavy ? airKickHeavyKnockback : airKickKnockback;
            float hitstop = isHeavy ? heavyHitstop : lightHitstop * 0.85f;
            float stagger = isHeavy ? 0.28f : 0.16f;
            float duration = isHeavy ? airKickDuration * 1.35f : airKickDuration;

            hitbox.BeginSwing();

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                if (!hasSkeletalAnimator && visualRoot != null)
                {
                    float pitch = isHeavy ? -24f : -14f;
                    visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(pitch, 0f, 0f);
                }

                // Slightly forward & downward sphere so floating rooster connects cleanly with grounded enemies
                Vector3 kickOrigin = transform.position + transform.forward * 0.85f + Vector3.up * 0.25f;
                hitbox.CheckHits(
                    kickOrigin,
                    isHeavy ? airKickHitRadius * 1.15f : airKickHitRadius,
                    stats.Team,
                    transform,
                    (target, hitPoint) => ApplyHitToTarget(
                        target,
                        damage,
                        kb,
                        AttackType.AirKick,
                        hitstop,
                        stagger,
                        hitPoint));

                if (IsGrounded && elapsed > 0.05f)
                {
                    break;
                }

                yield return null;
            }

            isAirKicking = false;
            isHeavyAirKick = false;
            if (visualRoot != null)
            {
                visualRoot.localRotation = visualRootDefaultLocalRot;
            }
            actionRoutine = null;

            if (CurrentState != FighterState.Dead && CurrentState != FighterState.Staggered)
            {
                SetState(FighterState.Idle);
            }
        }

        private void ApplyHitToTarget(
            FighterStats target,
            float damage,
            float knockbackForce,
            AttackType attackType,
            float hitstopDuration,
            float staggerDuration,
            Vector3 hitPoint)
        {
            CombatController targetCombat = target.GetComponent<CombatController>();
            bool targetBlocking = targetCombat != null && targetCombat.IsBlocking;

            Vector3 knockbackDir = target.transform.position - transform.position;
            knockbackDir.y = 0f;
            if (knockbackDir.sqrMagnitude < 0.0001f)
            {
                knockbackDir = transform.forward;
            }

            DamageData data = new DamageData
            {
                Amount = damage,
                KnockbackDirection = knockbackDir.normalized,
                KnockbackForce = knockbackForce,
                AttackType = attackType,
                HitstopDuration = hitstopDuration,
                StaggerDuration = staggerDuration,
                GuardStaminaDamage = attackType == AttackType.LightPeck ? 14f : 32f,
                HitPoint = hitPoint,
                Attacker = gameObject
            };

            float dealt = target.TakeDamage(data, targetBlocking);
            if (dealt > 0f || targetBlocking)
            {
                OnHitLanded?.Invoke(attackType, hitPoint, targetBlocking);
                if (targetBlocking)
                {
                    AudioManager.Instance?.PlayBlock();
                }
                else if (attackType == AttackType.LightPeck)
                {
                    AudioManager.Instance?.PlayHit(0.92f);
                }
                else
                {
                    AudioManager.Instance?.PlayHitHeavy(1.0f);
                }
                TriggerHitstop(hitstopDuration);

                ArenaCameraController cam = ArenaCameraController.Instance;
                if (cam != null)
                {
                    float shakeIntensity = attackType == AttackType.LightPeck ? 0.08f : 0.2f;
                    cam.TriggerShake(shakeIntensity, 0.12f);
                }
            }
        }

        private void HandleDamaged(DamageData data, float finalDamage, bool wasBlocked, bool guardBroken)
        {
            TriggerFeatherBurst(data.HitPoint);
            TriggerFlash(wasBlocked && !guardBroken ? blockFlashColor : hitFlashColor);

            if (wasBlocked && !guardBroken)
            {
                OnBlockImpact?.Invoke();
                return;
            }

            if (guardBroken)
            {
                AudioManager.Instance?.PlayGuardBreak();
            }

            if (stats.IsDead)
            {
                return;
            }

            float staggerTime = guardBroken ? guardBreakStaggerDuration : data.StaggerDuration;
            if (staggerTime > 0f)
            {
                hoverLocked = false;
                IsSniperAiming = false;
                EnterStagger(staggerTime);
            }
        }

        private void HandleKnockback(Vector3 direction, float force)
        {
            knockbackVelocity = direction.normalized * force;
        }

        private void HandleDied()
        {
            StopAllActionCoroutines();
            isTelegraphing = false;
            hoverLocked = false;
            IsSniperAiming = false;
            stats.SetInvulnerable(false);
            stats.SetStaminaRegenPaused(true);
            SetState(FighterState.Dead);
            TriggerFeatherBurst(transform.position + Vector3.up * 0.9f);

            if (!hasSkeletalAnimator && visualRoot != null)
            {
                visualRoot.localPosition = visualRootDefaultLocalPos + new Vector3(0f, -0.35f, 0f);
                visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(0f, 0f, 88f);
            }
        }

        private void EnterStagger(float duration)
        {
            StopAllActionCoroutines();
            isTelegraphing = false;
            hoverLocked = false;
            IsSniperAiming = false;
            stats.SetInvulnerable(false);
            stats.SetStaminaRegenPaused(false);
            SetState(FighterState.Staggered);
            staggerRoutine = StartCoroutine(StaggerRoutine(duration));
        }

        private IEnumerator StaggerRoutine(float duration)
        {
            if (!hasSkeletalAnimator && visualRoot != null)
            {
                visualRoot.localRotation = visualRootDefaultLocalRot * Quaternion.Euler(-20f, 0f, 10f);
            }

            yield return new WaitForSeconds(duration);

            ResetVisualPose();
            staggerRoutine = null;

            if (CurrentState != FighterState.Dead)
            {
                SetState(FighterState.Idle);
            }
        }

        private void TriggerFlash(Color color)
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }
            flashRoutine = StartCoroutine(HitFlashRoutine(color));
        }

        private IEnumerator HitFlashRoutine(Color color)
        {
            isHitFlashing = true;
            currentFlashColor = color;
            ApplyVisualPropertyBlock();

            yield return new WaitForSecondsRealtime(hitFlashDuration);

            isHitFlashing = false;
            ApplyVisualPropertyBlock();
            flashRoutine = null;
        }

        private void TriggerHitstop(float duration)
        {
            if (duration <= 0f || !gameObject.activeInHierarchy)
            {
                return;
            }
            StartCoroutine(HitstopRoutine(duration));
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            if (activeHitstopCount == 0)
            {
                savedTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            }

            activeHitstopCount++;
            ownsHitstop = true;
            Time.timeScale = 0.05f;

            yield return new WaitForSecondsRealtime(duration);

            activeHitstopCount = Mathf.Max(0, activeHitstopCount - 1);
            ownsHitstop = false;
            if (activeHitstopCount == 0)
            {
                Time.timeScale = savedTimeScale;
            }
        }

        private void ReleaseHitstopIfOwned()
        {
            if (!ownsHitstop)
            {
                return;
            }

            ownsHitstop = false;
            activeHitstopCount = Mathf.Max(0, activeHitstopCount - 1);
            if (activeHitstopCount == 0)
            {
                Time.timeScale = savedTimeScale;
            }
        }

        private void TriggerFeatherBurst(Vector3 worldPos)
        {
            if (featherBurstVfx == null)
            {
                return;
            }

            featherBurstVfx.transform.position = worldPos;
            featherBurstVfx.Play();
        }

        private void SpawnShockwaveRingVisual(Vector3 center, float maxRadius)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "BossShockwaveVisual";
            Collider ringCollider = ring.GetComponent<Collider>();
            if (ringCollider != null)
            {
                Destroy(ringCollider);
            }

            ring.transform.position = center;
            ring.transform.localScale = new Vector3(0.5f, 0.04f, 0.5f);

            Renderer rend = ring.GetComponent<Renderer>();
            if (rend != null)
            {
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                block.SetColor(BaseColorProp, new Color(1f, 0.45f, 0.1f, 1f));
                block.SetColor(EmissionColorProp, new Color(1.5f, 0.5f, 0.05f, 1f));
                rend.SetPropertyBlock(block);
            }

            StartCoroutine(ExpandAndDestroyShockwave(ring, maxRadius * 2f, 0.35f));
        }

        private IEnumerator ExpandAndDestroyShockwave(GameObject ring, float targetDiameter, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && ring != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float d = Mathf.Lerp(0.8f, targetDiameter, t);
                ring.transform.localScale = new Vector3(d, Mathf.Lerp(0.08f, 0.01f, t), d);
                yield return null;
            }

            if (ring != null)
            {
                Destroy(ring);
            }
        }

        private void TickCooldowns()
        {
            if (lightCooldownTimer > 0f)
            {
                lightCooldownTimer = Mathf.Max(0f, lightCooldownTimer - Time.deltaTime);
            }

            if (heavyCooldownTimer > 0f)
            {
                heavyCooldownTimer = Mathf.Max(0f, heavyCooldownTimer - Time.deltaTime);
            }

            if (dashCooldownTimer > 0f)
            {
                dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);
            }

            if (airKickCooldownTimer > 0f)
            {
                airKickCooldownTimer = Mathf.Max(0f, airKickCooldownTimer - Time.deltaTime);
            }
        }

        private void ApplyExternalPhysics()
        {
            if (characterController == null || !characterController.enabled)
            {
                return;
            }

            bool grounded = characterController.isGrounded;
            if (hoverLocked && CurrentState != FighterState.Dead && CurrentState != FighterState.Staggered)
            {
                groundedGraceTimer = 0f;
                IsFluttering = true;
                float bob = Mathf.Sin(Time.time * 5.4f) * 0.14f;
                float desiredY = hoverTargetAltitude + bob;
                verticalVelocity = Mathf.Clamp((desiredY - transform.position.y) * 5.6f, -5.5f, 9.5f);
            }
            else if (grounded && verticalVelocity <= 0f)
            {
                groundedGraceTimer = coyoteTime;
                verticalVelocity = -2f;
                IsFluttering = false;
            }
            else
            {
                groundedGraceTimer = Mathf.Max(0f, groundedGraceTimer - Time.deltaTime);

                bool canFlutter = jumpHeld &&
                                  verticalVelocity <= 0.6f &&
                                  stats.CurrentStamina > 0.5f &&
                                  CurrentState != FighterState.Dead &&
                                  CurrentState != FighterState.Staggered &&
                                  CurrentState != FighterState.Dashing;

                if (canFlutter)
                {
                    IsFluttering = true;
                    stats.DrainStamina(flutterStaminaPerSecond * Time.deltaTime);
                    verticalVelocity += gravity * flutterGravityScale * Time.deltaTime;
                    if (verticalVelocity < flutterMaxFallSpeed)
                    {
                        verticalVelocity = Mathf.MoveTowards(verticalVelocity, flutterMaxFallSpeed, 42f * Time.deltaTime);
                    }
                }
                else
                {
                    IsFluttering = false;
                    if (CurrentState == FighterState.Dashing)
                    {
                        verticalVelocity = Mathf.Max(verticalVelocity, 0f);
                    }
                    else
                    {
                        verticalVelocity += gravity * Time.deltaTime;
                    }
                }
            }

            Vector3 motion = (knockbackVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
            MoveCharacter(motion);

            knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, Mathf.Clamp01(knockbackDrag * Time.deltaTime));
            if (knockbackVelocity.sqrMagnitude < 0.01f)
            {
                knockbackVelocity = Vector3.zero;
            }
        }

        private void MoveCharacter(Vector3 delta)
        {
            if (characterController == null || !characterController.enabled)
            {
                return;
            }

            characterController.Move(delta);
            ClampInsideArena();
        }

        private void ClampInsideArena()
        {
            Vector3 pos = transform.position;
            Vector2 horizontal = new Vector2(pos.x, pos.z);
            if (horizontal.sqrMagnitude > arenaRadius * arenaRadius)
            {
                Vector2 clamped = horizontal.normalized * arenaRadius;
                Vector3 correction = new Vector3(clamped.x - pos.x, 0f, clamped.y - pos.z);
                characterController.Move(correction);
            }
        }

        private void SoftFaceTarget(Transform target)
        {
            if (target == null)
            {
                return;
            }

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                SnapFaceDirection(toTarget);
            }
        }

        private void StartActionCoroutine(IEnumerator routine)
        {
            if (actionRoutine != null)
            {
                StopCoroutine(actionRoutine);
            }
            actionRoutine = StartCoroutine(routine);
        }

        private void StopAllActionCoroutines()
        {
            isAirKicking = false;
            isHeavyAirKick = false;

            if (actionRoutine != null)
            {
                StopCoroutine(actionRoutine);
                actionRoutine = null;
            }

            if (staggerRoutine != null)
            {
                StopCoroutine(staggerRoutine);
                staggerRoutine = null;
            }
        }

        private void SetState(FighterState newState)
        {
            if (CurrentState == newState)
            {
                return;
            }

            CurrentState = newState;
            OnStateChanged?.Invoke(newState);
        }

        private void UpdateVisualGuardPose()
        {
            if (hasSkeletalAnimator || visualRoot == null || CurrentState != FighterState.Blocking)
            {
                return;
            }

            Vector3 guardPos = visualRootDefaultLocalPos + new Vector3(0f, -0.08f, -0.06f);
            Quaternion guardRot = visualRootDefaultLocalRot * Quaternion.Euler(8f, 0f, 0f);
            Vector3 guardScale = new Vector3(
                visualRootDefaultLocalScale.x * 1.12f,
                visualRootDefaultLocalScale.y * 0.92f,
                visualRootDefaultLocalScale.z * 0.95f);

            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, guardPos, 15f * Time.deltaTime);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, guardRot, 15f * Time.deltaTime);
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, guardScale, 15f * Time.deltaTime);
        }

        private void UpdateVisualAirbornePose()
        {
            if (hasSkeletalAnimator || visualRoot == null || CurrentState == FighterState.Dead || CurrentState == FighterState.Staggered)
            {
                return;
            }

            bool flapping = IsFluttering || (!IsGrounded && verticalVelocity > 3.5f);

            if (leftWing != null && rightWing != null)
            {
                if (flapping)
                {
                    float flap = Mathf.Sin(Time.time * wingFlapSpeed) * wingFlapAngle;
                    leftWing.localRotation = RotateLimbAroundVisualAxis(leftWing, leftWingDefaultRot, Vector3.forward, -flap - 26f);
                    rightWing.localRotation = RotateLimbAroundVisualAxis(rightWing, rightWingDefaultRot, Vector3.forward, flap + 26f);
                }
                else
                {
                    float returnRate = 16f * Time.deltaTime;
                    leftWing.localRotation = Quaternion.Slerp(leftWing.localRotation, leftWingDefaultRot, returnRate);
                    rightWing.localRotation = Quaternion.Slerp(rightWing.localRotation, rightWingDefaultRot, returnRate);
                }
            }

            if (leftLeg != null && rightLeg != null)
            {
                if (isAirKicking)
                {
                    bool kickLeft = isHeavyAirKick || airKickLegToggle == 0;
                    bool kickRight = isHeavyAirKick || airKickLegToggle == 1;

                    ApplyLegKickPose(leftLeg, leftLegDefaultPos, leftLegDefaultRot, kickLeft);
                    ApplyLegKickPose(rightLeg, rightLegDefaultPos, rightLegDefaultRot, kickRight);
                }
                else if (!IsGrounded)
                {
                    float rate = 14f * Time.deltaTime;
                    leftLeg.localPosition = Vector3.Lerp(leftLeg.localPosition, leftLegDefaultPos, rate);
                    rightLeg.localPosition = Vector3.Lerp(rightLeg.localPosition, rightLegDefaultPos, rate);
                    leftLeg.localRotation = Quaternion.Slerp(
                        leftLeg.localRotation,
                        RotateLimbAroundVisualAxis(leftLeg, leftLegDefaultRot, Vector3.right, 24f),
                        rate);
                    rightLeg.localRotation = Quaternion.Slerp(
                        rightLeg.localRotation,
                        RotateLimbAroundVisualAxis(rightLeg, rightLegDefaultRot, Vector3.right, 24f),
                        rate);
                }
                else
                {
                    float rate = 18f * Time.deltaTime;
                    leftLeg.localPosition = Vector3.Lerp(leftLeg.localPosition, leftLegDefaultPos, rate);
                    rightLeg.localPosition = Vector3.Lerp(rightLeg.localPosition, rightLegDefaultPos, rate);
                    leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, leftLegDefaultRot, rate);
                    rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, rightLegDefaultRot, rate);
                }
            }
        }

        private Quaternion RotateLimbAroundVisualAxis(Transform limb, Quaternion defaultLocalRot, Vector3 visualLocalAxis, float angleDeg)
        {
            if (limb == null || limb.parent == null || visualRoot == null)
            {
                return defaultLocalRot * Quaternion.AngleAxis(angleDeg, visualLocalAxis);
            }

            Vector3 worldAxis = visualRoot.TransformDirection(visualLocalAxis).normalized;
            Vector3 parentLocalAxis = limb.parent.InverseTransformDirection(worldAxis).normalized;
            return Quaternion.AngleAxis(angleDeg, parentLocalAxis) * defaultLocalRot;
        }

        private void ApplyLegKickPose(Transform leg, Vector3 defaultPos, Quaternion defaultRot, bool extending)
        {
            leg.localPosition = defaultPos;
            float kickAngle = extending ? -72f : 28f;
            leg.localRotation = RotateLimbAroundVisualAxis(leg, defaultRot, Vector3.right, kickAngle);
        }

        private void ResetVisualPose()
        {
            CaptureVisualDefaults();
            if (visualRoot == null)
            {
                return;
            }

            visualRoot.localPosition = visualRootDefaultLocalPos;
            visualRoot.localRotation = visualRootDefaultLocalRot;
            visualRoot.localScale = visualRootDefaultLocalScale;

            if (!hasSkeletalAnimator)
            {
                if (leftWing != null) leftWing.localRotation = leftWingDefaultRot;
                if (rightWing != null) rightWing.localRotation = rightWingDefaultRot;
                if (leftLeg != null)
                {
                    leftLeg.localPosition = leftLegDefaultPos;
                    leftLeg.localRotation = leftLegDefaultRot;
                }
                if (rightLeg != null)
                {
                    rightLeg.localPosition = rightLegDefaultPos;
                    rightLeg.localRotation = rightLegDefaultRot;
                }
            }
        }

        private void TickMovementAndFlutterAudio()
        {
            if (CurrentState == FighterState.Dead)
            {
                return;
            }

            bool isPlayer = stats != null && stats.Team == FighterTeam.Player;

            if (IsFluttering)
            {
                flutterSoundTimer -= Time.deltaTime;
                if (flutterSoundTimer <= 0f)
                {
                    AudioManager.Instance?.PlayWingFlutter(isPlayer ? 0.54f : 0.25f);
                    flutterSoundTimer = 0.21f;
                }
            }
            else
            {
                flutterSoundTimer = 0f;
            }

            if (isMovingThisFrame && IsGrounded && CurrentState != FighterState.Dashing && CurrentState != FighterState.Attacking)
            {
                footstepTimer -= Time.deltaTime;
                if (footstepTimer <= 0f)
                {
                    AudioManager.Instance?.PlayFootstepSand(isPlayer ? 0.36f : 0.14f);
                    footstepTimer = CurrentState == FighterState.Blocking ? 0.36f : 0.26f;
                }
            }
            else
            {
                footstepTimer = 0.06f;
            }
        }

        private void ApplyVisualPropertyBlock()
        {
            if (visualRenderers == null || visualRenderers.Length == 0)
            {
                return;
            }

            bool applyOverride = isHitFlashing || isTelegraphing || isRageGlowing || hasCustomBaseTint;

            for (int i = 0; i < visualRenderers.Length; i++)
            {
                Renderer rend = visualRenderers[i];
                if (rend == null)
                {
                    continue;
                }

                if (!applyOverride)
                {
                    rend.SetPropertyBlock(null);
                    continue;
                }

                rend.GetPropertyBlock(propertyBlock);

                if (isHitFlashing)
                {
                    propertyBlock.SetColor(EmissionColorProp, currentFlashColor * 1.35f);
                }
                else if (isTelegraphing)
                {
                    propertyBlock.SetColor(EmissionColorProp, telegraphTint * 1.45f);
                }
                else if (isRageGlowing)
                {
                    propertyBlock.SetColor(EmissionColorProp, rageGlowColor);
                }
                else if (hasCustomBaseTint)
                {
                    if (rend.gameObject.name == "Body" || rend.gameObject.name == "Head")
                    {
                        propertyBlock.SetColor(BaseColorProp, customBaseTint);
                    }
                    propertyBlock.SetColor(EmissionColorProp, Color.black);
                }

                rend.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
