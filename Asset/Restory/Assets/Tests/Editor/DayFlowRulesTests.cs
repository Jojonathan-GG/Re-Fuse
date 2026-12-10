using NUnit.Framework;
using Restory;

public class DayFlowRulesTests
{
    [Test]
    public void day_flow_rules_block_night_arrivals()
    {
        Assert.IsFalse(DayFlowRules.CanArrive(3f), "no customers at 03:00");
        Assert.IsTrue(DayFlowRules.CanArrive(10f), "customers arrive at 10:00");
        Assert.IsTrue(DayFlowRules.ShouldAutoOpen(6f));
        Assert.IsFalse(DayFlowRules.ShouldAutoOpen(5f));
        Assert.IsTrue(DayFlowRules.ShouldAutoClose(21f));
        Assert.IsFalse(DayFlowRules.ShouldAutoClose(20f));
    }
}
