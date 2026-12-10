namespace Restory
{
    public static class BenchInputGuard
    {
        private static string owner;

        /// <summary>
        /// Escape should not pull the player out of a bench session while the
        /// camera is still moving in or while the success/payment routine owns
        /// the exit.
        /// </summary>
        public static bool CanLeave(float inputLockRemaining, bool completionPending)
        {
            return inputLockRemaining <= 0f && !completionPending;
        }

        /// <summary>Only one interaction controller may own a mouse drag at a time.</summary>
        public static bool TryClaim(string who)
        {
            if (owner != null && owner != who) return false;
            owner = who;
            return true;
        }

        public static void Release(string who)
        {
            if (owner == who) owner = null;
        }

        public static bool IsFreeOr(string who)
        {
            return owner == null || owner == who;
        }
    }
}
