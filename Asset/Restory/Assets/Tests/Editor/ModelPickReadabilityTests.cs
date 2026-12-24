using System.IO;
using NUnit.Framework;
using UnityEngine;

public class ModelPickReadabilityTests
{
    [Test]
    public void Device_model_meshes_are_readable_for_accurate_part_picking()
    {
        foreach (var model in new[] { "Laptop", "DustyLaptop", "PC", "DustyPC" })
        {
            string path = Path.Combine(Application.dataPath, "Resources", "Models", model + ".fbx.meta");
            Assert.IsTrue(File.Exists(path), "missing model meta: " + path);
            string meta = File.ReadAllText(path);
            StringAssert.Contains("isReadable: 1", meta,
                model + " meshes must be readable so runtime triangle picking can open the casing");
        }
    }
}
