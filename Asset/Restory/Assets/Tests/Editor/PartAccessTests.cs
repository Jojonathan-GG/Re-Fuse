using System.Collections.Generic;
using NUnit.Framework;
using Restory;
using UnityEngine;

public class PartAccessTests
{
    private static readonly Rect Mat = new Rect(-0.625f, -0.13f, 1.25f, 0.62f);

    [Test]
    public void magnet_only_engages_over_the_device_not_on_the_free_mat()
    {
        var device = new Bounds(new Vector3(0f, 0.78f, 0.18f), new Vector3(0.30f, 0.06f, 0.30f));
        var socket = new Vector3(-0.10f, 0.76f, 0.18f);
        Assert.IsTrue(PartDragResolver.CanMagnet(new Vector3(-0.10f, 0.85f, 0.18f), device, socket),
            "a part held above the device socket should still magnet in");
        Assert.IsFalse(PartDragResolver.CanMagnet(new Vector3(-0.28f, 0.78f, 0.18f), device, socket),
            "a part resting on the free mat near the device must never be pulled by the magnet");
        Assert.IsFalse(PartDragResolver.CanMagnet(new Vector3(-0.55f, 0.78f, 0.18f), device, socket));
    }

    [Test]
    public void parts_can_be_placed_on_or_outside_the_mat_but_not_on_obstacles_or_off_the_desk()
    {
        var desk = PartDragResolver.DeskRect;
        var free = new Bounds(new Vector3(-0.40f, 0.78f, 0.18f), new Vector3(0.18f, 0.02f, 0.20f));
        var obstacle = new Bounds(new Vector3(0.05f, 0.78f, 0.18f), new Vector3(0.30f, 0.06f, 0.30f));
        var obstacles = new List<Bounds> { obstacle };

        Assert.IsTrue(PartDragResolver.CanPlaceLoose(desk, free, obstacles),
            "open space on the mat must accept a loose part");
        Assert.IsTrue(PartDragResolver.CanPlaceLoose(
            desk, new Bounds(new Vector3(0.90f, 0.78f, 0.18f), new Vector3(0.18f, 0.02f, 0.20f)), obstacles),
            "loose parts may also rest on the desk outside the mat");
        Assert.IsTrue(PartDragResolver.CanPlaceLoose(
            desk, new Bounds(new Vector3(0.60f, 0.78f, 0.18f), new Vector3(0.18f, 0.02f, 0.2f)), obstacles),
            "a part sitting across the mat edge is allowed");
        Assert.IsFalse(PartDragResolver.CanPlaceLoose(desk, obstacle, obstacles),
            "a spot occupied by the device or another item must be rejected");
        Assert.IsFalse(PartDragResolver.CanPlaceLoose(
            desk, new Bounds(new Vector3(1.60f, 0.78f, 0.18f), new Vector3(0.18f, 0.02f, 0.2f)), obstacles),
            "parts cannot be dropped past the edge of the desk");

        Assert.AreEqual(0.758f, PartDragResolver.SupportFloor(Mat, new Vector3(-0.40f, 0f, 0.18f), 0.758f), 0.0001f);
        Assert.AreEqual(PartDragResolver.DeskTopY, PartDragResolver.SupportFloor(Mat, new Vector3(0.90f, 0f, 0.18f), 0.758f), 0.0001f);
    }

