using System;

namespace SongsOfConquestAccess.Audio
{
    /// <summary>Where a spoken line comes from, heard from the map cursor: tiles east (negative is
    /// west) and north (negative is south, "behind"), and levels of elevation above the cursor's
    /// tile (negative is below).</summary>
    public struct SpatialPlacement
    {
        public SpatialPlacement(float east, float north, float height)
        {
            East = east;
            North = north;
            Height = height;
        }

        public float East { get; }

        public float North { get; }

        public float Height { get; }
    }

    /// <summary>
    /// A head model run once over a rendered line, in plain C#: mono speech in, a stereo image out,
    /// baked into the samples so the AudioSource plays it flat. The cues are Loadstar's (Endless
    /// Space 2's and Wrath's spatializer), each independent of the others:
    ///
    /// - East and west: a constant-power pan whose level difference is capped at
    ///   <see cref="MaxIldDb"/>, the far ear delayed by up to <see cref="MaxItdSeconds"/> on the
    ///   Woodworth curve, and a treble cut on the far ear only (head shadow) scaled by how far to
    ///   the side the line is.
    /// - Behind (south of the cursor; north is ahead): a treble cut on the whole line, none at due
    ///   east or west, growing to <see cref="RearMaxCutDb"/> at due south, scaled by the rear cue's
    ///   strength.
    /// - Above and below: a tilt, treble up and bass down above, the reverse below,
    ///   <see cref="ElevationDbPerLevel"/> per level of height up to <see cref="ElevationMaxDb"/>,
    ///   scaled by the elevation cue's strength.
    ///
    /// Then the gain (the boost), and a soft limiter so a boosted line never clips.
    /// </summary>
    public static class HeadModel
    {
        /// <summary>The far ear's largest delay, at the side: a head's width over the speed of sound.</summary>
        public const double MaxItdSeconds = 0.0006;

        /// <summary>The level difference between the ears at the side. Finite, so the far ear keeps the
        /// signal the delay is heard in.</summary>
        public const float MaxIldDb = 12f;

        /// <summary>Steepens the pan near the centre, so a result one tile to the side is heard to the side.</summary>
        public const float PanExponent = 0.82f;

        /// <summary>Within this many tiles the pan follows the sideways offset; beyond it, the bearing.</summary>
        public const float PanWidthTiles = 3f;

        public const float ShadowCornerHz = 1500f;
        public const float ShadowMaxDb = 8f;
        public const float RearCornerHz = 3000f;
        public const float RearMaxCutDb = 10f;
        public const float ElevationCornerHz = 1000f;
        public const float ElevationDbPerLevel = 3f;
        public const float ElevationMaxDb = 9f;

        /// <summary>Above this the limiter bends the waveform towards, never past, full scale.</summary>
        public const float LimiterThreshold = 0.8f;

        /// <summary>The cues for one placement, before any sample is touched.</summary>
        public struct Cues
        {
            /// <summary>-1 at the left ear, +1 at the right, after the centre expansion.</summary>
            public float Pan;
            public float ItdSeconds;
            public float ShadowDb;
            public float RearDb;
            public float ElevationDb;
        }

        public static Cues CuesFor(SpatialPlacement placement, float rearStrength, float elevationStrength)
        {
            Cues cues = new Cues();
            float east = placement.East;
            float north = placement.North;
            float distance = (float)Math.Sqrt(east * east + north * north);
            if (distance > 1e-4f)
            {
                float lateral = Clamp(east / Math.Max(distance, PanWidthTiles), -1f, 1f);
                if (lateral != 0f)
                {
                    lateral = Math.Sign(lateral) * (float)Math.Pow(Math.Abs(lateral), PanExponent);
                }

                cues.Pan = lateral;
                float side = Math.Abs(lateral);
                double theta = Math.Asin(Clamp(side, 0f, 1f));
                double woodworth = (theta + side) / (Math.PI / 2.0 + 1.0);
                cues.ItdSeconds = (float)(MaxItdSeconds * woodworth);
                cues.ShadowDb = -ShadowMaxDb * side;

                float northFraction = Clamp(north / distance, -1f, 1f);
                if (northFraction < 0f)
                {
                    cues.RearDb = RearMaxCutDb * northFraction * Clamp(rearStrength, 0f, 1f);
                }
            }

            float elevation = Clamp(placement.Height * ElevationDbPerLevel, -ElevationMaxDb, ElevationMaxDb);
            cues.ElevationDb = elevation * Clamp(elevationStrength, 0f, 1f);
            return cues;
        }

