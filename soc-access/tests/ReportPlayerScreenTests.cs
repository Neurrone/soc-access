using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SongsOfConquestAccess.Adapters;
using SongsOfConquestAccess.Screens;
using SongsOfConquestAccess.UI.Graph;
using UnityEngine;
using static SongsOfConquestAccess.Tests.Graphs;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>The report-player screen's composition over a stub adapter. The stub's Confirm only
    /// counts presses: no test goes near the game's own sending path.</summary>
    [TestClass]
    public class ReportPlayerScreenTests
    {
        [TestMethod]
        public void ReasonReadsNoneUntilOneIsChosen()
        {
            Stub stub = new Stub();
            Assert.IsTrue(Lines(stub, "report-player:reason").Contains("None"));

            stub.ReasonValue = 1;
            Assert.IsTrue(Lines(stub, "report-player:reason").Contains("Spam"));
        }

        [TestMethod]
        public void ConfirmIsUnavailableAndInertUntilTheGameEnablesIt()
        {
            Stub stub = new Stub();
            GraphNode confirm = Node(Render(stub), "report-player:confirm");

            Assert.IsTrue(Lines(stub, "report-player:confirm").Contains("unavailable"));
            confirm.Vtable.OnActivate();
            Assert.AreEqual(0, stub.ConfirmPresses);

            stub.ConfirmEnabled = true;
            Assert.IsFalse(Lines(stub, "report-player:confirm").Contains("unavailable"));
        }

        [TestMethod]
        public void NoOtherControlPressesConfirm()
        {
            Stub stub = new Stub { ConfirmEnabled = true };
            GraphRender render = Render(stub);
            foreach (string key in new[] { "report-player:reason", "report-player:description", "report-player:cancel" })
            {
                Node(render, key).Vtable.OnActivate();
            }

            Assert.IsNull(Node(render, "report-player:player").Vtable.OnActivate);
            Assert.AreEqual(0, stub.ConfirmPresses);
        }

        [TestMethod]
        public void TheBlockingMessageReplacesTheForm()
        {
            GraphRender render = Render(new Stub { WaitingLines = new[] { "Report player", "Wait..." } });

            Assert.IsNotNull(Node(render, "report-player:waiting"));
            Assert.IsNull(Node(render, "report-player:confirm"));
        }

        private static GraphRender Render(Stub stub)
        {
            GraphBuilder builder = new GraphBuilder();
            new ReportPlayerScreen().BuildInto(builder, stub);
            return builder.Build();
        }

        private static string Lines(Stub stub, string key)
        {
            List<string> parts = new List<string>();
            foreach (NodeAnnouncement part in Node(Render(stub), key).Vtable.Announcements)
            {
                parts.Add(part.Text());
            }

            return string.Join(", ", parts);
        }

        private sealed class Stub : IReportPlayerAdapter
        {
            public int ReasonValue = -1;
            public bool ConfirmEnabled;
            public int ConfirmPresses;

            public Stub()
            {
                Reason = new MenuRowDropdown(
                    "reason", () => "Select reason", () => new[] { "Harassment", "Spam" }, () => ReasonValue,
                    null, () => { }, () => true, () => true, () => null, null, null, null, null);
                Description = new BugReportField
                {
                    Label = "Report description", Value = () => string.Empty, Enabled = true, Visible = true,
                };
                Confirm = new BugReportButton
                {
                    Label = "Send report", Visible = true, Enabled = () => ConfirmEnabled, Click = () => ConfirmPresses++,
                };
                Cancel = new BugReportButton
                {
                    Label = "Cancel", Visible = true, Enabled = () => true, Click = () => { },
                };
            }

            public bool IsPresent()
            {
                return true;
            }

            public string Header { get; set; } = "Report player";
            public string PlayerText { get; set; } = "Player: Foo";
            public MenuRowDropdown Reason { get; private set; }
            public Component ReasonSubject { get { return null; } }
            public BugReportField Description { get; private set; }
            public BugReportButton Confirm { get; private set; }
            public BugReportButton Cancel { get; private set; }
            public IList<string> WaitingLines { get; set; } = new string[0];
        }
    }
}
