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
    public void AirDuster_IsStoreTool_DeliveredAfterPurchase()
    {
        var s = new GameState();
        s.ResetNewGame();
        Assert.IsTrue(s.OwnsTool("tool_brush"));
        Assert.IsFalse(s.OwnsTool("tool_air_duster"), "air duster is an upgrade bought at the store");
        Assert.IsFalse(ToolRules.CanSelect("duster", s));
        Assert.IsTrue(ToolRules.CanSelect("hand", s));
        Assert.IsTrue(ToolRules.CanSelect("brush", s));
        Assert.IsFalse(ToolRules.CanSelect("electric", s));

        var item = Content.FindItem("air_duster");
        Assert.IsNotNull(item, "store must sell the air duster tool");
        Assert.AreEqual("tool", item.category);
        int before = s.Money;
        Assert.IsTrue(s.Purchase(item));
        Assert.AreEqual(before - item.price, s.Money);
        Assert.IsFalse(s.OwnsTool("tool_air_duster"), "tools arrive in the next parcel");
        Assert.AreEqual(1, s.Pending.Count);
        s.DeliverPending();
        Assert.IsTrue(s.OwnsTool("tool_air_duster"));
        Assert.IsTrue(ToolRules.CanSelect("duster", s));
    }

    [Test]
    public void EquipmentList_HidesUnownedUpgradesAndReplacesBaseTools()
    {
        var s = new GameState();
        s.ResetNewGame();
        CollectionAssert.AreEqual(new[] { "hand", "screwdriver", "brush" }, ToolRules.VisibleTools(s),
            "unowned upgrades must stay out of the equipment list");
        Assert.IsFalse(ToolRules.IsToolVisible("electric", s));
        Assert.IsFalse(ToolRules.IsToolVisible("duster", s));
        Assert.IsTrue(ToolRules.IsToolVisible("screwdriver", s));
        Assert.IsTrue(ToolRules.IsToolVisible("brush", s));

        s.AddItem(ToolRules.DusterInventory);
        CollectionAssert.AreEqual(new[] { "hand", "screwdriver", "duster" }, ToolRules.VisibleTools(s),
            "owned air duster replaces the level-1 brush");
        Assert.IsFalse(ToolRules.IsToolVisible("brush", s));
        Assert.IsTrue(ToolRules.IsToolVisible("duster", s));

        s.AddItem(ToolRules.ElectricInventory);
        CollectionAssert.AreEqual(new[] { "hand", "electric", "duster" }, ToolRules.VisibleTools(s),
            "owned electric screwdriver replaces the level-1 screwdriver");
        Assert.IsFalse(ToolRules.IsToolVisible("screwdriver", s));
        Assert.IsTrue(ToolRules.IsToolVisible("electric", s));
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
