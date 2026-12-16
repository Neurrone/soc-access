using System;
using System.Globalization;

namespace SongsOfConquestAccess.Speech.Mac
{
    /// <summary>
    /// The macOS system voice, spoken by the mod itself. <see cref="MacSpeechStream"/> renders
    /// each line through AVSpeech and plays the audio back to back through an engine of the mod's
    /// own, because AVSpeech's own queue leaves well over 100 ms of silence between utterances and
    /// stopping it waits for a word boundary, while this mod's speech leans on a queue. AVSpeech
    /// is only spoken through directly if that stream cannot be set up. Voice and rate are the
    /// ones chosen under Spoken Content in System Settings (<see cref="MacSpokenContent"/>), read
    /// once at start, at the voice's own loudness; the mod has no settings of its own for them.
    /// Only constructed on macOS; every call happens on the game's main thread, inside an
    /// autorelease pool of its own so nothing depends on how the host drains its pool.
    /// </summary>
    public sealed class MacSystemVoice
    {
        private const int BoundaryImmediate = 0; // AVSpeechBoundaryImmediate

        private static readonly IntPtr SelSpeak = ObjC.Sel("speakUtterance:");
        private static readonly IntPtr SelStopSpeaking = ObjC.Sel("stopSpeakingAtBoundary:");

        private IntPtr _synth; // owned (+1): AVSpeechSynthesizer, for the fallback; also marks the voice as started
        private IntPtr _voice; // owned (+1): the Spoken Content voice, or Zero for AVSpeech's default
        private string _voiceIdentifier; // null for AVSpeech's default
        private float _rate = 0.5f; // AVSpeech's [0, 1] scale
        private MacSpeechStream _stream;

        /// <summary>What was set up, for the startup log: the voice, the rate, and which queue.</summary>
        public string Description
        {
            get
            {
                return (_voiceIdentifier ?? "AVSpeech default voice")
                    + " at rate "
                    + _rate.ToString("F2", CultureInfo.InvariantCulture)
                    + (_stream != null ? " (streamed)" : " (AVSpeech queue)");
            }
        }

        /// <summary>Read the Spoken Content voice and rate and start the stream. If the stream
        /// cannot start, lines go to AVSpeech's own queue instead, with its gaps. False, with the
        /// cause logged, only if AVSpeech itself cannot be reached.</summary>
        public bool Start()
        {
            IntPtr pool = ObjC.AutoreleasePoolPush();
            try
            {
                ObjC.LoadSpeechFrameworks();
                _synth = ObjC.Alloc("AVSpeechSynthesizer", "init");
                _voiceIdentifier = MacSpokenContent.DefaultVoiceIdentifier();
                if (_voiceIdentifier != null)
                {
                    _voice = ObjC.Retain(MacSpeechStream.LookupVoice(_voiceIdentifier));
                    if (_voice == IntPtr.Zero)
                    {
                        Log.Info("speech: AVSpeech has no voice " + _voiceIdentifier + "; its default stands in");
                        _voiceIdentifier = null;
                    }
                }

                float stored = _voiceIdentifier == null ? -1f : MacSpokenContent.DefaultVoiceRate(_voiceIdentifier);
                _rate = stored >= 0f ? stored : 0.5f;
                try
                {
                    _stream = new MacSpeechStream(_voice, _rate);
                }
                catch (Exception e)
                {
                    Log.Error("speech: streamed queue unavailable, speaking through AVSpeech directly: " + e);
                    _stream = null;
                }

                return true;
            }
            catch (Exception e)
            {
                Log.Error("speech: the macOS system voice could not be started: " + e);
                Stop();
                return false;
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
        }

        /// <summary>Queue a line. With <paramref name="interrupt"/>, everything queued or playing
        /// is dropped first.</summary>
        public void Speak(string text, bool interrupt)
        {
            if (_synth == IntPtr.Zero)
            {
                return;
            }

            IntPtr pool = ObjC.AutoreleasePoolPush();
            try
            {
                if (interrupt)
                {
                    Silence();
                }

                if (_stream == null)
                {
                    Utter(text);
                }
                else if (!_stream.Enqueue(text))
                {
                    Log.Error("speech: the streamed queue can no longer render; speaking through AVSpeech directly from now on");
                    DropStream();
                    Utter(text);
                }
            }
            catch (Exception e)
            {
                Log.Error("speech: macOS speak failed: " + e.Message);
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
        }

        /// <summary>Drop everything queued or playing.</summary>
        public void Silence()
        {
            if (_synth == IntPtr.Zero)
            {
                return;
            }

            try
            {
                if (_stream != null)
                {
                    _stream.Clear();
                }
                else
                {
                    ObjC.Send(_synth, SelStopSpeaking, new IntPtr(BoundaryImmediate));
                }
            }
            catch (Exception e)
            {
                Log.Error("speech: macOS silence failed: " + e.Message);
            }
        }

        /// <summary>Once per frame: drive the streamed queue.</summary>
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
                Log.Error("speech: macOS speech update failed: " + e.Message);
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
        }

        /// <summary>Stop playback, abandon any render in flight, and release the engine.</summary>
        public void Stop()
        {
            DropStream();
            try
            {
                if (_synth != IntPtr.Zero)
                {
                    ObjC.Send(_synth, SelStopSpeaking, new IntPtr(BoundaryImmediate));
                    ObjC.Release(_synth);
                }

                ObjC.Release(_voice);
            }
            catch (Exception e)
            {
                Log.Info("speech: macOS synthesizer release failed: " + e.Message);
            }

            _synth = IntPtr.Zero;
            _voice = IntPtr.Zero;
        }

        private void DropStream()
        {
            if (_stream != null)
            {
                _stream.Dispose();
                _stream = null;
            }
        }

        /// <summary>Speak through AVSpeech's own queue: the fallback when the stream cannot be used.</summary>
        private void Utter(string text)
        {
            if (text == null || text.Trim().Length == 0)
            {
                return;
            }

            IntPtr utterance = MacSpeechStream.MakeUtterance(text, _voice, _rate);
            if (utterance == IntPtr.Zero)
            {
                Log.Error("speech: AVSpeechUtterance returned nil");
                return;
            }

            ObjC.Send(_synth, SelSpeak, utterance);
        }
    }
}
