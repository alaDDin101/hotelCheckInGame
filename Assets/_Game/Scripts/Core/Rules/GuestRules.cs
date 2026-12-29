using System;

namespace CheckoutAtDawn.Core.Rules
{
    public static class GuestRules
    {
        public static bool FlashlightHits(
            float originX,
            float originY,
            float originZ,
            float forwardX,
            float forwardY,
            float forwardZ,
            float targetX,
            float targetY,
            float targetZ,
            float range,
            float coneDegrees,
            bool flashlightLit,
            bool lineOfSight)
        {
            if (!flashlightLit || !lineOfSight)
            {
                return false;
            }

            var dx = targetX - originX;
            var dy = targetY - originY;
            var dz = targetZ - originZ;
            var distance = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (distance > range || distance <= 0.0001f)
            {
                return false;
            }

            var forwardLength = (float)Math.Sqrt(forwardX * forwardX + forwardY * forwardY + forwardZ * forwardZ);
            if (forwardLength <= 0.0001f)
            {
                return false;
            }

            var dot = (forwardX * dx + forwardY * dy + forwardZ * dz) / (forwardLength * distance);
            if (dot > 1f)
            {
                dot = 1f;
            }
            else if (dot < -1f)
            {
                dot = -1f;
            }

            var angle = (float)(Math.Acos(dot) * (180.0 / Math.PI));
            return angle <= coneDegrees * 0.5f;
        }

        public static float AngerOverTime(float perSecond, float dt)
        {
            if (perSecond <= 0f || dt <= 0f)
            {
                return 0f;
            }

            return perSecond * dt;
        }

        public static bool WerewolfSeesSprint(float distance, float range, bool sprinting, bool lineOfSight)
        {
            return sprinting && lineOfSight && distance <= range;
        }

        public static bool GhostCanBeTouched(float immunityRemaining)
        {
            return immunityRemaining <= 0f;
        }

        public static float GhostTouchAnger(float perTouch, float immunityRemaining)
        {
            return GhostCanBeTouched(immunityRemaining) ? perTouch : 0f;
        }
    }
}
