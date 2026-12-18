using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using BepInEx.Logging;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.Speech.Mac;

namespace SongsOfConquestAccess.Speech
{
    /// <summary>
    /// The spatial voice on Windows: a Prism backend of its own, apart from the screen reader's,
    /// that renders each line to memory. OneCore when Prism has it, else SAPI; never a screen
    /// reader. Everything that touches the backend runs on one worker thread of its own, because
    /// prism_backend_speak_to_memory returns only once the line is rendered: the main thread only
    /// posts the next line or the next settings and never waits. Only the newest line asked for is
    /// rendered; one asked for while another renders replaces any still waiting.
    /// </summary>
    [ModOwned("the spatial voice's own Prism backend, disposed in Stop")]
    public sealed class PrismMemoryVoice : ISpatialRenderer
    {
        private readonly ManualLogSource _logger;
        private readonly object _gate = new object();
        private readonly Thread _thread;

        // Posted by the main thread, taken by the worker, under _gate.
        private bool _stop;
        private string _text;
        private int _textGeneration;
        private bool _hasText;
        private bool _configDirty;
        private string _voiceName = string.Empty;
        private int _rate = 50;
        private int _volume = 100;

        // Published by the worker.
        private volatile bool _ready;
        private volatile SpatialVoiceEntry[] _voices = new SpatialVoiceEntry[0];
        private volatile int _defaultVoice = -1;
        private volatile Action<float[], int, int> _rendered;

        // The worker's own.
        private IntPtr _context = IntPtr.Zero;
        private IntPtr _backend = IntPtr.Zero;
        private string _backendName;
        private PrismNative.AudioCallback _callback;
        private float[] _buffer = new float[1 << 16];
        private int _count;
        private int _channels;
        private int _sampleRate;
        private bool _loggedFirstRender;
        private string _failedSetting;

        public PrismMemoryVoice(ManualLogSource logger)
        {
            _logger = logger;
            _thread = new Thread(Run);
            _thread.IsBackground = true;
            _thread.Name = "SongsOfConquestAccess spatial voice";
            _thread.Start();
        }

        public bool Ready
        {
            get { return _ready; }
        }

        public IReadOnlyList<SpatialVoiceEntry> Voices
        {
            get { return _voices; }
        }

        public int DefaultVoice
        {
            get { return _defaultVoice; }
        }

        public bool SetsVolume
        {
            get { return true; }
        }

        public Action<float[], int, int> Rendered
        {
            set { _rendered = value; }
        }

        public void Configure(string voiceName, int rate, int volume)
        {
            lock (_gate)
            {
                _voiceName = voiceName ?? string.Empty;
                _rate = rate;
                _volume = volume;
                _configDirty = true;
                Monitor.PulseAll(_gate);
            }
        }

        public void Render(string text, int generation)
        {
            lock (_gate)
            {
                _text = text;
                _textGeneration = generation;
                _hasText = true;
                Monitor.PulseAll(_gate);
            }
        }

        public void Update()
        {
        }

        /// <summary>Ask the worker to finish and wait a little for it. A line being rendered cannot
        /// be cut short; if it outlasts the wait, the worker frees the backend itself when the
        /// render returns.</summary>
        public void Dispose()
        {
            _rendered = null;
            lock (_gate)
            {
                _stop = true;
                Monitor.PulseAll(_gate);
            }

            if (!_thread.Join(2000))
            {
                _logger.LogWarning("spatial voice: the worker is still rendering; it will free the backend when it returns");
            }
        }

        // ---- the worker ----

        private void Run()
        {
            try
            {
                if (!Open())
                {
                    return;
                }

                while (true)
                {
                    string text = null;
                    int generation = 0;
                    bool configure;
                    string voiceName;
                    int rate;
                    int volume;
                    lock (_gate)
                    {
                        while (!_stop && !_hasText && !_configDirty)
                        {
                            Monitor.Wait(_gate);
                        }

                        if (_stop)
                        {
                            return;
                        }

                        configure = _configDirty;
                        _configDirty = false;
                        voiceName = _voiceName;
                        rate = _rate;
                        volume = _volume;
                        if (_hasText)
                        {
                            text = _text;
                            generation = _textGeneration;
                            _hasText = false;
                            _text = null;
                        }
                    }

                    if (configure)
                    {
                        Apply(voiceName, rate, volume);
                    }

                    if (text != null)
                    {
                        RenderNow(text, generation);
                    }
                }
            }
            catch (Exception exception)
            {
                _logger.LogError("spatial voice: the worker failed: " + exception);
            }
            finally
            {
                _ready = false;
                Close();
            }
        }

