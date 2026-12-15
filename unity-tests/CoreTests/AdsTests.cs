// 광고 (docs/dev/2026-12-15-ads.md 0 · 1 · 2 · 3절): 시트 Sub:Ads · 저장 · 광고 보상(가격 +50% · 자동 뒤집기) 규칙과 곱하는 자리 · 전면 광고 판 수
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
        Assert.That((Config.InterstitialEvery, Config.BoostMinutes, Config.BoostFlipDelay, Config.BoostPriceAdd, Config.BoostPerDay, Config.BoostMaxMinutes),
            Is.EqualTo((5, 30, 0.4f, 0.5f, 5, 60)));
    }

    [Test]
    public void Read_AdsValues()
    {
        var g = Read(WithAds("3,boostMinutes,20,,", "4,boostFlipDelay,0.6,,", "5,boostPriceAdd,0.3,,", "6,boostPerDay,3,,", "7,boostMaxMinutes,40,,"));
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That((Config.BoostMinutes, Config.BoostFlipDelay, Config.BoostPriceAdd, Config.BoostPerDay, Config.BoostMaxMinutes), Is.EqualTo((20, 0.6f, 0.3f, 3, 40)));
    }

    [TestCase("4,boostFlipDelay,-0.1,,", "boostFlipDelay")]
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
        Assert.That((p.Boosted, p.BoostLeftSec, p.BoostPriceMul), Is.EqualTo((false, 0, 1.0)));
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
    public void Spawn_Boosted_SameInterval()   // 손님 ×2는 없어짐 (자동 뒤집기로 바뀜)
    {
        float Next(bool on)
        {
            var d = BoostDay(on);
            d.Rnd = () => 0.5;
            d.SpawnIn = 0;
            d.Advance(0.01f);
            return d.SpawnIn;
        }
        Assert.That(Next(true), Is.EqualTo(Next(false)).Within(1e-4));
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
    public void TownServe_Boosted_SameInterval()
    {
        var p = At(T0);
        p.Boost(Today);
        var t = new Town { Started = true, SpawnIn = 999, ServeIn = 0.01f, Rnd = () => 0.5, P = p };
        t.Tick(0.02f, 0);
        Assert.That(t.ServeIn, Is.EqualTo(6.5f).Within(0.02));   // 5~8초 (Rnd 0.5 → 6.5초), 광고 보상과 상관없음
    }

    // ── 자동 뒤집기 (docs/dev/2026-12-15-boost-autoflip.md 2절) ──

    // 칸 i를 한 면 1초로 굽기 시작 (뚜껑 닫은 것처럼)
    static MoldSlot Cook(Day d, int i)
    {
        var s = d.Slots[i];
        s.St = "cookA"; s.P = 0; s.T = 1; s.Batter = "flour"; s.Fill = new List<string> { "redbean" };
        return s;
    }

    static void Run(Day d, int frames) { for (int f = 0; f < frames; f++) d.Advance(0.1f); }

    [Test]
    public void AutoFlip_AfterDelay_AnySlot_NoGlove()
    {
        var d = BoostDay(true);
        int back = Day.Front.Last();   // 앞쪽 3칸이 아님, 장갑도 안 듦
        var s = Cook(d, back);
        Run(d, 10);
        Assert.That((s.St, s.P), Is.EqualTo(("cookA", 1f)));   // 한 면이 다 익음 → 0.4초 기다림
        Run(d, 3);
        Assert.That(s.St, Is.EqualTo("cookA"));
        Assert.That(d.AutoFlipped, Is.Empty);
        Run(d, 2);
        Assert.That((s.St, s.P), Is.EqualTo(("cookB", 0f)));
        Assert.That(d.AutoFlipped, Is.EqualTo(new[] { back }));   // 화면이 읽고 비움
    }

    [Test]
    public void AutoFlip_Off_WithoutBoost()
    {
        var d = BoostDay(false);
        var s = Cook(d, Day.Front[0]);
        Run(d, 20);
        Assert.That(s.St, Is.EqualTo("cookA"));
        Assert.That(d.AutoFlipped, Is.Empty);
    }

    [Test]
    public void AutoFlip_Off_OnTutorialDay()
    {
        var sv = SaveData.New();
        sv.tutorial = 0;
        var p = At(T0, sv);
        p.Boost(Today);
        var tut = new Tutorial(sv);
        tut.On("enter");
        var d = new Day(p, tut);
        var s = Cook(d, Day.Front[0]);
        Run(d, 20);
        Assert.That(s.St, Is.EqualTo("cookA"));
    }

    [Test]
    public void AutoFlip_BoostEndsMidTimer_NoFlip()
    {
        long now = T0;
        var p = At(0);
        p.Clock = () => now;
        p.Boost(Today);
        var d = new Day(p);
        var s = Cook(d, Day.Front[0]);
        Run(d, 11);                         // 다 익고 타이머 0.4초 시작
        now += Config.BoostMinutes * 60;    // 광고 보상이 끝남
        Run(d, 10);
        Assert.That(s.St, Is.EqualTo("cookA"));   // 이제 손으로
    }

    [Test]
    public void AutoFlip_StartsForAlreadyWaitingSlot_WhenBoostTurnsOn()
    {
        var p = At(T0);
        var d = new Day(p);
        var s = Cook(d, Day.Front[0]);
        Run(d, 15);                          // 광고 보상 없이 다 익어 기다림
        Assert.That(s.St, Is.EqualTo("cookA"));
        p.Boost(Today);
        Run(d, 6);
        Assert.That(s.St, Is.EqualTo("cookB"));
    }

    [Test]
    public void HandlePulse_OffWhileBoosted()
    {
        Day Waiting(bool on)
        {
            var d = BoostDay(on);
            var s = Cook(d, Day.Front[0]);
            s.P = 1;
            d.Choose("glove", null);
            return d;
        }
        Assert.That(Waiting(false).HandlePulse(Day.Front[0]), Is.True);
        Assert.That(Waiting(true).HandlePulse(Day.Front[0]), Is.False);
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
