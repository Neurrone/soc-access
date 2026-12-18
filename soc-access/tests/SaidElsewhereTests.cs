using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public class SaidElsewhereTests
    {
        private static readonly string[] Lines =
        {
            "Hunter",
            "Troop Size: 1",
            "Max Troop Size: 50",
            "Damage: 2–3",
            "Level 3",
        };

        [TestMethod]
        public void TheTitleRowsAndLinesTheReadoutGivesAreLeftOut()
        {
            IReadOnlyList<string> kept = SaidElsewhere.Without(Lines, new SaidElsewhere
            {
                Title = true,
                Rows = new[] { "Troop Size", "Max Troop Size" },
                Lines = new[] { "level 3" },
            });
            CollectionAssert.AreEqual(new[] { "Damage: 2–3" }, new List<string>(kept));
        }

        /// <summary>The title is the first line with words on it, not a blank one the game drew above.
        /// </summary>
        [TestMethod]
        public void TheTitleIsTheFirstLineThatSaysSomething()
        {
            IReadOnlyList<string> kept = SaidElsewhere.Without(new[] { " ", "Hunter", "Damage: 2–3" }, new SaidElsewhere { Title = true });
            CollectionAssert.AreEqual(new[] { "Damage: 2–3" }, new List<string>(kept));
        }

        [TestMethod]
        public void NothingSaidLeavesEveryLine()
        {
            Assert.AreEqual(5, SaidElsewhere.Without(Lines, null).Count);
            Assert.AreEqual(5, SaidElsewhere.Without(Lines, new SaidElsewhere()).Count);
        }
    }
}
