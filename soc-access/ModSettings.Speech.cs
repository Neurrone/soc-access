using BepInEx.Configuration;
using SongsOfConquestAccess.Speech.Mac;

namespace SongsOfConquestAccess
{
    /// <summary>
    /// The speech half of the settings. On macOS only: whether the mod speaks through VoiceOver
    /// (<c>Speech.SpeechService</c> says how the backend is chosen); on Windows the screen reader
    /// owns speech, so that key never reaches the config file. On both: the spatial voice, a system
    /// voice that speaks the adventure map's scanner readouts from where each result lies
    /// (<c>Speech.SpatialVoice</c>), and its voice, rate, volume, boost and cue strengths.
    /// </summary>
    public static partial class ModSettings
    {
        private const string SpeechSection = "Speech";

        private static ConfigEntry<bool> _speakThroughVoiceOver;

        /// <summary>Speak through VoiceOver while it runs. Off by default, and always off on
        /// Windows.</summary>
        public static bool SpeakThroughVoiceOver
        {
            get { return _speakThroughVoiceOver != null && _speakThroughVoiceOver.Value; }
        }

        public static void SetSpeakThroughVoiceOver(bool value)
        {
            if (_speakThroughVoiceOver == null)
            {
                return;
            }

            _speakThroughVoiceOver.Value = value;
            _config?.Save();
        }

        /// <summary>Bound on macOS only, where the mod chooses its own speech.</summary>
        private static void BindMacSpeech(ConfigFile config)
        {
            if (!Platform.IsMacOS)
            {
                return;
            }

            _speakThroughVoiceOver = config.Bind(
                SpeechSection,
                "SpeakThroughVoiceOver",
                false,
                "macOS only. Speak through VoiceOver while it runs. VoiceOver cannot queue speech, so one line can cut off the next.");
        }

        private static void ResetMacSpeech()
        {
            _speakThroughVoiceOver = null;
        }

        public const int SpatialVoiceRateDefault = 50;
        public const int SpatialVoiceVolumeDefault = 100;
        public const int SpatialVoiceBoostMinimum = 100;
        public const int SpatialVoiceBoostMaximum = 300;
        public const int SpatialCueStrengthDefault = 100;

        private static ConfigEntry<bool> _spatialVoice;
        private static ConfigEntry<string> _spatialVoiceName;
        private static ConfigEntry<int> _spatialVoiceRate;
        private static ConfigEntry<int> _spatialVoiceVolume;
        private static ConfigEntry<int> _spatialVoiceBoost;
        private static ConfigEntry<int> _spatialRearCue;
        private static ConfigEntry<int> _spatialElevationCue;

        /// <summary>Speak the adventure map's scanner readouts in the spatial voice instead of the
        /// screen reader. Off by default.</summary>
        public static bool SpatialVoice
        {
            get { return _spatialVoice != null && _spatialVoice.Value; }
        }

        public static void SetSpatialVoice(bool value)
        {
            Write(_spatialVoice, value);
        }

        /// <summary>The spatial voice's voice: its name on Windows, AVSpeech's identifier on the Mac;
        /// empty for the system's default voice.</summary>
        public static string SpatialVoiceName
        {
            get { return _spatialVoiceName != null ? _spatialVoiceName.Value ?? string.Empty : string.Empty; }
        }

        public static void SetSpatialVoiceName(string value)
        {
            Write(_spatialVoiceName, value ?? string.Empty);
        }

        /// <summary>0 to 100; 50 is the voice's normal rate.</summary>
        public static int SpatialVoiceRate
        {
            get { return _spatialVoiceRate != null ? Clamp(_spatialVoiceRate.Value, 0, 100) : SpatialVoiceRateDefault; }
        }

        public static void SetSpatialVoiceRate(int value)
        {
            Write(_spatialVoiceRate, Clamp(value, 0, 100));
        }

        /// <summary>0 to 100.</summary>
        public static int SpatialVoiceVolume
        {
            get { return _spatialVoiceVolume != null ? Clamp(_spatialVoiceVolume.Value, 0, 100) : SpatialVoiceVolumeDefault; }
        }

