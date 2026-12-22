using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Events;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class ResourcesReceivedEventTests
    {
        [TestMethod]
        public void ResourcesFromAnAllyNameTheAllyAndTheAmount()
        {
            Assert.AreEqual("Neurrone sent you 500 Gold", new ResourcesReceivedEvent("Neurrone", 500, "Gold").GetSpeechText());
        }

        [TestMethod]
        public void AnAllyWithoutAReadableNameIsStillAnnounced()
        {
            Assert.AreEqual("An ally sent you 1 Wood", new ResourcesReceivedEvent(null, 1, "Wood").GetSpeechText());
        }
    }
}
