using NUnit.Framework;
using Restory;
using UnityEngine;

public class CameraPanTests
{
    [Test]
    public void camera_pan_is_bounded()
    {
        Vector3 right = CameraPan.OffsetFor(1f, 1f);
        Vector3 left = CameraPan.OffsetFor(-1f, -1f);
        Assert.Less(right.magnitude, 0.2f, "shop camera offset stays subtle");
        Assert.Less(Mathf.Abs(right.x - left.x), 0.2f);
        Assert.Greater(right.x, 0f, "mouse right moves camera right");
        Assert.Less(left.x, 0f, "mouse left moves camera left");

        Vector2 rot = CameraPan.RotationFor(1f, 0f);
        Assert.LessOrEqual(Mathf.Abs(rot.y), CameraPan.MaxYawDeg);
        Assert.Greater(rot.y, 0f, "mouse right yaws right");
    }
}
