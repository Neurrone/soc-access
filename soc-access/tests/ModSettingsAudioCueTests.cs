using System.IO;
using BepInEx.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Audio.Synth;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class ModSettingsAudioCueTests : ModSettingsFixture
    {
        [TestInitialize]
        public void BindTheConfig()
        {
            BindTemporaryConfig();
        }

        [TestMethod]
        public void EveryCueBindsWithDocumentedDefaults()
        {
            Assert.IsTrue(ModSettings.TileCuesEnabled);
            for (int i = 0; i < CueLibrary.AllCues.Count; i++)
            {
                string key = CueLibrary.AllCues[i].Key;
                Assert.IsTrue(ModSettings.GetCueEnabled(key), key);
                Assert.AreEqual(ModSettings.CueVolumeDefault, ModSettings.GetCueVolume(key), key);
                Assert.AreEqual(ModSettings.CuePitchSemitonesDefault, ModSettings.GetCuePitchSemitones(key), key);
                Assert.AreEqual(ModSettings.CueDurationScaleDefault, ModSettings.GetCueDurationScale(key), key);
            }
        }

        [TestMethod]
        public void CueSettersRoundTripAndClampToRange()
        {
            ModSettings.SetCueEnabled(CueLibrary.TerrainRoad, false);
            ModSettings.SetCueVolume(CueLibrary.TerrainRoad, 65);
            ModSettings.SetCuePitchSemitones(CueLibrary.TerrainRoad, -5);
            ModSettings.SetCueDurationScale(CueLibrary.TerrainRoad, 180);

            Assert.IsFalse(ModSettings.GetCueEnabled(CueLibrary.TerrainRoad));
            Assert.AreEqual(65, ModSettings.GetCueVolume(CueLibrary.TerrainRoad));
            Assert.AreEqual(-5, ModSettings.GetCuePitchSemitones(CueLibrary.TerrainRoad));
            Assert.AreEqual(180, ModSettings.GetCueDurationScale(CueLibrary.TerrainRoad));

            ModSettings.SetCueVolume(CueLibrary.TerrainRoad, 400);
            ModSettings.SetCuePitchSemitones(CueLibrary.TerrainRoad, -99);
            ModSettings.SetCueDurationScale(CueLibrary.TerrainRoad, 5);

            Assert.AreEqual(ModSettings.CueVolumeMaximum, ModSettings.GetCueVolume(CueLibrary.TerrainRoad));
            Assert.AreEqual(ModSettings.CuePitchSemitonesMinimum, ModSettings.GetCuePitchSemitones(CueLibrary.TerrainRoad));
            Assert.AreEqual(ModSettings.CueDurationScaleMinimum, ModSettings.GetCueDurationScale(CueLibrary.TerrainRoad));
        }

        /// <summary>The cue dialog writes every change as the player listens, so Cancel has to be
        /// able to put the whole tuning back. The enabled flag is not the dialog's: it is ticked in
        /// the glossary's table and a cancelled dialog leaves it where it stands.</summary>
        [TestMethod]
        public void SnapshotAndRestorePutTheWholeTuningBack()
        {
            ModSettings.SetCueVolume(CueLibrary.TerrainRoad, 45);
            ModSettings.SetCuePitchSemitones(CueLibrary.TerrainRoad, 3);
            CueTuning snapshot = ModSettings.SnapshotCue(CueLibrary.TerrainRoad);

            ModSettings.SetCueEnabled(CueLibrary.TerrainRoad, false);
            ModSettings.SetCueVolume(CueLibrary.TerrainRoad, 90);
            ModSettings.SetCuePitchSemitones(CueLibrary.TerrainRoad, -8);
            ModSettings.SetCueDurationScale(CueLibrary.TerrainRoad, 200);
            ModSettings.RestoreCue(CueLibrary.TerrainRoad, snapshot);

            Assert.IsFalse(ModSettings.GetCueEnabled(CueLibrary.TerrainRoad));
            Assert.AreEqual(45, ModSettings.GetCueVolume(CueLibrary.TerrainRoad));
            Assert.AreEqual(3, ModSettings.GetCuePitchSemitones(CueLibrary.TerrainRoad));
            Assert.AreEqual(ModSettings.CueDurationScaleDefault, ModSettings.GetCueDurationScale(CueLibrary.TerrainRoad));
        }

        /// <summary>Reset restores the cue's SOUND. Whether it plays at all is the glossary table's
        /// checkbox, and a player who silenced a cue did not ask for it back.</summary>
        [TestMethod]
        public void ResetCueRestoresDefaultsAndLeavesEnabledAlone()
        {
            ModSettings.SetCueEnabled(CueLibrary.HexActive, false);
            ModSettings.SetCueVolume(CueLibrary.HexActive, 10);
            ModSettings.SetCuePitchSemitones(CueLibrary.HexActive, 7);
            ModSettings.SetCueDurationScale(CueLibrary.HexActive, 200);

            ModSettings.ResetCue(CueLibrary.HexActive);

            Assert.IsFalse(ModSettings.GetCueEnabled(CueLibrary.HexActive));
            Assert.AreEqual(ModSettings.CueVolumeDefault, ModSettings.GetCueVolume(CueLibrary.HexActive));
            Assert.AreEqual(ModSettings.CuePitchSemitonesDefault, ModSettings.GetCuePitchSemitones(CueLibrary.HexActive));
            Assert.AreEqual(ModSettings.CueDurationScaleDefault, ModSettings.GetCueDurationScale(CueLibrary.HexActive));
        }

        /// <summary>The beacon is not a cue and has one setting: a volume on the cue scale, which the
        /// glossary's beacon dialog moves and resets.</summary>
        [TestMethod]
        public void BeaconVolumeStartsFullAndClamps()
        {
            Assert.AreEqual(ModSettings.BeaconVolumeDefault, ModSettings.GetBeaconVolume());

            ModSettings.SetBeaconVolume(70);
            Assert.AreEqual(70, ModSettings.GetBeaconVolume());

            ModSettings.SetBeaconVolume(400);
            Assert.AreEqual(ModSettings.CueVolumeMaximum, ModSettings.GetBeaconVolume());

            ModSettings.SetBeaconVolume(-10);
            Assert.AreEqual(ModSettings.CueVolumeMinimum, ModSettings.GetBeaconVolume());

            ModSettings.SetBeaconVolume(ModSettings.BeaconVolumeDefault);
            Assert.AreEqual(ModSettings.BeaconVolumeDefault, ModSettings.GetBeaconVolume());
        }

        /// <summary>The volume over every mod sound: full until set, clamped to the slider's range,
        /// and handed to the audio sources as the game's linear gain (50 is half).</summary>
        [TestMethod]
        public void ModVolumeStartsFullClampsAndIsLinearGain()
        {
            Assert.AreEqual(ModSettings.ModVolumeDefault, ModSettings.GetModVolume());
            Assert.AreEqual(1f, ModSettings.ModGain, 0.0001f);

            ModSettings.SetModVolume(50);
            Assert.AreEqual(50, ModSettings.GetModVolume());
            Assert.AreEqual(0.5f, ModSettings.ModGain, 0.0001f);

            ModSettings.SetModVolume(400);
            Assert.AreEqual(ModSettings.CueVolumeMaximum, ModSettings.GetModVolume());

            ModSettings.SetModVolume(-10);
            Assert.AreEqual(ModSettings.CueVolumeMinimum, ModSettings.GetModVolume());

            ModSettings.SetModVolume(ModSettings.ModVolumeDefault);
            Assert.AreEqual(ModSettings.ModVolumeDefault, ModSettings.GetModVolume());
        }

        /// <summary>The cues the recorded sounds replaced leave the file, and what the player had
        /// set on them carries over to the cues that replace them: open ground switched off stays
        /// off as grass and dirt, and a road volume stays where it was.</summary>
        [TestMethod]
        public void RetiredCueSettingsCarryOverAndLeaveTheFile()
        {
            string saved = LoadConfig(
                "[Audio]\nElevation2.Volume = 70\nTerrainGround.Enabled = false\nTerrainGround.Volume = 15\n"
                + "TerrainUnexplored.PitchSemitones = -4\nHexElevation1.Enabled = false\n"
                + "TerrainRoad.Volume = 55\nTerrainRoad.PitchSemitones = 3\nTerrainImpassable.Enabled = false\n");

            Assert.IsFalse(saved.Contains("Elevation2."), saved);
            Assert.IsFalse(saved.Contains("TerrainGround."), saved);
            Assert.IsFalse(saved.Contains("TerrainUnexplored."), saved);
            Assert.IsFalse(saved.Contains("HexElevation"), saved);
            Assert.IsFalse(ModSettings.GetCueEnabled(CueLibrary.TerrainGrass));
            Assert.IsFalse(ModSettings.GetCueEnabled(CueLibrary.TerrainDirt));
            Assert.AreEqual(15, ModSettings.GetCueVolume(CueLibrary.TerrainGrass));
            Assert.IsTrue(ModSettings.GetCueEnabled(CueLibrary.TerrainSand));
            Assert.AreEqual(55, ModSettings.GetCueVolume(CueLibrary.TerrainRoad));
            Assert.AreEqual(55, ModSettings.GetCueVolume(CueLibrary.TerrainPaving));
            Assert.AreEqual(ModSettings.CuePitchSemitonesDefault, ModSettings.GetCuePitchSemitones(CueLibrary.TerrainRoad));
            Assert.IsFalse(ModSettings.GetCueEnabled(CueLibrary.TerrainMountain));
            // One height switched off is not the elevation sound switched off.
            Assert.IsTrue(ModSettings.GetCueEnabled(CueLibrary.ElevationUp));
        }

        [TestMethod]
        public void TheGlideIsOffWhereEveryHeightWasOff()
        {
            string heights = "[Audio]\nElevation1.Volume = 50\n";
            for (int height = 1; height <= 8; height++)
            {
                heights += "Elevation" + height + ".Enabled = false\n";
            }

            LoadConfig(heights);

            Assert.IsFalse(ModSettings.GetCueEnabled(CueLibrary.ElevationUp));
            Assert.IsFalse(ModSettings.GetCueEnabled(CueLibrary.ElevationDown));
            Assert.AreEqual(50, ModSettings.GetCueVolume(CueLibrary.ElevationUp));
        }

        /// <summary>The carry-over runs once: a cue the player switches back on afterwards stays
        /// on, and a pitch set on a re-recorded cue afterwards is kept.</summary>
        [TestMethod]
        public void TheCarryOverRunsOnce()
        {
            LoadConfig("[Audio]\nTerrainGround.Enabled = false\n");
            ModSettings.SetCueEnabled(CueLibrary.TerrainGrass, true);
            ModSettings.SetCuePitchSemitones(CueLibrary.TerrainRoad, 2);
            string saved = File.ReadAllText(ConfigPath);

            LoadConfig(saved);

            Assert.IsTrue(ModSettings.GetCueEnabled(CueLibrary.TerrainGrass));
            Assert.AreEqual(2, ModSettings.GetCuePitchSemitones(CueLibrary.TerrainRoad));
        }

        private string LoadConfig(string contents)
        {
            ModSettings.Reset();
            File.WriteAllText(ConfigPath, contents);
            ConfigFile config = new ConfigFile(ConfigPath, saveOnInit: false);
            ModSettings.Bind(config);
            config.Save();
            return File.ReadAllText(ConfigPath);
        }

        /// <summary>A recording can be cut short by the duration setting but not drawn out past its
        /// end.</summary>
        [TestMethod]
        public void ARecordingIsNeverLongerThanItsFile()
        {
            float file = CueLibrary.GetCue(CueLibrary.TerrainGrass).DefaultSpec.Segments[0].DurationMs;

            Assert.AreEqual(file, CueLibrary.GetEffectiveSpec(CueLibrary.TerrainGrass, 200).Segments[0].DurationMs, 0.001f);
            Assert.AreEqual(file / 2f, CueLibrary.GetEffectiveSpec(CueLibrary.TerrainGrass, 50).Segments[0].DurationMs, 0.001f);
        }

        [TestMethod]
        public void EffectiveSpecFollowsTheDurationSetting()
        {
            ModSettings.SetCueDurationScale(CueLibrary.HexDanger, 200);

            CueSpec spec = CueLibrary.GetEffectiveSpec(CueLibrary.HexDanger);

            Assert.AreEqual(80f, spec.Segments[1].StartMs, 0.001f);
            Assert.AreEqual(70f, spec.Segments[1].DurationMs, 0.001f);
        }
    }
}
