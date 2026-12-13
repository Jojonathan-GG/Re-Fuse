using NUnit.Framework;
using Restory;

public class ScrewHeadTests
{
    [Test]
    public void screw_head_geometry_is_clickable()
    {
        Assert.AreEqual(0.03f, ScrewHead.Radius, 0.001f);
        Assert.AreEqual(0.6f, ScrewHead.HoldSeconds, 0.001f);
        Assert.AreEqual(0.3f, ScrewHead.ElectricHoldSeconds, 0.001f);
    }
}
