using System.IO;
using NUnit.Framework;
using UnityEngine;

public class WorkplaceOverlayTests
{
    [Test]
    public void room_overlays_fake_text_nodes()
    {
        string path = Path.Combine(Application.dataPath, "Scripts/World/RoomView.cs");
        string source = File.ReadAllText(path);
        Assert.IsTrue(source.Contains("\"Time\""), "baked clock text node must be disabled");
        Assert.IsTrue(source.Contains("\"Price\""), "baked price text node must be disabled");
        Assert.IsTrue(source.Contains("\"Shutter_Blind\""), "static double shutter must be disabled");
        Assert.IsTrue(source.Contains("TimeText"), "real clock must be displayed");
        Assert.IsTrue(source.Contains("Money"), "real money must be displayed");
        Assert.IsFalse(source.Contains("\"Counter_Ledge\""),
            "the baked counter ledge must stay visible");
        Assert.IsFalse(source.Contains("AddBox(\"Sill\""),
            "an overlay sill beam must not cut through the cash register");
    }
}
