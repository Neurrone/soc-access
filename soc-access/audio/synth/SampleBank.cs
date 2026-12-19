using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Audio.Synth
{
    /// <summary>
    /// The recorded tile sounds, decoded once each from <c>BepInEx/config/SongsOfConquestAccess/
    /// sounds/tiles</c> and kept as mono samples for a <see cref="BufferGrain"/>. A player can swap
    /// any file for their own (16-bit PCM WAV, any rate, mono or stereo); a hot reload reads it
    /// again. A file that is missing or unreadable is logged once and plays as silence.
    /// </summary>
    [ModOwned("decoded sound files, read once per mod load")]
    public static class SampleBank
    {
        public sealed class Sample
        {
            public Sample(float[] data, int sampleRate)
            {
                Data = data;
                SampleRate = sampleRate;
            }

            /// <summary>Mono samples in [-1, 1).</summary>
            public float[] Data { get; }

            public int SampleRate { get; }

            public float DurationMs
            {
                get { return Data.Length * 1000f / SampleRate; }
            }
        }

        private static readonly Dictionary<string, Sample> Loaded = new Dictionary<string, Sample>(StringComparer.Ordinal);
        private static readonly HashSet<string> Failed = new HashSet<string>(StringComparer.Ordinal);
        private static string _directory;

        /// <summary>Where the files are read from. Settable so a test can point it at the repo's
        /// own <c>sounds/tiles</c>; setting it forgets everything read so far.</summary>
        public static string Directory
        {
            get { return _directory ?? Path.Combine(Paths.ConfigPath, "SongsOfConquestAccess", "sounds", "tiles"); }
            set
            {
                _directory = value;
                Loaded.Clear();
                Failed.Clear();
            }
        }

        /// <summary>The decoded file, or null where it could not be read.</summary>
        public static Sample Get(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return null;
            }

            Sample sample;
            if (Loaded.TryGetValue(fileName, out sample))
            {
                return sample;
            }

            if (Failed.Contains(fileName))
            {
                return null;
            }

            string path = Path.Combine(Directory, fileName);
            try
            {
                int channels;
                int sampleRate;
                float[] interleaved = WavAudioClipLoader.ReadPcm16(File.ReadAllBytes(path), out channels, out sampleRate);
                sample = new Sample(Downmix(interleaved, channels), sampleRate);
                Loaded[fileName] = sample;
                return sample;
            }
            catch (Exception exception)
            {
                Failed.Add(fileName);
                SocAccessMod.Instance?.LogWarning("Failed to load sound " + path + ": " + exception.Message);
                return null;
            }
        }

        private static float[] Downmix(float[] interleaved, int channels)
        {
            if (channels <= 1)
            {
                return interleaved;
            }

            int frames = interleaved.Length / channels;
            float[] mono = new float[frames];
            for (int frame = 0; frame < frames; frame++)
            {
                float sum = 0f;
                for (int channel = 0; channel < channels; channel++)
                {
                    sum += interleaved[frame * channels + channel];
                }

                mono[frame] = sum / channels;
            }

            return mono;
        }
    }
}
