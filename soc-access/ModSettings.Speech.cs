using BepInEx.Configuration;
using SongsOfConquestAccess.Speech.Mac;

namespace SongsOfConquestAccess
{
    /// <summary>
    /// The speech half of the settings, macOS only: whether the mod speaks through VoiceOver
    /// (<c>Speech.SpeechService</c> says how the backend is chosen). On Windows the screen reader
    /// owns speech, so nothing here is bound and the key never reaches the config file.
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
    }
}
