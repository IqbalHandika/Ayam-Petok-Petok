using UnityEngine;

namespace CluckOfTheColosseum
{
    [RequireComponent(typeof(CombatController))]
    public class RoosterAnimatorDriver : MonoBehaviour
    {
        private static readonly int HashIdle = Animator.StringToHash("Idle");
        private static readonly int HashRun = Animator.StringToHash("Run");
        private static readonly int HashPeck1 = Animator.StringToHash("Peck1");
        private static readonly int HashPeck2 = Animator.StringToHash("Peck2");
        private static readonly int HashPeck3 = Animator.StringToHash("Peck3");
        private static readonly int HashJumpKick = Animator.StringToHash("JumpKick");
        private static readonly int HashDash = Animator.StringToHash("Dash");
        private static readonly int HashBlock = Animator.StringToHash("Block");
        private static readonly int HashJump = Animator.StringToHash("Jump");
        private static readonly int HashFloat = Animator.StringToHash("Float");
        private static readonly int HashAirKick = Animator.StringToHash("AirKick");
        private static readonly int HashStagger = Animator.StringToHash("Stagger");
        private static readonly int HashDeath = Animator.StringToHash("Death");
        private static readonly int HashShockwave = Animator.StringToHash("Shockwave");
        private static readonly int HashEggAim = Animator.StringToHash("EggAim");
        private static readonly int HashEggFire = Animator.StringToHash("EggFire");

        [SerializeField] private Animator targetAnimator;
        [SerializeField] private float locomotionBlendTime = 0.11f;
        [SerializeField] private float combatBlendTime = 0.05f;

        private CombatController combat;
        private int currentStateHash;
        private float jumpStartTime = -10f;

        private void Awake()
        {
            combat = GetComponent<CombatController>();
            ResolveAnimator();
        }

        private void OnEnable()
        {
            if (combat == null)
            {
                combat = GetComponent<CombatController>();
            }

            ResolveAnimator();

            if (combat != null)
            {
                combat.OnAttackStarted += HandleAttackStarted;
                combat.OnDashStarted += HandleDashStarted;
                combat.OnJumpStarted += HandleJumpStarted;
                combat.OnStateChanged += HandleStateChanged;
                combat.OnEggFireTriggered += HandleEggFireTriggered;
            }
        }

        private void OnDisable()
        {
            if (combat != null)
            {
                combat.OnAttackStarted -= HandleAttackStarted;
                combat.OnDashStarted -= HandleDashStarted;
                combat.OnJumpStarted -= HandleJumpStarted;
                combat.OnStateChanged -= HandleStateChanged;
                combat.OnEggFireTriggered -= HandleEggFireTriggered;
            }
        }

        private void LateUpdate()
        {
            if (combat == null || targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            FighterState state = combat.CurrentState;
            if (state == FighterState.Dead ||
                state == FighterState.Staggered ||
                state == FighterState.Attacking ||
                state == FighterState.Dashing)
            {
                return;
            }

            int desiredHash;
            float blend = locomotionBlendTime;

            if (combat.IsSniperAiming)
            {
                desiredHash = targetAnimator.HasState(0, HashEggAim) ? HashEggAim : HashFloat;
                blend = 0.08f;
            }
            else if (combat.IsFluttering)
            {
                desiredHash = HashFloat;
                blend = 0.08f;
            }
            else if (combat.IsAirborne)
            {
                desiredHash = (Time.time - jumpStartTime < 0.34f) ? HashJump : HashFloat;
                blend = 0.10f;
            }
            else if (combat.IsBlocking)
            {
                desiredHash = HashBlock;
                blend = 0.08f;
            }
            else if (state == FighterState.Moving)
            {
                desiredHash = HashRun;
                blend = 0.10f;
            }
            else
            {
                desiredHash = HashIdle;
                blend = 0.14f;
            }

            if (desiredHash != currentStateHash)
            {
                CrossFadeTo(desiredHash, blend, restart: false);
            }
        }

        public void ResolveAnimator()
        {
            if (targetAnimator == null && combat != null && combat.VisualRoot != null)
            {
                targetAnimator = combat.VisualRoot.GetComponentInChildren<Animator>(true);
            }

            if (targetAnimator == null)
            {
                targetAnimator = GetComponentInChildren<Animator>(true);
            }

            if (targetAnimator != null)
            {
                targetAnimator.applyRootMotion = false;
            }

            if (combat != null)
            {
                combat.SetHasSkeletalAnimator(targetAnimator != null && targetAnimator.runtimeAnimatorController != null);
            }
        }

        private void HandleAttackStarted(AttackType type)
        {
            if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            switch (type)
            {
                case AttackType.LightPeck:
                    int step = combat != null ? combat.LightComboStep : 0;
                    int peckHash = step == 1 ? HashPeck2 : (step == 2 ? HashPeck3 : HashPeck1);
                    CrossFadeTo(peckHash, combatBlendTime, restart: true);
                    break;

                case AttackType.HeavyJumpKick:
                    CrossFadeTo(HashJumpKick, combatBlendTime, restart: true);
                    break;

                case AttackType.BossShockwave:
                    CrossFadeTo(HashShockwave, 0.06f, restart: true);
                    break;

                case AttackType.AirKick:
                    CrossFadeTo(HashAirKick, 0.04f, restart: true);
                    break;
            }
        }

        private void HandleDashStarted()
        {
            CrossFadeTo(HashDash, 0.04f, restart: true);
        }

        private void HandleJumpStarted()
        {
            jumpStartTime = Time.time;
            CrossFadeTo(HashJump, 0.05f, restart: true);
        }

        private void HandleEggFireTriggered()
        {
            if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            int hash = targetAnimator.HasState(0, HashEggFire) ? HashEggFire : HashFloat;
            CrossFadeTo(hash, 0.04f, restart: true);
        }

        private void HandleStateChanged(FighterState newState)
        {
            if (newState == FighterState.Dead)
            {
                CrossFadeTo(HashDeath, 0.06f, restart: true);
            }
            else if (newState == FighterState.Staggered)
            {
                CrossFadeTo(HashStagger, 0.04f, restart: true);
            }
            else if (newState == FighterState.Idle && currentStateHash == HashDeath)
            {
                CrossFadeTo(HashIdle, 0.02f, restart: true);
            }
        }

        private void CrossFadeTo(int stateHash, float blendDuration, bool restart)
        {
            if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            if (!targetAnimator.HasState(0, stateHash))
            {
                return;
            }

            currentStateHash = stateHash;
            if (restart)
            {
                targetAnimator.CrossFadeInFixedTime(stateHash, blendDuration, 0, 0f);
            }
            else
            {
                targetAnimator.CrossFadeInFixedTime(stateHash, blendDuration, 0);
            }
        }
    }
}
