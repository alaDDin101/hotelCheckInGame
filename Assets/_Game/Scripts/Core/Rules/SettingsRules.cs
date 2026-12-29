namespace CheckoutAtDawn.Core.Rules
{
    public static class SettingsRules
    {
        public const float UiScaleMin = 0.8f;
        public const float UiScaleMax = 1.5f;

        public static float ClampUiScale(float value)
        {
            if (value < UiScaleMin) return UiScaleMin;
            if (value > UiScaleMax) return UiScaleMax;
            return value;
        }

        public static float ClampVolume(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        public static float ClampSensitivity(float value)
        {
            if (value < 0.04f) return 0.04f;
            if (value > 0.4f) return 0.4f;
            return value;
        }
    }
}
