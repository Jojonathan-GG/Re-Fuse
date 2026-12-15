using UnityEngine;

namespace Restory
{
    public static class PartDragResolver
    {
        public static bool IsNear(Vector3 point, Vector3 socket, float radius)
        {
            // Ignore height: parts are held slightly above the device while
            // dragging, so a pure 3D distance made sockets feel unreachable.
            float dx = point.x - socket.x;
            float dz = point.z - socket.z;
            return dx * dx + dz * dz <= radius * radius;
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
