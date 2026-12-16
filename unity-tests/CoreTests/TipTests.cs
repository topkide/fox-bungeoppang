using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 빨리 건네면 팁 (docs/dev/2026-12-16-tip.md)
public class TipTests
{
    [SetUp] public void Reset() => Config.Reset();

    static Day NewDay(int money = 200)
    {
        var s = SaveData.New();
        s.money = money;
        return new Day(new Progress(s));
    }

    // 식은(온기 0) 팥 붕어빵 n개 = 100원씩
    static List<Item> Cold(Day d, int n) => Enumerable.Range(0, n).Select(_ => new Item { Batter = "flour", Fill = new List<string> { "redbean" }, Made = d.T - 100 }).ToList();
    static Customer Cu(int n) => new Customer { Animal = "cat", Order = new List<OrderLine> { new OrderLine { Menu = "redbean", N = n } } };
    static readonly Src Bag = new Src { From = From.Bag, I = 0 };
    static readonly Target To0 = new Target { To = To.Cust, I = 0 };

    [TestCase(0, 80)]      // 3초 안 = 20%
    [TestCase(3, 80)]
    [TestCase(14, 40)]     // 사이는 곧게: 14초 = 절반 (10%)
    [TestCase(25, 0)]
    [TestCase(40, 0)]
    public void Tip_ByWait(float wait, int tip)
    {
        var d = NewDay();
        d.T = 200;
        d.Cust[0] = Cu(4);
        d.Cust[0].Wait = wait;
        Assert.That(d.Put(To0, Bag, Cold(d, 4)), Is.EqualTo(400));   // 돌려주는 값은 매출만
        Assert.That(d.LastTip, Is.EqualTo(tip));
        Assert.That(d.Tips, Is.EqualTo(tip));
        Assert.That(d.Earned, Is.EqualTo(400));
        Assert.That(d.P.Save.money, Is.EqualTo(200 + 400 + tip));
    }

    [Test]
    public void Tip_RoundsTo10()
    {
        var d = NewDay();
        d.T = 200;
        d.Cust[0] = Cu(1);
        d.Put(To0, Bag, Cold(d, 1));   // 100 × 20% = 20
        Assert.That(d.LastTip, Is.EqualTo(20));
        d.Cust[1] = Cu(1);
        d.Cust[1].Wait = 10;           // 100 × 20% × 15/22 = 13.6 → 10
        d.Put(new Target { To = To.Cust, I = 1 }, Bag, Cold(d, 1));
        Assert.That(d.LastTip, Is.EqualTo(10));
        Assert.That(d.Tips, Is.EqualTo(30));
    }

    [Test]
    public void Wait_CountsWhileStanding_NotPausedOrDone()
    {
        var d = NewDay();
        d.SpawnIn = 100;
        d.Cust[0] = Cu(1);
        for (int k = 0; k < 4; k++) d.Advance(0.05f);
        Assert.That(d.Cust[0].Wait, Is.EqualTo(0.2f).Within(1e-5));
        d.Paused = true;
        d.Advance(0.05f);
        Assert.That(d.Cust[0].Wait, Is.EqualTo(0.2f).Within(1e-5));
        d.Paused = false;
        d.Cust[0].Done = true;
        d.Cust[0].Leave = 5;
        d.Advance(0.05f);
        Assert.That(d.Cust[0].Wait, Is.EqualTo(0.2f).Within(1e-5));
    }

    [Test]
    public void TutorialDay_NoTip()
    {
        var s = SaveData.New();
        s.tutorial = 0;
        var d = new Day(new Progress(s), new Tutorial(s));
        d.T = 200;
        d.Cust[0] = Cu(4);
        int money = s.money;
        Assert.That(d.Put(To0, Bag, Cold(d, 4)), Is.EqualTo(400));
        Assert.That(d.LastTip, Is.Zero);
        Assert.That(d.Tips, Is.Zero);
        Assert.That(s.money, Is.EqualTo(money + 400));
    }

    [Test]
    public void Net_IncludesTips_ForStars()
    {
        var d = NewDay();
        d.Earned = 150; d.Spent = 0;
        Assert.That(d.StarCount, Is.Zero);
        d.Tips = 50;
        Assert.That(d.Net, Is.EqualTo(200));
        Assert.That(d.StarCount, Is.EqualTo(1));
    }

    // 시트 Sub:Tip (fixture BaseConfig에는 없음 → 없으면 기본값, 도감 · 약관처럼 테스트가 칸을 붙임)
    const string AdsRow2 = "2,bannerPosition,top,배너 광고 위치,top = 화면 위쪽. [미정] 굽기 화면에도 띄울지";
    static GameData ReadTip(string max, string full, string zero)
    {
        Config.Reset();
        var tabs = Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", AdsRow2,
            AdsRow2 + $"\n,,,,\nSub:Tip,,,,\nNo,Key,Value,설명,비고\n1,tipMax,{max},,\n2,tipFullSec,{full},,\n3,tipZeroSec,{zero},,");
        return GameData.Read(tabs, Fixtures.Resources());
    }

    [Test]
    public void Read_TipValues()
    {
        var g = ReadTip("0.3", "2", "20");
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That((Config.TipMax, Config.TipFullSec, Config.TipZeroSec), Is.EqualTo((0.3f, 2f, 20f)));
    }

    [TestCase("-0.1", "3", "25", "tipMax")]
    [TestCase("0.2", "-1", "25", "tipFullSec")]
    [TestCase("0.2", "25", "25", "tipFullSec")]   // 0 ≤ full < zero (사이 길이로 나눔)
    [TestCase("0.2", "30", "25", "tipZeroSec")]
    public void Read_BadTip_Error(string max, string full, string zero, string key)
    {
        Assert.That(ReadTip(max, full, zero).Errors, Has.Some.Contains(key));
    }

    [Test]
    public void TipRatio_FullAt3_ZeroAt25()
    {
        Assert.That((Config.TipMax, Config.TipFullSec, Config.TipZeroSec), Is.EqualTo((0.2f, 3f, 25f)));
        Assert.That(Day.TipRatio(0), Is.EqualTo(1));
        Assert.That(Day.TipRatio(14), Is.EqualTo(0.5f).Within(1e-6));
        Assert.That(Day.TipRatio(30), Is.Zero);
    }
}
