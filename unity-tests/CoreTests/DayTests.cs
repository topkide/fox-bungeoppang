using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class DayTests
{
    // 틀 모양 테스트는 8칸 원판 기준 (골목은 시트에서 7칸, 시장 10칸)
    [SetUp]
    public void EightSlots() => Config.MoldTotal = 8;

    [TearDown]
    public void Restore() => Config.Reset();

    static Day NewDay(int money = 200, params string[] bought)
    {
        var s = SaveData.New();
        s.money = money;
        s.bought.AddRange(bought);
        return new Day(new Progress(s));
    }

    static int Money(Day d) => d.P.Save.money;
    static int[] FrontSlots(Day d) => Enumerable.Range(0, Day.N).Where(d.InFront).ToArray();

    // 칸 i에 반죽(+부재료)을 넣고 장갑으로 닫음
    static void Closed(Day d, int i, string batter, params string[] fills)
    {
        d.Choose("batter", batter); d.Tap(i);
        foreach (var f in fills) { d.Choose("fill", f); d.Tap(i); }
        d.Choose("glove", null); d.Tap(i);
    }

    [Test]
    public void Start_OpensFrontSlotsByOpenCount()
    {
        var d = NewDay();
        var open = Enumerable.Range(0, Day.N).Where(i => d.Slots[i].St == "empty").ToArray();
        Assert.That(open, Is.EquivalentTo(new[] { 2, 3, 4, 5 }));
        Assert.That(d.Slots.Count(s => s.St == "locked"), Is.EqualTo(4));
        Assert.That(d.LastBatter, Is.EqualTo("flour"));
        Assert.That(d.LastFill, Is.EqualTo("redbean"));
        Assert.That(d.Pick, Is.Null);
        Assert.That(d.Rot, Is.EqualTo(0));

        var d5 = NewDay(200, "slot5");
        Assert.That(d5.Slots[6].St, Is.EqualTo("empty"));
        Assert.That(d5.Slots.Count(s => s.St == "empty"), Is.EqualTo(5));
    }

    [Test]
    public void InFront_FrontThreeOnly()
    {
        var d = NewDay();
        Assert.That(FrontSlots(d), Is.EqualTo(new[] { 3, 4, 5 }));
        d.Rot = 45; Assert.That(FrontSlots(d), Is.EqualTo(new[] { 2, 3, 4 }));
        d.Rot = -405; Assert.That(FrontSlots(d), Is.EqualTo(new[] { 4, 5, 6 }));
        d.Rot = 22; Assert.That(FrontSlots(d), Is.EqualTo(new[] { 3, 4 }));

        d.P.Save.reach = "any";
        Assert.That(FrontSlots(d).Length, Is.EqualTo(8));
    }

    [Test]
    public void InFront_OddSlots_CenterSlotAtFront()
    {
        Config.MoldTotal = 7;   // 골목
        var d = NewDay();
        Assert.That(Day.SlotBase(3), Is.EqualTo(90).Within(1e-4));
        Assert.That(FrontSlots(d), Is.EqualTo(new[] { 2, 3, 4 }));
        Assert.That(d.Slots.Where(s => s.St == "empty").Count(), Is.EqualTo(4));
        Assert.That(Enumerable.Range(0, 7).Where(i => d.Slots[i].St == "empty"), Is.EqualTo(new[] { 1, 2, 3, 4 }));
    }

    [Test]
    public void Pour_SpendsBatterCost()
    {
        var d = NewDay();
        Assert.That(d.Choose("batter", "flour"), Is.True);
        Assert.That(d.Tap(4), Is.EqualTo(TapResult.Poured));
        Assert.That(d.Slots[4].St, Is.EqualTo("open"));
        Assert.That(d.Slots[4].Batter, Is.EqualTo("flour"));
        Assert.That(d.Slots[4].Fill, Is.Empty);
        Assert.That(Money(d), Is.EqualTo(180));
        Assert.That(d.Spent, Is.EqualTo(20));
        Assert.That(d.Pick.Kind, Is.EqualTo("batter"));
        Assert.That(d.Pick.Id, Is.EqualTo("flour"));
    }

    [Test]
    public void Fill_SortedAndLimited()
    {
        var d = NewDay(9999, "u_custard");
        d.Choose("batter", "flour"); d.Tap(4);
        int m = Money(d);

        d.Choose("fill", "custard");
        Assert.That(d.Tap(4), Is.EqualTo(TapResult.Added));
        Assert.That(Money(d), Is.EqualTo(m - 20)); m = Money(d);

        d.Choose("fill", "redbean");
        Assert.That(d.Tap(4), Is.EqualTo(TapResult.Added));
        Assert.That(Money(d), Is.EqualTo(m - 15)); m = Money(d);
        Assert.That(d.Slots[4].Fill, Is.EqualTo(new[] { "redbean", "custard" }));

        Assert.That(d.Tap(4), Is.EqualTo(TapResult.NeedGlove));   // 부재료 2개 꽉 참: 프로토타입은 장갑도 흔듦 (부은 칸이라)
        Assert.That(Money(d), Is.EqualTo(m));

        d.Choose("batter", "flour"); d.Tap(3);
        d.Choose("fill", "redbean"); d.Tap(3); m = Money(d);
        Assert.That(d.Tap(3), Is.EqualTo(TapResult.NeedGlove));   // 같은 부재료 또
        Assert.That(Money(d), Is.EqualTo(m));
        Assert.That(d.Slots[3].Fill, Is.EqualTo(new[] { "redbean" }));
    }

    [Test]
    public void Glove_CloseFlipDone()
    {
        var d = NewDay();
        d.Choose("batter", "flour"); d.Tap(4);
        d.Choose("fill", "redbean"); d.Tap(4);
        d.Choose("glove", null);
        Assert.That(d.Tap(4), Is.EqualTo(TapResult.Closed));
        Assert.That(d.Slots[4].St, Is.EqualTo("cookA"));
        Assert.That(d.Slots[4].T, Is.EqualTo(3));

        for (int k = 0; k < 28; k++) Assert.That(d.Advance(0.1f), Is.Empty);
        Assert.That(d.Slots[4].Done, Is.False);
        int hits = 0;
        for (int k = 0; k < 7; k++) hits += d.Advance(0.1f).Count(i => i == 4);
        Assert.That(hits, Is.EqualTo(1));
        Assert.That(d.Slots[4].P, Is.EqualTo(1));

        Assert.That(d.Tap(4), Is.EqualTo(TapResult.Flipped));
        Assert.That(d.Slots[4].St, Is.EqualTo("cookB"));
        Assert.That(d.Slots[4].P, Is.EqualTo(0));

        for (int k = 0; k < 35; k++) d.Advance(0.1f);
        Assert.That(d.Slots[4].Done, Is.True);
        Assert.That(d.Tap(4), Is.EqualTo(TapResult.Hop));
        Assert.That(d.Slots[4].St, Is.EqualTo("cookB"));
        Assert.That(d.Slots[4].P, Is.EqualTo(1));
    }

    [Test]
    public void NeedGlove()
    {
        var d = NewDay();
        d.Choose("batter", "flour"); d.Tap(4);
        Assert.That(d.Tap(4), Is.EqualTo(TapResult.NeedGlove));   // 부은 칸에 반죽을 든 채

        d.Choose("glove", null); d.Tap(4);
        Assert.That(d.Tap(4), Is.EqualTo(TapResult.Shake));       // 덜 익은 칸에 장갑

        d.Choose("fill", "redbean");
        Assert.That(d.Tap(3), Is.EqualTo(TapResult.Shake));       // 빈 칸에 부재료
        Assert.That(d.Slots[3].St, Is.EqualTo("empty"));
    }

    [Test]
    public void Tap_Locked_OutOfReach()
    {
        var d = NewDay();
        d.Choose("batter", "flour");
        Assert.That(d.Tap(0), Is.EqualTo(TapResult.Shake));
        Assert.That(d.Tap(2), Is.EqualTo(TapResult.OutOfReach));
        Assert.That(Money(d), Is.EqualTo(200));
        Assert.That(d.Slots[2].St, Is.EqualTo("empty"));
    }

    [Test]
    public void Money_CanGoNegative()
    {
        var d = NewDay(10);
        d.Choose("batter", "flour");
        Assert.That(d.Tap(4), Is.EqualTo(TapResult.Poured));
        Assert.That(Money(d), Is.EqualTo(-10));
    }

    [Test]
    public void DeltaAngle_WrapsAcrossSeam()
    {
        Assert.That(Day.DeltaAngle(170, -170), Is.EqualTo(20).Within(1e-4));
        Assert.That(Day.DeltaAngle(-170, 170), Is.EqualTo(-20).Within(1e-4));
        Assert.That(Day.DeltaAngle(10, 20), Is.EqualTo(10).Within(1e-4));
    }

    [TestCase(30f, 45f)]
    [TestCase(20f, 0f)]
    [TestCase(-30f, -45f)]
    [TestCase(22.5f, 45f)]
    [TestCase(-22.5f, 0f)]
    public void Snap_RoundsHalfUp(float rot, float want)
    {
        var d = NewDay();
        d.Rot = rot;
        d.Snap();
        Assert.That(d.RotTo, Is.EqualTo(want).Within(1e-4));
    }

    [Test]
    public void Advance_EasesRotation()
    {
        var d = NewDay();
        d.RotTo = 45;
        d.Advance(0.05f);
        Assert.That(d.Rot, Is.EqualTo(31.5f).Within(1e-3));
    }

    [Test]
    public void Advance_CapsLongFrames()
    {
        var d = NewDay();
        Closed(d, 4, "flour", "redbean");
        d.Advance(5);
        Assert.That(d.Slots[4].P, Is.EqualTo(0.1f / 3).Within(1e-4));
    }

    [Test]
    public void Advance_PausedDoesNothing()
    {
        var d = NewDay();
        Closed(d, 4, "flour", "redbean");
        d.RotTo = 45;
        d.Paused = true;
        Assert.That(d.Advance(0.1f), Is.Empty);
        Assert.That(d.Slots[4].P, Is.EqualTo(0));
        Assert.That(d.Rot, Is.EqualTo(0));
    }

    [Test]
    public void Hints()
    {
        var d = NewDay();
        Assert.That(d.BatterPulse, Is.True);
        d.Choose("batter", "flour");
        Assert.That(d.BatterPulse, Is.False);
        var glowing = Enumerable.Range(0, Day.N).Where(d.Glows).ToArray();
        Assert.That(glowing, Is.EqualTo(new[] { 3, 4, 5 }));   // 칸 2는 비었지만 앞쪽이 아님, 잠긴 칸은 아님

        d.Tap(4);
        d.Choose("glove", null); d.Tap(4);
        for (int k = 0; k < 45; k++) d.Advance(0.1f);           // 앞면 다 익음 (밀가루만 = 기본 8초, 한 면 4초)

        d.Choose("batter", "flour");
        Assert.That(d.GlovePulse(), Is.True);
        Assert.That(d.HandlePulse(4), Is.False);
        d.Choose("glove", null);
        Assert.That(d.GlovePulse(), Is.False);
        Assert.That(d.HandlePulse(4), Is.True);
        Assert.That(d.Glows(4), Is.True);
    }

    [Test]
    public void PickKeepsLast()
    {
        var d = NewDay();
        Assert.That(d.Choose("fill", "custard"), Is.False);   // 잠김
        Assert.That(d.Pick, Is.Null);
        Assert.That(d.LastFill, Is.EqualTo("redbean"));

        var c = NewDay(200, "u_custard");
        Assert.That(c.Choose("fill", "custard"), Is.True);
        Assert.That(c.LastFill, Is.EqualTo("custard"));
        Assert.That(c.Choose("batter", "flour"), Is.True);
        Assert.That(c.Choose("glove", null), Is.True);
        Assert.That(c.Pick.Kind, Is.EqualTo("glove"));
        Assert.That(c.LastBatter, Is.EqualTo("flour"));        // 장갑을 골라도 마지막 재료는 그대로
        Assert.That(c.LastFill, Is.EqualTo("custard"));
    }

    [Test]
    public void TraySnap_NearestCellOrEnd()
    {
        Assert.That(Day.TraySnap(25, 314, 60), Is.EqualTo(0));
        Assert.That(Day.TraySnap(35, 314, 60), Is.EqualTo(60));
        Assert.That(Day.TraySnap(303, 314, 60), Is.EqualTo(300));
        Assert.That(Day.TraySnap(308, 314, 60), Is.EqualTo(314));   // 끝이 더 가까우면 끝 (마지막 통이 흐림 밖에 다 보임)
        Assert.That(Day.TraySnap(-20, 314, 60), Is.EqualTo(0));
        Assert.That(Day.TraySnap(400, 314, 60), Is.EqualTo(314));
        Assert.That(Day.TraySnap(10, 0, 60), Is.EqualTo(0));        // 밀 거리가 없음 (부재료 4개 이하)
    }
}
