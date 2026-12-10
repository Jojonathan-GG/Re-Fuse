using UnityEngine;

namespace Restory
{
    public static class DayNightCurve
    {
        private static readonly float[] DuskHours = { 14f, 17f };
        private static readonly float[] DuskValues = { 0f, 1f };
        private static readonly float[] NightHours = { 0f, 4.5f, 7f, 18.5f, 21f, 24f };
        private static readonly float[] NightValues = { 1f, 1f, 0f, 0f, 1f, 1f };
        private static readonly float[] BrightHours = { 0f, 5f, 7.5f, 14f, 18f, 20f, 24f };
        private static readonly float[] BrightValues = { 0.4f, 0.45f, 1f, 1f, 0.85f, 0.7f, 0.4f };

        public static float DayToDusk(float hour) { return Evaluate(DuskHours, DuskValues, hour, false); }
        public static float Night(float hour) { return Evaluate(NightHours, NightValues, hour, false); }
        public static float Brightness(float hour) { return Evaluate(BrightHours, BrightValues, hour, true); }

        private static float Evaluate(float[] hours, float[] values, float hour, bool linear)
        {
            float h = ((hour % 24f) + 24f) % 24f;
            if (h <= hours[0]) return values[0];
            for (int i = 0; i + 1 < hours.Length; i++)
            {
                if (h > hours[i + 1]) continue;
                float span = hours[i + 1] - hours[i];
                float t = span <= 0f ? 0f : (h - hours[i]) / span;
                if (!linear) t = t * t * (3f - 2f * t);
                return Mathf.Lerp(values[i], values[i + 1], t);
            }
            return values[values.Length - 1];
        }
    }
}
