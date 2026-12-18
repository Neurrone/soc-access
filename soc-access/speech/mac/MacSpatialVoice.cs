using System;
using System.Collections.Generic;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Speech.Mac
{
    /// <summary>
    /// The spatial voice on the Mac: AVSpeech renders each line through a
    /// <see cref="MacSpeechStream"/> of its own that plays nothing (its sink mode), and the samples go
    /// to the head model. AVSpeech calls back on the main thread, which <see cref="Update"/> drives,
    /// so nothing here runs elsewhere. The voice and rate are the spatial voice's own settings, not
    /// Spoken Content's; with no voice chosen, the Spoken Content voice speaks. The volume is a gain
    /// on the samples. Only constructed on macOS. Unverified on a Mac (written on Windows).
    /// </summary>
    [ModOwned("the spatial voice's own AVSpeech renderer, disposed in Stop")]
    public sealed class MacSpatialVoice : ISpatialRenderer
    {
        private MacSpeechStream _stream;
        private SpatialVoiceEntry[] _voices = new SpatialVoiceEntry[0];
        private int _defaultVoice = -1;
        private bool _ready;
        private Action<float[], int, int> _rendered;
        private int _generation;
        private string _voiceKey;
        private int _rate = -1;

        public MacSpatialVoice()
        {
            IntPtr pool = ObjC.AutoreleasePoolPush();
            try
            {
                ObjC.LoadSpeechFrameworks();
                ReadVoices();
                _ready = true;
            }
            catch (Exception e)
            {
                Log.Error("spatial voice: AVSpeech could not be reached: " + e);
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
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
            get { return false; }
        }

        public Action<float[], int, int> Rendered
        {
            set { _rendered = value; }
        }

        public void Configure(string voiceName, int rate, int volume)
        {
            if (!_ready || (_stream != null && voiceName == _voiceKey && rate == _rate))
            {
                return;
            }

            IntPtr pool = ObjC.AutoreleasePoolPush();
            try
            {
                DropStream();
                _voiceKey = voiceName;
                _rate = rate;
                string identifier = !string.IsNullOrEmpty(voiceName)
                    ? voiceName
                    : _defaultVoice >= 0 ? _voices[_defaultVoice].Key : null;
                IntPtr voice = identifier != null ? MacSpeechStream.LookupVoice(identifier) : IntPtr.Zero;
                // AVSpeech's rate runs 0 to 1 with 0.5 its normal, which the setting's 0 to 100 maps onto.
                float avRate = Math.Max(0f, Math.Min(1f, rate / 100f));
                _stream = new MacSpeechStream(voice, avRate, OnLine);
            }
            catch (Exception e)
            {
                Log.Error("spatial voice: the AVSpeech renderer could not be set up: " + e);
                DropStream();
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
        }

        public void Render(string text, int generation)
        {
            if (_stream == null)
            {
                return;
            }

            IntPtr pool = ObjC.AutoreleasePoolPush();
            try
            {
                _generation = generation;
                _stream.Clear();
                if (!_stream.Enqueue(text))
                {
                    Log.Error("spatial voice: the AVSpeech renderer can no longer render");
                    DropStream();
                }
            }
            catch (Exception e)
            {
                Log.Error("spatial voice: render failed: " + e.Message);
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
        }

        public void Update()
        {
            if (_stream == null)
            {
                return;
            }

            IntPtr pool = ObjC.AutoreleasePoolPush();
            try
            {
                _stream.Update();
            }
            catch (Exception e)
            {
                Log.Error("spatial voice: update failed: " + e.Message);
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
        }

        public void Dispose()
        {
            _rendered = null;
            DropStream();
            _ready = false;
        }

        /// <summary>A finished line from the stream, trimmed; faded here as the stream fades what it plays.</summary>
        private void OnLine(float[] samples, double sampleRate)
        {
            SpeechAudio.FadeEdges(samples, sampleRate);
            Action<float[], int, int> rendered = _rendered;
            if (rendered != null)
            {
                rendered(samples, (int)Math.Round(sampleRate), _generation);
            }
        }

        private void DropStream()
        {
            if (_stream != null)
            {
                _stream.Dispose();
                _stream = null;
            }
        }

        /// <summary>AVSpeechSynthesisVoice.speechVoices: identifier, name and language of each.</summary>
        private void ReadVoices()
        {
            IntPtr list = ObjC.Send(ObjC.Class("AVSpeechSynthesisVoice"), ObjC.Sel("speechVoices"));
            long count = ObjC.Count(list);
            string spokenContent = MacSpokenContent.DefaultVoiceIdentifier();
            List<SpatialVoiceEntry> voices = new List<SpatialVoiceEntry>();
            IntPtr objectAtIndex = ObjC.Sel("objectAtIndex:");
            for (long i = 0; i < count; i++)
            {
                IntPtr voice = ObjC.Send(list, objectAtIndex, new IntPtr(i));
                string identifier = ObjC.ToManagedString(ObjC.Send(voice, ObjC.Sel("identifier")));
                if (string.IsNullOrEmpty(identifier))
                {
                    continue;
                }

                string name = ObjC.ToManagedString(ObjC.Send(voice, ObjC.Sel("name"))) ?? identifier;
                string language = ObjC.ToManagedString(ObjC.Send(voice, ObjC.Sel("language")));
                if (identifier == spokenContent)
                {
                    _defaultVoice = voices.Count;
                }

                voices.Add(new SpatialVoiceEntry(identifier, name, language));
            }

            _voices = voices.ToArray();
            Log.Info("spatial voice: AVSpeech, " + _voices.Length + " voice(s)");
        }
    }
}
