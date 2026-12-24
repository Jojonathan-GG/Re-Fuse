using System.Collections.Generic;
using UnityEngine;

namespace Restory
{
    public static class PartDragResolver
    {
        public const float MagnetRadius = 0.18f;
        public const float SideFacingThreshold = 0.15f;
        public const float DeskTopY = 0.75f;

        /// <summary>Desk top area in world XZ where loose parts may rest.</summary>
        public static readonly Rect DeskRect = new Rect(-1.50f, -0.50f, 3.00f, 1.00f);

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

        /// <summary>
        /// Magnet assist only applies while the dragged part is over the device
        /// itself. Free mat space never pulls parts towards the device or tray.
        /// </summary>
        public static bool CanMagnet(Vector3 point, Bounds deviceBounds, Vector3 socketCenter)
        {
            return ContainsXZ(deviceBounds, point) && WithinMagnet(point, socketCenter);
        }

        public static bool ContainsXZ(Bounds bounds, Vector3 point)
        {
            return point.x >= bounds.min.x && point.x <= bounds.max.x &&
                   point.z >= bounds.min.z && point.z <= bounds.max.z;
        }

        /// <summary>
        /// Loose parts may be dropped anywhere on the desk (mat or off-mat),
        /// provided their whole footprint stays on the desk and no device, tray
        /// or loose item overlaps.
        /// </summary>
        public static bool CanPlaceLoose(Rect desk, Bounds footprint, IList<Bounds> obstacles)
        {
            const float eps = 0.001f;
            if (footprint.min.x < desk.xMin - eps || footprint.max.x > desk.xMax + eps) return false;
            if (footprint.min.z < desk.yMin - eps || footprint.max.z > desk.yMax + eps) return false;
            if (obstacles == null) return true;
            for (int i = 0; i < obstacles.Count; i++)
            {
                var o = obstacles[i];
                if (o.size.sqrMagnitude < 1e-10f) continue;
                if (footprint.max.x > o.min.x + eps && footprint.min.x < o.max.x - eps &&
                    footprint.max.z > o.min.z + eps && footprint.min.z < o.max.z - eps)
                    return false;
            }
            return true;
        }

        public static bool InsideXZ(Rect rect, Vector3 point)
        {
            return point.x >= rect.xMin && point.x <= rect.xMax &&
                   point.z >= rect.yMin && point.z <= rect.yMax;
        }

        /// <summary>The mat is slightly taller than the bare desk top.</summary>
        public static float SupportFloor(Rect mat, Vector3 point, float matTopY)
        {
            return InsideXZ(mat, point) ? matTopY : DeskTopY;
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

        public static bool IsLaptopTopPart(string partId)
        {
            switch (partId)
            {
                case "comp_Keyboard":
                case "comp_Display_Lid":
                case "comp_Trackpad":
                case "comp_Hinge_L":
                case "comp_Hinge_R":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Laptop top-side parts need the top facing the camera; keyboard and
        /// screen are never selectable through the bottom. PC parts all belong
        /// to the open side panel.
        /// </summary>
        public static bool FacesCamera(bool isPc, string partId, Vector3 sideNormal, Vector3 dirToCamera)
        {
            if (sideNormal.sqrMagnitude < 1e-8f || dirToCamera.sqrMagnitude < 1e-8f) return true;
            float dot = Vector3.Dot(sideNormal.normalized, dirToCamera.normalized);
            if (isPc) return dot > SideFacingThreshold;
            if (IsLaptopTopPart(partId)) return dot > SideFacingThreshold;
            return dot < -SideFacingThreshold;
        }

        /// <summary>
        /// Teardown layers: lower numbers are outermost/on top and must be
        /// removed before deeper layers. Tier 1 may be opened in any order;
        /// the motherboard is always the final layer.
        /// </summary>
        public static int Layer(bool isPc, string partId)
        {
            if (partId == "cover") return 0;
            if (isPc)
            {
                if (partId == "comp_Motherboard") return 3;
                if (partId == "comp_CPU") return 2;
                return 1;
            }
            if (partId == "comp_Motherboard") return 2;
            return 1;
        }

        public static bool CanRemoveByLayer(bool isPc, string partId, IList<string> ids, IList<bool> detached)
        {
            int tier = Layer(isPc, partId);
            if (tier <= 1 || ids == null || detached == null) return true;
            for (int i = 0; i < ids.Count && i < detached.Count; i++)
            {
                if (ids[i] == partId) continue;
                if (Layer(isPc, ids[i]) < tier && !detached[i]) return false;
            }
            return true;
        }

        /// <summary>Installation is the reverse of teardown: deeper parts first.</summary>
        public static bool CanInstallByLayer(bool isPc, string partId, IList<string> ids, IList<bool> detached)
        {
            if (partId == "cover") return true;
            int tier = Layer(isPc, partId);
            if (ids == null || detached == null) return true;
            for (int i = 0; i < ids.Count && i < detached.Count; i++)
            {
                if (ids[i] == partId) continue;
                if (Layer(isPc, ids[i]) > tier && detached[i]) return false;
            }
            return true;
        }

        public static bool CanInstall(string partId, bool nearSocket)
        {
            return nearSocket && IsKnownPart(partId);
        }
    }
}
