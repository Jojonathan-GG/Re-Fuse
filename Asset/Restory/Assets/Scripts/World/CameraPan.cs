using UnityEngine;

namespace Restory
{
    public static class CameraPan
    {
        public const float MaxYawDeg = 2.5f;
        public const float MaxPitchDeg = 0.6f;

        public static Vector3 OffsetFor(float nx, float ny)
        {
            return new Vector3(nx * 0.035f, ny * 0.015f, 0f);
        }

        public static Vector2 RotationFor(float nx, float ny)
        {
            return new Vector2(-ny * MaxPitchDeg, nx * MaxYawDeg);
        }
    }
}
