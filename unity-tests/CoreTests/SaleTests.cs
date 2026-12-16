using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class SaleTests
{
    static Day NewDay(int money = 200, params string[] bought)
    {
        var s = SaveData.New();
        s.money = money;
        s.bought.AddRange(bought);
        return new Day(new Progress(s));
    }

    static Item It(Day d, string batter, params string[] fills) => new Item { Batter = batter, Fill = fills.ToList(), Made = d.T };
    static Src S(From f, int i) => new Src { From = f, I = i };
    static Target Tg(To t, int i = 0) => new Target { To = t, I = i };
    static List<Item> L(params Item[] a) => a.ToList();
    static Customer Cu(params (string menu, int n)[] order) =>
        new Customer { Animal = "cat", Order = order.Select(o => new OrderLine { Menu = o.menu, N = o.n }).ToList() };
    static void DoneB(Day d, int i) => d.Slots[i] = new MoldSlot { St = "cookB", Batter = "flour", Fill = new List<string> { "redbean" }, P = 1, T = 3 };

    // 정해진 순서로 값을 내는 Rnd
    static Func<double> Seq(params double[] v) { var q = new Queue<double>(v); return () => q.Dequeue(); }

    [Test]
    public void Start_EmptyShop()
    {
        var d = NewDay();
        Assert.That(d.Shelf.Length, Is.EqualTo(6));
        Assert.That(d.Shelf.All(l => l.Count == 0));
        Assert.That(d.Bags.Length, Is.EqualTo(3));
        Assert.That(d.Bags.All(b => b.Count == 0));
        Assert.That(d.Cust.Length, Is.EqualTo(3));
        Assert.That(d.Cust.All(c => c == null));
        Assert.That(d.SpawnIn, Is.EqualTo(0.8f).Within(1e-6));
        Assert.That(d.T, Is.EqualTo(0));
    }

    [Test]
    public void Advance_CountsDayTime()
    {
        var d = NewDay();
        d.SpawnIn = 100;
        for (int k = 0; k < 4; k++) d.Advance(0.05f);
        Assert.That(d.T, Is.EqualTo(0.2f).Within(1e-5));
        d.Paused = true;
        d.Advance(0.05f);
        Assert.That(d.T, Is.EqualTo(0.2f).Within(1e-5));
        d.Paused = false;
        d.Advance(1);
        Assert.That(d.T, Is.EqualTo(0.3f).Within(1e-5));
    }

    [Test]
    public void Warmth_CoolsOver45s()
    {
        var d = NewDay();
        var it = It(d, "flour", "redbean");
        Assert.That(d.Warmth(it), Is.EqualTo(1).Within(1e-5));
        d.T = 22.5f;
        Assert.That(d.Warmth(it), Is.EqualTo(0.5).Within(1e-5));
        d.T = 60;
        Assert.That(d.Warmth(it), Is.EqualTo(0));
    }

    [Test]
    public void Smell_CountsWarmShelfItems()
    {
        var d = NewDay();
        for (int k = 0; k < 3; k++) d.Shelf[0].Add(It(d, "flour", "redbean"));
        d.Bags[0].Add(It(d, "flour", "redbean"));
        Assert.That(d.Smell(), Is.EqualTo(3));
        d.T += 40;
        Assert.That(d.Smell(), Is.EqualTo(0));
        for (int k = 0; k < 8; k++) d.Shelf[1 + k % 3].Add(It(d, "flour", "redbean"));
        Assert.That(d.Smell(), Is.EqualTo(6));
    }

    [Test]
    public void CanGrab_Sources()
    {
        var d = NewDay();
        Assert.That(d.CanGrab(S(From.Lane, 0)), Is.False);
        d.Shelf[0].Add(It(d, "flour", "redbean"));
        Assert.That(d.CanGrab(S(From.Lane, 0)), Is.True);
        Assert.That(d.CanGrab(S(From.Top, 0)), Is.False);
        Assert.That(d.CanGrab(S(From.Bag, 0)), Is.False);

        DoneB(d, 4);
        Assert.That(d.CanGrab(S(From.Slot, 4)), Is.False);   // 장갑 없음
        d.Choose("glove", null);
        Assert.That(d.CanGrab(S(From.Slot, 4)), Is.True);
        d.Slots[4].St = "cookA";
        Assert.That(d.CanGrab(S(From.Slot, 4)), Is.False);   // 다 익은 앞면은 뒤집을 차례
        DoneB(d, 1);
        Assert.That(d.CanGrab(S(From.Slot, 1)), Is.False);   // 앞쪽이 아님 (골목 7칸, Rot 0 → {2,3,4})
    }

    [Test]
    public void Lift_FromSlot_EmptiesSlotAndStampsTime()
    {
        var d = NewDay();
        DoneB(d, 4);
        d.Choose("glove", null);
        d.T = 5;
        var items = d.Lift(S(From.Slot, 4));
        Assert.That(items.Count, Is.EqualTo(1));
        Assert.That(items[0].Batter, Is.EqualTo("flour"));
        Assert.That(items[0].Fill, Is.EqualTo(new[] { "redbean" }));
        Assert.That(items[0].Made, Is.EqualTo(5));
        var s = d.Slots[4];
        Assert.That(s.St, Is.EqualTo("empty"));
        Assert.That(s.Batter, Is.Null);
        Assert.That(s.Fill, Is.Empty);
        Assert.That(s.P, Is.EqualTo(0));

        d.Unlift(S(From.Slot, 4), items);
        s = d.Slots[4];
        Assert.That(s.St, Is.EqualTo("cookB"));
        Assert.That(s.P, Is.EqualTo(1));
        Assert.That(s.Batter, Is.EqualTo("flour"));
        Assert.That(s.Fill, Is.EqualTo(new[] { "redbean" }));
    }

    [Test]
    public void Lift_Lane_TakesFront_UnliftPutsBack()
    {
        var d = NewDay();
        Item a = It(d, "flour", "redbean"), b = It(d, "flour", "redbean");
        d.Shelf[0].AddRange(new[] { a, b });
        var got = d.Lift(S(From.Lane, 0));
        Assert.That(got, Is.EqualTo(new[] { a }));
        Assert.That(d.Shelf[0], Is.EqualTo(new[] { b }));
        d.Unlift(S(From.Lane, 0), got);
        Assert.That(d.Shelf[0], Is.EqualTo(new[] { a, b }));
    }

    [Test]
    public void Lift_TopAndBag()
    {
        var d = NewDay();
        Item a = It(d, "flour", "redbean"), b = It(d, "flour", "custard");
        d.Bags[0].AddRange(new[] { a, b });
        var top = d.Lift(S(From.Top, 0));
        Assert.That(top, Is.EqualTo(new[] { b }));
        Assert.That(d.Bags[0], Is.EqualTo(new[] { a }));
        d.Unlift(S(From.Top, 0), top);
        Assert.That(d.Bags[0], Is.EqualTo(new[] { a, b }));

        var all = d.Lift(S(From.Bag, 0));
        Assert.That(all, Is.EqualTo(new[] { a, b }));
        Assert.That(d.Bags[0], Is.Empty);
        d.Unlift(S(From.Bag, 0), all);
        Assert.That(d.Bags[0], Is.EqualTo(new[] { a, b }));
    }

    [Test]
    public void CanDrop_Lane()
    {
        var d = NewDay();
        var rb = L(It(d, "flour", "redbean"));
        var from = S(From.Slot, 4);
        Assert.That(d.CanDrop(Tg(To.Lane, 0), from, rb), Is.True);
        d.Shelf[0].AddRange(new[] { It(d, "flour", "redbean"), It(d, "flour", "redbean") });
        Assert.That(d.CanDrop(Tg(To.Lane, 0), from, rb), Is.True);
        Assert.That(d.CanDrop(Tg(To.Lane, 0), from, L(It(d, "flour", "custard"))), Is.False);
        Assert.That(d.CanDrop(Tg(To.Lane, 0), S(From.Lane, 0), rb), Is.False);   // 집은 그 줄
        Assert.That(d.CanDrop(Tg(To.Lane, 1), S(From.Bag, 0), rb), Is.False);    // 봉투째는 진열 안 됨
        d.Shelf[0].Add(It(d, "flour", "redbean"));
        Assert.That(d.CanDrop(Tg(To.Lane, 0), from, rb), Is.False);              // 3개 = 꽉 참

        var d4 = NewDay(200, "rack4");
        for (int k = 0; k < 3; k++) d4.Shelf[0].Add(It(d4, "flour", "redbean"));
        Assert.That(d4.CanDrop(Tg(To.Lane, 0), from, rb), Is.True);
    }

    [Test]
    public void CanDrop_Bag()
    {
        var d = NewDay();
        var one = L(It(d, "flour", "redbean"));
        for (int k = 0; k < 5; k++) d.Bags[0].Add(It(d, "flour", "redbean"));
        Assert.That(d.CanDrop(Tg(To.Bag, 0), S(From.Slot, 4), one), Is.True);
        d.Bags[0].Add(It(d, "flour", "redbean"));
        Assert.That(d.CanDrop(Tg(To.Bag, 0), S(From.Slot, 4), one), Is.False);   // 6개 = 꽉 참
        d.Bags[1].Add(It(d, "flour", "redbean"));
        Assert.That(d.CanDrop(Tg(To.Bag, 1), S(From.Top, 1), one), Is.False);    // 같은 봉투
        Assert.That(d.CanDrop(Tg(To.Bag, 1), S(From.Top, 0), one), Is.True);
        var many = L(It(d, "flour", "redbean"), It(d, "flour", "redbean"));
        Assert.That(d.CanDrop(Tg(To.Bag, 2), S(From.Bag, 0), many), Is.True);
        Assert.That(d.CanDrop(Tg(To.Bag, 1), S(From.Bag, 0), many), Is.False);   // 든 봉투
        Assert.That(d.CanDrop(Tg(To.Bag, 0), S(From.Bag, 0), many), Is.False);   // 같은 봉투
    }

    [Test]
    public void CanDrop_TrashAlways()
    {
        var d = NewDay();
        Assert.That(d.CanDrop(Tg(To.Trash), S(From.Slot, 4), L(It(d, "flour", "redbean"))), Is.True);
        Assert.That(d.CanDrop(Tg(To.Trash), S(From.Bag, 0), L(It(d, "flour", "redbean"), It(d, "flour", "pizza"))), Is.True);
    }

    [Test]
    public void CanDrop_Customer()
    {
        var d = NewDay();
        var from = S(From.Lane, 0);
        Assert.That(d.CanDrop(Tg(To.Cust, 0), from, L(It(d, "flour", "redbean"))), Is.False);   // 빈 자리
        d.Cust[0] = Cu(("redbean", 1));
        Assert.That(d.CanDrop(Tg(To.Cust, 0), from, L(It(d, "flour", "redbean"))), Is.True);
        Assert.That(d.CanDrop(Tg(To.Cust, 0), from, L(It(d, "flour", "custard"))), Is.False);
        Assert.That(d.CanDrop(Tg(To.Cust, 0), from, L(It(d, "flour", "pizza"))), Is.False);     // 메뉴에 없음
        d.Cust[0].Done = true;
        Assert.That(d.CanDrop(Tg(To.Cust, 0), from, L(It(d, "flour", "redbean"))), Is.False);

        d.Cust[1] = Cu(("redbean", 2), ("custard", 1));
        var bag = S(From.Bag, 0);
        Assert.That(d.CanDrop(Tg(To.Cust, 1), bag, L(It(d, "flour", "redbean"), It(d, "flour", "custard"), It(d, "flour", "redbean"))), Is.True);
        Assert.That(d.CanDrop(Tg(To.Cust, 1), bag, L(It(d, "flour", "redbean"), It(d, "flour", "custard"))), Is.False);
        Assert.That(d.CanDrop(Tg(To.Cust, 1), bag, L(It(d, "flour", "redbean"), It(d, "flour", "redbean"), It(d, "flour", "custard"), It(d, "flour", "custard"))), Is.False);
    }

    [Test]
    public void Sell_PricesWithWarmthAndUpgrades()
    {
        var d = NewDay();
        d.Cust[0] = Cu(("redbean", 1));
        Assert.That(d.Put(Tg(To.Cust, 0), S(From.Lane, 0), L(It(d, "flour", "redbean"))), Is.EqualTo(130));
        Assert.That(d.P.Save.money, Is.EqualTo(360));   // 200 + 값 130 + 팁 30 (바로 건넴 = 20%, 10원 반올림)
        Assert.That(d.Earned, Is.EqualTo(130));
        Assert.That(d.Sold["redbean"], Is.EqualTo(1));
        Assert.That(d.SoldAmt["redbean"], Is.EqualTo(130));
        Assert.That(d.Cust[0].Done, Is.True);
        Assert.That(d.Cust[0].Leave, Is.EqualTo(1.08f).Within(1e-5));

        var d1 = NewDay(200, "p_redbean1");
        d1.Cust[0] = Cu(("redbean", 1));
        Assert.That(d1.Put(Tg(To.Cust, 0), S(From.Lane, 0), L(It(d1, "flour", "redbean"))), Is.EqualTo(140));

        var dc = NewDay();
        var cold = It(dc, "flour", "redbean");
        dc.T = 45;
        dc.Cust[0] = Cu(("redbean", 1));
        Assert.That(dc.Put(Tg(To.Cust, 0), S(From.Lane, 0), L(cold)), Is.EqualTo(100));

        var db = NewDay();
        db.Cust[2] = Cu(("redbean", 2));
        Assert.That(db.Put(Tg(To.Cust, 2), S(From.Bag, 0), L(It(db, "flour", "redbean"), It(db, "flour", "redbean"))), Is.EqualTo(260));
    }

    [Test]
    public void Customer_LeavesAfterSale()
    {
        var d = NewDay();
        d.Cust[0] = Cu(("redbean", 1));
        d.Sell(0, L(It(d, "flour", "redbean")));
        d.SpawnIn = 100;
        for (int k = 0; k < 10; k++) d.Advance(0.1f);
        Assert.That(d.Cust[0], Is.Not.Null);
        d.Advance(0.1f);
        Assert.That(d.Cust[0], Is.Null);

        d.Cust[0] = Cu(("redbean", 1));
        var sold = d.Cust[0];
        d.Sell(0, L(It(d, "flour", "redbean")));
        d.SpawnIn = 0;
        d.Advance(0.01f);
        Assert.That(d.Cust[0], Is.SameAs(sold));
        Assert.That(d.Cust[1] != null || d.Cust[2] != null, Is.True);
    }

    [Test]
    public void Closed_WaitsForCustomersWaitingAtTimeUp()
    {
        var d = NewDay();
        d.Cust[0] = Cu(("redbean", 1));
        d.T = Config.DayLength;
        d.SpawnIn = 0;
        for (int k = 0; k < 20; k++) d.Advance(0.1f);
        Assert.That(d.Closed, Is.False);
        Assert.That(d.Cust[1] == null && d.Cust[2] == null, Is.True);   // 시간이 지나면 새 손님 없음

        d.Sell(0, L(It(d, "flour", "redbean")));
        Assert.That(d.Earned, Is.GreaterThan(0));   // 시간이 지난 뒤 판 것도 매출
        Assert.That(d.Closed, Is.False);            // 떠나는 모습이 끝날 때까지
        for (int k = 0; k < 11; k++) d.Advance(0.1f);
        Assert.That(d.Closed, Is.True);
    }

    [Test]
    public void Closed_RightAwayWhenNoCustomerAtTimeUp()
    {
        var d = NewDay();
        d.T = Config.DayLength - 0.1f;
        Assert.That(d.Closed, Is.False);
        d.T = Config.DayLength;
        Assert.That(d.Closed, Is.True);
    }

    [Test]
    public void Put_TrashCountsWaste()
    {
        var d = NewDay();
        Assert.That(d.Put(Tg(To.Trash), S(From.Lane, 0), L(It(d, "flour", "redbean"))), Is.EqualTo(0));
        Assert.That(d.WasteN, Is.EqualTo(1));
        Assert.That(d.WasteCost, Is.EqualTo(35));
        Assert.That(d.P.Save.money, Is.EqualTo(200));
    }

    [Test]
    public void Put_LaneAndBag()
    {
        var d = NewDay();
        Item a = It(d, "flour", "redbean"), b = It(d, "flour", "redbean"), c = It(d, "flour", "custard");
        d.Put(Tg(To.Lane, 2), S(From.Slot, 4), L(a));
        d.Put(Tg(To.Lane, 2), S(From.Slot, 4), L(b));
        Assert.That(d.Shelf[2], Is.EqualTo(new[] { a, b }));
        d.Put(Tg(To.Bag, 0), S(From.Lane, 2), L(c));
        d.Put(Tg(To.Bag, 0), S(From.Lane, 2), L(a));
        Assert.That(d.Bags[0], Is.EqualTo(new[] { c, a }));
        var moved = d.Lift(S(From.Bag, 0));
        d.Put(Tg(To.Bag, 1), S(From.Bag, 0), moved);
        Assert.That(d.Bags[1], Is.EqualTo(new[] { c, a }));
        Assert.That(d.Bags[0], Is.Empty);
    }

    [Test]
    public void NewOrder_WeightsAndTwoKinds()
    {
        var d = NewDay();
        d.Rnd = Seq(0, 0);
        AssertOrder(d.NewOrder(), ("redbean", 1));
        d.Rnd = Seq(0.85, 0);
        AssertOrder(d.NewOrder(), ("redbean", 3));

        var dc = NewDay(200, "u_custard");
        dc.Rnd = Seq(0.85, 0, 0.1, 0.9, 0.6);
        AssertOrder(dc.NewOrder(), ("redbean", 2), ("custard", 1));
    }

    static void AssertOrder(List<OrderLine> o, params (string menu, int n)[] want) =>
        Assert.That(o.Select(r => (r.Menu, r.N)), Is.EqualTo(want));

    [Test]
    public void Spawn_UsesSmellAndRandom()
    {
        var d = NewDay();
        d.Rnd = () => 0.5;
        d.SpawnIn = 0;
        d.Advance(0.01f);
        Assert.That(d.Cust[1], Is.Not.Null);
        Assert.That(d.Cust[1].Animal, Is.EqualTo("bear"));
        AssertOrder(d.Cust[1].Order, ("redbean", 1));   // 0.5 × 100 = 50 < 1개 비율 55
        Assert.That(d.SpawnIn, Is.EqualTo(9).Within(1e-4));

        var ds = NewDay();
        ds.Rnd = () => 0.5;
        ds.Shelf[0].Add(It(ds, "flour", "redbean"));
        ds.Shelf[0].Add(It(ds, "flour", "redbean"));
        ds.SpawnIn = 0;
        ds.Advance(0.01f);
        Assert.That(ds.SpawnIn, Is.EqualTo(9 / 1.7).Within(1e-4));
    }

    [Test]
    public void Spawn_NoneWhenFullOrDayOver()
    {
        var d = NewDay();
        for (int k = 0; k < 3; k++) d.Cust[k] = Cu(("redbean", 1));
        var held = d.Cust.ToArray();
        d.SpawnIn = 0.05f;
        d.Advance(0.1f);
        d.Advance(0.1f);
        Assert.That(d.Cust, Is.EqualTo(held));
        Assert.That(d.SpawnIn, Is.LessThan(0));

        var dl = NewDay();
        dl.T = 120;
        dl.SpawnIn = 0;
        dl.Advance(0.1f);
        Assert.That(dl.Cust.All(c => c == null));
    }

    [Test]
    public void BagFits_MatchingBagExists()
    {
        var d = NewDay();
        d.Cust[0] = Cu(("redbean", 2));
        d.Bags[1].Add(It(d, "flour", "redbean"));
        Assert.That(d.BagFits(0), Is.False);
        d.Bags[1].Add(It(d, "flour", "redbean"));
        Assert.That(d.BagFits(0), Is.True);
        d.Cust[0].Done = true;
        Assert.That(d.BagFits(0), Is.False);
        Assert.That(d.BagFits(1), Is.False);   // 빈 자리
    }

    [Test]
    public void PileXY_Offsets()
    {
        Assert.That(Day.PileXY(0), Is.EqualTo((16f, -4f)));
        Assert.That(Day.PileXY(7), Is.EqualTo((8f, -39f)));
    }

    [Test]
    public void GrabsTop_PileGeometry()
    {
        Assert.That(Day.GrabsTop(0, 1, 119, 770), Is.True);
        Assert.That(Day.GrabsTop(0, 1, 119, 800), Is.False);
        Assert.That(Day.GrabsTop(0, 1, 150, 770), Is.False);
        Assert.That(Day.GrabsTop(0, 3, 126, 760), Is.True);
    }
}
