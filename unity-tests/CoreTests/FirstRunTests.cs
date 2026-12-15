// 첫 실행 (docs/dev/2026-12-15-first-run.md 0 · 1 · 2 · 4 · 5절): 시트 Sub:Legal · 저장 · 약관 → 로그인 순서
using System.Collections.Generic;
using NUnit.Framework;

public class FirstRunTests
{
    [TearDown]
    public void Restore() { Config.Reset(); GameRes.Current = null; }

    const string AdsRow2 = "2,bannerPosition,top,배너 광고 위치,top = 화면 위쪽. [미정] 굽기 화면에도 띄울지";
    static Dictionary<string, string> WithLegal(params string[] rows) =>
        Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", AdsRow2, AdsRow2 + "\n,,,,\nSub:Legal,,,,\nNo,Key,Value,설명,비고\n" + string.Join("\n", rows));
    static GameData Read(Dictionary<string, string> numbers) { Config.Reset(); return GameData.Read(numbers, Fixtures.Resources()); }

    [Test]
    public void Read_NoLegal_Defaults()
    {
        var g = Read(Fixtures.Numbers());
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That((Config.TermsUrl, Config.PrivacyUrl, Config.TermsVersion), Is.EqualTo(("", "", 1)));
    }

    [Test]
    public void Read_Legal_DashMeansNoUrl()
    {
        var g = Read(WithLegal("1,termsUrl,-,,", "2,privacyUrl,https://example.com/privacy,,", "3,termsVersion,2,,"));
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That((Config.TermsUrl, Config.PrivacyUrl, Config.TermsVersion), Is.EqualTo(("", "https://example.com/privacy", 2)));
    }

    [TestCase("0")]
    [TestCase("x")]
    public void Read_BadTermsVersion_Error(string v) =>
        Assert.That(Read(WithLegal("1,termsVersion," + v + ",,")).Errors, Has.Some.Contains("termsVersion"));

    [Test]
    public void Sanitize_NullsAndNegative()
    {
        var s = SaveData.New();
        s.login = null; s.account = null; s.terms = -3;
        s.Sanitize();
        Assert.That((s.login, s.account, s.terms), Is.EqualTo(("", "", 0)));
    }

    [Test]
    public void NewSave_NeedsTermsThenLogin()
    {
        var p = new Progress(SaveData.New());
        Assert.That((p.NeedTerms, p.NeedLogin), Is.EqualTo((true, true)));
        p.Agree(true, "2026-12-15");
        Assert.That((p.Save.terms, p.Save.termsDate, p.Save.push, p.Save.pushDate), Is.EqualTo((1, "2026-12-15", true, "2026-12-15")));
        Assert.That((p.NeedTerms, p.NeedLogin), Is.EqualTo((false, true)));
        p.SignIn("guest", null);
        Assert.That((p.Save.login, p.Save.account, p.NeedLogin), Is.EqualTo(("guest", "", false)));
    }

    [Test]
    public void Agree_PushOff_NoPushDateUnlessChanged()
    {
        var p = new Progress(SaveData.New());
        p.Agree(false, "2026-12-15");
        Assert.That((p.Save.push, p.Save.pushDate), Is.EqualTo((false, (string)null)));
        p.Agree(true, "2026-12-20");   // 판이 올라 다시 동의: 바꾼 날만 남김
        Assert.That(p.Save.pushDate, Is.EqualTo("2026-12-20"));
        p.Agree(true, "2026-12-25");
        Assert.That(p.Save.pushDate, Is.EqualTo("2026-12-20"));
    }

    [Test]
    public void TermsVersionUp_AsksTermsOnly()
    {
        var p = new Progress(SaveData.New());
        p.Agree(false, "2026-12-15");
        p.SignIn("google", "dev-google");
        Config.TermsVersion = 2;
        Assert.That((p.NeedTerms, p.NeedLogin), Is.EqualTo((true, false)));
        p.Agree(false, "2026-12-16");
        Assert.That((p.Save.terms, p.Save.login, p.Save.account), Is.EqualTo((2, "google", "dev-google")));
    }

    [Test]
    public void OldSave_KeepsProgress_AsksOnce()
    {
        var s = SaveData.New();
        s.tutorial = 99; s.gems = 1010;
        var p = new Progress(s);
        Assert.That((p.NeedTerms, p.NeedLogin), Is.EqualTo((true, true)));
        p.Agree(false, "2026-12-15");
        p.SignIn("guest", null);
        Assert.That((s.tutorial, s.gems), Is.EqualTo((99, 1010)));
    }
}
