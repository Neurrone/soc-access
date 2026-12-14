using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class TurnCountdownTests
    {
        [TestMethod]
        public void WholeSecondsRoundUp()
        {
            Assert.AreEqual(150, TurnTimerWarnings.WholeSeconds(149.2f));
            Assert.AreEqual(120, TurnTimerWarnings.WholeSeconds(120f));
            Assert.AreEqual(1, TurnTimerWarnings.WholeSeconds(0.3f));
            Assert.AreEqual(0, TurnTimerWarnings.WholeSeconds(-2f));
        }

        [TestMethod]
        public void OpponentTimeOnlyWhileTheGameDrawsItOnAnotherSidesTurn()
        {
            Assert.AreEqual(34, TurnTimerWarnings.OpponentSeconds(false, true, 33.6f));
            Assert.AreEqual(0, TurnTimerWarnings.OpponentSeconds(false, true, -0.5f));
            Assert.AreEqual(-1, TurnTimerWarnings.OpponentSeconds(false, false, 80f));
            Assert.AreEqual(-1, TurnTimerWarnings.OpponentSeconds(true, true, 30f));
        }

        [TestMethod]
        public void ThresholdsAreWholeMinutesThenThirtyAndTen()
        {
            Assert.IsTrue(TurnTimerWarnings.IsThreshold(180));
            Assert.IsTrue(TurnTimerWarnings.IsThreshold(60));
            Assert.IsTrue(TurnTimerWarnings.IsThreshold(30));
            Assert.IsTrue(TurnTimerWarnings.IsThreshold(10));
            Assert.IsFalse(TurnTimerWarnings.IsThreshold(90));
            Assert.IsFalse(TurnTimerWarnings.IsThreshold(45));
            Assert.IsFalse(TurnTimerWarnings.IsThreshold(0));
        }

        [TestMethod]
        public void ReachedOnlyWhenCrossingDownwardsWithinTolerance()
        {
            Assert.AreEqual(120, TurnTimerWarnings.Reached(121, 120));
            Assert.AreEqual(120, TurnTimerWarnings.Reached(121, 119));
            Assert.AreEqual(-1, TurnTimerWarnings.Reached(120, 119));
            Assert.AreEqual(-1, TurnTimerWarnings.Reached(130, 100));
            Assert.AreEqual(-1, TurnTimerWarnings.Reached(29, 31));
        }

        [TestMethod]
        public void TwoAndAHalfMinuteTurnSpeaksStartThenEachThresholdInOrder()
        {
            TurnCountdown countdown = new TurnCountdown();
            TurnTimerCue start = countdown.Observe(1, 150);
            Assert.AreEqual(TurnTimerCueKind.Start, start.Kind);
            Assert.AreEqual(150, start.Seconds);

            System.Collections.Generic.List<int> warnings = new System.Collections.Generic.List<int>();
            for (int s = 149; s >= 0; s--)
            {
                TurnTimerCue cue = countdown.Observe(1, s);
                Assert.AreNotEqual(TurnTimerCueKind.Start, cue.Kind);
                if (cue.Kind == TurnTimerCueKind.Warning)
                {
                    warnings.Add(cue.Seconds);
                }
            }

            CollectionAssert.AreEqual(new[] { 120, 60, 30, 10 }, warnings);
        }

        [TestMethod]
        public void NewKeyOrRestartAfterStoppingIsAStart()
        {
            TurnCountdown countdown = new TurnCountdown();
            countdown.Observe(1, 90);
            Assert.AreEqual(TurnTimerCueKind.Start, countdown.Observe(2, 80).Kind);
            Assert.AreEqual(TurnTimerCueKind.None, countdown.Observe(2, -1).Kind);
            Assert.AreEqual(TurnTimerCueKind.Start, countdown.Observe(2, 70).Kind);
        }
    }
}
