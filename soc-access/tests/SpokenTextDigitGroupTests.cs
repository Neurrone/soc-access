using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public class SpokenTextDigitGroupTests
    {
        private static string Join(string text)
        {
            return SongsOfConquestAccess.Adapters.SpokenText.JoinDigitGroups(text);
        }

        [TestMethod]
        public void AThousandsGroupSetApartWithASpaceIsJoined()
        {
            Assert.AreEqual("Experience: 1830", Join("Experience: 1 830"));
            Assert.AreEqual("Experience: 1830 / 2500", Join("Experience: 1 830 / 2 500"));
            Assert.AreEqual("1234567", Join("1 234 567"));
            Assert.AreEqual("12500 or", Join("12 500 or"));
            Assert.AreEqual("12500.", Join("12 500."));
        }

        /// <summary>Two numbers that only sit side by side stay apart: a group is three digits after
        /// a lead of one to three, and nothing runs on.</summary>
        [TestMethod]
        public void NumbersSideBySideAreLeftApart()
        {
            Assert.AreEqual("2 6", Join("2 6"));
            Assert.AreEqual("1 4000", Join("1 4000"));
            Assert.AreEqual("1234 567", Join("1234 567"));
            Assert.AreEqual("26, 330", Join("26, 330"));
            Assert.AreEqual("1,100", Join("1,100"));
        }
    }
}
