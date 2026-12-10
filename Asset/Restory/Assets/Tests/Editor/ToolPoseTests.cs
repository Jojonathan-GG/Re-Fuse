using NUnit.Framework;
using Restory;
using UnityEngine;

public class ToolPoseTests
{
    [Test]
    public void tool_pose_is_upright_and_duster_flipped()
    {
        Vector3 screwdriver = ToolPose.RotationFor("screwdriver");
        Vector3 duster = ToolPose.RotationFor("duster");

        Assert.Less(Mathf.Abs(screwdriver.x), 20f, "screwdriver should be near upright");
        Assert.Less(Mathf.Abs(duster.x), 20f, "duster should be near upright");
        Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(screwdriver.y, duster.y)), 1f,
            "duster can must face the opposite way");
    }
}
