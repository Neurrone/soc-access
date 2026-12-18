using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using SongsOfConquestAccess.Scopes;

namespace SongsOfConquestAccess.Speech.Mac
{
    /// <summary>
    /// The system voice as a gapless queue.
    ///
    /// - AVSpeechSynthesizer never plays audio here. Each line is rendered with
    ///   writeUtterance:toBufferCallback:, which delivers AVAudioPCMBuffer chunks in the voice's
    ///   native format (Eloquence 16 kHz, compact voices 22.05 kHz) in a fraction of the line's
    ///   playing time. Channel 0 is collected, the silence AVSpeech leaves around the line is
    ///   trimmed, the edges are faded over a few milliseconds so a line that ends mid-waveform
    ///   does not click (<see cref="SpeechAudio"/>), and the result plus 50 ms of silence is
    ///   scheduled on an AVAudioPlayerNode attached to an AVAudioEngine of the mod's own. The
    ///   player plays scheduled buffers back to back, so consecutive lines have no gap beyond that
    ///   50 ms. The voice plays at its own loudness.
    ///
    /// - The audio of a line is complete when the synthesizer's delegate hears
    ///   didFinishSpeechUtterance or didCancelSpeechUtterance, not at the first zero-frame
    ///   buffer. AVSpeech splits a text longer than about 200 characters at sentence ends and
    ///   delivers a zero-frame buffer after each piece (measured December 2026, macOS 27: a
    ///   365-character line gave 19.5 s of audio with a zero-frame buffer at 12.3 s), so ending
    ///   there would drop everything after the first piece. A nil buffer also ends a render, and
    ///   promises no further callbacks. Until the delegate has been heard once, a zero-frame
    ///   buffer followed by <see cref="ZeroQuietSeconds"/> without progress also ends a render, in
    ///   case the delegate is never called; once it has, only the stall timeout does. The quiet
    ///   must be long: the next piece of a long text can take more than a second to start on a
    ///   slow voice or a busy Mac.
    ///
    /// - One render is in flight at a time; further lines wait in a pending queue. A render
    ///   cannot be aborted (stopSpeakingAtBoundary: does not touch a write), so an interrupt
    ///   retires the render in flight together with its synthesizer and block, and a fresh
    ///   synthesizer takes the next line at once. A render that finished without its nil buffer
    ///   is retired the same way rather than its synthesizer reused: a trailing callback into a
    ///   reused block would land on the next render. A retired set is reaped, its block reused,
    ///   only once AVSpeech can send it nothing more (the nil buffer arrived, or the render has
    ///   been quiet past the stall timeout). The player node's stop discards its scheduled
    ///   buffers, which is the audible half of the interrupt.
    ///
    /// - Threading: AVSpeech delivers its buffer callbacks and delegate calls on the main dispatch
    ///   queue, which on macOS is the thread the game's frame runs on. A callback only touches the
    ///   <see cref="Render"/> it was made for, under that render's own lock; <see cref="Update"/>,
    ///   once per frame, collects a finished render, schedules it, starts the next, ends renders
    ///   whose delegate stays silent and abandons stalled ones.
    ///
    /// - If the audio engine cannot start, or a synthesizer cannot be created, the caller speaks
    ///   through AVSpeech's own queue instead, with its gaps (<see cref="MacSystemVoice"/>).
    ///
    /// Only constructed on macOS.
    /// </summary>
    public sealed class MacSpeechStream
    {
        private const double InitialRate = 22050; // the player's format until the first render says otherwise
        private const float GapSeconds = 0.05f; // silence between utterances, as a screen reader would pause
        private const double StallTimeoutSeconds = 5; // a render that delivers nothing for this long is abandoned
        private const double ZeroQuietSeconds = 3; // after a zero-frame buffer, this long without progress ends a render while the delegate is unproven
        private const double SlowRenderSeconds = 2; // a render slower than this is noted in the log

