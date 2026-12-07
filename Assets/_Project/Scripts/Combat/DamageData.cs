using UnityEngine;

namespace CluckOfTheColosseum
{
    public enum FighterTeam
    {
        Player,
        Enemy
    }

    public enum AttackType
    {
        LightPeck,
        HeavyJumpKick,
        BossShockwave,
        AirKick,
        EggShot
    }

    public struct DamageData
    {
        public float Amount;
        public Vector3 KnockbackDirection;
        public float KnockbackForce;
        public AttackType AttackType;
        public float HitstopDuration;
        public float StaggerDuration;
        public float GuardStaminaDamage;
        public Vector3 HitPoint;
        public GameObject Attacker;
    }
}
