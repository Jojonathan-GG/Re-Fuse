using System.IO;
using NUnit.Framework;
using UnityEngine;

public class WorkshopAssetsTests
{
    [Test]
    public void workshop_does_not_load_v2_assets()
    {
        string path = Path.Combine(Application.dataPath, "Scripts/World/RoomView.cs");
        string source = File.ReadAllText(path);
        Assert.IsFalse(source.Contains("ModelsV2/"),
            "Workshop must use the original Models/WorkPlace assets, not v2 props");
    }
}
