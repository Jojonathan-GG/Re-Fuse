using NUnit.Framework;
using Restory;
using UnityEngine;

public class PartDragTests
{
    [Test]
    public void drop_on_matching_socket_installs_part()
    {
        var socket = new Vector3(0f, 0.8f, 0.2f);
        Assert.IsTrue(PartDragResolver.IsNear(socket, socket, 0.05f));
        Assert.IsTrue(PartDragResolver.IsNear(socket + Vector3.up * 0.3f, socket, 0.05f),
            "a part held above the socket must still count as near");
        Assert.IsFalse(PartDragResolver.IsNear(socket + Vector3.right * 0.2f, socket, 0.05f));
        Assert.IsTrue(PartDragResolver.CanInstall("battery", true));
        Assert.IsFalse(PartDragResolver.CanInstall("battery", false));
        Assert.IsTrue(PartDragResolver.CanInstall("ram0", true));
        Assert.IsTrue(PartDragResolver.CanInstall("cover", true));
    }

    [Test]
    public void parts_are_grabbed_with_tangan_only()
    {
        Assert.IsTrue(PartDragResolver.CanGrab("hand"));
        Assert.IsFalse(PartDragResolver.CanGrab("screwdriver"));
        Assert.IsFalse(PartDragResolver.CanGrab("electric"));
        Assert.IsFalse(PartDragResolver.CanGrab("duster"));
        Assert.IsFalse(PartDragResolver.CanGrab("brush"));
    }

    [Test]
    public void drag_uses_visual_center_even_when_root_is_offset()
    {
        var root = new Vector3(0f, 0.8f, 0f);
        var center = new Vector3(0.04f, 0.79f, 0.12f);
        var target = new Vector3(-0.2f, 0.82f, 0.3f);
        Vector3 newRoot = PartDragResolver.RootForCenter(target, root, center);
        Vector3 newCenter = newRoot + (center - root);
        Assert.AreEqual(target.x, newCenter.x, 0.0001f);
        Assert.AreEqual(target.y, newCenter.y, 0.0001f);
        Assert.AreEqual(target.z, newCenter.z, 0.0001f);
    }

    [Test]
    public void magnet_catches_parts_near_their_home_socket()
    {
        var socket = new Vector3(0f, 0.8f, 0.2f);
        Assert.GreaterOrEqual(PartDragResolver.MagnetRadius, 0.20f);
        Assert.IsTrue(PartDragResolver.WithinMagnet(socket + new Vector3(0.16f, 0.3f, 0.08f), socket),
            "battery/RAM held close to the home socket must be caught by the magnet");
        Assert.IsFalse(PartDragResolver.WithinMagnet(socket + new Vector3(0.35f, 0f, 0f), socket));
    }
}
