using NUnit.Framework;
using Restory;

public class AudioCapTests
{
    [Test]
    public void audio_volumes_are_capped()
    {
        Assert.AreEqual(0.45f, AudioManager.MaxSfxVolume, 0.001f);
        Assert.AreEqual(0.32f, AudioManager.MaxMusicVolume, 0.001f);
        Assert.AreEqual(0.6f, AudioManager.SfxMultiplier, 0.001f);
        Assert.AreEqual(0.06f, AudioManager.SfxCooldown, 0.001f);
    }
}
