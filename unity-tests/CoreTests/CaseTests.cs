// 진열장 판매 (docs/dev/2026-12-15-display-case.md 0 ~ 3절): 시트 Sub:Case · 지역 저장 case · 영업 끝 진열대 → 진열장 · 메인에서 하나씩 팔기
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class CaseTests
{
    [TearDown]
    public void Restore() => Config.Reset();

    static GameData Read(Dictionary<string, string> numbers) { Config.Reset(); return GameData.Read(numbers, Fixtures.Resources()); }
    static Dictionary<string, string> Edit(string old, string @new) => Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", old, @new);

    static void ErrorHas(GameData g, params string[] parts) =>
        Assert.That(g.Errors.Any(e => parts.All(e.Contains)), "오류에 " + string.Join(" · ", parts) + "이(가) 없음: " + string.Join(" | ", g.Errors));

    static Day NewDay(params string[] caseNow)
    {
        var s = SaveData.New();
        s.Here.@case.AddRange(caseNow);
        return new Day(new Progress(s));
    }

    static Item It(string batter, params string[] fills) => new Item { Batter = batter, Fill = fills.ToList() };

    // 저절로 주민이 나오거나 받지 않는 마을 + 줄 맨 앞에 선 주민 하나
    static Town Front(Progress p)
    {
        var t = new Town { Started = true, SpawnIn = 999, ServeIn = 999, Rnd = () => 0.5, P = p };
        t.Add("cat", Town.Qx, Town.Qy, -1).Slot = 0;
        return t;
    }

    // ── 시트 ──

    [Test]
    public void Read_CaseValues()
    {
        var g = Read(Edit("1,caseMax,12,", "1,caseMax,10,"));
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Config.CaseMax, Is.EqualTo(10));
        Assert.That(Config.CaseRate, Is.EqualTo(0.8f));
    }

    [TestCase("2,caseRate,0.8,", "2,caseRate,0,", "caseRate")]
    [TestCase("2,caseRate,0.8,", "2,caseRate,1.2,", "caseRate")]
    [TestCase("1,caseMax,12,", "1,caseMax,-1,", "caseMax")]
    [TestCase("1,caseMax,12,", "1,caseMax,2.5,", "caseMax")]
    public void Read_BadCase_Error(string old, string @new, string key) => ErrorHas(Read(Edit(old, @new)), "Case", key);

    [Test]
    public void Read_CaseRateOne_Ok() => Assert.That(Read(Edit("2,caseRate,0.8,", "2,caseRate,1,")).Errors, Is.Empty);

    // ── 저장 ──

    [Test]
    public void Sanitize_NullCase_Empty()
    {
        var s = SaveData.New();
        s.Here.@case = null;
        s.Sanitize();
        Assert.That(s.Here.@case, Is.Empty);
    }

    [Test]
    public void Case_SeparatePerRegion()
    {
        var s = SaveData.New();
        s.Here.@case.Add("redbean");
        s.region = "region02_market";
        Assert.That(s.Here.@case, Is.Empty);
        s.region = Config.FirstRegion;
        Assert.That(s.Here.@case, Is.EqualTo(new[] { "redbean" }));
    }

    // ── 영업 끝: 진열대 → 진열장 ──

    [Test]
    public void Finish_ShelfToCase_InLaneOrder_BagsAndMoldsStillWaste()
    {
        var d = NewDay();
        d.Shelf[0].Add(It("flour", "redbean"));
        d.Shelf[0].Add(It("flour", "redbean"));
        d.Shelf[2].Add(It("flour", "custard"));
        d.Bags[0].Add(It("flour", "redbean"));
        d.Slots[4] = new MoldSlot { St = "cookA", Batter = "flour", Fill = new List<string> { "redbean" } };

        d.Finish();

        Assert.That(d.P.Save.Here.@case, Is.EqualTo(new[] { "redbean", "redbean", "custard" }));
        Assert.That(d.ToCase, Is.EqualTo(3));
        Assert.That(d.WasteN, Is.EqualTo(2));
        Assert.That(d.WasteCost, Is.EqualTo(35 + 35));
    }

    [Test]
    public void Finish_CaseFull_RestIsWaste()
    {
        var d = NewDay(Enumerable.Repeat("custard", 10).ToArray());
        for (int i = 0; i < 3; i++) d.Shelf[0].Add(It("flour", "redbean"));

        d.Finish();

        Assert.That(d.P.Save.Here.@case.Count, Is.EqualTo(12));
        Assert.That(d.P.Save.Here.@case.Skip(10), Is.EqualTo(new[] { "redbean", "redbean" }), "먼저 들어온 것이 앞");
        Assert.That(d.ToCase, Is.EqualTo(2));
        Assert.That(d.WasteN, Is.EqualTo(1));
    }

    [Test]
    public void Finish_NotAMenu_IsWaste()
    {
        var d = NewDay();
        d.Shelf[0].Add(It("corn", "custard"));   // 이 지역 메뉴에 없는 조합
        d.Finish();
        Assert.That(d.P.Save.Here.@case, Is.Empty);
        Assert.That(d.ToCase, Is.EqualTo(0));
        Assert.That(d.WasteN, Is.EqualTo(1));
    }

    // ── 메인에서 팔기 ──

    [Test]
    public void Serve_SellsFrontOfCase_80Percent_MoneyOnly()
    {
        var p = new Progress(SaveData.New());
        p.Save.Here.@case.AddRange(new[] { "redbean", "custard" });
        int money = p.Save.money, missionN = p.Save.Here.missionN, stars = p.Save.Here.stars;
        var sold = new List<(string, int)>();
        var t = Front(p);
        t.Sold = (k, price) => sold.Add((k, price));

        t.ServeFront();

        Assert.That(sold, Is.EqualTo(new[] { ("redbean", 80) }));
        Assert.That(p.Save.money, Is.EqualTo(money + 80));
        Assert.That(p.Save.Here.@case, Is.EqualTo(new[] { "custard" }));
        Assert.That(p.Save.Here.missionN, Is.EqualTo(missionN));
        Assert.That(p.Save.Here.stars, Is.EqualTo(stars));
        Assert.That(t.Baking, Is.EqualTo(1.1f));
    }

    [Test]
    public void CasePrice_UpgradeAndOutfit_RoundedOnceAtEnd()
    {
        var s = SaveData.New();
        s.bought.Add("p_redbean1");
        s.outfits.Add("knithat");
        s.outfit = "knithat";
        Assert.That(new Progress(s).CasePrice("redbean"), Is.EqualTo(100));   // 100 × 1.1 × 1.08 × 0.8 = 95.04 → 100
    }

    [Test]
    public void Serve_EmptyCase_NoMoney_StillServes()
    {
        var p = new Progress(SaveData.New());
        int money = p.Save.money;
        bool fired = false;
        var t = Front(p);
        t.Sold = (k, price) => fired = true;

        t.ServeFront();

        Assert.That(fired, Is.False);
        Assert.That(p.Save.money, Is.EqualTo(money));
        Assert.That(t.Baking, Is.EqualTo(1.1f));
    }

    [Test]
    public void Serve_NoFrontResident_KeepsCase()
    {
        var p = new Progress(SaveData.New());
        p.Save.Here.@case.Add("redbean");
        var t = new Town { Started = true, SpawnIn = 999, ServeIn = 999, Rnd = () => 0.5, P = p };
        t.ServeFront();
        Assert.That(p.Save.Here.@case, Is.EqualTo(new[] { "redbean" }));
    }

    [Test]
    public void Serve_UnknownKeySkippedAndRemoved()
    {
        var p = new Progress(SaveData.New());
        p.Save.Here.@case.AddRange(new[] { "gone", "custard" });
        int money = p.Save.money;
        Front(p).ServeFront();
        Assert.That(p.Save.Here.@case, Is.Empty);
        Assert.That(p.Save.money, Is.EqualTo(money + 100));   // 슈크림 130 × 0.8 = 104 → 100
    }
}
