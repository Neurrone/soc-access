using System;
using System.Collections.Generic;

namespace SongsOfConquestAccess.Speech
{
    /// <summary>One voice the spatial voice can speak in: the key the setting stores (the name on
    /// Windows, AVSpeech's identifier on the Mac), and the system's own name and language for it.</summary>
    public struct SpatialVoiceEntry
    {
        public SpatialVoiceEntry(string key, string name, string language)
        {
            Key = key;
            Name = name;
            Language = language;
        }

        public string Key { get; }

        public string Name { get; }

        public string Language { get; }
    }

    /// <summary>
    /// A system voice that renders a line to samples instead of speaking it: Prism's
    /// speak-to-memory on Windows (<see cref="PrismMemoryVoice"/>), AVSpeech on the Mac
    /// (<c>Mac.MacSpatialVoice</c>). Every member is called on the main thread; the audio is
    /// handed to <see cref="Rendered"/>, on whatever thread rendered it.
    /// </summary>
    public interface ISpatialRenderer : IDisposable
    {
        /// <summary>The voice is up and can render.</summary>
        bool Ready { get; }

        /// <summary>The voices to choose from; empty until the voice is up.</summary>
        IReadOnlyList<SpatialVoiceEntry> Voices { get; }

        /// <summary>The index in <see cref="Voices"/> of the voice that speaks when no voice is
        /// chosen, or -1.</summary>
        int DefaultVoice { get; }

        /// <summary>Whether the volume setting is applied by the voice itself; otherwise it is a gain
        /// on the samples.</summary>
        bool SetsVolume { get; }

        /// <summary>Mono samples, their rate, and the generation they were asked for with.</summary>
        Action<float[], int, int> Rendered { set; }

        /// <summary>The voice (by its <see cref="SpatialVoiceEntry.Key"/>, empty for the default), the rate (0 to 100, 50 the voice's
        /// normal) and the volume (0 to 100). Applies to the next render.</summary>
        void Configure(string voiceName, int rate, int volume);

        /// <summary>Render <paramref name="text"/>; a line asked for before and not yet rendered is
        /// dropped.</summary>
        void Render(string text, int generation);

        /// <summary>Once per frame, on the main thread.</summary>
        void Update();
    }
}
