using NUnit.Framework;
using Restory;
using UnityEngine;

public class MatPaletteTests
{
    [Test]
    public void mat_palette_is_blue()
    {
        Color c = MatPalette.Blue;
        Assert.Greater(c.b, c.r * 2f, "blue channel must dominate");
        Assert.Greater(c.b, c.g, "mat should read as blue, not green");
        var tex = MatPalette.GridTexture();
        Assert.IsNotNull(tex);
        Assert.AreEqual(64, tex.width);
        Assert.AreEqual(64, tex.height);
    }
}
