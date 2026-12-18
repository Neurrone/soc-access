using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public class SpokenTextTests
    {
        [TestMethod]
        public void APhraseIsSaidWhenItStandsAsWholeWords()
        {
            Assert.IsTrue(SpokenText.ContainsPhrase("acting, 18 Hunters, 7 / 7 health", "Hunters"));
            Assert.IsTrue(SpokenText.ContainsPhrase("18 enemy Swordsmen", "swordsmen"));
            Assert.IsTrue(SpokenText.ContainsPhrase("Hunters", "Hunters"));
        }

        [TestMethod]
        public void APhraseRunOnIntoAnotherWordIsNotSaid()
        {
            Assert.IsFalse(SpokenText.ContainsPhrase("18 Hunterslodge", "Hunters"));
            Assert.IsFalse(SpokenText.ContainsPhrase("Fireball", "Fire"));
        }

        /// <summary>A bare number turns up inside a position or a count by coincidence.</summary>
        [TestMethod]
        public void APhraseWithNoLetterIsNeverSaid()
        {
            Assert.IsFalse(SpokenText.ContainsPhrase("spawn point, 2, 6", "2"));
            Assert.IsFalse(SpokenText.ContainsPhrase("7 / 7 health", "7/7"));
        }

        [TestMethod]
        public void ATitleIsCutWhereTheGameSetItsWordsApart()
        {
            CollectionAssert.AreEqual(new[] { "Cairn", "visited" }, new System.Collections.Generic.List<string>(SpokenText.TitlePieces("Cairn (visited)")));
            CollectionAssert.AreEqual(new[] { "Hunters" }, new System.Collections.Generic.List<string>(SpokenText.TitlePieces("Hunters")));
        }
    }
}
