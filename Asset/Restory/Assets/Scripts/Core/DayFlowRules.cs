namespace Restory
{
    public static class DayFlowRules
    {
        public static bool CanArrive(float hour)
        {
            return ArrivalSchedule.RateAtHour(hour) > 0f;
        }

        public static bool ShouldAutoOpen(float hour)
        {
            return hour >= 6f && hour < 21f;
        }

        public static bool ShouldAutoClose(float hour)
        {
            return hour >= 21f || hour < 6f;
        }
    }
}
