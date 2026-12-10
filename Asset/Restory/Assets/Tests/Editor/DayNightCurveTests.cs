using NUnit.Framework;
using Restory;
using UnityEngine;

public class DayNightCurveTests
{
    [Test]
    public void day_night_curve_is_monotonic_between_key_hours()
    {
        Assert.AreEqual(0f, DayNightCurve.DayToDusk(12f), 0.001f);
        Assert.AreEqual(1f, DayNightCurve.DayToDusk(18f), 0.001f);
        Assert.AreEqual(0f, DayNightCurve.Night(12f), 0.001f);
        Assert.AreEqual(1f, DayNightCurve.Night(0f), 0.001f);
        Assert.AreEqual(1f, DayNightCurve.Night(23f), 0.001f);
        Assert.Greater(DayNightCurve.Brightness(12f), DayNightCurve.Brightness(0f));

        float b6 = DayNightCurve.Brightness(6f);
        float b7 = DayNightCurve.Brightness(7f);
        Assert.Less(Mathf.Abs(b7 - b6), 0.3f, "dawn brightening must be gradual");

        float d14 = DayNightCurve.DayToDusk(14f);
        float d16 = DayNightCurve.DayToDusk(16.5f);
        Assert.Greater(d16, d14);
        Assert.Less(d14, 1f);
        Assert.Less(d16, 1f);
    }
}
