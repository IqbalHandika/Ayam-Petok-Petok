using UnityEngine;

namespace CluckOfTheColosseum
{
    public class SpectatorRooster : MonoBehaviour
    {
        private Transform bodyPivot;
        private Transform headPivot;
        private Transform lowerBeakPivot;
        private Transform leftWingPivot;
        private Transform rightWingPivot;
        private Transform tailPivot;
        private Transform flagPivot;
        private Transform bubbleAnchor;

        private Vector3 baseLocalPosition;
        private Quaternion baseLocalRotation;
        private Vector3 bodyDefaultLocalPos;

        private float phaseOffset;
        private float energyFactor;
        private float bounceFrequency;
        private float arenaAngleDeg;
        private float gossipTimer;
        private float gossipYawOffset;

        private float jumpTimer;
        private float jumpDuration;
        private float jumpHeight;
        private float flapTimer;
        private float chatterTimer;
        private float chatterIntensity;
        private float shockTimer;
        private float celebrateSpin;

        public Transform BubbleAnchor => bubbleAnchor != null ? bubbleAnchor : transform;
        public float ArenaAngleDeg => arenaAngleDeg;
        public bool IsChattering => chatterTimer > 0f;

        public void ConfigureRig(
            Transform body,
            Transform head,
            Transform lowerBeak,
            Transform leftWing,
            Transform rightWing,
            Transform tail,
            Transform flag,
            Transform bubble)
        {
            bodyPivot = body;
            headPivot = head;
            lowerBeakPivot = lowerBeak;
            leftWingPivot = leftWing;
            rightWingPivot = rightWing;
            tailPivot = tail;
            flagPivot = flag;
            bubbleAnchor = bubble;

            if (bodyPivot != null)
            {
                bodyDefaultLocalPos = bodyPivot.localPosition;
            }
        }

        public void InitializePlacement(float angleDeg, float seed)
        {
            arenaAngleDeg = angleDeg;
            baseLocalPosition = transform.localPosition;
            baseLocalRotation = transform.localRotation;

            phaseOffset = seed * 17.31f;
            energyFactor = Mathf.Lerp(0.78f, 1.38f, Mathf.Repeat(seed * 3.71f, 1f));
            bounceFrequency = Mathf.Lerp(4.2f, 6.8f, Mathf.Repeat(seed * 7.13f, 1f));
            gossipTimer = Mathf.Lerp(2.5f, 8.5f, Mathf.Repeat(seed * 5.29f, 1f));
        }

        public void TriggerJump(float height, float duration, float extraFlapTime = 0.5f, bool spin = false)
        {
            if (height >= jumpHeight * 0.7f || jumpTimer <= 0f)
            {
                jumpHeight = height * Mathf.Lerp(0.85f, 1.2f, energyFactor - 0.5f);
                jumpDuration = Mathf.Max(0.18f, duration);
                jumpTimer = jumpDuration;
            }

            flapTimer = Mathf.Max(flapTimer, extraFlapTime);
            if (spin)
            {
                celebrateSpin = Random.value > 0.5f ? 360f : -360f;
            }
        }

        public void StartChatter(float duration, bool isShout)
        {
            chatterTimer = Mathf.Max(chatterTimer, duration);
            chatterIntensity = isShout ? 1f : 0.65f;
            TriggerJump(isShout ? 0.52f : 0.24f, isShout ? 0.36f : 0.24f, isShout ? duration * 0.85f : 0.45f);
        }

        public void TriggerShock(float duration)
        {
            shockTimer = Mathf.Max(shockTimer, duration);
            flapTimer = Mathf.Max(flapTimer, duration);
            TriggerJump(0.32f, 0.26f, duration);
        }

