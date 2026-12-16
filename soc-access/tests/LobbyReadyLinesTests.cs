using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class LobbyReadyLinesTests
    {
        private const int Local = 0;

        private readonly PlayerFlagWatch _watch = new PlayerFlagWatch();
        private float _now;

        [TestMethod]
        public void OpeningTheLobbyOnlyNotesWhoIsReady()
        {
            Assert.AreEqual("", Hear(Player(Local, false), Player(1, true), Player(2, false)));
        }

        [TestMethod]
        public void AnotherPlayersChangeNamesThem()
        {
            Hear(Player(Local, false), Player(1, false), Player(2, false));
            Assert.AreEqual("Done 1", Hear(Player(Local, false), Player(1, true), Player(2, false)));
            Assert.AreEqual("Undone 1", Hear(Player(Local, false), Player(1, false), Player(2, false)));
        }

        [TestMethod]
        public void TheLastOtherPlayerReadyIsOneLineForEveryone()
        {
            Hear(Player(Local, false), Player(1, true), Player(2, false));
            Assert.AreEqual("AllOthersDone", Hear(Player(Local, false), Player(1, true), Player(2, true)));
            Hear(Player(Local, true), Player(1, true), Player(2, false));
            Assert.AreEqual("AllDone", Hear(Player(Local, true), Player(1, true), Player(2, true)));
        }

        [TestMethod]
        public void TheLocalPlayersOwnReadyIsSaidOnlyWhenItIsTheLast()
        {
            Hear(Player(Local, false), Player(1, false));
            Assert.AreEqual("", Hear(Player(Local, true), Player(1, false)));
            Assert.AreEqual("", Hear(Player(Local, false), Player(1, false)));
            Hear(Player(Local, false), Player(1, true));
            Assert.AreEqual("AllDone", Hear(Player(Local, true), Player(1, true)));
        }

        [TestMethod]
        public void NoOtherPlayerMeansNoLine()
        {
            Hear(Player(Local, false));
            Assert.AreEqual("", Hear(Player(Local, true)));
        }

        [TestMethod]
        public void JoiningLeavingAndChangingSeatsSayNothing()
        {
            Hear(Player(Local, true), Player(1, true));

            // The seat still carries the ready mark of whoever left it, until the game's next command.
            Assert.AreEqual("", Step(0.02f, Player(Local, true), Player(1, true), Player(2, true, seats: 4)));
            Assert.AreEqual("", Hear(Player(Local, true), Player(1, true), Player(2, false, seats: 4)));
            Assert.AreEqual("", Step(0.02f, Player(Local, true), Player(1, true), Player(2, true, seats: 8)));
            Assert.AreEqual("", Hear(Player(Local, true), Player(1, true), Player(2, false, seats: 8)));
            Assert.AreEqual("", Hear(Player(Local, true), Player(1, true)));
        }

        // A second of frames with the players as given, and everything said during it.
        private string Hear(params PlayerFlag[] players)
        {
            List<string> heard = new List<string>();
            for (int i = 0; i < 10; i++)
            {
                heard.Add(Step(0.1f, players));
            }

            return string.Join(", ", heard.Where(line => line.Length > 0));
        }

        private string Step(float seconds, params PlayerFlag[] players)
        {
            _now += seconds;
            List<PlayerLine> lines = LobbyReadyLines.Of(_watch, _now, players, Local);
            return lines == null ? "" : string.Join(", ", lines.Select(Describe));
        }

        private static string Describe(PlayerLine line)
        {
            return line.Kind == PlayerLineKind.Done || line.Kind == PlayerLineKind.Undone ? line.Kind + " " + line.Id : line.Kind.ToString();
        }

        private static PlayerFlag Player(int id, bool ready, int seats = 0)
        {
            return new PlayerFlag(id, ready, seats);
        }
    }
}
