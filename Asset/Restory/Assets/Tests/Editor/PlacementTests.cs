using NUnit.Framework;
using Restory;
using UnityEngine;

public class PlacementTests
{
    [Test]
    public void placement_roundtrip()
    {
        var job = new RepairJob();
        Assert.IsFalse(job.HasPlacement);
        var pos = new Vector3(0.2f, 0.758f, 0.3f);
        var rot = Quaternion.Euler(0f, 45f, 0f);

        JobPlacement.StoreDevice(job, pos, rot);
        Assert.IsTrue(job.HasPlacement);
        var t = new GameObject("device").transform;
        Assert.IsTrue(JobPlacement.ApplyDevice(job, t));
        Assert.AreEqual(pos, t.position);
        Assert.AreEqual(rot, t.rotation);

        var partPos = new Vector3(-0.2f, 0.78f, 0.1f);
        JobPlacement.StorePart(job, "screw_0", partPos, rot);
        var part = new GameObject("part").transform;
        Assert.IsTrue(JobPlacement.ApplyPart(job, "screw_0", part));
        Assert.AreEqual(partPos, part.position);
        Assert.IsFalse(JobPlacement.ApplyPart(job, "missing", part));
    }
}
