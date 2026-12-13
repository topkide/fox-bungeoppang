using NUnit.Framework;

public class GameResTests
{
    [Test]
    public void Path_FindsByTabKeyState()
    {
        var r = GameRes.Read(Fixtures.Resources());
        Assert.That(r.Errors, Is.Empty);
        Assert.That(r.Get("Customer", "rabbit", "happy"), Is.EqualTo("characters/customers/char_cust_rabbit_happy"));
        Assert.That(r.Get("Background", "region01_alley", "phone"), Is.EqualTo("backgrounds/region01_alley/bg_region01_alley_phone"));
        Assert.That(r.Get("Sound", "region01_alley"), Is.EqualTo("audio/bgm/bgm_region01_alley"));
        Assert.That(r.Get("Sound", "tap"), Is.EqualTo("audio/sfx/sfx_tap"));
    }

    [Test]
    public void Path_SameKeyDifferentStateAreDifferentFiles()
    {
        var r = GameRes.Read(Fixtures.Resources());
        Assert.That(r.Get("Bungeoppang", "strawberry", "body"), Is.EqualTo("props/bungeoppang/prop_bung_body_strawberry"));
        Assert.That(r.Get("Bungeoppang", "strawberry", "stamp"), Is.EqualTo("props/bungeoppang/prop_bung_stamp_strawberry"));
    }

    [Test]
    public void Path_NullWhenNotInUnity()
    {
        var r = GameRes.Read(Fixtures.Resources());
        Assert.That(r.Get("Bungeoppang", "redbean"), Is.Null);              // bungCombo: localPath -
        Assert.That(r.Get("Background", "region01_alley", "original"), Is.Null);   // bgSource
        Assert.That(r.Get("Sound", "region03_station"), Is.Null);           // FileName -
        Assert.That(r.Get("Customer", "fox", "happy"), Is.Null);            // 없는 줄
    }

    [Test]
    public void Read_UnknownPathNameIsError()
    {
        var tabs = Fixtures.Edit(Fixtures.Resources(), "Customer", "C01,rabbit,happy,토끼 손님 기쁨,,customer,", "C01,rabbit,happy,토끼 손님 기쁨,,customers,");
        var r = GameRes.Read(tabs);
        Assert.That(r.Errors, Has.Some.Contains("Customer").And.Contains("rabbit").And.Contains("customers"));
    }

    [Test]
    public void Read_DuplicateKeyStateIsError()
    {
        var tabs = Fixtures.Edit(Fixtures.Resources(), "Customer", "C01,rabbit,angry,", "C01,rabbit,happy,");
        var r = GameRes.Read(tabs);
        Assert.That(r.Errors, Has.Some.Contains("Customer").And.Contains("rabbit").And.Contains("happy"));
    }

    [Test]
    public void Helpers_FallBackToNamingRuleWithoutTable()
    {
        GameRes.Current = null;
        Assert.That(GameRes.Body("flour"), Is.EqualTo("props/bungeoppang/prop_bung_body_flour"));
        Assert.That(GameRes.Face("cat", "normal"), Is.EqualTo("characters/customers/char_cust_cat_normal"));
        Assert.That(GameRes.Sfx("tap"), Is.EqualTo("audio/sfx/sfx_tap"));
        Assert.That(GameRes.Bgm("region01_alley"), Is.EqualTo("audio/bgm/bgm_region01_alley"));
        Assert.That(GameRes.Resident("cat", "eat"), Is.EqualTo("characters/residents/char_res_cat_eat"));
    }

    [Test]
    public void Path_FindsResidentPose()
    {
        var r = GameRes.Read(Fixtures.Resources());
        Assert.That(r.Get("Customer", "bear", "walk2"), Is.EqualTo("characters/residents/char_res_bear_walk2"));
    }
}
