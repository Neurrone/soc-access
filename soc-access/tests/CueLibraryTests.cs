using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Audio.Synth;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class CueLibraryTests
    {
        private static readonly string[] InventoryKeys =
        {
            CueLibrary.TerrainGrass,
            CueLibrary.TerrainDirt,
            CueLibrary.TerrainSand,
            CueLibrary.TerrainRoad,
            CueLibrary.TerrainPaving,
            CueLibrary.TerrainBridge,
            CueLibrary.TerrainWater,
            CueLibrary.TerrainFishing,
            CueLibrary.TerrainTrees,
            CueLibrary.TerrainBamboo,
            CueLibrary.TerrainBushes,
            CueLibrary.TerrainMushrooms,
            CueLibrary.TerrainMagic,
            CueLibrary.TerrainMountain,
            CueLibrary.TerrainRocks,
            CueLibrary.TerrainWall,
            CueLibrary.TerrainPalisade,
            CueLibrary.TerrainRuins,
            CueLibrary.TerrainStructures,
            CueLibrary.TerrainFarmland,
            CueLibrary.TerrainStumps,
            CueLibrary.TerrainExcavation,
            CueLibrary.TerrainBodies,
            CueLibrary.TerrainBones,
            CueLibrary.TerrainFire,
            CueLibrary.TerrainSnow,
            CueLibrary.TerrainFireflies,
            CueLibrary.TerrainFog,
            CueLibrary.TerrainLight,
            CueLibrary.TerrainImpassable,
            CueLibrary.ElevationUp,
            CueLibrary.ElevationDown,
            CueLibrary.EntityFriendly,
            CueLibrary.EntityEnemy,
            CueLibrary.SweepWielder,
            CueLibrary.SweepSettlement,
            CueLibrary.SweepResource,
            CueLibrary.SweepPickup,
            CueLibrary.MoveDenied,
            CueLibrary.HexDanger,
            CueLibrary.HexActive,
            CueLibrary.ScannerBeep
        };

        [TestMethod]
        public void EveryInventoryKeyHasAPlayableCue()
        {
            Assert.AreEqual(InventoryKeys.Length, CueLibrary.AllCues.Count);
            for (int i = 0; i < InventoryKeys.Length; i++)
            {
                string key = InventoryKeys[i];
                CueDefinition cue = CueLibrary.GetCue(key);
                Assert.IsNotNull(cue, key);
                Assert.IsFalse(string.IsNullOrEmpty(cue.Name.Key), key);
                Assert.IsFalse(string.IsNullOrEmpty(cue.Name.Text), key);
                Assert.IsTrue(cue.DefaultSpec.Segments.Count > 0, key);
                for (int segmentIndex = 0; segmentIndex < cue.DefaultSpec.Segments.Count; segmentIndex++)
                {
                    CueSegment segment = cue.DefaultSpec.Segments[segmentIndex];
                    Assert.IsTrue(segment.DurationMs > 0f, key);
                    if (segment.Waveform == CueWaveform.Sample)
                    {
                        Assert.AreEqual(CueLibrary.SampleFileName(key), segment.SampleFile, key);
                        Assert.IsTrue(segment.AttackMs > 0f, key);
                    }
                    else
                    {
                        Assert.IsTrue(segment.FrequencyHz > 0f, key);
                        Assert.IsTrue(segment.AttackMs >= 4f, key);
                    }
                }
            }
        }

        /// <summary>Every recorded cue's file is in the repository's sounds/tiles, which the build
        /// deploys, and every file there is a cue's: a file named for no cue is a sound nothing plays.
        /// </summary>
        [TestMethod]
        public void TheSoundFolderHoldsExactlyTheRecordedCues()
        {
            HashSet<string> expected = new HashSet<string>();
            for (int i = 0; i < CueLibrary.AllCues.Count; i++)
            {
                CueDefinition cue = CueLibrary.AllCues[i];
                if (cue.DefaultSpec.Segments.Count > 0 && cue.DefaultSpec.Segments[0].Waveform == CueWaveform.Sample)
                {
                    expected.Add(CueLibrary.SampleFileName(cue.Key));
                }
            }

            HashSet<string> present = new HashSet<string>();
            foreach (string path in System.IO.Directory.GetFiles(SampleBank.Directory, "*.wav"))
            {
                present.Add(System.IO.Path.GetFileName(path));
            }

            Assert.IsTrue(expected.Count > 0);
            CollectionAssert.AreEquivalent(new List<string>(expected), new List<string>(present));
        }

        /// <summary>
        /// The audio glossary lists a cue by its name and nothing else, so a nameless cue is a blank
        /// row and two cues under one name are two rows a listener cannot tell apart. Inherited from
        /// the glossary menu's own test when that menu became a drawn dialog.
        /// </summary>
        [TestMethod]
        public void EveryCueIsNamedAndNoTwoShareAName()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < CueLibrary.AllCues.Count; i++)
            {
                CueDefinition cue = CueLibrary.AllCues[i];
                Assert.IsFalse(string.IsNullOrWhiteSpace(cue.Name.Text), cue.Key);
                Assert.IsTrue(seen.Add(cue.Name.Text), cue.Name.Text);
            }
        }

        [TestMethod]
        public void CuesAreGroupedByCategoryInGlossaryOrder()
        {
            List<CueCategory> categories = new List<CueCategory>();
            for (int i = 0; i < CueLibrary.AllCues.Count; i++)
            {
                CueCategory category = CueLibrary.AllCues[i].Category;
                if (categories.Count == 0 || categories[categories.Count - 1] != category)
                {
                    Assert.IsFalse(categories.Contains(category), category.ToString());
                    categories.Add(category);
                }
            }

            CollectionAssert.AreEqual(
                new[] { CueCategory.Terrain, CueCategory.Overworld, CueCategory.Combat, CueCategory.Scanner },
                categories);
        }

        [TestMethod]
        public void ElevationCuesGlideOneStepUpAndDownOverAQuarterSecond()
        {
            CueSegment up = CueLibrary.GetCue(CueLibrary.ElevationUp).DefaultSpec.Segments[0];
            CueSegment down = CueLibrary.GetCue(CueLibrary.ElevationDown).DefaultSpec.Segments[0];

            Assert.AreEqual(CueWaveform.Glide, up.Waveform);
            Assert.AreEqual(CueWaveform.Glide, down.Waveform);
            Assert.AreEqual(CueLibrary.GlideSemitonesPerStep, up.GlideSemitones, 0.001f);
            Assert.AreEqual(-CueLibrary.GlideSemitonesPerStep, down.GlideSemitones, 0.001f);
            Assert.AreEqual(250f, up.DurationMs, 0.001f);
            Assert.AreEqual(up.FrequencyHz, down.FrequencyHz, 0.001f);
            Assert.AreEqual(CueCategory.Terrain, CueLibrary.GetCue(CueLibrary.ElevationUp).Category);
        }

        /// <summary>A rising glide crosses zero faster at its end than at its start, and a falling one
        /// slower: the direction the player hears.</summary>
        [TestMethod]
        public void AGlideMovesItsPitchTheWayItIsAsked()
        {
            Assert.IsTrue(EndToStartCrossingRatio(new GlideGrain(400f, 12f, 0.25f)) > 1.5f);
            Assert.IsTrue(EndToStartCrossingRatio(new GlideGrain(400f, -12f, 0.25f)) < 0.67f);
        }

        [TestMethod]
        public void TheWielderStingerStaysShortAndHighEnoughToPrecedeAnAffiliationMarker()
        {
            CueDefinition cue = CueLibrary.GetCue(CueLibrary.SweepWielder);
            Assert.AreEqual(CueCategory.Overworld, cue.Category);

            float endMs = 0f;
            for (int segmentIndex = 0; segmentIndex < cue.DefaultSpec.Segments.Count; segmentIndex++)
            {
                CueSegment segment = cue.DefaultSpec.Segments[segmentIndex];
                Assert.IsTrue(segment.FrequencyHz >= 250f);
                Assert.IsTrue(segment.AttackMs >= 4f);
                endMs = System.Math.Max(endMs, segment.StartMs + segment.DurationMs);
            }

            Assert.IsTrue(endMs >= 40f && endMs <= 80f, "lasts " + endMs + " ms");
        }

        [TestMethod]
        public void SettlementsResourcesAndPickupsAreRecordings()
        {
            string[] keys = { CueLibrary.SweepSettlement, CueLibrary.SweepResource, CueLibrary.SweepPickup };
            for (int i = 0; i < keys.Length; i++)
            {
                CueDefinition cue = CueLibrary.GetCue(keys[i]);
                Assert.AreEqual(CueCategory.Overworld, cue.Category, keys[i]);
                Assert.AreEqual(CueWaveform.Sample, cue.DefaultSpec.Segments[0].Waveform, keys[i]);
            }
        }

        [TestMethod]
        public void UnknownKeysHaveNoCueOrSpec()
        {
            Assert.IsNull(CueLibrary.GetCue("terrain_lava"));
            Assert.IsNull(CueLibrary.GetEffectiveSpec("terrain_lava", 100));
            Assert.IsNull(CueLibrary.GetCue(null));
        }

        [TestMethod]
        public void DurationScaleStretchesStartAndDurationOfEverySegment()
        {
            CueSpec defaultSpec = CueLibrary.GetCue(CueLibrary.HexDanger).DefaultSpec;

            CueSpec spec = CueLibrary.GetEffectiveSpec(CueLibrary.HexDanger, 50);

            Assert.AreEqual(defaultSpec.Segments.Count, spec.Segments.Count);
            for (int i = 0; i < spec.Segments.Count; i++)
            {
                Assert.AreEqual(defaultSpec.Segments[i].StartMs * 0.5f, spec.Segments[i].StartMs, 0.001f);
                Assert.AreEqual(defaultSpec.Segments[i].DurationMs * 0.5f, spec.Segments[i].DurationMs, 0.001f);
                Assert.AreEqual(defaultSpec.Segments[i].FrequencyHz, spec.Segments[i].FrequencyHz, 0.001f);
            }
        }

        [TestMethod]
        public void EffectiveSpecDoesNotMutateTheDefaultSpec()
        {
            float originalDuration = CueLibrary.GetCue(CueLibrary.TerrainRoad).DefaultSpec.Segments[0].DurationMs;

            CueLibrary.GetEffectiveSpec(CueLibrary.TerrainRoad, 200);

            Assert.AreEqual(
                originalDuration,
                CueLibrary.GetCue(CueLibrary.TerrainRoad).DefaultSpec.Segments[0].DurationMs,
                0.001f);
        }

        [TestMethod]
        public void EveryCueRendersAudibleSamples()
        {
            for (int i = 0; i < CueLibrary.AllCues.Count; i++)
            {
                CueDefinition cue = CueLibrary.AllCues[i];
                float[] buffer = CueRenderer.Render(cue.DefaultSpec);
                float peak = 0f;
                for (int sample = 0; sample < buffer.Length; sample++)
                {
                    float magnitude = buffer[sample] < 0f ? -buffer[sample] : buffer[sample];
                    if (magnitude > peak)
                    {
                        peak = magnitude;
                    }
                }

                Assert.IsTrue(peak > 0.01f, cue.Key);
            }
        }

        private static float EndToStartCrossingRatio(Grain grain)
        {
            int count = (int)(grain.DurationSeconds * GrainTimeline.SampleRate);
            int quarter = count / 4;
            return Crossings(grain, count - quarter, count) / (float)Crossings(grain, 0, quarter);
        }

        private static int Crossings(Grain grain, int from, int to)
        {
            int crossings = 0;
            float previous = grain.Evaluate(from / (float)GrainTimeline.SampleRate);
            for (int i = from + 1; i < to; i++)
            {
                float current = grain.Evaluate(i / (float)GrainTimeline.SampleRate);
                if ((previous < 0f) != (current < 0f))
                {
                    crossings++;
                }

                previous = current;
            }

            return crossings;
        }
    }
}
