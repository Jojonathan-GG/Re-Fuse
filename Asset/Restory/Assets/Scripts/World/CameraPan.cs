using UnityEngine;

namespace Restory
{
    public static class CameraPan
    {
        public const float MaxYawDeg = 6f;
        public const float MaxPitchDeg = 1.2f;

        public static Vector3 OffsetFor(float nx, float ny)
        {
            return new Vector3(nx * 0.08f, ny * 0.03f, 0f);
        }

        public static Vector2 RotationFor(float nx, float ny)
        {
            return new Vector2(-ny * MaxPitchDeg, nx * MaxYawDeg);
        }
    }
}
