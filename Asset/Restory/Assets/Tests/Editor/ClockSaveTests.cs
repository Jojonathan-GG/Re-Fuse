using NUnit.Framework;
using Restory;

public class ClockSaveTests
{
    [SetUp]
    public void Setup()
    {
        SaveSystem.Delete();
    }

    [TearDown]
    public void Teardown()
    {
        SaveSystem.Delete();
    }

    [Test]
    public void Tick_AdvancesAt125MinutesPerSecond()
    {
        var c = new GameClock();
        c.Reset();
        c.Running = true;
        c.Tick(1f);
        Assert.AreEqual(601, c.Minute);
    }

    [Test]
    public void Clock_FiresNightAndDayEndOnce()
    {
        var c = new GameClock();
        c.Reset();
        int n = 0, e = 0;
        c.NightReached += () => n++;
        c.DayEnded += () => e++;
        c.Running = true;
        c.Minute = 1079;
        c.Tick(2f);
        Assert.AreEqual(1, n);
        c.Minute = 1199;
        c.Tick(2f);
        Assert.AreEqual(1, e);
    }

    [Test]
    public void Save_RoundTripsPendingAndPayment()
    {
        var s = new GameState();
        s.ResetNewGame();
        s.Purchase(Content.FindItem("battery"));
        var j = Content.LauraJob();
        s.StartJob(j);
        s.FinishJob(j);

        SaveSystem.Save(s, 900);
        int minute;
        var l = SaveSystem.Load(out minute);

        Assert.IsNotNull(l);
        Assert.AreEqual(1, l.Pending.Count);
        Assert.IsNotNull(l.UnpaidJob);
        Assert.AreEqual(1110000, l.Money);
        Assert.AreEqual(900, minute);
    }

    [Test]
    public void PakWira_BlockedWithoutLicense()
    {
        Assert.IsFalse(DirectorRules.ShouldPakWiraArrive(2, false, false));
        Assert.IsTrue(DirectorRules.ShouldPakWiraArrive(2, true, false));
        Assert.IsFalse(DirectorRules.ShouldPakWiraArrive(1, true, false));
    }
}
