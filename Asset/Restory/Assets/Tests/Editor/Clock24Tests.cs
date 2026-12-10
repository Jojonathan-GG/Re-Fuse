using NUnit.Framework;
using Restory;

public class Clock24Tests
{
    [Test]
    public void clock_wraps_midnight_and_fires_new_day_once()
    {
        var c = new GameClock();
        c.Reset();
        int fired = 0;
        c.NewDay += () => fired++;
        c.SetMinute(1439);
        c.Running = true;
        c.Tick(1f);

        Assert.AreEqual(0, c.Minute, "24:00 wraps to 00:00, not 10:00");
        Assert.AreEqual(1, fired, "NewDay fires exactly once");
        Assert.AreEqual(0f, c.Hour, 0.001f);
        c.Tick(1f);
        Assert.AreEqual(1, fired, "NewDay does not refire until next midnight");
    }

    [Test]
    public void hour_reflects_minute()
    {
        var c = new GameClock();
        c.Reset();
        c.SetMinute(720);
        Assert.AreEqual(12f, c.Hour, 0.001f);
        Assert.AreEqual(1f, GameClock.MinutesPerRealSecond, 0.001f);
    }

    [Test]
    public void save_migrates_old_minute_range()
    {
        SaveSystem.Delete();
        var s = new GameState();
        s.ResetNewGame();
        SaveSystem.Save(s, 1200);
        int minute;
        var loaded = SaveSystem.Load(out minute);
        Assert.IsNotNull(loaded);
        Assert.AreEqual(1200, minute, "old 20:00 save value must survive the 24h clock");
        SaveSystem.Delete();
    }
}