        // Resolved when the type is first touched, which MacSystemVoice.Start guarantees happens
        // after ObjC.LoadSpeechFrameworks.
        private static readonly IntPtr ClassPcmBuffer = ObjC.Class("AVAudioPCMBuffer");
        private static readonly IntPtr SelFloatChannelData = ObjC.Sel("floatChannelData");
        private static readonly IntPtr SelFrameLength = ObjC.Sel("frameLength");
        private static readonly IntPtr SelSetFrameLength = ObjC.Sel("setFrameLength:");
        private static readonly IntPtr SelScheduleBuffer = ObjC.Sel("scheduleBuffer:completionHandler:");
        private static readonly IntPtr SelFormat = ObjC.Sel("format");
        private static readonly IntPtr SelSampleRate = ObjC.Sel("sampleRate");
        private static readonly IntPtr SelWrite = ObjC.Sel("writeUtterance:toBufferCallback:");
        private static readonly IntPtr SelUtteranceWithString = ObjC.Sel("speechUtteranceWithString:");
        private static readonly IntPtr SelSetVoice = ObjC.Sel("setVoice:");
        private static readonly IntPtr SelSetRate = ObjC.Sel("setRate:");
        private static readonly IntPtr SelSetDelegate = ObjC.Sel("setDelegate:");
        private static readonly IntPtr SelVoiceWithIdentifier = ObjC.Sel("voiceWithIdentifier:");
        private static readonly IntPtr SelStop = ObjC.Sel("stop");
        private static readonly IntPtr SelPlay = ObjC.Sel("play");
        private static readonly IntPtr SelIsRunning = ObjC.Sel("isRunning");
        private static readonly IntPtr SelStartAndReturnError = ObjC.Sel("startAndReturnError:");
        private static readonly IntPtr SelAlloc = ObjC.Sel("alloc");
        private static readonly IntPtr SelInitBuffer = ObjC.Sel("initWithPCMFormat:frameCapacity:");
        private static readonly IntPtr SelIsKindOfClass = ObjC.Sel("isKindOfClass:");
        private static readonly IntPtr ClassUtterance = ObjC.Class("AVSpeechUtterance");
        private static readonly IntPtr ClassVoice = ObjC.Class("AVSpeechSynthesisVoice");

        private readonly IntPtr _voice; // owned (+1): the AVSpeechSynthesisVoice every line is spoken in, or Zero for AVSpeech's default
        private readonly float _rate; // AVSpeech's [0, 1] scale
        private readonly Action<float[], double> _sink; // where finished lines go instead of the engine, or null

        private IntPtr _engine; // owned (+1)
        private IntPtr _player; // owned (+1)
        private IntPtr _format; // owned (+1): float32, mono, at _formatRate; the player's connection to the mixer
        private double _formatRate;

        private IntPtr _synth; // owned (+1): the AVSpeechSynthesizer rendering now, or Zero until the next render needs one; never speaks aloud
        private IntPtr _block; // the callback block for _synth, or Zero; see MakeBlock
        private Render _inFlight;
        private readonly List<Retired> _retired = new List<Retired>();
        private readonly Stack<IntPtr> _freeBlocks = new Stack<IntPtr>();
        private readonly Queue<string> _pending = new Queue<string>();
        private bool _broken; // a renderer could not be created; see Enqueue
        private bool _warnedNoFinish;

        private sealed class Retired
        {
            public IntPtr Synth;
            public IntPtr Block;
            public Render Render;
        }

        /// <summary>Start the engine. Every line is spoken in <paramref name="voice"/> (Zero for
        /// AVSpeech's default; the stream takes its own reference) at <paramref name="rate"/>.
        /// Throws, with nothing left running, if the engine cannot start.</summary>
        public MacSpeechStream(IntPtr voice, float rate)
            : this(voice, rate, null)
        {
        }

