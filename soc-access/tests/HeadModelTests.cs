using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Audio;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class HeadModelTests
    {
        private const int Rate = 44100;
        private const int Lead = 100;

        [TestMethod]
        public void EastIsLouderAndEarlierInTheRightChannel()
        {
            float[] stereo = Place(Tone(500), new SpatialPlacement(10, 0, 0));

            Assert.IsTrue(Rms(stereo, 1) > Rms(stereo, 0) * 2, "right " + Rms(stereo, 1) + " left " + Rms(stereo, 0));
            Assert.IsTrue(Onset(stereo, 1) + 20 < Onset(stereo, 0), "right " + Onset(stereo, 1) + " left " + Onset(stereo, 0));
        }

        [TestMethod]
        public void WestIsLouderAndEarlierInTheLeftChannel()
        {
            float[] stereo = Place(Tone(500), new SpatialPlacement(-10, 0, 0));

            Assert.IsTrue(Rms(stereo, 0) > Rms(stereo, 1) * 2, "left " + Rms(stereo, 0) + " right " + Rms(stereo, 1));
            Assert.IsTrue(Onset(stereo, 0) + 20 < Onset(stereo, 1), "left " + Onset(stereo, 0) + " right " + Onset(stereo, 1));
        }

        /// <summary>Due north is ahead: the line is exactly what the centre gives, no treble cut.</summary>
        [TestMethod]
        public void DueNorthHasNoRearCut()
        {
            float[] tone = Tone(8000);

            CollectionAssert.AreEqual(Place(tone, new SpatialPlacement(0, 0, 0)), Place(tone, new SpatialPlacement(0, 6, 0)));
        }

        [TestMethod]
        public void DueSouthHasTheFullRearCut()
        {
            float treble = Rms(Place(Tone(8000), new SpatialPlacement(0, -6, 0)), 0) / Rms(Place(Tone(8000), new SpatialPlacement(0, 6, 0)), 0);
            float bass = Rms(Place(Tone(200), new SpatialPlacement(0, -6, 0)), 0) / Rms(Place(Tone(200), new SpatialPlacement(0, 6, 0)), 0);

            Assert.AreEqual(-HeadModel.RearMaxCutDb, Db(treble), 1.5, "treble " + Db(treble) + " dB");
            Assert.AreEqual(0, Db(bass), 0.5, "bass " + Db(bass) + " dB");
        }

        [TestMethod]
        public void HigherIsBrighterAndLowerIsDarker()
        {
            float level = Brightness(new SpatialPlacement(0, 0, 0));

            Assert.IsTrue(Brightness(new SpatialPlacement(0, 0, 2)) > level * 1.5, "higher");
            Assert.IsTrue(Brightness(new SpatialPlacement(0, 0, -2)) < level / 1.5, "lower");
        }

        [TestMethod]
        public void CueStrengthsAtNoneDoNothing()
        {
            float[] tone = Tone(8000);

            CollectionAssert.AreEqual(
                HeadModel.Render(tone, Rate, new SpatialPlacement(0, 6, 0), 0f, 0f, 1f),
                HeadModel.Render(tone, Rate, new SpatialPlacement(0, -6, 3), 0f, 0f, 1f));
        }

        private static float[] Place(float[] mono, SpatialPlacement placement)
        {
            return HeadModel.Render(mono, Rate, placement, 1f, 1f, 1f);
        }

        /// <summary>Treble over bass, each placed alone.</summary>
        private static float Brightness(SpatialPlacement placement)
        {
            return Rms(Place(Tone(8000), placement), 0) / Rms(Place(Tone(200), placement), 0);
        }

        private static float[] Tone(double hz)
        {
            float[] samples = new float[Lead + Rate / 4];
            for (int i = Lead; i < samples.Length; i++)
            {
                samples[i] = 0.5f * (float)Math.Sin(2.0 * Math.PI * hz * (i - Lead) / Rate + 0.3);
            }

            return samples;
        }

        /// <summary>The RMS of one channel over the second half, past the filters' settling.</summary>
        private static float Rms(float[] stereo, int channel)
        {
            int frames = stereo.Length / 2;
            double sum = 0;
            int n = 0;
            for (int i = frames / 2; i < frames; i++)
            {
                double x = stereo[i * 2 + channel];
                sum += x * x;
                n++;
            }

            return (float)Math.Sqrt(sum / n);
        }

        private static int Onset(float[] stereo, int channel)
        {
            for (int i = 0; i < stereo.Length / 2; i++)
            {
                if (Math.Abs(stereo[i * 2 + channel]) > 1e-3f)
                {
                    return i;
                }
            }

            return int.MaxValue;
        }

        private static double Db(float ratio)
        {
            return 20.0 * Math.Log10(ratio);
        }
    }
}
