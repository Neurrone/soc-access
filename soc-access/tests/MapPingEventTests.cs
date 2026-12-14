using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Events;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class MapPingEventTests
    {
        [TestMethod]
        public void AnAllysPingNamesTheAllyAndThePlace()
        {
            Assert.AreEqual("Player 0001 pinged Gold Mine, Grass", MapPingEvent.Compose("Player 0001", false, "Gold Mine, Grass"));
        }

        [TestMethod]
        public void ThePlayersOwnPingNamesOnlyThePlace()
        {
            Assert.AreEqual("Pinged Grass", MapPingEvent.Compose("Neurrone", true, "Grass"));
        }

        [TestMethod]
        public void AnAllysPingIsANotificationAndAnOwnPingIsNot()
        {
            Assert.AreEqual(AccessibilityEvents.Notification.PingReceived, new MapPingEvent("Player 0001", false, null).Kind);
            Assert.AreEqual(AccessibilityEvents.Map.PingSent, new MapPingEvent(null, true, null).Kind);
        }
    }
}
