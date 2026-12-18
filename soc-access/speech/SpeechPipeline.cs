using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Dev;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Speech
{
    [ModOwned("the speech plumbing")]
    public static class SpeechPipeline
    {
        private static SpeechService _speechService;
        private static Action<string, bool> _screenReader;
        private static ISpatialVoice _spatial;

        // The dev server's tap on the one place every spoken line passes through, so
        // GET /speech reports exactly what a listener would have heard. Set while the mod's
        // routes are registered and cleared when they are taken down.
        public static Action<string> Observer;

        public static void Initialize(SpeechService speechService)
        {
            _speechService = speechService;
            _screenReader = speechService != null ? speechService.Speak : (Action<string, bool>)null;
        }

        /// <summary>A pipeline whose screen reader is <paramref name="screenReader"/> and nothing
        /// else: the tests' stand-in for a backend.</summary>
        public static void Initialize(Action<string, bool> screenReader)
        {
            _speechService = null;
            _screenReader = screenReader;
        }

        /// <summary>Where <see cref="OutputSpatial"/> speaks while the spatial voice setting is on.</summary>
        public static void UseSpatialVoice(ISpatialVoice spatial)
        {
            _spatial = spatial;
        }

        public static void Shutdown()
        {
            _speechService = null;
            _screenReader = null;
            _spatial = null;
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

            _screenReader?.Invoke(text, request.Interrupt);
        }

        /// <summary>
        /// A line about a place on the map, from <paramref name="placement"/> relative to the cursor.
        /// With the spatial voice setting on and the voice up it is spoken there by the spatial voice
        /// and never reaches the screen reader; otherwise it is <see cref="Output"/> exactly. Either
        /// way the dev server's tap hears it. The spatial voice plays through the mod's own audio,
        /// which a muted run silences with every other mod sound.
        /// </summary>
        public static void OutputSpatial(SpeechRequest request, SpatialPlacement placement)
        {
            ISpatialVoice spatial = _spatial;
            if (!ModSettings.SpatialVoice || spatial == null || !spatial.Ready)
            {
                Output(request);
                return;
            }

            string text = request != null ? request.Text : null;
            if (string.IsNullOrWhiteSpace(text))
            {
                SocAccessMod.Instance?.LogWarning("SpeechPipeline dropped empty spatial text");
                return;
            }

            SocAccessMod.Instance?.LogInfo("SpeechPipeline spatial output: \"" + text + "\"");
            Observer?.Invoke(text);
            spatial.Speak(text, placement);
        }

        /// <summary>
        /// Lines about places on the map, spoken one after another, as the look-around sweep speaks
        /// its clusters. With the spatial voice on and up, each plays from its own placement once the
        /// one before has played; otherwise they go to the screen reader, the first as it was asked
        /// and the rest queued behind it without interrupting. Either way a key press cuts off the
        /// rest: it stops the spatial voice, and a key the mod handles silences the screen reader
        /// (<see cref="Silence"/>) before it speaks.
        /// </summary>
        public static void OutputSpatialInTurn(IList<KeyValuePair<SpeechRequest, SpatialPlacement>> lines)
        {
            if (lines == null || lines.Count == 0)
            {
                return;
            }

            ISpatialVoice spatial = _spatial;
            if (!ModSettings.SpatialVoice || spatial == null || !spatial.Ready)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    SpeechRequest request = lines[i].Key;
                    Output(i == 0 || request == null ? request : new SpeechRequest(request.Text, interrupt: false));
                }

                return;
            }

            List<KeyValuePair<string, SpatialPlacement>> placed = new List<KeyValuePair<string, SpatialPlacement>>(lines.Count);
            for (int i = 0; i < lines.Count; i++)
            {
                string text = lines[i].Key != null ? lines[i].Key.Text : null;
                if (string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }

                SocAccessMod.Instance?.LogInfo("SpeechPipeline spatial output in turn: \"" + text + "\"");
                Observer?.Invoke(text);
                placed.Add(new KeyValuePair<string, SpatialPlacement>(text, lines[i].Value));
            }

            spatial.SpeakInTurn(placed);
        }

        /// <summary>Every key press stops the spatial voice, as a screen reader stops its own speech
        /// on a key, so a stale line never talks over what the key makes the mod say.</summary>
        public static void StopSpatialVoice()
        {
            _spatial?.Stop();
        }

        /// <summary>The spatial voice, for the Speech tab. Null when the mod is down.</summary>
        public static ISpatialVoice Spatial
        {
            get { return _spatial; }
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
            _spatial?.Update();
        }

        /// <summary>The backend, for the Speech tab's levers. Null when the mod is down.</summary>
        public static SpeechService Service
        {
            get { return _speechService; }
        }
    }
}
