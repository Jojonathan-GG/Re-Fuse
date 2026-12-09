using NUnit.Framework;
using Restory;

public class GameStateTests
{
    [Test]
    public void TrySpend_NeverGoesNegative()
    {
        var s = new GameState();
        s.ResetNewGame();
        Assert.IsFalse(s.TrySpend(9999999));
        Assert.AreEqual(1200000, s.Money);
    }

    [Test]
    public void Purchase_License_ActivatesImmediately()
    {
        var s = new GameState();
        s.ResetNewGame();
        Assert.IsTrue(s.Purchase(Content.FindItem("license_pc")));
        Assert.IsTrue(s.HasLicense("pc"));
        Assert.AreEqual(0, s.Pending.Count);
        Assert.AreEqual(750000, s.Money);
    }

    [Test]
    public void Purchase_Part_ArrivesNextDay()
    {
        var s = new GameState();
        s.ResetNewGame();
        Assert.IsTrue(s.Purchase(Content.FindItem("battery")));
        // starts with 1 battery, so purchasing adds a pending, count is still 1
        Assert.AreEqual(1, s.Count("battery"));
        Assert.AreEqual(1, s.Pending.Count);
        s.DeliverPending();
        Assert.AreEqual(2, s.Count("battery"));
    }

    [Test]
    public void FinishJob_HoldsPaymentUntilCollected()
    {
        var s = new GameState();
        s.ResetNewGame();
        var j = Content.LauraJob();
        s.StartJob(j);
        s.FinishJob(j);
        Assert.AreEqual(1200000, s.Money);
        Assert.IsNotNull(s.UnpaidJob);
        s.CollectPayment();
        Assert.AreEqual(1600000, s.Money);
    }

    [Test]
    public void UnpaidJobSurvivesDayReset()
    {
        var s = new GameState();
        s.ResetNewGame();
        var j = Content.LauraJob();
        s.StartJob(j);
        s.FinishJob(j);
        s.ResetDayForTest();
        Assert.IsNotNull(s.UnpaidJob);
        Assert.AreEqual(1200000, s.Money);
        Assert.AreEqual(2, s.Day);
    }
}
