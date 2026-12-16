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
    /// The one speech backend the mod owns.
    ///
    /// On Windows it is Prism's best backend (a running screen reader, else SAPI). On macOS the
    /// backend is chosen at start and again only when the "Speak through VoiceOver" setting
    /// changes, in this order:
    ///
    /// 1. VoiceOver through Prism, when that setting is on and the VoiceOver process runs.
    ///    VoiceOver is off by default because its announcement API cannot queue, so one line can
    ///    cut off the next, and the mod's speech leans on a queue.
    /// 2. A Prism plugin backend. Every *.dylib under ~/Library/Application Support/*/prism/
    ///    joins Prism's built-in backends, and the plugin backend with the highest priority that
    ///    initializes speaks. Built-in backends are never picked here.
    /// 3. The mod's own system voice (<see cref="MacSystemVoice"/>).
    ///
    /// Never Prism's "best" backend on the Mac: its VoiceOver backend speaks through an
    /// AppleScript command that starts VoiceOver when it is not running, and it reports itself
    /// supported whether or not VoiceOver runs. VoiceOver is therefore picked by name, and only
    /// while its process runs; the mod never starts it.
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
        private bool _preferVoiceOver; // the setting the current macOS choice was made with

        /// <summary>The leading word of the name Prism's built-in VoiceOver backend registers under.</summary>
        private const string VoiceOverPrefix = "VoiceOver";

        public SpeechService(ManualLogSource logger)
        {
            _logger = logger;
        }

        /// <summary>Whether the mod itself must cut speech on a key press. A screen reader does that
        /// on its own, and so does a Prism backend on a Mac; the system voice the mod streams has
        /// nobody else to do it.</summary>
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

        /// <summary>The "Speak through VoiceOver" setting was written: on macOS, choose the backend
        /// again when the value differs from the one the current choice was made with. Anything
        /// queued is lost.</summary>
        public void VoiceOverSettingChanged()
        {
            if (!Platform.IsMacOS || !_initialized || ModSettings.SpeakThroughVoiceOver == _preferVoiceOver)
            {
                return;
            }

            _logger.LogInfo("speech: the VoiceOver setting changed; choosing again");
            Dispose();
            Initialize();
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

            // A preload failure costs the Prism backends, not speech: the system voice needs no
            // library.
            NativeLoader.LoadPrism(Path.Combine(Paths.GameRootPath, "libprism.dylib"));

            _preferVoiceOver = ModSettings.SpeakThroughVoiceOver;
            if (_preferVoiceOver)
            {
                if (VoiceOverIsRunning())
                {
                    if (TryStartPrismMac(voiceOver: true))
                    {
                        return true;
                    }
                }
                else
                {
                    _logger.LogInfo("speech: VoiceOver is not running, so it is not used (the mod never starts it)");
                }
            }

            if (TryStartPrismMac(voiceOver: false))
            {
                return true;
            }

            return TryStartSystemVoice();
        }

        private bool TryStartSystemVoice()
        {
            MacSystemVoice mac = new MacSystemVoice();
            if (!mac.Start())
            {
                _logger.LogError("speech: no speech is available (no Prism backend answered and the system voice failed)");
                return false;
            }

            _mac = mac;
            _initialized = true;
            _logger.LogInfo("speech: system voice, " + mac.Description);
            return true;
        }

        /// <summary>Stand up one Prism backend on the Mac: VoiceOver by name, or else the best
        /// plugin backend. False, with the reason logged, when none answers.</summary>
        private bool TryStartPrismMac(bool voiceOver)
        {
            if (!NativeLoader.PrismLoaded)
            {
                _logger.LogError("speech: the Prism library is not loaded; no Prism backend can speak");
                return false;
            }

            try
            {
                IntPtr registry = IntPtr.Zero;
                if (!voiceOver)
                {
                    registry = BuildPluginRegistry();
                    if (registry == IntPtr.Zero)
                    {
                        return false;
                    }
                }

                PrismNative.PrismConfig config = new PrismNative.PrismConfig
                {
                    Version = PrismNative.ConfigVersion,
                    Registry = registry,
                };
                _context = PrismNative.InitWithConfig(ref config);
                if (registry != IntPtr.Zero)
                {
                    // The context holds its own reference; ours is done once init has taken it or
                    // failed.
                    PrismNative.RegistryRelease(registry);
                }

                if (_context == IntPtr.Zero)
                {
                    _logger.LogError("Prism initialization failed: prism_init returned null");
                    return false;
                }

                List<BackendDiagnosticInfo> candidates = Candidates(LogRegistryDiagnostics(), voiceOver);
                for (int i = 0; i < candidates.Count; i++)
                {
                    BackendDiagnosticInfo candidate = candidates[i];
                    IntPtr backend = PrismNative.RegistryCreate(_context, candidate.Id);
                    if (backend == IntPtr.Zero)
                    {
                        _logger.LogInfo("Prism: backend " + candidate.Name + " could not be created");
                        continue;
                    }

                    PrismNative.PrismError error = PrismNative.BackendInitialize(backend);
                    if (error != PrismNative.PrismError.Ok && error != PrismNative.PrismError.AlreadyInitialized)
                    {
                        _logger.LogInfo("Prism: backend " + candidate.Name + " did not initialize: " + FormatError(error));
                        PrismNative.BackendFree(backend);
                        continue;
                    }

                    _backend = backend;
                    _backendFeatures = (PrismNative.BackendFeatures)PrismNative.BackendGetFeatures(_backend);
                    _initialized = true;
                    _logger.LogInfo(
                        "speech: Prism backend "
                        + candidate.Name
                        + " (features=0x"
                        + ((ulong)_backendFeatures).ToString("X")
                        + " ["
                        + FormatFeatures(_backendFeatures)
                        + "])");
                    return true;
                }

                Dispose();
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to initialize Prism: " + ex);
                Dispose();
                return false;
            }
        }

        /// <summary>The backends to try, best first: VoiceOver alone, or every plugin backend.</summary>
        private List<BackendDiagnosticInfo> Candidates(List<BackendDiagnosticInfo> all, bool voiceOver)
        {
            List<BackendDiagnosticInfo> candidates = new List<BackendDiagnosticInfo>();
            if (voiceOver)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    if ((all[i].Name ?? string.Empty).StartsWith(VoiceOverPrefix, StringComparison.Ordinal))
                    {
                        candidates.Add(all[i]);
                    }
                }

                return candidates;
            }

            HashSet<string> builtIn = BuiltInBackendNames();
            for (int i = 0; i < all.Count; i++)
            {
                if (!builtIn.Contains(all[i].Name ?? string.Empty))
                {
                    candidates.Add(all[i]);
                }
            }

            // Highest priority first; a stable sort keeps the registry's order between equals.
            List<BackendDiagnosticInfo> sorted = new List<BackendDiagnosticInfo>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                int at = sorted.Count;
                while (at > 0 && sorted[at - 1].Priority < candidates[i].Priority)
                {
                    at--;
                }

                sorted.Insert(at, candidates[i]);
            }

            return sorted;
        }

        /// <summary>The names of Prism's built-in backends, read from its default registry.</summary>
        private static HashSet<string> BuiltInBackendNames()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            IntPtr context = PrismNative.Init(IntPtr.Zero);
            if (context == IntPtr.Zero)
            {
                return names;
            }

            try
            {
                ulong count = PrismNative.RegistryCount(context).ToUInt64();
                for (ulong index = 0; index < count; index++)
                {
                    ulong id = PrismNative.RegistryIdAt(context, new UIntPtr(index));
                    names.Add(PrismNative.RegistryName(context, id) ?? string.Empty);
                }
            }
            finally
            {
                PrismNative.Shutdown(context);
            }

            return names;
        }

        /// <summary>Every *.dylib under ~/Library/Application Support/*/prism/, sorted.</summary>
        public static List<string> PluginPaths()
        {
            List<string> paths = new List<string>();
            string home = Environment.GetEnvironmentVariable("HOME");
            if (string.IsNullOrEmpty(home))
            {
                home = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
            }

            if (string.IsNullOrEmpty(home))
            {
                return paths;
            }

            string support = Path.Combine(home, "Library/Application Support");
            try
            {
                if (!Directory.Exists(support))
                {
                    return paths;
                }

                foreach (string app in Directory.GetDirectories(support))
                {
                    if (Path.GetFileName(app).StartsWith(".", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string prismDir = Path.Combine(app, "prism");
                    if (!Directory.Exists(prismDir))
                    {
                        continue;
                    }

                    foreach (string file in Directory.GetFiles(prismDir, "*.dylib"))
                    {
                        paths.Add(file);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("Prism: looking for plugins failed: " + ex.Message);
            }

            paths.Sort(StringComparer.Ordinal);
            return paths;
        }

        /// <summary>Prism's built-in backends plus every plugin found; Zero when no plugin loaded,
        /// since the built-in set alone has nothing step 2 would pick.</summary>
        private IntPtr BuildPluginRegistry()
        {
            IntPtr builder = PrismNative.RegistryBuilderNew();
            if (builder == IntPtr.Zero)
            {
                _logger.LogWarning("Prism: no registry builder; plugins cannot be loaded");
                return IntPtr.Zero;
            }

            int loaded = 0;
            foreach (string path in PluginPaths())
            {
                UIntPtr count;
                PrismNative.PrismError error = PrismNative.RegistryBuilderAddLibrary(builder, path, -1, out count);
                if (error == PrismNative.PrismError.Ok)
                {
                    loaded++;
                    _logger.LogInfo("Prism: plugin loaded (" + count + " backend(s)): " + path);
                }
                else
                {
                    _logger.LogInfo("Prism: plugin not loaded (" + FormatError(error) + "): " + path);
                }
            }

            IntPtr registry = loaded > 0 ? PrismNative.RegistryFreeze(builder) : IntPtr.Zero;
            // Freezing spends the builder; it is still ours to free.
            PrismNative.RegistryBuilderFree(builder);
            if (loaded == 0)
            {
                _logger.LogInfo("Prism: no plugin found");
            }

            return registry;
        }

        /// <summary>Whether the VoiceOver process is running - asked of the running applications,
        /// never of the presence flag a screen reader may set.</summary>
        public static bool VoiceOverIsRunning()
        {
            IntPtr pool = ObjC.AutoreleasePoolPush();
            try
            {
                ObjC.LoadSpeechFrameworks();
                IntPtr running = ObjC.Send(
                    ObjC.Class("NSRunningApplication"),
                    ObjC.Sel("runningApplicationsWithBundleIdentifier:"),
                    ObjC.NSString("com.apple.VoiceOver"));
                return ObjC.Count(running) > 0;
            }
            catch (Exception exception)
            {
                Log.Error("speech: asking whether VoiceOver runs failed: " + exception.Message);
                return false;
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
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

            if (interrupt
                && Platform.IsMacOS
                && (_backendFeatures & PrismNative.BackendFeatures.SupportsStop) != 0)
            {
                // A backend's interrupting output cuts the utterance in flight and may resume its
                // own queue afterwards; the mod's interrupt means that everything pending goes, as
                // on Windows.
                PrismNative.BackendStop(_backend);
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
