using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using SongsOfConquestAccess.Scopes;
using SongsOfConquestAccess.Speech.Mac;

namespace SongsOfConquestAccess.Speech
{
    /// <summary>
    /// The one speech backend the mod owns: on Windows Prism's best backend (a running screen
    /// reader, else SAPI), on macOS the mod's own system voice (<see cref="MacSystemVoice"/>).
    /// </summary>
    [ModOwned("the screen reader backend")]
    public sealed class SpeechService : IDisposable
    {
        private readonly ManualLogSource _logger;
        private IntPtr _context = IntPtr.Zero;
        private IntPtr _backend = IntPtr.Zero;
        private PrismNative.BackendFeatures _backendFeatures;
        private bool _initialized;
        private MacSystemVoice _mac;

        public SpeechService(ManualLogSource logger)
        {
            _logger = logger;
        }

        /// <summary>Whether the mod itself must cut speech on a key press. A screen reader does that
        /// on its own; the system voice the mod streams has nobody else to do it.</summary>
        public bool StopsOnAnyKey
        {
            get { return _initialized && _mac != null; }
        }

        public bool Initialize()
        {
            if (_initialized)
            {
                return true;
            }

            if (Platform.IsMacOS)
            {
                return InitializeMac();
            }

            string prismPath = Path.Combine(Paths.GameRootPath, "prism.dll");
            if (!File.Exists(prismPath))
            {
                _logger.LogError("Prism.dll not found at: " + prismPath);
                return false;
            }

            try
            {
                _context = PrismNative.Init(IntPtr.Zero);
                if (_context == IntPtr.Zero)
                {
                    _logger.LogError("Prism initialization failed: prism_init returned null");
                    return false;
                }

                List<BackendDiagnosticInfo> registryBackends = LogRegistryDiagnostics();
                _backend = PrismNative.RegistryCreateBest(_context);
                if (_backend == IntPtr.Zero)
                {
                    _logger.LogError("Prism initialization failed: no available speech backend");
                    Dispose();
                    return false;
                }

                _backendFeatures = (PrismNative.BackendFeatures)PrismNative.BackendGetFeatures(_backend);
                _initialized = true;

                string backendName = PrismNative.BackendName(_backend) ?? "<unknown>";
                BackendDiagnosticInfo selectedInfo = FindBackendByName(registryBackends, backendName);
                _logger.LogInfo(
                    "Prism initialized. Backend: "
                    + backendName
                    + " (id="
                    + FormatBackendId(selectedInfo != null ? selectedInfo.Id : 0)
                    + ", priority="
                    + FormatPriority(selectedInfo)
                    + ", features=0x"
                    + ((ulong)_backendFeatures).ToString("X")
                    + " ["
                    + FormatFeatures(_backendFeatures)
                    + "])");
            }
            catch (DllNotFoundException ex)
            {
                _logger.LogError("Failed to load Prism.dll: " + ex.Message);
                Dispose();
            }
            catch (EntryPointNotFoundException ex)
            {
                _logger.LogError("Prism.dll does not expose the expected API: " + ex.Message);
                Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to initialize Prism: " + ex);
                Dispose();
            }

            return _initialized;
        }

        /// <summary>Once per frame: a backend that paces speech itself (the macOS system voice)
        /// plays what the frame queued and starts the next render. Nothing to do for Prism.</summary>
        public void Update()
        {
            if (_mac != null)
            {
                _mac.Update();
            }
        }

        // ---- macOS ----

        private bool InitializeMac()
        {
            Log.Install(_logger.LogInfo, _logger.LogWarning, _logger.LogError);
            return TryStartSystemVoice();
        }

        private bool TryStartSystemVoice()
        {
            MacSystemVoice mac = new MacSystemVoice();
            if (!mac.Start())
            {
                _logger.LogError("speech: no speech is available (the system voice failed)");
                return false;
            }

            _mac = mac;
            _initialized = true;
            _logger.LogInfo("speech: system voice, " + mac.Description);
            return true;
        }

        public void Speak(string text, bool interrupt)
        {
            if (!_initialized)
            {
                _logger.LogWarning("SpeechService dropped speech because it is not initialized");
                return;
            }

            if (string.IsNullOrEmpty(text))
            {
                _logger.LogWarning("SpeechService dropped empty speech text");
                return;
            }

            if (_mac != null)
            {
                _mac.Speak(text, interrupt);
                return;
            }

            if (_backend == IntPtr.Zero)
            {
                _logger.LogWarning("SpeechService dropped speech because no active speech backend is available");
                return;
            }

            PrismNative.PrismError error = PrismNative.PrismError.NotImplemented;

            if ((_backendFeatures & PrismNative.BackendFeatures.SupportsOutput) != 0)
            {
                error = PrismNative.BackendOutput(_backend, text, interrupt);
                if (error == PrismNative.PrismError.Ok)
                {
                    return;
                }

                _logger.LogWarning("Prism output failed (" + FormatError(error) + "); falling back to speech");
            }

            if ((_backendFeatures & PrismNative.BackendFeatures.SupportsSpeak) == 0)
            {
                _logger.LogWarning("SpeechService dropped speech because Prism backend supports neither output nor speech");
                return;
            }

            error = PrismNative.BackendSpeak(_backend, text, interrupt);
            if (error != PrismNative.PrismError.Ok)
            {
                _logger.LogError("Prism speech failed: " + FormatError(error));
            }
        }

        public void Silence()
        {
            if (!_initialized)
            {
                return;
            }

            if (_mac != null)
            {
                _mac.Silence();
                return;
            }

            if (_backend == IntPtr.Zero)
            {
                return;
            }

            if ((_backendFeatures & PrismNative.BackendFeatures.SupportsStop) == 0)
            {
                return;
            }

            _logger.LogInfo("SpeechService silencing speech");
            PrismNative.PrismError error = PrismNative.BackendStop(_backend);
            if (error != PrismNative.PrismError.Ok && error != PrismNative.PrismError.NotSpeaking)
            {
                _logger.LogWarning("Prism stop failed: " + FormatError(error));
            }
        }

