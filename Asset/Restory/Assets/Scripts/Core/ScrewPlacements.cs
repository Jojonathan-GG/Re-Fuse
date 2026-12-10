using UnityEngine;

namespace Restory
{
    public static class ScrewPlacements
    {
        public static Vector3 TraySlot(int index, Vector3 trayPoint)
        {
            return trayPoint + new Vector3(
                ((index % 4) - 1.5f) * 0.017f,
                0f,
                ((index / 4) - 0.5f) * 0.018f);
        }

        /// <summary>True when the screw has been removed and not yet installed.</summary>
        public static bool IsInTray(RepairModel model, int index)
        {
            return model != null && index >= model.ScrewsInstalled && index < model.ScrewsRemoved;
        }

        /// <summary>Screws must be removed and installed one by one in order.</summary>
        public static bool CanRemove(RepairModel model, int index)
        {
            return model != null && index == model.ScrewsRemoved;
        }

        public static bool CanInstall(RepairModel model, int index)
        {
            return model != null && index == model.ScrewsInstalled;
        }
    }
}