        /// <summary>A stream that plays nothing itself: each finished line, trimmed, goes to
        /// <paramref name="sink"/> with its sample rate, on the main thread, from <see cref="Update"/>.
        /// The spatial voice renders this way. Null plays through the stream's own engine.</summary>
        public MacSpeechStream(IntPtr voice, float rate, Action<float[], double> sink)
        {
            _voice = ObjC.Retain(voice);
            _rate = rate;
            _sink = sink;
            try
            {
                if (_sink == null)
                {
                    _engine = ObjC.Alloc("AVAudioEngine", "init");
                    _player = ObjC.Alloc("AVAudioPlayerNode", "init");
                    ObjC.Send(_engine, ObjC.Sel("attachNode:"), _player);
                    Connect(InitialRate);
                    if (!ObjC.SendBool(_engine, SelStartAndReturnError, IntPtr.Zero))
                    {
                        throw new InvalidOperationException("AVAudioEngine failed to start");
                    }
                }

                EnsureRenderer();
            }
            catch
            {
                // Rethrown for MacSystemVoice, which logs it and falls back to AVSpeech's own queue.
                Dispose();
                throw;
            }
        }

        /// <summary>Queue a line. False if the stream can no longer render, in which case the
        /// caller should speak it another way.</summary>
        public bool Enqueue(string text)
        {
            if (_broken)
            {
                return false;
            }

            if (text != null && text.Trim().Length > 0)
            {
                _pending.Enqueue(text);
                StartNext();
            }

            return !_broken;
        }

        /// <summary>Drop everything queued, abandon the render in flight, and stop what is playing.</summary>
        public void Clear()
        {
            _pending.Clear();
            Retire();
            if (_player != IntPtr.Zero)
            {
                ObjC.Send(_player, SelStop);
            }
        }

        /// <summary>Once per frame: reap retired renders, end a render whose delegate stays silent,
        /// collect a finished one, abandon a stalled one, and start the next.</summary>
        public void Update()
        {
            Reap();
            string problem = Interlocked.Exchange(ref _callbackProblem, null);
            if (problem != null)
            {
                Log.Error("speech: a speech callback failed: " + problem);
            }

            Render render = _inFlight;
            if (render != null)
            {
                double quiet = _finishHeard ? StallTimeoutSeconds : ZeroQuietSeconds;
                if (!render.Done && render.SawZero && render.SecondsSinceProgress > quiet)
                {
                    if (!_warnedNoFinish)
                    {
                        _warnedNoFinish = true;
                        Log.Info("speech: AVSpeech did not report a render finished; ending it by its silence");
                    }

                    render.Close();
                }

                if (render.Done)
                {
                    Finish(render);
                }
                else if (render.SecondsSinceProgress > StallTimeoutSeconds)
                {
                    Log.Error(
                        "speech: a render stalled"
                            + (render.Problem == null ? "" : " (" + render.Problem + ")")
                            + "; abandoning it"
                    );
                    Retire();
                }
            }

            StartNext();
        }

        public void Dispose()
        {
            Clear();
            try
            {
                if (_engine != IntPtr.Zero)
                {
                    ObjC.Send(_engine, SelStop);
                }
            }
            catch (Exception e)
            {
                Log.Info("speech: AVAudioEngine stop failed: " + e.Message);
            }

            ObjC.Release(_player);
            ObjC.Release(_engine);
            ObjC.Release(_format);
            ObjC.Release(_synth);
            ObjC.Release(_voice);
            _player = _engine = _format = _synth = IntPtr.Zero;
            _block = IntPtr.Zero;
            // Renders still in flight keep their synthesizer, block and handle: AVSpeech may still
            // call into them. A few hundred bytes each, only on unload while something was being
            // rendered. Blocks are never freed at all: the runtime reads a global block's flags on
            // release, so a freed one could be read after its owner is gone.
            Reap();
            if (_retired.Count > 0)
            {
                Log.Info("speech: " + _retired.Count + " render(s) still in flight at dispose; left to finish on their own");
            }

            _retired.Clear();
            _broken = true;
        }

        // ---- rendering ----