        public static void SetSpatialVoiceVolume(int value)
        {
            Write(_spatialVoiceVolume, Clamp(value, 0, 100));
        }

        /// <summary>Windows: gain on the rendered line, 100 to 300 percent, with a limiter.</summary>
        public static int SpatialVoiceBoost
        {
            get
            {
                return _spatialVoiceBoost != null
                    ? Clamp(_spatialVoiceBoost.Value, SpatialVoiceBoostMinimum, SpatialVoiceBoostMaximum)
                    : SpatialVoiceBoostMinimum;
            }
        }

        public static void SetSpatialVoiceBoost(int value)
        {
            Write(_spatialVoiceBoost, Clamp(value, SpatialVoiceBoostMinimum, SpatialVoiceBoostMaximum));
        }

        /// <summary>How strongly a line behind the cursor is muffled, 0 (none) to 100.</summary>
        public static int SpatialRearCue
        {
            get { return _spatialRearCue != null ? Clamp(_spatialRearCue.Value, 0, 100) : SpatialCueStrengthDefault; }
        }

        public static void SetSpatialRearCue(int value)
        {
            Write(_spatialRearCue, Clamp(value, 0, 100));
        }

        /// <summary>How strongly a line above or below the cursor's tile is brightened or darkened, 0
        /// (none) to 100.</summary>
        public static int SpatialElevationCue
        {
            get { return _spatialElevationCue != null ? Clamp(_spatialElevationCue.Value, 0, 100) : SpatialCueStrengthDefault; }
        }

        public static void SetSpatialElevationCue(int value)
        {
            Write(_spatialElevationCue, Clamp(value, 0, 100));
        }

        private static void Write<T>(ConfigEntry<T> entry, T value)
        {
            if (entry == null)
            {
                return;
            }

            entry.Value = value;
            _config?.Save();
        }

        private static void BindSpatialVoice(ConfigFile config)
        {
            _spatialVoice = config.Bind(
                SpeechSection,
                "SpatialVoice",
                false,
                "Speak the adventure map's scanner readouts in a system voice placed around you (left or right, behind, above or below the cursor) instead of the screen reader.");
            _spatialVoiceName = config.Bind(
                SpeechSection,
                "SpatialVoiceName",
                string.Empty,
                "The spatial voice's voice: its name on Windows, its identifier on macOS. Empty for the system's default voice.");
            _spatialVoiceRate = config.Bind(
                SpeechSection,
                "SpatialVoiceRate",
                SpatialVoiceRateDefault,
                "The spatial voice's rate, from 0 to 100; 50 is the voice's normal rate.");
            _spatialVoiceVolume = config.Bind(
                SpeechSection,
                "SpatialVoiceVolume",
                SpatialVoiceVolumeDefault,
                "The spatial voice's volume, from 0 to 100.");
            _spatialVoiceBoost = config.Bind(
                SpeechSection,
                "SpatialVoiceBoost",
                SpatialVoiceBoostMinimum,
                "Windows only. Amplifies the spatial voice beyond its full volume, from 100 to 300 percent, with a limiter against clipping.");
            _spatialRearCue = config.Bind(
                SpeechSection,
                "SpatialRearCue",
                SpatialCueStrengthDefault,
                "How strongly the spatial voice is muffled for a result behind (south of) the cursor, from 0 (none) to 100.");
            _spatialElevationCue = config.Bind(
                SpeechSection,
                "SpatialElevationCue",
                SpatialCueStrengthDefault,
                "How strongly the spatial voice is brightened for a result above the cursor's tile and darkened below it, from 0 (none) to 100.");
        }

        private static void ResetSpatialVoice()
        {
            _spatialVoice = null;
            _spatialVoiceName = null;
            _spatialVoiceRate = null;
            _spatialVoiceVolume = null;
            _spatialVoiceBoost = null;
            _spatialRearCue = null;
            _spatialElevationCue = null;
        }
    }
}
