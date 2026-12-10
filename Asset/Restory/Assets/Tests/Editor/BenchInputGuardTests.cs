using NUnit.Framework;
using Restory;

public class BenchInputGuardTests
{
    [Test]
    public void bench_escape_ignored_during_transition()
    {
        Assert.IsFalse(BenchInputGuard.CanLeave(0.3f, false), "input locked right after entering bench");
        Assert.IsFalse(BenchInputGuard.CanLeave(0f, true), "completion routine owns the exit");
        Assert.IsTrue(BenchInputGuard.CanLeave(0f, false), "player may leave a normal bench session");
    }
}