    [Test]
    public void laptop_top_and_bottom_parts_only_select_from_their_exposed_side()
    {
        Vector3 top = Vector3.up;
        Vector3 fromTop = Vector3.up;
        Vector3 fromBottom = Vector3.down;

        Assert.IsTrue(PartDragResolver.IsLaptopTopPart("comp_Keyboard"));
        Assert.IsTrue(PartDragResolver.IsLaptopTopPart("comp_Display_Lid"));
        Assert.IsTrue(PartDragResolver.IsLaptopTopPart("comp_Trackpad"));
        Assert.IsFalse(PartDragResolver.IsLaptopTopPart("comp_Motherboard"));
        Assert.IsFalse(PartDragResolver.IsLaptopTopPart("battery"));
        Assert.IsFalse(PartDragResolver.IsLaptopTopPart("cover"));

        Assert.IsTrue(PartDragResolver.FacesCamera(false, "comp_Keyboard", top, fromTop));
        Assert.IsFalse(PartDragResolver.FacesCamera(false, "comp_Keyboard", top, fromBottom),
            "keyboard must not be selectable while the laptop bottom faces the camera");
        Assert.IsTrue(PartDragResolver.FacesCamera(false, "comp_Display_Lid", top, fromTop));
        Assert.IsFalse(PartDragResolver.FacesCamera(false, "comp_Display_Lid", top, fromBottom));

        Assert.IsTrue(PartDragResolver.FacesCamera(false, "comp_Motherboard", top, fromBottom));
        Assert.IsFalse(PartDragResolver.FacesCamera(false, "comp_Motherboard", top, fromTop),
            "internals must not be selectable through the laptop body");
        Assert.IsTrue(PartDragResolver.FacesCamera(false, "battery", top, fromBottom));
        Assert.IsFalse(PartDragResolver.FacesCamera(false, "battery", top, fromTop));

        // PC internals live on the open side, which is the model's positive normal.
        Assert.IsTrue(PartDragResolver.FacesCamera(true, "comp_GPU", top, fromTop));
        Assert.IsFalse(PartDragResolver.FacesCamera(true, "comp_GPU", top, fromBottom));
    }

    [Test]
    public void laptop_motherboard_is_last_after_every_upper_part_is_removed()
    {
        var ids = new List<string>
        {
            "cover", "battery", "ram0", "ram1",
            "comp_Keyboard", "comp_Display_Lid", "comp_Speaker_L", "comp_Motherboard"
        };
        var detached = new List<bool> { true, false, false, false, false, false, false, false };

        Assert.IsTrue(PartDragResolver.CanInstallByLayer(false, "comp_Motherboard", ids, detached),
            "a loose motherboard is the deepest layer and can always be seated first");
        Assert.IsFalse(PartDragResolver.CanRemoveByLayer(false, "comp_Motherboard", ids, detached),
            "motherboard cannot be removed while upper parts are still installed");
        Assert.IsTrue(PartDragResolver.CanRemoveByLayer(false, "comp_Speaker_L", ids, detached),
            "any top-layer part may start the teardown");

        // Remove the remaining upper parts one by one, any order.
        for (int i = 0; i < ids.Count - 1; i++) detached[i] = true;
        Assert.IsTrue(PartDragResolver.CanRemoveByLayer(false, "comp_Motherboard", ids, detached),
            "motherboard unlocks after every part above it is removed");

        // Re-installing follows the reverse (bottom-up) order.
        detached[7] = true;
        Assert.IsFalse(PartDragResolver.CanInstallByLayer(false, "comp_Speaker_L", ids, detached),
            "upper parts cannot be reinstalled before the motherboard is seated");
        detached[7] = false;
        Assert.IsTrue(PartDragResolver.CanInstallByLayer(false, "comp_Speaker_L", ids, detached));
    }

    [Test]
    public void pc_teardown_runs_from_accessories_to_cpu_to_motherboard()
    {
        var ids = new List<string>
        {
            "cover", "ram0", "comp_GPU", "comp_CPU_Cooler", "comp_CPU", "comp_Motherboard"
        };
        var detached = new List<bool> { true, false, false, false, false, false };

        Assert.IsTrue(PartDragResolver.CanRemoveByLayer(true, "comp_GPU", ids, detached));
        Assert.IsFalse(PartDragResolver.CanRemoveByLayer(true, "comp_CPU", ids, detached),
            "CPU is under the upper accessories layer");
        Assert.IsFalse(PartDragResolver.CanRemoveByLayer(true, "comp_Motherboard", ids, detached));

        detached[1] = true;
        detached[2] = true;
        detached[3] = true;
        Assert.IsTrue(PartDragResolver.CanRemoveByLayer(true, "comp_CPU", ids, detached));
        Assert.IsFalse(PartDragResolver.CanRemoveByLayer(true, "comp_Motherboard", ids, detached),
            "motherboard still waits for the CPU");

        detached[4] = true;
        Assert.IsTrue(PartDragResolver.CanRemoveByLayer(true, "comp_Motherboard", ids, detached));
        detached[5] = true;
        Assert.IsFalse(PartDragResolver.CanInstallByLayer(true, "comp_CPU", ids, detached),
            "CPU must wait for the motherboard to be installed first");
        detached[5] = false;
        Assert.IsTrue(PartDragResolver.CanInstallByLayer(true, "comp_CPU", ids, detached));
    }
}
