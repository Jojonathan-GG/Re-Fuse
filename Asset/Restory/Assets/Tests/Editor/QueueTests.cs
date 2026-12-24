using System;
using NUnit.Framework;
using Restory;

public class QueueTests
{
    [Test]
    public void arrival_delays_keep_jobs_coming()
    {
        var r = new Random(7);
        for (int i = 0; i < 20; i++)
        {
            float endless = ArrivalTiming.NextEndlessDelay(r);
            float next = ArrivalTiming.NextJobDelay(r);
            Assert.GreaterOrEqual(endless, 12f);
            Assert.LessOrEqual(endless, 22f);
            Assert.GreaterOrEqual(next, 6f);
            Assert.LessOrEqual(next, 10f);
        }
    }

    [Test]
    public void laptop_service_types_vary_after_day_one()
    {
        bool sawBattery = false, sawRam = false, sawCleaning = false;
        var r = new Random(11);
        for (int i = 0; i < 60; i++)
        {
            string fault = DirectorRules.RandomFault(r, "laptop", 2);
            if (fault == "battery_dead") sawBattery = true;
            else if (fault == "ram_dead") sawRam = true;
            else if (fault == "dust_clog") sawCleaning = true;
        }
        Assert.IsTrue(sawBattery, "battery jobs remain part of the rotation");
        Assert.IsTrue(sawRam, "later laptops can ask for a RAM replacement");
        Assert.IsTrue(sawCleaning, "later laptops can ask for a cleaning");

        var rDay1 = new Random(5);
        for (int i = 0; i < 30; i++)
            Assert.AreEqual("battery_dead", DirectorRules.RandomFault(rDay1, "laptop", 1),
                "day one laptop service is only the battery replacement");
    }

    [Test]
    public void queue_survives_save_roundtrip()
    {
        SaveSystem.Delete();
        var s = new GameState();
        s.ResetNewGame();
        var a = RandomCustomer.MakeJob(
            new CustomerDef { id = "a", device = "laptop", fault = "battery_dead", reward = 1000, tip = 0 }, s);
        var b = RandomCustomer.MakeJob(
            new CustomerDef { id = "b", device = "pc", fault = "dust_clog", reward = 2000, tip = 0 }, s);
        Assert.IsTrue(s.EnqueueJob(a));
        Assert.IsTrue(s.EnqueueJob(b));
        SaveSystem.Save(s, GameClock.OpenMinute);

        int minute;
        var loaded = SaveSystem.Load(out minute);
        Assert.IsNotNull(loaded);
        Assert.AreEqual(2, loaded.QueuedJobs.Count);
        Assert.AreEqual("laptop", loaded.QueuedJobs[0].device);
        Assert.AreEqual("pc", loaded.QueuedJobs[1].device);
        SaveSystem.Delete();
    }
}
