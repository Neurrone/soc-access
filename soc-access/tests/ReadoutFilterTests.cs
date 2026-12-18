using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.UI;
using SongsOfConquestAccess.UI.Graph;
using static SongsOfConquestAccess.Tests.Graphs;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>
    /// The Interface tab's say over a control's role word and its position, through the filter the
    /// announcer asks about every part. Both default on, which is how every control read before the
    /// settings existed.
    /// </summary>
    [TestClass]
    public sealed class ReadoutFilterTests : ModSettingsFixture
    {
        private readonly object _rowA = new object();
        private readonly object _rowB = new object();

        [TestInitialize]
        public void Setup()
        {
            GraphAnnouncer.Reset();
            GraphSheet.Reset();
            GraphAnnouncer.PartFilter = ReadoutFilter.Speaks;
            GraphAnnouncer.PositionText = (index, count) => index + " of " + count;
            GraphSheet.TableRoleText = () => "table";
            BindTemporaryConfig();
        }

        [TestCleanup]
        public void Cleanup()
        {
            GraphAnnouncer.Reset();
            GraphSheet.Reset();
        }

        private static string SecondButton()
        {
            ControlType button = Type("button", "button");
            GraphBuilder b = new GraphBuilder();
            b.AddItem(new SyntheticNode(Id("a"), new NodeVtable
            {
                ControlType = button,
                Announcements = new[] { Part("Recruit", AnnouncementKinds.Label) },
            }));
            b.AddItem(new SyntheticNode(Id("b"), new NodeVtable
            {
                ControlType = button,
                Announcements = new[] { Part("Dismiss", AnnouncementKinds.Label) },
            }));
            return GraphAnnouncer.LeafText(Node(b.Build(), "b"));
        }

        private string TableArrival()
        {
            GraphBuilder b = new GraphBuilder();
            GraphSheet s = new GraphSheet(b, "t:");
            s.Region("Fleets", new[] { "Name", "Ships" });
            s.Row(Vt("Alpha"), _rowA, null, () => "3");
            s.Row(Vt("Beta"), _rowB, null, () => "2");
            s.Finish();
            KeyGraph g = new KeyGraph(() => b.Build(), new GraphState());
            g.Rerender();
            return GraphAnnouncer.ComposeFull(g.CurrentNode);
        }

        [TestMethod]
        public void ByDefaultTheRoleAndThePositionAreRead()
        {
            Assert.AreEqual("Dismiss, button, 2 of 2", SecondButton());
            Assert.AreEqual("Fleets, table, Alpha, 1 of 2", TableArrival());
        }

        [TestMethod]
        public void ControlTypesOffDropsTheRoleWordAndTheTableWord()
        {
            ModSettings.SetReadControlTypes(false);
            Assert.AreEqual("Dismiss, 2 of 2", SecondButton());
            Assert.AreEqual("Fleets, Alpha, 1 of 2", TableArrival());
        }

        [TestMethod]
        public void PositionsOffDropsTheListAndTheRowPosition()
        {
            ModSettings.SetReadPositions(false);
            Assert.AreEqual("Dismiss, button", SecondButton());
            Assert.AreEqual("Fleets, table, Alpha", TableArrival());
        }

        [TestMethod]
        public void TheUsageHintSettingStillGovernsHints()
        {
            NodeAnnouncement hint = Part("Backslash disbands", AnnouncementKinds.Hint);
            Assert.IsTrue(ReadoutFilter.Speaks(null, hint));
            ModSettings.SetReadUsageHints(UsageHintReading.Never);
            Assert.IsFalse(ReadoutFilter.Speaks(null, hint));
        }
    }
}
