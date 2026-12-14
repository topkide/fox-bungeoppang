using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class DayEndTests
{
    static Day NewDay(int money = 200, params string[] bought)
    {
        var s = SaveData.New();
        s.money = money;
        s.bought.AddRange(bought);
        return new Day(new Progress(s));
    }

    static Item It(Day d, string batter, params string[] fills) => new Item { Batter = batter, Fill = fills.ToList(), Made = d.T };

    [Test]
    public void Finish_CountsLeftoversAsWaste()
    {
        var d = NewDay();
        d.Put(new Target { To = To.Trash }, new Src { From = From.Lane, I = 0 }, new List<Item> { It(d, "flour", "redbean") });
        Assert.AreEqual(1, d.WasteN);
        Assert.AreEqual(35, d.WasteCost);
        d.Shelf[0].Add(It(d, "flour", "redbean"));
        d.Bags[0].Add(It(d, "flour", "custard"));
        d.Bags[0].Add(It(d, "flour", "redbean"));
        d.Slots[4] = new MoldSlot { St = "cookA", Batter = "flour", Fill = new List<string> { "redbean" }, P = 0.3f, T = 3 };
        d.Slots[3] = new MoldSlot { St = "open", Batter = "corn" };
        d.Slots[5] = new MoldSlot { St = "empty" };

        Assert.IsTrue(d.Finish());

        Assert.IsTrue(d.Over);
        Assert.IsTrue(d.Paused);
        Assert.AreEqual(5, d.WasteN);   // 진열대의 팥은 진열장으로 (CaseTests)
        Assert.AreEqual(35 + 40 + 35 + 35 + 30, d.WasteCost);
        Assert.AreEqual(1, d.ToCase);
        Assert.AreEqual(200, d.P.Save.money);
        Assert.AreEqual(1, d.Shelf[0].Count);
        Assert.AreEqual(2, d.Bags[0].Count);
        Assert.AreEqual("cookA", d.Slots[4].St);
    }

    [Test]
    public void Finish_OnlyOnce()
    {
        var d = NewDay();
        d.Shelf[0].Add(It(d, "flour", "redbean"));
        d.Bags[0].Add(It(d, "flour", "redbean"));
        Assert.IsTrue(d.Finish());
        Assert.IsFalse(d.Finish());
        Assert.AreEqual(1, d.WasteN);
        Assert.AreEqual(1, d.P.Save.Here.@case.Count);
    }

    [Test]
    public void Finish_StopsTheDay()
    {
        var d = NewDay();
        d.Slots[4] = new MoldSlot { St = "cookA", Batter = "flour", Fill = new List<string> { "redbean" }, P = 0.3f, T = 3 };
        d.SpawnIn = 0.01f;
        d.Finish();
        var t = d.T;
        d.Advance(0.05f);
        Assert.AreEqual(t, d.T);
        Assert.AreEqual(0.3f, d.Slots[4].P);
        Assert.IsTrue(d.Cust.All(c => c == null));
    }

    [Test]
    public void TimeLeft_AndTimeUp()
    {
        var d = NewDay();
        Assert.AreEqual(1, d.TimeLeft, 1e-4);
        Assert.IsFalse(d.TimeUp);
        d.T = 60; Assert.AreEqual(0.5, d.TimeLeft, 1e-4);
        d.T = 96; Assert.AreEqual(0.2, d.TimeLeft, 1e-4);
        d.T = 119.9f; Assert.IsFalse(d.TimeUp);
        d.T = 120; Assert.AreEqual(0, d.TimeLeft, 1e-4); Assert.IsTrue(d.TimeUp);
        d.T = 130; Assert.AreEqual(0, d.TimeLeft, 1e-4);
    }

    [TestCase(199, 0, 0)]
    [TestCase(200, 0, 1)]
    [TestCase(700, 200, 2)]
    [TestCase(849, 0, 2)]
    [TestCase(850, 0, 3)]
    [TestCase(100, 300, 0)]
    public void StarCount_FromNet(int earned, int spent, int stars)
    {
        var d = NewDay();
        d.Earned = earned;
        d.Spent = spent;
        Assert.AreEqual(stars, d.StarCount);
    }
}