        public void Dispose()
        {
            if (_mac != null)
            {
                try
                {
                    _mac.Stop();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("macOS system voice stop failed: " + ex.Message);
                }

                _mac = null;
            }

            if (_backend != IntPtr.Zero)
            {
                try
                {
                    if ((_backendFeatures & PrismNative.BackendFeatures.SupportsStop) != 0)
                    {
                        PrismNative.BackendStop(_backend);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Prism stop during dispose failed: " + ex.Message);
                }

                try
                {
                    PrismNative.BackendFree(_backend);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Prism backend free failed: " + ex.Message);
                }
            }

            if (_context != IntPtr.Zero)
            {
                try
                {
                    PrismNative.Shutdown(_context);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Prism shutdown failed: " + ex.Message);
                }
            }

            _backend = IntPtr.Zero;
            _context = IntPtr.Zero;
            _backendFeatures = 0;
            _initialized = false;
        }

        private static string FormatError(PrismNative.PrismError error)
        {
            return error + ": " + PrismNative.ErrorString(error);
        }

        private List<BackendDiagnosticInfo> LogRegistryDiagnostics()
        {
            List<BackendDiagnosticInfo> backends = new List<BackendDiagnosticInfo>();
            try
            {
                UIntPtr countValue = PrismNative.RegistryCount(_context);
                ulong count = countValue.ToUInt64();
                _logger.LogInfo("Prism registry contains " + count + " backend(s)");

                for (ulong index = 0; index < count; index++)
                {
                    ulong id = PrismNative.RegistryIdAt(_context, new UIntPtr(index));
                    string name = PrismNative.RegistryName(_context, id) ?? "<unknown>";
                    int priority = PrismNative.RegistryPriority(_context, id);
                    backends.Add(new BackendDiagnosticInfo(id, name, priority));
                    _logger.LogInfo(
                        "Prism registry backend: id="
                        + FormatBackendId(id)
                        + ", name="
                        + name
                        + ", priority="
                        + priority);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Prism registry diagnostics failed: " + ex.Message);
            }

            return backends;
        }

        private static BackendDiagnosticInfo FindBackendByName(List<BackendDiagnosticInfo> backends, string name)
        {
            if (backends == null || string.IsNullOrEmpty(name))
            {
                return null;
            }

            BackendDiagnosticInfo match = null;
            for (int i = 0; i < backends.Count; i++)
            {
                BackendDiagnosticInfo backend = backends[i];
                if (backend == null || !string.Equals(backend.Name, name, StringComparison.Ordinal))
                {
                    continue;
                }

                if (match != null)
                {
                    return null;
                }

                match = backend;
            }

            return match;
        }

        private static string FormatBackendId(ulong id)
        {
            return id == 0 ? "<unknown>" : "0x" + id.ToString("X16");
        }

        private static string FormatPriority(BackendDiagnosticInfo info)
        {
            return info != null ? info.Priority.ToString() : "<unknown>";
        }

        private static string FormatFeatures(PrismNative.BackendFeatures features)
        {
            if (features == 0)
            {
                return "none";
            }

            List<string> names = new List<string>();
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportedAtRuntime, "SupportedAtRuntime");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsSpeak, "SupportsSpeak");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsSpeakToMemory, "SupportsSpeakToMemory");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsBraille, "SupportsBraille");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsOutput, "SupportsOutput");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsIsSpeaking, "SupportsIsSpeaking");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsStop, "SupportsStop");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsPause, "SupportsPause");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsResume, "SupportsResume");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsSetVolume, "SupportsSetVolume");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetVolume, "SupportsGetVolume");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsSetRate, "SupportsSetRate");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetRate, "SupportsGetRate");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsSetPitch, "SupportsSetPitch");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetPitch, "SupportsGetPitch");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsRefreshVoices, "SupportsRefreshVoices");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsCountVoices, "SupportsCountVoices");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetVoiceName, "SupportsGetVoiceName");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetVoiceLanguage, "SupportsGetVoiceLanguage");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetVoice, "SupportsGetVoice");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsSetVoice, "SupportsSetVoice");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetChannels, "SupportsGetChannels");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetSampleRate, "SupportsGetSampleRate");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsGetBitDepth, "SupportsGetBitDepth");
            AddFeatureName(names, features, PrismNative.BackendFeatures.PerformsSilenceTrimmingOnSpeak, "PerformsSilenceTrimmingOnSpeak");
            AddFeatureName(names, features, PrismNative.BackendFeatures.PerformsSilenceTrimmingOnSpeakToMemory, "PerformsSilenceTrimmingOnSpeakToMemory");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsSpeakSsml, "SupportsSpeakSsml");
            AddFeatureName(names, features, PrismNative.BackendFeatures.SupportsSpeakToMemorySsml, "SupportsSpeakToMemorySsml");
            return names.Count > 0 ? string.Join(", ", names.ToArray()) : "unknown";
        }

        private static void AddFeatureName(
            List<string> names,
            PrismNative.BackendFeatures features,
            PrismNative.BackendFeatures feature,
            string name)
        {
            if ((features & feature) != 0)
            {
                names.Add(name);
            }
        }

        private sealed class BackendDiagnosticInfo
        {
            public BackendDiagnosticInfo(ulong id, string name, int priority)
            {
                Id = id;
                Name = name;
                Priority = priority;
            }

            public ulong Id { get; private set; }

            public string Name { get; private set; }

            public int Priority { get; private set; }
        }
    }
}