        /// <summary>A synthesizer and block for the next render, made on demand; false, and the
        /// stream broken, if they cannot be.</summary>
        private bool EnsureRenderer()
        {
            if (_synth != IntPtr.Zero)
            {
                return true;
            }

            try
            {
                _synth = ObjC.Alloc("AVSpeechSynthesizer", "init");
                // The delegate is held weakly by the synthesizer; it is one object per mod load,
                // never released, so a retired synthesizer can always call it.
                ObjC.Send(_synth, SelSetDelegate, FinishDelegate);
                _block = _freeBlocks.Count > 0 ? _freeBlocks.Pop() : MakeBlock();
                return true;
            }
            catch (Exception e)
            {
                Log.Error("speech: no renderer; the stream is unusable from here on: " + e.Message);
                ObjC.Release(_synth);
                _synth = IntPtr.Zero;
                _broken = true;
                return false;
            }
        }

        private void StartNext()
        {
            while (_inFlight == null && _pending.Count > 0 && !_broken && EnsureRenderer())
            {
                string text = _pending.Dequeue();
                IntPtr utterance = MakeUtterance(text, _voice, _rate);
                if (utterance == IntPtr.Zero)
                {
                    Log.Error("speech: AVSpeechUtterance returned nil; dropping the line");
                    continue;
                }

                Render render = new Render(utterance);
                Marshal.WriteIntPtr(_block, BlockHandleOffset, GCHandle.ToIntPtr(render.Handle));
                _inFlight = render;
                ObjC.Send(_synth, SelWrite, utterance, _block);
            }
        }

