using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Speech.Mac;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The trim and fades that turn a rendered utterance into the audio the streamed macOS speech
    /// queue plays: the silence AVSpeech wraps around speech is what made its own queue stutter,
    /// and a line that starts or stops on a non-zero sample clicks. Pure arithmetic, so it runs on
    /// every platform.
    /// </summary>
    [TestClass]
    public class SpeechAudioTests
    {
        [TestMethod]
        public void SilenceAloneTrimsToNothing()
        {
            float[] samples = new float[1000];
            Assert.AreEqual(0, SpeechAudio.Trim(samples, samples.Length, 22050).Length);
        }

        [TestMethod]
        public void LeadingAndTrailingSilenceGoButAnEdgeStays()
        {
            // 100 ms of silence, 10 ms of speech, 100 ms of silence at 1 kHz for easy counting.
            float[] samples = new float[210];
            for (int i = 100; i < 110; i++)
            {
                samples[i] = 0.5f;
            }

            float[] trimmed = SpeechAudio.Trim(samples, samples.Length, 1000);

            // 5 ms kept either side at 1 kHz is 5 samples.
            Assert.AreEqual(20, trimmed.Length);
            Assert.AreEqual(0f, trimmed[0]);
            Assert.AreEqual(0.5f, trimmed[5]);
            Assert.AreEqual(0.5f, trimmed[14]);
            Assert.AreEqual(0f, trimmed[19]);
        }

        [TestMethod]
        public void OnlyTheRenderedCountIsConsidered()
        {
            float[] samples = new float[100];
            samples[90] = 0.5f;
            Assert.AreEqual(0, SpeechAudio.Trim(samples, 50, 1000).Length);
        }

        [TestMethod]
        public void FadeStartsAndEndsAtZeroAndLeavesTheMiddleAlone()
        {
            const double rate = 22050;
            float[] samples = Flat(2000, 0.5f);
            SpeechAudio.FadeEdges(samples, rate);

            Assert.AreEqual(0f, samples[0]);
            Assert.IsTrue(System.Math.Abs(samples[samples.Length - 1]) < 1e-6f);
            Assert.AreEqual(0.5f, samples[1000]);
            int fadeIn = (int)System.Math.Round(SpeechAudio.FadeInSeconds * rate, System.MidpointRounding.AwayFromZero);
            Assert.AreEqual(0.5f, samples[fadeIn]);
            Assert.IsTrue(samples[fadeIn - 1] < 0.5f);
        }

        [TestMethod]
        public void AShortLineFadesAtBothEnds()
        {
            float[] samples = Flat(10, 0.5f);
            SpeechAudio.FadeEdges(samples, 22050);

            Assert.AreEqual(0f, samples[0]);
            Assert.IsTrue(System.Math.Abs(samples[samples.Length - 1]) < 1e-6f);
        }

        [TestMethod]
        public void AnEmptyLineIsLeftAlone()
        {
            float[] samples = new float[0];
            SpeechAudio.FadeEdges(samples, 22050);
            Assert.AreEqual(0, samples.Length);
        }

        private static float[] Flat(int count, float value)
        {
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                samples[i] = value;
            }

            return samples;
        }
    }
}
