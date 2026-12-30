using System;
using System.Globalization;
using CheckoutAtDawn.Core;

namespace CheckoutAtDawn.Core.Rules
{
    public static class NetRules
    {
        public static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static bool TryParseFloat(string text, out float value)
        {
            value = 0f;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }

            return IsFinite(value);
        }

        public static bool TryParseInt(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        public static bool TryParseUlong(string text, out ulong value)
        {
            return ulong.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        public static bool ClientMessageAllowed(bool receiverIsServer, ulong sender, ulong serverClientId, bool senderConnected)
        {
            return receiverIsServer && senderConnected && sender != serverClientId;
        }

        public static bool ServerMessageAllowed(ulong sender, ulong serverClientId)
        {
            return sender == serverClientId;
        }

        public const float StateMinInterval = 1f / 30f;
        public const float ActMinInterval = 0.05f;

        public static bool RateAllowed(float now, float lastAccepted)
        {
            return RateAllowed(now, lastAccepted, StateMinInterval);
        }

        public static bool RateAllowed(float now, float lastAccepted, float minInterval)
        {
            if (!IsFinite(now) || !IsFinite(minInterval) || minInterval < 0f)
            {
                return false;
            }

            return lastAccepted < 0f || now - lastAccepted + 0.0001f >= minInterval;
        }

        public static bool TryParseState(string payload, out float x, out float y, out float z, out float yaw, out float pitch, out bool hasLook)
        {
            x = 0f;
            y = 0f;
            z = 0f;
            yaw = 0f;
            pitch = 0f;
            hasLook = false;
            if (string.IsNullOrEmpty(payload))
            {
                return false;
            }

            var parts = payload.Split('|');
            if (parts.Length < 7)
            {
                return false;
            }

            if (!TryParseFloat(parts[0], out x) || !TryParseFloat(parts[1], out y) || !TryParseFloat(parts[2], out z))
            {
                return false;
            }

            if (parts.Length >= 9)
            {
                if (!TryParseFloat(parts[7], out yaw) || !TryParseFloat(parts[8], out pitch))
                {
                    return false;
                }

                hasLook = true;
            }

            return true;
        }

        public static bool PoseInRange(float x, float y, float z)
        {
            float minX;
            float maxX;
            float minY;
            float maxY;
            float minZ;
            float maxZ;
            HotelBounds(out minX, out maxX, out minY, out maxY, out minZ, out maxZ);
            return IsFinite(x) && IsFinite(y) && IsFinite(z)
                && x >= minX && x <= maxX
                && y >= minY && y <= maxY
                && z >= minZ && z <= maxZ;
        }

        public static bool MoveAllowed(bool hasLast, float lastX, float lastY, float lastZ, float x, float y, float z, float dt)
        {
            if (!PoseInRange(x, y, z))
            {
                return false;
            }

            if (!hasLast)
            {
                return true;
            }

            if (!IsFinite(dt) || dt < 0f)
            {
                return false;
            }

            var cfg = GameConfig.Current;
            var slack = cfg.player.capsuleRadius + cfg.hotel.wallThickness;
            var maxHorizontal = MaxHorizontalSpeed();
            var jumpSpeed = (float)Math.Sqrt(cfg.player.jumpHeight * -2f * cfg.player.gravity);
            var maxVertical = jumpSpeed + Math.Abs(cfg.player.gravity) * dt;
            var dx = x - lastX;
            var dy = y - lastY;
            var dz = z - lastZ;
            var horizontal = (float)Math.Sqrt(dx * dx + dz * dz);
            return horizontal <= maxHorizontal * dt + slack && Math.Abs(dy) <= maxVertical * dt + slack;
        }

        public static bool TryClampThrowSpeed(string text, out float speed)
        {
            speed = 0f;
            float parsed;
            if (!TryParseFloat(text, out parsed))
            {
                return false;
            }

            var player = GameConfig.Current.player;
            speed = parsed;
            if (speed < player.throwSpeedMin)
            {
                speed = player.throwSpeedMin;
            }
            else if (speed > player.throwSpeedMax)
            {
                speed = player.throwSpeedMax;
            }

            return true;
        }

        public static void HotelBounds(out float minX, out float maxX, out float minY, out float maxY, out float minZ, out float maxZ)
        {
            var hotel = GameConfig.Current.hotel;
            var player = GameConfig.Current.player;
            var margin = hotel.wallThickness;
            minX = hotel.stairMinX - margin;
            maxX = hotel.stairMaxX + margin;
            minZ = hotel.minZ - margin;
            maxZ = hotel.maxZ + margin;
            minY = -player.capsuleHeight;
            maxY = hotel.floorGap + hotel.wallHeight + player.jumpHeight + player.capsuleHeight;
        }

        static float MaxHorizontalSpeed()
        {
            var cfg = GameConfig.Current;
            var speed = cfg.speeds.walk;
            if (cfg.speeds.sprint > speed)
            {
                speed = cfg.speeds.sprint;
            }

            if (cfg.cards.energySprint > speed)
            {
                speed = cfg.cards.energySprint;
            }

            return speed;
        }
    }
}
