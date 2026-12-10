using UnityEngine;

namespace Restory
{
    public static class PartDragResolver
    {
        public static bool IsNear(Vector3 point, Vector3 socket, float radius)
        {
            return Vector3.Distance(point, socket) <= radius;
        }

        public static bool IsKnownPart(string partId)
        {
            return partId == "battery" || partId.StartsWith("ram") || partId == "cover";
        }

        public static bool CanInstall(string partId, bool nearSocket)
        {
            return nearSocket && IsKnownPart(partId);
        }
    }
}
