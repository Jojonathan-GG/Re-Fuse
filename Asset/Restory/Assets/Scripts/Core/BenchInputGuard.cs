namespace Restory
{
    public static class BenchInputGuard
    {
        /// <summary>
        /// Escape should not pull the player out of a bench session while the
        /// camera is still moving in or while the success/payment routine owns
        /// the exit.
        /// </summary>
        public static bool CanLeave(float inputLockRemaining, bool completionPending)
        {
            return inputLockRemaining <= 0f && !completionPending;
        }
    }
}
