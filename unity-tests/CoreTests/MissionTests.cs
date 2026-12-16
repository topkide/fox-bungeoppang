// 지역 미션 (docs/dev/2026-12-14-region-missions.md 1 ~ 4절): 시트 읽기 · 세기 · 받기 · 가게 레벨 · 강화 잠금
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class MissionTests
{
    const string Alley = "region01_alley", Market = "region02_market";

    [TearDown]
    public void Restore() { Config.Reset(); GameRes.Current = null; }

    static GameData Read(Dictionary<string, string> numbers, string region = Alley)
    {
        Config.Reset();
        Config.Region = region;
        return GameData.Read(numbers, Fixtures.Resources());
    }

    static void Load(string region = Alley)
    {
        var g = Read(Fixtures.Numbers(), region);
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
    }

    static Progress At(int mission, int n = 0, int money = 0)
    {
        var s = SaveData.New();
        s.Here.mission = mission;
        s.Here.missionN = n;
        s.money = money;
        return new Progress(s);
    }

    static Item Bung(Day d, string menu) => new Item { Batter = Config.Menu[menu].Batter, Fill = Config.Menu[menu].Fill.ToList(), Made = d.T };
    static Customer Cu(params (string menu, int n)[] order) => new Customer { Animal = "cat", Order = order.Select(o => new OrderLine { Menu = o.menu, N = o.n }).ToList() };

    // 지금 미션이 i번째(0부터)인 날
    static Day DayAt(int mission) => new Day(At(mission));

    // ── 시트 ──

    [Test]
    public void Sheet_AlleyAndMarket()
    {
        Load();
        Assert.That(Config.Missions.Select(m => m.Id), Is.EqualTo(new[] { "a_redbean", "a_rack", "a_custard", "a_bag", "a_hot", "a_beancream", "a_star3", "a_cornbean" }));
        var first = Config.Missions[0];
        Assert.That((first.Name, first.Type, first.Target, first.Count, first.Reward), Is.EqualTo(("팥 붕어빵 8개 팔기", "sell", "redbean", 8, 100)));
        Assert.That(Config.Missions[1].Target, Is.Null);
        Assert.That(Config.CriticKinds, Is.EqualTo(2));
        Assert.That(Config.MoldTotal, Is.EqualTo(7));
        Assert.That(Config.NextRegionGoal, Is.EqualTo(1500));
        Assert.That(Config.MenuIds, Is.EqualTo(new[] { "redbean", "custard", "beancream", "cornbean" }));
        Assert.That(Config.Upgrades.Select(u => u.Lv), Is.EqualTo(new[] { 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 7, 7, 8 }));

        Load(Market);
        Assert.That(Config.Missions, Has.Length.EqualTo(10));
        Assert.That(Config.Missions[6].Type, Is.EqualTo("profit"));
        Assert.That(Config.Missions[6].Count, Is.EqualTo(1500));
    }

    [Test]
    public void Sheet_NoRegionSection_NoMissions()
    {
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "Mission", "Sub:Market", "Sub:Later"), Market);
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Config.Missions, Is.Empty);
        Assert.That(new Progress(SaveData.New()).MissionsOk, Is.True);
    }

    [TestCase("A01,a_redbean,팥 붕어빵 8개 팔기,sell,redbean,", "A01,a_redbean,팥 붕어빵 8개 팔기,sold,redbean,", "Type sold")]
    [TestCase("A01,a_redbean,팥 붕어빵 8개 팔기,sell,redbean,", "A01,a_redbean,팥 붕어빵 8개 팔기,sell,mochi,", "Target mochi")]
    [TestCase("A02,a_rack,진열대에서 3개 팔기,rack,-,3,", "A02,a_rack,진열대에서 3개 팔기,rack,redbean,3,", "Target은 sell만")]
    [TestCase("A02,a_rack,진열대에서 3개 팔기,rack,-,3,", "A02,a_rack,진열대에서 3개 팔기,rack,-,0,", "Count: 0보다")]
    [TestCase("rack,-,3,150,", "rack,-,3,-5,", "Reward: 0보다 작음")]
    public void Sheet_MissionErrors(string old, string @new, string expect)
    {
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "Mission", old, @new));
        Assert.That(g.Errors, Has.Some.Contains("Mission / Alley").And.Contains(expect));
    }

    [Test]
    public void Sheet_MissionLv_OnlyWarns()
    {
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "Mission", "rack,-,3,150,3,", "rack,-,3,150,7,"));
        Assert.That(g.Errors, Is.Empty);
        Assert.That(g.Warnings, Has.Some.Contains("a_rack / Lv").And.Contains("3이어야"));
    }

    [Test]
    public void Sheet_UpgradeLvAndCriticKinds()
    {
        Assert.That(Read(Fixtures.Edit(Fixtures.Numbers(), "Upgrade", "+1칸,500,3,", "+1칸,500,0,")).Errors, Has.Some.Contains("slot5 / Lv"));
        var empty = Read(Fixtures.Edit(Fixtures.Numbers(), "Upgrade", "+1칸,500,3,", "+1칸,500,,"));
        Assert.That(empty.Errors, Is.Empty);
        empty.Apply();
        Assert.That(Config.Upgrades.First(u => u.Id == "slot5").Lv, Is.EqualTo(1), "빈 칸 = 처음부터");
        Assert.That(Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "31,criticKinds,2,", "31,criticKinds,0,")).Errors, Has.Some.Contains("criticKinds: 0보다"));
    }

    // ── 받기 · 레벨 · 잠금 ──

    [Test]
    public void Claim_OnlyWhenFull_OnceOnly()
    {
        var p = At(0, 7, 50);
        Assert.That(p.Level, Is.EqualTo(1));
        Assert.That(p.MissionReady, Is.False);
        Assert.That(p.Claim(), Is.False);
        p.Count("sell", 5, "redbean");
        Assert.That(p.Save.Here.missionN, Is.EqualTo(8), "Count에서 멈춤");
        Assert.That(p.MissionReady);
        Assert.That(p.Claim(), Is.True);
        Assert.That(p.Claim(), Is.False, "빠른 두 번 탭");
        Assert.That(p.Save.money, Is.EqualTo(150));
        Assert.That((p.Level, p.Save.Here.mission, p.Save.Here.missionN), Is.EqualTo((2, 1, 0)));
        Assert.That(p.Mission.Id, Is.EqualTo("a_rack"));
    }

    [Test]
    public void Count_OnlyCurrentMission()
    {
        var p = At(0);
        p.Count("sell", 1, "custard");
        p.Count("rack");
        p.Count("hot");
        Assert.That(p.Save.Here.missionN, Is.Zero);
        p.Count("sell", 1, "redbean");
        Assert.That(p.Save.Here.missionN, Is.EqualTo(1));

        var all = At(Config.Missions.Length);
        Assert.That(all.Mission, Is.Null);
        Assert.That(all.MissionsOk);
        all.Count("sell", 1, "redbean");
        Assert.That(all.Claim(), Is.False);
    }

    [Test]
    public void UpgradeLocked_UntilLevel()
    {
        Load();
        var p = At(0, 0, 9999);
        var custard = Config.Upgrades.First(u => u.Id == "u_custard");   // Lv2
        Assert.That(p.CanBuy(Config.Upgrades[0]), Is.True);
        Assert.That(p.LevelOk(custard), Is.False);
        Assert.That(p.CanBuy(custard), Is.False, "돈이 있어도 레벨이 모자라면 못 삼");
        Assert.That(p.Buy(custard), Is.False);
        p.Save.Here.mission = 1;
        Assert.That(p.CanBuy(custard), Is.True);
    }

    [Test]
    public void OldSave_KeepsBought_MissionsFromFirst()
    {
        var s = SaveData.New();
        s.Migrate(5000, Config.Upgrades.Take(12).Select(u => u.Id).ToList());
        s.Sanitize();
        var p = new Progress(s);
        Assert.That(p.Save.bought, Has.Count.EqualTo(12));
        Assert.That(p.Level, Is.EqualTo(1));
        Assert.That(p.Mission.Id, Is.EqualTo("a_redbean"));
        Assert.That(p.Has("u_custard"));
    }

    // ── 세기 (손님에게 건넬 때 · 영업을 마칠 때) ──

    [Test]
    public void Sell_CountsFlavor_EvenInBag()
    {
        var d = DayAt(0);
        d.Cust[0] = Cu(("redbean", 2));
        d.Sell(0, new List<Item> { Bung(d, "redbean"), Bung(d, "redbean") });
        Assert.That(d.P.Save.Here.missionN, Is.EqualTo(2));
    }

    [Test]
    public void Rack_CountsItemsThatWereOnShelf()
    {
        var d = DayAt(1);
        d.Cust[0] = Cu(("redbean", 2));
        var shelved = Bung(d, "redbean");
        var src = new Src { From = From.Slot, I = 0 };
        d.Put(new Target { To = To.Lane, I = 0 }, src, new List<Item> { shelved });
        var lifted = d.Lift(new Src { From = From.Lane, I = 0 });
        d.Put(new Target { To = To.Bag, I = 0 }, new Src { From = From.Lane, I = 0 }, lifted);   // 진열대 → 봉투로 옮겨도 표시 유지
        d.Bags[0].Add(Bung(d, "redbean"));
        d.Sell(0, d.Lift(new Src { From = From.Bag, I = 0 }));
        Assert.That(d.P.Save.Here.missionN, Is.EqualTo(1));
    }

    [Test]
    public void Hot_CountsSteamingOnly()
    {
        var d = DayAt(4);
        d.Cust[0] = Cu(("redbean", 1));
        d.Cust[1] = Cu(("redbean", 1));
        var cold = Bung(d, "redbean");
        d.T = 30;   // 30초 지나 온기 1/3 → 김 없음
        d.Sell(0, new List<Item> { cold });
        d.Sell(1, new List<Item> { Bung(d, "redbean") });
        Assert.That(d.P.Save.Here.missionN, Is.EqualTo(1));
    }

    [Test]
    public void Bag_CustomersWithTwoOrMore()
    {
        var d = DayAt(3);
        d.Cust[0] = Cu(("redbean", 1));
        d.Cust[1] = Cu(("redbean", 2));
        d.Sell(0, new List<Item> { Bung(d, "redbean") });
        d.Sell(1, new List<Item> { Bung(d, "redbean"), Bung(d, "redbean") });
        Assert.That(d.P.Save.Here.missionN, Is.EqualTo(1));
    }

    [Test]
    public void Mix_TwoFlavorOrders()
    {
        Load(Market);
        var s = SaveData.New();
        s.region = Market;
        s.Here.mission = 3;   // B04 두 가지 맛 주문 5번
        var d = new Day(new Progress(s));
        d.Cust[0] = Cu(("redbean", 2));
        d.Cust[1] = Cu(("redbean", 1), ("custard", 1));
        d.Sell(0, new List<Item> { Bung(d, "redbean"), Bung(d, "redbean") });
        d.Sell(1, new List<Item> { Bung(d, "redbean"), Bung(d, "custard") });
        Assert.That(d.P.Save.Here.missionN, Is.EqualTo(1));
    }

    [Test]
    public void Star3_CountsAtFinish()
    {
        var two = DayAt(6);
        two.Earned = 849;
        two.Finish();
        Assert.That(two.P.Save.Here.missionN, Is.Zero);
        var three = DayAt(6);
        three.Earned = 850;
        three.Finish();
        three.Finish();
        Assert.That(three.P.Save.Here.missionN, Is.EqualTo(1), "한 날에 한 번");
        Assert.That(three.P.MissionReady);
    }

    [Test]
    public void Profit_CountsTips()   // 하루 순이익 = 매출 + 팁 − 재료비 (docs/dev/2026-12-16-tip.md)
    {
        Load(Market);
        var s = SaveData.New();
        s.region = Market;
        s.Here.mission = 6;   // B07 하루 순이익 1,500
        new Day(new Progress(s)) { Earned = 1400, Tips = 99 }.Finish();
        Assert.That(s.Here.missionN, Is.Zero);
        new Day(new Progress(s)) { Earned = 1400, Tips = 150, Spent = 50 }.Finish();
        Assert.That(s.Here.missionN, Is.EqualTo(1500));
    }

    [Test]
    public void Profit_DoneInOneDay()
    {
        Load(Market);
        var s = SaveData.New();
        s.region = Market;
        s.Here.mission = 6;   // B07 하루 순이익 1,500
        var low = new Day(new Progress(s)) { Earned = 1499 };
        low.Finish();
        Assert.That(s.Here.missionN, Is.Zero);
        var high = new Day(new Progress(s)) { Earned = 1600, Spent = 100 };
        high.Finish();
        Assert.That(s.Here.missionN, Is.EqualTo(1500));
        Assert.That(new Progress(s).MissionReady);
    }
}
