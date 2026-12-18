using System;
using System.Runtime.InteropServices;
using System.Text;

namespace SongsOfConquestAccess.Speech
{
    public static class PrismNative
    {
        private const string Dll = "prism";
        public const ulong BackendBoyPcReader = 0x285aba1c16f3300fUL;

        public enum PrismError
        {
            Ok = 0,
            NotInitialized = 1,
            InvalidParam = 2,
            NotImplemented = 3,
            NoVoices = 4,
            VoiceNotFound = 5,
            SpeakFailure = 6,
            MemoryFailure = 7,
            RangeOutOfBounds = 8,
            Internal = 9,
            NotSpeaking = 10,
            NotPaused = 11,
            AlreadyPaused = 12,
            InvalidUtf8 = 13,
            InvalidOperation = 14,
            AlreadyInitialized = 15,
            BackendNotAvailable = 16,
            Unknown = 17,
            InvalidAudioFormat = 18,
            InternalBackendLimitExceeded = 19,
            BackendEnteredUndefinedState = 20,
            // 0.18 additions (the registry builder's library loading). Present in the enum only,
            // so the Windows prism.dll (0.16.7) is asked nothing it does not have.
            LibraryLoadFailed = 21,
            LibraryInvalid = 22,
            IncompatibleAbi = 23,
            Count = 24
        }

        /// <summary>
        /// PrismConfig as of PRISM_CONFIG_VERSION 3 (prism 0.18). Only <see cref="Version"/> and
        /// <see cref="Registry"/> are ever set: prism_config_init's own defaults are zero for every
        /// other field, and a null availability callback leaves the three polling fields inert, so
        /// a zeroed struct is exactly what the library would have handed back. A null Registry
        /// means the library's global one. Used by the macOS path only, which is where a registry
        /// of the application's own (the plugins found on disk joined to the built-in backends) is
        /// wanted; Windows keeps <see cref="Init(IntPtr)"/> with a null config, as it always has.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PrismConfig
        {
            public byte Version;
            public IntPtr Registry;
            public IntPtr AvailabilityCallback;
            public IntPtr AvailabilityUserdata;
            public uint AvailabilityPollIntervalMs;
            public uint AvailabilityDebounceSamples;
            public uint AvailabilityBackoffMaxMs;

            [MarshalAs(UnmanagedType.I1)]
            public bool AvailabilityAutoPowerManage;
        }

        /// <summary>The config schema version prism_init expects from <see cref="PrismConfig"/>.</summary>
        public const byte ConfigVersion = 3;

        [Flags]
        public enum BackendFeatures : ulong
        {
            SupportedAtRuntime = 1UL << 0,
            SupportsSpeak = 1UL << 2,
            SupportsSpeakToMemory = 1UL << 3,
            SupportsBraille = 1UL << 4,
            SupportsOutput = 1UL << 5,
            SupportsIsSpeaking = 1UL << 6,
            SupportsStop = 1UL << 7,
            SupportsPause = 1UL << 8,
            SupportsResume = 1UL << 9,
            SupportsSetVolume = 1UL << 10,
            SupportsGetVolume = 1UL << 11,
            SupportsSetRate = 1UL << 12,
            SupportsGetRate = 1UL << 13,
            SupportsSetPitch = 1UL << 14,
            SupportsGetPitch = 1UL << 15,
            SupportsRefreshVoices = 1UL << 16,
            SupportsCountVoices = 1UL << 17,
            SupportsGetVoiceName = 1UL << 18,
            SupportsGetVoiceLanguage = 1UL << 19,
            SupportsGetVoice = 1UL << 20,
            SupportsSetVoice = 1UL << 21,
            SupportsGetChannels = 1UL << 22,
            SupportsGetSampleRate = 1UL << 23,
            SupportsGetBitDepth = 1UL << 24,
            PerformsSilenceTrimmingOnSpeak = 1UL << 25,
            PerformsSilenceTrimmingOnSpeakToMemory = 1UL << 26,
            SupportsSpeakSsml = 1UL << 27,
            SupportsSpeakToMemorySsml = 1UL << 28
        }

