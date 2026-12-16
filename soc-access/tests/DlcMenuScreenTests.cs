using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.UI.Graph;

namespace SongsOfConquestAccess.Tests
{
    [TestClass]
    public class DlcMenuScreenTests
    {
        [TestMethod]
        public void AMapLinkSaysItsKindAndWhetherItIsLockedOrPlayed()
        {
            Assert.AreEqual("Go East|Conquest|locked", Spoken(DlcMenuScreen.Link(new Stub { IsLocked = true })));
            Assert.AreEqual("Go East|Conquest|Completed", Spoken(DlcMenuScreen.Link(new Stub { PlayedText = "Completed" })));
            Assert.AreEqual("Go East|Conquest", Spoken(DlcMenuScreen.Link(new Stub())));
        }

        [TestMethod]
        public void AMainMenuDlcButtonSaysOnlyThatTheDlcIsNotOwned()
        {
            Assert.AreEqual("Vanir|not owned", Spoken(MainMenuScreen.DlcButton(() => "Vanir", () => false, () => { })));
            Assert.AreEqual("Vanir", Spoken(MainMenuScreen.DlcButton(() => "Vanir", () => true, () => { })));
        }

        private static string Spoken(NodeVtable vtable)
        {
            return string.Join("|", vtable.Announcements.Select(part => part.Text()).Where(text => !string.IsNullOrEmpty(text)));
        }

        private sealed class Stub : IDlcMapLink
        {
            public string Name { get { return "Go East"; } }
            public string Kind { get { return "Conquest"; } }
            public bool IsLocked { get; set; }
            public string PlayedText { get; set; }
            public Tooltip Tooltip { get { return null; } }

            public bool Activate()
            {
                return true;
            }
        }
    }
}
