// 지도 · 지역 이동 · 시장 (docs/dev/2026-12-14-regions-map.md 7절)
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class RegionTests
{
    const string Alley = "region01_alley", Market = "region02_market";

    [TearDown]
    public void Restore() { Config.Reset(); GameRes.Current = null; }

    // 게임이 지역을 바꿀 때처럼: 그 지역 칸으로 수치를 다시 읽음
    static void Load(string region)
    {
        Config.Reset();
        Config.Region = region;
        var g = GameData.Read(Fixtures.Numbers(), Fixtures.Resources());
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
    }

    // 골목에서 다음 지역 조건 셋을 다 채운 저장 (붕어빵 모두 열기 · 지역 미션 다 받기 · 돈)
    static Progress Ready()
    {
        var s = SaveData.New();
        s.bought.AddRange(Config.Upgrades.Where(u => u.Kind == "unlock").Select(u => u.Id));
        s.Here.mission = Config.Missions.Length;
        s.money = Config.NextRegionGoal;
        return new Progress(s);
    }

    static Item Bung(string menu, float made) => new Item { Batter = Config.Menu[menu].Batter, Fill = Config.Menu[menu].Fill.ToList(), Made = made };

    static void Run(Day d, float seconds) { for (int i = 0; i < (int)System.Math.Round(seconds / 0.1f); i++) d.Advance(0.1f); }

    // ── 저장 ──

    [Test]
    public void OldSave_MovesToAlley()
    {
        var s = SaveData.New();
        s.Migrate(500, new List<string> { "p_redbean1", "u_custard", "rack4" });
        s.Sanitize();
        Assert.That(s.region, Is.EqualTo(Alley));
        Assert.That(s.Find(Alley).money, Is.EqualTo(500));
        Assert.That(s.Find(Alley).bought, Has.Count.EqualTo(3));
        Assert.That(s.money, Is.EqualTo(500));
        Assert.That(s.tutorial, Is.EqualTo(Tutorial.Done));   // 강화를 산 예전 저장엔 튜토리얼을 띄우지 않음
    }

    [Test]
    public void Money_PerRegion_GiftOnlyFirstTime()
    {
        var p = Ready();
        p.Save.money = 3500;
        int gift = p.Gift(Market);
        Assert.That(gift, Is.EqualTo(30));
        Load(Market);
        p.Arrive(gift);
        Assert.That(p.Save.region, Is.EqualTo(Market));
        Assert.That(p.Save.money, Is.EqualTo(300));                 // 시장 startMoney
        Assert.That(p.Save.bought, Is.Empty);
        Assert.That(p.Save.Find(Alley).money, Is.EqualTo(3500));    // 골목 돈 그대로
        Assert.That(p.Save.gems, Is.EqualTo(30));

        p.Save.money = 420;
        int back = p.Gift(Alley);
        Assert.That(back, Is.Zero);                                 // 다시 [가기]는 선물 없음
        Load(Alley);
        p.Arrive(back);
        Assert.That(p.Save.money, Is.EqualTo(3500));
        Assert.That(p.Save.Find(Market).money, Is.EqualTo(420));
        Assert.That(p.Gift(Market), Is.Zero);
        Assert.That(p.Save.gems, Is.EqualTo(30));
    }

    [Test]
    public void Finish_AddsDayAndStars()
    {
        var d = new Day(new Progress(SaveData.New()));
        d.Earned = 600;   // 순이익 600 → 별 2개 (200 · 500)
        d.Finish();
        Assert.That(d.P.Save.Here.days, Is.EqualTo(1));
        Assert.That(d.P.Save.Here.stars, Is.EqualTo(2));
    }

    // ── 다음 지역 조건 · 평론가 ──

    [Test]
    public void Critic_DueOnlyWhenAllThree()
    {
        Assert.That(Ready().CriticDue, Is.True);
        var a = Ready(); a.Save.bought.RemoveAt(a.Save.bought.Count - 1); Assert.That(a.CriticDue, Is.False);   // 붕어빵 5 / 6
        var b = Ready(); b.Save.Here.mission--; Assert.That(b.CriticDue, Is.False);
        var c = Ready(); c.Save.money--; Assert.That(c.CriticDue, Is.False);
        var done = Ready(); done.Save.Here.critic = true; Assert.That(done.CriticDue, Is.False);   // 합격하면 다시 안 옴
        Assert.That(done.CanMove, Is.True);
    }

    [Test]
    public void TestOpen_FillsAllMoveGoals_KeepsMoreMoney()   // 설정의 '테스트용 다음 지역 열기'
    {
        var p = new Progress(SaveData.New());
        Assert.That(p.CanMove, Is.False);
        p.OpenNextForTest();
        Assert.That(p.CanMove, Is.True);
        Assert.That(p.Save.money, Is.EqualTo(Config.NextRegionGoal));

        var rich = new Progress(SaveData.New());
        rich.Save.money = Config.NextRegionGoal + 700;
        rich.OpenNextForTest();
        Assert.That(rich.Save.money, Is.EqualTo(Config.NextRegionGoal + 700));   // 더 많으면 그대로
    }

    [Test]
    public void Critic_NotDueWhenNextRegionNotReady()
    {
        Load(Market);   // 다음 지역 역 앞은 수치 칸이 없음 → 준비 중
        var s = SaveData.New();
        s.region = Market;
        s.bought.AddRange(Config.Upgrades.Where(u => u.Kind == "unlock").Select(u => u.Id));
        s.Here.mission = 99;
        s.money = 99999;
        var p = new Progress(s);
        Assert.That(p.NextRegion, Is.EqualTo("region03_station"));
        Assert.That(p.NextReady, Is.False);
        Assert.That(p.CriticDue, Is.False);
    }

    [Test]
    public void Critic_ArrivesAfter20s_BeforeNormalCustomers()
    {
        var d = new Day(Ready());
        Assert.That(d.CriticDue, Is.True);
        d.Cust[0] = new Customer { Animal = "cat", Order = d.NewOrder() };   // 자리가 다 참
        d.Cust[1] = new Customer { Animal = "cat", Order = d.NewOrder() };
        d.Cust[2] = new Customer { Animal = "cat", Order = d.NewOrder() };
        d.SpawnIn = 999;
        Run(d, 19.9f);
        Run(d, 0.5f);
        Assert.That(d.Cust.Any(c => c.Critic), Is.False);
        d.Cust[1] = null;
        d.SpawnIn = 0;   // 보통 손님도 올 차례
        Run(d, 0.1f);
        var cr = d.Cust[1];
        Assert.That(cr.Critic, Is.True);
        Assert.That(cr.Order.Select(o => o.Menu), Is.EqualTo(new[] { "beancream", "cornbean" }));   // 비싼 것부터 2가지 (골목 criticKinds)
        Assert.That(cr.Order.All(o => o.N == 1));
        Run(d, 30);
        Assert.That(d.Cust.Count(c => c != null && c.Critic), Is.EqualTo(1));   // 하루 한 번
    }

    [Test]
    public void Critic_NotOnTutorialDayOrBefore20s()
    {
        var d = new Day(Ready());
        d.SpawnIn = 999;
        Run(d, 19.5f);
        Assert.That(d.Cust.All(c => c == null));
        var p = Ready();
        p.Save.tutorial = 0;
        Assert.That(new Day(p, new Tutorial(p.Save)).CriticDue, Is.False);
    }

    [Test]
    public void Critic_RefusesCold_PaysDouble_Passes()
    {
        var d = new Day(Ready());
        d.Cust[0] = new Customer { Animal = "bear", Order = d.CriticOrder(), Critic = true };
        d.T = 30;
        var bag = new Src { From = From.Bag, I = 0 };
        var to = new Target { To = To.Cust, I = 0 };
        var cold = new List<Item> { Bung("beancream", 0), Bung("cornbean", 25) };   // 하나가 30초 지나 온기 0.33
        Assert.That(d.CanDrop(to, bag, cold), Is.False);
        d.Bags[0] = cold;
        Assert.That(d.BagFits(0), Is.False);   // 식은 게 든 봉투로는 말풍선이 두근거리지 않음

        var warm = new List<Item> { Bung("beancream", 30), Bung("cornbean", 30) };
        Assert.That(d.CanDrop(to, bag, warm), Is.True);
        int money = d.P.Save.money;
        d.Put(to, bag, warm);
        Assert.That(d.Earned, Is.EqualTo(2 * (230 + 210)));   // 보통 값(온기 +30%, 10원 반올림) × 2
        Assert.That(d.LastTip, Is.EqualTo(180));   // 팁은 평론가 값 880 기준 (바로 건넴 = 20%)
        Assert.That(d.P.Save.money, Is.EqualTo(money + 880 + 180));
        Assert.That(d.P.Save.Here.critic, Is.True);
        Assert.That(d.CriticPassed, Is.True);
        Assert.That(new Day(d.P).CriticDue, Is.False);
    }

    // ── 날이 갈수록 어려워짐 ──

    [Test]
    public void Ramp_StepsAndOrderMix()
    {
        Assert.That(Day.RampStep(0), Is.Zero);
        Assert.That(Day.RampStep(2), Is.Zero);
        Assert.That(Day.RampStep(3), Is.EqualTo(1));
        Assert.That(Day.RampStep(15), Is.EqualTo(5));
        Assert.That(Day.RampStep(99), Is.EqualTo(5));
        Assert.That(Day.RampOrder(0), Is.EqualTo(new[] { 55, 30, 12, 3 }));
        Assert.That(Day.RampOrder(5), Is.EqualTo(new[] { 35, 30, 22, 13 }));

        var p = new Progress(SaveData.New());
        p.Save.Here.days = 15;
        var d = new Day(p);
        Assert.That(d.Order, Is.EqualTo(new[] { 35, 30, 22, 13 }));
        Assert.That(d.TwoKinds, Is.EqualTo(0.45f).Within(1e-5));
        Assert.That(d.Interval, Is.EqualTo(9 * System.Math.Pow(0.94, 5)).Within(1e-4));
    }

    // ── 시장 ──

    [Test]
    public void Front_8And10Slots()
    {
        Assert.That(Day.FrontOf(7), Is.EqualTo(new[] { 3, 2, 4, 1, 5, 0, 6 }));   // 골목
        Assert.That(Day.FrontOf(8), Is.EqualTo(new[] { 4, 3, 5, 2, 6, 1, 7, 0 }));
        Assert.That(Day.FrontOf(10), Is.EqualTo(new[] { 5, 4, 6, 3, 7, 2, 8, 1, 9, 0 }));
    }

    [Test]
    public void Market_ReadsWithoutErrors()
    {
        Load(Market);
        Assert.That(Config.RegionName, Is.EqualTo("시장"));
        Assert.That(Config.MoldTotal, Is.EqualTo(10));
        Assert.That(Config.MoldStartOpen, Is.EqualTo(6));
        Assert.That(Config.StartMoney, Is.EqualTo(300));
        Assert.That(Config.CustomerInterval, Is.EqualTo(8));
        Assert.That(Config.Stars, Is.EqualTo(new[] { 400, 1000, 1700 }));
        Assert.That(Config.MenuIds, Has.Length.EqualTo(7));
        Assert.That(Config.Upgrades, Has.Length.EqualTo(34));
        Assert.That(Config.Missions, Has.Length.EqualTo(10));
        Assert.That(Config.CriticKinds, Is.EqualTo(3));
        Assert.That(Config.NextRegionGoal, Is.EqualTo(5000));
        Assert.That(Config.MoveRewardGem, Is.EqualTo(50));
    }

    [Test]
    public void Market_MoldSixToTen()
    {
        Load(Market);
        var s = SaveData.New();
        s.region = Market;
        var d = new Day(new Progress(s));
        Assert.That(Day.N, Is.EqualTo(10));
        Assert.That(d.Slots.Count(x => x.St == "empty"), Is.EqualTo(6));
        Assert.That(Enumerable.Range(0, 10).Where(i => d.Slots[i].St == "empty"), Is.EqualTo(new[] { 2, 3, 4, 5, 6, 7 }));
        s.bought.AddRange(new[] { "mk_slot7", "mk_slot8", "mk_slot9", "mk_slot10" });
        Assert.That(new Day(new Progress(s)).Slots.All(x => x.St == "empty"));
    }

    [Test]
    public void Map_ReadsOrderAndReadiness()
    {
        var g = GameData.Read(Fixtures.Numbers(), Fixtures.Resources());
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Config.Map.Select(m => m.id), Is.EqualTo(new[] { Alley, Market, "region03_station", "region04_ski" }));
        Assert.That(Config.Map[2].name, Is.EqualTo("역 앞"));
        Assert.That(Config.RegionUpgrades, Is.EqualTo(new Dictionary<string, int> { [Alley] = 13, [Market] = 34 }));   // 수치 칸이 없는 지역 = 준비 중
        Assert.That(Config.CriticArriveAfter, Is.EqualTo(20));
        Assert.That(Config.RampEveryDays, Is.EqualTo(3));
    }

    [Test]
    public void Error_MoldOver12()
    {
        var g = GameData.Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "7,moldMaxSlots,7,", "7,moldMaxSlots,13,"), Fixtures.Resources());
        Assert.That(g.Errors, Has.Some.Contains("moldMaxSlots").And.Contains("12"));
    }
}
