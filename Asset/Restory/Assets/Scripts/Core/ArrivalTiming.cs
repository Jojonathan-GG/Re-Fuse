using System;

namespace Restory
{
    public static class ArrivalTiming
    {
        public static float NextEndlessDelay(Random rng)
        {
            return 12f + (float)rng.NextDouble() * 10f;
        }

        public static float NextJobDelay(Random rng)
        {
            return 6f + (float)rng.NextDouble() * 4f;
        }
    }
}
