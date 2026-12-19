using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public class DetailsTextRowTests
    {
        private static readonly string[] Lines =
        {
            "Hunters",
            "Damage: 2–3",
            "Health: 7/7",
            "Health regeneration is halted",
            "Defence: 2",
        };

        [TestMethod]
        public void TheRowsUnderAHeaderAreLeftOut()
        {
            IReadOnlyList<string> kept = DetailsTextUtility.WithoutRows(Lines, new[] { "Health" });
            CollectionAssert.AreEqual(
                new[] { "Hunters", "Damage: 2–3", "Health regeneration is halted", "Defence: 2" },
                new List<string>(kept));
        }

        /// <summary>The game draws some headings with their colon already on them.</summary>
        [TestMethod]
        public void AHeaderDrawnWithItsColonMatchesItsRow()
        {
            IReadOnlyList<string> kept = DetailsTextUtility.WithoutRows(Lines, new[] { "Health:" });
            Assert.AreEqual(4, kept.Count);
        }

        [TestMethod]
        public void NoHeadersLeaveEveryLine()
        {
            Assert.AreEqual(5, DetailsTextUtility.WithoutRows(Lines, null).Count);
            Assert.AreEqual(5, DetailsTextUtility.WithoutRows(Lines, new string[] { null }).Count);
        }
    }
}
