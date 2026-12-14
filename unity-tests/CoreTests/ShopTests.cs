// 상점 (docs/dev/2026-12-14-shop.md 1 · 2 · 4절): 시트 Shop 탭 읽기 · 저장 · 받기 (Progress.Grant) · 빨간 점
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class ShopTests
{
    const string Today = "2026-12-14", Tomorrow = "2026-12-15";

    [TearDown]
    public void Restore() { Config.Reset(); GameRes.Current = null; }

    static GameData Read(Dictionary<string, string> numbers) { Config.Reset(); return GameData.Read(numbers, Fixtures.Resources()); }
    static Dictionary<string, string> Edit(string old, string @new) => Fixtures.Edit(Fixtures.Numbers(), "Shop", old, @new);
    static ShopDef P(string id) => Config.Shop.First(s => s.Id == id);

    static Progress With(int tutorial = Tutorial.Done)
    {
        var s = SaveData.New();
        s.tutorial = tutorial;
        return new Progress(s);
    }

    // ── 시트 ──

    [Test]
    public void Read_RowsInOrder()
    {
        var g = Read(Fixtures.Numbers());
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Config.Shop.Select(s => s.Id), Is.EqualTo(new[] { "starter", "freegem", "gem_s", "gem_m", "gem_l", "bungeomask", "noads" }));
        Assert.That(Config.Shop.Select(s => s.Type), Is.EqualTo(new[] { "pack", "ad", "gems", "gems", "gems", "outfit", "noads" }));
        var st = P("starter");
        Assert.That((st.Name, st.Price, st.Gems, st.Outfit, st.Once, st.PerDay, st.Tag), Is.EqualTo(("초보자 패키지", 1500, 300, "apron", true, 0, 600)));
        var ad = P("freegem");
        Assert.That((ad.Price, ad.Gems, ad.Outfit, ad.Once, ad.PerDay, ad.Tag), Is.EqualTo((0, 5, (string)null, false, 3, 0)));
        var gl = P("gem_l");
        Assert.That((gl.Price, gl.Gems, gl.Once, gl.PerDay, gl.StoreId), Is.EqualTo((11000, 700, false, 0, "fox_gem_700")));
        Assert.That((P("bungeomask").Outfit, P("bungeomask").Once), Is.EqualTo(("bungeomask", true)));
    }

    [TestCase("S03,gem_s,보석 조금,gems,", "S03,gem_s,보석 조금,coins,", "Type")]
    [TestCase("광고 보고 보석,ad,0,", "광고 보고 보석,ad,100,", "Price")]
    [TestCase("보석 조금,gems,1200,", "보석 조금,gems,0,", "Price")]
    [TestCase("보석 조금,gems,1200,", "보석 조금,gems,-,", "Price")]
    [TestCase("gems,1200,60,", "gems,1200,-5,", "Gems")]
    [TestCase("pack,1500,300,apron,", "pack,1500,300,cape,", "Outfit")]
    [TestCase("outfit,3300,0,bungeomask,", "outfit,3300,0,-,", "Outfit")]
    [TestCase("300,apron,once,", "300,apron,twice,", "Limit")]
    [TestCase("ad,0,5,-,day:3,", "ad,0,5,-,day:0,", "Limit")]
    [TestCase("apron,once,600,", "apron,once,many,", "Tag")]
    [TestCase("S05,gem_l,보석 상자,gems,", "S05,gem_l,보석 상자,noads,", "noads")]
    public void Read_BadRow_Error(string old, string bad, string word)
    {
        var g = Read(Edit(old, bad));
        Assert.That(g.Errors, Has.Some.Contains("Shop").And.Contains(word));
    }

    [Test]
    public void ShopRowChanged_NotUnusedWarning()
    {
        var old = Read(Fixtures.Numbers());
        var g = Read(Edit("보석 조금,gems,1200,60,", "보석 조금,gems,1200,70,"));
        Assert.That(g.Errors, Is.Empty);
        var ch = g.Changes(old);
        Assert.That(ch, Has.Some.Contains("gem_s / Gems : 60 → 70"));
        Assert.That(g.Warnings, Has.None.Contains("지금 게임이 쓰지 않는 값"));
    }

    [Test]
    public void Resources_GemArtFileMissing_Error()
    {
        Config.Reset();
        var g = GameData.Read(Fixtures.Numbers(), Fixtures.Resources(), f => !f.EndsWith("shop_gem_m.png"));
        Assert.That(g.Errors, Has.Some.Contains("gem_m").And.Contains("art/ui/shop/shop_gem_m.png"));
    }

    // ── 저장 ──

    [Test]
    public void NewSave_NothingBought()
    {
        var p = With();
        Assert.That(p.Save.shop, Is.Empty);
        Assert.That(p.Save.freeUsed, Is.EqualTo(0));
        Assert.That(p.NoAds, Is.False);
    }

    [Test]
    public void Sanitize_FixesShop_KeepsUnknownKeys()
    {
        var s = SaveData.New();
        s.shop = null;
        s.freeUsed = -2;
        s.Sanitize();
        Assert.That(s.shop, Is.Empty);
        Assert.That(s.freeUsed, Is.EqualTo(0));
        s.shop.Add("gone");
        s.Sanitize();
        Assert.That(s.shop, Is.EqualTo(new[] { "gone" }));
    }

    // ── 받기 ──

    [Test]
    public void Starter_GemsOutfitWorn_OnlyOnce()
    {
        var p = With(Tutorial.DayDone);
        Assert.That(p.ShopShows(P("starter")), Is.True);
        Assert.That(p.Grant(P("starter"), Today), Is.True);
        Assert.That((p.Save.gems, p.Save.outfit), Is.EqualTo((300, "apron")));
        Assert.That(p.Owns("apron"), Is.True);
        Assert.That(p.Save.shop, Is.EqualTo(new[] { "starter" }));
        Assert.That(p.ShopShows(P("starter")), Is.False);   // 산 패키지는 목록에서 빠짐
        Assert.That(p.Grant(P("starter"), Today), Is.False);
        Assert.That(p.Save.gems, Is.EqualTo(300));
    }

    [Test]
    public void Starter_HiddenBeforeFirstReceipt()
    {
        var p = With(0);
        Assert.That(p.ShopShows(P("starter")), Is.False);
        Assert.That(p.Grant(P("starter"), Today), Is.False);
        Assert.That((p.Save.gems, p.Save.outfit), Is.EqualTo((0, "scarf")));
        Assert.That(p.ShopShows(P("gem_s")), Is.True);
    }

    [Test]
    public void Gems_AnyTimes()
    {
        var p = With();
        for (int i = 0; i < 3; i++) Assert.That(p.Grant(P("gem_s"), Today), Is.True);
        Assert.That(p.Save.gems, Is.EqualTo(180));
        Assert.That(p.Save.shop, Is.Empty);
    }

    [Test]
    public void Outfit_WornOnce_OwnedShowsOwned()
    {
        var p = With();
        Assert.That(p.Bought(P("bungeomask")), Is.False);
        Assert.That(p.Grant(P("bungeomask"), Today), Is.True);
        Assert.That((p.Save.outfit, p.Owns("bungeomask"), p.Bought(P("bungeomask"))), Is.EqualTo(("bungeomask", true, true)));
        Assert.That(p.Grant(P("bungeomask"), Today), Is.False);
        Assert.That(p.Save.outfits.Count(o => o == "bungeomask"), Is.EqualTo(1));
    }

    [Test]
    public void NoAds_Once()
    {
        var p = With();
        Assert.That(p.Grant(P("noads"), Today), Is.True);
        Assert.That(p.NoAds, Is.True);
        Assert.That(p.Grant(P("noads"), Today), Is.False);
        Assert.That(p.Save.gems, Is.EqualTo(0));
    }

    [Test]
    public void Ad_ThreeADay_RefillsNextDay()
    {
        var p = With();
        var ad = P("freegem");
        Assert.That(p.DayLeft(ad, Today), Is.EqualTo(3));
        for (int i = 0; i < 3; i++) Assert.That(p.Grant(ad, Today), Is.True);
        Assert.That((p.Save.gems, p.DayLeft(ad, Today)), Is.EqualTo((15, 0)));
        Assert.That(p.Grant(ad, Today), Is.False);
        Assert.That(p.Save.gems, Is.EqualTo(15));

        Assert.That(p.DayLeft(ad, Tomorrow), Is.EqualTo(3));   // 폰 날짜가 넘어가면 다시 3/3
        Assert.That(p.Grant(ad, Tomorrow), Is.True);
        Assert.That((p.Save.freeDay, p.Save.freeUsed, p.Save.gems), Is.EqualTo((Tomorrow, 1, 20)));
    }

    [Test]
    public void NewDay_ResetsOnlyOnChange()
    {
        var p = With();
        p.Grant(P("freegem"), Today);
        Assert.That(p.NewDay(Today), Is.False);
        Assert.That(p.Save.freeUsed, Is.EqualTo(1));
        Assert.That(p.NewDay(Tomorrow), Is.True);
        Assert.That((p.Save.freeDay, p.Save.freeUsed), Is.EqualTo((Tomorrow, 0)));
    }

    // ── 빨간 점: 오늘 무료 보석이 남음, 또는 첫 영수증 뒤 초보자 패키지를 안 삼 ──

    [Test]
    public void Dot_FreeGemsLeft_OrStarterNotBought()
    {
        var p = With(0);
        Assert.That(p.ShopDot(Today), Is.True);
        for (int i = 0; i < 3; i++) p.Grant(P("freegem"), Today);
        Assert.That(p.ShopDot(Today), Is.False);
        p.Save.tutorial = Tutorial.DayDone;
        Assert.That(p.ShopDot(Today), Is.True);
        p.Grant(P("starter"), Today);
        Assert.That(p.ShopDot(Today), Is.False);
        Assert.That(p.ShopDot(Tomorrow), Is.True);
    }
}
