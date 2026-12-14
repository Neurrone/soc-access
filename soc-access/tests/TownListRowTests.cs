using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Screens;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// A town list row says the name, the drawn level, then the drawn icons in the game's order.
    /// Offline the game's own words fall back to their English source.
    /// </summary>
    [TestClass]
    public sealed class TownListRowTests
    {
        [TestMethod]
        public void NameAloneWhenNothingIsDrawn()
        {
            Assert.AreEqual("Fort Elm", TownListRow.Label("Fort Elm", string.Empty, TownListClaimIcon.None, false, false, false));
        }

        [TestMethod]
        public void LevelThenUpgradeThenBuildSite()
        {
            Assert.AreEqual(
                "Fort Elm, Level 3, Can upgrade, Available build sites",
                TownListRow.Label("Fort Elm", "3", TownListClaimIcon.None, false, true, true));
        }

        [TestMethod]
        public void HammerIsTheBuildQueueFull()
        {
            Assert.AreEqual(
                "Fort Elm, Level 2, Build queue full",
                TownListRow.Label("Fort Elm", "2", TownListClaimIcon.None, true, false, false));
        }

        [TestMethod]
        public void ClaimIconSaysWhoseTownIsClaimed()
        {
            Assert.AreEqual(
                "Fort Elm, Level 2, being occupied",
                TownListRow.Label("Fort Elm", "2", TownListClaimIcon.BeingOccupied, false, false, false));
            Assert.AreEqual(
                "Thornwall, Level 1, occupying",
                TownListRow.Label("Thornwall", "1", TownListClaimIcon.Occupying, false, false, false));
        }
    }
}
