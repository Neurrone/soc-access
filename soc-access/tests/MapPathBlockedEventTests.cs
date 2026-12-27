using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Events;
using UnityEngine;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class MapPathBlockedEventTests
    {
        private static NoPathReport Report()
        {
            return new NoPathReport(new Vector2Int(49, 91), new Vector2Int(58, 93));
        }

        [TestMethod]
        public void NamesTheWieldersAndObjectsInTheWayWithWhereTheyStand()
        {
            NoPathReport report = Report();
            report.Blockers.Add(new PathBlocker(PathBlockerKind.Wielder, 1, new Vector2Int(52, 90), "Frog Warriors"));
            report.Blockers.Add(new PathBlocker(PathBlockerKind.MapObject, 2, new Vector2Int(53, 90), "Farmhouse"));
            Assert.AreEqual("Blocked by Frog Warriors at 52, 90 and Farmhouse at 53, 90", new MapPathBlockedEvent(report).GetSpeechText());
        }

        [TestMethod]
        public void ACauseOutOfSightGivesOnlyTheNearestReachableTile()
        {
            NoPathReport report = Report();
            report.NearestReachable = new Vector2Int(47, 92);
            Assert.AreEqual("Nearest reachable 47, 92", new MapPathBlockedEvent(report).GetSpeechText());
        }

        [TestMethod]
        public void CliffsAndGroundTogetherAreOneSentence()
        {
            NoPathReport report = Report();
            report.CutOffByCliffs = true;
            report.CutOffByGround = true;
            Assert.AreEqual("Cut off by cliffs and impassable ground", new MapPathBlockedEvent(report).GetSpeechText());
        }

        [TestMethod]
        public void AnObjectWithoutANameIsAnObject()
        {
            NoPathReport report = Report();
            report.Blockers.Add(new PathBlocker(PathBlockerKind.MapObject, 2, new Vector2Int(53, 90), string.Empty));
            Assert.AreEqual("Blocked by an object at 53, 90", new MapPathBlockedEvent(report).GetSpeechText());
        }

        [TestMethod]
        public void AnEmptyReportSaysNothing()
        {
            Assert.AreEqual(string.Empty, new MapPathBlockedEvent(Report()).GetSpeechText());
        }
    }
}
