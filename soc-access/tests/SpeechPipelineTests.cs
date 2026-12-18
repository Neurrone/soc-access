using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Audio;
using SongsOfConquestAccess.Speech;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>Where a placed line goes: the screen reader with the spatial voice off, the spatial
    /// voice alone with it on, and the dev server's tap either way.</summary>
    [TestClass]
    public sealed class SpeechPipelineTests : ModSettingsFixture
    {
        private readonly List<string> _screenReader = new List<string>();
        private readonly List<string> _heard = new List<string>();
        private FakeSpatialVoice _spatial;

        [TestInitialize]
        public void SetUp()
        {
            BindTemporaryConfig();
            _spatial = new FakeSpatialVoice();
            SpeechPipeline.Initialize((text, interrupt) => _screenReader.Add(text + (interrupt ? " (interrupt)" : string.Empty)));
            SpeechPipeline.UseSpatialVoice(_spatial);
            SpeechPipeline.Observer = _heard.Add;
        }

        [TestCleanup]
        public void TearDown()
        {
            SpeechPipeline.Observer = null;
            SpeechPipeline.Shutdown();
        }

        [TestMethod]
        public void WithTheSettingOffAPlacedLineGoesToTheScreenReaderAsBefore()
        {
            SpeechPipeline.OutputSpatial(new SpeechRequest("Pile of Wood, 3e", interrupt: false), new SpatialPlacement(3, 0, 0));

            CollectionAssert.AreEqual(new[] { "Pile of Wood, 3e" }, _screenReader);
            CollectionAssert.AreEqual(new[] { "Pile of Wood, 3e" }, _heard);
            Assert.AreEqual(0, _spatial.Spoken.Count);
        }

        [TestMethod]
        public void WithTheSettingOnAPlacedLineGoesToTheSpatialVoiceAlone()
        {
            ModSettings.SetSpatialVoice(true);

            SpeechPipeline.OutputSpatial(new SpeechRequest("Pile of Wood, 3e", interrupt: false), new SpatialPlacement(3, -1, 2));

            Assert.AreEqual(0, _screenReader.Count);
            CollectionAssert.AreEqual(new[] { "Pile of Wood, 3e" }, _heard);
            CollectionAssert.AreEqual(new[] { "Pile of Wood, 3e @ 3,-1,2" }, _spatial.Spoken);
        }

        [TestMethod]
        public void WithTheSettingOnButTheVoiceDownTheScreenReaderSpeaks()
        {
            ModSettings.SetSpatialVoice(true);
            _spatial.IsReady = false;

            SpeechPipeline.OutputSpatial(new SpeechRequest("Pile of Wood, 3e", interrupt: false), new SpatialPlacement(3, 0, 0));

            CollectionAssert.AreEqual(new[] { "Pile of Wood, 3e" }, _screenReader);
            Assert.AreEqual(0, _spatial.Spoken.Count);
        }

        /// <summary>The sweep's lines with the spatial voice off: the first as asked, the rest queued
        /// behind it on the screen reader, which a key the mod handles silences.</summary>
        [TestMethod]
        public void LinesInTurnQueueOnTheScreenReaderBehindTheFirst()
        {
            SpeechPipeline.OutputSpatialInTurn(Sweep());

            CollectionAssert.AreEqual(new[] { "Wood, 4n (interrupt)", "Gold, 6e" }, _screenReader);
            CollectionAssert.AreEqual(new[] { "Wood, 4n", "Gold, 6e" }, _heard);
        }

        /// <summary>The sweep's lines with the spatial voice on go to it to speak in turn, each from
        /// its own place, and a key press, which stops the voice, drops the ones not yet spoken.</summary>
        [TestMethod]
        public void LinesInTurnGoToTheSpatialVoiceAndAKeyDropsTheRest()
        {
            ModSettings.SetSpatialVoice(true);

            SpeechPipeline.OutputSpatialInTurn(Sweep());
            _spatial.Next();
            SpeechPipeline.StopSpatialVoice();
            _spatial.Next();

            Assert.AreEqual(0, _screenReader.Count);
            CollectionAssert.AreEqual(new[] { "Wood, 4n", "Gold, 6e" }, _heard);
            CollectionAssert.AreEqual(new[] { "Wood, 4n @ 0,4,0" }, _spatial.Spoken);
        }

        private static List<KeyValuePair<SpeechRequest, SpatialPlacement>> Sweep()
        {
            return new List<KeyValuePair<SpeechRequest, SpatialPlacement>>
            {
                new KeyValuePair<SpeechRequest, SpatialPlacement>(new SpeechRequest("Wood, 4n", interrupt: true), new SpatialPlacement(0, 4, 0)),
                new KeyValuePair<SpeechRequest, SpatialPlacement>(new SpeechRequest("Gold, 6e", interrupt: true), new SpatialPlacement(6, 0, 0))
            };
        }

        /// <summary>Speaks a line when asked and holds lines in turn until <see cref="Next"/> says the
        /// one before has played, as the real voice's frame update does.</summary>
        private sealed class FakeSpatialVoice : ISpatialVoice
        {
            public readonly List<string> Spoken = new List<string>();
            private readonly Queue<KeyValuePair<string, SpatialPlacement>> _inTurn = new Queue<KeyValuePair<string, SpatialPlacement>>();
            public bool IsReady = true;

            public bool Ready
            {
                get { return IsReady; }
            }

            public void Speak(string text, SpatialPlacement placement)
            {
                Spoken.Add(text + " @ " + placement.East + "," + placement.North + "," + placement.Height);
            }

            public void SpeakInTurn(IList<KeyValuePair<string, SpatialPlacement>> lines)
            {
                _inTurn.Clear();
                foreach (KeyValuePair<string, SpatialPlacement> line in lines)
                {
                    _inTurn.Enqueue(line);
                }
            }

            public void Next()
            {
                if (_inTurn.Count > 0)
                {
                    KeyValuePair<string, SpatialPlacement> line = _inTurn.Dequeue();
                    Speak(line.Key, line.Value);
                }
            }

            public void Stop()
            {
                _inTurn.Clear();
            }

            public void Update()
            {
            }
        }
    }
}