        public void TickAnimation(float time, float dt, float crowdHype, Vector3 focusWorldPoint, bool celebrating)
        {
            if (bodyPivot == null)
            {
                return;
            }

            // Update timers
            if (flapTimer > 0f) flapTimer -= dt;
            if (chatterTimer > 0f) chatterTimer -= dt;
            if (shockTimer > 0f) shockTimer -= dt;

            // Occasional playful gossip glance toward neighboring chicken
            gossipTimer -= dt;
            if (gossipTimer <= 0f)
            {
                if (Mathf.Abs(gossipYawOffset) > 1f)
                {
                    gossipYawOffset = 0f;
                    gossipTimer = Random.Range(3.2f, 7.5f);
                }
                else
                {
                    gossipYawOffset = Random.value > 0.5f ? Random.Range(24f, 44f) : Random.Range(-44f, -24f);
                    gossipTimer = Random.Range(0.7f, 1.5f);
                    if (Random.value < 0.35f)
                    {
                        TriggerJump(0.18f, 0.20f, 0.22f);
                    }
                }
            }

            // Celebratory continuous hopping
            if (celebrating && jumpTimer <= 0f && Random.value < dt * (2.6f * energyFactor))
            {
                TriggerJump(Random.Range(0.38f, 0.72f), Random.Range(0.28f, 0.42f), 0.55f, Random.value < 0.28f);
            }
            else if (crowdHype > 0.35f && jumpTimer <= 0f && Random.value < dt * crowdHype * 1.4f * energyFactor)
            {
                TriggerJump(Random.Range(0.22f, 0.48f), Random.Range(0.24f, 0.36f), 0.4f);
            }

            // Jump arc & squash/stretch
            float jumpY = 0f;
            float spinYaw = 0f;
            float stretchY = 1f;
            if (jumpTimer > 0f)
            {
                jumpTimer -= dt;
                float u = 1f - Mathf.Clamp01(jumpTimer / Mathf.Max(0.01f, jumpDuration));
                jumpY = Mathf.Sin(u * Mathf.PI) * jumpHeight;
                stretchY = 1f + Mathf.Sin(u * Mathf.PI) * 0.16f - (u > 0.85f ? 0.12f : 0f);
                if (Mathf.Abs(celebrateSpin) > 1f)
                {
                    spinYaw = celebrateSpin * u;
                }
            }
            else
            {
                celebrateSpin = 0f;
            }

            // Rhythmic lively cheer bob
            float activeRate = bounceFrequency * (1f + crowdHype * 0.75f);
            float wave = Mathf.Sin(time * activeRate + phaseOffset);
            float bounceAbs = Mathf.Abs(wave);
            float idleHop = bounceAbs * (0.045f + crowdHype * 0.09f) * energyFactor;
            float swayRoll = Mathf.Sin(time * (activeRate * 0.5f) + phaseOffset) * (4.5f + crowdHype * 7.5f);

            transform.localPosition = baseLocalPosition + new Vector3(0f, jumpY + idleHop, 0f);
            transform.localRotation = baseLocalRotation * Quaternion.Euler(0f, spinYaw, 0f);

            // Body pitch lean + comic squash & stretch
            float leanForward = shockTimer > 0f
                ? -14f
                : (8f + crowdHype * 10f + (chatterTimer > 0f ? 8f : 0f)) * (0.6f + 0.4f * bounceAbs);
            float squashScaleY = stretchY * (1f + wave * (0.04f + crowdHype * 0.045f));
            float squashScaleXZ = 1f / Mathf.Sqrt(Mathf.Max(0.72f, squashScaleY));

            bodyPivot.localPosition = bodyDefaultLocalPos;
            bodyPivot.localRotation = Quaternion.Euler(leanForward, 0f, swayRoll);
            bodyPivot.localScale = new Vector3(squashScaleXZ, squashScaleY, squashScaleXZ);

            // Head tracking toward active fight midpoint + chatter/shock bob
            if (headPivot != null)
            {
                Vector3 toFocusLocal = bodyPivot.InverseTransformPoint(focusWorldPoint) - headPivot.localPosition;
                float targetYaw = Mathf.Atan2(toFocusLocal.x, Mathf.Max(0.25f, toFocusLocal.z)) * Mathf.Rad2Deg;
                targetYaw = Mathf.Clamp(targetYaw, -48f, 48f) + (crowdHype > 0.45f ? 0f : gossipYawOffset);

                float headPitch = Mathf.Clamp(-toFocusLocal.y * 2.2f, -12f, 22f);
                if (chatterTimer > 0f)
                {
                    headPitch += Mathf.Sin(time * 24f + phaseOffset) * 14f * chatterIntensity - 8f;
                }
                else
                {
                    headPitch += Mathf.Sin(time * activeRate + phaseOffset) * (5f + crowdHype * 7f);
                }

                float headYawJitter = shockTimer > 0f ? Mathf.Sin(time * 38f + phaseOffset) * 26f : 0f;
                Quaternion desiredHeadRot = Quaternion.Euler(headPitch, targetYaw + headYawJitter, -swayRoll * 0.4f);
                headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, desiredHeadRot, Mathf.Clamp01(dt * 12f));
            }

