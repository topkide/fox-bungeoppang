using NUnit.Framework;

public class ConfigTests
{
    [Test]
    public void RegionBgm_CurrentRegionHasTrack()
    {
        Assert.That(Config.Region, Is.EqualTo("region01_alley"));
        Assert.That(GameRes.Bgm(Config.Region), Is.EqualTo("audio/bgm/bgm_region01_alley"));   // 리소스 표가 없을 때도 (이름 규칙)
    }
}
