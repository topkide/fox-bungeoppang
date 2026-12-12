using NUnit.Framework;

public class ConfigTests
{
    [Test]
    public void RegionBgm_CurrentRegionHasTrack()
    {
        Assert.That(Config.Region, Is.EqualTo("region01_alley"));
        Assert.That(Config.RegionBgm[Config.Region], Is.EqualTo("audio/bgm/bgm_region01_alley"));
    }
}
