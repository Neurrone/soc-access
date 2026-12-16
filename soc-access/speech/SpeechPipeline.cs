using System;
using SongsOfConquestAccess.Dev;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Speech
{
    [ModOwned("the speech plumbing")]
    public static class SpeechPipeline
    {
        private static SpeechService _speechService;

        // The dev server's tap on the one place every spoken line passes through, so
        // GET /speech reports exactly what a listener would have heard. Set while the mod's
        // routes are registered and cleared when they are taken down.
        public static Action<string> Observer;

        public static void Initialize(SpeechService speechService)
        {
            _speechService = speechService;
        }

        public static void Shutdown()
        {
            _speechService = null;
        }

        public static void Output(SpeechRequest request)
        {
            if (request == null)
            {
                SocAccessMod.Instance?.LogWarning("SpeechPipeline dropped null request");
                return;
            }

            string text = request.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                SocAccessMod.Instance?.LogWarning("SpeechPipeline dropped empty text");
                return;
            }

            SocAccessMod.Instance?.LogInfo("SpeechPipeline output: \"" + text + "\", interrupt=" + request.Interrupt);
            Observer?.Invoke(text);
            if (GameMute.Muted)
            {
                return;
            }

            _speechService.Speak(text, request.Interrupt);
        }

        public static void Silence()
        {
            // A muted run must leave the screen reader alone entirely: cutting it off on every
            // key press is as intrusive as speaking, and the owner may be using it meanwhile.
            if (GameMute.Muted)
            {
                return;
            }

            _speechService?.Silence();
        }

        /// <summary>Whether the input router must cut speech on every key press (the macOS system
        /// voice, which no screen reader stops for the mod). False while muted, for the reason
        /// <see cref="Silence"/> gives.</summary>
        public static bool SilenceOnAnyKey
        {
            get { return !GameMute.Muted && _speechService != null && _speechService.StopsOnAnyKey; }
        }

        /// <summary>Once per frame, after everything the frame had to say: a backend that paces its
        /// own speech plays what was queued.</summary>
        public static void Update()
        {
            _speechService?.Update();
        }

        /// <summary>The backend, for the Speech tab's levers. Null when the mod is down.</summary>
        public static SpeechService Service
        {
            get { return _speechService; }
        }
    }
}
