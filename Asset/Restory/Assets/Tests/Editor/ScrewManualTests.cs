using NUnit.Framework;
using Restory;
using UnityEngine;

public class ScrewManualTests
{
    [Test]
    public void manual_install_requires_one_drag_per_screw()
    {
        var tray = new Vector3(0.5f, 0.8f, 0.2f);
        Vector3 a = ScrewPlacements.TraySlot(0, tray);
        Vector3 b = ScrewPlacements.TraySlot(1, tray);
        Assert.AreNotEqual(a, b, "each screw has its own tray slot");

        var m = RepairModel.Laptop("battery_dead");
        m.RemoveOneScrew();
        m.RemoveOneScrew();
        Assert.IsTrue(ScrewPlacements.IsInTray(m, 0));
        Assert.IsTrue(ScrewPlacements.IsInTray(m, 1));
        Assert.IsFalse(ScrewPlacements.IsInTray(m, 2));

        m.InstallScrew();
        m.InstallScrew();
        Assert.IsFalse(ScrewPlacements.IsInTray(m, 0));
        Assert.IsFalse(ScrewPlacements.IsInTray(m, 1));

        Assert.IsFalse(ScrewPlacements.CanInstall(m, 0), "the same screw cannot be installed twice");
        Assert.IsFalse(ScrewPlacements.CanInstall(m, 1), "the same screw cannot be installed twice");
        Assert.IsTrue(ScrewPlacements.CanInstall(m, 2), "installs continue in order");
        Assert.IsFalse(ScrewPlacements.CanRemove(m, 0));
        Assert.IsTrue(ScrewPlacements.CanRemove(m, 2), "only the next screw may be removed");
    }

    [Test]
    public void screws_require_a_screwdriver_tool()
    {
        Assert.IsTrue(ScrewPlacements.HasDriver("screwdriver"));
        Assert.IsTrue(ScrewPlacements.HasDriver("electric"));
        Assert.IsFalse(ScrewPlacements.HasDriver("hand"));
        Assert.IsFalse(ScrewPlacements.HasDriver("duster"));
        Assert.IsFalse(ScrewPlacements.HasDriver("brush"));
    }
}
