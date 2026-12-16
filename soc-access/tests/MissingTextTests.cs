using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public sealed class MissingTextTests
    {
        [TestMethod]
        public void AKeyTheGameHasNoTextForIsNotRead()
        {
            Assert.AreEqual(
                0,
                MissingText.Without(new[] { "Lobby/MapSettings/GameName/Tooltip" }).Count);

            string[] written = { "Invite only", "Yes/No, see the Help/Tooltip" };
            CollectionAssert.AreEqual(written, MissingText.Without(written).ToArray());
        }
    }
}
