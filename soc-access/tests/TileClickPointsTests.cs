using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using UnityEngine;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>Which point of a map tile the mod clicks when something in front covers part of it.</summary>
    [TestClass]
    public sealed class TileClickPointsTests
    {
        [TestMethod]
        public void AnUncoveredTileIsClickedAtItsCentre()
        {
            int probes = 0;
            Vector2? offset = TileClickPoints.Find(candidate =>
            {
                probes++;
                return true;
            });

            Assert.AreEqual(Vector2.zero, offset);
            Assert.AreEqual(1, probes);
        }

        /// <summary>A dagger behind a jail cart: the cart covers the south half of its tile and the
        /// centre.</summary>
        [TestMethod]
        public void ACoveredCentreGivesTheNearestPointThatShows()
        {
            Vector2? offset = TileClickPoints.Find(candidate => candidate.y > 0.1f);

            Assert.IsTrue(offset.HasValue);
            Assert.AreEqual(0f, offset.Value.x, 0.001f);
            Assert.AreEqual(0.15f, offset.Value.y, 0.001f);
        }

        [TestMethod]
        public void ATileCoveredEverywhereGivesNoPoint()
        {
            Assert.IsNull(TileClickPoints.Find(candidate => false));
        }

        [TestMethod]
        public void PointsStayWithinTheTileExceptToTheNorth()
        {
            Assert.IsTrue(TileClickPoints.Offsets.All(offset => Mathf.Abs(offset.x) < 0.5f && offset.y > -0.5f));
        }
    }
}
