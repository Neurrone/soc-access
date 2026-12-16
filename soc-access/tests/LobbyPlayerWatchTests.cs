using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.UI;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class LobbyPlayerWatchTests
    {
        private const int Local = 0;

        private readonly LobbySeatMemory _memory = new LobbySeatMemory();
        private LobbyPlayerWatch _watch;
        private float _now;
        private string _map = "first";

        [TestInitialize]
        public void Open()
        {
            OpenPage("lobby");
        }

        [TestMethod]
        public void ASeatLostWhileThePageWasAwayIsSaidOnTheReturnAndNothingElseIs()
        {
            Hear(Player(Local, 1), Player(1, 2), Player(2, 4), Player(3, 8), Player(4, 0));
            OpenPage("lobby");

            // 1 lost their seat, 2 moved, 3 left, 4 had none, 5 and 6 came.
            LobbyPlayer[] back = { Player(Local, 1), Player(1, 0), Player(2, 2), Player(4, 0), Player(5, 4), Player(6, 0) };
            Assert.AreEqual("", Hear(back));
            Assert.AreEqual("", Hear(back));
            Assert.AreEqual("LostSeat 1", Hear(back));

            OpenPage("lobby");
            Assert.AreEqual("", Hear(back) + Hear(back) + Hear(back));
        }

        [TestMethod]
        public void SeatsGivenBackMomentsAfterTheReturnSayNothing()
        {
            Hear(Player(Local, 1), Player(1, 2));
            OpenPage("lobby");
            Step(0.1f, Player(Local, 0), Player(1, 0));
            LobbyPlayer[] back = { Player(Local, 1), Player(1, 2) };
            Assert.AreEqual("", Hear(back) + Hear(back) + Hear(back));
        }

        [TestMethod]
        public void AnotherLobbyStartsFresh()
        {
            Hear(Player(Local, 1), Player(1, 2));
            OpenPage("another lobby");
            LobbyPlayer[] there = { Player(Local, 0), Player(1, 0) };
            Assert.AreEqual("", Hear(there) + Hear(there) + Hear(there));
        }

        [TestMethod]
        public void OpeningTheLobbyOnlyNotesWhoIsThere()
        {
            Assert.AreEqual("", Hear(Player(Local, 1), Player(1, 2, faction: 3)));
        }

        [TestMethod]
        public void JoiningIsOneLineWithoutTheSeatAndItsDefaults()
        {
            Hear(Player(Local, 1));
            Step(0.1f, Player(Local, 1), Player(1, 0));
            Step(0.1f, Player(Local, 1), Player(1, 2, faction: 3, partnership: 0));
            Assert.AreEqual("Joined 1", Hear(Player(Local, 1), Player(1, 2, faction: 99, partnership: 1)));
        }

        [TestMethod]
        public void APlayerStillBeingLetInHasNotJoined()
        {
            Hear(Player(Local, 1));
            Assert.AreEqual("", Hear(Player(Local, 1), Arriving(1)));
            Assert.AreEqual("", Hear(Player(Local, 1)));
            Hear(Player(Local, 1), Arriving(2));
            Assert.AreEqual("Joined 2", Hear(Player(Local, 1), Player(2, 2)));
        }

        [TestMethod]
        public void LeavingIsSaidOnce()
        {
            Hear(Player(Local, 1), Player(1, 2));
            Assert.AreEqual("Left 1", Hear(Player(Local, 1)));
            Assert.AreEqual("", Hear(Player(Local, 1)));
        }

        [TestMethod]
        public void AKickIsSaidAtOnceAndInPlaceOfLeaving()
        {
            Hear(Player(Local, 1), Player(1, 2));
            _watch.Kick(1);
            Assert.AreEqual("Kicked 1", Step(0.1f, Player(Local, 1), Player(1, 2)));
            Assert.AreEqual("", Hear(Player(Local, 1), Player(1, 0)));
            Assert.AreEqual("", Hear(Player(Local, 1)));

            Assert.AreEqual("Joined 1", Hear(Player(Local, 1), Player(1, 2)));
            Assert.AreEqual("Left 1", Hear(Player(Local, 1)));
        }

        [TestMethod]
        public void AKickedPlayerGivenASeatAgainHasJoined()
        {
            Hear(Player(Local, 1), Player(1, 2));
            _watch.Kick(1);
            Hear(Player(Local, 1), Player(1, 0));
            Assert.AreEqual("Joined 1", Hear(Player(Local, 1), Player(1, 4)));
            Assert.AreEqual("Left 1", Hear(Player(Local, 1)));
        }

        [TestMethod]
        public void TheLocalPlayerLosingTheConnectionSaysNothing()
        {
            Hear(Player(Local, 1), Player(1, 2));
            Assert.AreEqual("", Hear());
        }

        [TestMethod]
        public void ChangingSeatsIsOneLineWithAMomentBetweenThem()
        {
            Hear(Player(Local, 1), Player(1, 2, faction: 3, partnership: 1));
            Assert.AreEqual("", Hear(Player(Local, 1), Player(1, 0)));
            Assert.AreEqual("MovedSeat 1 3", Hear(Player(Local, 1), Player(1, 8, faction: 99, partnership: 3)));
            Hear(Player(Local, 1), Player(1, 0));
            Assert.AreEqual("", Hear(Player(Local, 1), Player(1, 8, faction: 99, partnership: 3)));
        }

        [TestMethod]
        public void LosingASeatIsSaidOnceAndThenAnySeatTakenIs()
        {
            Hear(Player(Local, 1), Player(1, 2));
            Hear(Player(Local, 1), Player(1, 0));
            Hear(Player(Local, 1), Player(1, 0));
            Assert.AreEqual("LostSeat 1", Hear(Player(Local, 1), Player(1, 0)));
            Assert.AreEqual("", Hear(Player(Local, 1), Player(1, 0)));
            Assert.AreEqual("MovedSeat 1 1", Hear(Player(Local, 1), Player(1, 2)));
        }

        [TestMethod]
        public void JoiningWithoutASeatIsOneLineAndTheFirstSeatIsSaid()
        {
            Hear(Player(Local, 1));
            Assert.AreEqual("", Hear(Player(Local, 1), Arriving(1)));
            Step(1f, Player(Local, 1), Player(1, 0));
            Assert.AreEqual("JoinedWithoutSeat 1", Hear(Player(Local, 1), Player(1, 0)));
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual("", Hear(Player(Local, 1), Player(1, 0)));
            }

            Assert.AreEqual("MovedSeat 1 2", Hear(Player(Local, 1), Player(1, 4)));
        }

        [TestMethod]
        public void APlayerWithoutASeatWhenTheLobbyOpensIsSaidOnlyToTakeOne()
        {
            Assert.AreEqual("", Hear(Player(Local, 1), Player(1, 0)));
            Assert.AreEqual("MovedSeat 1 1", Hear(Player(Local, 1), Player(1, 2)));
        }

        [TestMethod]
        public void TheLocalPlayerLosingTheirSeatIsSaidAlsoWhileSomeoneIsLetIn()
        {
            Hear(Player(Local, 1), Player(1, 2));
            Hear(Player(Local, 0), Player(1, 2));
            Hear(Arriving(Local), Player(1, 2), Arriving(2));
            Assert.AreEqual("LostSeat 0", Hear(Arriving(Local), Player(1, 2), Arriving(2)));
            Assert.AreEqual("Joined 2", Hear(Player(Local, 0), Player(1, 2), Player(2, 4)));
        }

        [TestMethod]
        public void TheLocalPlayerBeingKickedIsNotSaid()
        {
            Hear(Player(Local, 1), Player(1, 2));
            _watch.Kick(Local);
            Hear(Player(Local, 0), Player(1, 2));
            Hear(Player(Local, 0), Player(1, 2));
            Assert.AreEqual("", Hear(Player(Local, 0), Player(1, 2)));
        }

        [TestMethod]
        public void OnlyTheLastOfSeveralPicksIsSaid()
        {
            Hear(Player(Local, 1), Player(1, 2, faction: 1));
            Assert.AreEqual("", Step(0.1f, Player(Local, 1), Player(1, 2, faction: 2)));
            Assert.AreEqual("", Step(0.9f, Player(Local, 1), Player(1, 2, faction: 3)));
            Assert.AreEqual("", Step(0.9f, Player(Local, 1), Player(1, 2, faction: 4)));
            Assert.AreEqual("ChoseFaction 1 4", Hear(Player(Local, 1), Player(1, 2, faction: 4)));
            Assert.AreEqual("MovedTeam 1 2", Hear(Player(Local, 1), Player(1, 2, faction: 4, partnership: 2)));
        }

        [TestMethod]
        public void AMapChangeSaysNoChoices()
        {
            Hear(Player(Local, 1), Player(1, 2, faction: 1, partnership: 0));
            _map = "second";
            Step(0.1f, Player(Local, 1), Player(1, 2, faction: 1, partnership: 0));
            Assert.AreEqual("", Hear(Player(Local, 1), Player(1, 2, faction: 99, partnership: 1)));
            Assert.AreEqual("ChoseFaction 1 1", Hear(Player(Local, 1), Player(1, 2, faction: 1, partnership: 1)));
        }

        [TestMethod]
        public void TheLocalPlayersOwnChangesSayNothing()
        {
            Hear(Player(Local, 1, faction: 1), Player(1, 2));
            Assert.AreEqual("", Hear(Player(Local, 4, faction: 1), Player(1, 2)));
            Assert.AreEqual("", Hear(Player(Local, 4, faction: 2, partnership: 3), Player(1, 2)));
        }

        private void OpenPage(string lobby)
        {
            _watch = new LobbyPlayerWatch(_memory.For(lobby));
        }

        // Two seconds of frames with the players as given, and everything said during them.
        private string Hear(params LobbyPlayer[] players)
        {
            List<string> heard = new List<string>();
            for (int i = 0; i < 20; i++)
            {
                heard.Add(Step(0.1f, players));
            }

            return string.Join(", ", heard.Where(line => line.Length > 0));
        }

        private string Step(float seconds, params LobbyPlayer[] players)
        {
            _now += seconds;
            return string.Join(", ", _watch.Observe(_now, players, Local, _map).Select(Describe));
        }

        private static string Describe(LobbyPlayerLine line)
        {
            bool bare = line.Kind == LobbyPlayerLineKind.Joined || line.Kind == LobbyPlayerLineKind.Left
                || line.Kind == LobbyPlayerLineKind.Kicked || line.Kind == LobbyPlayerLineKind.JoinedWithoutSeat
                || line.Kind == LobbyPlayerLineKind.LostSeat;
            return line.Kind + " " + line.Id + (bare ? "" : " " + line.Value);
        }

        private static LobbyPlayer Player(int id, int seats, int faction = 0, int partnership = 0)
        {
            return new LobbyPlayer { Id = id, Seats = seats, Faction = faction, Partnership = partnership };
        }

        private static LobbyPlayer Arriving(int id)
        {
            return new LobbyPlayer { Id = id, Arriving = true };
        }
    }
}
