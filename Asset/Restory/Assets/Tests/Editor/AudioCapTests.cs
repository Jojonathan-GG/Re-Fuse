using NUnit.Framework;
using Restory;
using UnityEngine;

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

    [Test]
    public void runtime_setters_are_capped()
    {
        var go = new GameObject("AudioTest");
        var audio = go.AddComponent<AudioManager>();
        audio.SetSfxVolume(1f);
        audio.SetMusicVolume(1f);
        Assert.AreEqual(AudioManager.MaxSfxVolume, audio.SfxVolume, 0.001f);
        Assert.AreEqual(AudioManager.MaxMusicVolume, audio.MusicVolume, 0.001f);
        Object.DestroyImmediate(go);
    }
}
