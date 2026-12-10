using System;
using UnityEngine;

namespace Restory
{
    /// <summary>
    /// Customer arrival rate as a function of game hour (0..24).
    /// Rate is customers per game hour; convert to per real second with
    /// rate * minutesPerRealSecond / 60.
    /// </summary>
    public static class ArrivalSchedule
    {
        private static readonly float[] Starts = { 0f, 6f, 9f, 12f, 14f, 18f, 21f };
        private static readonly float[] Rates = { 0f, 0.3f, 0.8f, 0.5f, 0.9f, 0.4f, 0.15f };

        public static float RateAtHour(float hour)
        {
            float h = ((hour % 24f) + 24f) % 24f;
            int band = 0;
            for (int i = 0; i < Starts.Length; i++)
                if (h >= Starts[i]) band = i;
            return Rates[band];
        }

        public static bool ShouldSpawn(float rate, float dt, System.Random rng)
        {
            if (rate <= 0f || dt <= 0f || rng == null) return false;
            float chance = rate * GameClock.MinutesPerRealSecond * dt / 60f;
            return rng.NextDouble() < chance;
        }
    }
}
