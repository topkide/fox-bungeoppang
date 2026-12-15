// 광고 (docs/dev/2026-12-15-ads.md 0 · 1 · 2 · 3절): 시트 Sub:Ads · 저장 · 광고 보상 ×2 규칙과 곱하는 자리 · 전면 광고 판 수
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class AdsTests
{
    const string Today = "2026-12-15", Tomorrow = "2026-12-16";
    const long T0 = 1_800_000_000;   // 시계 시작 (UTC 초)

    [TearDown]
    public void Restore() { Config.Reset(); GameRes.Current = null; }

    static GameData Read(Dictionary<string, string> numbers) { Config.Reset(); return GameData.Read(numbers, Fixtures.Resources()); }
    const string AdsRow2 = "2,bannerPosition,top,배너 광고 위치,top = 화면 위쪽. [미정] 굽기 화면에도 띄울지";
    static Dictionary<string, string> WithAds(params string[] rows) =>
        Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", AdsRow2, AdsRow2 + "\n" + string.Join("\n", rows));

    static Progress At(long now, SaveData s = null)
    {
        var p = new Progress(s ?? SaveData.New());
        p.Clock = () => now;
        return p;
    }

    // ── 시트 ──

    [Test]
    public void Read_NewKeysMissing_Defaults()
    {
        var g = Read(Fixtures.Numbers());
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That((Config.InterstitialEvery, Config.BoostMinutes, Config.BoostCustomerMul, Config.BoostPriceAdd, Config.BoostPerDay, Config.BoostMaxMinutes),
            Is.EqualTo((5, 30, 2f, 0.5f, 5, 60)));
    }

    [Test]
    public void Read_AdsValues()
    {
        var g = Read(WithAds("3,boostMinutes,20,,", "4,boostCustomerMul,1.5,,", "5,boostPriceAdd,0.3,,", "6,boostPerDay,3,,", "7,boostMaxMinutes,40,,"));
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That((Config.BoostMinutes, Config.BoostCustomerMul, Config.BoostPriceAdd, Config.BoostPerDay, Config.BoostMaxMinutes), Is.EqualTo((20, 1.5f, 0.3f, 3, 40)));
    }

    [TestCase("4,boostCustomerMul,0,,", "boostCustomerMul")]
    [TestCase("5,boostPriceAdd,-0.1,,", "boostPriceAdd")]
    [TestCase("3,boostMinutes,0,,", "boostMinutes")]
    [TestCase("6,boostPerDay,1.5,,", "boostPerDay")]
    public void Read_BadAds_Error(string row, string key)
    {
        var g = Read(WithAds(row));
        Assert.That(g.Errors, Has.Some.Contains(key));
    }

    [Test]
    public void Read_InterstitialZero_Error()
    {
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "1,interstitialEvery,5,", "1,interstitialEvery,0,"));
        Assert.That(g.Errors, Has.Some.Contains("interstitialEvery"));
    }

    // ── 저장 ──

    [Test]
    public void Sanitize_ClampsBadValues()
    {
        var s = SaveData.New();
        s.boostUsed = -2; s.adDays = -1; s.boostEnd = long.MaxValue / 2;
        s.Sanitize();
        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        Assert.That((s.boostUsed, s.adDays), Is.EqualTo((0, 0)));
        Assert.That(s.boostEnd, Is.InRange(now + 3600 - 5, now + 3600 + 5));   // 폰 시계를 되돌렸으면 최대 60분까지만
    }

    // ── 광고 보상 ×2 규칙 ──

    [Test]
    public void Boost_First_30Minutes()
    {
        var p = At(T0);
        Assert.That(p.Boosted, Is.False);
        Assert.That(p.CanBoost(Today));
        Assert.That(p.Boost(Today));
        Assert.That(p.Save.boostEnd, Is.EqualTo(T0 + 1800));
        Assert.That((p.Boosted, p.BoostLeftSec, p.Save.boostDay, p.Save.boostUsed, p.BoostLeftToday(Today)), Is.EqualTo((true, 1800, Today, 1, 4)));
    }

    [Test]
    public void Boost_WhileOn_AddsUpTo60_ThenGray()
    {
        long now = T0;
        var p = At(0);
        p.Clock = () => now;
        p.Boost(Today);
        now += 600;                     // 20분 남음
        Assert.That(p.Boost(Today));    // +30분 → 50분
        Assert.That(p.BoostLeftSec, Is.EqualTo(3000));
        Assert.That(p.Boost(Today));    // +30분이지만 최대 60분
        Assert.That(p.BoostLeftSec, Is.EqualTo(3600));
        Assert.That(p.CanBoost(Today), Is.False);   // 60분 참
        Assert.That(p.Boost(Today), Is.False);
        Assert.That(p.Save.boostUsed, Is.EqualTo(3));
    }

    [Test]
    public void Boost_FivePerDay_NextDayAgain()
    {
        long now = T0;
        var p = At(0);
        p.Clock = () => now;
        for (int i = 0; i < 5; i++) { Assert.That(p.Boost(Today)); now += 3600; }   // 끝난 뒤 다시
        Assert.That((p.BoostLeftToday(Today), p.CanBoost(Today), p.Boost(Today)), Is.EqualTo((0, false, false)));
        Assert.That(p.BoostLeftToday(Tomorrow), Is.EqualTo(5));
        Assert.That(p.Boost(Tomorrow));
        Assert.That((p.Save.boostDay, p.Save.boostUsed), Is.EqualTo((Tomorrow, 1)));
    }

    [Test]
    public void Boost_EndsByRealTime()
    {
        long now = T0;
        var p = At(0);
        p.Clock = () => now;
        p.Boost(Today);
        now += 1799;
        Assert.That((p.Boosted, p.BoostLeftSec), Is.EqualTo((true, 1)));
        now += 1;
        Assert.That((p.Boosted, p.BoostLeftSec, p.BoostPriceMul, p.BoostSpeed), Is.EqualTo((false, 0, 1.0, 1f)));
    }

    [Test]
    public void Boost_SharedAcrossRegions()
    {
        var p = At(T0);
        p.Boost(Today);
        p.Save.region = "region02_market";
        _ = p.Save.Here;
        Assert.That(p.Boosted);
    }

    // ── 곱하는 자리 ──

    static Day BoostDay(bool on, params string[] bought)
    {
        var s = SaveData.New();
        s.bought.AddRange(bought);
        var p = At(T0, s);
        if (on) p.Boost(Today);
        return new Day(p);
    }

    static int SellOne(Day d, string batter, string fill, float warmth)
    {
        d.T = 100;
        var it = new Item { Batter = batter, Fill = new List<string> { fill }, Made = d.T - (1 - warmth) * Config.WarmCoolTime };
        d.Cust[0] = new Customer { Animal = "cat", Order = new List<OrderLine> { new OrderLine { Menu = Names.MenuOf(batter, it.Fill), N = 1 } } };
        return d.Sell(0, new List<Item> { it });
    }

    [Test]
    public void Sell_Boosted_PricePlusHalf()
    {
        Assert.That(SellOne(BoostDay(false), "flour", "redbean", 0), Is.EqualTo(100));
        Assert.That(SellOne(BoostDay(true), "flour", "redbean", 0), Is.EqualTo(150));
        // 강화 +10% · 따끈함 +30% · 와 곱함: 100 × 1.1 × 1.3 × 1.5 = 214.5 → 210
        Assert.That(SellOne(BoostDay(true, "p_redbean1"), "flour", "redbean", 1), Is.EqualTo(210));
    }

    [Test]
    public void Spawn_Boosted_HalfInterval()
    {
        float Next(bool on)
        {
            var d = BoostDay(on);
            d.Rnd = () => 0.5;
            d.SpawnIn = 0;
            d.Advance(0.01f);
            return d.SpawnIn;
        }
        Assert.That(Next(true), Is.EqualTo(Next(false) / 2).Within(1e-4));
    }

    [Test]
    public void CasePrice_Boosted()
    {
        var p = At(T0);
        Assert.That(p.CasePrice("redbean"), Is.EqualTo(80));
        p.Boost(Today);
        Assert.That(p.CasePrice("redbean"), Is.EqualTo(120));
    }

    [Test]
    public void TownServe_Boosted_HalfInterval()
    {
        var p = At(T0);
        p.Boost(Today);
        var t = new Town { Started = true, SpawnIn = 999, ServeIn = 0.01f, Rnd = () => 0.5, P = p };
        t.Tick(0.02f, 0);
        Assert.That(t.ServeIn, Is.EqualTo(6.5f / 2).Within(0.02));   // 5~8초 (Rnd 0.5 → 6.5초) ÷ 2
    }

    // ── 전면 광고 판 수 ──

    [Test]
    public void Finish_CountsAdDays_NotTutorialDay()
    {
        var s = SaveData.New();
        s.tutorial = 0;
        var p = new Progress(s);
        var tut = new Tutorial(s);
        tut.On("enter");
        new Day(p, tut).Finish();
        Assert.That(s.adDays, Is.EqualTo(0));
        new Day(p).Finish();
        new Day(p).Finish();
        Assert.That(s.adDays, Is.EqualTo(2));
    }

    [Test]
    public void AdDue_EveryFifth_NotWithNoAds()
    {
        var p = At(T0);
        var due = Enumerable.Range(1, 10).Where(n => { p.Save.adDays = n; return p.AdDue; }).ToArray();
        Assert.That(due, Is.EqualTo(new[] { 5, 10 }));
        p.Save.adDays = 0;
        Assert.That(p.AdDue, Is.False);
        p.Save.shop.Add("noads");
        p.Save.adDays = 5;
        Assert.That(p.AdDue, Is.False);
    }
}