        /// <summary>An autoreleased AVSpeechUtterance for <paramref name="text"/> on
        /// <paramref name="voice"/> (Zero for AVSpeech's default) at <paramref name="rate"/>, or Zero.</summary>
        public static IntPtr MakeUtterance(string text, IntPtr voice, float rate)
        {
            IntPtr utterance = ObjC.Send(
                ClassUtterance,
                SelUtteranceWithString,
                ObjC.NSString(text)
            );
            if (utterance == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            if (voice != IntPtr.Zero)
            {
                ObjC.Send(utterance, SelSetVoice, voice);
            }

            ObjC.SendFloat(utterance, SelSetRate, rate);
            return utterance;
        }

        /// <summary>The autoreleased AVSpeechSynthesisVoice for an identifier, or Zero if AVSpeech
        /// has no such voice.</summary>
        public static IntPtr LookupVoice(string identifier)
        {
            return ObjC.Send(ClassVoice, SelVoiceWithIdentifier, ObjC.NSString(identifier));
        }

        /// <summary>Schedule a render whose audio is complete. Its synthesizer and block are kept
        /// for the next line only if the nil buffer has arrived; otherwise a trailing callback could
        /// still come, so they are retired with the render.</summary>
        private void Finish(Render render)
        {
            _inFlight = null;
            render.Forget();
            if (render.Ended)
            {
                Marshal.WriteIntPtr(_block, BlockHandleOffset, IntPtr.Zero);
                render.Handle.Free();
            }
            else
            {
                Retired retired = new Retired();
                retired.Synth = _synth;
                retired.Block = _block;
                retired.Render = render;
                _retired.Add(retired);
                _synth = IntPtr.Zero;
                _block = IntPtr.Zero;
            }

            double seconds = render.SecondsSinceStart;
            if (seconds > SlowRenderSeconds)
            {
                Log.Info("speech: slow render, " + Math.Round(seconds * 1000) + " ms for " + render.Count + " frames");
            }

            if (render.Problem != null)
            {
                Log.Error("speech: rendered speech unusable: " + render.Problem);
                return;
            }

            if (render.Count == 0 || render.SampleRate <= 0)
            {
                Log.Error("speech: a render delivered no audio; nothing to play");
                return;
            }

            try
            {
                float[] trimmed = SpeechAudio.Trim(render.Samples, render.Count, render.SampleRate);
                if (trimmed.Length == 0)
                {
                    Log.Error("speech: a render delivered only silence; nothing to play");
                    return;
                }

                if (_sink != null)
                {
                    _sink(trimmed, render.SampleRate);
                }
                else
                {
                    Schedule(trimmed, render.SampleRate);
                }
            }
            catch (Exception e)
            {
                Log.Error("speech: could not play rendered speech: " + e.Message);
            }
        }

        /// <summary>Move the render in flight and its synthesizer and block to the retired list;
        /// the next render gets new ones.</summary>
        private void Retire()
        {
            Render render = _inFlight;
            if (render == null)
            {
                return;
            }

            render.Forget();
            Retired retired = new Retired();
            retired.Synth = _synth;
            retired.Block = _block;
            retired.Render = render;
            _retired.Add(retired);
            _inFlight = null;
            _synth = IntPtr.Zero;
            _block = IntPtr.Zero;
        }

        /// <summary>Release retired synthesizers AVSpeech is finished with - the nil buffer
        /// arrived, or the render has been quiet past the stall timeout - and put their blocks up
        /// for reuse.</summary>
        private void Reap()
        {
            for (int i = _retired.Count - 1; i >= 0; i--)
            {
                Retired retired = _retired[i];
                if (!retired.Render.Ended && retired.Render.SecondsSinceProgress <= StallTimeoutSeconds)
                {
                    continue;
                }

                Marshal.WriteIntPtr(retired.Block, BlockHandleOffset, IntPtr.Zero);
                retired.Render.Handle.Free();
                ObjC.Release(retired.Synth);
                _freeBlocks.Push(retired.Block);
                _retired.RemoveAt(i);
            }
        }

        // ---- playback ----

        /// <summary>Connect the player to the mixer in float32 mono at <paramref name="sampleRate"/>,
        /// replacing any earlier connection.</summary>
        private void Connect(double sampleRate)
        {
            IntPtr format = ObjC.SendDoubleUInt(
                ObjC.Send(ObjC.Class("AVAudioFormat"), ObjC.Sel("alloc")),
                ObjC.Sel("initStandardFormatWithSampleRate:channels:"),
                sampleRate,
                1
            );
            if (format == IntPtr.Zero)
            {
                throw new InvalidOperationException("AVAudioFormat init returned nil for " + sampleRate + " Hz");
            }

            if (_format != IntPtr.Zero)
            {
                ObjC.Send(_engine, ObjC.Sel("disconnectNodeOutput:"), _player);
            }

            ObjC.Release(_format);
            _format = format;
            _formatRate = sampleRate;
            ObjC.Send(
                _engine,
                ObjC.Sel("connect:to:format:"),
                _player,
                ObjC.Send(_engine, ObjC.Sel("mainMixerNode")),
                _format
            );
        }

        /// <summary>Fade the samples' edges, copy them plus the gap into an AVAudioPCMBuffer and
        /// queue it on the player node, which plays it after whatever it already holds.</summary>
        private void Schedule(float[] trimmed, double sampleRate)
        {
            // The engine stops on its own after an output device change; bring it back first.
            // Scheduling on a node whose engine is not running raises an Objective-C exception,
            // which managed code cannot catch.
            if (
                !ObjC.SendBool(_engine, SelIsRunning)
                && !ObjC.SendBool(_engine, SelStartAndReturnError, IntPtr.Zero)
            )
            {
                Log.Error("speech: AVAudioEngine failed to restart; dropping the line");
                return;
            }

            // A voice with another native rate: the player's buffers must match its connection,
            // so reconnect. Whatever the old voice still had queued is dropped.
            if (sampleRate != _formatRate)
            {
                ObjC.Send(_player, SelStop);
                Connect(sampleRate);
            }

            SpeechAudio.FadeEdges(trimmed, sampleRate);
            int frames = trimmed.Length + (int)(GapSeconds * sampleRate);
            IntPtr buffer = ObjC.Send(
                ObjC.Send(ClassPcmBuffer, SelAlloc),
                SelInitBuffer,
                _format,
                new IntPtr(frames)
            );
            if (buffer == IntPtr.Zero)
            {
                Log.Error("speech: AVAudioPCMBuffer init returned nil");
                return;
            }

            IntPtr channels = ObjC.Send(buffer, SelFloatChannelData);
            if (channels == IntPtr.Zero)
            {
                Log.Error("speech: AVAudioPCMBuffer has no float channel data");
                ObjC.Release(buffer);
                return;
            }

            IntPtr channel = Marshal.ReadIntPtr(channels);
            Marshal.Copy(trimmed, 0, channel, trimmed.Length);
            int gap = frames - trimmed.Length;
            Marshal.Copy(
                new float[gap],
                0,
                new IntPtr(channel.ToInt64() + (long)trimmed.Length * sizeof(float)),
                gap
            );
            ObjC.Send(buffer, SelSetFrameLength, new IntPtr(frames));

            ObjC.Send(_player, SelScheduleBuffer, buffer, IntPtr.Zero);
            ObjC.Release(buffer); // the node holds its own reference until played
            ObjC.Send(_player, SelPlay); // idempotent while playing; needed after a stop or an engine restart
        }

        // ---- the callback block ----

        // An Objective-C block is a struct the runtime and the callee both read: isa, flags,
        // reserved, the invoke function, a descriptor, then any captured variables. This one is a
        // global block (never copied, never freed by the runtime) whose single captured variable
        // is a GCHandle to the Render it is serving, rewritten between renders. Layout per the
        // Clang Block ABI; the signature says "void, taking the block and an object".
        private const int BlockSize = 40;
        private const int BlockHandleOffset = 32;
        private const int BlockIsGlobal = 1 << 28;
        private const int BlockHasSignature = 1 << 30;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void BufferCallback(IntPtr block, IntPtr buffer);

        // Kept alive for the process: the function pointer below must stay valid.
        private static readonly BufferCallback OnBufferDelegate = OnBuffer;
        private static readonly IntPtr OnBufferPointer = Marshal.GetFunctionPointerForDelegate(OnBufferDelegate);
        private static readonly IntPtr Descriptor = MakeDescriptor();
        private static readonly IntPtr GlobalBlockClass = ObjC.Symbol("_NSConcreteGlobalBlock");
        [ModOwned("a speech callback failure waiting to be logged")]
        private static string _callbackProblem; // set on a callback when it fails outside any render; logged by Update

        private static IntPtr MakeDescriptor()
        {
            IntPtr descriptor = Marshal.AllocHGlobal(24);
            Marshal.WriteIntPtr(descriptor, 0, IntPtr.Zero); // reserved
            Marshal.WriteIntPtr(descriptor, 8, new IntPtr(BlockSize)); // size of the block literal
            Marshal.WriteIntPtr(descriptor, 16, Marshal.StringToHGlobalAnsi("v16@?0@8")); // signature
            return descriptor;
        }

        private static IntPtr MakeBlock()
        {
            if (GlobalBlockClass == IntPtr.Zero)
            {
                throw new InvalidOperationException("_NSConcreteGlobalBlock not found");
            }

            IntPtr block = Marshal.AllocHGlobal(BlockSize);
            Marshal.WriteIntPtr(block, 0, GlobalBlockClass);
            Marshal.WriteInt32(block, 8, BlockIsGlobal | BlockHasSignature);
            Marshal.WriteInt32(block, 12, 0);
            Marshal.WriteIntPtr(block, 16, OnBufferPointer);
            Marshal.WriteIntPtr(block, 24, Descriptor);
            Marshal.WriteIntPtr(block, BlockHandleOffset, IntPtr.Zero);
            return block;
        }

        /// <summary>AVSpeech hands over one AVAudioBuffer per call, zero-frame buffers between the
        /// pieces of a long text, and nil at the end. Nothing may throw out of here.</summary>
        private static void OnBuffer(IntPtr block, IntPtr buffer)
        {
            IntPtr pool = ObjC.AutoreleasePoolPush();
            Render render = null;
            try
            {
                IntPtr handle = Marshal.ReadIntPtr(block, BlockHandleOffset);
                if (handle == IntPtr.Zero)
                {
                    return; // a buffer for a render already collected
                }

                render = GCHandle.FromIntPtr(handle).Target as Render;
                if (render != null)
                {
                    render.Append(buffer);
                }
            }
            catch (Exception e)
            {
                if (render != null)
                {
                    render.Fail(e.Message);
                }
                else
                {
                    Interlocked.Exchange(ref _callbackProblem, e.Message);
                }
            }
            finally
            {
                ObjC.AutoreleasePoolPop(pool);
            }
        }

        // ---- the synthesizer's delegate ----

        // An Objective-C class of the mod's own, whose two methods end a render. Its name is unique
        // to this load of the mod, because a hot reload brings a new copy of this code and the old
        // class, still answering for synthesizers the old copy retired, keeps pointing at the old
        // copy's callback. One instance serves every synthesizer and is never released.

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FinishCallback(IntPtr self, IntPtr selector, IntPtr synthesizer, IntPtr utterance);

        // Kept alive for the process: the function pointer below must stay valid.
        private static readonly FinishCallback OnFinishDelegate = OnFinish;
        private static readonly IntPtr OnFinishPointer = Marshal.GetFunctionPointerForDelegate(OnFinishDelegate);
        private static readonly object RendersLock = new object();

        [ModOwned("the renders whose utterance the synthesizer's delegate may still end, by utterance")]
        private static readonly Dictionary<IntPtr, Render> RendersByUtterance = new Dictionary<IntPtr, Render>();

        [ModOwned("whether the synthesizer's delegate has ended a render on this Mac")]
        private static volatile bool _finishHeard;

        private static readonly IntPtr FinishDelegate = MakeFinishDelegate();

        private static IntPtr MakeFinishDelegate()
        {
            IntPtr cls = ObjC.AllocateClassPair(
                ObjC.Class("NSObject"),
                "SongsOfConquestAccessSpeechFinish_" + Guid.NewGuid().ToString("N"),
                IntPtr.Zero);
            if (cls == IntPtr.Zero)
            {
                throw new InvalidOperationException("objc_allocateClassPair returned nil");
            }

            IntPtr protocol = ObjC.Protocol("AVSpeechSynthesizerDelegate");
            if (protocol != IntPtr.Zero)
            {
                ObjC.AddProtocol(cls, protocol);
            }

            ObjC.AddMethod(cls, ObjC.Sel("speechSynthesizer:didFinishSpeechUtterance:"), OnFinishPointer, "v@:@@");
            ObjC.AddMethod(cls, ObjC.Sel("speechSynthesizer:didCancelSpeechUtterance:"), OnFinishPointer, "v@:@@");
            ObjC.RegisterClassPair(cls);
            return ObjC.Send(ObjC.Send(cls, ObjC.Sel("alloc")), ObjC.Sel("init"));
        }

        /// <summary>The delegate's two methods: the utterance is finished or cancelled, so its
        /// render's audio is complete. The utterance must match, because a synthesizer whose nil
        /// buffer came first is reused, and a late callback for its last utterance must not end
        /// the next one. Nothing may throw out of here.</summary>
        private static void OnFinish(IntPtr self, IntPtr selector, IntPtr synthesizer, IntPtr utterance)
        {
            try
            {
                Render render;
                lock (RendersLock)
                {
                    if (!RendersByUtterance.TryGetValue(utterance, out render))
                    {
                        return;
                    }
                }

                _finishHeard = true;
                render.Close();
            }
            catch (Exception e)
            {
                Interlocked.Exchange(ref _callbackProblem, e.Message);
            }
        }

        /// <summary>One utterance being rendered: the samples the buffer callback appends, read by
        /// <see cref="Update"/> once <see cref="Done"/>.</summary>
        private sealed class Render
        {
            private readonly object _lock = new object();
            private readonly long _started = Stopwatch.GetTimestamp();
            private float[] _samples = new float[4096];
            private int _count;
            private volatile bool _done;
            private volatile bool _ended;
            private volatile bool _sawZero;
            private string _problem;
            private long _lastProgress = Stopwatch.GetTimestamp();
            private IntPtr _utterance; // owned (+1) until Forget: the identity the delegate matches

            public GCHandle Handle;
            public double SampleRate;

            /// <summary>The audio is complete: the delegate reported the utterance finished or
            /// cancelled, the nil buffer arrived, or a zero-frame buffer was followed by silence.</summary>
            public bool Done
            {
                get { return _done; }
            }

            /// <summary>The nil buffer arrived: AVSpeech promises no further callbacks.</summary>
            public bool Ended
            {
                get { return _ended; }
            }

            /// <summary>A zero-frame buffer arrived: the end of a piece of the text, maybe the last.</summary>
            public bool SawZero
            {
                get { return _sawZero; }
            }

            public string Problem
            {
                get
                {
                    lock (_lock)
                    {
                        return _problem;
                    }
                }
            }

            public double SecondsSinceStart
            {
                get { return (Stopwatch.GetTimestamp() - _started) / (double)Stopwatch.Frequency; }
            }

            public double SecondsSinceProgress
            {
                get
                {
                    return (Stopwatch.GetTimestamp() - Thread.VolatileRead(ref _lastProgress))
                        / (double)Stopwatch.Frequency;
                }
            }

            /// <summary>The samples so far, and how many; only read once <see cref="Done"/>, after
            /// which nothing more is written.</summary>
            public float[] Samples
            {
                get { return _samples; }
            }

            public int Count
            {
                get { return _count; }
            }

            public Render(IntPtr utterance)
            {
                Handle = GCHandle.Alloc(this);
                _utterance = ObjC.Retain(utterance);
                lock (RendersLock)
                {
                    RendersByUtterance[_utterance] = this;
                }
            }

            /// <summary>The delegate need not find this render any more: its audio was collected, or
            /// it was retired.</summary>
            public void Forget()
            {
                if (_utterance == IntPtr.Zero)
                {
                    return;
                }

                lock (RendersLock)
                {
                    Render registered;
                    if (RendersByUtterance.TryGetValue(_utterance, out registered) && registered == this)
                    {
                        RendersByUtterance.Remove(_utterance);
                    }
                }

                ObjC.Release(_utterance);
                _utterance = IntPtr.Zero;
            }

            /// <summary>The audio is complete; nothing more is written to the samples.</summary>
            public void Close()
            {
                lock (_lock)
                {
                    _done = true;
                }
            }

            public void Append(IntPtr buffer)
            {
                Thread.VolatileWrite(ref _lastProgress, Stopwatch.GetTimestamp());
                if (buffer == IntPtr.Zero)
                {
                    // Not documented, but the only sensible meaning of a nil buffer: the render is
                    // over, nothing more is coming.
                    _ended = true;
                    Close();
                    return;
                }

                if (!ObjC.SendBool(buffer, SelIsKindOfClass, ClassPcmBuffer))
                {
                    Fail("AVSpeech delivered a buffer that is not PCM");
                    return;
                }

                int frames = (int)(ObjC.Send(buffer, SelFrameLength).ToInt64() & 0xFFFFFFFF); // AVAudioFrameCount, 32-bit
                if (frames == 0)
                {
                    _sawZero = true; // the end of one piece; more may follow
                    return;
                }

                double rate = ObjC.SendReturningDouble(ObjC.Send(buffer, SelFormat), SelSampleRate);
                IntPtr channels = ObjC.Send(buffer, SelFloatChannelData);
                if (channels == IntPtr.Zero)
                {
                    Fail("AVSpeech delivered a buffer without float channel data");
                    return;
                }

                lock (_lock)
                {
                    // The audio was already closed; Update may be reading the samples, so nothing
                    // after that is written.
                    if (_done)
                    {
                        return;
                    }

                    if (SampleRate <= 0)
                    {
                        SampleRate = rate;
                    }
                    else if (rate != SampleRate)
                    {
                        if (_problem == null)
                        {
                            _problem = "sample rate changed from " + SampleRate + " to " + rate + " within one utterance";
                        }

                        return;
                    }

                    if (_count + frames > _samples.Length)
                    {
                        Array.Resize(ref _samples, Math.Max(_samples.Length * 2, _count + frames));
                    }

                    Marshal.Copy(Marshal.ReadIntPtr(channels), _samples, _count, frames); // channel 0; speech voices are mono
                    _count += frames;
                }
            }

            public void Fail(string problem)
            {
                lock (_lock)
                {
                    if (_problem == null)
                    {
                        _problem = problem;
                    }
                }
            }
        }
    }
}
