using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using BepInEx.Logging;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.Speech.Mac;

namespace SongsOfConquestAccess.Speech
{
    /// <summary>What <see cref="SpeechPipeline"/> hands a placed line to.</summary>
    public interface ISpatialVoice
    {
        /// <summary>Whether a line handed over now would be heard.</summary>
        bool Ready { get; }

        /// <summary>Speak <paramref name="text"/> from <paramref name="placement"/>, cutting off the
        /// line before it.</summary>
        void Speak(string text, SpatialPlacement placement);

        /// <summary>Speak each line from its own placement in turn, each once the one before has
        /// played, cutting off the line before them. Anything else spoken, or a stop, drops the rest.</summary>
        void SpeakInTurn(IList<KeyValuePair<string, SpatialPlacement>> lines);

        /// <summary>Stop the line playing or rendering, and any lines waiting their turn.</summary>
        void Stop();

        /// <summary>Once per frame, on the main thread.</summary>
        void Update();
    }

    /// <summary>
    /// The spatial system voice: a line is rendered to samples by the system voice
    /// (<see cref="ISpatialRenderer"/>), placed around the listener by <see cref="HeadModel"/>, and
    /// played by <see cref="SpatialVoicePlayer"/>. One line at a time: a new line, or
    /// <see cref="Stop"/>, drops the one playing and any render still in flight (by generation, since
    /// a render cannot be cut short). The head model runs on the thread that rendered the line; only
    /// the clip is made on the main thread, in <see cref="Update"/>.
    /// </summary>
    [ModOwned("the spatial system voice, disposed in Stop")]
    public sealed class SpatialVoice : ISpatialVoice, IDisposable
    {
        /// <summary>A line in turn that has not come back by then is given up, and the next one is spoken.</summary>
        private const double LineTimeoutSeconds = 5;

        private readonly ManualLogSource _logger;
        private readonly object _gate = new object();
        private readonly Queue<KeyValuePair<string, SpatialPlacement>> _inTurn = new Queue<KeyValuePair<string, SpatialPlacement>>();
        private readonly Stopwatch _waitingSince = new Stopwatch();
        private ISpatialRenderer _renderer;
        private int _generation;
        private Job _job; // the line being rendered, under _gate
        private float[] _readySamples; // a placed line waiting for the main thread, under _gate
        private int _readyRate;
        private bool _loggedFirstPlacement;

        private sealed class Job
        {
            public int Generation;
            public SpatialPlacement Placement;
            public float RearStrength;
            public float ElevationStrength;
            public float Gain;
        }

        public SpatialVoice(ManualLogSource logger)
        {
            _logger = logger;
        }

        /// <summary>Bring the system voice up: Prism's own backend on a worker on Windows, AVSpeech on
        /// the Mac. Never a screen reader, never VoiceOver.</summary>
        public void Start()
        {
            try
            {
                _renderer = Platform.IsMacOS ? (ISpatialRenderer)new MacSpatialVoice() : new PrismMemoryVoice(_logger);
                _renderer.Rendered = OnRendered;
                ApplySettings();
            }
            catch (Exception exception)
            {
                _logger.LogError("spatial voice: could not start: " + exception);
                _renderer = null;
            }
        }

        public bool Ready
        {
            get { return _renderer != null && _renderer.Ready; }
        }

        /// <summary>The voices to choose from, empty until the voice is up.</summary>
        public IReadOnlyList<SpatialVoiceEntry> Voices
        {
            get { return _renderer != null ? _renderer.Voices : new SpatialVoiceEntry[0]; }
        }

        /// <summary>The index of the voice that speaks when none is chosen, or -1.</summary>
        public int DefaultVoice
        {
            get { return _renderer != null ? _renderer.DefaultVoice : -1; }
        }

        /// <summary>The voice, rate and volume settings were written: the next line uses them.</summary>
        public void ApplySettings()
        {
            if (_renderer != null)
            {
                _renderer.Configure(ModSettings.SpatialVoiceName, ModSettings.SpatialVoiceRate, ModSettings.SpatialVoiceVolume);
            }
        }

        public void Speak(string text, SpatialPlacement placement)
        {
            _inTurn.Clear();
            SpeakLine(text, placement);
        }

        /// <summary>The Speech tab's Preview and the look-around sweep. Anything else spoken, or a
        /// key, stops the rest.</summary>
        public void SpeakInTurn(IList<KeyValuePair<string, SpatialPlacement>> lines)
        {
            Stop();
            for (int i = 0; i < lines.Count; i++)
            {
                _inTurn.Enqueue(lines[i]);
            }
        }

        public void Stop()
        {
            Interlocked.Increment(ref _generation);
            lock (_gate)
            {
                _job = null;
                _readySamples = null;
            }

            _inTurn.Clear();
            _waitingSince.Reset();
            SpatialVoicePlayer.Stop();
        }

        public void Update()
        {
            if (_renderer == null)
            {
                return;
            }

            _renderer.Update();
            float[] samples;
            int rate;
            lock (_gate)
            {
                samples = _readySamples;
                rate = _readyRate;
                _readySamples = null;
            }

            if (samples != null)
            {
                _waitingSince.Reset();
                SpatialVoicePlayer.Play(samples, rate);
            }

            if (_inTurn.Count > 0
                && !SpatialVoicePlayer.IsPlaying
                && (!_waitingSince.IsRunning || _waitingSince.Elapsed.TotalSeconds > LineTimeoutSeconds))
            {
                KeyValuePair<string, SpatialPlacement> line = _inTurn.Dequeue();
                SpeakLine(line.Key, line.Value);
            }
        }

        public void Dispose()
        {
            Stop();
            if (_renderer != null)
            {
                try
                {
                    _renderer.Dispose();
                }
                finally
                {
                    _renderer = null;
                }
            }
        }

        private void SpeakLine(string text, SpatialPlacement placement)
        {
            if (_renderer == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            int generation = Interlocked.Increment(ref _generation);
            SpatialVoicePlayer.Stop();
            Job job = new Job
            {
                Generation = generation,
                Placement = placement,
                RearStrength = ModSettings.SpatialRearCue / 100f,
                ElevationStrength = ModSettings.SpatialElevationCue / 100f,
                Gain = _renderer.SetsVolume
                    ? ModSettings.SpatialVoiceBoost / 100f
                    : ModSettings.SpatialVoiceVolume / 100f,
            };
            lock (_gate)
            {
                _job = job;
                _readySamples = null;
            }

            _waitingSince.Reset();
            _waitingSince.Start();
            _renderer.Render(text, generation);
        }

        /// <summary>A rendered line, on the thread that rendered it: placed here, played by
        /// <see cref="Update"/>, unless a newer line or a stop has come since.</summary>
        private void OnRendered(float[] mono, int sampleRate, int generation)
        {
            Job job;
            lock (_gate)
            {
                job = _job;
            }

            if (job == null || job.Generation != generation || mono == null || mono.Length == 0)
            {
                return;
            }

            Stopwatch watch = Stopwatch.StartNew();
            float[] stereo = HeadModel.Render(mono, sampleRate, job.Placement, job.RearStrength, job.ElevationStrength, job.Gain);
            if (!_loggedFirstPlacement)
            {
                _loggedFirstPlacement = true;
                _logger.LogInfo(
                    "spatial voice: first line placed, " + mono.Length + " frames at " + sampleRate
                    + " Hz in " + watch.Elapsed.TotalMilliseconds.ToString("0.0") + " ms");
            }

            lock (_gate)
            {
                if (_job == job)
                {
                    _readySamples = stereo;
                    _readyRate = sampleRate;
                    _job = null;
                }
            }
        }
    }
}
