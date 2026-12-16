using System;

namespace SongsOfConquestAccess.Speech.Mac
{
    /// <summary>
    /// Sample-level work on rendered speech, kept pure so it can be tested off the engine:
    /// trimming the silence AVSpeech leaves around a line, and fading its edges so a line that
    /// starts or stops on a non-zero sample does not click.
    /// </summary>
    public static class SpeechAudio
    {
        /// <summary>Samples quieter than this are silence.</summary>
        public const float SilenceThreshold = 0.004f;

        /// <summary>Seconds kept on each side of the trimmed speech, so a consonant is not clipped.</summary>
        public const double KeepEdgeSeconds = 0.005;

        /// <summary>Length of the ramp that brings a line in from silence.</summary>
        public const double FadeInSeconds = 0.002;

        /// <summary>Length of the ramp that takes a line out to silence.</summary>
        public const double FadeOutSeconds = 0.004;

        /// <summary>The speech between the first and last samples above the silence threshold,
        /// plus <see cref="KeepEdgeSeconds"/> either side. Empty when nothing in the first
        /// <paramref name="count"/> samples is above the threshold.</summary>
        public static float[] Trim(float[] samples, int count, double sampleRate)
        {
            int start = 0;
            while (start < count && Math.Abs(samples[start]) < SilenceThreshold)
            {
                start++;
            }

            if (start == count)
            {
                return new float[0];
            }

            int end = count - 1;
            while (end > start && Math.Abs(samples[end]) < SilenceThreshold)
            {
                end--;
            }

            int keep = (int)(KeepEdgeSeconds * sampleRate);
            start = Math.Max(0, start - keep);
            end = Math.Min(count - 1, end + keep);
            float[] result = new float[end - start + 1];
            Array.Copy(samples, start, result, 0, result.Length);
            return result;
        }

        /// <summary>0 at x = 0 rising smoothly to 1 at x = 1.</summary>
        public static float RaisedCosine(float x)
        {
            return 0.5f - 0.5f * (float)Math.Cos(Math.PI * x);
        }

        /// <summary>
        /// Ramp the first <see cref="FadeInSeconds"/> up from zero and the last
        /// <see cref="FadeOutSeconds"/> down to zero, in place, on a raised-cosine curve. AVSpeech
        /// can end a line mid-waveform (a plosive such as the end of "hundred"), and a line that
        /// starts or stops on a non-zero sample clicks against the silence around it. The ramps are
        /// too short to hear as a fade. On a line shorter than both ramps together, each ramp gets
        /// its share of the line.
        /// </summary>
        public static void FadeEdges(float[] samples, double sampleRate)
        {
            long n = samples.Length;
            if (n == 0)
            {
                return;
            }

            long fadeIn = Math.Max(1L, (long)Math.Round(FadeInSeconds * sampleRate, MidpointRounding.AwayFromZero));
            long fadeOut = Math.Max(1L, (long)Math.Round(FadeOutSeconds * sampleRate, MidpointRounding.AwayFromZero));
            if (fadeIn + fadeOut > n)
            {
                fadeIn = Math.Max(1L, n * fadeIn / (fadeIn + fadeOut));
                fadeOut = Math.Max(1L, n - fadeIn);
            }

            for (long i = 0; i < fadeIn && i < n; i++)
            {
                samples[i] *= RaisedCosine((float)i / fadeIn);
            }

            for (long i = 0; i < fadeOut && i < n; i++)
            {
                samples[n - 1 - i] *= RaisedCosine((float)i / fadeOut);
            }
        }
    }
}
