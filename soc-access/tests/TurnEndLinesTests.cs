using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Events;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class TurnEndLinesTests
    {
        private readonly TurnEndLines _lines = new TurnEndLines();
        private float _now;
        private int _round = 1;
        private int _turn = 1;
        private bool _localPlaying = true;
        private bool _humanTurn = true;

        [TestMethod]
        public void TheFirstLookOnlyNotesWhoHasEnded()
        {
            Assert.AreEqual("", Hear(true, false));
        }

        [TestMethod]
        public void AnotherPlayersEndIsSaidAndSoIsTakingItBack()
        {
            Hear(false, false);
            Assert.AreEqual("Done 1", Hear(true, false));
            Assert.AreEqual("Undone 1", Hear(false, false));
        }

        [TestMethod]
        public void TheLastOtherPlayersEndIsOneLineForEveryone()
        {
            Hear(true, false);
            Assert.AreEqual("AllOthersDone", Hear(true, true));
        }

        [TestMethod]
        public void NothingIsSaidForTheLastOneWhenTheLocalPlayerHasEnded()
        {
            _localPlaying = false;
            Hear(false, false);
            Assert.AreEqual("Done 1", Hear(true, false));
            Assert.AreEqual("", Hear(true, true));
        }

        [TestMethod]
        public void ANewRoundIsNotATurnTakenBack()
        {
            Hear(true, false);
            _round++;
            _turn++;
            Assert.AreEqual("", Hear(false, false));
        }

        [TestMethod]
        public void AnEndThatStartsAHumansTurnIsLeftToThatTurnsLine()
        {
            Hear(false, false);

            // The mark comes first and the turn moves on just after it.
            Assert.AreEqual("", Step(0.02f, true, false));
            _turn++;
            Assert.AreEqual("", Hear(true, false));
        }

        [TestMethod]
        public void AnEndThatStartsAnAisTurnIsSaid()
        {
            Hear(false, false);
            _turn++;
            _humanTurn = false;
            Assert.AreEqual("Done 1", Hear(true, false));
        }

        [TestMethod]
        public void EachLineHasItsWording()
        {
            Assert.AreEqual("Neurrone ended their turn", new TurnEndedEvent(PlayerLineKind.Done, "Neurrone").GetSpeechText());
            Assert.AreEqual("Neurrone cancelled their end of turn", new TurnEndedEvent(PlayerLineKind.Undone, "Neurrone").GetSpeechText());
            Assert.AreEqual("All other players ended their turn", new TurnEndedEvent(PlayerLineKind.AllOthersDone, null).GetSpeechText());
        }

        // A second of frames with players 1 and 2 as given, and everything said during it.
        private string Hear(params bool[] ended)
        {
            List<string> heard = new List<string>();
            for (int i = 0; i < 10; i++)
            {
                heard.Add(Step(0.1f, ended));
            }

            return string.Join(", ", heard.Where(line => line.Length > 0));
        }

        private string Step(float seconds, params bool[] ended)
        {
            _now += seconds;
            PlayerFlag[] others = ended.Select((value, i) => new PlayerFlag(i + 1, value)).ToArray();
            List<PlayerLine> lines = _lines.Of(_now, _round, _turn, others, _localPlaying, _humanTurn);
            return lines == null
                ? ""
                : string.Join(", ", lines.Select(line => line.Kind == PlayerLineKind.AllOthersDone ? "AllOthersDone" : line.Kind + " " + line.Id));
        }
    }
}
