using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Input;
using SongsOfConquestAccess.Scanner;
using SongsOfConquestAccess.Speech.Spatial;

namespace SongsOfConquestAccess
{
    public static partial class ModSettings
    {
        public static bool GetCueEnabled(string cueKey)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            return config == null || config.Enabled == null || config.Enabled.Value;
        }

        public static int GetCueVolume(string cueKey)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            return config != null && config.Volume != null ? config.Volume.Value : CueVolumeDefault;
        }

        public static int GetCuePitchSemitones(string cueKey)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            return config != null && config.PitchSemitones != null
                ? config.PitchSemitones.Value
                : CuePitchSemitonesDefault;
        }

        public static int GetCueDurationScale(string cueKey)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            return config != null && config.DurationScale != null
                ? config.DurationScale.Value
                : CueDurationScaleDefault;
        }

        public static void SetCueEnabled(string cueKey, bool value)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            if (config == null || config.Enabled == null)
            {
                return;
            }

            config.Enabled.Value = value;
            SaveAndInvalidateCue(cueKey);
        }

        public static void SetCueVolume(string cueKey, int value)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            if (config == null || config.Volume == null)
            {
                return;
            }

            config.Volume.Value = Clamp(value, CueVolumeMinimum, CueVolumeMaximum);
            SaveAndInvalidateCue(cueKey);
        }

        public static void SetCuePitchSemitones(string cueKey, int value)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            if (config == null || config.PitchSemitones == null)
            {
                return;
            }

            config.PitchSemitones.Value = Clamp(value, CuePitchSemitonesMinimum, CuePitchSemitonesMaximum);
            SaveAndInvalidateCue(cueKey);
        }

        public static void SetCueDurationScale(string cueKey, int value)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            if (config == null || config.DurationScale == null)
            {
                return;
            }

            config.DurationScale.Value = Clamp(value, CueDurationScaleMinimum, CueDurationScaleMaximum);
            SaveAndInvalidateCue(cueKey);
        }

        /// <summary>Everything the cue dialog can change about one cue, taken as a value so leaving
        /// the dialog without confirming can put it back. The enabled flag is not in it: it is ticked
        /// in the glossary's table, not in the dialog.</summary>
        public static CueTuning SnapshotCue(string cueKey)
        {
            return new CueTuning(
                GetCueVolume(cueKey),
                GetCuePitchSemitones(cueKey),
                GetCueDurationScale(cueKey));
        }

        public static void RestoreCue(string cueKey, CueTuning tuning)
        {
            SetCueVolume(cueKey, tuning.Volume);
            SetCuePitchSemitones(cueKey, tuning.PitchSemitones);
            SetCueDurationScale(cueKey, tuning.DurationScale);
        }

        /// <summary>The cue's sound back to its default. Whether the cue plays at all is left alone:
        /// that is the glossary table's checkbox and not one of the defaults this button restores.
        /// </summary>
        public static void ResetCue(string cueKey)
        {
            AudioCueConfig config = GetAudioCueConfig(cueKey);
            if (config == null)
            {
                return;
            }

            if (config.Volume != null)
            {
                config.Volume.Value = CueVolumeDefault;
            }

            if (config.PitchSemitones != null)
            {
                config.PitchSemitones.Value = CuePitchSemitonesDefault;
            }

            if (config.DurationScale != null)
            {
                config.DurationScale.Value = CueDurationScaleDefault;
            }

            SaveAndInvalidateCue(cueKey);
        }

        /// <summary>The bookmark beacon's volume, on the same scale as a cue's and defaulting to
        /// full. It multiplies the distance volume a beacon voice already carries; the tile-cue
        /// master switch never touches beacons.</summary>
        public static int GetBeaconVolume()
        {
            return _beaconVolume != null ? _beaconVolume.Value : BeaconVolumeDefault;
        }

        public static void SetBeaconVolume(int value)
        {
            if (_beaconVolume == null)
            {
                return;
            }

            _beaconVolume.Value = Clamp(value, CueVolumeMinimum, CueVolumeMaximum);
            _config?.Save();
        }

        /// <summary>The volume over every sound the mod plays, cues and beacon alike: what a cue or
        /// the beacon at 100 plays at. On the scale of the game's own sliders, which is linear gain -
        /// the game's Init.bnk drives bus volume from MasterVolume, MusicVolume and SFXVolume with a
        /// two-point linear curve in Wwise's dB scaling, gain = slider, and <c>SoundManager</c> sets
        /// <c>AudioSource.volume</c> to the same product for its own Unity clips - so 50 here is as
        /// much quieter than full as the game's SFX slider at 50%.</summary>
        public static int GetModVolume()
        {
            return _modVolume != null ? _modVolume.Value : ModVolumeDefault;
        }

        /// <summary><see cref="GetModVolume"/> as the gain an <c>AudioSource.volume</c> takes.</summary>
        public static float ModGain
        {
            get { return GetModVolume() / 100f; }
        }

        public static void SetModVolume(int value)
        {
            if (_modVolume == null)
            {
                return;
            }

            _modVolume.Value = Clamp(value, CueVolumeMinimum, CueVolumeMaximum);
            _config?.Save();
        }

        private static void BindAudioCues(ConfigFile config)
        {
            _audioCues.Clear();
            IReadOnlyList<CueDefinition> cues = CueLibrary.AllCues;
            for (int i = 0; i < cues.Count; i++)
            {
                string cueKey = cues[i].Key;
                string prefix = ToConfigKeyPrefix(cueKey);
                _audioCues[cueKey] = new AudioCueConfig
                {
                    Enabled = config.Bind(
                        AudioSection,
                        prefix + "Enabled",
                        true,
                        "Whether this sound cue is played."),
                    Volume = config.Bind(
                        AudioSection,
                        prefix + "Volume",
                        CueVolumeDefault,
                        "Playback volume of this sound cue, from 0 to 100."),
                    PitchSemitones = config.Bind(
                        AudioSection,
                        prefix + "PitchSemitones",
                        CuePitchSemitonesDefault,
                        "Pitch offset of this sound cue in semitones, from -12 to 12."),
                    DurationScale = config.Bind(
                        AudioSection,
                        prefix + "DurationScale",
                        CueDurationScaleDefault,
                        "Length of this sound cue as a percentage of its default, from 50 to 200.")
                };
            }

            MigrateToRecordedSounds(config);
        }

        /// <summary>The cues the recorded tile sounds replaced (2026-12-18): the eight elevation
        /// heights, which became one glide up and one down, open ground, which became grass, dirt
        /// and the other kinds of ground, and the unexplored tick, now silence; and the three
        /// battlefield heights the eight were themselves renamed from, for a file that skipped that
        /// version. Their entries leave the file.</summary>
        private static readonly string[] RemovedCueConfigPrefixes =
        {
            "Elevation1.", "Elevation2.", "Elevation3.", "Elevation4.",
            "Elevation5.", "Elevation6.", "Elevation7.", "Elevation8.",
            "HexElevation1.", "HexElevation2.", "HexElevation3.",
            "TerrainGround.", "TerrainUnexplored."
        };

        /// <summary>Each new recorded cue and the cue its tiles played before, whose on/off and
        /// volume it takes over, so a sound the player had turned off or down stays that way.</summary>
        private static readonly string[][] InheritedCueSettings =
        {
            new[] { CueLibrary.TerrainGrass, "TerrainGround." },
            new[] { CueLibrary.TerrainDirt, "TerrainGround." },
            new[] { CueLibrary.TerrainFarmland, "TerrainGround." },
            new[] { CueLibrary.TerrainStructures, "TerrainGround." },
            new[] { CueLibrary.TerrainStumps, "TerrainGround." },
            new[] { CueLibrary.TerrainExcavation, "TerrainGround." },
            new[] { CueLibrary.TerrainBodies, "TerrainGround." },
            new[] { CueLibrary.TerrainBones, "TerrainGround." },
            new[] { CueLibrary.TerrainFishing, "TerrainGround." },
            new[] { CueLibrary.TerrainPaving, "TerrainRoad." },
            new[] { CueLibrary.TerrainBridge, "TerrainRoad." },
            new[] { CueLibrary.TerrainBamboo, "TerrainTrees." },
            new[] { CueLibrary.TerrainMagic, "TerrainTrees." },
            new[] { CueLibrary.TerrainMountain, "TerrainImpassable." },
            new[] { CueLibrary.TerrainRocks, "TerrainImpassable." },
            new[] { CueLibrary.TerrainWall, "TerrainImpassable." },
            new[] { CueLibrary.TerrainPalisade, "TerrainImpassable." },
            new[] { CueLibrary.TerrainRuins, "TerrainImpassable." }
        };

        /// <summary>The cues that kept their key but now play a recording: a pitch or length tuned
        /// for the synthesised sound means nothing for the recording, so they start again from the
        /// default. Their on/off and volume stay.</summary>
        private static readonly string[] RerecordedCues =
        {
            CueLibrary.TerrainRoad, CueLibrary.TerrainSand, CueLibrary.TerrainWater,
            CueLibrary.TerrainTrees, CueLibrary.TerrainImpassable,
            CueLibrary.SweepSettlement, CueLibrary.SweepResource, CueLibrary.SweepPickup
        };

        /// <summary>Once per config file: the new cues take over the settings of the ones they
        /// replace, the re-recorded cues drop a pitch or length tuned for the old sound, and the
        /// removed cues leave the file. A file that has done this is only swept of removed entries
        /// again, so a later edit by the player is never overwritten.</summary>
        private static void MigrateToRecordedSounds(ConfigFile config)
        {
            ConfigEntry<bool> migrated = config.Bind(
                AudioSection,
                "RecordedTileSoundsMigrated",
                false,
                "Whether the settings of the synthesised tile sounds have been carried over to the recorded ones. Set once.");
            if (migrated.Value)
            {
                RetireRemovedCues(config);
                return;
            }

            for (int i = 0; i < InheritedCueSettings.Length; i++)
            {
                Inherit(config, InheritedCueSettings[i][0], InheritedCueSettings[i][1]);
            }

            InheritElevation(config, CueLibrary.ElevationUp);
            InheritElevation(config, CueLibrary.ElevationDown);

            for (int i = 0; i < RerecordedCues.Length; i++)
            {
                AudioCueConfig cue = GetAudioCueConfig(RerecordedCues[i]);
                cue.PitchSemitones.Value = CuePitchSemitonesDefault;
                cue.DurationScale.Value = CueDurationScaleDefault;
            }

            RetireRemovedCues(config);
            migrated.Value = true;
            config.Save();
        }

        /// <summary>An old cue switched off, or set to another volume, carries that over.</summary>
        private static void Inherit(ConfigFile config, string cueKey, string oldPrefix)
        {
            AudioCueConfig cue = GetAudioCueConfig(cueKey);
            if (!config.Bind(AudioSection, oldPrefix + "Enabled", true).Value)
            {
                cue.Enabled.Value = false;
            }

            int volume = config.Bind(AudioSection, oldPrefix + "Volume", CueVolumeDefault).Value;
            if (volume != CueVolumeDefault)
            {
                cue.Volume.Value = Clamp(volume, CueVolumeMinimum, CueVolumeMaximum);
            }
        }

        /// <summary>The glide is off where every old height was off - the eight map heights, or,
        /// in a file from before they were named so, the three battlefield heights - and takes the
        /// lowest height's volume, the one a player heard most, where it was changed.</summary>
        private static void InheritElevation(ConfigFile config, string cueKey)
        {
            bool anyEnabled = AnyEnabled(config, "Elevation", 8) && AnyEnabled(config, "HexElevation", 3);
            AudioCueConfig cue = GetAudioCueConfig(cueKey);
            if (!anyEnabled)
            {
                cue.Enabled.Value = false;
            }

            int volume = config.Bind(AudioSection, "Elevation1.Volume", CueVolumeDefault).Value;
            if (volume == CueVolumeDefault)
            {
                volume = config.Bind(AudioSection, "HexElevation1.Volume", CueVolumeDefault).Value;
            }

            if (volume != CueVolumeDefault)
            {
                cue.Volume.Value = Clamp(volume, CueVolumeMinimum, CueVolumeMaximum);
            }
        }

        private static bool AnyEnabled(ConfigFile config, string name, int heights)
        {
            for (int height = 1; height <= heights; height++)
            {
                if (config.Bind(AudioSection, name + height + ".Enabled", true).Value)
                {
                    return true;
                }
            }

            return false;
        }

        private static void RetireRemovedCues(ConfigFile config)
        {
            for (int i = 0; i < RemovedCueConfigPrefixes.Length; i++)
            {
                string prefix = RemovedCueConfigPrefixes[i];
                RemoveEntry(config, prefix + "Enabled", true);
                RemoveEntry(config, prefix + "Volume", CueVolumeDefault);
                RemoveEntry(config, prefix + "PitchSemitones", CuePitchSemitonesDefault);
                RemoveEntry(config, prefix + "DurationScale", CueDurationScaleDefault);
            }
        }

        /// <summary>Bound first so an entry only the file still holds is taken over, then removed,
        /// so the next save leaves it out.</summary>
        private static void RemoveEntry<T>(ConfigFile config, string key, T defaultValue)
        {
            ConfigEntry<T> old = config.Bind(AudioSection, key, defaultValue);
            config.Remove(old.Definition);
        }

        private static AudioCueConfig GetAudioCueConfig(string cueKey)
        {
            return Lookup(_audioCues, cueKey);
        }

        private static void SaveAndInvalidateCue(string cueKey)
        {
            _config?.Save();
            SynthCuePlayer.InvalidateCache(cueKey);
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            if (value < minimum)
            {
                return minimum;
            }

            return value > maximum ? maximum : value;
        }

        private sealed class AudioCueConfig
        {
            public ConfigEntry<bool> Enabled { get; set; }
            public ConfigEntry<int> Volume { get; set; }
            public ConfigEntry<int> PitchSemitones { get; set; }
            public ConfigEntry<int> DurationScale { get; set; }
        }
    }
}
