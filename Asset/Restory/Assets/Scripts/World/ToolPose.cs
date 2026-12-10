using UnityEngine;

namespace Restory
{
    /// <summary>
    /// Base orientation of each hand tool above the bench. v2 FBX tools are
    /// modelled upright on Y, so only a small tilt is needed; the air duster's
    /// nozzle points the opposite way and is flipped 180 degrees.
    /// </summary>
    public static class ToolPose
    {
        public static Vector3 RotationFor(string tool)
        {
            switch (tool)
            {
                case "electric": return new Vector3(10f, 20f, 0f);
                case "brush": return new Vector3(18f, 15f, 0f);
                case "duster": return new Vector3(12f, 200f, 0f);
                default: return new Vector3(12f, 20f, 0f);
            }
        }
    }
}