            // Articulated lower beak opens rapidly when shouting comic gibberish
            if (lowerBeakPivot != null)
            {
                float jawOpen = 4f;
                if (chatterTimer > 0f)
                {
                    float cluckWave = 0.5f + 0.5f * Mathf.Sin(time * (28f + chatterIntensity * 10f) + phaseOffset);
                    jawOpen = Mathf.Lerp(10f, 44f * chatterIntensity, cluckWave);
                }
                else if (shockTimer > 0f)
                {
                    jawOpen = 36f;
                }
                else if (crowdHype > 0.55f)
                {
                    jawOpen = 8f + Mathf.Abs(Mathf.Sin(time * 16f + phaseOffset)) * 18f * crowdHype;
                }

                lowerBeakPivot.localRotation = Quaternion.Euler(jawOpen, 0f, 0f);
            }

            // Expressive wing flapping
            if (leftWingPivot != null && rightWingPivot != null)
            {
                bool activeFlap = flapTimer > 0f || jumpTimer > 0f || crowdHype > 0.3f || celebrating;
                float flapSpeed = activeFlap ? (18f + crowdHype * 14f) : 5.5f;
                float flapAmp = shockTimer > 0f
                    ? 64f
                    : (activeFlap ? Mathf.Lerp(32f, 68f, Mathf.Clamp01(crowdHype + (flapTimer > 0f ? 0.55f : 0f))) : 8f);
                float liftBase = activeFlap ? 38f : 10f;
                float flapAngle = liftBase + Mathf.Sin(time * flapSpeed + phaseOffset) * flapAmp;

                leftWingPivot.localRotation = Quaternion.Euler(6f, 0f, -flapAngle);
                // If holding mini Roman flag, pump right wing upward enthusiastically
                float rightFlap = flagPivot != null ? Mathf.Max(48f, flapAngle + 28f) : flapAngle;
                rightWingPivot.localRotation = Quaternion.Euler(6f, 0f, rightFlap);
            }

            // Waving mini flag flutter
            if (flagPivot != null)
            {
                float flagWave = Mathf.Sin(time * (9f + crowdHype * 10f) + phaseOffset) * (16f + crowdHype * 18f);
                flagPivot.localRotation = Quaternion.Euler(14f, flagWave, -18f + flagWave * 0.35f);
            }

            // Tail wag
            if (tailPivot != null)
            {
                float tailWag = Mathf.Sin(time * (7f + crowdHype * 11f) + phaseOffset) * (10f + crowdHype * 14f);
                float tailPerk = (crowdHype > 0.3f || chatterTimer > 0f) ? 14f : 0f;
                tailPivot.localRotation = Quaternion.Euler(tailPerk, tailWag, 0f);
            }
        }
    }
}
