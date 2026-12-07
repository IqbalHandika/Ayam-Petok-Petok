using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CluckOfTheColosseum
{
    [RequireComponent(typeof(CombatController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform targetEnemy;
        [SerializeField] private Camera referenceCamera;

        [Header("Movement & Facing")]
        [SerializeField] private float turnSpeed = 14f;
        [SerializeField] private float blockTurnSpeed = 18f;
        [SerializeField] private bool inputEnabled = true;

        private CombatController combat;
        private InputAction moveAction;
        private InputAction lightAttackAction;
        private InputAction heavyAttackAction;
        private InputAction dashAction;
        private InputAction jumpAction;
        private InputAction blockAction;

        public CombatController Combat => combat;
        public FighterStats Stats => combat != null ? combat.Stats : null;
        public Transform TargetEnemy => targetEnemy;

        private void Awake()
        {
            combat = GetComponent<CombatController>();
            SetupInputActions();
        }

        private void OnEnable()
        {
            moveAction?.Enable();
            lightAttackAction?.Enable();
            heavyAttackAction?.Enable();
            dashAction?.Enable();
            jumpAction?.Enable();
            blockAction?.Enable();
        }

        private void OnDisable()
        {
            moveAction?.Disable();
            lightAttackAction?.Disable();
            heavyAttackAction?.Disable();
            dashAction?.Disable();
            jumpAction?.Disable();
            blockAction?.Disable();
        }

        private void OnDestroy()
        {
            moveAction?.Dispose();
            lightAttackAction?.Dispose();
            heavyAttackAction?.Dispose();
            dashAction?.Dispose();
            jumpAction?.Dispose();
            blockAction?.Dispose();
        }

        private void Update()
        {
            if (!inputEnabled || combat == null || combat.CurrentState == FighterState.Dead)
            {
                if (combat != null)
                {
                    combat.SetJumpHeld(false);
                    if (combat.IsBlocking)
                    {
                        combat.SetBlocking(false);
                    }
                }
                return;
            }

            Vector2 moveInput = moveAction.ReadValue<Vector2>();
            Vector3 worldMove = GetCameraRelativeDirection(moveInput);

            RefreshDynamicTarget(worldMove);

            bool jumpHeld = jumpAction.IsPressed();
            combat.SetJumpHeld(jumpHeld);

            if (jumpAction.WasPressedThisFrame())
            {
                combat.TryJump();
            }

            bool blockHeld = blockAction.IsPressed();
            combat.SetBlocking(blockHeld);

            if (dashAction.WasPressedThisFrame())
            {
                Vector3 dashDir = worldMove.sqrMagnitude > 0.01f ? worldMove : transform.forward;
                combat.TryDash(dashDir);
                return;
            }

            if (!IsPointerBlockingMouseAttack())
            {
                if (heavyAttackAction.WasPressedThisFrame())
                {
                    combat.TryHeavyAttack(targetEnemy);
                }
                else if (lightAttackAction.WasPressedThisFrame())
                {
                    combat.TryLightAttack(targetEnemy);
                }
            }

            if (worldMove.sqrMagnitude > 0.01f)
            {
                combat.Move(worldMove);

                if (blockHeld && targetEnemy != null)
                {
                    combat.FaceDirection(targetEnemy.position - transform.position, blockTurnSpeed);
                }
                else if (!combat.IsAirKicking)
                {
                    combat.FaceDirection(worldMove, turnSpeed);
                }
            }
            else if (blockHeld && targetEnemy != null)
            {
                combat.FaceDirection(targetEnemy.position - transform.position, blockTurnSpeed);
            }
        }

        public void SetTarget(Transform enemy)
        {
            targetEnemy = enemy;
        }

        private void RefreshDynamicTarget(Vector3 moveDir)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.ActiveEnemies == null || gm.ActiveEnemies.Count == 0)
            {
                return;
            }

            Vector3 preferDir = moveDir.sqrMagnitude > 0.04f ? moveDir : transform.forward;
            EnemyAIController best = gm.GetBestTargetFor(transform.position, preferDir);
            if (best != null)
            {
                targetEnemy = best.transform;
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled && combat != null)
            {
                combat.SetJumpHeld(false);
                if (combat.IsBlocking)
                {
                    combat.SetBlocking(false);
                }
            }
        }

        private Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if (input.sqrMagnitude <= 0.0001f)
            {
                return Vector3.zero;
            }

            Camera cam = referenceCamera != null ? referenceCamera : Camera.main;
            if (cam == null)
            {
                return new Vector3(input.x, 0f, input.y).normalized;
            }

            Vector3 camForward = cam.transform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude < 0.0001f)
            {
                camForward = Vector3.forward;
            }
            camForward.Normalize();

            Vector3 camRight = cam.transform.right;
            camRight.y = 0f;
            camRight.Normalize();

            Vector3 dir = camForward * input.y + camRight * input.x;
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        private bool IsPointerBlockingMouseAttack()
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                return false;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return false;
            }

            return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
        }

        private void SetupInputActions()
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            lightAttackAction = new InputAction("LightAttack", InputActionType.Button);
            lightAttackAction.AddBinding("<Mouse>/leftButton");
            lightAttackAction.AddBinding("<Keyboard>/j");

            heavyAttackAction = new InputAction("HeavyAttack", InputActionType.Button);
            heavyAttackAction.AddBinding("<Mouse>/rightButton");
            heavyAttackAction.AddBinding("<Keyboard>/k");

            dashAction = new InputAction("Dash", InputActionType.Button);
            dashAction.AddBinding("<Keyboard>/leftShift");

            jumpAction = new InputAction("Jump", InputActionType.Button);
            jumpAction.AddBinding("<Keyboard>/space");

            blockAction = new InputAction("Block", InputActionType.Button);
            blockAction.AddBinding("<Keyboard>/q");
            blockAction.AddBinding("<Keyboard>/l");
        }
    }
}