        [DllImport(Dll, EntryPoint = "prism_init", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr Init(IntPtr config);

        /// <summary>prism_init with a config of the application's own (a registry), the 0.18 shape
        /// the macOS library is bound to. The same entry point as <see cref="Init(IntPtr)"/>, which
        /// Windows keeps calling with a null config.</summary>
        [DllImport(Dll, EntryPoint = "prism_init", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr InitWithConfig(ref PrismConfig config);

        // --- The registry builder (prism 0.18, macOS only) ---
        //
        // A registry built by the application: the compiled-in backends are already present in a
        // new builder (Prism's docs: "seeded with the compiled-in backends"), so what add_library
        // adds joins them - on macOS VoiceOver and AVSpeech, plus every plugin's backends. The
        // builder is never consumed: freeze marks it spent, and it must still be released with
        // prism_registry_builder_free. A context bound to the registry takes its own reference,
        // so the application's may be released right after prism_init.

        [DllImport(Dll, EntryPoint = "prism_registry_builder_new", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr RegistryBuilderNew();

        // priorityOverride: negative keeps the priority each plugin backend declares. outCount
        // receives how many backends the library supplied (written only on Ok). On any error
        // nothing is added and the library is unloaded, so a missing file is a clean no-op.
        [DllImport(Dll, EntryPoint = "prism_registry_builder_add_library", CallingConvention = CallingConvention.Cdecl)]
        private static extern PrismError RegistryBuilderAddLibraryRaw(
            IntPtr builder,
            byte[] utf8Path,
            int priorityOverride,
            out UIntPtr outCount);

        public static PrismError RegistryBuilderAddLibrary(IntPtr builder, string path, int priorityOverride, out UIntPtr outCount)
        {
            return RegistryBuilderAddLibraryRaw(builder, Utf8(path), priorityOverride, out outCount);
        }

        [DllImport(Dll, EntryPoint = "prism_registry_freeze", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr RegistryFreeze(IntPtr builder);

        [DllImport(Dll, EntryPoint = "prism_registry_builder_free", CallingConvention = CallingConvention.Cdecl)]
        public static extern void RegistryBuilderFree(IntPtr builder);

        [DllImport(Dll, EntryPoint = "prism_registry_release", CallingConvention = CallingConvention.Cdecl)]
        public static extern void RegistryRelease(IntPtr registry);

        [DllImport(Dll, EntryPoint = "prism_shutdown", CallingConvention = CallingConvention.Cdecl)]
        public static extern void Shutdown(IntPtr context);

        [DllImport(Dll, EntryPoint = "prism_registry_create_best", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr RegistryCreateBest(IntPtr context);

        [DllImport(Dll, EntryPoint = "prism_registry_count", CallingConvention = CallingConvention.Cdecl)]
        public static extern UIntPtr RegistryCount(IntPtr context);

        [DllImport(Dll, EntryPoint = "prism_registry_id_at", CallingConvention = CallingConvention.Cdecl)]
        public static extern ulong RegistryIdAt(IntPtr context, UIntPtr index);

        [DllImport(Dll, EntryPoint = "prism_registry_name", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr RegistryNameRaw(IntPtr context, ulong id);

        public static string RegistryName(IntPtr context, ulong id)
        {
            return Utf8FromPtr(RegistryNameRaw(context, id));
        }

        [DllImport(Dll, EntryPoint = "prism_registry_priority", CallingConvention = CallingConvention.Cdecl)]
        public static extern int RegistryPriority(IntPtr context, ulong id);

        [DllImport(Dll, EntryPoint = "prism_registry_exists", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool RegistryExists(IntPtr context, ulong id);

        [DllImport(Dll, EntryPoint = "prism_registry_create", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr RegistryCreate(IntPtr context, ulong id);

        [DllImport(Dll, EntryPoint = "prism_backend_free", CallingConvention = CallingConvention.Cdecl)]
        public static extern void BackendFree(IntPtr backend);

        [DllImport(Dll, EntryPoint = "prism_backend_name", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr BackendNameRaw(IntPtr backend);

        public static string BackendName(IntPtr backend)
        {
            return Utf8FromPtr(BackendNameRaw(backend));
        }

        [DllImport(Dll, EntryPoint = "prism_backend_get_features", CallingConvention = CallingConvention.Cdecl)]
        public static extern ulong BackendGetFeatures(IntPtr backend);

        [DllImport(Dll, EntryPoint = "prism_backend_initialize", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendInitialize(IntPtr backend);

        [DllImport(Dll, EntryPoint = "prism_backend_output", CallingConvention = CallingConvention.Cdecl)]
        private static extern PrismError BackendOutputRaw(
            IntPtr backend,
            byte[] textUtf8,
            [MarshalAs(UnmanagedType.I1)] bool interrupt);

        public static PrismError BackendOutput(IntPtr backend, string text, bool interrupt)
        {
            return BackendOutputRaw(backend, Utf8(text), interrupt);
        }

        [DllImport(Dll, EntryPoint = "prism_backend_speak", CallingConvention = CallingConvention.Cdecl)]
        private static extern PrismError BackendSpeakRaw(
            IntPtr backend,
            byte[] textUtf8,
            [MarshalAs(UnmanagedType.I1)] bool interrupt);

        public static PrismError BackendSpeak(IntPtr backend, string text, bool interrupt)
        {
            return BackendSpeakRaw(backend, Utf8(text), interrupt);
        }

        [DllImport(Dll, EntryPoint = "prism_backend_stop", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendStop(IntPtr backend);

        // --- Speaking to memory and the voice's settings (the spatial voice, Windows) ---

        /// <summary>The OneCore backend's registry id (PRISM_BACKEND_ONE_CORE).</summary>
        public const ulong BackendOneCore = 0x6797D32F0D994CB4UL;

        /// <summary>The SAPI backend's registry id (PRISM_BACKEND_SAPI).</summary>
        public const ulong BackendSapi = 0x1D6DF72422CEEE66UL;

        /// <summary>PrismAudioCallback: float samples, interleaved when there is more than one
        /// channel. Called on the thread that asked for the render.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void AudioCallback(IntPtr userdata, IntPtr samples, UIntPtr sampleCount, UIntPtr channels, UIntPtr sampleRate);

        [DllImport(Dll, EntryPoint = "prism_backend_speak_to_memory", CallingConvention = CallingConvention.Cdecl)]
        private static extern PrismError BackendSpeakToMemoryRaw(IntPtr backend, byte[] textUtf8, AudioCallback callback, IntPtr userdata);

        public static PrismError BackendSpeakToMemory(IntPtr backend, string text, AudioCallback callback)
        {
            return BackendSpeakToMemoryRaw(backend, Utf8(text), callback, IntPtr.Zero);
        }

        [DllImport(Dll, EntryPoint = "prism_backend_set_volume", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendSetVolume(IntPtr backend, float volume);

        [DllImport(Dll, EntryPoint = "prism_backend_set_rate", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendSetRate(IntPtr backend, float rate);

        [DllImport(Dll, EntryPoint = "prism_backend_get_volume", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendGetVolume(IntPtr backend, out float volume);

        [DllImport(Dll, EntryPoint = "prism_backend_get_rate", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendGetRate(IntPtr backend, out float rate);

        [DllImport(Dll, EntryPoint = "prism_backend_count_voices", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendCountVoices(IntPtr backend, out UIntPtr count);

        [DllImport(Dll, EntryPoint = "prism_backend_get_voice_name", CallingConvention = CallingConvention.Cdecl)]
        private static extern PrismError BackendGetVoiceNameRaw(IntPtr backend, UIntPtr voiceId, out IntPtr name);

        public static PrismError BackendGetVoiceName(IntPtr backend, int voiceId, out string name)
        {
            IntPtr raw;
            PrismError error = BackendGetVoiceNameRaw(backend, new UIntPtr((uint)voiceId), out raw);
            name = error == PrismError.Ok ? Utf8FromPtr(raw) : null;
            return error;
        }

        [DllImport(Dll, EntryPoint = "prism_backend_get_voice_language", CallingConvention = CallingConvention.Cdecl)]
        private static extern PrismError BackendGetVoiceLanguageRaw(IntPtr backend, UIntPtr voiceId, out IntPtr language);

        public static PrismError BackendGetVoiceLanguage(IntPtr backend, int voiceId, out string language)
        {
            IntPtr raw;
            PrismError error = BackendGetVoiceLanguageRaw(backend, new UIntPtr((uint)voiceId), out raw);
            language = error == PrismError.Ok ? Utf8FromPtr(raw) : null;
            return error;
        }

        [DllImport(Dll, EntryPoint = "prism_backend_set_voice", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendSetVoice(IntPtr backend, UIntPtr voiceId);

        [DllImport(Dll, EntryPoint = "prism_backend_get_voice", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendGetVoice(IntPtr backend, out UIntPtr voiceId);

        [DllImport(Dll, EntryPoint = "prism_backend_get_channels", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendGetChannels(IntPtr backend, out UIntPtr channels);

        [DllImport(Dll, EntryPoint = "prism_backend_get_sample_rate", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError BackendGetSampleRate(IntPtr backend, out UIntPtr sampleRate);

        [DllImport(Dll, EntryPoint = "prism_error_string", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr ErrorStringRaw(PrismError error);

        public static string ErrorString(PrismError error)
        {
            string message = Utf8FromPtr(ErrorStringRaw(error));
            return string.IsNullOrEmpty(message) ? error.ToString() : message;
        }

        /// <summary>A managed string as a NUL-terminated UTF-8 buffer - what every string handed to
        /// the library, and to the Objective-C runtime on macOS, crosses as.</summary>
        public static byte[] ToUtf8(string text)
        {
            return Utf8(text);
        }

        /// <summary>A NUL-terminated UTF-8 <c>const char*</c> the library owns, decoded.</summary>
        public static string FromUtf8(IntPtr ptr)
        {
            return Utf8FromPtr(ptr);
        }

        private static byte[] Utf8(string text)
        {
            if (text == null)
            {
                text = string.Empty;
            }

            int length = Encoding.UTF8.GetByteCount(text);
            byte[] buffer = new byte[length + 1];
            Encoding.UTF8.GetBytes(text, 0, text.Length, buffer, 0);
            return buffer;
        }

        private static string Utf8FromPtr(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
            {
                return null;
            }

            int length = 0;
            while (Marshal.ReadByte(ptr, length) != 0)
            {
                length++;
            }

            if (length == 0)
            {
                return string.Empty;
            }

            byte[] buffer = new byte[length];
            Marshal.Copy(ptr, buffer, 0, length);
            return Encoding.UTF8.GetString(buffer);
        }
    }
}
