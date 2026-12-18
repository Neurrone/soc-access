using System;

namespace SongsOfConquestAccess.Audio.Synth
{
    /// <summary>
    /// A warm tone - a sine with a little of its second and third harmonics - whose pitch glides
    /// from <c>frequencyHz</c> by <c>glideSemitones</c> over the grain, most of the move early so
    /// the direction is heard at once, and fading as it goes. The elevation cue: up a slope or down
    /// one. Rendered once into a buffer at construction, because the glide's phase is the integral
    /// of a curve with no closed form and the timeline may evaluate at any rate.
    /// </summary>
    public sealed class GlideGrain : Grain
    {
        // Peak of 1 + 0.25 + 0.08, so the harmonics never push the tone past full scale.
        private const float HarmonicNormaliser = 1f / 1.33f;

        // How far the tone has faded by its end, as the exponent of e: the demo's -2.2 lands about
        // 19 dB down, still audible under the release.
        private const float DecayExponent = -2.2f;

        private readonly float[] _samples;
        private readonly float _durationSeconds;

        public GlideGrain(float frequencyHz, float glideSemitones, float durationSeconds)
        {
            _durationSeconds = durationSeconds < 0f ? 0f : durationSeconds;
            int count = (int)Math.Ceiling(_durationSeconds * GrainTimeline.SampleRate);
            _samples = new float[count];
            double phase = 0.0;
            for (int i = 0; i < count; i++)
            {
                double progress = i / (double)GrainTimeline.SampleRate / _durationSeconds;
                double shape = 1.0 - (1.0 - progress) * (1.0 - progress);
                double frequency = frequencyHz * Math.Pow(2.0, glideSemitones * shape / 12.0);
                double tone = Math.Sin(phase) + 0.25 * Math.Sin(2.0 * phase) + 0.08 * Math.Sin(3.0 * phase);
                _samples[i] = (float)(tone * HarmonicNormaliser * Math.Exp(DecayExponent * progress));
                phase += 2.0 * Math.PI * frequency / GrainTimeline.SampleRate;
            }
        }

        public override float DurationSeconds
        {
            get { return _durationSeconds; }
        }

        public override float Evaluate(float seconds)
        {
            if (seconds < 0f || seconds >= _durationSeconds || _samples.Length == 0)
            {
                return 0f;
            }

            double position = seconds * (double)GrainTimeline.SampleRate;
            int index = (int)position;
            if (index >= _samples.Length - 1)
            {
                return _samples[_samples.Length - 1];
            }

            float a = _samples[index];
            float b = _samples[index + 1];
            return (float)(a + (b - a) * (position - index));
        }
    }
}
