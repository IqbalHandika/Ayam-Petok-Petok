using UnityEngine;

namespace CluckOfTheColosseum
{
    public class ArenaCameraController : MonoBehaviour
    {
        public static ArenaCameraController Instance { get; private set; }

        [Header("Targets")]
        [SerializeField] private Transform playerTarget;
        [SerializeField] private Transform enemyTarget;

        [Header("Framing")]
        [SerializeField, Range(0f, 1f)] private float enemyMidpointWeight = 0.42f;
        [SerializeField] private float lookHeightOffset = 1.15f;
        [SerializeField] private float baseDistance = 10.5f;
        [SerializeField] private float minDistance = 8.5f;
        [SerializeField] private float maxDistance = 16.5f;
        [SerializeField] private float separationDistanceFactor = 0.65f;
        [SerializeField] private float heightOffset = 6.2f;
        [SerializeField] private float heightSeparationFactor = 0.2f;

        [Header("Smoothing & Orbit")]
        [SerializeField] private float positionSmoothTime = 0.22f;
        [SerializeField] private float lookSmoothSpeed = 9f;
        [SerializeField] private float orbitAdjustSpeed = 1.35f;
        [SerializeField] private float arenaClampRadius = 18.5f;

        private Vector3 currentVelocity;
        private Vector3 basePosition;
        private Vector3 smoothedLookPoint;
        private Vector3 orbitDirection = new Vector3(0f, 0f, -1f);
        private bool initialized;

        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            if (playerTarget == null)
            {
                return;
            }

            bool hasEnemy = TryComputeEnemyGroupFocus(out Vector3 enemyFocusPos, out float separation);
            Vector3 focusPoint = hasEnemy
                ? Vector3.Lerp(playerTarget.position, enemyFocusPos, enemyMidpointWeight)
                : playerTarget.position;
            focusPoint.y += lookHeightOffset;

            // Gently steer camera behind/angled toward player-enemy line without jarring flips
            if (hasEnemy)
            {
                Vector3 toEnemy = enemyFocusPos - playerTarget.position;
                toEnemy.y = 0f;
                if (toEnemy.sqrMagnitude > 1.2f)
                {
                    Vector3 desiredBack = -toEnemy.normalized;
                    Vector3 slightSide = Vector3.Cross(Vector3.up, desiredBack) * 0.28f;
                    Vector3 desiredOrbit = (desiredBack + slightSide).normalized;
                    orbitDirection = Vector3.Slerp(orbitDirection, desiredOrbit, orbitAdjustSpeed * Time.deltaTime).normalized;
                }
            }

            float targetDistance = Mathf.Clamp(
                baseDistance + separation * separationDistanceFactor,
                minDistance,
                maxDistance);
            float targetHeight = heightOffset + separation * heightSeparationFactor;

            Vector3 desiredPosition = focusPoint + orbitDirection * targetDistance + Vector3.up * targetHeight;

            // Keep camera comfortably within arena outer perimeter
            Vector2 flatPos = new Vector2(desiredPosition.x, desiredPosition.z);
            if (flatPos.sqrMagnitude > arenaClampRadius * arenaClampRadius)
            {
                Vector2 clamped = flatPos.normalized * arenaClampRadius;
                desiredPosition.x = clamped.x;
                desiredPosition.z = clamped.y;
            }

            if (!initialized)
            {
                basePosition = desiredPosition;
                smoothedLookPoint = focusPoint;
                initialized = true;
            }
            else
            {
                basePosition = Vector3.SmoothDamp(
                    basePosition,
                    desiredPosition,
                    ref currentVelocity,
                    positionSmoothTime);
                smoothedLookPoint = Vector3.Lerp(smoothedLookPoint, focusPoint, lookSmoothSpeed * Time.deltaTime);
            }

            Vector3 shakeOffset = ComputeShakeOffset();
            transform.position = basePosition + shakeOffset;

            Vector3 lookDir = smoothedLookPoint - transform.position;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, lookSmoothSpeed * Time.deltaTime);
            }
        }

        public void SetTargets(Transform player, Transform enemy)
        {
            playerTarget = player;
            enemyTarget = enemy;

            if (playerTarget != null && enemyTarget != null)
            {
                Vector3 toEnemy = enemyTarget.position - playerTarget.position;
                toEnemy.y = 0f;
                if (toEnemy.sqrMagnitude > 0.1f)
                {
                    orbitDirection = (-toEnemy.normalized + Vector3.Cross(Vector3.up, -toEnemy.normalized) * 0.22f).normalized;
                }
            }
        }

        public void TriggerShake(float intensity, float duration)
        {
            if (intensity < shakeIntensity && shakeTimer > 0f)
            {
                return;
            }

            shakeIntensity = intensity;
            shakeDuration = Mathf.Max(0.01f, duration);
            shakeTimer = shakeDuration;
        }

        private bool TryComputeEnemyGroupFocus(out Vector3 focusPos, out float separation)
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.ActiveEnemies != null && gm.ActiveEnemies.Count > 0)
            {
                Vector3 weightedSum = Vector3.zero;
                float totalWeight = 0f;
                float maxDist = 0f;

                for (int i = 0; i < gm.ActiveEnemies.Count; i++)
                {
                    EnemyAIController e = gm.ActiveEnemies[i];
                    if (e == null || !e.gameObject.activeInHierarchy || e.Stats == null || e.Stats.IsDead)
                    {
                        continue;
                    }

                    float dist = Vector3.Distance(playerTarget.position, e.transform.position);
                    // Closer enemies and Boss carry higher framing weight
                    float w = (e.IsBoss ? 2.4f : 1.0f) / Mathf.Max(2.0f, dist * 0.35f);
                    weightedSum += e.transform.position * w;
                    totalWeight += w;
                    if (dist > maxDist)
                    {
                        maxDist = dist;
                    }
                }

                if (totalWeight > 0.001f)
                {
                    focusPos = weightedSum / totalWeight;
                    separation = Mathf.Min(maxDist, 14.5f);
                    return true;
                }
            }

            if (enemyTarget != null && enemyTarget.gameObject.activeInHierarchy)
            {
                focusPos = enemyTarget.position;
                separation = Vector3.Distance(playerTarget.position, enemyTarget.position);
                return true;
            }

            focusPos = playerTarget.position;
            separation = 0f;
            return false;
        }

        private Vector3 ComputeShakeOffset()
        {
            if (shakeTimer <= 0f)
            {
                return Vector3.zero;
            }

            shakeTimer -= Time.unscaledDeltaTime;
            float falloff = Mathf.Clamp01(shakeTimer / shakeDuration);
            float mag = shakeIntensity * falloff;
            return new Vector3(
                (Random.value * 2f - 1f) * mag,
                (Random.value * 2f - 1f) * mag * 0.6f,
                0f);
        }
    }
}
