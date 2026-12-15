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
}
