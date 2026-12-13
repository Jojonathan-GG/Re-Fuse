using System.IO;
using NUnit.Framework;
using UnityEngine;

public class WindowLayersTests
{
    [Test]
    public void window_uses_city_backdrop_and_pedestrians()
    {
        string path = Path.Combine(Application.dataPath, "Scripts/World/RoomView.cs");
        string source = File.ReadAllText(path);
        Assert.IsTrue(source.Contains("CityBackdrop"), "window must use the day/night backdrop shader");
        Assert.IsTrue(source.Contains("Pedestrian"), "window must have walking silhouette layers");
        Assert.IsTrue(source.Contains("SetCustomerPortrait"), "window must support a customer portrait");
    }
}
