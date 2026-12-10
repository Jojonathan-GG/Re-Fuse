using System;
using NUnit.Framework;
using Restory;

public class ArrivalScheduleTests
{
    [Test]
    public void arrival_rate_bands()
    {
        Assert.AreEqual(0f, ArrivalSchedule.RateAtHour(3f), 0.001f);
        Assert.AreEqual(0.8f, ArrivalSchedule.RateAtHour(10f), 0.001f);
        Assert.AreEqual(0.5f, ArrivalSchedule.RateAtHour(13f), 0.001f);
        Assert.AreEqual(0.9f, ArrivalSchedule.RateAtHour(16f), 0.001f);
        Assert.AreEqual(0.4f, ArrivalSchedule.RateAtHour(19f), 0.001f);
        Assert.AreEqual(0.15f, ArrivalSchedule.RateAtHour(23f), 0.001f);

        var rng = new Random(1);
        for (int i = 0; i < 20; i++)
            Assert.IsFalse(ArrivalSchedule.ShouldSpawn(0f, 1f, rng));
    }
}
