using BepInEx.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>The spatial voice's settings: off by default, and kept on disk.</summary>
    [TestClass]
    public sealed class ModSettingsSpeechTests : ModSettingsFixture
    {
        [TestMethod]
        public void TheSpatialVoiceIsOffByDefault()
        {
            BindTemporaryConfig();

            Assert.IsFalse(ModSettings.SpatialVoice);
            Assert.AreEqual(string.Empty, ModSettings.SpatialVoiceName);
            Assert.AreEqual(ModSettings.SpatialVoiceRateDefault, ModSettings.SpatialVoiceRate);
            Assert.AreEqual(ModSettings.SpatialVoiceBoostMinimum, ModSettings.SpatialVoiceBoost);
            Assert.AreEqual(ModSettings.SpatialCueStrengthDefault, ModSettings.SpatialRearCue);
        }

        [TestMethod]
        public void TheSpatialVoiceSettingsRoundTripThroughTheFile()
        {
            BindTemporaryConfig();
            ModSettings.SetSpatialVoice(true);
            ModSettings.SetSpatialVoiceName("Microsoft Zira");
            ModSettings.SetSpatialVoiceRate(70);
            ModSettings.SetSpatialVoiceVolume(80);
            ModSettings.SetSpatialVoiceBoost(250);
            ModSettings.SetSpatialRearCue(0);
            ModSettings.SetSpatialElevationCue(40);

            ModSettings.Reset();
            ModSettings.Bind(new ConfigFile(ConfigPath, saveOnInit: false));

            Assert.IsTrue(ModSettings.SpatialVoice);
            Assert.AreEqual("Microsoft Zira", ModSettings.SpatialVoiceName);
            Assert.AreEqual(70, ModSettings.SpatialVoiceRate);
            Assert.AreEqual(80, ModSettings.SpatialVoiceVolume);
            Assert.AreEqual(250, ModSettings.SpatialVoiceBoost);
            Assert.AreEqual(0, ModSettings.SpatialRearCue);
            Assert.AreEqual(40, ModSettings.SpatialElevationCue);
        }
    }
}
