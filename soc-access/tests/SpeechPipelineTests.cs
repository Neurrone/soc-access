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

        private sealed class FakeSpatialVoice : ISpatialVoice
        {
            public readonly List<string> Spoken = new List<string>();
            public bool IsReady = true;

            public bool Ready
            {
                get { return IsReady; }
            }

            public void Speak(string text, SpatialPlacement placement)
            {
                Spoken.Add(text + " @ " + placement.East + "," + placement.North + "," + placement.Height);
            }

            public void Stop()
            {
            }

            public void Update()
            {
            }
        }
    }
}
