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
    }
}