        private bool Open()
        {
            _context = PrismNative.Init(IntPtr.Zero);
            if (_context == IntPtr.Zero)
            {
                _logger.LogError("spatial voice: prism_init returned null");
                return false;
            }

            ulong[] candidates = { PrismNative.BackendOneCore, PrismNative.BackendSapi };
            for (int i = 0; i < candidates.Length && _backend == IntPtr.Zero; i++)
            {
                ulong id = candidates[i];
                string name = PrismNative.RegistryName(_context, id) ?? id.ToString("X16");
                if (!PrismNative.RegistryExists(_context, id))
                {
                    _logger.LogInfo("spatial voice: Prism has no " + name + " backend");
                    continue;
                }

                IntPtr backend = PrismNative.RegistryCreate(_context, id);
                if (backend == IntPtr.Zero)
                {
                    _logger.LogInfo("spatial voice: Prism backend " + name + " could not be created");
                    continue;
                }

                PrismNative.PrismError error = PrismNative.BackendInitialize(backend);
                PrismNative.BackendFeatures features = (PrismNative.BackendFeatures)PrismNative.BackendGetFeatures(backend);
                if ((error != PrismNative.PrismError.Ok && error != PrismNative.PrismError.AlreadyInitialized)
                    || (features & PrismNative.BackendFeatures.SupportsSpeakToMemory) == 0)
                {
                    _logger.LogInfo("spatial voice: Prism backend " + name + " cannot render to memory (" + error + ", features 0x" + ((ulong)features).ToString("X") + ")");
                    PrismNative.BackendFree(backend);
                    continue;
                }

                _backend = backend;
                _backendName = name;
            }

            if (_backend == IntPtr.Zero)
            {
                _logger.LogError("spatial voice: no Prism backend renders to memory; the spatial voice is off");
                return false;
            }

            _callback = OnAudio;
            ReadVoices();
            float rate;
            float volume;
            PrismNative.PrismError rateError = PrismNative.BackendGetRate(_backend, out rate);
            PrismNative.PrismError volumeError = PrismNative.BackendGetVolume(_backend, out volume);
            _logger.LogInfo(
                "spatial voice: Prism backend " + _backendName
                + ", " + _voices.Length + " voice(s), default "
                + (_defaultVoice >= 0 && _defaultVoice < _voices.Length ? _voices[_defaultVoice].Name : "unknown")
                + ", rate " + (rateError == PrismNative.PrismError.Ok ? rate.ToString("0.###") : rateError.ToString())
                + ", volume " + (volumeError == PrismNative.PrismError.Ok ? volume.ToString("0.###") : volumeError.ToString()));
            _ready = true;
            return true;
        }

        private void ReadVoices()
        {
            UIntPtr count;
            if (PrismNative.BackendCountVoices(_backend, out count) != PrismNative.PrismError.Ok)
            {
                return;
            }

            int total = (int)count.ToUInt32();
            SpatialVoiceEntry[] voices = new SpatialVoiceEntry[total];
            for (int i = 0; i < total; i++)
            {
                string name;
                string language;
                PrismNative.BackendGetVoiceName(_backend, i, out name);
                PrismNative.BackendGetVoiceLanguage(_backend, i, out language);
                name = string.IsNullOrEmpty(name) ? (i + 1).ToString() : name;
                voices[i] = new SpatialVoiceEntry(name, name, language);
            }

            UIntPtr current;
            if (PrismNative.BackendGetVoice(_backend, out current) == PrismNative.PrismError.Ok)
            {
                _defaultVoice = (int)current.ToUInt32();
            }

            _voices = voices;
        }