        /// <summary>The line placed at <paramref name="placement"/>, as interleaved stereo at the
        /// same rate. The far ear's delay adds a few frames of tail.</summary>
        public static float[] Render(
            float[] mono,
            int sampleRate,
            SpatialPlacement placement,
            float rearStrength,
            float elevationStrength,
            float gain)
        {
            Cues cues = CuesFor(placement, rearStrength, elevationStrength);
            double itdFrames = cues.ItdSeconds * sampleRate;
            int tail = (int)Math.Ceiling(itdFrames) + 1;
            int frames = mono.Length + tail;

            // The cues on the whole line first: behind, and above or below.
            float[] line = new float[frames];
            Array.Copy(mono, line, mono.Length);
            if (cues.RearDb != 0f)
            {
                Shelf.High(sampleRate, RearCornerHz, cues.RearDb).ProcessInPlace(line);
            }

            if (cues.ElevationDb != 0f)
            {
                // A tilt about the corner: the treble moves by the whole amount against the bass, and
                // the line as a whole is moved back by half, so height changes the colour and not
                // the loudness.
                Shelf.High(sampleRate, ElevationCornerHz, cues.ElevationDb).ProcessInPlace(line);
                float level = (float)Math.Pow(10.0, -cues.ElevationDb / 40.0);
                for (int i = 0; i < line.Length; i++)
                {
                    line[i] *= level;
                }
            }

            float nearGain;
            float farGain;
            EarGains(cues.Pan, out nearGain, out farGain);
            Shelf shadow = cues.ShadowDb != 0f ? Shelf.High(sampleRate, ShadowCornerHz, cues.ShadowDb) : null;
            bool rightIsNear = cues.Pan >= 0f;
            int whole = (int)itdFrames;
            float fraction = (float)(itdFrames - whole);

            float[] output = new float[frames * 2];
            for (int i = 0; i < frames; i++)
            {
                float near = line[i];
                int d0 = i - whole;
                int d1 = d0 - 1;
                float s0 = d0 >= 0 ? line[d0] : 0f;
                float s1 = d1 >= 0 ? line[d1] : 0f;
                float far = s0 + (s1 - s0) * fraction;
                if (shadow != null)
                {
                    far = shadow.Process(far);
                }

                float left = (rightIsNear ? far * farGain : near * nearGain) * gain;
                float right = (rightIsNear ? near * nearGain : far * farGain) * gain;
                output[i * 2] = Limit(left);
                output[i * 2 + 1] = Limit(right);
            }

            return output;
        }

        /// <summary>Constant-power gains for the near and far ear, the level difference capped at
        /// <see cref="MaxIldDb"/>. At the centre both are 0.707.</summary>
        public static void EarGains(float pan, out float near, out float far)
        {
            float magnitude = Clamp(Math.Abs(pan), 0f, 1f);
            float farRaw = (float)Math.Pow(10.0, -MaxIldDb * magnitude / 20.0);
            float norm = 1f / (float)Math.Sqrt(1f + farRaw * farRaw);
            near = norm;
            far = farRaw * norm;
        }

        /// <summary>Unchanged up to <see cref="LimiterThreshold"/>; above it, bent smoothly towards
        /// full scale and never past it.</summary>
        public static float Limit(float sample)
        {
            float magnitude = Math.Abs(sample);
            if (magnitude <= LimiterThreshold)
            {
                return sample;
            }

            float headroom = 1f - LimiterThreshold;
            float bent = LimiterThreshold + headroom * (float)Math.Tanh((magnitude - LimiterThreshold) / headroom);
            return sample < 0f ? -bent : bent;
        }

        private static float Clamp(float value, float minimum, float maximum)
        {
            return value < minimum ? minimum : value > maximum ? maximum : value;
        }

        /// <summary>An RBJ-cookbook high shelf (slope 1), the shape Loadstar's cues use.</summary>
        private sealed class Shelf
        {
            private double _b0;
            private double _b1;
            private double _b2;
            private double _a1;
            private double _a2;
            private double _z1;
            private double _z2;

            public static Shelf High(int sampleRate, float cornerHz, float gainDb)
            {
                double a = Math.Pow(10.0, gainDb / 40.0);
                double w0 = 2.0 * Math.PI * Math.Min(cornerHz, sampleRate * 0.45) / sampleRate;
                double cos = Math.Cos(w0);
                double alpha = Math.Sin(w0) / 2.0 * Math.Sqrt(2.0);
                double k = 2.0 * Math.Sqrt(a) * alpha;
                double a0 = (a + 1) - (a - 1) * cos + k;
                Shelf shelf = new Shelf();
                shelf._b0 = a * ((a + 1) + (a - 1) * cos + k) / a0;
                shelf._b1 = -2.0 * a * ((a - 1) + (a + 1) * cos) / a0;
                shelf._b2 = a * ((a + 1) + (a - 1) * cos - k) / a0;
                shelf._a1 = 2.0 * ((a - 1) - (a + 1) * cos) / a0;
                shelf._a2 = ((a + 1) - (a - 1) * cos - k) / a0;
                return shelf;
            }

            public float Process(float x)
            {
                double y = _b0 * x + _z1;
                _z1 = _b1 * x - _a1 * y + _z2;
                _z2 = _b2 * x - _a2 * y;
                return (float)y;
            }

            public void ProcessInPlace(float[] buffer)
            {
                for (int i = 0; i < buffer.Length; i++)
                {
                    buffer[i] = Process(buffer[i]);
                }
            }
        }
    }
}
