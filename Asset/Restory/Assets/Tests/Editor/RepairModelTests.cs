using NUnit.Framework;
using Restory;

public class RepairModelTests
{
    private static void RemoveAllScrews(RepairModel m)
    {
        for (int i = 0; i < m.ScrewTotal; i++) m.WorkScrew(10f, 1f);
    }

    private static void SolveLaptop(RepairModel m)
    {
        RemoveAllScrews(m);
        m.OpenCover();
        m.RemoveBattery();
        m.InstallBattery();
        m.CloseCover();
        for (int i = 0; i < m.ScrewTotal; i++) m.InstallScrew();
    }

    [Test]
    public void Laptop_ScrewsBeforeCover()
    {
        var m = RepairModel.Laptop("battery_dead");
        Assert.IsFalse(m.CanOpenCover());
        RemoveAllScrews(m);
        Assert.IsTrue(m.CanOpenCover());
        m.OpenCover();
        Assert.IsTrue(m.CoverOpen);
        Assert.IsTrue(m.CoverOpenedOnce);
    }

    [Test]
    public void Laptop_PowerTestFailsWithoutBattery()
    {
        var m = RepairModel.Laptop("battery_dead");
        RemoveAllScrews(m);
        m.OpenCover();
        m.CloseCover();
        for (int i = 0; i < m.ScrewTotal; i++) m.InstallScrew();

        string why;
        Assert.IsFalse(m.PowerTest(out why));
        StringAssert.Contains("Baterai", why);
    }

    [Test]
    public void Laptop_PowerTestPassesWhenFixed()
    {
        var m = RepairModel.Laptop("battery_dead");
        SolveLaptop(m);
        string why;
        Assert.IsTrue(m.PowerTest(out why), why);
        Assert.IsTrue(m.IsFixed());
    }

    [Test]
    public void PC_NeedsDustAndRamBeforeTest()
    {
        var m = RepairModel.PC();
        m.WorkScrew(10f, 1f);
        m.WorkScrew(10f, 1f);
        m.OpenCover();
        m.Spray(0.5f);

        string why;
        Assert.IsFalse(m.PowerTest(out why));
    }

    [Test]
    public void PC_PowerTestPassesAfterDustAndRam()
    {
        var m = RepairModel.PC();
        m.WorkScrew(10f, 1f);
        m.WorkScrew(10f, 1f);
        m.OpenCover();
        m.Spray(2f);
        m.Brush(2f);
        m.ReseatRam();
        m.ReseatRam();
        m.CloseCover();
        m.InstallScrew();
        m.InstallScrew();

        string why;
        Assert.IsTrue(m.PowerTest(out why), why);
    }
}
