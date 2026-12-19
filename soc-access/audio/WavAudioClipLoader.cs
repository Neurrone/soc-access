using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SongsOfConquestAccess.Audio
{
    public static class WavAudioClipLoader
    {
        public static AudioClip Load(string path, string clipName)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Missing WAV path");
            }

            int channels;
            int sampleRate;
            float[] samples = ReadPcm16(File.ReadAllBytes(path), out channels, out sampleRate);
            AudioClip clip = AudioClip.Create(
                string.IsNullOrWhiteSpace(clipName) ? "SongsOfConquestAccess_Wav" : clipName,
                samples.Length / channels,
                channels,
                sampleRate,
                false);
            ClipSamples.Set(clip, samples);
            return clip;
        }

        /// <summary>A 16-bit PCM WAV file's samples as floats in [-1, 1), interleaved when it has
        /// more than one channel. Pure, so a test can read the mod's own sound files.</summary>
        public static float[] ReadPcm16(byte[] bytes, out int channels, out int sampleRate)
        {
            using (BinaryReader reader = new BinaryReader(new MemoryStream(bytes)))
            {
                ExpectFourCc(reader, "RIFF");
                reader.ReadInt32();
                ExpectFourCc(reader, "WAVE");

                short audioFormat = 0;
                short channelCount = 0;
                int rate = 0;
                short bitsPerSample = 0;
                byte[] data = null;

                while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
                {
                    string chunkId = ReadFourCc(reader);
                    int chunkSize = reader.ReadInt32();
                    long nextChunk = reader.BaseStream.Position + chunkSize;
                    if (chunkId == "fmt ")
                    {
                        audioFormat = reader.ReadInt16();
                        channelCount = reader.ReadInt16();
                        rate = reader.ReadInt32();
                        reader.ReadInt32();
                        reader.ReadInt16();
                        bitsPerSample = reader.ReadInt16();
                    }
                    else if (chunkId == "data")
                    {
                        data = reader.ReadBytes(chunkSize);
                    }

                    reader.BaseStream.Position = nextChunk + (chunkSize % 2);
                }

                if (audioFormat != 1)
                {
                    throw new InvalidDataException("Only PCM WAV files are supported");
                }

                if (channelCount <= 0 || rate <= 0)
                {
                    throw new InvalidDataException("WAV format chunk is incomplete");
                }

                if (bitsPerSample != 16)
                {
                    throw new InvalidDataException("Only 16-bit WAV files are supported");
                }

                if (data == null || data.Length == 0)
                {
                    throw new InvalidDataException("WAV data chunk is missing");
                }

                int sampleCount = data.Length / 2;
                float[] samples = new float[sampleCount];
                for (int i = 0; i < sampleCount; i++)
                {
                    short value = BitConverter.ToInt16(data, i * 2);
                    samples[i] = value / 32768f;
                }

                channels = channelCount;
                sampleRate = rate;
                return samples;
            }
        }

        private static void ExpectFourCc(BinaryReader reader, string expected)
        {
            string actual = ReadFourCc(reader);
            if (actual != expected)
            {
                throw new InvalidDataException("Expected " + expected + " chunk, found " + actual);
            }
        }

        private static string ReadFourCc(BinaryReader reader)
        {
            return Encoding.ASCII.GetString(reader.ReadBytes(4));
        }
    }
}
