using System;
using System.Collections.Generic;
using UnityEngine;

namespace CluckOfTheColosseum
{
    public class Hitbox : MonoBehaviour
    {
        [SerializeField] private Transform hitboxOrigin;
        [SerializeField] private LayerMask targetLayers = ~0;
        [SerializeField] private float defaultGizmoRadius = 1.05f;

        private readonly HashSet<FighterStats> hitTargets = new HashSet<FighterStats>();
        private readonly Collider[] overlapBuffer = new Collider[16];

        public Vector3 OriginPosition => hitboxOrigin != null
            ? hitboxOrigin.position
            : transform.position + transform.forward * 0.95f + Vector3.up * 0.9f;

        public void SetOrigin(Transform origin)
        {
            hitboxOrigin = origin;
        }

        public void BeginSwing()
        {
            hitTargets.Clear();
        }

        public int CheckHits(
            Vector3 worldOrigin,
            float radius,
            FighterTeam attackerTeam,
            Transform attackerRoot,
            Action<FighterStats, Vector3> onHit)
        {
            int count = Physics.OverlapSphereNonAlloc(
                worldOrigin,
                radius,
                overlapBuffer,
                targetLayers,
                QueryTriggerInteraction.Collide);

            int newHits = 0;

            for (int i = 0; i < count; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null)
                {
                    continue;
                }

                if (attackerRoot != null && (col.transform == attackerRoot || col.transform.IsChildOf(attackerRoot)))
                {
                    continue;
                }

                FighterStats targetStats = col.GetComponentInParent<FighterStats>();
                if (targetStats == null || targetStats.IsDead || targetStats.Team == attackerTeam)
                {
                    continue;
                }

                if (!hitTargets.Add(targetStats))
                {
                    continue;
                }

                Vector3 hitPoint = col.ClosestPoint(worldOrigin);
                onHit?.Invoke(targetStats, hitPoint);
                newHits++;
            }

            return newHits;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.45f);
            Gizmos.DrawWireSphere(OriginPosition, defaultGizmoRadius);
        }
    }
}
