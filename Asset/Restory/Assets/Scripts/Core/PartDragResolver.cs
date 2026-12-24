using UnityEngine;

namespace Restory
{
    public static class PartDragResolver
    {
        public const float MagnetRadius = 0.18f;

        /// <summary>Parts are physically handled with the bare hand only.</summary>
        public static bool CanGrab(string tool)
        {
            return tool == ToolRules.Hand;
        }

        /// <summary>
        /// Positions a part's root so that its visible mesh center lands on the
        /// target. Source parts have their pivot away from the mesh bounds.
        /// </summary>
        public static Vector3 RootForCenter(Vector3 targetCenter, Vector3 currentRoot, Vector3 currentCenter)
        {
            return currentRoot + (targetCenter - currentCenter);
        }

        public static bool WithinMagnet(Vector3 center, Vector3 socketCenter)
        {
            return IsNear(center, socketCenter, MagnetRadius);
        }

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
            if (string.IsNullOrEmpty(partId)) return false;
            return partId == "battery" || partId.StartsWith("ram") ||
                   partId == "cover" || partId.StartsWith("comp_");
        }

        public static bool IsGenericComponent(string partId)
        {
            return !string.IsNullOrEmpty(partId) && partId.StartsWith("comp_");
        }

        public static bool CanInstall(string partId, bool nearSocket)
        {
            return nearSocket && IsKnownPart(partId);
        }
    }
}
