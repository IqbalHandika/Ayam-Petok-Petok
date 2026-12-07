using UnityEngine;
using UnityEngine.Rendering;

namespace CluckOfTheColosseum
{
    public class EggProjectile : MonoBehaviour
    {
        [Header("Flight Settings")]
        [SerializeField] private float hitRadius = 0.42f;
        [SerializeField] private float maxLifetime = 4.0f;
        [SerializeField] private float spinSpeedDeg = 680f;
        [SerializeField] private float knockbackForce = 7.5f;
        [SerializeField] private float staggerDuration = 0.22f;

        private Vector3 velocity;
        private float damage;
        private FighterTeam ownerTeam;
        private GameObject ownerRoot;
        private float elapsed;
        private bool impacted;

        private static Material cachedShellMat;
        private static Material cachedYolkMat;

        public void Launch(Vector3 direction, float speed, float eggDamage, FighterTeam team, GameObject attacker)
        {
            Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            velocity = dir * Mathf.Max(6f, speed);
            damage = eggDamage;
            ownerTeam = team;
            ownerRoot = attacker;
            elapsed = 0f;
            impacted = false;

            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        private void Update()
        {
            if (impacted)
            {
                return;
            }

            float dt = Time.deltaTime;
            elapsed += dt;
            if (elapsed >= maxLifetime)
            {
                SpawnEggSplatVfx(transform.position);
                Destroy(gameObject);
                return;
            }

            Vector3 prevPos = transform.position;
            Vector3 step = velocity * dt;
            float dist = step.magnitude;

            if (dist > 0.0001f)
            {
                RaycastHit[] hits = Physics.SphereCastAll(
                    prevPos,
                    hitRadius,
                    step / dist,
                    dist,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                if (hits != null && hits.Length > 0)
                {
                    System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                    for (int i = 0; i < hits.Length; i++)
                    {
                        Collider col = hits[i].collider;
                        if (col == null) continue;

                        if (ownerRoot != null && (col.transform == ownerRoot.transform || col.transform.IsChildOf(ownerRoot.transform)))
                        {
                            continue;
                        }

                        FighterStats targetStats = col.GetComponentInParent<FighterStats>();
                        if (targetStats != null)
                        {
                            // Pass cleanly through allies and dead bodies
                            if (targetStats.Team == ownerTeam || targetStats.IsDead)
                            {
                                continue;
                            }

                            // Respect Feather Dash i-frames cleanly (egg whizzes past!)
                            if (targetStats.IsInvulnerable)
                            {
                                continue;
                            }

                            ApplyEggHit(targetStats, hits[i].point);
                            TriggerImpact(hits[i].point);
                            return;
                        }

                        // Hit floor or Colosseum stone wall
                        TriggerImpact(hits[i].point);
                        return;
                    }
                }
            }

            transform.position = prevPos + step;
            transform.Rotate(0f, 0f, spinSpeedDeg * dt, Space.Self);

            if (transform.position.y <= 0.12f)
            {
                TriggerImpact(new Vector3(transform.position.x, 0.12f, transform.position.z));
            }
        }

        private void ApplyEggHit(FighterStats target, Vector3 hitPoint)
        {
            CombatController targetCombat = target.GetComponent<CombatController>();
            bool targetBlocking = targetCombat != null && targetCombat.IsBlocking;

            Vector3 flatDir = new Vector3(velocity.x, 0f, velocity.z);
            if (flatDir.sqrMagnitude < 0.001f)
            {
                flatDir = (target.transform.position - transform.position);
                flatDir.y = 0f;
            }
            flatDir = flatDir.sqrMagnitude > 0.001f ? flatDir.normalized : Vector3.forward;

            DamageData data = new DamageData
            {
                Amount = damage,
                KnockbackForce = knockbackForce,
                KnockbackDirection = flatDir,
                AttackType = AttackType.EggShot,
                HitstopDuration = 0.04f,
                StaggerDuration = staggerDuration,
                GuardStaminaDamage = 20f,
                HitPoint = hitPoint,
                Attacker = ownerRoot
            };

            float dealt = target.TakeDamage(data, targetBlocking);
            if (dealt > 0f || targetBlocking)
            {
                if (targetBlocking)
                {
                    AudioManager.Instance?.PlayBlock();
                }
                else
                {
                    AudioManager.Instance?.PlayHit(0.95f);
                    ArenaCameraController.Instance?.TriggerShake(0.14f, 0.12f);
                }
            }
        }

        private void TriggerImpact(Vector3 point)
        {
            impacted = true;
            AudioManager.Instance?.PlayEggSplat();
            SpawnEggSplatVfx(point);
            Destroy(gameObject);
        }

        private static void SpawnEggSplatVfx(Vector3 center)
        {
            EnsureSplatMaterials();

            GameObject burstRoot = new GameObject("EggSplatBurstVFX");
            burstRoot.transform.position = center;

            // Stylized cartoon eggshell shards + golden yolk droplets (zero gore)
            const int shardCount = 12;
            for (int i = 0; i < shardCount; i++)
            {
                bool isYolk = i < 7;
                GameObject piece = GameObject.CreatePrimitive(isYolk ? PrimitiveType.Sphere : PrimitiveType.Cube);
                piece.name = isYolk ? "YolkDrop" : "ShellShard";
                piece.transform.SetParent(burstRoot.transform, false);

                Collider col = piece.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Renderer r = piece.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = isYolk ? cachedYolkMat : cachedShellMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }

                float scale = isYolk ? Random.Range(0.09f, 0.18f) : Random.Range(0.08f, 0.14f);
                piece.transform.localScale = isYolk
                    ? new Vector3(scale, scale * 0.75f, scale)
                    : new Vector3(scale, scale * 0.35f, scale * 0.9f);

                Vector3 vel = Random.onUnitSphere * Random.Range(2.4f, 6.0f);
                vel.y = Mathf.Abs(vel.y) + Random.Range(1.0f, 3.2f);

                EggSplatPiece mover = piece.AddComponent<EggSplatPiece>();
                mover.Initialize(vel, Random.Range(0.32f, 0.55f));
            }

            Destroy(burstRoot, 0.7f);
        }

        private static void EnsureSplatMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            if (cachedShellMat == null)
            {
                cachedShellMat = new Material(shader);
                cachedShellMat.enableInstancing = true;
                if (cachedShellMat.HasProperty("_BaseColor")) cachedShellMat.SetColor("_BaseColor", new Color(0.96f, 0.92f, 0.82f));
                if (cachedShellMat.HasProperty("_Smoothness")) cachedShellMat.SetFloat("_Smoothness", 0.35f);
            }

            if (cachedYolkMat == null)
            {
                cachedYolkMat = new Material(shader);
                cachedYolkMat.enableInstancing = true;
                if (cachedYolkMat.HasProperty("_BaseColor")) cachedYolkMat.SetColor("_BaseColor", new Color(1.0f, 0.76f, 0.08f));
                if (cachedYolkMat.HasProperty("_Smoothness")) cachedYolkMat.SetFloat("_Smoothness", 0.82f);
                cachedYolkMat.EnableKeyword("_EMISSION");
                if (cachedYolkMat.HasProperty("_EmissionColor")) cachedYolkMat.SetColor("_EmissionColor", new Color(0.45f, 0.28f, 0.02f));
            }
        }

        private class EggSplatPiece : MonoBehaviour
        {
            private Vector3 vel;
            private float life;
            private float age;
            private Vector3 initialScale;

            public void Initialize(Vector3 initialVel, float lifetime)
            {
                vel = initialVel;
                life = lifetime;
                initialScale = transform.localScale;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                age += dt;
                vel.y -= 14.5f * dt;
                transform.position += vel * dt;
                transform.Rotate(360f * dt, 240f * dt, 180f * dt);

                float remain = 1f - Mathf.Clamp01(age / Mathf.Max(0.05f, life));
                transform.localScale = initialScale * remain;
            }
        }
    }
}
