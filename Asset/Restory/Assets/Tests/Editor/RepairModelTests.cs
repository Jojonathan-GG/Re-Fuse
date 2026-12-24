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
    public void Laptop_DayOneBatteryJobOnlyNeedsBattery()
    {
        var m = RepairModel.Laptop("battery_dead");
        Assert.IsTrue(m.NeedsBatteryReplacement);
        Assert.IsFalse(m.NeedsRamService);
        Assert.IsFalse(m.NeedsCleaning);
        RemoveAllScrews(m);
        m.OpenCover();
        Assert.IsFalse(m.CanRemoveRam(0), "battery-only job must not require RAM work");
        Assert.IsTrue(m.CanRemoveBattery());
    }

    [Test]
    public void Laptop_RamJob_ReplacesBothModules()
    {
        var m = RepairModel.Laptop("ram_dead");
        Assert.IsTrue(m.NeedsRamService);
        Assert.IsTrue(m.RamRemovalRequired);
        Assert.AreEqual(2, m.RamNeeded);
        Assert.IsFalse(m.NeedsBatteryReplacement);
        Assert.IsFalse(m.NeedsCleaning);

        RemoveAllScrews(m);
        m.OpenCover();
        Assert.IsFalse(m.CanRemoveBattery(), "RAM service does not need the battery removed");
        Assert.IsFalse(m.CanInstallRam(0), "old RAM must be removed before installing the replacement");
        Assert.IsTrue(m.CanRemoveRam(0));
        Assert.IsTrue(m.CanRemoveRam(1));
        Assert.IsTrue(m.RemoveRam(0));
        Assert.IsTrue(m.RemoveRam(1));
        Assert.AreEqual(2, m.RamRemoved);
        Assert.IsFalse(m.CanInstallRam(2), "only two RAM slots exist");
        Assert.IsTrue(m.CanInstallRam(0));
        Assert.IsTrue(m.InstallRam(0));
        Assert.IsTrue(m.InstallRam(1));
        Assert.IsTrue(m.RamReseated);

        m.CloseCover();
        for (int i = 0; i < m.ScrewTotal; i++) m.InstallScrew();
        string why;
        Assert.IsTrue(m.PowerTest(out why), why);
    }

    [Test]
    public void Laptop_BatteryCanBeRemovedAgainAfterInstalling()
    {
        var m = RepairModel.Laptop("battery_dead");
        RemoveAllScrews(m);
        m.OpenCover();
        Assert.IsTrue(m.CanRemoveBattery());
        m.RemoveBattery();
        Assert.IsTrue(m.CanInstallBattery());
        m.InstallBattery();
        Assert.IsTrue(m.CanRemoveBattery(), "installed battery stays removable for tinkering");
        m.RemoveBattery();
        Assert.IsFalse(m.BatteryInstalled);
        m.InstallBattery();
        Assert.IsTrue(m.BatteryInstalled);
    }

    [Test]
    public void Laptop_RamCanBeRemovedAgainAfterInstalling()
    {
        var m = RepairModel.Laptop("ram_dead");
        RemoveAllScrews(m);
        m.OpenCover();
        m.RemoveRam(0);
        m.RemoveRam(1);
        m.InstallRam(0);
        m.InstallRam(1);
        Assert.IsTrue(m.RamReseated);
        Assert.IsTrue(m.CanRemoveRam(0), "installed RAM stays removable for tinkering");
        Assert.IsTrue(m.RemoveRam(0));
        Assert.IsFalse(m.RamReseated);
        Assert.AreEqual(1, m.RamSeated);
        Assert.IsTrue(m.CanInstallRam(0));
        Assert.IsTrue(m.InstallRam(0));
        Assert.IsTrue(m.RamReseated);
    }

    [Test]
    public void Laptop_CleaningJob_NeedsDustCleanedBeforePowerTest()
    {
        var m = RepairModel.Laptop("dust_clog");
        Assert.IsTrue(m.NeedsCleaning);
        Assert.IsFalse(m.NeedsRamService);
        Assert.IsFalse(m.NeedsBatteryReplacement);
        Assert.Greater(m.Dirt, 0.05f);

        RemoveAllScrews(m);
        m.OpenCover();
        m.CloseCover();
        for (int i = 0; i < m.ScrewTotal; i++) m.InstallScrew();

        string why;
        Assert.IsFalse(m.PowerTest(out why));
        StringAssert.Contains("Debu", why);

        RemoveAllScrews(m);
        m.OpenCover();
        m.Spray(4f);
        Assert.IsFalse(m.CanClean());
        m.Brush(4f);
        m.CloseCover();
        for (int i = 0; i < m.ScrewTotal; i++) m.InstallScrew();
        Assert.IsTrue(m.PowerTest(out why), why);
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