        private void Apply(string voiceName, int rate, int volume)
        {
            int voice = _defaultVoice;
            SpatialVoiceEntry[] voices = _voices;
            for (int i = 0; i < voices.Length; i++)
            {
                if (!string.IsNullOrEmpty(voiceName) && string.Equals(voices[i].Key, voiceName, StringComparison.Ordinal))
                {
                    voice = i;
                    break;
                }
            }

            if (voice >= 0)
            {
                Check("voice", PrismNative.BackendSetVoice(_backend, new UIntPtr((uint)voice)));
            }

            Check("rate", PrismNative.BackendSetRate(_backend, Clamp01(rate / 100f)));
            Check("volume", PrismNative.BackendSetVolume(_backend, Clamp01(volume / 100f)));
        }

        private void Check(string setting, PrismNative.PrismError error)
        {
            if (error != PrismNative.PrismError.Ok && _failedSetting != setting)
            {
                _failedSetting = setting;
                _logger.LogWarning("spatial voice: setting the " + setting + " failed: " + error);
            }
        }

        private void RenderNow(string text, int generation)
        {
            _count = 0;
            _channels = 0;
            _sampleRate = 0;
            Stopwatch watch = Stopwatch.StartNew();
            PrismNative.PrismError error = PrismNative.BackendSpeakToMemory(_backend, text, _callback);
            double renderMs = watch.Elapsed.TotalMilliseconds;
            if (error != PrismNative.PrismError.Ok)
            {
                _logger.LogWarning("spatial voice: rendering failed: " + error);
                return;
            }

            if (_count == 0 || _sampleRate <= 0)
            {
                _logger.LogWarning("spatial voice: the render delivered no audio");
                return;
            }

            int channels = Math.Max(1, _channels);
            int frames = _count / channels;
            float[] mono = new float[frames];
            for (int frame = 0; frame < frames; frame++)
            {
                float sum = 0f;
                for (int channel = 0; channel < channels; channel++)
                {
                    sum += _buffer[frame * channels + channel];
                }

                mono[frame] = sum / channels;
            }

            float[] trimmed = SpeechAudio.Trim(mono, mono.Length, _sampleRate);
            if (trimmed.Length == 0)
            {
                return;
            }

            SpeechAudio.FadeEdges(trimmed, _sampleRate);
            if (!_loggedFirstRender)
            {
                _loggedFirstRender = true;
                _logger.LogInfo(
                    "spatial voice: first render, " + _count + " samples, " + channels + " channel(s) at "
                    + _sampleRate + " Hz, " + trimmed.Length + " frames after trimming, "
                    + renderMs.ToString("0.0") + " ms for " + text.Length + " characters");
            }

            Action<float[], int, int> rendered = _rendered;
            if (rendered != null)
            {
                rendered(trimmed, _sampleRate, generation);
            }
        }

        /// <summary>Prism hands over the audio here, on the worker, during the render.</summary>
        private void OnAudio(IntPtr userdata, IntPtr samples, UIntPtr sampleCount, UIntPtr channels, UIntPtr sampleRate)
        {
            try
            {
                int count = (int)sampleCount.ToUInt32();
                _channels = (int)channels.ToUInt32();
                _sampleRate = (int)sampleRate.ToUInt32();
                if (count <= 0 || samples == IntPtr.Zero)
                {
                    return;
                }

                if (_count + count > _buffer.Length)
                {
                    Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, _count + count));
                }

                Marshal.Copy(samples, _buffer, _count, count);
                _count += count;
            }
            catch (Exception exception)
            {
                _logger.LogError("spatial voice: the audio callback failed: " + exception.Message);
            }
        }

        private void Close()
        {
            if (_backend != IntPtr.Zero)
            {
                try
                {
                    PrismNative.BackendFree(_backend);
                }
                catch (Exception exception)
                {
                    _logger.LogWarning("spatial voice: freeing the backend failed: " + exception.Message);
                }

                _backend = IntPtr.Zero;
            }

            if (_context != IntPtr.Zero)
            {
                try
                {
                    PrismNative.Shutdown(_context);
                }
                catch (Exception exception)
                {
                    _logger.LogWarning("spatial voice: Prism shutdown failed: " + exception.Message);
                }

                _context = IntPtr.Zero;
            }
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }
    }
}
