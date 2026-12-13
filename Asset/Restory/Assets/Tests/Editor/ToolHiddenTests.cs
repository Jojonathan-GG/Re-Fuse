using System.IO;
using NUnit.Framework;
using Restory;
using UnityEngine;

public class ToolHiddenTests
{
    [Test]
    public void bench_tool_view_starts_hidden()
    {
        string path = Path.Combine(Application.dataPath, "Scripts/World/BenchToolView.cs");
        string source = File.ReadAllText(path);
        Assert.IsTrue(source.Contains("ShowToolModels = false"), "3D tool models must be disabled");
        Assert.IsFalse(BenchToolView.ShowToolModels);
    }
}
